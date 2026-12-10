using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace Lilly.FixedPawnGenerateDeveloperToolsPatch;

/// <summary>
/// Adds a dedicated icon to the vanilla developer toolbar. The button is added
/// to the same WidgetRow that the vanilla toolbar uses, so mods that move the
/// toolbar window (including Lilly Developer Tools Position) also move this
/// button and its hit area without any direct assembly dependency.
/// </summary>
[HarmonyPatch(typeof(DebugWindowsOpener), "DrawButtons")]
internal static class Patch_DeveloperToolbarSpawnWorldPawnButton
{
    private static readonly FieldInfo? WidgetRowField =
        AccessTools.Field(typeof(DebugWindowsOpener), "widgetRow");

    private static readonly FieldInfo? WidgetRowFinalXField =
        AccessTools.Field(typeof(DebugWindowsOpener), "widgetRowFinalX");

    private static readonly Texture2D SpawnWorldPawnIcon =
        ContentFinder<Texture2D>.Get("UI/Buttons/SpawnWorldPawn", true);

    private static void Postfix(DebugWindowsOpener __instance)
    {
        // World pawns can only be spawned onto an active map.
        if (!Prefs.DevMode || Current.ProgramState != ProgramState.Playing || Find.CurrentMap == null)
        {
            return;
        }

        if (WidgetRowField?.GetValue(__instance) is not WidgetRow widgetRow)
        {
            return;
        }

        if (widgetRow.ButtonIcon(
            SpawnWorldPawnIcon,
            "LillyFPGen_SpawnWorldPawnToolbarTooltip".Translate(),
            null,
            null,
            null,
            true,
            -1f))
        {
            SpawnWorldPawnModGrouping.Open();
        }

        // DrawButtons assigns this before Harmony postfixes run. Update it
        // after appending our icon so ImmediateWindow reserves enough width on
        // the next GUI pass and the added button is not clipped.
        WidgetRowFinalXField?.SetValue(__instance, widgetRow.FinalX);
    }
}
