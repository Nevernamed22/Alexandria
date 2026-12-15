using Dungeonator;
using HarmonyLib;
using MonoMod.Cil;
using Mono.Cecil.Cil;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using Alexandria.Misc;

using static Alexandria.DungeonAPI.DungeonFactory;
using static GlobalDungeonData; // ValidTilesets

namespace Alexandria.DungeonAPI
{
    /// <summary>An internal class handling patches for custom settings on MODDEDGEON floors</summary>
    [HarmonyPatch]
    internal static class ModdedgeonPatches
    {
        /// <summary>The DungeonFactoryData for the currently-active floor holding all of the custom MODDEDGEON settings.</summary>
        private static DungeonFactoryData DFD => DungeonFactory._CurrentDFD;

        private static List<AGDEnemyReplacementTier> _CachedVanillaEnemyReplacements = null;

        /// <summary>Prevent wall mimcs from spawning</summary>
        [HarmonyPatch(typeof(Dungeon), nameof(Dungeon.PlaceWallMimics))]
        [HarmonyPrefix]
        private static bool DungeonPlaceWallMimicsPrefix(Dungeon __instance)
        {
            return DFD == null || !DFD.preventWallMimics;
        }

        /// <summary>Prevent enemies from dropping casings or other rewards.</summary>
        [HarmonyPatch(typeof(AIActor), nameof(AIActor.HandleLootPinata))]
        [HarmonyPrefix]
        private static bool AIActorHandleLootPinataPrefix(AIActor __instance)
        {
            return DFD == null || !DFD.preventEnemyRewards;
        }

        /// <summary>Prevent room clear rewards from spawning.</summary>
        [HarmonyPatch(typeof(RoomHandler), nameof(RoomHandler.HandleRoomClearReward))]
        [HarmonyPrefix]
        private static bool RoomHandlerHandleRoomClearRewardPrefix(RoomHandler __instance)
        {
            return DFD == null || !DFD.preventRoomClearRewards;
        }

        /// <summary>Prevent any procedural room injections from happening.</summary>
        [HarmonyPatch(typeof(LoopFlowBuilder), nameof(LoopFlowBuilder.HandleNodeInjection), typeof(BuilderFlowNode), typeof(RuntimeInjectionMetadata), typeof(RuntimeInjectionFlags), typeof(FlowCompositeMetastructure))]
        [HarmonyPrefix]
        private static bool LoopFlowBuilderHandleNodeInjectionPrefix1(LoopFlowBuilder __instance, BuilderFlowNode root, RuntimeInjectionMetadata sourceMetadata, RuntimeInjectionFlags injectionFlags, FlowCompositeMetastructure metastructure)
        {
            return DFD == null || !DFD.preventProceduralRoomInjections;
        }

        /// <summary>Prevent any procedural room injections from happening.</summary>
        [HarmonyPatch(typeof(LoopFlowBuilder), nameof(LoopFlowBuilder.HandleNodeInjection), typeof(BuilderFlowNode), typeof(List<ProceduralFlowModifierData>), typeof(RuntimeInjectionFlags), typeof(FlowCompositeMetastructure))]
        [HarmonyPrefix]
        private static bool LoopFlowBuilderHandleNodeInjectionPrefix2(LoopFlowBuilder __instance, BuilderFlowNode root, List<ProceduralFlowModifierData> flowInjectionData, RuntimeInjectionFlags injectionFlags, FlowCompositeMetastructure metastructure)
        {
            return DFD == null || !DFD.preventProceduralRoomInjections;
        }

        /// <summary>Disable procedural teleporter generation.</summary>
        [HarmonyPatch(typeof(DungeonData), nameof(DungeonData.AddProceduralTeleporters))]
        [HarmonyPrefix]
        private static bool DungeonDataAddProceduralTeleportersPrefix(DungeonData __instance)
        {
            return DFD == null || !DFD.preventProceduralTeleporters;
        }

        /// <summary>Prevent the Rat from stealing items.</summary>
        [HarmonyPatch(typeof(PickupObject), nameof(PickupObject.ShouldBeTakenByRat))]
        [HarmonyPostfix]
        private static void PickupObjectShouldBeTakenByRatPostfix(PickupObject __instance, Vector2 point, ref bool __result)
        {
            if (__result && DFD != null && DFD.preventRatTheft)
                __result = false;
        }

