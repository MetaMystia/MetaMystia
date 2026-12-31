using HarmonyLib;
using UnityEngine;

using MetaMystia.SplitScreen;

using static MetaMystia.Patch.HarmonyPrefixFlow;

namespace MetaMystia.Patch;

[HarmonyPatch(typeof(UnityEngine.PlayerPrefs))]
public class PlayerPrefsPatch
{
    // 注册表由两个进程共用，2P 存档时写入会改变 1P「继续」读取的存档。
    [HarmonyPatch(nameof(PlayerPrefs.SetInt))]
    [HarmonyPrefix]
    public static bool SetInt_Prefix() => SplitGuest.Active ? SkipOriginal : RunOriginal;
}
