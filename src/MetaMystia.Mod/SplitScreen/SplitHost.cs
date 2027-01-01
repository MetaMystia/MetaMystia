using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

using BepInEx;
using UnityEngine;

using MetaMystia.Multiplayer;
using MetaMystia.UI;

namespace MetaMystia.SplitScreen;

/// <summary>
/// 分屏的 1P 一侧：准备 2P 的存档、启动 2P 进程、左右排布两个窗口并转发 2P 的输入。
/// 1P 原来占用的区域（全屏时为整个显示器）平分给两个窗口。
/// </summary>
public static class SplitHost
{
    private const float QuitTimeout = 10f;

    private static SplitLink link;
    private static Process guest, leaving;
    private static IntPtr window;
    private static SplitWindow.Rect area;
    private static long restoreStyle;
    private static (int Width, int Height, FullScreenMode Mode) restore;
    private static bool wasForeground;
    private static bool ownsRoom;

    public static bool Active => link != null;
    public static bool Swapped { get; private set; }

    /// <param name="copy">重新从 1P 复制存档，2P 原来的进度改名保留；否则沿用 2P 自己的进度。</param>
    public static void Start(bool copy)
    {
        if (Active || SplitGuest.Active) return;
        int slot = PlayerPrefs.GetInt(SplitGuest.LastSlotKey, -1);
        var root = Application.persistentDataPath;
        copy |= !HasSaves(SplitGuest.DataPath(root));
        if (copy && !File.Exists(SavePath(root, slot))) { InGameConsole.LogError(TextId.SplitNoSave.Get()); return; }
        if (!GameSession.HasLocalServer && GameSession.IsConnectingOrOnline) { InGameConsole.LogError(TextId.SplitLanOnly.Get()); return; }
        ownsRoom = !GameSession.HasLocalServer;
        if (ownsRoom) GameSession.StartHost();
        if (!GameSession.HasLocalServer) return;

        window = SplitWindow.Find();
        restoreStyle = SplitWindow.GetStyle(window);
        restore = (Screen.width, Screen.height, Screen.fullScreenMode);
        area = Screen.fullScreenMode == FullScreenMode.Windowed ? SplitWindow.Area(window) : SplitWindow.MonitorArea(window);
        var name = $"MetaMystia.Split.{Environment.ProcessId}.{Environment.TickCount64}";
        link = SplitLink.Create(name);
        link.State.HostWindow = (long)window;
        PluginHost.Instance.StartManagedCoroutine(Launch(root, copy ? slot : -1,
            new(name, Environment.ProcessId, GameSession.CurrentPort, PlayerIdentity.Sanitize(PlayerIdentity.Name + "-2P"))));
    }

    public static void Stop()
    {
        if (!Active) return;
        SplitInput.EndHost();
        link.State.Quit = 1;
        // 2P 读到退出标记或发现 1P 退出后自行关闭；映射由 2P 继续持有到它退出。
        link.Dispose();
        link = null;
        (leaving, guest) = (guest, null);
        // 房间里还有其他局域网玩家时保留。
        if (ownsRoom && PlayerManager.Peers.Count <= 1) GameSession.Stop();
        SplitWindow.SetStyle(window, restoreStyle);
        Screen.SetResolution(restore.Width, restore.Height, restore.Mode, 0);
        InGameConsole.ShowPassive(TextId.SplitStopped.Get());
    }

    public static void Swap()
    {
        Swapped = !Swapped;
        if (Active) ApplyLayout();
    }

    public static void Update()
    {
        if (!Active) return;
        if (guest is { HasExited: true }) { Stop(); return; }
        bool minimized = SplitWindow.IsMinimized(window);
        link.State.Minimized = minimized ? 1 : 0;
        if (!minimized)
        {
            var current = SplitWindow.Area(window);
            var (x, width) = Half(!Swapped);
            if (current.Left != x || current.Top != area.Top || current.Width != width || current.Height != area.Height) ApplyLayout();
        }
        // 2P 启动时创建的窗口会抢到前台，此时它的模组还没有加载，由 1P 取回。
        if (guest != null && SplitWindow.IsForegroundProcess(guest.Id)) SplitWindow.Focus(window);
        bool foreground = SplitWindow.IsForeground(window);
        if (foreground && !wasForeground) link.State.RaiseSequence++;
        wasForeground = foreground;
        SplitInput.UpdateHost(foreground);
    }

