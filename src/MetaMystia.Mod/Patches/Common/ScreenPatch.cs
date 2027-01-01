using HarmonyLib;
using UnityEngine;

using MetaMystia.SplitScreen;

using static MetaMystia.Patch.HarmonyPrefixFlow;

namespace MetaMystia.Patch;

[HarmonyPatch(typeof(UnityEngine.Screen))]
public class ScreenPatch
{
    // 游戏只用这个重载设置分辨率；分屏期间窗口由模组排布，调用带刷新率的重载。
    [HarmonyPatch(nameof(Screen.SetResolution), typeof(int), typeof(int), typeof(FullScreenMode))]
    [HarmonyPrefix]
    public static bool SetResolution_Prefix() => SplitHost.Active || SplitGuest.Active ? SkipOriginal : RunOriginal;
}
