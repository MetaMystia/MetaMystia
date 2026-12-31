using System;
using System.Collections.Generic;

using Il2CppInterop.Runtime;
using Unity.Collections;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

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

    /// <summary>共用键盘时 2P 按键 → 该键在 2P 游戏里等同的默认按键。</summary>
    private static readonly (Key Physical, Key Logical)[] SharedKeys =
    [
        (Key.UpArrow, Key.W), (Key.DownArrow, Key.S), (Key.LeftArrow, Key.A), (Key.RightArrow, Key.D),
    ];

    private static Il2CppSystem.Action<InputEventPtr, InputDevice> listener;
    private static SplitLink link;
    private static int gamepadId;
    private static readonly byte[] sharedState = new byte[KeyboardBytes];

    private static InputDevice virtualKeyboard, virtualGamepad;
    private static int appliedGamepad;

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
    public static void UpdateHost()
    {
        if (link == null) return;
        InputDevice chosen = null;
        if (Mode != SplitInputMode.Keyboard)
            foreach (var device in InputSystem.devices)
                if (device.enabled && device.TryCast<Gamepad>() != null) chosen = device;
        int id = chosen?.deviceId ?? 0;
        if (id == gamepadId) return;
        gamepadId = id;
        Array.Clear(sharedState);
        link.GamepadLayout = chosen?.layout ?? "";
        Log.Info($"Split screen 2P input: {chosen?.layout ?? "shared keyboard"}");
    }

    private static void OnHostEvent(InputEventPtr pointer, InputDevice device)
    {
        var raw = (byte*)pointer.m_EventPtr;
        if (raw == null || *(int*)raw != StateEventType || device == null) return;
        var state = new Span<byte>(raw + StateOffset, *(ushort*)(raw + 4) - StateOffset);
        if (gamepadId != 0)
        {
            if (device.deviceId != gamepadId) return;
            link.Push(InputPacketKind.Gamepad, state);
            pointer.handled = true;
        }
        else if (!InGameConsole.IsOpen && state.Length >= KeyboardBytes && device.TryCast<Keyboard>() != null)
            SplitKeyboard(state[..KeyboardBytes]);
    }

    private static void SplitKeyboard(Span<byte> keys)
    {
        Span<byte> guest = stackalloc byte[KeyboardBytes];
        guest.Clear();
        foreach (var (physical, logical) in SharedKeys)
        {
            int bit = (int)physical;
            if ((keys[bit >> 3] & 1 << (bit & 7)) == 0) continue;
            keys[bit >> 3] &= (byte)~(1 << (bit & 7));
            guest[(int)logical >> 3] |= (byte)(1 << ((int)logical & 7));
        }
        if (guest.SequenceEqual(sharedState)) return;
        guest.CopyTo(sharedState);
        link.Push(InputPacketKind.Keyboard, guest);
    }

    #endregion

    #region 2P

    public static void BeginGuest()
    {
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        virtualKeyboard = InputSystem.AddDevice("Keyboard", "SplitScreenKeyboard", null);
        Listen(OnGuestEvent);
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
        while (source.TryPull(out var packet))
        {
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
