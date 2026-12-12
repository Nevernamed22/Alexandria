namespace Alexandria.DungeonAPI;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Dungeonator;

using static TilesetIndexMetadata; // TilesetFlagType
using static SimpleTilesetAnimationSequence; // TilesetSequencePlayStyle
using static GlobalDungeonData; // ValidTilesets
using static Dungeonator.TilemapDecoSettings; // DecoStyle

/* TODO:
    for 1.0:
      - add MODDEDGEON custom tileset and appropriate handlers
      - add some kind of class and dictionary lookup for holding various extra bits of metadata for modded floors

    for 1.1:
      - custom shaders / materials on tiles would be nice eventually, but for now they're all stuck with Brave/LitTk2dCustomFalloffCutout
      - some way to properly visualize missing tiles that doesn't require importing thousands of sprites (e.g., a proper placeholder tileset)
      - AOTileIndices and TilesetIndexMetaData should be documented better

    for 1.2+:
      - minecart rail behaviors for each floor
      - custom ambient occlusion tiles
      - custom enemy injections
      - custom floor damage types
      - custom BonusEnemySpawns settings
      - add support for ceiling tiles used by Rat floor
      - custom lava / ice tiles
*/

/* NOTE: Useful notes so far:
  - AOTileIndices stands for, presumably, Ambient Occlusion tile indices, and controls an extra darkening gradient over tiles
  - TilesetFlagType is used for cover-all replacements of floor tiles when they wouldn't otherwise be determined by the DungeonMaterial,
      but they can only be applied to up to three "roomVisualTypeIndex"es via dungeonRoomSubType, secondRoomSubType, and thirdRoomSubType
  - floorSquares are what determine the presence of 2x2 and 3x3 tiles on the floor, while neighbor tiles only apply to face walls
  - animated neighbor tiles only work if all neighbor tk2dSpriteDefinitions share the same Material
  - the OFFICEGEON tileset is constantly overriding the floor's music, so that probably needs to be patched by individual mod authors
  - the difference, AFAICT, between patterns and decals is that patterns occupy floor space (i.e., count as an occupied cell), while decals do not
    - decals also seem to be cut off by wall edges, while patterns are happy to run right up against walls
*/

/// <summary>
/// FloorPlanner is a helper class designed to assist with implementing a custom tileset for a floor.<br/>
/// FloorPlanner includes functionality for working with sprites in an existing sprite collection and adding them as tiles to one
///  or more DungeonMaterials (a.k.a., room visual subtypes) simultaneously. Once finished, the FloorPlan can be Assemble()'d and
///  assigned to a Dungeon via the SetFloorPlan() extension method.
/// </summary>
public partial class FloorPlanner // public API
{
  /// <summary>Additional, optional metadata for setting up weighted, animated, neighbored, or raw tiles.</summary>
  public class FPData
  {
    /// <summary>The weight of the tile among all of its variants</summary>
    public float weight = 1.0f;

    /// <summary>
    /// A list of tk2dSpriteDefinition names in the currently-active tk2dSpriteCollectionData from which to build an animated tile.<br/>
    /// These frames are *in addition to* the sprite name passed to AddXXX(), so animations will consist of sprite, animFrames[0], animFrames[1], etc.
    /// </summary>
    public List<string> animFrames = null;

    /// <summary>The animation rate for an animated tile, in frames per second.</summary>
    public float fps = 4.0f;

    /// <summary>
    /// The animation type for the tile.<br/>
    /// - SIMPLE_LOOP just loops the animation normally<br/>
    /// - DELAYED_LOOP loops the animation normally pauses between loopDelayMin and loopDelayMax seconds between loops<br/>
    /// - RANDOM_FRAMES randomly selects sprites from the list of animation frames at the targeted FPS.<br/>
    /// - TRIGGERED_ONCE is currently undocumented and unimplemented.<br/>
    /// - LOOPCEPTION is currently undocumented and unimplemented.<br/>
    /// </summary>
    public TilesetSequencePlayStyle loopType = TilesetSequencePlayStyle.SIMPLE_LOOP;

    /// <summary>For DELAYED_LOOP animations, determines the minimum amount of time to pause between loops.</summary>
    public float loopDelayMin = 1.0f;

    /// <summary>For DELAYED_LOOP animations, determines the maximum amount of time to pause between loops.</summary>
    public float loopDelayMax = 3.0f;

    /// <summary>For any animation type, determines whether the animation starts on a random animation frame.</summary>
    public bool randomStartFrame = false;

    /// <summary>An optional name for a required neighbor tile to the north of this one. Note that only face walls support neighbor tiles.</summary>
    public string neighborN = null;

    /// <summary>An optional name for a required neighbor tile to the northeast of this one. Note that only face walls support neighbor tiles.</summary>
    public string neighborNE = null;

    /// <summary>An optional name for a required neighbor tile to the east of this one. Note that only face walls support neighbor tiles.</summary>
    public string neighborE = null;

    /// <summary>An optional name for a required neighbor tile to the southeast of this one. Note that only face walls support neighbor tiles.</summary>
    public string neighborSE = null;

    /// <summary>An optional name for a required neighbor tile to the south of this one. Note that only face walls support neighbor tiles.</summary>
    public string neighborS = null;

    /// <summary>An optional name for a required neighbor tile to the southwest of this one. Note that only face walls support neighbor tiles.</summary>
    public string neighborSW = null;

    /// <summary>An optional name for a required neighbor tile to the west of this one. Note that only face walls support neighbor tiles.</summary>
    public string neighborW = null;

    /// <summary>An optional name for a required neighbor tile to the northwest of this one. Note that only face walls support neighbor tiles.</summary>
    public string neighborNW = null;

    /// <summary>
    /// An optional list of animation frames for the required neighbor tile north of this one.
    /// If non-null, must be the same length as animFrames.
    /// </summary>
    public List<string> neighborNAnimFrames = null;

    /// <summary>A callback for mapping an active DungeonMaterial to a specific TileIndexList, so tiles can be added to lists not directly supported by the current API.</summary>
    public Func<DungeonMaterial, TileIndexList> rawCallback = null;

    /// <summary>Returns true iff the current tile has any neighbor tiles defined.</summary>
    public bool AnyNeighbors()
    {
      return
        !string.IsNullOrEmpty(this.neighborN)  ||
        !string.IsNullOrEmpty(this.neighborNE) ||
        !string.IsNullOrEmpty(this.neighborE)  ||
        !string.IsNullOrEmpty(this.neighborSE) ||
        !string.IsNullOrEmpty(this.neighborS)  ||
        !string.IsNullOrEmpty(this.neighborSW) ||
        !string.IsNullOrEmpty(this.neighborW)  ||
        !string.IsNullOrEmpty(this.neighborNW);
    }
  }

  /// <summary>Sets the debug logging level. Options are 0 (off), 1 (normal, useful info), 2 (thorough, less generally info), or 3 (extreme information overload for tracking really nasty bugs)</summary>
  public FloorPlanner SetDebugLevel(int level)
  {
    this._debugLevel = level;
    DebugLog($"Setting debug level to {level}", 0); // default is 0, and transitions to level 0 should still be logged
    return this;
  }

  /// <summary>
  /// Most tk2dSpriteCollectionDatas are set up such that each sprite gets its own Material that's effectively identical to all the other sprites.
  /// FloorPlanner, by default, unifies all sprite materials into a single material upon calling Assemble().
  /// Invoking this function prevents that from happening and lets all materials remain untouched.
  /// This can break certain animated tiles with animated neighbors, as Gungeon's checks in TilemapAnimatorTileManager look for matching materials.
  /// </summary>
  public FloorPlanner DontUnifyMaterials()
  {
    this._unifyMaterials = false;
    return this;
  }

  /// <summary>Set the currently active sprite collection we're pulling sprites for building tiles from.</summary>
  public FloorPlanner UsingCollection(tk2dSpriteCollectionData collection)
  {
    this._setupCollection = collection;
    DebugLog($"Setting active sprite collection to {collection.name}", 1);
    return this;
  }

  /// <summary>Select one or more visual subtype indices on which to add tiles for. With no indices passed, selects all visual subtypes.</summary>
  public FloorPlanner SelectVisualSubtypes(params int[] indices)
  {
    this._activeMaterials.Clear();
    if (indices != null && indices.Length > 0)
    {
      int numMaterials = this._allMaterials.Length;
      foreach (int matId in indices)
      {
        if (matId >= 0 && matId < numMaterials)
          this._activeMaterials.Add(this._allMaterials[matId]);
        else
          DebugWarn($"Attempted to select invalid visual subtype {matId}");
      }
    }
    if (this._activeMaterials.Count == 0)
    {
      foreach (DungeonMaterial dm in this._allMaterials)
        this._activeMaterials.Add(dm);
    }
    foreach (DungeonMaterial dm in this._allMaterials)
      DebugLog($"Selecting visual subtype {this._allMaterials.IndexOf(dm)}", 1);
    return this;
  }

  /// <summary>Determines whether carpets cover the entire floor (true) or just the main section (false).</summary>
  public FloorPlanner SetCarpetIsMainFloor(bool val)
  {
    foreach (DungeonMaterial dm in this._activeMaterials)
    {
      DebugLog($"Setting carpetIsMainFloor == {val} on material {this._allMaterials.IndexOf(dm)} == {dm.name}", 2);
      dm.carpetIsMainFloor = val;
    }
    return this;
  }

  /// <summary>Set the density at which 2x2 and 3x3 floor squares (patterns) are placed.</summary>
  public FloorPlanner SetBigFloorDensity(float val)
  {
    foreach (DungeonMaterial dm in this._activeMaterials)
    {
      DebugLog($"Setting floorSquareDensity == {val} on material {this._allMaterials.IndexOf(dm)} == {dm.name}", 2);
      dm.floorSquareDensity = val;
    }
    return this;
  }

  /// <summary>Set the minimum number of unique channels to be placed per room for the currently active DungeonMaterials.</summary>
  public FloorPlanner SetMinChannelPools(int val)
  {
    foreach (DungeonMaterial dm in this._activeMaterials)
    {
      DebugLog($"Setting minChannelPools == {val} on material {this._allMaterials.IndexOf(dm)} == {dm.name}", 2);
      dm.minChannelPools = val;
    }
    return this;
  }

  /// <summary>Set the maximum number of unique channels to be placed per room for the currently active DungeonMaterials.</summary>
  public FloorPlanner SetMaxChannelPools(int val)
  {
    foreach (DungeonMaterial dm in this._activeMaterials)
    {
      DebugLog($"Setting maxChannelPools == {val} on material {this._allMaterials.IndexOf(dm)} == {dm.name}", 2);
      dm.maxChannelPools = val;
    }
    return this;
  }

