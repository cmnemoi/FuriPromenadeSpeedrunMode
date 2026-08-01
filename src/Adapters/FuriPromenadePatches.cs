using HarmonyLib;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PromenadeSpeedrunMode;

internal static class PromenadeDifficultyButton
{
    private const string LocalizationId = "UI_GAMESLOT_DIFFICULTY_0";

    internal static bool Add(UIMenuGroup menu, string buttonName, UnityAction selectDifficulty)
    {
        Transform template = menu._firstSelectable.transform;
        Transform parent = template.parent;
        if (parent.Find(buttonName) != null)
            return false;

        GameObject easyObject = UnityEngine.Object.Instantiate(template.gameObject, parent);
        easyObject.name = buttonName;
        easyObject.transform.SetSiblingIndex(template.GetSiblingIndex());

        Button easyButton = easyObject.GetComponent<Button>();
        easyButton.onClick.AddListener(selectDifficulty);
        UILocalizeText label = easyObject.GetComponentInChildren<UILocalizeText>(true);
        label.ChangeID(LocalizationId);
        label.enabled = false;
        Text text = label.GetComponent<Text>();
        text.text = text.text.ToUpperInvariant();
        menu._firstSelectable = easyButton;
        return true;
    }
}

internal static class PromenadeRunContext
{
    internal static bool IsActive(GlobalGameManager manager)
    {
        return PromenadeRunActivation.IsActive(
            manager != null,
            manager != null && manager.CurrentGameMode == GameMode.Speedrun,
            manager != null && manager.CurrentGameData != null,
            manager != null && manager.CurrentGameData != null
                && manager.CurrentGameData._gameDifficulty == GameDifficulty.Easy);
    }

    // @spec promenade-records::active-run-only
    internal static bool IsActive(GameDifficulty difficulty)
    {
        return difficulty == GameDifficulty.Easy
            && UnitySingleton<GlobalGameManager>.IsAvailable()
            && IsActive(UnitySingleton<GlobalGameManager>.Instance);
    }

    internal static bool IsCurrentGameplayRunActive()
    {
        return UnitySingleton<GlobalGameManager>.IsAvailable()
            && UnitySingleton<GlobalGameManager>.Instance.GlobalGameState != GlobalGameState.MainMenu
            && IsActive(UnitySingleton<GlobalGameManager>.Instance);
    }
}

[HarmonyPatch(typeof(GameManager), nameof(GameManager.IsSafeModeActive), MethodType.Setter)]
internal static class PromenadeSafeModePatch
{
    // @spec promenade-records::safe-mode-disabled
    private static void Prefix(ref bool value)
    {
        value = PromenadeSafeModePolicy.FilterSafeModeActive(
            value,
            PromenadeRunContext.IsCurrentGameplayRunActive());
    }
}

[HarmonyPatch(typeof(Pawn), nameof(Pawn.godMode), MethodType.Setter)]
internal static class PromenadeGodModePatch
{
    // @spec promenade-records::safe-mode-disabled
    private static void Prefix(Pawn __instance, ref bool value)
    {
        value = PromenadeSafeModePolicy.FilterGodMode(
            value,
            __instance.IsPlayer(),
            PromenadeRunContext.IsCurrentGameplayRunActive());
    }
}

[HarmonyPatch(typeof(OptionsMenu), "OnEnable")]
internal static class PromenadeSafeModeOptionPatch
{
    // @spec promenade-records::safe-mode-disabled
    private static void Postfix(OptionsMenu __instance)
    {
        if (__instance._safeModeButton != null)
        {
            __instance._safeModeButton.SetActive(PromenadeSafeModePolicy.ShouldShowOption(
                PromenadeRunContext.IsCurrentGameplayRunActive()));
        }
    }
}

