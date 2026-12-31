using System;
using System.Collections.Generic;

using Il2CppInterop.Runtime;
using Unity.Collections;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

using DEYU.AdpUISystem.Managers;
using DEYU.InputHelper;

using MetaMystia.UI;

namespace MetaMystia.SplitScreen;

/// <summary>2P 使用的输入设备。Auto：有手柄时用最后接入的手柄，否则与 1P 共用键盘。</summary>
public enum SplitInputMode { Auto, Gamepad, Keyboard }

/// <summary>
/// 输入分配。只有 1P 窗口有焦点，由它在原始事件到达游戏之前截下属于 2P 的部分转发给 2P；
/// 2P 用同样布局的虚拟设备重放，不读取任何真实设备。
/// </summary>
public static unsafe class SplitInput
{
    // InputEvent 为 20 字节，StateEvent 在其后接 4 字节格式码，再接设备状态。
    private const int StateEventType = 'S' << 24 | 'T' << 16 | 'A' << 8 | 'T';
    private const int StateOffset = 24;
    private const int KeyboardBytes = 14;

    /// <summary>共用键盘时 2P 的按键：原版默认键 → 2P 使用的键。2P 改用这些绑定，界面提示随之变化。</summary>
    private static readonly Dictionary<string, string> guestKeys = new()
    {
        ["w"] = "upArrow", ["s"] = "downArrow", ["a"] = "leftArrow", ["d"] = "rightArrow",
        ["j"] = "numpad1", ["k"] = "numpad2", ["ctrl"] = "numpad3",
        ["q"] = "numpad4", ["f"] = "numpad5", ["e"] = "numpad6",
        ["z"] = "numpad7", ["r"] = "numpad8", ["x"] = "numpad9",
        ["shift"] = "numpad0", ["c"] = "numpadPeriod", ["y"] = "numpadEnter",
        ["tab"] = "numpadPlus", ["backquote"] = "numpadMinus", ["m"] = "numpadMultiply", ["escape"] = "numpadDivide",
    };
    private static readonly byte[] guestKeyMask = KeyMask(guestKeys.Values);

    private static Il2CppSystem.Action<InputEventPtr, InputDevice> listener;
    private static SplitLink link;
    private static int gamepadId;
    private static readonly byte[] sharedState = new byte[KeyboardBytes];
    private static bool foreground, forwarded;

    private static InputDevice virtualKeyboard, virtualGamepad;
    private static int appliedGamepad;
    private static bool releasing;

    public static SplitInputMode Mode { get; set; }
    public static bool SharesKeyboard => gamepadId == 0;

    #region 1P

    public static void BeginHost(SplitLink target)
    {
        link = target;
        gamepadId = 0;
        Listen(OnHostEvent);
    }

    public static void EndHost()
    {
        Unlisten();
        link = null;
    }

    /// <summary>设备接入、拔出或切换模式后重新选择 2P 的手柄。</summary>
    public static void UpdateHost(bool isForeground)
    {
        if (link == null) return;
        foreground = isForeground;
        // 这两种情况下收不到或不再转发松开事件。
        if (!foreground || SharesKeyboard && InGameConsole.IsOpen) ReleaseGuest();
        InputDevice chosen = null;
        if (Mode != SplitInputMode.Keyboard)
            foreach (var device in InputSystem.devices)
                if (device.enabled && device.TryCast<Gamepad>() != null) chosen = device;
        int id = chosen?.deviceId ?? 0;
        if (id == gamepadId) return;
        ReleaseGuest();
        gamepadId = id;
        link.GamepadLayout = chosen?.layout ?? "";
        Log.Info($"Split screen 2P input: {chosen?.layout ?? "shared keyboard"}");
    }

    /// <summary>让 2P 松开全部按键。</summary>
    private static void ReleaseGuest()
    {
        if (!forwarded) return;
        forwarded = false;
        Array.Clear(sharedState);
        link.Push(InputPacketKind.Release, default);
    }

    private static void Forward(InputPacketKind kind, ReadOnlySpan<byte> state)
    {
        if (!foreground) return;
        forwarded = true;
        link.Push(kind, state);
    }