  /// <summary>Set the aggressiveness with which Gungeon will retry creating floor channels after failing to place them at invalid locations.</summary>
  public FloorPlanner SetChannelTenacity(float val)
  {
    foreach (DungeonMaterial dm in this._activeMaterials)
    {
      DebugLog($"Setting channelTenacity == {val} on material {this._allMaterials.IndexOf(dm)} == {dm.name}", 2);
      dm.channelTenacity = val;
    }
    return this;
  }

  /// <summary>Set the decal style for the currently active DungeonMaterials.</summary>
  public FloorPlanner SetDecalStyle(DecoStyle val)
  {
    foreach (DungeonMaterial dm in this._activeMaterials)
    {
      DebugLog($"Setting decalLayerStyle == {val} on material {this._allMaterials.IndexOf(dm)} == {dm.name}", 2);
      dm.decalLayerStyle = val;
    }
    return this;
  }

  /// <summary>Set the decal size for the currently active DungeonMaterials.</summary>
  public FloorPlanner SetDecalSize(int val)
  {
    foreach (DungeonMaterial dm in this._activeMaterials)
    {
      DebugLog($"Setting decalSize == {val} on material {this._allMaterials.IndexOf(dm)} == {dm.name}", 2);
      dm.decalSize = val;
    }
    return this;
  }

  /// <summary>Set the decal spacing for the currently active DungeonMaterials.</summary>
  public FloorPlanner SetDecalSpacing(int val)
  {
    foreach (DungeonMaterial dm in this._activeMaterials)
    {
      DebugLog($"Setting decalSpacing == {val} on material {this._allMaterials.IndexOf(dm)} == {dm.name}", 2);
      dm.decalSpacing = val;
    }
    return this;
  }

  /// <summary>Set the pattern style for the currently active DungeonMaterials.</summary>
  public FloorPlanner SetPatternStyle(DecoStyle val)
  {
    foreach (DungeonMaterial dm in this._activeMaterials)
    {
      DebugLog($"Setting patternLayerStyle == {val} on material {this._allMaterials.IndexOf(dm)} == {dm.name}", 2);
      dm.patternLayerStyle = val;
    }
    return this;
  }

  /// <summary>Set the pattern size for the currently active DungeonMaterials.</summary>
  public FloorPlanner SetPatternSize(int val)
  {
    foreach (DungeonMaterial dm in this._activeMaterials)
    {
      DebugLog($"Setting patternSize == {val} on material {this._allMaterials.IndexOf(dm)} == {dm.name}", 2);
      dm.patternSize = val;
    }
    return this;
  }

  /// <summary>Set the pattern spacing for the currently active DungeonMaterials.</summary>
  public FloorPlanner SetPatternSpacing(int val)
  {
    foreach (DungeonMaterial dm in this._activeMaterials)
    {
      DebugLog($"Setting patternSpacing == {val} on material {this._allMaterials.IndexOf(dm)} == {dm.name}", 2);
      dm.patternSpacing = val;
    }
    return this;
  }

  /// <summary>Creates a new set of big floor tiles (floorSquares) to be used with all currently-active DungeonMaterials (room visual subtypes).</summary>
  public FloorPlanner CreateNewBigFloor()
  {
    this._currentBigFloor = FloorPlannerHelpers.CreateEmptyTileIndexGrid();
    this._bigFloors.Add(this._currentBigFloor);
    DebugLog($"Creating new big floor", 2);
    foreach (DungeonMaterial dm in this._activeMaterials)
    {
      DebugLog($"Added new big floor to {this._allMaterials.IndexOf(dm)} == {dm.name}", 2);
      int oldLength = dm.floorSquares.Length;
      Array.Resize(ref dm.floorSquares, oldLength + 1);
      dm.floorSquares[oldLength] = this._currentBigFloor;
    }
    return this;
  }

  /// <summary>Creates a new set of carpet tiles to be used with all currently-active DungeonMaterials (room visual subtypes).</summary>
  public FloorPlanner CreateNewCarpet()
  {
    this._currentCarpet = FloorPlannerHelpers.CreateEmptyTileIndexGrid();
    this._carpets.Add(this._currentCarpet);
    DebugLog($"Creating new big carpet", 2);
    foreach (DungeonMaterial dm in this._activeMaterials)
    {
      DebugLog($"Added new carpet to {this._allMaterials.IndexOf(dm)} == {dm.name}", 2);
      int oldLength = dm.carpetGrids.Length;
      Array.Resize(ref dm.carpetGrids, oldLength + 1);
      dm.carpetGrids[oldLength] = this._currentCarpet;
    }
    return this;
  }

  /// <summary>Creates a new facewall grid to be used with all currently-active DungeonMaterials (room visual subtypes). A sane default grid will be created if the passed definition it's null.</summary>
  public FloorPlanner CreateNewFaceWall(FacewallIndexGridDefinition figd = null)
  {
    this._currentFacewall = figd ?? new();
    if (this._currentFacewall.grid == null)
      this._currentFacewall.grid = FloorPlannerHelpers.CreateEmptyTileIndexGrid();
    this._facewalls.Add(this._currentFacewall);
    DebugLog($"Creating new face wall grid", 2);
    foreach (DungeonMaterial dm in this._activeMaterials)
    {
      DebugLog($"Added new face wall grid to {this._allMaterials.IndexOf(dm)} == {dm.name}", 2);
      int oldLength = dm.facewallGrids.Length;
      Array.Resize(ref dm.facewallGrids, oldLength + 1);
      dm.facewallGrids[oldLength] = this._currentFacewall;
      dm.usesFacewallGrids = true;
    }
    return this;
  }

  /// <summary>Creates a new set of channel tiles to be used with all currently-active DungeonMaterials (room visual subtypes).</summary>
  public FloorPlanner CreateNewChannel()
  {
    this._currentChannel = FloorPlannerHelpers.CreateEmptyTileIndexGrid();
    this._channels.Add(this._currentChannel);
    DebugLog($"Creating new channel", 2);
    foreach (DungeonMaterial dm in this._activeMaterials)
    {
      DebugLog($"Added new channel to {this._allMaterials.IndexOf(dm)} == {dm.name}", 2);
      int oldLength = dm.channelGrids.Length;
      Array.Resize(ref dm.channelGrids, oldLength + 1);
      dm.channelGrids[oldLength] = this._currentChannel;
      dm.supportsChannels = true;
    }
    return this;
  }

  /// <summary>Creates a new set of decal tiles to be used with all currently-active DungeonMaterials (room visual subtypes).</summary>
  public FloorPlanner CreateNewDecal()
  {
    this._currentDecal = FloorPlannerHelpers.CreateEmptyTileIndexGrid();
    this._decals.Add(this._currentDecal);
    DebugLog($"Creating new decal", 2);
    foreach (DungeonMaterial dm in this._activeMaterials)
    {
      if (dm.usesDecalLayer)
      {
        DebugWarn($"Refusing to add a decal layer to DungeonMaterial {dm.name}, which already had one.");
        continue;
      }
      DebugLog($"Added new decal to {this._allMaterials.IndexOf(dm)} == {dm.name}", 2);
      dm.decalIndexGrid = this._currentDecal;
      dm.usesDecalLayer = true;
    }
    return this;
  }

  /// <summary>Creates a new set of pattern tiles to be used with all currently-active DungeonMaterials (room visual subtypes).</summary>
  public FloorPlanner CreateNewPattern()
  {
    this._currentPattern = FloorPlannerHelpers.CreateEmptyTileIndexGrid();
    this._patterns.Add(this._currentPattern);
    DebugLog($"Creating new pattern", 2);
    foreach (DungeonMaterial dm in this._activeMaterials)
    {
      if (dm.usesPatternLayer)
      {
        DebugWarn($"Refusing to add a pattern layer to DungeonMaterial {dm.name}, which already had one.");
        continue;
      }
      DebugLog($"Added new pattern to {this._allMaterials.IndexOf(dm)} == {dm.name}", 2);
      dm.patternIndexGrid = this._currentPattern;
      dm.usesPatternLayer = true;
    }
    return this;
  }

  /// <summary>
  /// Special function for adding a tile to a specific TileIndexList in each active DungeonMaterial.
  /// Takes a callback function that passes an active DungeonMaterial and is expected to return one of that material's TileIndexLists.
  /// Useful in case none of the current AddXXX() functions target the desired tiles.
  /// </summary>
  public FloorPlanner RawAddTile(string sprite, Func<DungeonMaterial, TileIndexList> cb, FPData data = null)
  {
    data ??= new();
    data.rawCallback = cb;
    AddTile(sprite, FPTile.RAW, data);
    return this;
  }

  /*
    the remaining functions below are just various flavors of adding individual tiles to currently active visual subtypes / DungeonMaterials.
     they could be documented, but they all function in effectively the same way, with the only meaningful differences being the type
     of tile they operate on, which is part of the function name itself.

    the first argument to each of the below functions is the name of a tk2dSpriteDefinition in the currently-active tk2dSpriteCollectionData,
     as set by UsingCollection(). calling any of the below functions multiple times adds tiles as variants for a specific tile type.

    the second argument to each of the below functions is an optional FPData struct, which carries additional metadata for setting up
     animated tiles, tiles with neighbor dependencies, weighted tile variants, etc.

    each of the below functions operates on a single type of tile at a time, with the exception of functions ending with "All"
     (e.g., "AddPitWallHighAll()"), which set multiple tiles at once for convenience
  */

  public FloorPlanner AddFloor(string sprite, FPData data = null)                          => AddTile(sprite, FPTile.FLOOR, data);

  public FloorPlanner AddWallTop(string sprite, FPData data = null)                        => AddTile(sprite, FPTile.WALL_TOP, data);
  public FloorPlanner AddWallBottom(string sprite, FPData data = null)                     => AddTile(sprite, FPTile.WALL_BOTTOM, data);
  public FloorPlanner AddWallBottomLeft(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.WALL_BOTTOM_LEFT, data);
  public FloorPlanner AddWallBottomRight(string sprite, FPData data = null)                => AddTile(sprite, FPTile.WALL_BOTTOM_RIGHT, data);
  public FloorPlanner AddWallBottomBoth(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.WALL_BOTTOM_BOTH, data);
  public FloorPlanner AddWallEdgeTopLeft(string sprite, FPData data = null)                => AddTile(sprite, FPTile.WALL_EDGE_TOP_LEFT, data);
  public FloorPlanner AddWallEdgeTopRight(string sprite, FPData data = null)               => AddTile(sprite, FPTile.WALL_EDGE_TOP_RIGHT, data);
  public FloorPlanner AddWallEdgeBottomLeft(string sprite, FPData data = null)             => AddTile(sprite, FPTile.WALL_EDGE_BOTTOM_LEFT, data);
  public FloorPlanner AddWallEdgeBottomRight(string sprite, FPData data = null)            => AddTile(sprite, FPTile.WALL_EDGE_BOTTOM_RIGHT, data);