[HarmonyPatch(typeof(ExtraMenu), nameof(ExtraMenu.OpenSpeedrunMenu))]
internal static class SpeedrunDifficultyMenuPatch
{
    private static void Prefix(ExtraMenu __instance)
    {
        if (PromenadeDifficultyButton.Add(
            __instance._speedrunDifficultyMenu,
            "PromenadeSpeedrunButton",
            () => __instance._speedrunMenu.GetComponent<SpeedrunMenu>().SetDifficulty(GameDifficulty.Easy.ToString())))
            Plugin.Log.LogInfo("Promenade difficulty added to the speedrun menu.");
    }
}

[HarmonyPatch(typeof(ExtraMenu), nameof(ExtraMenu.OpenPracticeMenu))]
internal static class PracticeDifficultyMenuPatch
{
    private static void Prefix(ExtraMenu __instance)
    {
        PracticeMenu practiceMenu = __instance._practiceMenuHandler._selectLevelMenu.GetComponent<PracticeMenu>();
        if (PromenadeDifficultyButton.Add(
            __instance._practiceMenuHandler._selectDifficultyMenu,
            "PromenadePracticeButton",
            () => practiceMenu.SetDifficulty(GameDifficulty.Easy.ToString())))
            Plugin.Log.LogInfo("Promenade difficulty added to the practice menu.");
    }
}

[HarmonyPatch(typeof(PracticeMenu), nameof(PracticeMenu.SetDifficulty), typeof(string))]
internal static class PracticeDifficultyLabelPatch
{
    private static void Postfix(PracticeMenu __instance)
    {
        if (__instance.CurrentDifficulty == GameDifficulty.Easy)
            __instance._difficultyText.ChangeID("UI_GAMESLOT_DIFFICULTY_0");
    }
}

[HarmonyPatch(
    typeof(GameRanking),
    MethodType.Constructor,
    typeof(Statistics),
    typeof(string),
    typeof(GameDifficulty))]
internal static class EasyPracticeRankingPatch
{
    private static void Prefix(ref GameDifficulty difficulty)
    {
        if (difficulty == GameDifficulty.Easy)
            difficulty = GameDifficulty.Medium;
    }
}

[HarmonyPatch(typeof(GlobalGameManager), nameof(GlobalGameManager.GoToNextLevel))]
internal static class EasySpeedrunLevelOrderPatch
{
    private static void Prefix(GlobalGameManager __instance, out bool __state)
    {
        __state = PromenadeRunContext.IsActive(__instance);
        if (__state)
            __instance.CurrentGameData._gameDifficulty = GameDifficulty.Medium;
    }

    private static void Postfix(GlobalGameManager __instance, bool __state)
    {
        if (__state)
            __instance.CurrentGameData._gameDifficulty = GameDifficulty.Easy;
    }
}

[HarmonyPatch(typeof(EndLevelSpeedrun), nameof(EndLevelSpeedrun.Open))]
internal static class EasySpeedrunFinalButtonPatch
{
    private static void Postfix(EndLevelSpeedrun __instance)
    {
        GameDataInfo game = UnitySingleton<GlobalGameManager>.Instance.CurrentGameData;
        if (game._gameDifficulty == GameDifficulty.Easy && game._currentLevel == "MOTHERSHIP")
            __instance.GetComponent<UIMenuGroup>().overrideSubmitTextId = "UI_SPEEDRUN_FINAL";
    }
}

[HarmonyPatch(typeof(GlobalGameManager), nameof(GlobalGameManager.TryToReportEndSpeedRunScores))]
internal static class EasySpeedrunLeaderboardPatch
{
    private static bool Prefix(GlobalGameManager __instance)
    {
        if (__instance.CurrentGameData._gameDifficulty != GameDifficulty.Easy)
            return true;

        GameEventManager.ReportScoreSuccess();
        return false;
    }
}

[HarmonyPatch(typeof(FinalSpeedrunMenu), "Start")]
internal static class EasySpeedrunSubmissionStatusPatch
{
    private const string LocalizationId = "PROMENADE_LEADERBOARD_DISABLED";

