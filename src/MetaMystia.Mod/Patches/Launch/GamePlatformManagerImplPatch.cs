using HarmonyLib;

using GamePlatform.MonoScripts;

using MetaMystia.SplitScreen;

namespace MetaMystia.Patch;

[HarmonyPatch(typeof(GamePlatform.MonoScripts.GamePlatformManagerImpl))]
public class GamePlatformManagerImplPatch
{
    [HarmonyPatch(nameof(GamePlatformManagerImpl.OnAwake))]
    [HarmonyPostfix]
    public static void OnAwake_Postfix()
    {
        if (SplitGuest.Active) SplitGuest.IsolateSaves();
    }
}