  public FloorPlanner AddCeilingCenter(string sprite, FPData data = null)                  => AddTile(sprite, FPTile.CEILING_CENTER, data);
  public FloorPlanner AddCeilingBottom(string sprite, FPData data = null)                  => AddTile(sprite, FPTile.CEILING_BOTTOM, data);
  public FloorPlanner AddCeilingLeft(string sprite, FPData data = null)                    => AddTile(sprite, FPTile.CEILING_LEFT, data);
  public FloorPlanner AddCeilingRight(string sprite, FPData data = null)                   => AddTile(sprite, FPTile.CEILING_RIGHT, data);
  public FloorPlanner AddCeilingTop(string sprite, FPData data = null)                     => AddTile(sprite, FPTile.CEILING_TOP, data);
  public FloorPlanner AddCeilingBottomLeft(string sprite, FPData data = null)              => AddTile(sprite, FPTile.CEILING_BOTTOM_LEFT, data);
  public FloorPlanner AddCeilingBottomRight(string sprite, FPData data = null)             => AddTile(sprite, FPTile.CEILING_BOTTOM_RIGHT, data);
  public FloorPlanner AddCeilingTopLeft(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.CEILING_TOP_LEFT, data);
  public FloorPlanner AddCeilingTopRight(string sprite, FPData data = null)                => AddTile(sprite, FPTile.CEILING_TOP_RIGHT, data);
  public FloorPlanner AddCeilingInnerBottomLeft(string sprite, FPData data = null)         => AddTile(sprite, FPTile.CEILING_INNER_BOTTOM_LEFT, data);
  public FloorPlanner AddCeilingInnerBottomRight(string sprite, FPData data = null)        => AddTile(sprite, FPTile.CEILING_INNER_BOTTOM_RIGHT, data);
  public FloorPlanner AddCeilingInnerTopLeft(string sprite, FPData data = null)            => AddTile(sprite, FPTile.CEILING_INNER_TOP_LEFT, data);
  public FloorPlanner AddCeilingInnerTopRight(string sprite, FPData data = null)           => AddTile(sprite, FPTile.CEILING_INNER_TOP_RIGHT, data);
  public FloorPlanner AddCeilingInnerLeft(string sprite, FPData data = null)               => AddTile(sprite, FPTile.CEILING_INNER_LEFT, data);
  public FloorPlanner AddCeilingInnerRight(string sprite, FPData data = null)              => AddTile(sprite, FPTile.CEILING_INNER_RIGHT, data);
  public FloorPlanner AddCeilingInnerTop(string sprite, FPData data = null)                => AddTile(sprite, FPTile.CEILING_INNER_TOP, data);
  public FloorPlanner AddCeilingInnerBottom(string sprite, FPData data = null)             => AddTile(sprite, FPTile.CEILING_INNER_BOTTOM, data);
  public FloorPlanner AddCeilingJointTopLeft(string sprite, FPData data = null)            => AddTile(sprite, FPTile.CEILING_JOINT_TOP_LEFT, data);
  public FloorPlanner AddCeilingJointTopRight(string sprite, FPData data = null)           => AddTile(sprite, FPTile.CEILING_JOINT_TOP_RIGHT, data);
  public FloorPlanner AddCeilingJointBottomLeft(string sprite, FPData data = null)         => AddTile(sprite, FPTile.CEILING_JOINT_BOTTOM_LEFT, data);
  public FloorPlanner AddCeilingJointBottomRight(string sprite, FPData data = null)        => AddTile(sprite, FPTile.CEILING_JOINT_BOTTOM_RIGHT, data);
  public FloorPlanner AddCeilingTeeLeft(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.CEILING_TEE_LEFT, data);
  public FloorPlanner AddCeilingTeeRight(string sprite, FPData data = null)                => AddTile(sprite, FPTile.CEILING_TEE_RIGHT, data);
  public FloorPlanner AddCeilingTeeTop(string sprite, FPData data = null)                  => AddTile(sprite, FPTile.CEILING_TEE_TOP, data);
  public FloorPlanner AddCeilingTeeBottom(string sprite, FPData data = null)               => AddTile(sprite, FPTile.CEILING_TEE_BOTTOM, data);
  public FloorPlanner AddCeilingCapLeft(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.CEILING_CAP_LEFT, data);
  public FloorPlanner AddCeilingCapRight(string sprite, FPData data = null)                => AddTile(sprite, FPTile.CEILING_CAP_RIGHT, data);
  public FloorPlanner AddCeilingCapTop(string sprite, FPData data = null)                  => AddTile(sprite, FPTile.CEILING_CAP_TOP, data);
  public FloorPlanner AddCeilingCapBottom(string sprite, FPData data = null)               => AddTile(sprite, FPTile.CEILING_CAP_BOTTOM, data);
  public FloorPlanner AddCeilingRightAndTopLeft(string sprite, FPData data = null)         => AddTile(sprite, FPTile.CEILING_RIGHT_AND_TOP_LEFT, data);
  public FloorPlanner AddCeilingRightAndBottomLeft(string sprite, FPData data = null)      => AddTile(sprite, FPTile.CEILING_RIGHT_AND_BOTTOM_LEFT, data);
  public FloorPlanner AddCeilingLeftAndTopRight(string sprite, FPData data = null)         => AddTile(sprite, FPTile.CEILING_LEFT_AND_TOP_RIGHT, data);
  public FloorPlanner AddCeilingLeftAndBottomRight(string sprite, FPData data = null)      => AddTile(sprite, FPTile.CEILING_LEFT_AND_BOTTOM_RIGHT, data);
  public FloorPlanner AddCeilingTopAndBottomLeft(string sprite, FPData data = null)        => AddTile(sprite, FPTile.CEILING_TOP_AND_BOTTOM_LEFT, data);
  public FloorPlanner AddCeilingTopAndBottomRight(string sprite, FPData data = null)       => AddTile(sprite, FPTile.CEILING_TOP_AND_BOTTOM_RIGHT, data);
  public FloorPlanner AddCeilingBottomAndTopLeft(string sprite, FPData data = null)        => AddTile(sprite, FPTile.CEILING_BOTTOM_AND_TOP_LEFT, data);
  public FloorPlanner AddCeilingBottomAndTopRight(string sprite, FPData data = null)       => AddTile(sprite, FPTile.CEILING_BOTTOM_AND_TOP_RIGHT, data);
  public FloorPlanner AddCeilingDiagonalTopLeft(string sprite, FPData data = null)         => AddTile(sprite, FPTile.CEILING_DIAGONAL_TOP_LEFT, data);
  public FloorPlanner AddCeilingDiagonalBottomLeft(string sprite, FPData data = null)      => AddTile(sprite, FPTile.CEILING_DIAGONAL_BOTTOM_LEFT, data);
  public FloorPlanner AddCeilingJunction(string sprite, FPData data = null)                => AddTile(sprite, FPTile.CEILING_JUNCTION, data);
  public FloorPlanner AddCeilingAllSides(string sprite, FPData data = null)                => AddTile(sprite, FPTile.CEILING_ALL_SIDES, data);
  public FloorPlanner AddCeilingHorizontal(string sprite, FPData data = null)              => AddTile(sprite, FPTile.CEILING_HORIZONTAL, data);
  public FloorPlanner AddCeilingVertical(string sprite, FPData data = null)                => AddTile(sprite, FPTile.CEILING_VERTICAL, data);

  public FloorPlanner AddPitWallHighAll(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.PIT_WALL_HIGH_ALL, data);
  public FloorPlanner AddPitWallHigh(string sprite, FPData data = null)                    => AddTile(sprite, FPTile.PIT_WALL_HIGH, data);
  public FloorPlanner AddPitWallLow(string sprite, FPData data = null)                     => AddTile(sprite, FPTile.PIT_WALL_LOW, data);
  public FloorPlanner AddPitFloorHigh(string sprite, FPData data = null)                   => AddTile(sprite, FPTile.PIT_FLOOR_HIGH, data);
  public FloorPlanner AddPitFloorLow(string sprite, FPData data = null)                    => AddTile(sprite, FPTile.PIT_FLOOR_LOW, data);