        /// <summary>Sets up custom enemy injections for the current floor.</summary>
        [HarmonyPatch(typeof(Dungeon), nameof(Dungeon.HandleAGDInjection))]
        [HarmonyPrefix]
        private static void DungeonHandleAGDInjectionPrefix(Dungeon __instance)
        {
            if (DFD == null || DFD.customEnemyInjections == null || DFD.customEnemyInjections.Count == 0)
                return;
            _CachedVanillaEnemyReplacements = GameManager.Instance.EnemyReplacementTiers;
            GameManager.Instance.EnemyReplacementTiers = DFD.customEnemyInjections;
        }

        /// <summary>Restores vanilla enemy injections after the current floor's replacements have been done.</summary>
        [HarmonyPatch(typeof(Dungeon), nameof(Dungeon.HandleAGDInjection))]
        [HarmonyPostfix]
        private static void DungeonHandleAGDInjectionPostfix(Dungeon __instance)
        {
            if (_CachedVanillaEnemyReplacements == null)
                return;
            GameManager.Instance.EnemyReplacementTiers = _CachedVanillaEnemyReplacements;
            _CachedVanillaEnemyReplacements = null;
        }

        /// <summary>Don't show stuff on the main map.</summary>
        [HarmonyPatch(typeof(Minimap), nameof(Minimap.ToggleMinimap))]
        [HarmonyPostfix]
        private static void MinimapToggleMinimapPostfix(Minimap __instance)
        {
            if (DFD != null && DFD.disableMap)
                __instance.cameraRef.cullingMask = 0;
        }

        /// <summary>Disable the minimap.</summary>
        [HarmonyPatch(typeof(Minimap), nameof(Minimap.MinimapMode), MethodType.Getter)]
        [HarmonyPostfix]
        private static void MinimapMinimapModePostfix(Minimap __instance, ref Minimap.MinimapDisplayMode __result)
        {
            if (DFD != null && DFD.disableMinimap)
                __result = Minimap.MinimapDisplayMode.NEVER;
        }

        /// <summary>Enable loading custom BossFloorEntries for modded floors.</summary>
        [HarmonyPatch(typeof(BossManager), nameof(BossManager.GetBossDataForFloor))]
        [HarmonyPostfix]
        private static void BossManagerGetBossDataForFloorPostfix(Dungeon __instance, ValidTilesets targetTileset, ref BossFloorEntry __result)
        {
            if (targetTileset == DungeonFactory.MODDEDGEON && DFD != null && DFD.customBossFloorEntry != null)
                __result = DFD.customBossFloorEntry;
        }

        /// <summary>Allow override bosses (e.g., Door Lord) on modded floors.</summary>
        [HarmonyPatch(typeof(OverrideBossFloorEntry), nameof(OverrideBossFloorEntry.GlobalPrereqsValid))]
        [HarmonyPrefix]
        private static void OverrideBossFloorEntryGlobalPrereqsValidPostfix(OverrideBossFloorEntry __instance, ref ValidTilesets targetTileset)
        {
            if (DFD != null && DFD.allowOverrideBosses)
                targetTileset = DungeonFactory.MODDEDGEON;
        }

        /// <summary>Allow modded floors to override the chances of Confirmed replacing random enemies.</summary>
        [HarmonyPatch(typeof(Dungeon), nameof(Dungeon.FloorReached))]
        [HarmonyILManipulator]
        private static void DungeonFloorReachedPatchIL(ILContext il)
        {
            ILCursor cursor = new ILCursor(il);
            if (!cursor.TryGotoNext(MoveType.After, instr => instr.MatchLdfld<RewardManager>(nameof(RewardManager.FacelessChancePerFloor))))
                return;
            cursor.CallPrivate(typeof(ModdedgeonPatches), nameof(GetOverrideConfirmedChance));
        }

        private static float GetOverrideConfirmedChance(float originalChance)
        {
          if (DFD != null && DFD.confirmedReplacementChance >= 0.0f)
            return Mathf.Min(DFD.confirmedReplacementChance, 1.0f);
          return originalChance;
        }
    }
}

