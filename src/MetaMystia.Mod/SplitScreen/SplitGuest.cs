using System;
using System.Collections;
using System.Diagnostics;
using System.IO;

using BepInEx.Unity.IL2CPP.Utils;
using UnityEngine;

using GamePlatform.MonoScripts;
using GamePlatform.Systems;

using MetaMystia.Multiplayer;
using MetaMystia.MystiaLib.Keybinding;

namespace MetaMystia.SplitScreen;

/// <summary>
/// 分屏的 2P 进程。由 1P 启动，使用独立的存档目录，自动读档并加入 1P 的房间；
/// 不获得窗口焦点，输入全部来自 1P 转发。
/// </summary>
public static class SplitGuest
{
    private static readonly SplitLink.Launch? launch = SplitLink.Launch.Read();
    private static SplitLink link;
    private static Process host;
    private static IntPtr window;
    private static SplitState applied;

    public static bool Active => launch.HasValue;
    public static string DataPath(string root) => Path.Combine(root, "SplitScreen");

    #region 最近存档
    // 原版记在注册表里，两个进程共用；2P 改记在自己的目录。

    public const string LastSlotKey = "LAST_SAVED_SAVEFILE";

    public static int ReadLastSlot(int fallback)
    {
        var path = LastSlotPath(DataPath(Application.persistentDataPath));
        return File.Exists(path) && int.TryParse(File.ReadAllText(path), out var slot) ? slot : fallback;
    }

    public static void WriteLastSlot(string dataPath, int slot) => File.WriteAllText(LastSlotPath(dataPath), slot.ToString());

    private static string LastSlotPath(string dataPath) => Path.Combine(dataPath, "last-slot");

    #endregion

    /// <summary>插件加载时调用，早于游戏读取设置和存档。</summary>
    public static void Initialize()
    {
        if (!Active) return;
        link = SplitLink.Open(launch.Value.LinkName);
        host = Process.GetProcessById(launch.Value.HostProcess);
        // 两个进程共用配置文件，2P 的改动只留在内存里。
        ConfigManager.Config.SaveOnConfigSet = false;
        KeybindStore.ReadOnly = true;
        ConfigManager.PlayerId.Value = launch.Value.PlayerName;
        Log.Message($"Split screen guest started, host process {host.Id}, port {launch.Value.Port}");
    }

    /// <summary>平台初始化后，把存档目录换成 2P 自己的，并关闭云存档，避免覆盖 1P 的存档。</summary>
    public static void IsolateSaves()
    {
        var files = GamePlatformManager.FileSystem.Cast<GeneralFileSystem>();
        files.m_RootPath = DataPath(files.m_RootPath).Replace('\\', '/');
        var steam = GamePlatformManager.Platform.TryCast<GamePlatform.Core.SteamPlatform>();
        if (steam != null) steam._CloudEnabled_k__BackingField = false;
        Log.Message($"Split screen guest saves: {files.m_RootPath}");
    }

    public static void OnHostReady()
    {
        if (!Active) return;
        SplitInput.BeginGuest();
        PluginHost.Instance.StartManagedCoroutine(Boot());
        PluginHost.Instance.StartManagedCoroutine(WatchHost());
    }

    public static void Update()
    {
        if (!Active) return;
        SplitInput.UpdateGuest(link);
        FollowLayout();
        link.State.GuestScene = (int)GameFlow.LocalScene;
    }

    private static void FollowLayout()
    {
        if (window == IntPtr.Zero)
        {
            window = SplitWindow.Find();
            if (window == IntPtr.Zero) return;
            SplitWindow.MakeCompanion(window);
            link.State.GuestWindow = (long)window;
        }
        ref var state = ref link.State;
        if (state.Width == 0) return;
        if (state.Minimized != applied.Minimized) SplitWindow.SetMinimized(window, state.Minimized != 0);
        if (state.Minimized == 0)
        {
            if (state.Width != Screen.width || state.Height != Screen.height)
                Screen.SetResolution(state.Width, state.Height, FullScreenMode.Windowed, 0);
            var area = SplitWindow.Area(window);
            if (area.Left != state.X || area.Top != state.Y || area.Width != state.Width || area.Height != state.Height)
            {
                SplitWindow.SetBorderless(window);
                SplitWindow.Place(window, state.X, state.Y, state.Width, state.Height);
            }
            if (state.RaiseSequence != applied.RaiseSequence) SplitWindow.Raise(window);
        }
        applied = state;
        if (SplitWindow.IsForeground(window)) SplitWindow.Focus((IntPtr)state.HostWindow);
    }

    private static IEnumerator Boot()
    {
        var pause = new WaitForSecondsRealtime(0.5f);
        while (GameFlow.LocalScene != Common.UI.Scene.MainScene)
        {
            var splash = UnityEngine.Object.FindObjectOfType<SplashScene.SceneManager>();
            if (splash != null) splash.cancellationTokenSource?.Cancel();
            yield return pause;
        }
        while (GameFlow.LocalScene == Common.UI.Scene.MainScene)
        {
            var menu = UnityEngine.Object.FindObjectOfType<MainScene.UI.MainMenuPannel>();
            if (menu != null && menu.ContinueBtn.gameObject.activeInHierarchy) menu.ContinueBtn.CallSubmitAction();
            yield return new WaitForSecondsRealtime(3f);
        }
        while (true)
        {
            if (!GameSession.IsConnectingOrOnline && GameFlow.CanJoin)
                GameSession.Connect("127.0.0.1", launch.Value.Port);
            yield return new WaitForSecondsRealtime(3f);
        }
    }

    private static IEnumerator WatchHost()
    {
        var pause = new WaitForSecondsRealtime(0.5f);
        while (link.State.Quit == 0 && !host.HasExited) yield return pause;
        Log.Message("Split screen host closed, quitting");
        Application.Quit();
    }
}
