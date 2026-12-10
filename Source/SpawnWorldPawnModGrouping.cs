using FixedPawnGenerate;
using HarmonyLib;
using LudeonTK;
using RimWorld;
using Verse;

namespace Lilly.FixedPawnGenerateDeveloperToolsPatch;

/// <summary>
/// Replaces the vanilla world-pawn debug selector with the existing mod-grouped selector.
/// </summary>
[HarmonyPatch(typeof(DebugToolsSpawning), "SpawnWorldPawn")]
internal static class Patch_SpawnWorldPawn
{
    private static bool Prefix()
    {
        SpawnWorldPawnModGrouping.OpenWorldPawns();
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
    /// <summary>
    /// Entry point for the developer-toolbar icon. It offers both the vanilla
    /// world-pawn flow and Fixed Pawn Generate's registered FixedPawnDefs.
    /// </summary>
    internal static void Open()
    {
        List<DebugMenuOption> options =
        [
            new(
                "LillyFPGen_SpawnWorldPawnsOption".Translate(),
                DebugMenuOptionMode.Action,
                OpenWorldPawns),
            new(
                "LillyFPGen_SpawnFixedPawnsOption".Translate(),
                DebugMenuOptionMode.Action,
                OpenFixedPawnMods)
        ];

        Find.WindowStack.Add(new Dialog_DebugOptionListLister(
            options,
            "LillyFPGen_SpawnPawnMenuHeader".Translate()));
    }

    /// <summary>
    /// Preserves the vanilla Spawn world pawn menu behavior.
    /// </summary>
    internal static void OpenWorldPawns()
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

    /// <summary>
    /// Reads resolved FixedPawnDef entries from Fixed Pawn Generate itself.
    /// Abstract XML parent templates are not entries in DefDatabase.AllDefs.
    /// </summary>
    private static void OpenFixedPawnMods()
    {
        List<FixedPawnDef> fixedPawnDefs = DefDatabase<FixedPawnDef>.AllDefs
            .ToList();

        if (fixedPawnDefs.Count == 0)
        {
            Find.WindowStack.Add(new Dialog_DebugOptionListLister(
                new List<DebugMenuOption>
                {
                    new(
                        "LillyFPGen_NoFixedPawnDefs".Translate(),
                        DebugMenuOptionMode.Action,
                        () => { })
                },
                "LillyFPGen_FixedPawnModsHeader".Translate()));
            return;
        }

        List<DebugMenuOption> modOptions = fixedPawnDefs
            .GroupBy(def => def.modContentPack)
            .OrderBy(group => group.Key?.Name ?? "Unknown mod", StringComparer.OrdinalIgnoreCase)
            .ThenBy(group => group.Key?.PackageId ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .Select(group =>
            {
                List<FixedPawnDef> defsForMod = group
                    .OrderBy(def => def.defName, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                string modLabel = GetModLabel(group.Key);

                return new DebugMenuOption(
                    $"{modLabel} ({defsForMod.Count})",
                    DebugMenuOptionMode.Action,
                    () => OpenFixedPawnsForMod(defsForMod, modLabel));
            })
            .ToList();

        Find.WindowStack.Add(new Dialog_DebugOptionListLister(
            modOptions,
            "LillyFPGen_FixedPawnModsHeader".Translate()));
    }

    private static void OpenFixedPawnsForMod(List<FixedPawnDef> defs, string modLabel)
    {
        List<DebugMenuOption> defOptions = defs
            .OrderBy(def => def.defName, StringComparer.OrdinalIgnoreCase)
            .Select(def => new DebugMenuOption(
                def.isUnique ? $"{def.defName} ★" : def.defName,
                DebugMenuOptionMode.Tool,
                () => GenerateAndPlaceFixedPawn(def)))
            .ToList();

        Find.WindowStack.Add(new Dialog_DebugOptionListLister(
            defOptions,
            "LillyFPGen_FixedPawnsForModHeader".Translate(modLabel)));
    }

    /// <summary>
    /// Mirrors Fixed Pawn Generate's own FPG: Spawn fixed pawn debug action:
    /// GenerateFixedPawnWithDef, followed by GenPlace.TryPlaceThing.
    /// </summary>
    private static void GenerateAndPlaceFixedPawn(FixedPawnDef def)
    {
        Pawn pawn = FixedPawnUtility.GenerateFixedPawnWithDef(def);
        if (pawn != null)
        {
            GenPlace.TryPlaceThing(pawn, UI.MouseCell(), Find.CurrentMap, ThingPlaceMode.Near);
        }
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
