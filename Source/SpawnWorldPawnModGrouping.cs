using System;
using FixedPawnGenerate;
using HarmonyLib;
using LudeonTK;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.FixedPawnGenerateDeveloperToolsPatch;

/// <summary>
/// Replaces the vanilla world-pawn debug selector with a one-page mod-grouped list.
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
    /// Toolbar entry point: world pawns and Fixed Pawn Generate definitions
    /// are displayed together without an intermediate type or mod selection page.
    /// </summary>
    internal static void Open()
    {
        List<SpawnPawnMenuEntry> entries = new();
        AddWorldPawnEntries(entries);
        AddFixedPawnEntries(entries);

        Find.WindowStack.Add(new Dialog_SpawnPawnMenu(
            entries,
            "LillyFPGen_SpawnPawnMenuHeader".Translate()));
    }

    /// <summary>
    /// Vanilla debug action: world pawns only, but all mod groups and pawn rows
    /// are visible on the same page.
    /// </summary>
    internal static void OpenWorldPawns()
    {
        List<SpawnPawnMenuEntry> entries = new();
        AddWorldPawnEntries(entries);

        Find.WindowStack.Add(new Dialog_SpawnPawnMenu(entries, "World pawns by mod"));
    }

    private static void AddWorldPawnEntries(List<SpawnPawnMenuEntry> entries)
    {
        List<Pawn> worldPawns = Find.WorldPawns.AllPawnsAlive
            .Where(pawn => pawn != null)
            .ToList();

        if (worldPawns.Count == 0)
        {
            entries.Add(SpawnPawnMenuEntry.Information(
                "LillyFPGen_NoLivingWorldPawns".Translate()));
            return;
        }

        foreach (IGrouping<ModContentPack?, Pawn> group in worldPawns
            .GroupBy(GetSourceMod)
            .OrderBy(group => group.Key?.Name ?? "Unknown mod", StringComparer.OrdinalIgnoreCase)
            .ThenBy(group => group.Key?.PackageId ?? string.Empty, StringComparer.OrdinalIgnoreCase))
        {
            List<Pawn> pawnsForMod = group
                .OrderBy(GetPawnSortLabel, StringComparer.OrdinalIgnoreCase)
                .ToList();

            entries.Add(SpawnPawnMenuEntry.Header(
                "LillyFPGen_WorldPawnModHeader".Translate(GetModLabel(group.Key))));

            foreach (Pawn pawn in pawnsForMod)
            {
                entries.Add(SpawnPawnMenuEntry.Action(
                    GetPawnSortLabel(pawn),
                    () => OpenPawnKindMods(pawn)));
            }
        }
    }

    /// <summary>
    /// Uses Fixed Pawn Generate's resolved DefDatabase. Abstract XML parent
    /// templates are not entries in AllDefs and are therefore not listed.
    /// </summary>
    private static void AddFixedPawnEntries(List<SpawnPawnMenuEntry> entries)
    {
        List<FixedPawnDef> fixedPawnDefs = DefDatabase<FixedPawnDef>.AllDefs.ToList();

        if (fixedPawnDefs.Count == 0)
        {
            entries.Add(SpawnPawnMenuEntry.Information(
                "LillyFPGen_NoFixedPawnDefs".Translate()));
            return;
        }

        foreach (IGrouping<ModContentPack?, FixedPawnDef> group in fixedPawnDefs
            .GroupBy(def => def.modContentPack)
            .OrderBy(group => group.Key?.Name ?? "Unknown mod", StringComparer.OrdinalIgnoreCase)
            .ThenBy(group => group.Key?.PackageId ?? string.Empty, StringComparer.OrdinalIgnoreCase))
        {
            List<FixedPawnDef> defsForMod = group
                .OrderBy(def => def.defName, StringComparer.OrdinalIgnoreCase)
                .ToList();

            entries.Add(SpawnPawnMenuEntry.Header(
                "LillyFPGen_FixedPawnModHeader".Translate(GetModLabel(group.Key))));

            foreach (FixedPawnDef def in defsForMod)
            {
                entries.Add(SpawnPawnMenuEntry.Tool(
                    def.isUnique ? $"{def.defName} ★" : def.defName,
                    () => GenerateAndPlaceFixedPawn(def)));
            }
        }
    }

    /// <summary>
    /// Mirrors Fixed Pawn Generate's own FPG: Spawn fixed pawn debug action.
    /// </summary>
    private static void GenerateAndPlaceFixedPawn(FixedPawnDef def)
    {
        Pawn pawn = FixedPawnUtility.GenerateFixedPawnWithDef(def);
        if (pawn != null)
        {
            GenPlace.TryPlaceThing(pawn, UI.MouseCell(), Find.CurrentMap, ThingPlaceMode.Near);
        }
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
        // Preserve the vanilla SpawnWorldPawn generation/redressing request and map-tool behavior.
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

    private sealed class SpawnPawnMenuEntry
    {
        private SpawnPawnMenuEntry(string label, EntryKind kind, Action? action = null)
        {
            Label = label;
            Kind = kind;
            Method = action;
        }

        internal string Label { get; }
        internal EntryKind Kind { get; }
        internal Action? Method { get; }

        internal static SpawnPawnMenuEntry Header(string label) =>
            new(label, EntryKind.Header);

        internal static SpawnPawnMenuEntry Information(string label) =>
            new(label, EntryKind.Information);

        internal static SpawnPawnMenuEntry Action(string label, Action action) =>
            new(label, EntryKind.Action, action);

        internal static SpawnPawnMenuEntry Tool(string label, Action action) =>
            new(label, EntryKind.Tool, action);
    }

    private enum EntryKind
    {
        Header,
        Information,
        Action,
        Tool
    }

    /// <summary>
    /// Draws mod headings as labels (not clickable rows) and the pawn entries
    /// directly below them in one searchable, scrollable debug window.
    /// </summary>
    private sealed class Dialog_SpawnPawnMenu : Dialog_DebugOptionLister
    {
        private readonly List<SpawnPawnMenuEntry> entries;
        private readonly string title;

        internal Dialog_SpawnPawnMenu(List<SpawnPawnMenuEntry> entries, string title)
        {
            this.entries = entries;
            this.title = title;
        }

        // DoWindowContents owns all drawing for this window. The abstract
        // lister hook is still required by Dialog_DebugOptionLister's contract.
        protected override void DoListingItems(Rect inRect, float columnWidth)
        {
        }

        /// <summary>
        /// Use one vertical column with an explicitly sized scroll view.
        /// The vanilla lister distributes rows across columns and can clip the
        /// last entries when the combined list becomes long.
        /// </summary>
        public override void DoWindowContents(Rect inRect)
        {
            GUI.SetNextControlName("DebugFilter");
            if (Event.current.type == EventType.keyDown &&
                (KeyBindingDefOf.Dev_ToggleDebugSettingsMenu.KeyDownEvent ||
                 KeyBindingDefOf.Dev_ToggleDebugActionsMenu.KeyDownEvent))
            {
                return;
            }

            filter = DevGUI.TextField(new Rect(0f, 0f, 200f, 30f), filter);

            Rect outRect = new(inRect);
            outRect.yMin += 35f;

            float contentWidth = Mathf.Max(1f, outRect.width - 16f);
            List<SpawnPawnMenuEntry> visibleEntries = GetVisibleEntries();
            float contentHeight = CalculateContentHeight(visibleEntries, contentWidth);

            Rect viewRect = new(
                0f,
                0f,
                contentWidth,
                Mathf.Max(outRect.height, contentHeight + 8f));

            DevGUI.BeginScrollView(outRect, ref scrollPosition, viewRect, true);
            try
            {
                float curY = 0f;

                Text.Font = GameFont.Small;
                Text.WordWrap = true;
                float titleHeight = Text.CalcHeight(title, contentWidth);
                DevGUI.Label(new Rect(0f, curY, contentWidth, titleHeight), title);
                curY += titleHeight + verticalSpacing;

                foreach (SpawnPawnMenuEntry entry in visibleEntries)
                {
                    switch (entry.Kind)
                    {
                        case EntryKind.Header:
                        {
                            Text.Font = GameFont.Small;
                            Text.WordWrap = true;
                            GUI.color = new Color(0.55f, 0.85f, 1f);

                            float height = Text.CalcHeight(entry.Label, contentWidth);
                            DevGUI.Label(new Rect(0f, curY, contentWidth, height), entry.Label);
                            curY += height + verticalSpacing;

                            GUI.color = Color.white;
                            break;
                        }

                        case EntryKind.Information:
                        {
                            Text.Font = GameFont.Small;
                            Text.WordWrap = true;
                            GUI.color = Color.gray;

                            float height = Text.CalcHeight(entry.Label, contentWidth);
                            DevGUI.Label(new Rect(0f, curY, contentWidth, height), entry.Label);
                            curY += height + verticalSpacing;

                            GUI.color = Color.white;
                            break;
                        }

                        case EntryKind.Action:
                        case EntryKind.Tool:
                        {
                            Text.Font = GameFont.Tiny;
                            bool oldWordWrap = Text.WordWrap;
                            Text.WordWrap = false;

                            Rect buttonRect = new(0f, curY, contentWidth, 22f);
                            bool clicked = DevGUI.ButtonText(
                                buttonRect,
                                "  " + entry.Label,
                                TextAnchor.MiddleLeft);

                            Text.WordWrap = oldWordWrap;
                            curY += 22f + verticalSpacing;

                            if (clicked)
                            {
                                Close(true);

                                if (entry.Kind == EntryKind.Action)
                                {
                                    entry.Method?.Invoke();
                                }
                                else
                                {
                                    DebugTools.curTool = new DebugTool(entry.Label, entry.Method!, null);
                                }

                                return;
                            }

                            break;
                        }
                    }
                }
            }
            finally
            {
                GUI.color = Color.white;
                DevGUI.EndScrollView();
            }
        }

        private List<SpawnPawnMenuEntry> GetVisibleEntries()
        {
            List<SpawnPawnMenuEntry> result = new();

            for (int i = 0; i < entries.Count; i++)
            {
                SpawnPawnMenuEntry entry = entries[i];

                if (entry.Kind == EntryKind.Header)
                {
                    if (HasVisibleChild(i) || FilterAllows(entry.Label))
                    {
                        result.Add(entry);
                    }
                }
                else if (FilterAllows(entry.Label))
                {
                    result.Add(entry);
                }
            }

            return result;
        }

        private bool HasVisibleChild(int headerIndex)
        {
            for (int i = headerIndex + 1; i < entries.Count; i++)
            {
                SpawnPawnMenuEntry entry = entries[i];
                if (entry.Kind == EntryKind.Header)
                {
                    break;
                }

                if ((entry.Kind is EntryKind.Action or EntryKind.Tool) &&
                    FilterAllows(entry.Label))
                {
                    return true;
                }
            }

            return false;
        }

        private float CalculateContentHeight(
            List<SpawnPawnMenuEntry> visibleEntries,
            float contentWidth)
        {
            float height = 0f;

            Text.Font = GameFont.Small;
            Text.WordWrap = true;
            float titleHeight = Text.CalcHeight(title, contentWidth);
            height += titleHeight + verticalSpacing;

            foreach (SpawnPawnMenuEntry entry in visibleEntries)
            {
                switch (entry.Kind)
                {
                    case EntryKind.Header:
                    case EntryKind.Information:
                        Text.Font = GameFont.Small;
                        Text.WordWrap = true;
                        height += Text.CalcHeight(entry.Label, contentWidth) + verticalSpacing;
                        break;

                    case EntryKind.Action:
                    case EntryKind.Tool:
                        height += 22f + verticalSpacing;
                        break;
                }
            }

            return height;
        }
    }
}