    private static void Postfix(FinalSpeedrunMenu __instance)
    {
        if (UnitySingleton<GlobalGameManager>.Instance.CurrentGameData._gameDifficulty != GameDifficulty.Easy
            || __instance._scoreSubmissionStateText == null)
            return;

        LocalizationManager localization = UnitySingleton<LocalizationManager>.Instance;
        localization._textsData[LocalizationId] = new Dictionary<string, string>
        {
            ["EN"] = "PROMENADE - LEADERBOARD DISABLED",
            ["FR"] = "PROMENADE - CLASSEMENT DÉSACTIVÉ",
            ["DE"] = "PROMENADE - BESTENLISTE DEAKTIVIERT",
            ["RU"] = "PROMENADE - ТАБЛИЦА ЛИДЕРОВ ОТКЛЮЧЕНА",
            ["IT"] = "PROMENADE - CLASSIFICA DISATTIVATA",
            ["ES"] = "PROMENADE - CLASIFICACIÓN DESACTIVADA",
            ["PTBR"] = "PROMENADE - RANKING DESATIVADO",
            ["ZH_HANS"] = "PROMENADE - 排行榜已禁用",
            ["PO"] = "PROMENADE - TABELA WYNIKÓW WYŁĄCZONA",
            ["KO"] = "PROMENADE - 순위표 비활성화",
            ["JA"] = "PROMENADE - ランキング無効"
        };
        __instance._scoreSubmissionStateText.ChangeID(LocalizationId);
    }
}

[HarmonyPatch(typeof(GlobalGameManager), nameof(GlobalGameManager.FinishSpeedrun))]
internal static class EasySpeedrunRankingMenuPatch
{
    private static void Postfix(GlobalGameManager __instance)
    {
        if (__instance.CurrentGameData._gameDifficulty == GameDifficulty.Easy)
        {
            FirstMenu._openRanking = false;
            RankingsMenu._openFurierRankings = false;
            RankingsMenu._openOnnamushaRankings = false;
        }
    }
}

[HarmonyPatch(typeof(GlobalGameManager), nameof(GlobalGameManager.FinishStory), typeof(GameEnding))]
internal static class PromenadeFinishStoryPatch
{
    // @spec promenade-records::safe-persistence
    private static void Prefix(GlobalGameManager __instance)
    {
        if (!PromenadeRunContext.IsActive(__instance))
            return;

        try
        {
            GameDataInfo game = __instance.CurrentGameData;
            Plugin.RecordRun.Execute(
                FuriSpeedrunDataAdapter.ToCharacter(game._onnamusha),
                FuriSpeedrunDataAdapter.FromFuri(game._currentSpeedrunData));
        }
        catch (Exception exception)
        {
            Plugin.Log.LogError("Could not record completed Promenade speedrun: " + exception);
        }
    }
}

[HarmonyPatch(typeof(GlobalGameDataInfo), nameof(GlobalGameDataInfo.HasSpeedrunDifficulty))]
internal static class PromenadeHasSpeedrunPatch
{
    private static bool Prefix(GameDifficulty gameDifficulty, bool onnamusha, ref bool __result)
    {
        if (!PromenadeRunContext.IsActive(gameDifficulty))
            return true;

        __result = Plugin.FindBest.Execute(FuriSpeedrunDataAdapter.ToCharacter(onnamusha)) != null;
        return false;
    }
}

[HarmonyPatch(typeof(GlobalGameDataInfo), nameof(GlobalGameDataInfo.GetSpeedrun))]
internal static class PromenadeGetSpeedrunPatch
{
    private static bool Prefix(GameDifficulty gameDifficulty, bool onnamusha, ref GlobalSpeedrunData __result)
    {
        if (!PromenadeRunContext.IsActive(gameDifficulty))
            return true;

        PromenadeRun? run = Plugin.FindBest.Execute(FuriSpeedrunDataAdapter.ToCharacter(onnamusha));
        __result = run == null ? new GlobalSpeedrunData() : FuriSpeedrunDataAdapter.ToFuri(run);
        return false;
    }
}
