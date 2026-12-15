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
    public static class DungeonFactory
    {
        /// <summary>Special tileset indicating a modded floor created by Floor API</summary>
        public const ValidTilesets MODDEDGEON = (ValidTilesets)(1 << 30); // (1 << 30) == 1073741824

        /// <summary>Internal variable holding the current floor's DungeonFactoryData, mostly for use by patches.</summary>
        internal static DungeonFactoryData _CurrentDFD = null;

        /// <summary>Variable holding the name of the currently-active custom dungeon, if registered.</summary>
        public static string CurrentDungeon => (_CurrentDFD != null) ? _CurrentDFD.dungeonKey : string.Empty;

        private static Dictionary<string, DungeonFactoryData> CustomRegisteredDungeons = new Dictionary<string, DungeonFactoryData>();

        /// <summary>
        /// Registers a new Dungeon level with Alexandria with the given DungeonData specification.
        /// </summary>
        public static DungeonFactoryData RegisterCustomDungeon(DungeonFactoryData newDungeon)
        {
            GameManager.Instance.customFloors.Add(newDungeon.levelDefinition); // TODO: unsure if this is necessary, figure out later
            CustomRegisteredDungeons.Add(newDungeon.dungeonKey, newDungeon);
            return newDungeon;
        }

        /// <summary>Returns the corresponding prefab name for a given vanilla Gungeon tileset.</summary>
        public static string PrefabNameForTileset(ValidTilesets tileset)
        {
          return tileset switch {
            ValidTilesets.CASTLEGEON    => "Base_Castle",
            ValidTilesets.GUNGEON       => "Base_Gungeon",
            ValidTilesets.MINEGEON      => "Base_Mines",
            ValidTilesets.CATACOMBGEON  => "Base_Catacombs",
            ValidTilesets.FORGEGEON     => "Base_Forge",
            ValidTilesets.SEWERGEON     => "Base_Sewer",
            ValidTilesets.CATHEDRALGEON => "Base_Cathedral",
            ValidTilesets.RATGEON       => "Base_ResourcefulRat",
            ValidTilesets.OFFICEGEON    => "Base_Nakatomi",
            ValidTilesets.HELLGEON      => "Base_BulletHell",
            _ => throw new ArgumentException($"PrefabNameForTileset() does not support {tileset}"),
          };
        }

        /// <summary>Returns the corresponding Dungeon for a given vanilla Gungeon tileset.</summary>
        public static Dungeon DungeonForTileset(ValidTilesets tileset)
        {
          return DungeonDatabase.GetOrLoadByName(PrefabNameForTileset(tileset));
        }

        /// <summary>Gets an indexed DungeonMaterial (room visual subtype) in a vanilla floor's list of roomMaterialDefinitions</summary>
        public static DungeonMaterial MaterialForDungeon(ValidTilesets tileset, int index)
        {
          Dungeon dungeon = DungeonForTileset(tileset);
          if (index >= 0 && index < dungeon.roomMaterialDefinitions.Length)
            return dungeon.roomMaterialDefinitions[index];
          ETGModConsole.Log($"room material definition {index} is invalid for tileset {tileset} (valid values are 0 to {dungeon.roomMaterialDefinitions.Length - 1})");
          return null;
        }

        public struct WeightedDungeonMaterial
        {
          public DungeonMaterial material;
          public float weight;

          public WeightedDungeonMaterial(DungeonMaterial material, float weight)
          {
              this.material = material;
              this.weight = weight;
          }
        }

        public class DungeonFactoryData
        {
            /// <summary>
            /// The key used to load the Dungeon.
            /// Standard vanilla names are formatted as 'base_level' for regular chambers or 'finalscenario_character' for pasts.
            /// EG; base_castle, finalscenario_robot, etc
            /// </summary>
            public string dungeonKey;
            /// <summary>The name of the level. Shown in the level loaded pop-up when entering the level.</summary>
            public string floorName;
            /// <summary>A shortened name for the level. Shown only on the death Ammonomicon page as the location if you die in this level.</summary>
            public string floorNameShort;
            /// <summary>The subtitle for the level. Shown in the level loaded pop-up when entering the level.</summary>
            public string levelSubtitle;
            /// <summary>Whether the level counts as a character's past for level override type purposes.</summary>
            public bool isPast;

            //Audio
            public string musicEventName;

            //Decoration
            public List<WeightedDungeonMaterial> dungeonMaterials;
            public bool generateLights = true;
            public Color? ambientLightColor;
            public Color? ambientLightColorTwo;
            public DustUpVFX customDustups;

            //Dungeon Flows
            public List<DungeonFlow> flows;

            //Other
            public int masterRoundID = -1;
            public bool stripPlayerOnArrival;
            public GameLevelDefinition levelDefinition;

            //Custom settings for modded floors
            /// <summary>
            /// Determines how "deep" the floor is in the Gungeon. Can be used for a variety of items / effects that check how far the player has progressed in a run.
            /// The default floorDepth of -1 automatically assigns a depth to the floor equal to (GameManager.Instance.nextLevelIndex - 0.5f);
            /// </summary>
            public float floorDepth = -1f;
            /// <summary>Determines the chance of a Confirmed replacing at least one enemy on the floor. A value less than 0 uses the base game's chance of 0.05.</summary>
            public float confirmedReplacementChance = -1f;
            /// <summary>If true, prevents Wall Mimics from spawning anywhere on the floor.</summary>
            public bool preventWallMimics;
            /// <summary>If true, prevents enemies from dropping casings or other rewards on death.</summary>
            public bool preventEnemyRewards;
            /// <summary>If true, prevents chests or pickups from spawning upon clearing a room.</summary>
            public bool preventRoomClearRewards;
            /// <summary>If true, prevents procedural room injections (e.g., shrine rooms) anywhere on the floor.</summary>
            public bool preventProceduralRoomInjections;
            /// <summary>If true, prevents teleporters from being procedurally placed anywhere on the floor (teleporters may still be manually placed).</summary>
            public bool preventProceduralTeleporters;
            /// <summary>If true, the Resourceful Rat will not attempt to steal any grounded items on the floor.</summary>
            public bool preventRatTheft;
            /// <summary>
            /// If true, the map screen will be completely black on this floor.
            /// As this just hides the map renderer without preventing, e.g., teleporter interactions, it is recommended to also set preventProceduralTeleporters when using this option.
            /// </summary>
            public bool disableMap;
            /// <summary>If true, the minimap will be permanently disabled on this floor.</summary>
            public bool disableMinimap;
            /// <summary>If true, allows override bosses on this floor (in vanilla Gungeon, this just means the Door Lord).</summary>
            public bool allowOverrideBosses;
            /// <summary>If non-null, uses a custom BossFloorEntry for this floor.</summary>
            public BossFloorEntry customBossFloorEntry;
            /// <summary>If non-null and non-empty, uses custom AGDEnemyReplacementTier injections for this floor.</summary>
            public List<AGDEnemyReplacementTier> customEnemyInjections;

            /// <summary>The vanilla Dungeon the custom Dungeon is based off of. Can be any of the 10 main, implemented Gungeon floor tilesets -- any unimplemeted or modded tileset will raise an exception.</summary>
            public GlobalDungeonData.ValidTilesets baseDungeon;

            /// <summary>The debug level passed to the FloorPlanner during startup.</summary>
            public int floorPlannerDebugLevel;

            /// <summary>A custom function for postprocessing the Dungeon returned by BuildLoadCustomDungeon().</summary>
            public Action<DungeonFactoryData, Dungeon> dungeonPostProcessor;

            /// <summary>A custom function for setting up a custom tileset</summary>
            public Action<FloorPlanner> floorPlanBuilder;

            /// <summary>The cached FloorPlanner for the Dungeon. For internal use only, do NOT make public.</summary>
            internal FloorPlanner _cachedFloorPlan;

            /// <summary>
            /// Creates a new DungeonData object. The constructor processes required fields directly, but additional fields can added via
            /// curly brace initialization. E.g., new DungeonData(mandatoryField1...){optionalField1 = ..., optionalField2 = ///};
            /// </summary>
            /// <param name="dungeonKey"><inheritdoc cref="dungeonKey" path="/summary"/></param>
            /// <param name="floorName"><inheritdoc cref="floorName" path="/summary"/></param>
            /// <param name="floorNameShort"><inheritdoc cref="floorNameShort" path="/summary"/></param>
            /// <param name="levelSubtitle"><inheritdoc cref="levelSubtitle" path="/summary"/></param>
            /// <param name="flows"><inheritdoc cref="flows" path="/summary"/></param>
            /// <param name="priceMultiplier">The floor's price multiplier for shop items.</param>
            /// <param name="enemyHealthMultiplier">The floor's health multiplier for enemies.</param>
            /// <param name="bossDpsCap">The floor's DPS cap for bosses.</param>
            /// <param name="baseDungeon"><inheritdoc cref="baseDungeon" path="/summary"/></param>
            /// <param name="floorPlanBuilder"><inheritdoc cref="floorPlanBuilder" path="/summary"/></param>
            public DungeonFactoryData(
              string dungeonKey,
              string floorName,
              string floorNameShort,
              string levelSubtitle,
              GlobalDungeonData.ValidTilesets baseDungeon,
              List<DungeonFlow> flows,
              float priceMultiplier,
              float enemyHealthMultiplier,
              float bossDpsCap,
              Action<FloorPlanner> floorPlanBuilder = null)
            {
              this.dungeonKey              = dungeonKey;
              this.floorName               = floorName;
              this.floorNameShort          = floorNameShort;
              this.levelSubtitle           = levelSubtitle;
              this.baseDungeon             = baseDungeon;
              this.flows                   = flows;
              this.floorPlanBuilder        = floorPlanBuilder;

              this.levelDefinition         = new GameLevelDefinition()
              {
                  dungeonSceneName           = dungeonKey, //this is the name we will use whenever we want to load our dungeons scene
                  dungeonPrefabPath          = dungeonKey, //this is what we will use when we want to acess our dungeon prefab
                  priceMultiplier            = priceMultiplier, //multiplies how much things cost in the shop
                  secretDoorHealthMultiplier = 1, //multiplies how much health secret room doors have, aka how many shots you will need to expose them
                  enemyHealthMultiplier      = enemyHealthMultiplier, //multiplies how much health enemies have
                  damageCap                  = 300, // damage cap for regular enemies
                  bossDpsCap                 = bossDpsCap, // damage cap for bosses
                  flowEntries                = new List<DungeonFlowLevelEntry>(0),
                  predefinedSeeds            = new List<int>(0)
              };
            }
        }

        /// <summary>Returns the depth of the current floor, representing how deep the player is into the Gungeon.</summary>
        public static float CurrentFloorDepth()
        {
          if (_CurrentDFD != null && _CurrentDFD.floorDepth >= 0)
              return _CurrentDFD.floorDepth;
          return GameManager.Instance.Dungeon.tileIndices.tilesetId switch {
              ValidTilesets.CASTLEGEON    => 1.0f,
              ValidTilesets.SEWERGEON     => 1.5f,
              ValidTilesets.GUNGEON       => 2.0f,
              ValidTilesets.CATHEDRALGEON => 2.5f,
              ValidTilesets.MINEGEON      => 3.0f,
              ValidTilesets.RATGEON       => 3.5f,
              ValidTilesets.CATACOMBGEON  => 4.0f,
              ValidTilesets.OFFICEGEON    => 4.5f,
              ValidTilesets.FORGEGEON     => 5.0f,
              ValidTilesets.HELLGEON      => 6.0f,
              _                           => GameManager.Instance.nextLevelIndex - 0.5f, // a sane default value for modded floors
          };
        }

        private static Dungeon BuildLoadCustomDungeon(DungeonFactoryData data, Dungeon templateDungeon)
        {
            Dungeon MinesDungeonPrefab = DungeonDatabase.GetOrLoadByName(PrefabNameForTileset(GlobalDungeonData.ValidTilesets.MINEGEON));

            templateDungeon.gameObject.name = data.dungeonKey;
            templateDungeon.contentSource = ContentSource.CONTENT_UPDATE_03;
            templateDungeon.DungeonSeed = 0;
            templateDungeon.DungeonFloorName = data.floorName;
            templateDungeon.DungeonShortName = data.floorNameShort;
            templateDungeon.DungeonFloorLevelTextOverride = data.levelSubtitle;
            templateDungeon.LevelOverrideType = GameManager.LevelOverrideState.NONE;
            templateDungeon.debugSettings = new DebugDungeonSettings()
            {
                RAPID_DEBUG_DUNGEON_ITERATION_SEEKER = false,
                RAPID_DEBUG_DUNGEON_ITERATION = false,
                RAPID_DEBUG_DUNGEON_COUNT = 5,

                GENERATION_VIEWER_MODE = false,
                FULL_MINIMAP_VISIBILITY = true,
                COOP_TEST = false,
                DISABLE_ENEMIES = false,
                DISABLE_LOOPS = true,
                DISABLE_SECRET_ROOM_COVERS = false,
                DISABLE_OUTLINES = false,
                WALLS_ARE_PITS = false
            };
            templateDungeon.ForceRegenerationOfCharacters = false;
            templateDungeon.ActuallyGenerateTilemap = true;

            templateDungeon.LevelOverrideType = data.isPast ? GameManager.LevelOverrideState.CHARACTER_PAST : GameManager.LevelOverrideState.NONE;

            TilemapDecoSettings deco = templateDungeon.decoSettings;
            deco.ambientLightColor = data.ambientLightColor ?? deco.ambientLightColor;
            deco.ambientLightColorTwo = data.ambientLightColorTwo ?? deco.ambientLightColorTwo;
            deco.generateLights = data.generateLights;

            //Dungeon Materials
            if (data.dungeonMaterials != null && data.dungeonMaterials.Count > 0)
            {
                List<DungeonMaterial> registeredMaterials = new List<DungeonMaterial>();
                List<WeightedInt> materialWeights = new List<WeightedInt>();
                int matIndex = 0;
                foreach(var weightedMat in data.dungeonMaterials)
                {
                    materialWeights.Add(new WeightedInt()
                    {
                        value = matIndex,
                        weight = weightedMat.weight,
                        annotation = $"{data.floorNameShort} Level Dungeon Material {matIndex}",
                        additionalPrerequisites = []
                    });
                    registeredMaterials.Add(weightedMat.material);
                    matIndex++;
                }
                templateDungeon.roomMaterialDefinitions = registeredMaterials.ToArray();
                WeightedIntCollection materialIntCollection = new WeightedIntCollection();
                materialIntCollection.elements = materialWeights/*.Where(m => m.weight > 0)*/.ToArray();
                deco.standardRoomVisualSubtypes = materialIntCollection;
            }

            //Dustup VFX
            if (DefaultDungeonDustUps == null)
            {
                DefaultDungeonDustUps = new DustUpVFX()
                {
                    runDustup = MinesDungeonPrefab.dungeonDustups.runDustup,
                    waterDustup = MinesDungeonPrefab.dungeonDustups.waterDustup,
                    additionalWaterDustup = MinesDungeonPrefab.dungeonDustups.additionalWaterDustup,
                    rollNorthDustup = MinesDungeonPrefab.dungeonDustups.rollNorthDustup,
                    rollNorthEastDustup = MinesDungeonPrefab.dungeonDustups.rollNorthEastDustup,
                    rollEastDustup = MinesDungeonPrefab.dungeonDustups.rollEastDustup,
                    rollSouthEastDustup = MinesDungeonPrefab.dungeonDustups.rollSouthEastDustup,
                    rollSouthDustup = MinesDungeonPrefab.dungeonDustups.rollSouthDustup,
                    rollSouthWestDustup = MinesDungeonPrefab.dungeonDustups.rollSouthWestDustup,
                    rollWestDustup = MinesDungeonPrefab.dungeonDustups.rollWestDustup,
                    rollNorthWestDustup = MinesDungeonPrefab.dungeonDustups.rollNorthWestDustup,
                    rollLandDustup = MinesDungeonPrefab.dungeonDustups.rollLandDustup
                };
            }
            templateDungeon.dungeonDustups = data.customDustups != null ? data.customDustups : DefaultDungeonDustUps;

            //Flows
            templateDungeon.PatternSettings = new SemioticDungeonGenSettings()
            {
                flows = data.flows,
                mandatoryExtraRooms = new List<ExtraIncludedRoomData>(0),
                optionalExtraRooms = new List<ExtraIncludedRoomData>(0),
                MAX_GENERATION_ATTEMPTS = 5,
                DEBUG_RENDER_CANVASES_SEPARATELY = false
            };

            //dungeon.stampData = DungeonStampDataSetup.InitCustomDungeonStampData();

            //Other
            templateDungeon.StripPlayerOnArrival = data.stripPlayerOnArrival;
            templateDungeon.BossMasteryTokenItemId = data.masterRoundID;
            templateDungeon.musicEventName = data.musicEventName;
            templateDungeon.SuppressEmergencyCrates = false;
            templateDungeon.SetTutorialFlag = false;
            templateDungeon.UsesOverrideTertiaryBossSets = false;
            templateDungeon.PlaceDoors = true;
            templateDungeon.UsesWallWarpWingDoors = false;
            templateDungeon.NormalRatGUID = string.Empty;
            templateDungeon.PlayerIsLight = false;
            templateDungeon.PlayerLightColor = Color.white;
            templateDungeon.PlayerLightIntensity = 4;
            templateDungeon.PlayerLightRadius = 4;
            templateDungeon.PrefabsToAutoSpawn = new GameObject[0];

            // Even more stuff we can set that hasn't been documented / used yet.
            // templateDungeon.doorObjects
            // templateDungeon.oneWayDoorObjects
            // templateDungeon.oneWayDoorPressurePlate
            // templateDungeon.phantomBlockerDoorObjects
            // templateDungeon.damageTypeEffectMatrix
            // templateDungeon.SecretRoomSimpleTriggersFacewall
            // templateDungeon.SecretRoomSimpleTriggersSidewall
            // templateDungeon.SecretRoomDoorSparkVFX
            // templateDungeon.SecretRoomHorizontalPoofVFX
            // templateDungeon.SecretRoomVerticalPoofVFX

            //Floor Idea Stuff
            // No idea what this does or why we need to set it, especially since we're telling the floor to not use it- but it surely can't hurt to get all our ducks in a row, even ducks we're not using - NN
            templateDungeon.UsesCustomFloorIdea = false;
            templateDungeon.FloorIdea = new RobotDaveIdea()
            {
                ValidEasyEnemyPlaceables = new DungeonPlaceable[0],
                ValidHardEnemyPlaceables = new DungeonPlaceable[0],
                UseWallSawblades = false,
                UseRollingLogsVertical = true,
                UseRollingLogsHorizontal = true,
                UseFloorPitTraps = false,
                UseFloorFlameTraps = true,
                UseFloorSpikeTraps = true,
                UseFloorConveyorBelts = true,
                UseCaveIns = true,
                UseAlarmMushrooms = false,
                UseChandeliers = true,
                UseMineCarts = false,
                CanIncludePits = false
            };

            //Weird niche settings, copied from the Mines for convenience
            templateDungeon.damageTypeEffectMatrix = MinesDungeonPrefab.damageTypeEffectMatrix; //Defines special wall impact VFX for specific projectile damage types.
            templateDungeon.pathGridDefinitions = new List<TileIndexGrid>(); // Defines, among other things, tileset indices for pathing grids (e.g., minecart rails for minecarts in the Mines)
            templateDungeon.dungeonWingDefinitions = new DungeonWingDefinition[0];
            templateDungeon.baseChestContents = MinesDungeonPrefab.baseChestContents;
            templateDungeon.defaultPlayerPrefab = MinesDungeonPrefab.defaultPlayerPrefab;
            templateDungeon.OverrideTertiaryRewardSets = new List<TertiaryBossRewardSet>(0);
            templateDungeon.SecretRoomComplexTriggers = new List<ComplexSecretRoomTrigger>(0);

            MinesDungeonPrefab = null;

            return templateDungeon;
        }
        private static DustUpVFX DefaultDungeonDustUps;

        /// <summary>Fixes a bug where returning to the breach deletes the floor, thanks Bunny!</summary>
        [HarmonyPatch(typeof(GameManager), nameof(GameManager.LoadCustomLevel))]
        private class ReregisterOurCustomLevelIfNecessaryPatch
        {
            static void Prefix(GameManager __instance, string custom)
            {
                if (!CustomRegisteredDungeons.TryGetValue(custom, out DungeonFactoryData dat))
                    return;  // not trying to load one of our custom flows, so not our problem
                if (dat.levelDefinition == null || GameManager.Instance.customFloors.Contains(dat.levelDefinition))
                    return;

                Debug.Log($"ALEXANDRIA - regenerating floor {custom}");
                GameManager.Instance.customFloors.Add(dat.levelDefinition);
            }
        }

        //Patches the vanilla GetOrLoadByName method to return our custom registered dungeon.
        [HarmonyPatch(typeof(DungeonDatabase), nameof(DungeonDatabase.GetOrLoadByName))]
        private class GetOrLoadCustomDungeonPatch
        {
            static bool Prefix(string name, ref Dungeon __result)
            {
                Debug.Log($"ALEXANDRIA - DungeonFactory: Loading Dungeon '{name}'");
                _CurrentDFD = null; // unset in case of failure
                if (CustomRegisteredDungeons.ContainsKey(name))
                {
                    Debug.Log($"ALEXANDRIA - DungeonFactory: Dungeon '{name}' corresponds to a custom dungeon registered with Alexandria.");
                    DungeonFactoryData data = CustomRegisteredDungeons[name];

                    // fixes a bug where returning to the breach deletes the floor, thanks Bunny!
                    if (data.levelDefinition != null && !GameManager.Instance.customFloors.Contains(data.levelDefinition))
                        GameManager.Instance.customFloors.Add(data.levelDefinition);

                    Dungeon dungeon = null;
                    try
                    {
                        dungeon = BuildLoadCustomDungeon(data, DungeonDatabase.GetOrLoadByName(PrefabNameForTileset(data.baseDungeon)));
                        if (data.dungeonPostProcessor != null)
                          data.dungeonPostProcessor(data, dungeon);
                        if (data._cachedFloorPlan == null && data.floorPlanBuilder != null)
                        {
                          FloorPlanner fp = FloorPlanner.Create(dungeon, debugLevel: data.floorPlannerDebugLevel);
                          data.floorPlanBuilder(fp);
                          fp.Assemble();
                          data._cachedFloorPlan = fp;
                        }
                        if (data._cachedFloorPlan != null)
                        {
                          dungeon.tileIndices = data._cachedFloorPlan._tileIndices;
                          dungeon.roomMaterialDefinitions = data._cachedFloorPlan._allMaterials;
                        }
                        // Apply the MODDEDGEON tileset id so our patches can affect the floor
                        dungeon.tileIndices.tilesetId = MODDEDGEON;
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"ALEXANDRIA - DungeonFactory: {e}");
                    }
                    if (!dungeon) return true; // fall back on original method

                    _CurrentDFD = data; // set _CurrentDFD so our patches can detect custom floor settings
                    __result = dungeon;
                    return false; // skip original method

                }
                else
                {
                    //If CustomRegisteredDungeons does not contain our key, we allow the original method to run.
                    return true;
                }
            }
        }
    }
}