    private static IEnumerator Launch(string root, int slot, SplitLink.Launch launch)
    {
        ApplyLayout();
        // 上一个 2P 进程退出前仍占用存档目录和单实例互斥量。
        float deadline = Time.realtimeSinceStartup + QuitTimeout;
        while (leaving is { HasExited: false })
        {
            if (Time.realtimeSinceStartup > deadline) leaving.Kill();
            yield return null;
        }
        leaving = null;
        if (!Active) yield break;
        var saves = Task.Run(() => PrepareSaves(root, slot));
        while (!saves.IsCompleted) yield return null;
        if (!Active) yield break;
        if (!saves.IsCompletedSuccessfully)
        {
            Log.Error($"Failed to prepare saves for the split screen guest: {saves.Exception?.GetBaseException()}");
            Stop();
            yield break;
        }
        guest = Process.Start(GuestProcess(root, launch));
        Log.Message($"Split screen guest process {guest?.Id}");
        InGameConsole.ShowPassive(TextId.SplitStarted.Get());
        SplitInput.BeginHost(link);
    }

    /// <summary>slot 不为 -1 时把 1P 的这个存档复制为 2P 的新进度。2P 存档面板里只有自己的存档。</summary>
    private static void PrepareSaves(string root, int slot)
    {
        var target = SplitGuest.DataPath(root);
        if (slot != -1)
        {
            if (HasSaves(target)) Directory.Move(target, $"{target}.{DateTime.Now:yyyyMMdd-HHmmss}");
            else if (Directory.Exists(target)) Directory.Delete(target, true);
            Directory.CreateDirectory(SaveFolder(target));
            File.Copy(SavePath(root, slot), SavePath(target, slot));
            SplitGuest.WriteLastSlot(target, slot);
            var binding = Path.Combine(root, "Memory", "Mystia.binding");
            if (File.Exists(binding)) File.Copy(binding, Path.Combine(target, "Memory", "Mystia.binding"));
        }
        var settingPath = Path.Combine(target, "Memory", "Mystia.setting");
        bool first = !File.Exists(settingPath);
        var settings = JsonNode.Parse(File.ReadAllText(first ? Path.Combine(root, "Memory", "Mystia.setting") : settingPath));
        if (first) settings["MusicVol"] = 0f;   // 两个窗口同时放音乐会错位重叠
        settings["RunInBackground"] = true;
        settings["FullScreenMode"] = (int)FullScreenMode.Windowed;
        File.WriteAllText(settingPath, settings.ToJsonString());
    }

    private static string SaveFolder(string root) => Path.Combine(root, "Memory", "Save", "BetaV9");
    private static string SavePath(string root, int slot) => Path.Combine(SaveFolder(root), $"Mystia#{slot}.memory");
    private static bool HasSaves(string root) =>
        Directory.Exists(SaveFolder(root)) && Directory.EnumerateFiles(SaveFolder(root), "Mystia#*.memory").Any();

    private static ProcessStartInfo GuestProcess(string root, SplitLink.Launch launch)
    {
        // Unity 的单实例互斥量由可执行文件路径生成且区分大小写，换一种大小写即可再开一个，不需要改动游戏文件。
        var name = Path.GetFileName(Paths.ExecutablePath);
        var alias = name == name.ToLowerInvariant() ? name.ToUpperInvariant() : name.ToLowerInvariant();
        var info = new ProcessStartInfo(Path.Combine(Paths.GameRootPath, alias))
        {
            UseShellExecute = false,
            WorkingDirectory = Paths.GameRootPath,
        };
        foreach (var argument in new[]
        {
            "-screen-fullscreen", "0", "-popupwindow",
            "-screen-width", link.State.Width.ToString(), "-screen-height", link.State.Height.ToString(),
            "-logFile", Path.Combine(SplitGuest.DataPath(root), "Player.log"),
        }) info.ArgumentList.Add(argument);
        // Doorstop 用环境变量标记已注入，子进程继承后不会再加载模组。
        foreach (var key in info.Environment.Keys.Where(k => k.StartsWith("DOORSTOP_", StringComparison.OrdinalIgnoreCase)).ToArray())
            info.Environment.Remove(key);
        launch.Write(info.Environment);
        return info;
    }

    private static (int X, int Width) Half(bool left)
    {
        int width = area.Width / 2;
        return left ? (area.Left, width) : (area.Left + width, area.Width - width);
    }

    private static void ApplyLayout()
    {
        var (x, width) = Half(!Swapped);
        if (Screen.width != width || Screen.height != area.Height || Screen.fullScreenMode != FullScreenMode.Windowed)
            Screen.SetResolution(width, area.Height, FullScreenMode.Windowed, 0);
        SplitWindow.SetBorderless(window);
        SplitWindow.Place(window, x, area.Top, width, area.Height);
        var (guestX, guestWidth) = Half(Swapped);
        (link.State.X, link.State.Y, link.State.Width, link.State.Height) = (guestX, area.Top, guestWidth, area.Height);
    }
}
