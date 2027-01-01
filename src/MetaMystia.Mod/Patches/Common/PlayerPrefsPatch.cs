using HarmonyLib;
using UnityEngine;

using MetaMystia.SplitScreen;

using static MetaMystia.Patch.HarmonyPrefixFlow;

namespace MetaMystia.Patch;

/// <summary>注册表由分屏的两个进程共用，2P 存档时写入会改变 1P「继续」读取的存档，因此 2P 单独记录。</summary>
[HarmonyPatch(typeof(UnityEngine.PlayerPrefs))]
public class PlayerPrefsPatch
{
    [HarmonyPatch(nameof(PlayerPrefs.SetInt))]
    [HarmonyPrefix]
    public static bool SetInt_Prefix(string key, int value)
    {
        if (!SplitGuest.Active) return RunOriginal;
        if (key == SplitGuest.LastSlotKey) SplitGuest.WriteLastSlot(SplitGuest.DataPath(Application.persistentDataPath), value);
        return SkipOriginal;
    }

    [HarmonyPatch(nameof(PlayerPrefs.GetInt), typeof(string), typeof(int))]
    [HarmonyPostfix]
    public static void GetInt_Postfix(string key, ref int __result)
    {
        if (SplitGuest.Active && key == SplitGuest.LastSlotKey) __result = SplitGuest.ReadLastSlot(__result);
    }
}