  public FloorPlanner AddFloorBorderCenter(string sprite, FPData data = null)              => AddTile(sprite, FPTile.FLOOR_BORDER_CENTER, data);
  public FloorPlanner AddFloorBorderBottom(string sprite, FPData data = null)              => AddTile(sprite, FPTile.FLOOR_BORDER_BOTTOM, data);
  public FloorPlanner AddFloorBorderLeft(string sprite, FPData data = null)                => AddTile(sprite, FPTile.FLOOR_BORDER_LEFT, data);
  public FloorPlanner AddFloorBorderRight(string sprite, FPData data = null)               => AddTile(sprite, FPTile.FLOOR_BORDER_RIGHT, data);
  public FloorPlanner AddFloorBorderTop(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.FLOOR_BORDER_TOP, data);
  public FloorPlanner AddFloorBorderBottomLeft(string sprite, FPData data = null)          => AddTile(sprite, FPTile.FLOOR_BORDER_BOTTOM_LEFT, data);
  public FloorPlanner AddFloorBorderBottomRight(string sprite, FPData data = null)         => AddTile(sprite, FPTile.FLOOR_BORDER_BOTTOM_RIGHT, data);
  public FloorPlanner AddFloorBorderTopLeft(string sprite, FPData data = null)             => AddTile(sprite, FPTile.FLOOR_BORDER_TOP_LEFT, data);
  public FloorPlanner AddFloorBorderTopRight(string sprite, FPData data = null)            => AddTile(sprite, FPTile.FLOOR_BORDER_TOP_RIGHT, data);
  public FloorPlanner AddFloorBorderInnerBottomLeft(string sprite, FPData data = null)     => AddTile(sprite, FPTile.FLOOR_BORDER_INNER_BOTTOM_LEFT, data);
  public FloorPlanner AddFloorBorderInnerBottomRight(string sprite, FPData data = null)    => AddTile(sprite, FPTile.FLOOR_BORDER_INNER_BOTTOM_RIGHT, data);
  public FloorPlanner AddFloorBorderInnerTopLeft(string sprite, FPData data = null)        => AddTile(sprite, FPTile.FLOOR_BORDER_INNER_TOP_LEFT, data);
  public FloorPlanner AddFloorBorderInnerTopRight(string sprite, FPData data = null)       => AddTile(sprite, FPTile.FLOOR_BORDER_INNER_TOP_RIGHT, data);
  public FloorPlanner AddFloorBorderInnerLeft(string sprite, FPData data = null)           => AddTile(sprite, FPTile.FLOOR_BORDER_INNER_LEFT, data);
  public FloorPlanner AddFloorBorderInnerRight(string sprite, FPData data = null)          => AddTile(sprite, FPTile.FLOOR_BORDER_INNER_RIGHT, data);
  public FloorPlanner AddFloorBorderInnerTop(string sprite, FPData data = null)            => AddTile(sprite, FPTile.FLOOR_BORDER_INNER_TOP, data);
  public FloorPlanner AddFloorBorderInnerBottom(string sprite, FPData data = null)         => AddTile(sprite, FPTile.FLOOR_BORDER_INNER_BOTTOM, data);
  public FloorPlanner AddFloorBorderJointTopLeft(string sprite, FPData data = null)        => AddTile(sprite, FPTile.FLOOR_BORDER_JOINT_TOP_LEFT, data);
  public FloorPlanner AddFloorBorderJointTopRight(string sprite, FPData data = null)       => AddTile(sprite, FPTile.FLOOR_BORDER_JOINT_TOP_RIGHT, data);
  public FloorPlanner AddFloorBorderJointBottomLeft(string sprite, FPData data = null)     => AddTile(sprite, FPTile.FLOOR_BORDER_JOINT_BOTTOM_LEFT, data);
  public FloorPlanner AddFloorBorderJointBottomRight(string sprite, FPData data = null)    => AddTile(sprite, FPTile.FLOOR_BORDER_JOINT_BOTTOM_RIGHT, data);
  public FloorPlanner AddFloorBorderTeeLeft(string sprite, FPData data = null)             => AddTile(sprite, FPTile.FLOOR_BORDER_TEE_LEFT, data);
  public FloorPlanner AddFloorBorderTeeRight(string sprite, FPData data = null)            => AddTile(sprite, FPTile.FLOOR_BORDER_TEE_RIGHT, data);
  public FloorPlanner AddFloorBorderTeeTop(string sprite, FPData data = null)              => AddTile(sprite, FPTile.FLOOR_BORDER_TEE_TOP, data);
  public FloorPlanner AddFloorBorderTeeBottom(string sprite, FPData data = null)           => AddTile(sprite, FPTile.FLOOR_BORDER_TEE_BOTTOM, data);
  public FloorPlanner AddFloorBorderCapLeft(string sprite, FPData data = null)             => AddTile(sprite, FPTile.FLOOR_BORDER_CAP_LEFT, data);
  public FloorPlanner AddFloorBorderCapRight(string sprite, FPData data = null)            => AddTile(sprite, FPTile.FLOOR_BORDER_CAP_RIGHT, data);
  public FloorPlanner AddFloorBorderCapTop(string sprite, FPData data = null)              => AddTile(sprite, FPTile.FLOOR_BORDER_CAP_TOP, data);
  public FloorPlanner AddFloorBorderCapBottom(string sprite, FPData data = null)           => AddTile(sprite, FPTile.FLOOR_BORDER_CAP_BOTTOM, data);
  public FloorPlanner AddFloorBorderRightAndTopLeft(string sprite, FPData data = null)     => AddTile(sprite, FPTile.FLOOR_BORDER_RIGHT_AND_TOP_LEFT, data);
  public FloorPlanner AddFloorBorderRightAndBottomLeft(string sprite, FPData data = null)  => AddTile(sprite, FPTile.FLOOR_BORDER_RIGHT_AND_BOTTOM_LEFT, data);
  public FloorPlanner AddFloorBorderLeftAndTopRight(string sprite, FPData data = null)     => AddTile(sprite, FPTile.FLOOR_BORDER_LEFT_AND_TOP_RIGHT, data);
  public FloorPlanner AddFloorBorderLeftAndBottomRight(string sprite, FPData data = null)  => AddTile(sprite, FPTile.FLOOR_BORDER_LEFT_AND_BOTTOM_RIGHT, data);
  public FloorPlanner AddFloorBorderTopAndBottomLeft(string sprite, FPData data = null)    => AddTile(sprite, FPTile.FLOOR_BORDER_TOP_AND_BOTTOM_LEFT, data);
  public FloorPlanner AddFloorBorderTopAndBottomRight(string sprite, FPData data = null)   => AddTile(sprite, FPTile.FLOOR_BORDER_TOP_AND_BOTTOM_RIGHT, data);
  public FloorPlanner AddFloorBorderBottomAndTopLeft(string sprite, FPData data = null)    => AddTile(sprite, FPTile.FLOOR_BORDER_BOTTOM_AND_TOP_LEFT, data);
  public FloorPlanner AddFloorBorderBottomAndTopRight(string sprite, FPData data = null)   => AddTile(sprite, FPTile.FLOOR_BORDER_BOTTOM_AND_TOP_RIGHT, data);
  public FloorPlanner AddFloorBorderDiagonalTopLeft(string sprite, FPData data = null)     => AddTile(sprite, FPTile.FLOOR_BORDER_DIAGONAL_TOP_LEFT, data);
  public FloorPlanner AddFloorBorderDiagonalBottomLeft(string sprite, FPData data = null)  => AddTile(sprite, FPTile.FLOOR_BORDER_DIAGONAL_BOTTOM_LEFT, data);
  public FloorPlanner AddFloorBorderJunction(string sprite, FPData data = null)            => AddTile(sprite, FPTile.FLOOR_BORDER_JUNCTION, data);
  public FloorPlanner AddFloorBorderAllSides(string sprite, FPData data = null)            => AddTile(sprite, FPTile.FLOOR_BORDER_ALL_SIDES, data);
  public FloorPlanner AddFloorBorderHorizontal(string sprite, FPData data = null)          => AddTile(sprite, FPTile.FLOOR_BORDER_HORIZONTAL, data);
  public FloorPlanner AddFloorBorderVertical(string sprite, FPData data = null)            => AddTile(sprite, FPTile.FLOOR_BORDER_VERTICAL, data);

  public FloorPlanner AddPitBorderCenter(string sprite, FPData data = null)                => AddTile(sprite, FPTile.PIT_BORDER_CENTER, data);
  public FloorPlanner AddPitBorderBottom(string sprite, FPData data = null)                => AddTile(sprite, FPTile.PIT_BORDER_BOTTOM, data);
  public FloorPlanner AddPitBorderLeft(string sprite, FPData data = null)                  => AddTile(sprite, FPTile.PIT_BORDER_LEFT, data);
  public FloorPlanner AddPitBorderRight(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.PIT_BORDER_RIGHT, data);
  public FloorPlanner AddPitBorderTop(string sprite, FPData data = null)                   => AddTile(sprite, FPTile.PIT_BORDER_TOP, data);
  public FloorPlanner AddPitBorderBottomLeft(string sprite, FPData data = null)            => AddTile(sprite, FPTile.PIT_BORDER_BOTTOM_LEFT, data);
  public FloorPlanner AddPitBorderBottomRight(string sprite, FPData data = null)           => AddTile(sprite, FPTile.PIT_BORDER_BOTTOM_RIGHT, data);
  public FloorPlanner AddPitBorderTopLeft(string sprite, FPData data = null)               => AddTile(sprite, FPTile.PIT_BORDER_TOP_LEFT, data);
  public FloorPlanner AddPitBorderTopRight(string sprite, FPData data = null)              => AddTile(sprite, FPTile.PIT_BORDER_TOP_RIGHT, data);
  public FloorPlanner AddPitBorderInnerBottomLeft(string sprite, FPData data = null)       => AddTile(sprite, FPTile.PIT_BORDER_INNER_BOTTOM_LEFT, data);
  public FloorPlanner AddPitBorderInnerBottomRight(string sprite, FPData data = null)      => AddTile(sprite, FPTile.PIT_BORDER_INNER_BOTTOM_RIGHT, data);
  public FloorPlanner AddPitBorderInnerTopLeft(string sprite, FPData data = null)          => AddTile(sprite, FPTile.PIT_BORDER_INNER_TOP_LEFT, data);
  public FloorPlanner AddPitBorderInnerTopRight(string sprite, FPData data = null)         => AddTile(sprite, FPTile.PIT_BORDER_INNER_TOP_RIGHT, data);
  public FloorPlanner AddPitBorderInnerLeft(string sprite, FPData data = null)             => AddTile(sprite, FPTile.PIT_BORDER_INNER_LEFT, data);
  public FloorPlanner AddPitBorderInnerRight(string sprite, FPData data = null)            => AddTile(sprite, FPTile.PIT_BORDER_INNER_RIGHT, data);
  public FloorPlanner AddPitBorderInnerTop(string sprite, FPData data = null)              => AddTile(sprite, FPTile.PIT_BORDER_INNER_TOP, data);
  public FloorPlanner AddPitBorderInnerBottom(string sprite, FPData data = null)           => AddTile(sprite, FPTile.PIT_BORDER_INNER_BOTTOM, data);
  public FloorPlanner AddPitBorderJointTopLeft(string sprite, FPData data = null)          => AddTile(sprite, FPTile.PIT_BORDER_JOINT_TOP_LEFT, data);
  public FloorPlanner AddPitBorderJointTopRight(string sprite, FPData data = null)         => AddTile(sprite, FPTile.PIT_BORDER_JOINT_TOP_RIGHT, data);
  public FloorPlanner AddPitBorderJointBottomLeft(string sprite, FPData data = null)       => AddTile(sprite, FPTile.PIT_BORDER_JOINT_BOTTOM_LEFT, data);
  public FloorPlanner AddPitBorderJointBottomRight(string sprite, FPData data = null)      => AddTile(sprite, FPTile.PIT_BORDER_JOINT_BOTTOM_RIGHT, data);
  public FloorPlanner AddPitBorderTeeLeft(string sprite, FPData data = null)               => AddTile(sprite, FPTile.PIT_BORDER_TEE_LEFT, data);
  public FloorPlanner AddPitBorderTeeRight(string sprite, FPData data = null)              => AddTile(sprite, FPTile.PIT_BORDER_TEE_RIGHT, data);
  public FloorPlanner AddPitBorderTeeTop(string sprite, FPData data = null)                => AddTile(sprite, FPTile.PIT_BORDER_TEE_TOP, data);
  public FloorPlanner AddPitBorderTeeBottom(string sprite, FPData data = null)             => AddTile(sprite, FPTile.PIT_BORDER_TEE_BOTTOM, data);
  public FloorPlanner AddPitBorderCapLeft(string sprite, FPData data = null)               => AddTile(sprite, FPTile.PIT_BORDER_CAP_LEFT, data);
  public FloorPlanner AddPitBorderCapRight(string sprite, FPData data = null)              => AddTile(sprite, FPTile.PIT_BORDER_CAP_RIGHT, data);
  public FloorPlanner AddPitBorderCapTop(string sprite, FPData data = null)                => AddTile(sprite, FPTile.PIT_BORDER_CAP_TOP, data);
  public FloorPlanner AddPitBorderCapBottom(string sprite, FPData data = null)             => AddTile(sprite, FPTile.PIT_BORDER_CAP_BOTTOM, data);
  public FloorPlanner AddPitBorderRightAndTopLeft(string sprite, FPData data = null)       => AddTile(sprite, FPTile.PIT_BORDER_RIGHT_AND_TOP_LEFT, data);
  public FloorPlanner AddPitBorderRightAndBottomLeft(string sprite, FPData data = null)    => AddTile(sprite, FPTile.PIT_BORDER_RIGHT_AND_BOTTOM_LEFT, data);
  public FloorPlanner AddPitBorderLeftAndTopRight(string sprite, FPData data = null)       => AddTile(sprite, FPTile.PIT_BORDER_LEFT_AND_TOP_RIGHT, data);
  public FloorPlanner AddPitBorderLeftAndBottomRight(string sprite, FPData data = null)    => AddTile(sprite, FPTile.PIT_BORDER_LEFT_AND_BOTTOM_RIGHT, data);
  public FloorPlanner AddPitBorderTopAndBottomLeft(string sprite, FPData data = null)      => AddTile(sprite, FPTile.PIT_BORDER_TOP_AND_BOTTOM_LEFT, data);
  public FloorPlanner AddPitBorderTopAndBottomRight(string sprite, FPData data = null)     => AddTile(sprite, FPTile.PIT_BORDER_TOP_AND_BOTTOM_RIGHT, data);
  public FloorPlanner AddPitBorderBottomAndTopLeft(string sprite, FPData data = null)      => AddTile(sprite, FPTile.PIT_BORDER_BOTTOM_AND_TOP_LEFT, data);
  public FloorPlanner AddPitBorderBottomAndTopRight(string sprite, FPData data = null)     => AddTile(sprite, FPTile.PIT_BORDER_BOTTOM_AND_TOP_RIGHT, data);
  public FloorPlanner AddPitBorderDiagonalTopLeft(string sprite, FPData data = null)       => AddTile(sprite, FPTile.PIT_BORDER_DIAGONAL_TOP_LEFT, data);
  public FloorPlanner AddPitBorderDiagonalBottomLeft(string sprite, FPData data = null)    => AddTile(sprite, FPTile.PIT_BORDER_DIAGONAL_BOTTOM_LEFT, data);
  public FloorPlanner AddPitBorderJunction(string sprite, FPData data = null)              => AddTile(sprite, FPTile.PIT_BORDER_JUNCTION, data);
  public FloorPlanner AddPitBorderAllSides(string sprite, FPData data = null)              => AddTile(sprite, FPTile.PIT_BORDER_ALL_SIDES, data);
  public FloorPlanner AddPitBorderHorizontal(string sprite, FPData data = null)            => AddTile(sprite, FPTile.PIT_BORDER_HORIZONTAL, data);
  public FloorPlanner AddPitBorderVertical(string sprite, FPData data = null)              => AddTile(sprite, FPTile.PIT_BORDER_VERTICAL, data);

