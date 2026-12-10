using HarmonyLib;
using LudeonTK;
using RimWorld;
using Verse;

namespace Lilly.FixedPawnGenerateDeveloperToolsPatch;

/// <summary>
/// Replaces the vanilla world-pawn debug selector with a nested selector grouped
/// by the mod that supplied each pawn kind. The second stage is grouped again
/// by the mod that supplied the PawnKindDef being used to redress the pawn.
/// </summary>
[HarmonyPatch(typeof(DebugToolsSpawning), "SpawnWorldPawn")]
internal static class Patch_SpawnWorldPawn
{
    private static bool Prefix()
    {
        SpawnWorldPawnModGrouping.Open();
        return false;
    }
}

[StaticConstructorOnStartup]
internal static class PatchBootstrap
{
    static PatchBootstrap()
    {
        new Harmony("Lilly.FixedPawnGenerateDeveloperToolsPatch")
            .PatchAll(typeof(PatchBootstrap).Assembly);
    }
}

internal static class SpawnWorldPawnModGrouping
{
    internal static void Open()
    {
        List<Pawn> worldPawns = Find.WorldPawns.AllPawnsAlive
            .Where(pawn => pawn != null)
            .ToList();

        if (worldPawns.Count == 0)
        {
            Find.WindowStack.Add(new Dialog_DebugOptionListLister(
                new List<DebugMenuOption>
                {
                    new("No living world pawns", DebugMenuOptionMode.Action, () => { })
                },
                "World pawns by mod"));
            return;
        }

        List<DebugMenuOption> modOptions = worldPawns
            .GroupBy(GetSourceMod)
            .OrderBy(group => group.Key?.Name ?? "Unknown mod", StringComparer.OrdinalIgnoreCase)
            .ThenBy(group => group.Key?.PackageId ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .Select(group =>
            {
                List<Pawn> pawnsForMod = group
                    .OrderBy(GetPawnSortLabel, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                string modLabel = GetModLabel(group.Key);

                return new DebugMenuOption(
                    $"{modLabel} ({pawnsForMod.Count})",
                    DebugMenuOptionMode.Action,
                    () => OpenWorldPawnsForMod(pawnsForMod, modLabel));
            })
            .ToList();

        Find.WindowStack.Add(new Dialog_DebugOptionListLister(modOptions, "World pawns by mod"));
    }

    private static void OpenWorldPawnsForMod(List<Pawn> pawns, string modLabel)
    {
        List<DebugMenuOption> pawnOptions = pawns
            .Select(pawn => new DebugMenuOption(
                GetPawnSortLabel(pawn),
                DebugMenuOptionMode.Action,
                () => OpenPawnKindMods(pawn)))
            .ToList();

        Find.WindowStack.Add(new Dialog_DebugOptionListLister(
            pawnOptions,
            $"Select world pawn — {modLabel}"));
    }

    private static void OpenPawnKindMods(Pawn pawn)
    {
        List<PawnKindDef> matchingKinds = DefDatabase<PawnKindDef>.AllDefs
            .Where(kindDef => kindDef.race == pawn.def)
            .ToList();

        if (matchingKinds.Count == 0)
        {
            Find.WindowStack.Add(new Dialog_DebugOptionListLister(
                new List<DebugMenuOption>
                {
                    new("No matching PawnKindDefs", DebugMenuOptionMode.Action, () => { })
                },
                $"No pawn kinds found for {pawn.LabelShort}"));
            return;
        }

        List<DebugMenuOption> modOptions = matchingKinds
            .GroupBy(kindDef => kindDef.modContentPack)
            .OrderBy(group => group.Key?.Name ?? "Unknown mod", StringComparer.OrdinalIgnoreCase)
            .ThenBy(group => group.Key?.PackageId ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .Select(group =>
            {
                List<PawnKindDef> kindsForMod = group
                    .OrderBy(kindDef => kindDef.defName, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                string modLabel = GetModLabel(group.Key);

                return new DebugMenuOption(
                    $"{modLabel} ({kindsForMod.Count})",
                    DebugMenuOptionMode.Action,
                    () => OpenPawnKindsForMod(pawn, kindsForMod, modLabel));
            })
            .ToList();

        Find.WindowStack.Add(new Dialog_DebugOptionListLister(
            modOptions,
            $"Pawn kinds for {pawn.LabelShort} — grouped by mod"));
    }

    private static void OpenPawnKindsForMod(Pawn pawn, List<PawnKindDef> kinds, string modLabel)
    {
        List<DebugMenuOption> kindOptions = kinds
            .OrderBy(kindDef => kindDef.defName, StringComparer.OrdinalIgnoreCase)
            .Select(kindDef => new DebugMenuOption(
                $"{kindDef.defName} — {kindDef.LabelCap}",
                DebugMenuOptionMode.Tool,
                () => RedressAndSpawn(pawn, kindDef)))
            .ToList();

        Find.WindowStack.Add(new Dialog_DebugOptionListLister(
            kindOptions,
            $"Select pawn kind — {modLabel}"));
    }

    private static void RedressAndSpawn(Pawn pawn, PawnKindDef pawnKindDef)
    {
        // Keep the same generation/redressing request and map-tool behavior as
        // the vanilla SpawnWorldPawn action.
        PawnGenerationRequest request = new PawnGenerationRequest(
            pawnKindDef,
            pawn.Faction,
            PawnGenerationContext.NonPlayer,
            null,
            false,
            false,
            false,
            true,
            false,
            1f,
            false,
            true,
            false,
            true,
            true,
            false,
            false,
            false,
            false,
            0f,
            0f,
            null,
            1f,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            false,
            false,
            false,
            false,
            null,
            null,
            null,
            null,
            null,
            0f,
            DevelopmentalStage.Adult,
            null,
            null,
            null,
            false,
            false,
            false,
            -1,
            0,
            false);

        PawnGenerator.RedressPawn(pawn, request);
        GenSpawn.Spawn(pawn, UI.MouseCell(), Find.CurrentMap, WipeMode.Vanish);
        DebugTools.curTool = null;
    }

    private static ModContentPack? GetSourceMod(Pawn pawn)
    {
        // PawnKindDef is the most useful source: it identifies which mod
        // contributed this pawn kind, even when the race itself is vanilla.
        return pawn.kindDef?.modContentPack ?? pawn.def?.modContentPack;
    }

    private static string GetModLabel(ModContentPack? mod)
    {
        if (mod == null)
        {
            return "Unknown / unassigned mod";
        }

        string name = string.IsNullOrWhiteSpace(mod.Name) ? mod.FolderName : mod.Name;
        return $"{name} [{mod.PackageId}]";
    }

    private static string GetPawnSortLabel(Pawn pawn)
    {
        string? kindName = pawn.kindDef?.defName;
        if (string.IsNullOrWhiteSpace(kindName))
        {
            kindName = pawn.def?.defName ?? "Unknown race";
        }

        return $"{pawn.LabelShort} [{kindName}]";
    }
}
