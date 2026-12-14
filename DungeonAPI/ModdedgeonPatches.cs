using Dungeonator;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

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

        /// <summary>Prevent the floor from randomly replacing enemies in rooms.</summary>
        [HarmonyPatch(typeof(Dungeon), nameof(Dungeon.HandleAGDInjection))]
        [HarmonyPrefix]
        private static bool DungeonHandleAGDInjectionPrefix(Dungeon __instance)
        {
            return DFD == null || !DFD.preventEnemyInjections;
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

    }
}