  public FloorPlanner AddPitOverhangCenter(string sprite, FPData data = null)              => AddTile(sprite, FPTile.PIT_OVERHANG_CENTER, data);
  public FloorPlanner AddPitOverhangBottom(string sprite, FPData data = null)              => AddTile(sprite, FPTile.PIT_OVERHANG_BOTTOM, data);
  public FloorPlanner AddPitOverhangLeft(string sprite, FPData data = null)                => AddTile(sprite, FPTile.PIT_OVERHANG_LEFT, data);
  public FloorPlanner AddPitOverhangRight(string sprite, FPData data = null)               => AddTile(sprite, FPTile.PIT_OVERHANG_RIGHT, data);
  public FloorPlanner AddPitOverhangTop(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.PIT_OVERHANG_TOP, data);
  public FloorPlanner AddPitOverhangBottomLeft(string sprite, FPData data = null)          => AddTile(sprite, FPTile.PIT_OVERHANG_BOTTOM_LEFT, data);
  public FloorPlanner AddPitOverhangBottomRight(string sprite, FPData data = null)         => AddTile(sprite, FPTile.PIT_OVERHANG_BOTTOM_RIGHT, data);
  public FloorPlanner AddPitOverhangTopLeft(string sprite, FPData data = null)             => AddTile(sprite, FPTile.PIT_OVERHANG_TOP_LEFT, data);
  public FloorPlanner AddPitOverhangTopRight(string sprite, FPData data = null)            => AddTile(sprite, FPTile.PIT_OVERHANG_TOP_RIGHT, data);
  public FloorPlanner AddPitOverhangInnerBottomLeft(string sprite, FPData data = null)     => AddTile(sprite, FPTile.PIT_OVERHANG_INNER_BOTTOM_LEFT, data);
  public FloorPlanner AddPitOverhangInnerBottomRight(string sprite, FPData data = null)    => AddTile(sprite, FPTile.PIT_OVERHANG_INNER_BOTTOM_RIGHT, data);
  public FloorPlanner AddPitOverhangInnerTopLeft(string sprite, FPData data = null)        => AddTile(sprite, FPTile.PIT_OVERHANG_INNER_TOP_LEFT, data);
  public FloorPlanner AddPitOverhangInnerTopRight(string sprite, FPData data = null)       => AddTile(sprite, FPTile.PIT_OVERHANG_INNER_TOP_RIGHT, data);
  public FloorPlanner AddPitOverhangInnerLeft(string sprite, FPData data = null)           => AddTile(sprite, FPTile.PIT_OVERHANG_INNER_LEFT, data);
  public FloorPlanner AddPitOverhangInnerRight(string sprite, FPData data = null)          => AddTile(sprite, FPTile.PIT_OVERHANG_INNER_RIGHT, data);
  public FloorPlanner AddPitOverhangInnerTop(string sprite, FPData data = null)            => AddTile(sprite, FPTile.PIT_OVERHANG_INNER_TOP, data);
  public FloorPlanner AddPitOverhangInnerBottom(string sprite, FPData data = null)         => AddTile(sprite, FPTile.PIT_OVERHANG_INNER_BOTTOM, data);
  public FloorPlanner AddPitOverhangJointTopLeft(string sprite, FPData data = null)        => AddTile(sprite, FPTile.PIT_OVERHANG_JOINT_TOP_LEFT, data);
  public FloorPlanner AddPitOverhangJointTopRight(string sprite, FPData data = null)       => AddTile(sprite, FPTile.PIT_OVERHANG_JOINT_TOP_RIGHT, data);
  public FloorPlanner AddPitOverhangJointBottomLeft(string sprite, FPData data = null)     => AddTile(sprite, FPTile.PIT_OVERHANG_JOINT_BOTTOM_LEFT, data);
  public FloorPlanner AddPitOverhangJointBottomRight(string sprite, FPData data = null)    => AddTile(sprite, FPTile.PIT_OVERHANG_JOINT_BOTTOM_RIGHT, data);
  public FloorPlanner AddPitOverhangTeeLeft(string sprite, FPData data = null)             => AddTile(sprite, FPTile.PIT_OVERHANG_TEE_LEFT, data);
  public FloorPlanner AddPitOverhangTeeRight(string sprite, FPData data = null)            => AddTile(sprite, FPTile.PIT_OVERHANG_TEE_RIGHT, data);
  public FloorPlanner AddPitOverhangTeeTop(string sprite, FPData data = null)              => AddTile(sprite, FPTile.PIT_OVERHANG_TEE_TOP, data);
  public FloorPlanner AddPitOverhangTeeBottom(string sprite, FPData data = null)           => AddTile(sprite, FPTile.PIT_OVERHANG_TEE_BOTTOM, data);
  public FloorPlanner AddPitOverhangCapLeft(string sprite, FPData data = null)             => AddTile(sprite, FPTile.PIT_OVERHANG_CAP_LEFT, data);
  public FloorPlanner AddPitOverhangCapRight(string sprite, FPData data = null)            => AddTile(sprite, FPTile.PIT_OVERHANG_CAP_RIGHT, data);
  public FloorPlanner AddPitOverhangCapTop(string sprite, FPData data = null)              => AddTile(sprite, FPTile.PIT_OVERHANG_CAP_TOP, data);
  public FloorPlanner AddPitOverhangCapBottom(string sprite, FPData data = null)           => AddTile(sprite, FPTile.PIT_OVERHANG_CAP_BOTTOM, data);
  public FloorPlanner AddPitOverhangRightAndTopLeft(string sprite, FPData data = null)     => AddTile(sprite, FPTile.PIT_OVERHANG_RIGHT_AND_TOP_LEFT, data);
  public FloorPlanner AddPitOverhangRightAndBottomLeft(string sprite, FPData data = null)  => AddTile(sprite, FPTile.PIT_OVERHANG_RIGHT_AND_BOTTOM_LEFT, data);
  public FloorPlanner AddPitOverhangLeftAndTopRight(string sprite, FPData data = null)     => AddTile(sprite, FPTile.PIT_OVERHANG_LEFT_AND_TOP_RIGHT, data);
  public FloorPlanner AddPitOverhangLeftAndBottomRight(string sprite, FPData data = null)  => AddTile(sprite, FPTile.PIT_OVERHANG_LEFT_AND_BOTTOM_RIGHT, data);
  public FloorPlanner AddPitOverhangTopAndBottomLeft(string sprite, FPData data = null)    => AddTile(sprite, FPTile.PIT_OVERHANG_TOP_AND_BOTTOM_LEFT, data);
  public FloorPlanner AddPitOverhangTopAndBottomRight(string sprite, FPData data = null)   => AddTile(sprite, FPTile.PIT_OVERHANG_TOP_AND_BOTTOM_RIGHT, data);
  public FloorPlanner AddPitOverhangBottomAndTopLeft(string sprite, FPData data = null)    => AddTile(sprite, FPTile.PIT_OVERHANG_BOTTOM_AND_TOP_LEFT, data);
  public FloorPlanner AddPitOverhangBottomAndTopRight(string sprite, FPData data = null)   => AddTile(sprite, FPTile.PIT_OVERHANG_BOTTOM_AND_TOP_RIGHT, data);
  public FloorPlanner AddPitOverhangDiagonalTopLeft(string sprite, FPData data = null)     => AddTile(sprite, FPTile.PIT_OVERHANG_DIAGONAL_TOP_LEFT, data);
  public FloorPlanner AddPitOverhangDiagonalBottomLeft(string sprite, FPData data = null)  => AddTile(sprite, FPTile.PIT_OVERHANG_DIAGONAL_BOTTOM_LEFT, data);
  public FloorPlanner AddPitOverhangJunction(string sprite, FPData data = null)            => AddTile(sprite, FPTile.PIT_OVERHANG_JUNCTION, data);
  public FloorPlanner AddPitOverhangAllSides(string sprite, FPData data = null)            => AddTile(sprite, FPTile.PIT_OVERHANG_ALL_SIDES, data);
  public FloorPlanner AddPitOverhangHorizontal(string sprite, FPData data = null)          => AddTile(sprite, FPTile.PIT_OVERHANG_HORIZONTAL, data);
  public FloorPlanner AddPitOverhangVertical(string sprite, FPData data = null)            => AddTile(sprite, FPTile.PIT_OVERHANG_VERTICAL, data);