    private static void OnHostEvent(InputEventPtr pointer, InputDevice device)
    {
        var raw = (byte*)pointer.m_EventPtr;
        if (raw == null || *(int*)raw != StateEventType || device == null) return;
        var state = new Span<byte>(raw + StateOffset, *(ushort*)(raw + 4) - StateOffset);
        if (gamepadId != 0)
        {
            if (device.deviceId != gamepadId) return;
            Forward(InputPacketKind.Gamepad, state);
            pointer.handled = true;
        }
        else if (!InGameConsole.IsOpen && state.Length >= KeyboardBytes && device.TryCast<Keyboard>() != null)
            SplitKeyboard(state[..KeyboardBytes]);
    }

    private static void SplitKeyboard(Span<byte> keys)
    {
        Span<byte> guest = stackalloc byte[KeyboardBytes];
        for (int i = 0; i < KeyboardBytes; i++)
        {
            guest[i] = (byte)(keys[i] & guestKeyMask[i]);
            keys[i] &= (byte)~guestKeyMask[i];
        }
        if (guest.SequenceEqual(sharedState)) return;
        guest.CopyTo(sharedState);
        Forward(InputPacketKind.Keyboard, guest);
    }

    private static byte[] KeyMask(IEnumerable<string> names)
    {
        var mask = new byte[KeyboardBytes];
        foreach (var name in names)
        {
            int bit = (int)Enum.Parse<Key>(name, true);
            mask[bit >> 3] |= (byte)(1 << (bit & 7));
        }
        return mask;
    }

    #endregion

    #region 2P

    public static void BeginGuest()
    {
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        virtualKeyboard = InputSystem.AddDevice("Keyboard", "SplitScreenKeyboard", null);
        BindGuestKeys();
        Listen(OnGuestEvent);
    }

    /// <summary>原版读取绑定设置时会清空覆盖，之后需要重新应用。</summary>
    public static void BindGuestKeys()
    {
        const string prefix = "<Keyboard>/";
        foreach (var map in AdpUIPanelManager.PlayerInput.actions.actionMaps)
            foreach (var action in map.actions)
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    var path = action.bindings[i].path;
                    if (path == null || !path.StartsWith(prefix)) continue;
                    if (guestKeys.TryGetValue(path[prefix.Length..], out var key))
                        InputActionRebindingExtensions.ApplyBindingOverride(action, i, prefix + key);
                }
        DynamicDeviceActionProvider.Instance.UpdateInputDevice();
    }

    public static void UpdateGuest(SplitLink source)
    {
        if (source.State.GamepadSequence != appliedGamepad)
        {
            appliedGamepad = source.State.GamepadSequence;
            if (virtualGamepad != null) InputSystem.RemoveDevice(virtualGamepad);
            var layout = source.GamepadLayout;
            virtualGamepad = layout == "" ? null : InputSystem.AddDevice(layout, "SplitScreenGamepad", null);
        }
        if (releasing)
        {
            releasing = false;
            InputSystem.ResetDevice(virtualKeyboard, false);
            if (virtualGamepad != null) InputSystem.ResetDevice(virtualGamepad, false);
        }
        while (source.TryPull(out var packet))
        {
            if (packet.Kind == InputPacketKind.Release)
            {
                // 本帧排队的事件还没有处理，下一帧再复位。
                releasing = true;
                break;
            }
            var device = packet.Kind == InputPacketKind.Keyboard ? virtualKeyboard : virtualGamepad;
            if (device == null) continue;
            var buffer = StateEvent.From(device, out var pointer, Allocator.Temp);
            var raw = (byte*)pointer.m_EventPtr;
            int size = Math.Min(packet.Size, *(ushort*)(raw + 4) - StateOffset);
            new Span<byte>(packet.Data, size).CopyTo(new Span<byte>(raw + StateOffset, size));
            InputSystem.QueueEvent(pointer);
            buffer.Dispose();
        }
    }

    private static void OnGuestEvent(InputEventPtr pointer, InputDevice device)
    {
        if (device != null && device.native) pointer.handled = true;
    }

    #endregion

    private static void Listen(Action<InputEventPtr, InputDevice> handler)
    {
        listener = DelegateSupport.ConvertDelegate<Il2CppSystem.Action<InputEventPtr, InputDevice>>(handler);
        InputSystem.s_Manager.add_onEvent(listener);
    }

    private static void Unlisten()
    {
        if (listener == null) return;
        InputSystem.s_Manager.remove_onEvent(listener);
        listener = null;
    }
}