  public FloorPlanner AddFaceWallTop(string sprite, FPData data = null)                    => AddTile(sprite, FPTile.FACE_WALL_TOP, data);
  public FloorPlanner AddFaceWallBottom(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.FACE_WALL_BOTTOM, data);

  public FloorPlanner AddCarpetCenter(string sprite, FPData data = null)                   => AddTile(sprite, FPTile.CARPET_CENTER, data);
  public FloorPlanner AddCarpetBottom(string sprite, FPData data = null)                   => AddTile(sprite, FPTile.CARPET_BOTTOM, data);
  public FloorPlanner AddCarpetLeft(string sprite, FPData data = null)                     => AddTile(sprite, FPTile.CARPET_LEFT, data);
  public FloorPlanner AddCarpetRight(string sprite, FPData data = null)                    => AddTile(sprite, FPTile.CARPET_RIGHT, data);
  public FloorPlanner AddCarpetTop(string sprite, FPData data = null)                      => AddTile(sprite, FPTile.CARPET_TOP, data);
  public FloorPlanner AddCarpetBottomLeft(string sprite, FPData data = null)               => AddTile(sprite, FPTile.CARPET_BOTTOM_LEFT, data);
  public FloorPlanner AddCarpetBottomRight(string sprite, FPData data = null)              => AddTile(sprite, FPTile.CARPET_BOTTOM_RIGHT, data);
  public FloorPlanner AddCarpetTopLeft(string sprite, FPData data = null)                  => AddTile(sprite, FPTile.CARPET_TOP_LEFT, data);
  public FloorPlanner AddCarpetTopRight(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.CARPET_TOP_RIGHT, data);
  public FloorPlanner AddCarpetInnerBottomLeft(string sprite, FPData data = null)          => AddTile(sprite, FPTile.CARPET_INNER_BOTTOM_LEFT, data);
  public FloorPlanner AddCarpetInnerBottomRight(string sprite, FPData data = null)         => AddTile(sprite, FPTile.CARPET_INNER_BOTTOM_RIGHT, data);
  public FloorPlanner AddCarpetInnerTopLeft(string sprite, FPData data = null)             => AddTile(sprite, FPTile.CARPET_INNER_TOP_LEFT, data);
  public FloorPlanner AddCarpetInnerTopRight(string sprite, FPData data = null)            => AddTile(sprite, FPTile.CARPET_INNER_TOP_RIGHT, data);
  public FloorPlanner AddCarpetInnerLeft(string sprite, FPData data = null)                => AddTile(sprite, FPTile.CARPET_INNER_LEFT, data);
  public FloorPlanner AddCarpetInnerRight(string sprite, FPData data = null)               => AddTile(sprite, FPTile.CARPET_INNER_RIGHT, data);
  public FloorPlanner AddCarpetInnerTop(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.CARPET_INNER_TOP, data);
  public FloorPlanner AddCarpetInnerBottom(string sprite, FPData data = null)              => AddTile(sprite, FPTile.CARPET_INNER_BOTTOM, data);
  public FloorPlanner AddCarpetJointTopLeft(string sprite, FPData data = null)             => AddTile(sprite, FPTile.CARPET_JOINT_TOP_LEFT, data);
  public FloorPlanner AddCarpetJointTopRight(string sprite, FPData data = null)            => AddTile(sprite, FPTile.CARPET_JOINT_TOP_RIGHT, data);
  public FloorPlanner AddCarpetJointBottomLeft(string sprite, FPData data = null)          => AddTile(sprite, FPTile.CARPET_JOINT_BOTTOM_LEFT, data);
  public FloorPlanner AddCarpetJointBottomRight(string sprite, FPData data = null)         => AddTile(sprite, FPTile.CARPET_JOINT_BOTTOM_RIGHT, data);
  public FloorPlanner AddCarpetTeeLeft(string sprite, FPData data = null)                  => AddTile(sprite, FPTile.CARPET_TEE_LEFT, data);
  public FloorPlanner AddCarpetTeeRight(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.CARPET_TEE_RIGHT, data);
  public FloorPlanner AddCarpetTeeTop(string sprite, FPData data = null)                   => AddTile(sprite, FPTile.CARPET_TEE_TOP, data);
  public FloorPlanner AddCarpetTeeBottom(string sprite, FPData data = null)                => AddTile(sprite, FPTile.CARPET_TEE_BOTTOM, data);
  public FloorPlanner AddCarpetCapLeft(string sprite, FPData data = null)                  => AddTile(sprite, FPTile.CARPET_CAP_LEFT, data);
  public FloorPlanner AddCarpetCapRight(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.CARPET_CAP_RIGHT, data);
  public FloorPlanner AddCarpetCapTop(string sprite, FPData data = null)                   => AddTile(sprite, FPTile.CARPET_CAP_TOP, data);
  public FloorPlanner AddCarpetCapBottom(string sprite, FPData data = null)                => AddTile(sprite, FPTile.CARPET_CAP_BOTTOM, data);
  public FloorPlanner AddCarpetRightAndTopLeft(string sprite, FPData data = null)          => AddTile(sprite, FPTile.CARPET_RIGHT_AND_TOP_LEFT, data);
  public FloorPlanner AddCarpetRightAndBottomLeft(string sprite, FPData data = null)       => AddTile(sprite, FPTile.CARPET_RIGHT_AND_BOTTOM_LEFT, data);
  public FloorPlanner AddCarpetLeftAndTopRight(string sprite, FPData data = null)          => AddTile(sprite, FPTile.CARPET_LEFT_AND_TOP_RIGHT, data);
  public FloorPlanner AddCarpetLeftAndBottomRight(string sprite, FPData data = null)       => AddTile(sprite, FPTile.CARPET_LEFT_AND_BOTTOM_RIGHT, data);
  public FloorPlanner AddCarpetTopAndBottomLeft(string sprite, FPData data = null)         => AddTile(sprite, FPTile.CARPET_TOP_AND_BOTTOM_LEFT, data);
  public FloorPlanner AddCarpetTopAndBottomRight(string sprite, FPData data = null)        => AddTile(sprite, FPTile.CARPET_TOP_AND_BOTTOM_RIGHT, data);
  public FloorPlanner AddCarpetBottomAndTopLeft(string sprite, FPData data = null)         => AddTile(sprite, FPTile.CARPET_BOTTOM_AND_TOP_LEFT, data);
  public FloorPlanner AddCarpetBottomAndTopRight(string sprite, FPData data = null)        => AddTile(sprite, FPTile.CARPET_BOTTOM_AND_TOP_RIGHT, data);
  public FloorPlanner AddCarpetDiagonalTopLeft(string sprite, FPData data = null)          => AddTile(sprite, FPTile.CARPET_DIAGONAL_TOP_LEFT, data);
  public FloorPlanner AddCarpetDiagonalBottomLeft(string sprite, FPData data = null)       => AddTile(sprite, FPTile.CARPET_DIAGONAL_BOTTOM_LEFT, data);
  public FloorPlanner AddCarpetJunction(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.CARPET_JUNCTION, data);
  public FloorPlanner AddCarpetAllSides(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.CARPET_ALL_SIDES, data);
  public FloorPlanner AddCarpetHorizontal(string sprite, FPData data = null)               => AddTile(sprite, FPTile.CARPET_HORIZONTAL, data);
  public FloorPlanner AddCarpetVertical(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.CARPET_VERTICAL, data);

  public FloorPlanner AddBigFloorCenter(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.BIG_FLOOR_CENTER, data);
  public FloorPlanner AddBigFloorRight(string sprite, FPData data = null)                  => AddTile(sprite, FPTile.BIG_FLOOR_RIGHT, data);
  public FloorPlanner AddBigFloorLeft(string sprite, FPData data = null)                   => AddTile(sprite, FPTile.BIG_FLOOR_LEFT, data);
  public FloorPlanner AddBigFloorTop(string sprite, FPData data = null)                    => AddTile(sprite, FPTile.BIG_FLOOR_TOP, data);
  public FloorPlanner AddBigFloorBottom(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.BIG_FLOOR_BOTTOM, data);
  public FloorPlanner AddBigFloorTopRight(string sprite, FPData data = null)               => AddTile(sprite, FPTile.BIG_FLOOR_TOP_RIGHT, data);
  public FloorPlanner AddBigFloorTopLeft(string sprite, FPData data = null)                => AddTile(sprite, FPTile.BIG_FLOOR_TOP_LEFT, data);
  public FloorPlanner AddBigFloorBottomRight(string sprite, FPData data = null)            => AddTile(sprite, FPTile.BIG_FLOOR_BOTTOM_RIGHT, data);
  public FloorPlanner AddBigFloorBottomLeft(string sprite, FPData data = null)             => AddTile(sprite, FPTile.BIG_FLOOR_BOTTOM_LEFT, data);

  public FloorPlanner AddChannelCenter(string sprite, FPData data = null)                   => AddTile(sprite, FPTile.CHANNEL_CENTER, data);
  public FloorPlanner AddChannelBottom(string sprite, FPData data = null)                   => AddTile(sprite, FPTile.CHANNEL_BOTTOM, data);
  public FloorPlanner AddChannelLeft(string sprite, FPData data = null)                     => AddTile(sprite, FPTile.CHANNEL_LEFT, data);
  public FloorPlanner AddChannelRight(string sprite, FPData data = null)                    => AddTile(sprite, FPTile.CHANNEL_RIGHT, data);
  public FloorPlanner AddChannelTop(string sprite, FPData data = null)                      => AddTile(sprite, FPTile.CHANNEL_TOP, data);
  public FloorPlanner AddChannelBottomLeft(string sprite, FPData data = null)               => AddTile(sprite, FPTile.CHANNEL_BOTTOM_LEFT, data);
  public FloorPlanner AddChannelBottomRight(string sprite, FPData data = null)              => AddTile(sprite, FPTile.CHANNEL_BOTTOM_RIGHT, data);
  public FloorPlanner AddChannelTopLeft(string sprite, FPData data = null)                  => AddTile(sprite, FPTile.CHANNEL_TOP_LEFT, data);
  public FloorPlanner AddChannelTopRight(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.CHANNEL_TOP_RIGHT, data);
  public FloorPlanner AddChannelInnerBottomLeft(string sprite, FPData data = null)          => AddTile(sprite, FPTile.CHANNEL_INNER_BOTTOM_LEFT, data);
  public FloorPlanner AddChannelInnerBottomRight(string sprite, FPData data = null)         => AddTile(sprite, FPTile.CHANNEL_INNER_BOTTOM_RIGHT, data);
  public FloorPlanner AddChannelInnerTopLeft(string sprite, FPData data = null)             => AddTile(sprite, FPTile.CHANNEL_INNER_TOP_LEFT, data);
  public FloorPlanner AddChannelInnerTopRight(string sprite, FPData data = null)            => AddTile(sprite, FPTile.CHANNEL_INNER_TOP_RIGHT, data);
  public FloorPlanner AddChannelInnerLeft(string sprite, FPData data = null)                => AddTile(sprite, FPTile.CHANNEL_INNER_LEFT, data);
  public FloorPlanner AddChannelInnerRight(string sprite, FPData data = null)               => AddTile(sprite, FPTile.CHANNEL_INNER_RIGHT, data);
  public FloorPlanner AddChannelInnerTop(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.CHANNEL_INNER_TOP, data);
  public FloorPlanner AddChannelInnerBottom(string sprite, FPData data = null)              => AddTile(sprite, FPTile.CHANNEL_INNER_BOTTOM, data);
  public FloorPlanner AddChannelJointTopLeft(string sprite, FPData data = null)             => AddTile(sprite, FPTile.CHANNEL_JOINT_TOP_LEFT, data);
  public FloorPlanner AddChannelJointTopRight(string sprite, FPData data = null)            => AddTile(sprite, FPTile.CHANNEL_JOINT_TOP_RIGHT, data);
  public FloorPlanner AddChannelJointBottomLeft(string sprite, FPData data = null)          => AddTile(sprite, FPTile.CHANNEL_JOINT_BOTTOM_LEFT, data);
  public FloorPlanner AddChannelJointBottomRight(string sprite, FPData data = null)         => AddTile(sprite, FPTile.CHANNEL_JOINT_BOTTOM_RIGHT, data);
  public FloorPlanner AddChannelTeeLeft(string sprite, FPData data = null)                  => AddTile(sprite, FPTile.CHANNEL_TEE_LEFT, data);
  public FloorPlanner AddChannelTeeRight(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.CHANNEL_TEE_RIGHT, data);
  public FloorPlanner AddChannelTeeTop(string sprite, FPData data = null)                   => AddTile(sprite, FPTile.CHANNEL_TEE_TOP, data);
  public FloorPlanner AddChannelTeeBottom(string sprite, FPData data = null)                => AddTile(sprite, FPTile.CHANNEL_TEE_BOTTOM, data);
  public FloorPlanner AddChannelCapLeft(string sprite, FPData data = null)                  => AddTile(sprite, FPTile.CHANNEL_CAP_LEFT, data);
  public FloorPlanner AddChannelCapRight(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.CHANNEL_CAP_RIGHT, data);
  public FloorPlanner AddChannelCapTop(string sprite, FPData data = null)                   => AddTile(sprite, FPTile.CHANNEL_CAP_TOP, data);
  public FloorPlanner AddChannelCapBottom(string sprite, FPData data = null)                => AddTile(sprite, FPTile.CHANNEL_CAP_BOTTOM, data);
  public FloorPlanner AddChannelRightAndTopLeft(string sprite, FPData data = null)          => AddTile(sprite, FPTile.CHANNEL_RIGHT_AND_TOP_LEFT, data);
  public FloorPlanner AddChannelRightAndBottomLeft(string sprite, FPData data = null)       => AddTile(sprite, FPTile.CHANNEL_RIGHT_AND_BOTTOM_LEFT, data);
  public FloorPlanner AddChannelLeftAndTopRight(string sprite, FPData data = null)          => AddTile(sprite, FPTile.CHANNEL_LEFT_AND_TOP_RIGHT, data);
  public FloorPlanner AddChannelLeftAndBottomRight(string sprite, FPData data = null)       => AddTile(sprite, FPTile.CHANNEL_LEFT_AND_BOTTOM_RIGHT, data);
  public FloorPlanner AddChannelTopAndBottomLeft(string sprite, FPData data = null)         => AddTile(sprite, FPTile.CHANNEL_TOP_AND_BOTTOM_LEFT, data);
  public FloorPlanner AddChannelTopAndBottomRight(string sprite, FPData data = null)        => AddTile(sprite, FPTile.CHANNEL_TOP_AND_BOTTOM_RIGHT, data);
  public FloorPlanner AddChannelBottomAndTopLeft(string sprite, FPData data = null)         => AddTile(sprite, FPTile.CHANNEL_BOTTOM_AND_TOP_LEFT, data);
  public FloorPlanner AddChannelBottomAndTopRight(string sprite, FPData data = null)        => AddTile(sprite, FPTile.CHANNEL_BOTTOM_AND_TOP_RIGHT, data);
  public FloorPlanner AddChannelDiagonalTopLeft(string sprite, FPData data = null)          => AddTile(sprite, FPTile.CHANNEL_DIAGONAL_TOP_LEFT, data);
  public FloorPlanner AddChannelDiagonalBottomLeft(string sprite, FPData data = null)       => AddTile(sprite, FPTile.CHANNEL_DIAGONAL_BOTTOM_LEFT, data);
  public FloorPlanner AddChannelJunction(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.CHANNEL_JUNCTION, data);
  public FloorPlanner AddChannelAllSides(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.CHANNEL_ALL_SIDES, data);
  public FloorPlanner AddChannelHorizontal(string sprite, FPData data = null)               => AddTile(sprite, FPTile.CHANNEL_HORIZONTAL, data);
  public FloorPlanner AddChannelVertical(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.CHANNEL_VERTICAL, data);

  public FloorPlanner AddDecalCenter(string sprite, FPData data = null)                     => AddTile(sprite, FPTile.DECAL_CENTER, data);
  public FloorPlanner AddDecalBottom(string sprite, FPData data = null)                     => AddTile(sprite, FPTile.DECAL_BOTTOM, data);
  public FloorPlanner AddDecalLeft(string sprite, FPData data = null)                       => AddTile(sprite, FPTile.DECAL_LEFT, data);
  public FloorPlanner AddDecalRight(string sprite, FPData data = null)                      => AddTile(sprite, FPTile.DECAL_RIGHT, data);
  public FloorPlanner AddDecalTop(string sprite, FPData data = null)                        => AddTile(sprite, FPTile.DECAL_TOP, data);
  public FloorPlanner AddDecalBottomLeft(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.DECAL_BOTTOM_LEFT, data);
  public FloorPlanner AddDecalBottomRight(string sprite, FPData data = null)                => AddTile(sprite, FPTile.DECAL_BOTTOM_RIGHT, data);
  public FloorPlanner AddDecalTopLeft(string sprite, FPData data = null)                    => AddTile(sprite, FPTile.DECAL_TOP_LEFT, data);
  public FloorPlanner AddDecalTopRight(string sprite, FPData data = null)                   => AddTile(sprite, FPTile.DECAL_TOP_RIGHT, data);
  public FloorPlanner AddDecalInnerBottomLeft(string sprite, FPData data = null)            => AddTile(sprite, FPTile.DECAL_INNER_BOTTOM_LEFT, data);
  public FloorPlanner AddDecalInnerBottomRight(string sprite, FPData data = null)           => AddTile(sprite, FPTile.DECAL_INNER_BOTTOM_RIGHT, data);
  public FloorPlanner AddDecalInnerTopLeft(string sprite, FPData data = null)               => AddTile(sprite, FPTile.DECAL_INNER_TOP_LEFT, data);
  public FloorPlanner AddDecalInnerTopRight(string sprite, FPData data = null)              => AddTile(sprite, FPTile.DECAL_INNER_TOP_RIGHT, data);
  public FloorPlanner AddDecalInnerLeft(string sprite, FPData data = null)                  => AddTile(sprite, FPTile.DECAL_INNER_LEFT, data);
  public FloorPlanner AddDecalInnerRight(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.DECAL_INNER_RIGHT, data);
  public FloorPlanner AddDecalInnerTop(string sprite, FPData data = null)                   => AddTile(sprite, FPTile.DECAL_INNER_TOP, data);
  public FloorPlanner AddDecalInnerBottom(string sprite, FPData data = null)                => AddTile(sprite, FPTile.DECAL_INNER_BOTTOM, data);
  public FloorPlanner AddDecalJointTopLeft(string sprite, FPData data = null)               => AddTile(sprite, FPTile.DECAL_JOINT_TOP_LEFT, data);
  public FloorPlanner AddDecalJointTopRight(string sprite, FPData data = null)              => AddTile(sprite, FPTile.DECAL_JOINT_TOP_RIGHT, data);
  public FloorPlanner AddDecalJointBottomLeft(string sprite, FPData data = null)            => AddTile(sprite, FPTile.DECAL_JOINT_BOTTOM_LEFT, data);
  public FloorPlanner AddDecalJointBottomRight(string sprite, FPData data = null)           => AddTile(sprite, FPTile.DECAL_JOINT_BOTTOM_RIGHT, data);
  public FloorPlanner AddDecalTeeLeft(string sprite, FPData data = null)                    => AddTile(sprite, FPTile.DECAL_TEE_LEFT, data);
  public FloorPlanner AddDecalTeeRight(string sprite, FPData data = null)                   => AddTile(sprite, FPTile.DECAL_TEE_RIGHT, data);
  public FloorPlanner AddDecalTeeTop(string sprite, FPData data = null)                     => AddTile(sprite, FPTile.DECAL_TEE_TOP, data);
  public FloorPlanner AddDecalTeeBottom(string sprite, FPData data = null)                  => AddTile(sprite, FPTile.DECAL_TEE_BOTTOM, data);
  public FloorPlanner AddDecalCapLeft(string sprite, FPData data = null)                    => AddTile(sprite, FPTile.DECAL_CAP_LEFT, data);
  public FloorPlanner AddDecalCapRight(string sprite, FPData data = null)                   => AddTile(sprite, FPTile.DECAL_CAP_RIGHT, data);
  public FloorPlanner AddDecalCapTop(string sprite, FPData data = null)                     => AddTile(sprite, FPTile.DECAL_CAP_TOP, data);
  public FloorPlanner AddDecalCapBottom(string sprite, FPData data = null)                  => AddTile(sprite, FPTile.DECAL_CAP_BOTTOM, data);
  public FloorPlanner AddDecalRightAndTopLeft(string sprite, FPData data = null)            => AddTile(sprite, FPTile.DECAL_RIGHT_AND_TOP_LEFT, data);
  public FloorPlanner AddDecalRightAndBottomLeft(string sprite, FPData data = null)         => AddTile(sprite, FPTile.DECAL_RIGHT_AND_BOTTOM_LEFT, data);
  public FloorPlanner AddDecalLeftAndTopRight(string sprite, FPData data = null)            => AddTile(sprite, FPTile.DECAL_LEFT_AND_TOP_RIGHT, data);
  public FloorPlanner AddDecalLeftAndBottomRight(string sprite, FPData data = null)         => AddTile(sprite, FPTile.DECAL_LEFT_AND_BOTTOM_RIGHT, data);
  public FloorPlanner AddDecalTopAndBottomLeft(string sprite, FPData data = null)           => AddTile(sprite, FPTile.DECAL_TOP_AND_BOTTOM_LEFT, data);
  public FloorPlanner AddDecalTopAndBottomRight(string sprite, FPData data = null)          => AddTile(sprite, FPTile.DECAL_TOP_AND_BOTTOM_RIGHT, data);
  public FloorPlanner AddDecalBottomAndTopLeft(string sprite, FPData data = null)           => AddTile(sprite, FPTile.DECAL_BOTTOM_AND_TOP_LEFT, data);
  public FloorPlanner AddDecalBottomAndTopRight(string sprite, FPData data = null)          => AddTile(sprite, FPTile.DECAL_BOTTOM_AND_TOP_RIGHT, data);
  public FloorPlanner AddDecalDiagonalTopLeft(string sprite, FPData data = null)            => AddTile(sprite, FPTile.DECAL_DIAGONAL_TOP_LEFT, data);
  public FloorPlanner AddDecalDiagonalBottomLeft(string sprite, FPData data = null)         => AddTile(sprite, FPTile.DECAL_DIAGONAL_BOTTOM_LEFT, data);
  public FloorPlanner AddDecalJunction(string sprite, FPData data = null)                   => AddTile(sprite, FPTile.DECAL_JUNCTION, data);
  public FloorPlanner AddDecalAllSides(string sprite, FPData data = null)                   => AddTile(sprite, FPTile.DECAL_ALL_SIDES, data);
  public FloorPlanner AddDecalHorizontal(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.DECAL_HORIZONTAL, data);
  public FloorPlanner AddDecalVertical(string sprite, FPData data = null)                   => AddTile(sprite, FPTile.DECAL_VERTICAL, data);

  public FloorPlanner AddPatternCenter(string sprite, FPData data = null)                   => AddTile(sprite, FPTile.PATTERN_CENTER, data);
  public FloorPlanner AddPatternBottom(string sprite, FPData data = null)                   => AddTile(sprite, FPTile.PATTERN_BOTTOM, data);
  public FloorPlanner AddPatternLeft(string sprite, FPData data = null)                     => AddTile(sprite, FPTile.PATTERN_LEFT, data);
  public FloorPlanner AddPatternRight(string sprite, FPData data = null)                    => AddTile(sprite, FPTile.PATTERN_RIGHT, data);
  public FloorPlanner AddPatternTop(string sprite, FPData data = null)                      => AddTile(sprite, FPTile.PATTERN_TOP, data);
  public FloorPlanner AddPatternBottomLeft(string sprite, FPData data = null)               => AddTile(sprite, FPTile.PATTERN_BOTTOM_LEFT, data);
  public FloorPlanner AddPatternBottomRight(string sprite, FPData data = null)              => AddTile(sprite, FPTile.PATTERN_BOTTOM_RIGHT, data);
  public FloorPlanner AddPatternTopLeft(string sprite, FPData data = null)                  => AddTile(sprite, FPTile.PATTERN_TOP_LEFT, data);
  public FloorPlanner AddPatternTopRight(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.PATTERN_TOP_RIGHT, data);
  public FloorPlanner AddPatternInnerBottomLeft(string sprite, FPData data = null)          => AddTile(sprite, FPTile.PATTERN_INNER_BOTTOM_LEFT, data);
  public FloorPlanner AddPatternInnerBottomRight(string sprite, FPData data = null)         => AddTile(sprite, FPTile.PATTERN_INNER_BOTTOM_RIGHT, data);
  public FloorPlanner AddPatternInnerTopLeft(string sprite, FPData data = null)             => AddTile(sprite, FPTile.PATTERN_INNER_TOP_LEFT, data);
  public FloorPlanner AddPatternInnerTopRight(string sprite, FPData data = null)            => AddTile(sprite, FPTile.PATTERN_INNER_TOP_RIGHT, data);
  public FloorPlanner AddPatternInnerLeft(string sprite, FPData data = null)                => AddTile(sprite, FPTile.PATTERN_INNER_LEFT, data);
  public FloorPlanner AddPatternInnerRight(string sprite, FPData data = null)               => AddTile(sprite, FPTile.PATTERN_INNER_RIGHT, data);
  public FloorPlanner AddPatternInnerTop(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.PATTERN_INNER_TOP, data);
  public FloorPlanner AddPatternInnerBottom(string sprite, FPData data = null)              => AddTile(sprite, FPTile.PATTERN_INNER_BOTTOM, data);
  public FloorPlanner AddPatternJointTopLeft(string sprite, FPData data = null)             => AddTile(sprite, FPTile.PATTERN_JOINT_TOP_LEFT, data);
  public FloorPlanner AddPatternJointTopRight(string sprite, FPData data = null)            => AddTile(sprite, FPTile.PATTERN_JOINT_TOP_RIGHT, data);
  public FloorPlanner AddPatternJointBottomLeft(string sprite, FPData data = null)          => AddTile(sprite, FPTile.PATTERN_JOINT_BOTTOM_LEFT, data);
  public FloorPlanner AddPatternJointBottomRight(string sprite, FPData data = null)         => AddTile(sprite, FPTile.PATTERN_JOINT_BOTTOM_RIGHT, data);
  public FloorPlanner AddPatternTeeLeft(string sprite, FPData data = null)                  => AddTile(sprite, FPTile.PATTERN_TEE_LEFT, data);
  public FloorPlanner AddPatternTeeRight(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.PATTERN_TEE_RIGHT, data);
  public FloorPlanner AddPatternTeeTop(string sprite, FPData data = null)                   => AddTile(sprite, FPTile.PATTERN_TEE_TOP, data);
  public FloorPlanner AddPatternTeeBottom(string sprite, FPData data = null)                => AddTile(sprite, FPTile.PATTERN_TEE_BOTTOM, data);
  public FloorPlanner AddPatternCapLeft(string sprite, FPData data = null)                  => AddTile(sprite, FPTile.PATTERN_CAP_LEFT, data);
  public FloorPlanner AddPatternCapRight(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.PATTERN_CAP_RIGHT, data);
  public FloorPlanner AddPatternCapTop(string sprite, FPData data = null)                   => AddTile(sprite, FPTile.PATTERN_CAP_TOP, data);
  public FloorPlanner AddPatternCapBottom(string sprite, FPData data = null)                => AddTile(sprite, FPTile.PATTERN_CAP_BOTTOM, data);
  public FloorPlanner AddPatternRightAndTopLeft(string sprite, FPData data = null)          => AddTile(sprite, FPTile.PATTERN_RIGHT_AND_TOP_LEFT, data);
  public FloorPlanner AddPatternRightAndBottomLeft(string sprite, FPData data = null)       => AddTile(sprite, FPTile.PATTERN_RIGHT_AND_BOTTOM_LEFT, data);
  public FloorPlanner AddPatternLeftAndTopRight(string sprite, FPData data = null)          => AddTile(sprite, FPTile.PATTERN_LEFT_AND_TOP_RIGHT, data);
  public FloorPlanner AddPatternLeftAndBottomRight(string sprite, FPData data = null)       => AddTile(sprite, FPTile.PATTERN_LEFT_AND_BOTTOM_RIGHT, data);
  public FloorPlanner AddPatternTopAndBottomLeft(string sprite, FPData data = null)         => AddTile(sprite, FPTile.PATTERN_TOP_AND_BOTTOM_LEFT, data);
  public FloorPlanner AddPatternTopAndBottomRight(string sprite, FPData data = null)        => AddTile(sprite, FPTile.PATTERN_TOP_AND_BOTTOM_RIGHT, data);
  public FloorPlanner AddPatternBottomAndTopLeft(string sprite, FPData data = null)         => AddTile(sprite, FPTile.PATTERN_BOTTOM_AND_TOP_LEFT, data);
  public FloorPlanner AddPatternBottomAndTopRight(string sprite, FPData data = null)        => AddTile(sprite, FPTile.PATTERN_BOTTOM_AND_TOP_RIGHT, data);
  public FloorPlanner AddPatternDiagonalTopLeft(string sprite, FPData data = null)          => AddTile(sprite, FPTile.PATTERN_DIAGONAL_TOP_LEFT, data);
  public FloorPlanner AddPatternDiagonalBottomLeft(string sprite, FPData data = null)       => AddTile(sprite, FPTile.PATTERN_DIAGONAL_BOTTOM_LEFT, data);
  public FloorPlanner AddPatternJunction(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.PATTERN_JUNCTION, data);
  public FloorPlanner AddPatternAllSides(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.PATTERN_ALL_SIDES, data);
  public FloorPlanner AddPatternHorizontal(string sprite, FPData data = null)               => AddTile(sprite, FPTile.PATTERN_HORIZONTAL, data);
  public FloorPlanner AddPatternVertical(string sprite, FPData data = null)                 => AddTile(sprite, FPTile.PATTERN_VERTICAL, data);
}
