using Alexandria.ItemAPI; // CopyDefinitionFrom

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

// private / internal API
public partial class FloorPlanner
{
  /// <summary>Internal enum used for tracking which types of tiles have been processed so far and how to process them.</summary>
  private enum FPTile
  {
    FLOOR,

    WALL_TOP,
    WALL_BOTTOM,
    WALL_BOTTOM_LEFT,
    WALL_BOTTOM_RIGHT,
    WALL_BOTTOM_BOTH,
    WALL_EDGE_TOP_LEFT,
    WALL_EDGE_TOP_RIGHT,
    WALL_EDGE_BOTTOM_LEFT,
    WALL_EDGE_BOTTOM_RIGHT,

    CEILING_CENTER,
    CEILING_BOTTOM,
    CEILING_LEFT,
    CEILING_RIGHT,
    CEILING_TOP,
    CEILING_BOTTOM_LEFT,
    CEILING_BOTTOM_RIGHT,
    CEILING_TOP_LEFT,
    CEILING_TOP_RIGHT,
    CEILING_INNER_BOTTOM_LEFT,
    CEILING_INNER_BOTTOM_RIGHT,
    CEILING_INNER_TOP_LEFT,
    CEILING_INNER_TOP_RIGHT,
    CEILING_INNER_LEFT,
    CEILING_INNER_RIGHT,
    CEILING_INNER_TOP,
    CEILING_INNER_BOTTOM,
    CEILING_JOINT_TOP_LEFT,
    CEILING_JOINT_TOP_RIGHT,
    CEILING_JOINT_BOTTOM_LEFT,
    CEILING_JOINT_BOTTOM_RIGHT,
    CEILING_TEE_LEFT,
    CEILING_TEE_RIGHT,
    CEILING_TEE_TOP,
    CEILING_TEE_BOTTOM,
    CEILING_CAP_LEFT,
    CEILING_CAP_RIGHT,
    CEILING_CAP_TOP,
    CEILING_CAP_BOTTOM,
    CEILING_RIGHT_AND_TOP_LEFT,
    CEILING_RIGHT_AND_BOTTOM_LEFT,
    CEILING_LEFT_AND_TOP_RIGHT,
    CEILING_LEFT_AND_BOTTOM_RIGHT,
    CEILING_TOP_AND_BOTTOM_LEFT,
    CEILING_TOP_AND_BOTTOM_RIGHT,
    CEILING_BOTTOM_AND_TOP_LEFT,
    CEILING_BOTTOM_AND_TOP_RIGHT,
    CEILING_DIAGONAL_BOTTOM_LEFT,
    CEILING_DIAGONAL_TOP_LEFT,
    CEILING_JUNCTION,
    CEILING_ALL_SIDES,
    CEILING_HORIZONTAL,
    CEILING_VERTICAL,

    PIT_WALL_HIGH,
    PIT_WALL_LOW,
    PIT_FLOOR_HIGH,
    PIT_FLOOR_LOW,

    FLOOR_BORDER_CENTER,
    FLOOR_BORDER_BOTTOM,
    FLOOR_BORDER_LEFT,
    FLOOR_BORDER_RIGHT,
    FLOOR_BORDER_TOP,
    FLOOR_BORDER_BOTTOM_LEFT,
    FLOOR_BORDER_BOTTOM_RIGHT,
    FLOOR_BORDER_TOP_LEFT,
    FLOOR_BORDER_TOP_RIGHT,
    FLOOR_BORDER_INNER_BOTTOM_LEFT,
    FLOOR_BORDER_INNER_BOTTOM_RIGHT,
    FLOOR_BORDER_INNER_TOP_LEFT,
    FLOOR_BORDER_INNER_TOP_RIGHT,
    FLOOR_BORDER_INNER_LEFT,
    FLOOR_BORDER_INNER_RIGHT,
    FLOOR_BORDER_INNER_TOP,
    FLOOR_BORDER_INNER_BOTTOM,
    FLOOR_BORDER_JOINT_TOP_LEFT,
    FLOOR_BORDER_JOINT_TOP_RIGHT,
    FLOOR_BORDER_JOINT_BOTTOM_LEFT,
    FLOOR_BORDER_JOINT_BOTTOM_RIGHT,
    FLOOR_BORDER_TEE_LEFT,
    FLOOR_BORDER_TEE_RIGHT,
    FLOOR_BORDER_TEE_TOP,
    FLOOR_BORDER_TEE_BOTTOM,
    FLOOR_BORDER_CAP_LEFT,
    FLOOR_BORDER_CAP_RIGHT,
    FLOOR_BORDER_CAP_TOP,
    FLOOR_BORDER_CAP_BOTTOM,
    FLOOR_BORDER_RIGHT_AND_TOP_LEFT,
    FLOOR_BORDER_RIGHT_AND_BOTTOM_LEFT,
    FLOOR_BORDER_LEFT_AND_TOP_RIGHT,
    FLOOR_BORDER_LEFT_AND_BOTTOM_RIGHT,
    FLOOR_BORDER_TOP_AND_BOTTOM_LEFT,
    FLOOR_BORDER_TOP_AND_BOTTOM_RIGHT,
    FLOOR_BORDER_BOTTOM_AND_TOP_LEFT,
    FLOOR_BORDER_BOTTOM_AND_TOP_RIGHT,
    FLOOR_BORDER_DIAGONAL_BOTTOM_LEFT,
    FLOOR_BORDER_DIAGONAL_TOP_LEFT,
    FLOOR_BORDER_JUNCTION,
    FLOOR_BORDER_ALL_SIDES,
    FLOOR_BORDER_HORIZONTAL,
    FLOOR_BORDER_VERTICAL,

    PIT_BORDER_CENTER,
    PIT_BORDER_BOTTOM,
    PIT_BORDER_LEFT,
    PIT_BORDER_RIGHT,
    PIT_BORDER_TOP,
    PIT_BORDER_BOTTOM_LEFT,
    PIT_BORDER_BOTTOM_RIGHT,
    PIT_BORDER_TOP_LEFT,
    PIT_BORDER_TOP_RIGHT,
    PIT_BORDER_INNER_BOTTOM_LEFT,
    PIT_BORDER_INNER_BOTTOM_RIGHT,
    PIT_BORDER_INNER_TOP_LEFT,
    PIT_BORDER_INNER_TOP_RIGHT,
    PIT_BORDER_INNER_LEFT,
    PIT_BORDER_INNER_RIGHT,
    PIT_BORDER_INNER_TOP,
    PIT_BORDER_INNER_BOTTOM,
    PIT_BORDER_JOINT_TOP_LEFT,
    PIT_BORDER_JOINT_TOP_RIGHT,
    PIT_BORDER_JOINT_BOTTOM_LEFT,
    PIT_BORDER_JOINT_BOTTOM_RIGHT,
    PIT_BORDER_TEE_LEFT,
    PIT_BORDER_TEE_RIGHT,
    PIT_BORDER_TEE_TOP,
    PIT_BORDER_TEE_BOTTOM,
    PIT_BORDER_CAP_LEFT,
    PIT_BORDER_CAP_RIGHT,
    PIT_BORDER_CAP_TOP,
    PIT_BORDER_CAP_BOTTOM,
    PIT_BORDER_RIGHT_AND_TOP_LEFT,
    PIT_BORDER_RIGHT_AND_BOTTOM_LEFT,
    PIT_BORDER_LEFT_AND_TOP_RIGHT,
    PIT_BORDER_LEFT_AND_BOTTOM_RIGHT,
    PIT_BORDER_TOP_AND_BOTTOM_LEFT,
    PIT_BORDER_TOP_AND_BOTTOM_RIGHT,
    PIT_BORDER_BOTTOM_AND_TOP_LEFT,
    PIT_BORDER_BOTTOM_AND_TOP_RIGHT,
    PIT_BORDER_DIAGONAL_BOTTOM_LEFT,
    PIT_BORDER_DIAGONAL_TOP_LEFT,
    PIT_BORDER_JUNCTION,
    PIT_BORDER_ALL_SIDES,
    PIT_BORDER_HORIZONTAL,
    PIT_BORDER_VERTICAL,

    PIT_OVERHANG_CENTER,
    PIT_OVERHANG_BOTTOM,
    PIT_OVERHANG_LEFT,
    PIT_OVERHANG_RIGHT,
    PIT_OVERHANG_TOP,
    PIT_OVERHANG_BOTTOM_LEFT,
    PIT_OVERHANG_BOTTOM_RIGHT,
    PIT_OVERHANG_TOP_LEFT,
    PIT_OVERHANG_TOP_RIGHT,
    PIT_OVERHANG_INNER_BOTTOM_LEFT,
    PIT_OVERHANG_INNER_BOTTOM_RIGHT,
    PIT_OVERHANG_INNER_TOP_LEFT,
    PIT_OVERHANG_INNER_TOP_RIGHT,
    PIT_OVERHANG_INNER_LEFT,
    PIT_OVERHANG_INNER_RIGHT,
    PIT_OVERHANG_INNER_TOP,
    PIT_OVERHANG_INNER_BOTTOM,
    PIT_OVERHANG_JOINT_TOP_LEFT,
    PIT_OVERHANG_JOINT_TOP_RIGHT,
    PIT_OVERHANG_JOINT_BOTTOM_LEFT,
    PIT_OVERHANG_JOINT_BOTTOM_RIGHT,
    PIT_OVERHANG_TEE_LEFT,
    PIT_OVERHANG_TEE_RIGHT,
    PIT_OVERHANG_TEE_TOP,
    PIT_OVERHANG_TEE_BOTTOM,
    PIT_OVERHANG_CAP_LEFT,
    PIT_OVERHANG_CAP_RIGHT,
    PIT_OVERHANG_CAP_TOP,
    PIT_OVERHANG_CAP_BOTTOM,
    PIT_OVERHANG_RIGHT_AND_TOP_LEFT,
    PIT_OVERHANG_RIGHT_AND_BOTTOM_LEFT,
    PIT_OVERHANG_LEFT_AND_TOP_RIGHT,
    PIT_OVERHANG_LEFT_AND_BOTTOM_RIGHT,
    PIT_OVERHANG_TOP_AND_BOTTOM_LEFT,
    PIT_OVERHANG_TOP_AND_BOTTOM_RIGHT,
    PIT_OVERHANG_BOTTOM_AND_TOP_LEFT,
    PIT_OVERHANG_BOTTOM_AND_TOP_RIGHT,
    PIT_OVERHANG_DIAGONAL_BOTTOM_LEFT,
    PIT_OVERHANG_DIAGONAL_TOP_LEFT,
    PIT_OVERHANG_JUNCTION,
    PIT_OVERHANG_ALL_SIDES,
    PIT_OVERHANG_HORIZONTAL,
    PIT_OVERHANG_VERTICAL,

    FACE_WALL_TOP,
    FACE_WALL_BOTTOM,

    CARPET_CENTER,
    CARPET_BOTTOM,
    CARPET_LEFT,
    CARPET_RIGHT,
    CARPET_TOP,
    CARPET_BOTTOM_LEFT,
    CARPET_BOTTOM_RIGHT,
    CARPET_TOP_LEFT,
    CARPET_TOP_RIGHT,
    CARPET_INNER_BOTTOM_LEFT,
    CARPET_INNER_BOTTOM_RIGHT,
    CARPET_INNER_TOP_LEFT,
    CARPET_INNER_TOP_RIGHT,
    CARPET_INNER_LEFT,
    CARPET_INNER_RIGHT,
    CARPET_INNER_TOP,
    CARPET_INNER_BOTTOM,
    CARPET_JOINT_TOP_LEFT,
    CARPET_JOINT_TOP_RIGHT,
    CARPET_JOINT_BOTTOM_LEFT,
    CARPET_JOINT_BOTTOM_RIGHT,
    CARPET_TEE_LEFT,
    CARPET_TEE_RIGHT,
    CARPET_TEE_TOP,
    CARPET_TEE_BOTTOM,
    CARPET_CAP_LEFT,
    CARPET_CAP_RIGHT,
    CARPET_CAP_TOP,
    CARPET_CAP_BOTTOM,
    CARPET_RIGHT_AND_TOP_LEFT,
    CARPET_RIGHT_AND_BOTTOM_LEFT,
    CARPET_LEFT_AND_TOP_RIGHT,
    CARPET_LEFT_AND_BOTTOM_RIGHT,
    CARPET_TOP_AND_BOTTOM_LEFT,
    CARPET_TOP_AND_BOTTOM_RIGHT,
    CARPET_BOTTOM_AND_TOP_LEFT,
    CARPET_BOTTOM_AND_TOP_RIGHT,
    CARPET_DIAGONAL_BOTTOM_LEFT,
    CARPET_DIAGONAL_TOP_LEFT,
    CARPET_JUNCTION,
    CARPET_ALL_SIDES,
    CARPET_HORIZONTAL,
    CARPET_VERTICAL,

    BIG_FLOOR_CENTER,
    BIG_FLOOR_RIGHT,
    BIG_FLOOR_LEFT,
    BIG_FLOOR_TOP,
    BIG_FLOOR_BOTTOM,
    BIG_FLOOR_TOP_RIGHT,
    BIG_FLOOR_TOP_LEFT,
    BIG_FLOOR_BOTTOM_RIGHT,
    BIG_FLOOR_BOTTOM_LEFT,

    CHANNEL_CENTER,
    CHANNEL_BOTTOM,
    CHANNEL_LEFT,
    CHANNEL_RIGHT,
    CHANNEL_TOP,
    CHANNEL_BOTTOM_LEFT,
    CHANNEL_BOTTOM_RIGHT,
    CHANNEL_TOP_LEFT,
    CHANNEL_TOP_RIGHT,
    CHANNEL_INNER_BOTTOM_LEFT,
    CHANNEL_INNER_BOTTOM_RIGHT,
    CHANNEL_INNER_TOP_LEFT,
    CHANNEL_INNER_TOP_RIGHT,
    CHANNEL_INNER_LEFT,
    CHANNEL_INNER_RIGHT,
    CHANNEL_INNER_TOP,
    CHANNEL_INNER_BOTTOM,
    CHANNEL_JOINT_TOP_LEFT,
    CHANNEL_JOINT_TOP_RIGHT,
    CHANNEL_JOINT_BOTTOM_LEFT,
    CHANNEL_JOINT_BOTTOM_RIGHT,
    CHANNEL_TEE_LEFT,
    CHANNEL_TEE_RIGHT,
    CHANNEL_TEE_TOP,
    CHANNEL_TEE_BOTTOM,
    CHANNEL_CAP_LEFT,
    CHANNEL_CAP_RIGHT,
    CHANNEL_CAP_TOP,
    CHANNEL_CAP_BOTTOM,
    CHANNEL_RIGHT_AND_TOP_LEFT,
    CHANNEL_RIGHT_AND_BOTTOM_LEFT,
    CHANNEL_LEFT_AND_TOP_RIGHT,
    CHANNEL_LEFT_AND_BOTTOM_RIGHT,
    CHANNEL_TOP_AND_BOTTOM_LEFT,
    CHANNEL_TOP_AND_BOTTOM_RIGHT,
    CHANNEL_BOTTOM_AND_TOP_LEFT,
    CHANNEL_BOTTOM_AND_TOP_RIGHT,
    CHANNEL_DIAGONAL_BOTTOM_LEFT,
    CHANNEL_DIAGONAL_TOP_LEFT,
    CHANNEL_JUNCTION,
    CHANNEL_ALL_SIDES,
    CHANNEL_HORIZONTAL,
    CHANNEL_VERTICAL,

    DECAL_CENTER,
    DECAL_BOTTOM,
    DECAL_LEFT,
    DECAL_RIGHT,
    DECAL_TOP,
    DECAL_BOTTOM_LEFT,
    DECAL_BOTTOM_RIGHT,
    DECAL_TOP_LEFT,
    DECAL_TOP_RIGHT,
    DECAL_INNER_BOTTOM_LEFT,
    DECAL_INNER_BOTTOM_RIGHT,
    DECAL_INNER_TOP_LEFT,
    DECAL_INNER_TOP_RIGHT,
    DECAL_INNER_LEFT,
    DECAL_INNER_RIGHT,
    DECAL_INNER_TOP,
    DECAL_INNER_BOTTOM,
    DECAL_JOINT_TOP_LEFT,
    DECAL_JOINT_TOP_RIGHT,
    DECAL_JOINT_BOTTOM_LEFT,
    DECAL_JOINT_BOTTOM_RIGHT,
    DECAL_TEE_LEFT,
    DECAL_TEE_RIGHT,
    DECAL_TEE_TOP,
    DECAL_TEE_BOTTOM,
    DECAL_CAP_LEFT,
    DECAL_CAP_RIGHT,
    DECAL_CAP_TOP,
    DECAL_CAP_BOTTOM,
    DECAL_RIGHT_AND_TOP_LEFT,
    DECAL_RIGHT_AND_BOTTOM_LEFT,
    DECAL_LEFT_AND_TOP_RIGHT,
    DECAL_LEFT_AND_BOTTOM_RIGHT,
    DECAL_TOP_AND_BOTTOM_LEFT,
    DECAL_TOP_AND_BOTTOM_RIGHT,
    DECAL_BOTTOM_AND_TOP_LEFT,
    DECAL_BOTTOM_AND_TOP_RIGHT,
    DECAL_DIAGONAL_BOTTOM_LEFT,
    DECAL_DIAGONAL_TOP_LEFT,
    DECAL_JUNCTION,
    DECAL_ALL_SIDES,
    DECAL_HORIZONTAL,
    DECAL_VERTICAL,

    PATTERN_CENTER,
    PATTERN_BOTTOM,
    PATTERN_LEFT,
    PATTERN_RIGHT,
    PATTERN_TOP,
    PATTERN_BOTTOM_LEFT,
    PATTERN_BOTTOM_RIGHT,
    PATTERN_TOP_LEFT,
    PATTERN_TOP_RIGHT,
    PATTERN_INNER_BOTTOM_LEFT,
    PATTERN_INNER_BOTTOM_RIGHT,
    PATTERN_INNER_TOP_LEFT,
    PATTERN_INNER_TOP_RIGHT,
    PATTERN_INNER_LEFT,
    PATTERN_INNER_RIGHT,
    PATTERN_INNER_TOP,
    PATTERN_INNER_BOTTOM,
    PATTERN_JOINT_TOP_LEFT,
    PATTERN_JOINT_TOP_RIGHT,
    PATTERN_JOINT_BOTTOM_LEFT,
    PATTERN_JOINT_BOTTOM_RIGHT,
    PATTERN_TEE_LEFT,
    PATTERN_TEE_RIGHT,
    PATTERN_TEE_TOP,
    PATTERN_TEE_BOTTOM,
    PATTERN_CAP_LEFT,
    PATTERN_CAP_RIGHT,
    PATTERN_CAP_TOP,
    PATTERN_CAP_BOTTOM,
    PATTERN_RIGHT_AND_TOP_LEFT,
    PATTERN_RIGHT_AND_BOTTOM_LEFT,
    PATTERN_LEFT_AND_TOP_RIGHT,
    PATTERN_LEFT_AND_BOTTOM_RIGHT,
    PATTERN_TOP_AND_BOTTOM_LEFT,
    PATTERN_TOP_AND_BOTTOM_RIGHT,
    PATTERN_BOTTOM_AND_TOP_LEFT,
    PATTERN_BOTTOM_AND_TOP_RIGHT,
    PATTERN_DIAGONAL_BOTTOM_LEFT,
    PATTERN_DIAGONAL_TOP_LEFT,
    PATTERN_JUNCTION,
    PATTERN_ALL_SIDES,
    PATTERN_HORIZONTAL,
    PATTERN_VERTICAL,

    // multi-tile types
    PIT_WALL_HIGH_ALL,
    // special value indicating we have a raw callback function to select a specific grid from the DungeonMaterial
    RAW,
    // special final enum value
    LAST,
  }

  /// <summary>Internal structure for processing various FPTile types either at the TileIndices level or at the DungeonMaterial level.</summary>
  internal struct TileProcessor
  {
    public Action<int, bool> processor;
    public Action<int, DungeonMaterial, bool> materialProcessor;

    public TileProcessor(
      Action<int, bool> processor = null,
      Action<int, DungeonMaterial, bool> materialProcessor = null)
    {
      this.processor         = processor;
      this.materialProcessor = materialProcessor;
    }
  }

  /// <summary>An internal list of TileProcessors for each valid FPTile type.</summary>
  private static readonly TileProcessor[] _TileProcessors = InitTileProcessors();

  /// <summary>The standard set of collider vertices used by all valid tiles.</summary>
  private static readonly Vector3[] _StandardTileColliderVertices = new Vector3[] {
    new Vector3(0f, 1f, -1f),
    new Vector3(0f, 1f, 1f),
    new Vector3(0f, 0f, -1f),
    new Vector3(0f, 0f, 1f),
    new Vector3(1f, 0f, -1f),
    new Vector3(1f, 0f, 1f),
    new Vector3(1f, 1f, -1f),
    new Vector3(1f, 1f, 1f)
  };

  /// <summary>Tile types that do not count as walls.</summary>
  private static readonly FPTile[] _NonWalls = [
    FPTile.FLOOR,
    FPTile.PIT_WALL_HIGH_ALL,
    FPTile.PIT_WALL_HIGH,
    FPTile.PIT_WALL_LOW,
    FPTile.PIT_FLOOR_HIGH,
    FPTile.PIT_FLOOR_LOW,
  ];

  /// <summary>Tile types that count as low walls, which block players and enemies, but not bullets.</summary>
  private static readonly FPTile[] _LowWalls = [
    FPTile.FACE_WALL_BOTTOM,
    FPTile.WALL_EDGE_BOTTOM_LEFT,
    FPTile.WALL_EDGE_BOTTOM_RIGHT,
    FPTile.WALL_BOTTOM,
    FPTile.WALL_BOTTOM_LEFT,
    FPTile.WALL_BOTTOM_RIGHT,
    FPTile.WALL_BOTTOM_BOTH,
  ];

  /// <summary>The currently active FloorPlanner. Attempting to modify an inactive or already-assembler FloorPlanner is undefined behavior.</summary>
  private static FloorPlanner _ActiveFP = null;
  /// <summary>The currently active tile weight, assigned here to avoid callback hell.</summary>
  private static float _ActiveWeight = 1.0f;

  /// <summary>A custom set of TileIndices built and tracked by the FloorPlanner. Dungeons inherit these TileIndices via SetFloorPlan().</summary>
  internal TileIndices _tileIndices = null;
  /// <summary>A custom list of DungeonMaterials built and tracked by the FloorPlanner. Dungeons inherit these DungeonMaterials via SetFloorPlan().</summary>
  internal DungeonMaterial[] _allMaterials = null;
  /// <summary>Whether the FloorPlanner has been assembled via a call to Assemble(). The FloorPlanner can no longer be modified once assembled.</summary>
  internal bool _assembled = false;

  /// <summary>Accessor for _currentFloorPattern that raises an exception if it's invalid.</summary>
  private TileIndexGrid _BigFloor => (_currentBigFloor != null) ? _currentBigFloor :
    throw new FieldAccessException("attempted to add a big floor tile without an active big floor");
  /// <summary>Accessor for _currentCarpet that raises an exception if it's invalid.</summary>
  private TileIndexGrid _Carpet => (_currentCarpet != null) ? _currentCarpet :
    throw new FieldAccessException("attempted to add a carpet tile without an active carpet");
  /// <summary>Accessor for _currentFacewall that raises an exception if it's invalid.</summary>
  private FacewallIndexGridDefinition _Facewall => (_currentFacewall != null) ? _currentFacewall :
    throw new FieldAccessException("attempted to add a facewall tile without an active facewall");
  /// <summary>Accessor for _currentChannel that raises an exception if it's invalid.</summary>
  private TileIndexGrid _Channel => (_currentChannel != null) ? _currentChannel :
    throw new FieldAccessException("attempted to add a channel tile without an active channel");
  /// <summary>Accessor for _currentDecal that raises an exception if it's invalid.</summary>
  private TileIndexGrid _Decal => (_currentDecal != null) ? _currentDecal :
    throw new FieldAccessException("attempted to add a decal tile without an active decal");
  /// <summary>Accessor for _currentPattern that raises an exception if it's invalid.</summary>
  private TileIndexGrid _Pattern => (_currentPattern != null) ? _currentPattern :
    throw new FieldAccessException("attempted to add a pattern tile without an active pattern");

  private TilesetFlagType _processedFlags = 0;
  private bool[] _processedSpecialFlags = new bool[(int)FPTile.LAST];
  private tk2dSpriteCollectionData _tileset = null;
  private tk2dSpriteCollectionData _setupCollection = null;
  private HashSet<tk2dSpriteDefinition> _processedDefs = new();
  private int _nextDefIndex = 0;
  private List<tk2dSpriteDefinition> _pendingDefs = new();
  private List<DungeonMaterial> _activeMaterials = new();
  private List<Material> _aoMaterials = null;
  private List<TileIndexGrid> _bigFloors = new();
  private TileIndexGrid _currentBigFloor = null;
  private List<TileIndexGrid> _carpets = new();
  private TileIndexGrid _currentCarpet = null;
  private List<FacewallIndexGridDefinition> _facewalls = new();
  private FacewallIndexGridDefinition _currentFacewall = null;
  private List<TileIndexGrid> _channels = new();
  private TileIndexGrid _currentChannel = null;
  private List<TileIndexGrid> _decals = new();
  private TileIndexGrid _currentDecal = null;
  private List<TileIndexGrid> _patterns = new();
  private TileIndexGrid _currentPattern = null;
  private bool _unifyMaterials = true;
  private int _debugLevel = 0;

  /// <summary>FloorPlanner's constructor is private, as FloorPlanner should only be constructed via FloorPlanner.Create()</summary>
  private FloorPlanner() { }

  /// <summary>Log a debug message if the current _debugLevel is high enough.</summary>
  internal void DebugLog(string s, int level)
  {
    if (this._debugLevel >= level)
      ETGModConsole.Log($"FloorPlanner: {s}");
  }

  /// <summary>Logs an important warning message regardless of debug settings.</summary>
  internal void DebugWarn(string s)
  {
    ETGModConsole.Log($"<color=#ffffaaff>FloorPlanner: {s}</color>");
  }

  /// <summary>Logs a critical failure error message regardless of debug settings.</summary>
  internal void DebugError(string s, Exception e)
  {
    ETGModConsole.Log($"<color=#ffaaaaff>FloorPlanner: {s}: {e.Message}</color>");
    if (this._debugLevel >= 3)
      foreach (string line in e.StackTrace.Split('\n'))
        ETGModConsole.Log(line);
  }

  /// <summary>Create a new FloorPlanner for building a tileset out of. Called automatically by DungeonFactory.</summary>
  internal static FloorPlanner Create(Dungeon dungeon, int debugLevel = 0)
  {
    // create a new FloorPlanner
    FloorPlanner fp = _ActiveFP = new();
    // set the initial debug level
    fp._debugLevel = debugLevel;
    // deep copy all of the DungeonMaterials from the reference dungeon
    fp._allMaterials = dungeon.roomMaterialDefinitions.Select(dm => dm.Clone()).ToArray();
    // duplicate the original tileset and add placeholder sprites
    fp._tileset = fp.CreateBasicTileset(dungeon.tileIndices);
    // duplicate the TileIndices
    fp._tileIndices = dungeon.tileIndices.Clone();
    // set the sprite collection for our new TileIndices to our placholder tileset
    fp._tileIndices.dungeonCollection = fp._tileset;
    // determine the number of sprite definitions currently in the placeholder tileset
    fp._nextDefIndex = fp._tileset.spriteDefinitions.Length;
    // determine and preprocess the unique materials for the Dungeon
    foreach (DungeonMaterial dm in fp._allMaterials)
      fp._activeMaterials.AddUnique(dm);
    // preprocess our TileIndices and DungeonMaterials to make things we understand work sanely
    fp.PreprocessFloorPlan();
    // apply some hacks to make things we don't understand work sanely
    fp.ApplyTemporaryHackyFixesForThingsWeDontUnderstand();
    // return the FloorPlanner for further processing
    return fp;
  }

  /// <summary>Mark a FloorPlanner as finalized and ready for use. Called automatically by DungeonFactory.</summary>
  internal FloorPlanner Assemble()
  {
    if (this._assembled)
    {
      DebugWarn($"tried to assemble a floor plan that was already assembled!");
      return null;
    }

    // add all of the new sprite definitions that we need
    int oldLength = this._tileset.spriteDefinitions.Length;
    int curLength = oldLength;
    DebugLog($"Assembling {this._pendingDefs.Count} new tile definitions", 1);
    Array.Resize(ref this._tileset.spriteDefinitions, curLength + this._pendingDefs.Count);
    List<Material> pendingMaterials = new();
    if (this._pendingDefs.Count > 0)
    {
      if (this._unifyMaterials)
      {
        DebugLog($"Unifying materials for pending sprite definitions", 2);
        Material defaultTilesetMaterial = this._pendingDefs[0].materialInst;
        if (!this._tileset.materials.Contains(defaultTilesetMaterial))
          pendingMaterials.AddUnique(defaultTilesetMaterial);
        foreach (tk2dSpriteDefinition newDef in this._pendingDefs)
        {
          this._tileset.spriteDefinitions[curLength++] = newDef;
          newDef.material = newDef.materialInst = defaultTilesetMaterial;
        }
      }
      else
      {
        DebugLog($"Gathering materials for pending sprite definitions", 2);
        foreach (tk2dSpriteDefinition newDef in this._pendingDefs)
        {
          this._tileset.spriteDefinitions[curLength++] = newDef;
          if (!this._tileset.materials.Contains(newDef.materialInst))
            pendingMaterials.AddUnique(newDef.materialInst);
        }
      }
    }

    // fix up material for sprite definitions, if necessary
    if (pendingMaterials.Count > 0)
    {
        DebugLog($"Assembling {pendingMaterials.Count} pending sprite definition materials", 1);
        int oldMatLength = this._tileset.materials.Length;
        int newMatLength = oldMatLength + pendingMaterials.Count;
        Array.Resize(ref this._tileset.materials, newMatLength);
        for (int i = oldMatLength; i < newMatLength; ++i)
          this._tileset.materials[i] = pendingMaterials[i - oldMatLength];
    }
    this._tileset.inst.materialInsts = this._tileset.materials;
    this._tileset.spriteNameLookupDict = null;
    this._tileset.InitDictionary();

    // remove the tile types from unused definitions so they don't intermix with the tiles we specifically added
    DebugLog("Removing tile types from unused sprite definitions", 2);
    for (int i = 0; i < oldLength; ++i)
      this._tileset.spriteDefinitions[i].metadata.type = 0;

    // reset materials
    DebugLog("Fixing shaders on new tile sprite definitions", 2);
    foreach (Material mat in this._tileset.materials)
    {
      if (this._aoMaterials.Contains(mat))
        continue; // keep shaders on the ambient occlusion materials
      // mat.shader = ShaderCache.Acquire("Brave/LitTk2dCustomFalloff"); // NOTE: some materials use this, but putting it on walls makes them disappear sometimes
      mat.shader = ShaderCache.Acquire("Brave/LitTk2dCustomFalloffCutout"); // HACK: this isn't right, but most walls use it and it works well enough for now to make progress
    }
    this._tileset.materialIdsValid = false;
    this._tileset.InitMaterialIds();

    // validate floor patterns and carpet grids
    DebugLog($"Validating {this._bigFloors.Count} floor patterns and {this._carpets.Count} carpets", 2);
    foreach (TileIndexGrid floorPattern in this._bigFloors)
      floorPattern.EnsureValid(); // everything needs at least one index, so add -1 to everything that doesn't have it
    foreach (TileIndexGrid carpet in this._carpets)
      carpet.EnsureValid(); // everything needs at least one index, so add -1 to everything that doesn't have it

    // fix up DungeonMaterials
    foreach (DungeonMaterial dm in this._allMaterials)
    {
      // sanity check topsMatchBottoms isn't set for facewall grids with non-matching top and bottom indices
      FixTopsMatchBottoms(dm);
    }

    // mark the FloorPlanner as assembled, clear the active FloorPlanner, and return
    this._assembled = true;
    _ActiveFP = null;
    DebugLog($"FloorPlan assembly complete!", 1);
    return this;
  }

  private void PreprocessFloorPlan()
  {
    DebugLog("Preprocessing floor plan", 2);
    // clear out all animated tile, neighbor tile and attack point data
    this._tileset.SpriteIDsWithAttachPoints.Clear();
    this._tileset.SpriteDefinedAttachPoints.Clear();
    this._tileset.SpriteIDsWithNeighborDependencies.Clear();
    this._tileset.SpriteDefinedIndexNeighborDependencies.Clear();
    this._tileset.SpriteIDsWithAnimationSequences.Clear();
    this._tileset.SpriteDefinedAnimationSequences.Clear();

    // clear out global decal tiles
    // TODO: allow the use of these later, but they're just causing problems for now
    this._tileIndices.decalIndexGrid = FloorPlannerHelpers.CreateEmptyTileIndexGrid();

    // clear out global pattern tiles
    // TODO: allow the use of these later, but they're just causing problems for now
    this._tileIndices.patternIndexGrid = FloorPlannerHelpers.CreateEmptyTileIndexGrid();

    // clear out global edge decoration tiles
    // TODO: allow the use of these later, but they're just causing problems for now
    this._tileIndices.edgeDecorationTiles = FloorPlannerHelpers.CreateEmptyTileIndexGrid();

    // clear out global second border tiles
    // TODO: allow the use of these later, but they're just causing problems for now
    this._tileIndices.globalSecondBorderTiles = [];

    // apply some per-material pre-processing
    foreach (DungeonMaterial dm in this._allMaterials)
    {
      // Clear out existing floor patterns
      dm.floorSquares = [];

      // Clear out floor borders
      dm.roomFloorBorderGrid = FloorPlannerHelpers.CreateEmptyTileIndexGrid();

      // Clear out pits
      dm.pitLayoutGrid = FloorPlannerHelpers.CreateEmptyTileIndexGrid();

      // Disable special Rat floor ceiling border grid
      // TODO: allow the use of these later, but they're just causing problems for now
      if (dm.roomCeilingBorderGrid != null && dm.roomCeilingBorderGrid.UsesRatChunkBorders)
      {
        DebugLog("Disabling UsesRatChunkBorders", 1);
        dm.roomCeilingBorderGrid.UsesRatChunkBorders = false;
      }

      // Clear out carpet data
      dm.supportsUpholstery = true; // as long as carpetGrids is an empty list that we add to, enabling carpets becomes automatic
      dm.carpetGrids = [];

      // Clear out facewall data
      dm.usesFacewallGrids = false; // false until a facewall is added to facewallGrids view CreateNewFaceWall()
      dm.facewallGrids = [];

      // Disable channel, lava, ice, decal, and pattern index grids for now
      // TODO: allow the use of these later, but they're just causing problems for now
      dm.supportsChannels = true; // as long as channelGrids is an empty list that we add to, enabling carpets becomes automatic
      dm.channelGrids = [];
      dm.supportsLavaOrLavalikeSquares = false; // game does not check if lavaGrids is empty, so this must be false until they're enabled
      dm.lavaGrids = [];
      dm.supportsIceSquares = false; // game does not check if iceGrids is empty, so this must be false until they're enabled
      dm.iceGrids = [];
      dm.usesDecalLayer = false; // game does not check if decalIndexGrid is empty, so this must be false until it's enabled
      dm.decalIndexGrid = FloorPlannerHelpers.CreateEmptyTileIndexGrid();
      dm.usesPatternLayer = false; // game does not check if patternIndexGrid is empty, so this must be false until it's enabled
      dm.patternIndexGrid = FloorPlannerHelpers.CreateEmptyTileIndexGrid();

      // Force the pitBorderFlatGrid to be an external border and additionalPitBorderFlatGrid to be internal for consistency
      // (it's internal on Oubliette and Bullet Hell, and additionalPitBorderFlatGrid is used for the external border)
      dm.pitBorderFlatGrid = FloorPlannerHelpers.CreateEmptyTileIndexGrid();
      dm.pitBorderFlatGrid.PitBorderIsInternal = false;
      dm.additionalPitBorderFlatGrid = FloorPlannerHelpers.CreateEmptyTileIndexGrid();
      dm.additionalPitBorderFlatGrid.PitBorderIsInternal = true;

      // Replace invalid light stamp data (for vanilla DungeonMaterials, only needed for "Cathedral Light (Stained Glass)")
      if (dm.useLighting)
      {
        foreach (LightStampData lsd in dm.facewallLightStamps)
          if (lsd.objectReference == null)
          {
            DebugLog($"Restoring missing light stamp data to {dm.name}", 1);
            lsd.objectReference = SetupExoticObjects.BasicTorch;
          }
        foreach (LightStampData lsd in dm.sidewallLightStamps)
          if (lsd.objectReference == null)
          {
            DebugLog($"Restoring missing light stamp data to {dm.name}", 1);
            lsd.objectReference = SetupExoticObjects.BasicTorchSideLeft;
          }
      }
    }
  }

  /// <summary>In a perfect world, none of these fixes are necessary, but there are some really annoying quirks that elude a proper robust fix, so these fixes must be in place for now.</summary>
  private void ApplyTemporaryHackyFixesForThingsWeDontUnderstand()
  {
    // some of the ambient occlusion tiles on the Rat floor cause artifacting, so disable those
    if (this._tileIndices.tilesetId == ValidTilesets.RATGEON)
    {
      DebugLog($"Applying hacky AO fixes for RATGEON", 1);
      AOTileIndices aoTileIndices = this._tileIndices.aoTileIndices;
      Dungeon minesDungeonPrefab = DungeonDatabase.GetOrLoadByName("Base_Mines");
      Material saneAOMaterial = new Material(minesDungeonPrefab.tileIndices.dungeonCollection.spriteDefinitions[minesDungeonPrefab.tileIndices.aoTileIndices.AOFloorTileIndex].material);
      minesDungeonPrefab = null; // unload immediately to prevent issues with prefab staying loaded
      saneAOMaterial.mainTexture = this._tileset.spriteDefinitions[aoTileIndices.AOFloorTileIndex].material.mainTexture;
      this._aoMaterials.AddUnique(saneAOMaterial);
      int oldNumMats = this._tileset.materials.Length;
      Array.Resize(ref this._tileset.materials, oldNumMats + 1);
      this._tileset.materials[oldNumMats] = saneAOMaterial;
      tk2dSpriteDefinition[] defs = this._tileset.spriteDefinitions;
      foreach (int aoIndex in aoTileIndices.GetIndices())
        if (aoIndex >= 0)
          defs[aoIndex].material = defs[aoIndex].materialInst = saneAOMaterial;
    }

    // all of the ambient occlusion tiles on the R&G floor cause artifacting, so disable those entirely (they are unnoticeable anyway due to the lighting)
    if (this._tileIndices.tilesetId == ValidTilesets.OFFICEGEON)
    {
      DebugLog($"Applying hacky AO fixes for OFFICEGEON", 1);
      this._tileIndices.aoTileIndices.SetAllIndices(-1);
    }
  }

  private tk2dSpriteCollectionData CreateBasicTileset(TileIndices tileIndices)
  {
    DebugLog($"Cloning {tileIndices.tilesetId} base tileset for floor", 1);
    tk2dSpriteCollectionData origCollection = tileIndices.dungeonCollection;
    GameObject newCollectionObject = new GameObject();
    UnityEngine.Object.DontDestroyOnLoad(newCollectionObject);
    tk2dSpriteCollectionData newCollection =
      SpriteBuilder.ConstructCollection(newCollectionObject, $"{tileIndices.tilesetId}_clone_tile_collection"); // TODO: needs a better name

    // collect unique materials used by ambient occlusion tiles
    DebugLog($"Collecting ambient occlusion materials", 2);
    tk2dSpriteDefinition[] originalDefs = origCollection.spriteDefinitions;
    this._aoMaterials = new();
    foreach (int index in tileIndices.aoTileIndices.GetIndices())
      if (index >= 0)
        this._aoMaterials.AddUnique(originalDefs[index].material);

    // swap out all of the tileset's materials for duplicates of those materials
    DebugLog($"Cloning materials from reference tileset", 2);
    Material defaultMaterial = null;
    Material[] originalMats = origCollection.materials;
    int numMats = originalMats.Length;
    newCollection.materials = new Material[numMats];
    for (int i = 0; i < numMats; ++i)
    {
      if (originalMats[i] == null) // can happen with, e.g., Keep of the Lead Lord
      {
        if (defaultMaterial == null) // shouldn't ever happen
        {
          DebugWarn("failed to get default material for the floor's sprite collection, this should never be possible");
          return null;
        }
        newCollection.materials[i] = new(defaultMaterial);
        continue;
      }
      newCollection.materials[i] = new(originalMats[i]);
      if (this._aoMaterials.Contains(originalMats[i]))
        this._aoMaterials.AddUnique(newCollection.materials[i]); // register the new material as an AO material if the old material was also used for AO
      else if (defaultMaterial == null)
        defaultMaterial = newCollection.materials[i]; // determine the index of the default material not used for AO
    }

    // update the cloned sprite definitions to use the cloned materials and clear their metadata
    DebugLog($"Updating cloned sprite definitions to use cloned materials", 2);
    int numDefs = originalDefs.Length;
    newCollection.spriteDefinitions = new tk2dSpriteDefinition[numDefs];
    for (int i = 0; i < numDefs; ++i)
    {
      tk2dSpriteDefinition newDef = newCollection.spriteDefinitions[i] = originalDefs[i].CopyDefinitionFrom();
      newDef.material = newDef.materialInst = newCollection.materials[newDef.materialId];
      newDef.metadata.usesAnimSequence = false;
      newDef.metadata.usesNeighborDependencies = false;
      newDef.metadata.usesPerTileVFX = false;
      newDef.metadata.dungeonRoomSubType = -1;
      newDef.metadata.secondRoomSubType = -1;
      newDef.metadata.thirdRoomSubType = -1;
    }

    // refresh some collection internals
    DebugLog($"Refreshing sprite collection internal state", 2);
    newCollection.spriteNameLookupDict = null;
    newCollection.InitDictionary();
    newCollection.materialIdsValid = false;
    newCollection.InitMaterialIds();

    return newCollection;
  }

  private FloorPlanner AddTile(string spriteName, FPTile specialType, FPData extraData = null, bool isAnimFrame = false)
  {
    if (this._assembled)
    {
      DebugWarn("Attempting to modify an assembled FloorPlanner, don't do that!");
      return this;
    }
    if (_ActiveFP != this)
    {
      DebugWarn("Attempting to modify an inactive FloorPlanner, don't do that!");
      return this;
    }
    if (this._setupCollection == null)
    {
      DebugWarn("Attempting to add a tile without an active sprite collection, don't do that!");
      return this;
    }

    DebugLog($"Adding sprite {spriteName} as tile of type {specialType}", 2);
    tk2dSpriteDefinition def = this._setupCollection.GetSpriteDefinition(spriteName);
    if (def == null)
    {
      DebugWarn($" Failed to find sprite {spriteName} in collection {this._setupCollection.name}");
      return this;
    }

    // set the active weight
    _ActiveWeight = extraData?.weight ?? 1.0f;

    // clear out all existing tileset usage flags for this definition if it's never been processed
    if (def.metadata == null)
    {
      DebugLog($" Metadata for {spriteName} was null, adding it", 2);
      def.metadata = new();
    }
    TilesetIndexMetadata metadata = def.metadata;
    if (this._processedDefs.Add(def))
    {
      metadata.type = 0;
      metadata.weight = _ActiveWeight;
      metadata.usesAnimSequence = false;
      metadata.usesNeighborDependencies = false;
      metadata.usesPerTileVFX = false;
      metadata.dungeonRoomSubType = -1;
      metadata.secondRoomSubType = -1;
      metadata.thirdRoomSubType = -1;
      metadata.preventWallStamping = false;
    }

    // set up additional metadata needed for walls
    if (!_NonWalls.Contains(specialType))
    {
      bool lowerWall = _LowWalls.Contains(specialType);
      def.colliderType = tk2dSpriteDefinition.ColliderType.Box;
      def.collisionLayer = (lowerWall ? CollisionLayer.LowObstacle : CollisionLayer.HighObstacle);
      def.colliderVertices = _StandardTileColliderVertices;
    }
    else
    {
      def.colliderType = tk2dSpriteDefinition.ColliderType.None;
    }

    // add the pending definition to our list of pending defs
    this._pendingDefs.Add(def);

    // determine the eventual index for this tile in our sprite collection
    int index = this._nextDefIndex++;
    DebugLog($" Assigned id {index} to {spriteName}", 2);

    // at high debug levels, sanity check tile size / dimensions and print info about them if they're invalid
    if (this._debugLevel >= 3)
    {
      Vector2 size = 16f * def.untrimmedBoundsDataExtents.XY();
      Vector2 center = 16f * def.untrimmedBoundsDataCenter.XY();
      int w = (int)size.x;
      int h = (int)size.y;
      int cx = (int)center.x;
      int cy = (int)center.y;
      if (w != 16 || h != 16 || cx != 8 || cy != 8)
      {
        DebugWarn($"{spriteName} is unsuitable as a tile: valid tiles should be 16x16 pixels and centered at 8x8 (i.e., have a bottom-left tk2d anchor)");
        DebugWarn($" {spriteName} is {w}x{h} pixels and centered at {cx}x{cy}");
      }
    }

    // sprites that are being added as part of animations or neighbors shouldn't be processed further
    if (!isAnimFrame)
    {
      // handle addition of the tile index to various places that require it
      int specialIndex = (int)specialType;
      TileProcessor tp = _TileProcessors[specialIndex];
      bool needsInit = !this._processedSpecialFlags[specialIndex];
      if (needsInit)
        DebugLog($" Initializing first tile of type {specialType}", 2);

      // update the metadata for the tile type
      if (specialType == FPTile.FLOOR)
        this.AddTileType(def, TilesetFlagType.FLOOR_TILE, needsInit);
      else if (specialType == FPTile.WALL_TOP)
        this.AddTileType(def, TilesetFlagType.FACEWALL_UPPER, needsInit);
      else if (specialType == FPTile.WALL_BOTTOM)
        this.AddTileType(def, TilesetFlagType.FACEWALL_LOWER, needsInit);
      else if (specialType == FPTile.WALL_EDGE_TOP_LEFT)
        this.AddTileType(def, TilesetFlagType.FACEWALL_UPPER_LEFTEDGE, needsInit);
      else if (specialType == FPTile.WALL_EDGE_TOP_RIGHT)
        this.AddTileType(def, TilesetFlagType.FACEWALL_UPPER_RIGHTEDGE, needsInit);
      else if (specialType == FPTile.WALL_EDGE_BOTTOM_LEFT)
        this.AddTileType(def, TilesetFlagType.FACEWALL_LOWER_LEFTEDGE, needsInit);
      else if (specialType == FPTile.WALL_EDGE_BOTTOM_RIGHT)
        this.AddTileType(def, TilesetFlagType.FACEWALL_LOWER_RIGHTEDGE, needsInit);

      if (specialType == FPTile.FACE_WALL_TOP)
        this.AddTileType(def, TilesetFlagType.FACEWALL_UPPER, needsInit);
      else if (specialType == FPTile.FACE_WALL_BOTTOM)
        this.AddTileType(def, TilesetFlagType.FACEWALL_LOWER, needsInit);

      // mark the tile type as processed for the future
      this._processedSpecialFlags[specialIndex] = true;

      try
      {
        // process the definition at the FloorPlanner level
        if (tp.processor != null)
          tp.processor(index, needsInit);

        // process the definition at the DungeonMaterial level
        if (tp.materialProcessor != null)
        {
          foreach (DungeonMaterial material in this._activeMaterials)
            tp.materialProcessor(index, material, needsInit);
        }

        // process any raw DungeonMaterial callbacks
        if (extraData != null && extraData.rawCallback != null)
        {
          var rawCallback = extraData.rawCallback;
          foreach (DungeonMaterial material in this._activeMaterials)
            rawCallback(material).AddUnique(index, _ActiveWeight, clearFirst: false);
        }
      }
      catch (Exception e)
      {
        DebugError($"Error processing tile {spriteName}", e);
        return this;
      }
    }

    // process extras
    if (extraData != null)
    {
      // process animation data
      if (extraData.animFrames != null && extraData.animFrames.Count > 0)
      {
        DebugLog($" Processing animation data for {spriteName}", 2);
        def.metadata.usesAnimSequence = true;
        SimpleTilesetAnimationSequence anim = this._tileset.NewAnimationSequence(index);
        anim.playstyle = extraData.loopType;
        anim.loopDelayMax = extraData.loopDelayMax;
        anim.loopDelayMin = extraData.loopDelayMin;
        anim.randomStartFrame = extraData.randomStartFrame;
        anim.entries.Add(new(){entryIndex = index, frameTime = 1f / extraData.fps});
        foreach (string frame in extraData.animFrames)
        {
          anim.entries.Add(new(){entryIndex = this._nextDefIndex, frameTime = 1f / extraData.fps});
          AddTile(frame, specialType, isAnimFrame: true);
        }
      }
      // process neighbor data
      // NOTE: only seems to work for face walls based on experimentation and reading gungeon's source code
      if (extraData.AnyNeighbors())
      {
        DebugLog($" Processing neighbor data for {spriteName}", 2);
        def.metadata.usesNeighborDependencies = true;
        List<IndexNeighborDependency> deps = this._tileset.NewDependencies(index);
        // if we're an animated facewall, and our north neighbor is also animated, we need to set that up
        FPData northAnimData = extraData.neighborNAnimFrames == null ? null : new (){ animFrames = extraData.neighborNAnimFrames };
        ProcessNeighbor(deps, DungeonData.Direction.NORTH,     extraData.neighborN,  specialType, northAnimData);
        ProcessNeighbor(deps, DungeonData.Direction.NORTHEAST, extraData.neighborNE, specialType);
        ProcessNeighbor(deps, DungeonData.Direction.EAST,      extraData.neighborE,  specialType);
        ProcessNeighbor(deps, DungeonData.Direction.SOUTHEAST, extraData.neighborSE, specialType);
        ProcessNeighbor(deps, DungeonData.Direction.SOUTH,     extraData.neighborS,  specialType);
        ProcessNeighbor(deps, DungeonData.Direction.SOUTHWEST, extraData.neighborSW, specialType);
        ProcessNeighbor(deps, DungeonData.Direction.WEST,      extraData.neighborW,  specialType);
        ProcessNeighbor(deps, DungeonData.Direction.NORTHWEST, extraData.neighborNW, specialType);
      }
    }

    DebugLog($" Finished processing {index} == {spriteName} as tile of type {specialType}", 1);
    return this;
  }

  private void ProcessNeighbor(List<IndexNeighborDependency> deps, DungeonData.Direction dir, string sprite, FPTile specialType, FPData extraData = null)
  {
    if (string.IsNullOrEmpty(sprite))
      return;
    deps.Add(new(){neighborDirection = dir, neighborIndex = this._nextDefIndex});
    AddTile(sprite, specialType, extraData, isAnimFrame: true);
  }

  private void AddTileType(tk2dSpriteDefinition def, TilesetFlagType tile, bool needsInit)
  {
    if (needsInit && (this._processedFlags & tile) == 0)
      this.InitTileType(tile);
    def.metadata.type |= tile;
    foreach (DungeonMaterial dm in this._activeMaterials)
    {
      int index = this._allMaterials.IndexOf(dm);
      if (def.metadata.dungeonRoomSubType == index || def.metadata.secondRoomSubType == index || def.metadata.thirdRoomSubType == index)
        continue; // already set up
      if (def.metadata.dungeonRoomSubType == -1)
        def.metadata.dungeonRoomSubType = index;
      else if (def.metadata.secondRoomSubType == -1)
        def.metadata.secondRoomSubType = index;
      else if (def.metadata.thirdRoomSubType == -1)
        def.metadata.thirdRoomSubType = index;
      else
        DebugWarn($"Failed to assign {def.name} to room visual subtype {index} because it's already assigned to 3 subtypes ({def.metadata.dungeonRoomSubType}, {def.metadata.secondRoomSubType}, {def.metadata.thirdRoomSubType})");
    }
  }

  private void InitTileType(TilesetFlagType tileType)
  {
    if ((this._processedFlags & tileType) > 0)
      return; // already initialized

    // NOTE: there's currently nothing to do here, but keeping this around just in case we need it later
    //       (we used to clear animations and neighbors here before doing it globally on tileset creation)

    // mark this tile type as processed
    this._processedFlags |= tileType;
  }

  private void FixTopsMatchBottoms(DungeonMaterial dm)
  {
    if (dm.facewallGrids == null || dm.facewallGrids.Length == 0)
      return;
    foreach (FacewallIndexGridDefinition figd in dm.facewallGrids)
    {
      if (!figd.topsMatchBottoms)
        continue;
      int topIndices = figd.grid.topIndices.indices.Count;
      int bottomIndices = figd.grid.bottomIndices.indices.Count;
      if (topIndices == bottomIndices)
        continue;
      DebugWarn(
        $"FacewallGrid {dm.facewallGrids.IndexOf(figd)} of DungeonMaterial {this._allMaterials.IndexOf(dm)} had topsMatchBottoms" +
        $" set with {topIndices} top walls and {bottomIndices} bottom walls. Unsetting topsMatchBottoms to prevent exceptions.");
      figd.topsMatchBottoms = false;
    }
  }

  private static TileProcessor[] InitTileProcessors()
  {
    FPTile[] tileTypes = Enum.GetValues(typeof(FPTile)) as FPTile[];
    TileProcessor[] tps = new TileProcessor[tileTypes.Length];

    // single tile processors
    tps[(int)FPTile.FLOOR]                           = new();

    tps[(int)FPTile.WALL_TOP]                        = new();
    tps[(int)FPTile.WALL_BOTTOM]                     = new();
    tps[(int)FPTile.WALL_BOTTOM_LEFT]                = new();
    tps[(int)FPTile.WALL_BOTTOM_RIGHT]               = new();
    tps[(int)FPTile.WALL_BOTTOM_BOTH]                = new();
    tps[(int)FPTile.WALL_EDGE_TOP_LEFT]              = new();
    tps[(int)FPTile.WALL_EDGE_TOP_RIGHT]             = new();
    tps[(int)FPTile.WALL_EDGE_BOTTOM_LEFT]           = new();
    tps[(int)FPTile.WALL_EDGE_BOTTOM_RIGHT]          = new();

    tps[(int)FPTile.CEILING_CENTER]                  = new(materialProcessor: ProcessMaterialCEILING_CENTER);
    tps[(int)FPTile.CEILING_BOTTOM]                  = new(materialProcessor: ProcessMaterialCEILING_BOTTOM);
    tps[(int)FPTile.CEILING_LEFT]                    = new(materialProcessor: ProcessMaterialCEILING_LEFT);
    tps[(int)FPTile.CEILING_RIGHT]                   = new(materialProcessor: ProcessMaterialCEILING_RIGHT);
    tps[(int)FPTile.CEILING_TOP]                     = new(materialProcessor: ProcessMaterialCEILING_TOP);
    tps[(int)FPTile.CEILING_BOTTOM_LEFT]             = new(materialProcessor: ProcessMaterialCEILING_BOTTOM_LEFT);
    tps[(int)FPTile.CEILING_BOTTOM_RIGHT]            = new(materialProcessor: ProcessMaterialCEILING_BOTTOM_RIGHT);
    tps[(int)FPTile.CEILING_TOP_LEFT]                = new(materialProcessor: ProcessMaterialCEILING_TOP_LEFT);
    tps[(int)FPTile.CEILING_TOP_RIGHT]               = new(materialProcessor: ProcessMaterialCEILING_TOP_RIGHT);
    tps[(int)FPTile.CEILING_INNER_BOTTOM_LEFT]       = new(materialProcessor: ProcessMaterialCEILING_INNER_BOTTOM_LEFT);
    tps[(int)FPTile.CEILING_INNER_BOTTOM_RIGHT]      = new(materialProcessor: ProcessMaterialCEILING_INNER_BOTTOM_RIGHT);
    tps[(int)FPTile.CEILING_INNER_TOP_LEFT]          = new(materialProcessor: ProcessMaterialCEILING_INNER_TOP_LEFT);
    tps[(int)FPTile.CEILING_INNER_TOP_RIGHT]         = new(materialProcessor: ProcessMaterialCEILING_INNER_TOP_RIGHT);
    tps[(int)FPTile.CEILING_INNER_LEFT]              = new(materialProcessor: ProcessMaterialCEILING_INNER_LEFT);
    tps[(int)FPTile.CEILING_INNER_RIGHT]             = new(materialProcessor: ProcessMaterialCEILING_INNER_RIGHT);
    tps[(int)FPTile.CEILING_INNER_TOP]               = new(materialProcessor: ProcessMaterialCEILING_INNER_TOP);
    tps[(int)FPTile.CEILING_INNER_BOTTOM]            = new(materialProcessor: ProcessMaterialCEILING_INNER_BOTTOM);
    tps[(int)FPTile.CEILING_JOINT_TOP_LEFT]          = new(materialProcessor: ProcessMaterialCEILING_JOINT_TOP_LEFT);
    tps[(int)FPTile.CEILING_JOINT_TOP_RIGHT]         = new(materialProcessor: ProcessMaterialCEILING_JOINT_TOP_RIGHT);
    tps[(int)FPTile.CEILING_JOINT_BOTTOM_LEFT]       = new(materialProcessor: ProcessMaterialCEILING_JOINT_BOTTOM_LEFT);
    tps[(int)FPTile.CEILING_JOINT_BOTTOM_RIGHT]      = new(materialProcessor: ProcessMaterialCEILING_JOINT_BOTTOM_RIGHT);
    tps[(int)FPTile.CEILING_TEE_LEFT]                = new(materialProcessor: ProcessMaterialCEILING_TEE_LEFT);
    tps[(int)FPTile.CEILING_TEE_RIGHT]               = new(materialProcessor: ProcessMaterialCEILING_TEE_RIGHT);
    tps[(int)FPTile.CEILING_TEE_TOP]                 = new(materialProcessor: ProcessMaterialCEILING_TEE_TOP);
    tps[(int)FPTile.CEILING_TEE_BOTTOM]              = new(materialProcessor: ProcessMaterialCEILING_TEE_BOTTOM);
    tps[(int)FPTile.CEILING_CAP_LEFT]                = new(materialProcessor: ProcessMaterialCEILING_CAP_LEFT);
    tps[(int)FPTile.CEILING_CAP_RIGHT]               = new(materialProcessor: ProcessMaterialCEILING_CAP_RIGHT);
    tps[(int)FPTile.CEILING_CAP_TOP]                 = new(materialProcessor: ProcessMaterialCEILING_CAP_TOP);
    tps[(int)FPTile.CEILING_CAP_BOTTOM]              = new(materialProcessor: ProcessMaterialCEILING_CAP_BOTTOM);
    tps[(int)FPTile.CEILING_RIGHT_AND_TOP_LEFT]      = new(materialProcessor: ProcessMaterialCEILING_RIGHT_AND_TOP_LEFT);
    tps[(int)FPTile.CEILING_RIGHT_AND_BOTTOM_LEFT]   = new(materialProcessor: ProcessMaterialCEILING_RIGHT_AND_BOTTOM_LEFT);
    tps[(int)FPTile.CEILING_LEFT_AND_TOP_RIGHT]      = new(materialProcessor: ProcessMaterialCEILING_LEFT_AND_TOP_RIGHT);
    tps[(int)FPTile.CEILING_LEFT_AND_BOTTOM_RIGHT]   = new(materialProcessor: ProcessMaterialCEILING_LEFT_AND_BOTTOM_RIGHT);
    tps[(int)FPTile.CEILING_TOP_AND_BOTTOM_LEFT]     = new(materialProcessor: ProcessMaterialCEILING_TOP_AND_BOTTOM_LEFT);
    tps[(int)FPTile.CEILING_TOP_AND_BOTTOM_RIGHT]    = new(materialProcessor: ProcessMaterialCEILING_TOP_AND_BOTTOM_RIGHT);
    tps[(int)FPTile.CEILING_BOTTOM_AND_TOP_LEFT]     = new(materialProcessor: ProcessMaterialCEILING_BOTTOM_AND_TOP_LEFT);
    tps[(int)FPTile.CEILING_BOTTOM_AND_TOP_RIGHT]    = new(materialProcessor: ProcessMaterialCEILING_BOTTOM_AND_TOP_RIGHT);
    tps[(int)FPTile.CEILING_DIAGONAL_TOP_LEFT]       = new(materialProcessor: ProcessMaterialCEILING_DIAGONAL_TOP_LEFT);
    tps[(int)FPTile.CEILING_DIAGONAL_BOTTOM_LEFT]    = new(materialProcessor: ProcessMaterialCEILING_DIAGONAL_BOTTOM_LEFT);
    tps[(int)FPTile.CEILING_JUNCTION]                = new(materialProcessor: ProcessMaterialCEILING_JUNCTION);
    tps[(int)FPTile.CEILING_ALL_SIDES]               = new(materialProcessor: ProcessMaterialCEILING_ALL_SIDES);
    tps[(int)FPTile.CEILING_HORIZONTAL]              = new(materialProcessor: ProcessMaterialCEILING_HORIZONTAL);
    tps[(int)FPTile.CEILING_VERTICAL]                = new(materialProcessor: ProcessMaterialCEILING_VERTICAL);

    tps[(int)FPTile.PIT_WALL_HIGH]                   = new(materialProcessor: ProcessMaterialPIT_WALL_HIGH);
    tps[(int)FPTile.PIT_WALL_LOW]                    = new(materialProcessor: ProcessMaterialPIT_WALL_LOW);
    tps[(int)FPTile.PIT_FLOOR_HIGH]                  = new(materialProcessor: ProcessMaterialPIT_FLOOR_HIGH);
    tps[(int)FPTile.PIT_FLOOR_LOW]                   = new(materialProcessor: ProcessMaterialPIT_FLOOR_LOW);

    tps[(int)FPTile.FLOOR_BORDER_CENTER]                  = new(materialProcessor: ProcessMaterialFLOOR_BORDER_CENTER);
    tps[(int)FPTile.FLOOR_BORDER_BOTTOM]                  = new(materialProcessor: ProcessMaterialFLOOR_BORDER_BOTTOM);
    tps[(int)FPTile.FLOOR_BORDER_LEFT]                    = new(materialProcessor: ProcessMaterialFLOOR_BORDER_LEFT);
    tps[(int)FPTile.FLOOR_BORDER_RIGHT]                   = new(materialProcessor: ProcessMaterialFLOOR_BORDER_RIGHT);
    tps[(int)FPTile.FLOOR_BORDER_TOP]                     = new(materialProcessor: ProcessMaterialFLOOR_BORDER_TOP);
    tps[(int)FPTile.FLOOR_BORDER_BOTTOM_LEFT]             = new(materialProcessor: ProcessMaterialFLOOR_BORDER_BOTTOM_LEFT);
    tps[(int)FPTile.FLOOR_BORDER_BOTTOM_RIGHT]            = new(materialProcessor: ProcessMaterialFLOOR_BORDER_BOTTOM_RIGHT);
    tps[(int)FPTile.FLOOR_BORDER_TOP_LEFT]                = new(materialProcessor: ProcessMaterialFLOOR_BORDER_TOP_LEFT);
    tps[(int)FPTile.FLOOR_BORDER_TOP_RIGHT]               = new(materialProcessor: ProcessMaterialFLOOR_BORDER_TOP_RIGHT);
    tps[(int)FPTile.FLOOR_BORDER_INNER_BOTTOM_LEFT]       = new(materialProcessor: ProcessMaterialFLOOR_BORDER_INNER_BOTTOM_LEFT);
    tps[(int)FPTile.FLOOR_BORDER_INNER_BOTTOM_RIGHT]      = new(materialProcessor: ProcessMaterialFLOOR_BORDER_INNER_BOTTOM_RIGHT);
    tps[(int)FPTile.FLOOR_BORDER_INNER_TOP_LEFT]          = new(materialProcessor: ProcessMaterialFLOOR_BORDER_INNER_TOP_LEFT);
    tps[(int)FPTile.FLOOR_BORDER_INNER_TOP_RIGHT]         = new(materialProcessor: ProcessMaterialFLOOR_BORDER_INNER_TOP_RIGHT);
    tps[(int)FPTile.FLOOR_BORDER_INNER_LEFT]              = new(materialProcessor: ProcessMaterialFLOOR_BORDER_INNER_LEFT);
    tps[(int)FPTile.FLOOR_BORDER_INNER_RIGHT]             = new(materialProcessor: ProcessMaterialFLOOR_BORDER_INNER_RIGHT);
    tps[(int)FPTile.FLOOR_BORDER_INNER_TOP]               = new(materialProcessor: ProcessMaterialFLOOR_BORDER_INNER_TOP);
    tps[(int)FPTile.FLOOR_BORDER_INNER_BOTTOM]            = new(materialProcessor: ProcessMaterialFLOOR_BORDER_INNER_BOTTOM);
    tps[(int)FPTile.FLOOR_BORDER_JOINT_TOP_LEFT]          = new(materialProcessor: ProcessMaterialFLOOR_BORDER_JOINT_TOP_LEFT);
    tps[(int)FPTile.FLOOR_BORDER_JOINT_TOP_RIGHT]         = new(materialProcessor: ProcessMaterialFLOOR_BORDER_JOINT_TOP_RIGHT);
    tps[(int)FPTile.FLOOR_BORDER_JOINT_BOTTOM_LEFT]       = new(materialProcessor: ProcessMaterialFLOOR_BORDER_JOINT_BOTTOM_LEFT);
    tps[(int)FPTile.FLOOR_BORDER_JOINT_BOTTOM_RIGHT]      = new(materialProcessor: ProcessMaterialFLOOR_BORDER_JOINT_BOTTOM_RIGHT);
    tps[(int)FPTile.FLOOR_BORDER_TEE_LEFT]                = new(materialProcessor: ProcessMaterialFLOOR_BORDER_TEE_LEFT);
    tps[(int)FPTile.FLOOR_BORDER_TEE_RIGHT]               = new(materialProcessor: ProcessMaterialFLOOR_BORDER_TEE_RIGHT);
    tps[(int)FPTile.FLOOR_BORDER_TEE_TOP]                 = new(materialProcessor: ProcessMaterialFLOOR_BORDER_TEE_TOP);
    tps[(int)FPTile.FLOOR_BORDER_TEE_BOTTOM]              = new(materialProcessor: ProcessMaterialFLOOR_BORDER_TEE_BOTTOM);
    tps[(int)FPTile.FLOOR_BORDER_CAP_LEFT]                = new(materialProcessor: ProcessMaterialFLOOR_BORDER_CAP_LEFT);
    tps[(int)FPTile.FLOOR_BORDER_CAP_RIGHT]               = new(materialProcessor: ProcessMaterialFLOOR_BORDER_CAP_RIGHT);
    tps[(int)FPTile.FLOOR_BORDER_CAP_TOP]                 = new(materialProcessor: ProcessMaterialFLOOR_BORDER_CAP_TOP);
    tps[(int)FPTile.FLOOR_BORDER_CAP_BOTTOM]              = new(materialProcessor: ProcessMaterialFLOOR_BORDER_CAP_BOTTOM);
    tps[(int)FPTile.FLOOR_BORDER_RIGHT_AND_TOP_LEFT]      = new(materialProcessor: ProcessMaterialFLOOR_BORDER_RIGHT_AND_TOP_LEFT);
    tps[(int)FPTile.FLOOR_BORDER_RIGHT_AND_BOTTOM_LEFT]   = new(materialProcessor: ProcessMaterialFLOOR_BORDER_RIGHT_AND_BOTTOM_LEFT);
    tps[(int)FPTile.FLOOR_BORDER_LEFT_AND_TOP_RIGHT]      = new(materialProcessor: ProcessMaterialFLOOR_BORDER_LEFT_AND_TOP_RIGHT);
    tps[(int)FPTile.FLOOR_BORDER_LEFT_AND_BOTTOM_RIGHT]   = new(materialProcessor: ProcessMaterialFLOOR_BORDER_LEFT_AND_BOTTOM_RIGHT);
    tps[(int)FPTile.FLOOR_BORDER_TOP_AND_BOTTOM_LEFT]     = new(materialProcessor: ProcessMaterialFLOOR_BORDER_TOP_AND_BOTTOM_LEFT);
    tps[(int)FPTile.FLOOR_BORDER_TOP_AND_BOTTOM_RIGHT]    = new(materialProcessor: ProcessMaterialFLOOR_BORDER_TOP_AND_BOTTOM_RIGHT);
    tps[(int)FPTile.FLOOR_BORDER_BOTTOM_AND_TOP_LEFT]     = new(materialProcessor: ProcessMaterialFLOOR_BORDER_BOTTOM_AND_TOP_LEFT);
    tps[(int)FPTile.FLOOR_BORDER_BOTTOM_AND_TOP_RIGHT]    = new(materialProcessor: ProcessMaterialFLOOR_BORDER_BOTTOM_AND_TOP_RIGHT);
    tps[(int)FPTile.FLOOR_BORDER_DIAGONAL_TOP_LEFT]       = new(materialProcessor: ProcessMaterialFLOOR_BORDER_DIAGONAL_TOP_LEFT);
    tps[(int)FPTile.FLOOR_BORDER_DIAGONAL_BOTTOM_LEFT]    = new(materialProcessor: ProcessMaterialFLOOR_BORDER_DIAGONAL_BOTTOM_LEFT);
    tps[(int)FPTile.FLOOR_BORDER_JUNCTION]                = new(materialProcessor: ProcessMaterialFLOOR_BORDER_JUNCTION);
    tps[(int)FPTile.FLOOR_BORDER_ALL_SIDES]               = new(materialProcessor: ProcessMaterialFLOOR_BORDER_ALL_SIDES);
    tps[(int)FPTile.FLOOR_BORDER_HORIZONTAL]              = new(materialProcessor: ProcessMaterialFLOOR_BORDER_HORIZONTAL);
    tps[(int)FPTile.FLOOR_BORDER_VERTICAL]                = new(materialProcessor: ProcessMaterialFLOOR_BORDER_VERTICAL);

    tps[(int)FPTile.PIT_BORDER_CENTER]                  = new(materialProcessor: ProcessMaterialPIT_BORDER_CENTER);
    tps[(int)FPTile.PIT_BORDER_BOTTOM]                  = new(materialProcessor: ProcessMaterialPIT_BORDER_BOTTOM);
    tps[(int)FPTile.PIT_BORDER_LEFT]                    = new(materialProcessor: ProcessMaterialPIT_BORDER_LEFT);
    tps[(int)FPTile.PIT_BORDER_RIGHT]                   = new(materialProcessor: ProcessMaterialPIT_BORDER_RIGHT);
    tps[(int)FPTile.PIT_BORDER_TOP]                     = new(materialProcessor: ProcessMaterialPIT_BORDER_TOP);
    tps[(int)FPTile.PIT_BORDER_BOTTOM_LEFT]             = new(materialProcessor: ProcessMaterialPIT_BORDER_BOTTOM_LEFT);
    tps[(int)FPTile.PIT_BORDER_BOTTOM_RIGHT]            = new(materialProcessor: ProcessMaterialPIT_BORDER_BOTTOM_RIGHT);
    tps[(int)FPTile.PIT_BORDER_TOP_LEFT]                = new(materialProcessor: ProcessMaterialPIT_BORDER_TOP_LEFT);
    tps[(int)FPTile.PIT_BORDER_TOP_RIGHT]               = new(materialProcessor: ProcessMaterialPIT_BORDER_TOP_RIGHT);
    tps[(int)FPTile.PIT_BORDER_INNER_BOTTOM_LEFT]       = new(materialProcessor: ProcessMaterialPIT_BORDER_INNER_BOTTOM_LEFT);
    tps[(int)FPTile.PIT_BORDER_INNER_BOTTOM_RIGHT]      = new(materialProcessor: ProcessMaterialPIT_BORDER_INNER_BOTTOM_RIGHT);
    tps[(int)FPTile.PIT_BORDER_INNER_TOP_LEFT]          = new(materialProcessor: ProcessMaterialPIT_BORDER_INNER_TOP_LEFT);
    tps[(int)FPTile.PIT_BORDER_INNER_TOP_RIGHT]         = new(materialProcessor: ProcessMaterialPIT_BORDER_INNER_TOP_RIGHT);
    tps[(int)FPTile.PIT_BORDER_INNER_LEFT]              = new(materialProcessor: ProcessMaterialPIT_BORDER_INNER_LEFT);
    tps[(int)FPTile.PIT_BORDER_INNER_RIGHT]             = new(materialProcessor: ProcessMaterialPIT_BORDER_INNER_RIGHT);
    tps[(int)FPTile.PIT_BORDER_INNER_TOP]               = new(materialProcessor: ProcessMaterialPIT_BORDER_INNER_TOP);
    tps[(int)FPTile.PIT_BORDER_INNER_BOTTOM]            = new(materialProcessor: ProcessMaterialPIT_BORDER_INNER_BOTTOM);
    tps[(int)FPTile.PIT_BORDER_JOINT_TOP_LEFT]          = new(materialProcessor: ProcessMaterialPIT_BORDER_JOINT_TOP_LEFT);
    tps[(int)FPTile.PIT_BORDER_JOINT_TOP_RIGHT]         = new(materialProcessor: ProcessMaterialPIT_BORDER_JOINT_TOP_RIGHT);
    tps[(int)FPTile.PIT_BORDER_JOINT_BOTTOM_LEFT]       = new(materialProcessor: ProcessMaterialPIT_BORDER_JOINT_BOTTOM_LEFT);
    tps[(int)FPTile.PIT_BORDER_JOINT_BOTTOM_RIGHT]      = new(materialProcessor: ProcessMaterialPIT_BORDER_JOINT_BOTTOM_RIGHT);
    tps[(int)FPTile.PIT_BORDER_TEE_LEFT]                = new(materialProcessor: ProcessMaterialPIT_BORDER_TEE_LEFT);
    tps[(int)FPTile.PIT_BORDER_TEE_RIGHT]               = new(materialProcessor: ProcessMaterialPIT_BORDER_TEE_RIGHT);
    tps[(int)FPTile.PIT_BORDER_TEE_TOP]                 = new(materialProcessor: ProcessMaterialPIT_BORDER_TEE_TOP);
    tps[(int)FPTile.PIT_BORDER_TEE_BOTTOM]              = new(materialProcessor: ProcessMaterialPIT_BORDER_TEE_BOTTOM);
    tps[(int)FPTile.PIT_BORDER_CAP_LEFT]                = new(materialProcessor: ProcessMaterialPIT_BORDER_CAP_LEFT);
    tps[(int)FPTile.PIT_BORDER_CAP_RIGHT]               = new(materialProcessor: ProcessMaterialPIT_BORDER_CAP_RIGHT);
    tps[(int)FPTile.PIT_BORDER_CAP_TOP]                 = new(materialProcessor: ProcessMaterialPIT_BORDER_CAP_TOP);
    tps[(int)FPTile.PIT_BORDER_CAP_BOTTOM]              = new(materialProcessor: ProcessMaterialPIT_BORDER_CAP_BOTTOM);
    tps[(int)FPTile.PIT_BORDER_RIGHT_AND_TOP_LEFT]      = new(materialProcessor: ProcessMaterialPIT_BORDER_RIGHT_AND_TOP_LEFT);
    tps[(int)FPTile.PIT_BORDER_RIGHT_AND_BOTTOM_LEFT]   = new(materialProcessor: ProcessMaterialPIT_BORDER_RIGHT_AND_BOTTOM_LEFT);
    tps[(int)FPTile.PIT_BORDER_LEFT_AND_TOP_RIGHT]      = new(materialProcessor: ProcessMaterialPIT_BORDER_LEFT_AND_TOP_RIGHT);
    tps[(int)FPTile.PIT_BORDER_LEFT_AND_BOTTOM_RIGHT]   = new(materialProcessor: ProcessMaterialPIT_BORDER_LEFT_AND_BOTTOM_RIGHT);
    tps[(int)FPTile.PIT_BORDER_TOP_AND_BOTTOM_LEFT]     = new(materialProcessor: ProcessMaterialPIT_BORDER_TOP_AND_BOTTOM_LEFT);
    tps[(int)FPTile.PIT_BORDER_TOP_AND_BOTTOM_RIGHT]    = new(materialProcessor: ProcessMaterialPIT_BORDER_TOP_AND_BOTTOM_RIGHT);
    tps[(int)FPTile.PIT_BORDER_BOTTOM_AND_TOP_LEFT]     = new(materialProcessor: ProcessMaterialPIT_BORDER_BOTTOM_AND_TOP_LEFT);
    tps[(int)FPTile.PIT_BORDER_BOTTOM_AND_TOP_RIGHT]    = new(materialProcessor: ProcessMaterialPIT_BORDER_BOTTOM_AND_TOP_RIGHT);
    tps[(int)FPTile.PIT_BORDER_DIAGONAL_TOP_LEFT]       = new(materialProcessor: ProcessMaterialPIT_BORDER_DIAGONAL_TOP_LEFT);
    tps[(int)FPTile.PIT_BORDER_DIAGONAL_BOTTOM_LEFT]    = new(materialProcessor: ProcessMaterialPIT_BORDER_DIAGONAL_BOTTOM_LEFT);
    tps[(int)FPTile.PIT_BORDER_JUNCTION]                = new(materialProcessor: ProcessMaterialPIT_BORDER_JUNCTION);
    tps[(int)FPTile.PIT_BORDER_ALL_SIDES]               = new(materialProcessor: ProcessMaterialPIT_BORDER_ALL_SIDES);
    tps[(int)FPTile.PIT_BORDER_HORIZONTAL]              = new(materialProcessor: ProcessMaterialPIT_BORDER_HORIZONTAL);
    tps[(int)FPTile.PIT_BORDER_VERTICAL]                = new(materialProcessor: ProcessMaterialPIT_BORDER_VERTICAL);

    tps[(int)FPTile.PIT_OVERHANG_CENTER]                  = new(materialProcessor: ProcessMaterialPIT_OVERHANG_CENTER);
    tps[(int)FPTile.PIT_OVERHANG_BOTTOM]                  = new(materialProcessor: ProcessMaterialPIT_OVERHANG_BOTTOM);
    tps[(int)FPTile.PIT_OVERHANG_LEFT]                    = new(materialProcessor: ProcessMaterialPIT_OVERHANG_LEFT);
    tps[(int)FPTile.PIT_OVERHANG_RIGHT]                   = new(materialProcessor: ProcessMaterialPIT_OVERHANG_RIGHT);
    tps[(int)FPTile.PIT_OVERHANG_TOP]                     = new(materialProcessor: ProcessMaterialPIT_OVERHANG_TOP);
    tps[(int)FPTile.PIT_OVERHANG_BOTTOM_LEFT]             = new(materialProcessor: ProcessMaterialPIT_OVERHANG_BOTTOM_LEFT);
    tps[(int)FPTile.PIT_OVERHANG_BOTTOM_RIGHT]            = new(materialProcessor: ProcessMaterialPIT_OVERHANG_BOTTOM_RIGHT);
    tps[(int)FPTile.PIT_OVERHANG_TOP_LEFT]                = new(materialProcessor: ProcessMaterialPIT_OVERHANG_TOP_LEFT);
    tps[(int)FPTile.PIT_OVERHANG_TOP_RIGHT]               = new(materialProcessor: ProcessMaterialPIT_OVERHANG_TOP_RIGHT);
    tps[(int)FPTile.PIT_OVERHANG_INNER_BOTTOM_LEFT]       = new(materialProcessor: ProcessMaterialPIT_OVERHANG_INNER_BOTTOM_LEFT);
    tps[(int)FPTile.PIT_OVERHANG_INNER_BOTTOM_RIGHT]      = new(materialProcessor: ProcessMaterialPIT_OVERHANG_INNER_BOTTOM_RIGHT);
    tps[(int)FPTile.PIT_OVERHANG_INNER_TOP_LEFT]          = new(materialProcessor: ProcessMaterialPIT_OVERHANG_INNER_TOP_LEFT);
    tps[(int)FPTile.PIT_OVERHANG_INNER_TOP_RIGHT]         = new(materialProcessor: ProcessMaterialPIT_OVERHANG_INNER_TOP_RIGHT);
    tps[(int)FPTile.PIT_OVERHANG_INNER_LEFT]              = new(materialProcessor: ProcessMaterialPIT_OVERHANG_INNER_LEFT);
    tps[(int)FPTile.PIT_OVERHANG_INNER_RIGHT]             = new(materialProcessor: ProcessMaterialPIT_OVERHANG_INNER_RIGHT);
    tps[(int)FPTile.PIT_OVERHANG_INNER_TOP]               = new(materialProcessor: ProcessMaterialPIT_OVERHANG_INNER_TOP);
    tps[(int)FPTile.PIT_OVERHANG_INNER_BOTTOM]            = new(materialProcessor: ProcessMaterialPIT_OVERHANG_INNER_BOTTOM);
    tps[(int)FPTile.PIT_OVERHANG_JOINT_TOP_LEFT]          = new(materialProcessor: ProcessMaterialPIT_OVERHANG_JOINT_TOP_LEFT);
    tps[(int)FPTile.PIT_OVERHANG_JOINT_TOP_RIGHT]         = new(materialProcessor: ProcessMaterialPIT_OVERHANG_JOINT_TOP_RIGHT);
    tps[(int)FPTile.PIT_OVERHANG_JOINT_BOTTOM_LEFT]       = new(materialProcessor: ProcessMaterialPIT_OVERHANG_JOINT_BOTTOM_LEFT);
    tps[(int)FPTile.PIT_OVERHANG_JOINT_BOTTOM_RIGHT]      = new(materialProcessor: ProcessMaterialPIT_OVERHANG_JOINT_BOTTOM_RIGHT);
    tps[(int)FPTile.PIT_OVERHANG_TEE_LEFT]                = new(materialProcessor: ProcessMaterialPIT_OVERHANG_TEE_LEFT);
    tps[(int)FPTile.PIT_OVERHANG_TEE_RIGHT]               = new(materialProcessor: ProcessMaterialPIT_OVERHANG_TEE_RIGHT);
    tps[(int)FPTile.PIT_OVERHANG_TEE_TOP]                 = new(materialProcessor: ProcessMaterialPIT_OVERHANG_TEE_TOP);
    tps[(int)FPTile.PIT_OVERHANG_TEE_BOTTOM]              = new(materialProcessor: ProcessMaterialPIT_OVERHANG_TEE_BOTTOM);
    tps[(int)FPTile.PIT_OVERHANG_CAP_LEFT]                = new(materialProcessor: ProcessMaterialPIT_OVERHANG_CAP_LEFT);
    tps[(int)FPTile.PIT_OVERHANG_CAP_RIGHT]               = new(materialProcessor: ProcessMaterialPIT_OVERHANG_CAP_RIGHT);
    tps[(int)FPTile.PIT_OVERHANG_CAP_TOP]                 = new(materialProcessor: ProcessMaterialPIT_OVERHANG_CAP_TOP);
    tps[(int)FPTile.PIT_OVERHANG_CAP_BOTTOM]              = new(materialProcessor: ProcessMaterialPIT_OVERHANG_CAP_BOTTOM);
    tps[(int)FPTile.PIT_OVERHANG_RIGHT_AND_TOP_LEFT]      = new(materialProcessor: ProcessMaterialPIT_OVERHANG_RIGHT_AND_TOP_LEFT);
    tps[(int)FPTile.PIT_OVERHANG_RIGHT_AND_BOTTOM_LEFT]   = new(materialProcessor: ProcessMaterialPIT_OVERHANG_RIGHT_AND_BOTTOM_LEFT);
    tps[(int)FPTile.PIT_OVERHANG_LEFT_AND_TOP_RIGHT]      = new(materialProcessor: ProcessMaterialPIT_OVERHANG_LEFT_AND_TOP_RIGHT);
    tps[(int)FPTile.PIT_OVERHANG_LEFT_AND_BOTTOM_RIGHT]   = new(materialProcessor: ProcessMaterialPIT_OVERHANG_LEFT_AND_BOTTOM_RIGHT);
    tps[(int)FPTile.PIT_OVERHANG_TOP_AND_BOTTOM_LEFT]     = new(materialProcessor: ProcessMaterialPIT_OVERHANG_TOP_AND_BOTTOM_LEFT);
    tps[(int)FPTile.PIT_OVERHANG_TOP_AND_BOTTOM_RIGHT]    = new(materialProcessor: ProcessMaterialPIT_OVERHANG_TOP_AND_BOTTOM_RIGHT);
    tps[(int)FPTile.PIT_OVERHANG_BOTTOM_AND_TOP_LEFT]     = new(materialProcessor: ProcessMaterialPIT_OVERHANG_BOTTOM_AND_TOP_LEFT);
    tps[(int)FPTile.PIT_OVERHANG_BOTTOM_AND_TOP_RIGHT]    = new(materialProcessor: ProcessMaterialPIT_OVERHANG_BOTTOM_AND_TOP_RIGHT);
    tps[(int)FPTile.PIT_OVERHANG_DIAGONAL_TOP_LEFT]       = new(materialProcessor: ProcessMaterialPIT_OVERHANG_DIAGONAL_TOP_LEFT);
    tps[(int)FPTile.PIT_OVERHANG_DIAGONAL_BOTTOM_LEFT]    = new(materialProcessor: ProcessMaterialPIT_OVERHANG_DIAGONAL_BOTTOM_LEFT);
    tps[(int)FPTile.PIT_OVERHANG_JUNCTION]                = new(materialProcessor: ProcessMaterialPIT_OVERHANG_JUNCTION);
    tps[(int)FPTile.PIT_OVERHANG_ALL_SIDES]               = new(materialProcessor: ProcessMaterialPIT_OVERHANG_ALL_SIDES);
    tps[(int)FPTile.PIT_OVERHANG_HORIZONTAL]              = new(materialProcessor: ProcessMaterialPIT_OVERHANG_HORIZONTAL);
    tps[(int)FPTile.PIT_OVERHANG_VERTICAL]                = new(materialProcessor: ProcessMaterialPIT_OVERHANG_VERTICAL);

    tps[(int)FPTile.FACE_WALL_TOP]                   = new(processor: ProcessFACE_WALL_TOP);
    tps[(int)FPTile.FACE_WALL_BOTTOM]                = new(processor: ProcessFACE_WALL_BOTTOM);

    tps[(int)FPTile.CARPET_CENTER]                  = new(processor: ProcessCARPET_CENTER);
    tps[(int)FPTile.CARPET_BOTTOM]                  = new(processor: ProcessCARPET_BOTTOM);
    tps[(int)FPTile.CARPET_LEFT]                    = new(processor: ProcessCARPET_LEFT);
    tps[(int)FPTile.CARPET_RIGHT]                   = new(processor: ProcessCARPET_RIGHT);
    tps[(int)FPTile.CARPET_TOP]                     = new(processor: ProcessCARPET_TOP);
    tps[(int)FPTile.CARPET_BOTTOM_LEFT]             = new(processor: ProcessCARPET_BOTTOM_LEFT);
    tps[(int)FPTile.CARPET_BOTTOM_RIGHT]            = new(processor: ProcessCARPET_BOTTOM_RIGHT);
    tps[(int)FPTile.CARPET_TOP_LEFT]                = new(processor: ProcessCARPET_TOP_LEFT);
    tps[(int)FPTile.CARPET_TOP_RIGHT]               = new(processor: ProcessCARPET_TOP_RIGHT);
    tps[(int)FPTile.CARPET_INNER_BOTTOM_LEFT]       = new(processor: ProcessCARPET_INNER_BOTTOM_LEFT);
    tps[(int)FPTile.CARPET_INNER_BOTTOM_RIGHT]      = new(processor: ProcessCARPET_INNER_BOTTOM_RIGHT);
    tps[(int)FPTile.CARPET_INNER_TOP_LEFT]          = new(processor: ProcessCARPET_INNER_TOP_LEFT);
    tps[(int)FPTile.CARPET_INNER_TOP_RIGHT]         = new(processor: ProcessCARPET_INNER_TOP_RIGHT);
    tps[(int)FPTile.CARPET_INNER_LEFT]              = new(processor: ProcessCARPET_INNER_LEFT);
    tps[(int)FPTile.CARPET_INNER_RIGHT]             = new(processor: ProcessCARPET_INNER_RIGHT);
    tps[(int)FPTile.CARPET_INNER_TOP]               = new(processor: ProcessCARPET_INNER_TOP);
    tps[(int)FPTile.CARPET_INNER_BOTTOM]            = new(processor: ProcessCARPET_INNER_BOTTOM);
    tps[(int)FPTile.CARPET_JOINT_TOP_LEFT]          = new(processor: ProcessCARPET_JOINT_TOP_LEFT);
    tps[(int)FPTile.CARPET_JOINT_TOP_RIGHT]         = new(processor: ProcessCARPET_JOINT_TOP_RIGHT);
    tps[(int)FPTile.CARPET_JOINT_BOTTOM_LEFT]       = new(processor: ProcessCARPET_JOINT_BOTTOM_LEFT);
    tps[(int)FPTile.CARPET_JOINT_BOTTOM_RIGHT]      = new(processor: ProcessCARPET_JOINT_BOTTOM_RIGHT);
    tps[(int)FPTile.CARPET_TEE_LEFT]                = new(processor: ProcessCARPET_TEE_LEFT);
    tps[(int)FPTile.CARPET_TEE_RIGHT]               = new(processor: ProcessCARPET_TEE_RIGHT);
    tps[(int)FPTile.CARPET_TEE_TOP]                 = new(processor: ProcessCARPET_TEE_TOP);
    tps[(int)FPTile.CARPET_TEE_BOTTOM]              = new(processor: ProcessCARPET_TEE_BOTTOM);
    tps[(int)FPTile.CARPET_CAP_LEFT]                = new(processor: ProcessCARPET_CAP_LEFT);
    tps[(int)FPTile.CARPET_CAP_RIGHT]               = new(processor: ProcessCARPET_CAP_RIGHT);
    tps[(int)FPTile.CARPET_CAP_TOP]                 = new(processor: ProcessCARPET_CAP_TOP);
    tps[(int)FPTile.CARPET_CAP_BOTTOM]              = new(processor: ProcessCARPET_CAP_BOTTOM);
    tps[(int)FPTile.CARPET_RIGHT_AND_TOP_LEFT]      = new(processor: ProcessCARPET_RIGHT_AND_TOP_LEFT);
    tps[(int)FPTile.CARPET_RIGHT_AND_BOTTOM_LEFT]   = new(processor: ProcessCARPET_RIGHT_AND_BOTTOM_LEFT);
    tps[(int)FPTile.CARPET_LEFT_AND_TOP_RIGHT]      = new(processor: ProcessCARPET_LEFT_AND_TOP_RIGHT);
    tps[(int)FPTile.CARPET_LEFT_AND_BOTTOM_RIGHT]   = new(processor: ProcessCARPET_LEFT_AND_BOTTOM_RIGHT);
    tps[(int)FPTile.CARPET_TOP_AND_BOTTOM_LEFT]     = new(processor: ProcessCARPET_TOP_AND_BOTTOM_LEFT);
    tps[(int)FPTile.CARPET_TOP_AND_BOTTOM_RIGHT]    = new(processor: ProcessCARPET_TOP_AND_BOTTOM_RIGHT);
    tps[(int)FPTile.CARPET_BOTTOM_AND_TOP_LEFT]     = new(processor: ProcessCARPET_BOTTOM_AND_TOP_LEFT);
    tps[(int)FPTile.CARPET_BOTTOM_AND_TOP_RIGHT]    = new(processor: ProcessCARPET_BOTTOM_AND_TOP_RIGHT);
    tps[(int)FPTile.CARPET_DIAGONAL_TOP_LEFT]       = new(processor: ProcessCARPET_DIAGONAL_TOP_LEFT);
    tps[(int)FPTile.CARPET_DIAGONAL_BOTTOM_LEFT]    = new(processor: ProcessCARPET_DIAGONAL_BOTTOM_LEFT);
    tps[(int)FPTile.CARPET_JUNCTION]                = new(processor: ProcessCARPET_JUNCTION);
    tps[(int)FPTile.CARPET_ALL_SIDES]               = new(processor: ProcessCARPET_ALL_SIDES);
    tps[(int)FPTile.CARPET_HORIZONTAL]              = new(processor: ProcessCARPET_HORIZONTAL);
    tps[(int)FPTile.CARPET_VERTICAL]                = new(processor: ProcessCARPET_VERTICAL);

    tps[(int)FPTile.BIG_FLOOR_CENTER]                = new(processor: ProcessBIG_FLOOR_CENTER);
    tps[(int)FPTile.BIG_FLOOR_RIGHT]                 = new(processor: ProcessBIG_FLOOR_RIGHT);
    tps[(int)FPTile.BIG_FLOOR_LEFT]                  = new(processor: ProcessBIG_FLOOR_LEFT);
    tps[(int)FPTile.BIG_FLOOR_TOP]                   = new(processor: ProcessBIG_FLOOR_TOP);
    tps[(int)FPTile.BIG_FLOOR_BOTTOM]                = new(processor: ProcessBIG_FLOOR_BOTTOM);
    tps[(int)FPTile.BIG_FLOOR_TOP_RIGHT]             = new(processor: ProcessBIG_FLOOR_TOP_RIGHT);
    tps[(int)FPTile.BIG_FLOOR_TOP_LEFT]              = new(processor: ProcessBIG_FLOOR_TOP_LEFT);
    tps[(int)FPTile.BIG_FLOOR_BOTTOM_RIGHT]          = new(processor: ProcessBIG_FLOOR_BOTTOM_RIGHT);
    tps[(int)FPTile.BIG_FLOOR_BOTTOM_LEFT]           = new(processor: ProcessBIG_FLOOR_BOTTOM_LEFT);

    tps[(int)FPTile.CHANNEL_CENTER]                  = new(processor: ProcessCHANNEL_CENTER);
    tps[(int)FPTile.CHANNEL_BOTTOM]                  = new(processor: ProcessCHANNEL_BOTTOM);
    tps[(int)FPTile.CHANNEL_LEFT]                    = new(processor: ProcessCHANNEL_LEFT);
    tps[(int)FPTile.CHANNEL_RIGHT]                   = new(processor: ProcessCHANNEL_RIGHT);
    tps[(int)FPTile.CHANNEL_TOP]                     = new(processor: ProcessCHANNEL_TOP);
    tps[(int)FPTile.CHANNEL_BOTTOM_LEFT]             = new(processor: ProcessCHANNEL_BOTTOM_LEFT);
    tps[(int)FPTile.CHANNEL_BOTTOM_RIGHT]            = new(processor: ProcessCHANNEL_BOTTOM_RIGHT);
    tps[(int)FPTile.CHANNEL_TOP_LEFT]                = new(processor: ProcessCHANNEL_TOP_LEFT);
    tps[(int)FPTile.CHANNEL_TOP_RIGHT]               = new(processor: ProcessCHANNEL_TOP_RIGHT);
    tps[(int)FPTile.CHANNEL_INNER_BOTTOM_LEFT]       = new(processor: ProcessCHANNEL_INNER_BOTTOM_LEFT);
    tps[(int)FPTile.CHANNEL_INNER_BOTTOM_RIGHT]      = new(processor: ProcessCHANNEL_INNER_BOTTOM_RIGHT);
    tps[(int)FPTile.CHANNEL_INNER_TOP_LEFT]          = new(processor: ProcessCHANNEL_INNER_TOP_LEFT);
    tps[(int)FPTile.CHANNEL_INNER_TOP_RIGHT]         = new(processor: ProcessCHANNEL_INNER_TOP_RIGHT);
    tps[(int)FPTile.CHANNEL_INNER_LEFT]              = new(processor: ProcessCHANNEL_INNER_LEFT);
    tps[(int)FPTile.CHANNEL_INNER_RIGHT]             = new(processor: ProcessCHANNEL_INNER_RIGHT);
    tps[(int)FPTile.CHANNEL_INNER_TOP]               = new(processor: ProcessCHANNEL_INNER_TOP);
    tps[(int)FPTile.CHANNEL_INNER_BOTTOM]            = new(processor: ProcessCHANNEL_INNER_BOTTOM);
    tps[(int)FPTile.CHANNEL_JOINT_TOP_LEFT]          = new(processor: ProcessCHANNEL_JOINT_TOP_LEFT);
    tps[(int)FPTile.CHANNEL_JOINT_TOP_RIGHT]         = new(processor: ProcessCHANNEL_JOINT_TOP_RIGHT);
    tps[(int)FPTile.CHANNEL_JOINT_BOTTOM_LEFT]       = new(processor: ProcessCHANNEL_JOINT_BOTTOM_LEFT);
    tps[(int)FPTile.CHANNEL_JOINT_BOTTOM_RIGHT]      = new(processor: ProcessCHANNEL_JOINT_BOTTOM_RIGHT);
    tps[(int)FPTile.CHANNEL_TEE_LEFT]                = new(processor: ProcessCHANNEL_TEE_LEFT);
    tps[(int)FPTile.CHANNEL_TEE_RIGHT]               = new(processor: ProcessCHANNEL_TEE_RIGHT);
    tps[(int)FPTile.CHANNEL_TEE_TOP]                 = new(processor: ProcessCHANNEL_TEE_TOP);
    tps[(int)FPTile.CHANNEL_TEE_BOTTOM]              = new(processor: ProcessCHANNEL_TEE_BOTTOM);
    tps[(int)FPTile.CHANNEL_CAP_LEFT]                = new(processor: ProcessCHANNEL_CAP_LEFT);
    tps[(int)FPTile.CHANNEL_CAP_RIGHT]               = new(processor: ProcessCHANNEL_CAP_RIGHT);
    tps[(int)FPTile.CHANNEL_CAP_TOP]                 = new(processor: ProcessCHANNEL_CAP_TOP);
    tps[(int)FPTile.CHANNEL_CAP_BOTTOM]              = new(processor: ProcessCHANNEL_CAP_BOTTOM);
    tps[(int)FPTile.CHANNEL_RIGHT_AND_TOP_LEFT]      = new(processor: ProcessCHANNEL_RIGHT_AND_TOP_LEFT);
    tps[(int)FPTile.CHANNEL_RIGHT_AND_BOTTOM_LEFT]   = new(processor: ProcessCHANNEL_RIGHT_AND_BOTTOM_LEFT);
    tps[(int)FPTile.CHANNEL_LEFT_AND_TOP_RIGHT]      = new(processor: ProcessCHANNEL_LEFT_AND_TOP_RIGHT);
    tps[(int)FPTile.CHANNEL_LEFT_AND_BOTTOM_RIGHT]   = new(processor: ProcessCHANNEL_LEFT_AND_BOTTOM_RIGHT);
    tps[(int)FPTile.CHANNEL_TOP_AND_BOTTOM_LEFT]     = new(processor: ProcessCHANNEL_TOP_AND_BOTTOM_LEFT);
    tps[(int)FPTile.CHANNEL_TOP_AND_BOTTOM_RIGHT]    = new(processor: ProcessCHANNEL_TOP_AND_BOTTOM_RIGHT);
    tps[(int)FPTile.CHANNEL_BOTTOM_AND_TOP_LEFT]     = new(processor: ProcessCHANNEL_BOTTOM_AND_TOP_LEFT);
    tps[(int)FPTile.CHANNEL_BOTTOM_AND_TOP_RIGHT]    = new(processor: ProcessCHANNEL_BOTTOM_AND_TOP_RIGHT);
    tps[(int)FPTile.CHANNEL_DIAGONAL_TOP_LEFT]       = new(processor: ProcessCHANNEL_DIAGONAL_TOP_LEFT);
    tps[(int)FPTile.CHANNEL_DIAGONAL_BOTTOM_LEFT]    = new(processor: ProcessCHANNEL_DIAGONAL_BOTTOM_LEFT);
    tps[(int)FPTile.CHANNEL_JUNCTION]                = new(processor: ProcessCHANNEL_JUNCTION);
    tps[(int)FPTile.CHANNEL_ALL_SIDES]               = new(processor: ProcessCHANNEL_ALL_SIDES);
    tps[(int)FPTile.CHANNEL_HORIZONTAL]              = new(processor: ProcessCHANNEL_HORIZONTAL);
    tps[(int)FPTile.CHANNEL_VERTICAL]                = new(processor: ProcessCHANNEL_VERTICAL);

    tps[(int)FPTile.DECAL_CENTER]                  = new(processor: ProcessDECAL_CENTER);
    tps[(int)FPTile.DECAL_BOTTOM]                  = new(processor: ProcessDECAL_BOTTOM);
    tps[(int)FPTile.DECAL_LEFT]                    = new(processor: ProcessDECAL_LEFT);
    tps[(int)FPTile.DECAL_RIGHT]                   = new(processor: ProcessDECAL_RIGHT);
    tps[(int)FPTile.DECAL_TOP]                     = new(processor: ProcessDECAL_TOP);
    tps[(int)FPTile.DECAL_BOTTOM_LEFT]             = new(processor: ProcessDECAL_BOTTOM_LEFT);
    tps[(int)FPTile.DECAL_BOTTOM_RIGHT]            = new(processor: ProcessDECAL_BOTTOM_RIGHT);
    tps[(int)FPTile.DECAL_TOP_LEFT]                = new(processor: ProcessDECAL_TOP_LEFT);
    tps[(int)FPTile.DECAL_TOP_RIGHT]               = new(processor: ProcessDECAL_TOP_RIGHT);
    tps[(int)FPTile.DECAL_INNER_BOTTOM_LEFT]       = new(processor: ProcessDECAL_INNER_BOTTOM_LEFT);
    tps[(int)FPTile.DECAL_INNER_BOTTOM_RIGHT]      = new(processor: ProcessDECAL_INNER_BOTTOM_RIGHT);
    tps[(int)FPTile.DECAL_INNER_TOP_LEFT]          = new(processor: ProcessDECAL_INNER_TOP_LEFT);
    tps[(int)FPTile.DECAL_INNER_TOP_RIGHT]         = new(processor: ProcessDECAL_INNER_TOP_RIGHT);
    tps[(int)FPTile.DECAL_INNER_LEFT]              = new(processor: ProcessDECAL_INNER_LEFT);
    tps[(int)FPTile.DECAL_INNER_RIGHT]             = new(processor: ProcessDECAL_INNER_RIGHT);
    tps[(int)FPTile.DECAL_INNER_TOP]               = new(processor: ProcessDECAL_INNER_TOP);
    tps[(int)FPTile.DECAL_INNER_BOTTOM]            = new(processor: ProcessDECAL_INNER_BOTTOM);
    tps[(int)FPTile.DECAL_JOINT_TOP_LEFT]          = new(processor: ProcessDECAL_JOINT_TOP_LEFT);
    tps[(int)FPTile.DECAL_JOINT_TOP_RIGHT]         = new(processor: ProcessDECAL_JOINT_TOP_RIGHT);
    tps[(int)FPTile.DECAL_JOINT_BOTTOM_LEFT]       = new(processor: ProcessDECAL_JOINT_BOTTOM_LEFT);
    tps[(int)FPTile.DECAL_JOINT_BOTTOM_RIGHT]      = new(processor: ProcessDECAL_JOINT_BOTTOM_RIGHT);
    tps[(int)FPTile.DECAL_TEE_LEFT]                = new(processor: ProcessDECAL_TEE_LEFT);
    tps[(int)FPTile.DECAL_TEE_RIGHT]               = new(processor: ProcessDECAL_TEE_RIGHT);
    tps[(int)FPTile.DECAL_TEE_TOP]                 = new(processor: ProcessDECAL_TEE_TOP);
    tps[(int)FPTile.DECAL_TEE_BOTTOM]              = new(processor: ProcessDECAL_TEE_BOTTOM);
    tps[(int)FPTile.DECAL_CAP_LEFT]                = new(processor: ProcessDECAL_CAP_LEFT);
    tps[(int)FPTile.DECAL_CAP_RIGHT]               = new(processor: ProcessDECAL_CAP_RIGHT);
    tps[(int)FPTile.DECAL_CAP_TOP]                 = new(processor: ProcessDECAL_CAP_TOP);
    tps[(int)FPTile.DECAL_CAP_BOTTOM]              = new(processor: ProcessDECAL_CAP_BOTTOM);
    tps[(int)FPTile.DECAL_RIGHT_AND_TOP_LEFT]      = new(processor: ProcessDECAL_RIGHT_AND_TOP_LEFT);
    tps[(int)FPTile.DECAL_RIGHT_AND_BOTTOM_LEFT]   = new(processor: ProcessDECAL_RIGHT_AND_BOTTOM_LEFT);
    tps[(int)FPTile.DECAL_LEFT_AND_TOP_RIGHT]      = new(processor: ProcessDECAL_LEFT_AND_TOP_RIGHT);
    tps[(int)FPTile.DECAL_LEFT_AND_BOTTOM_RIGHT]   = new(processor: ProcessDECAL_LEFT_AND_BOTTOM_RIGHT);
    tps[(int)FPTile.DECAL_TOP_AND_BOTTOM_LEFT]     = new(processor: ProcessDECAL_TOP_AND_BOTTOM_LEFT);
    tps[(int)FPTile.DECAL_TOP_AND_BOTTOM_RIGHT]    = new(processor: ProcessDECAL_TOP_AND_BOTTOM_RIGHT);
    tps[(int)FPTile.DECAL_BOTTOM_AND_TOP_LEFT]     = new(processor: ProcessDECAL_BOTTOM_AND_TOP_LEFT);
    tps[(int)FPTile.DECAL_BOTTOM_AND_TOP_RIGHT]    = new(processor: ProcessDECAL_BOTTOM_AND_TOP_RIGHT);
    tps[(int)FPTile.DECAL_DIAGONAL_TOP_LEFT]       = new(processor: ProcessDECAL_DIAGONAL_TOP_LEFT);
    tps[(int)FPTile.DECAL_DIAGONAL_BOTTOM_LEFT]    = new(processor: ProcessDECAL_DIAGONAL_BOTTOM_LEFT);
    tps[(int)FPTile.DECAL_JUNCTION]                = new(processor: ProcessDECAL_JUNCTION);
    tps[(int)FPTile.DECAL_ALL_SIDES]               = new(processor: ProcessDECAL_ALL_SIDES);
    tps[(int)FPTile.DECAL_HORIZONTAL]              = new(processor: ProcessDECAL_HORIZONTAL);
    tps[(int)FPTile.DECAL_VERTICAL]                = new(processor: ProcessDECAL_VERTICAL);

    tps[(int)FPTile.PATTERN_CENTER]                  = new(processor: ProcessPATTERN_CENTER);
    tps[(int)FPTile.PATTERN_BOTTOM]                  = new(processor: ProcessPATTERN_BOTTOM);
    tps[(int)FPTile.PATTERN_LEFT]                    = new(processor: ProcessPATTERN_LEFT);
    tps[(int)FPTile.PATTERN_RIGHT]                   = new(processor: ProcessPATTERN_RIGHT);
    tps[(int)FPTile.PATTERN_TOP]                     = new(processor: ProcessPATTERN_TOP);
    tps[(int)FPTile.PATTERN_BOTTOM_LEFT]             = new(processor: ProcessPATTERN_BOTTOM_LEFT);
    tps[(int)FPTile.PATTERN_BOTTOM_RIGHT]            = new(processor: ProcessPATTERN_BOTTOM_RIGHT);
    tps[(int)FPTile.PATTERN_TOP_LEFT]                = new(processor: ProcessPATTERN_TOP_LEFT);
    tps[(int)FPTile.PATTERN_TOP_RIGHT]               = new(processor: ProcessPATTERN_TOP_RIGHT);
    tps[(int)FPTile.PATTERN_INNER_BOTTOM_LEFT]       = new(processor: ProcessPATTERN_INNER_BOTTOM_LEFT);
    tps[(int)FPTile.PATTERN_INNER_BOTTOM_RIGHT]      = new(processor: ProcessPATTERN_INNER_BOTTOM_RIGHT);
    tps[(int)FPTile.PATTERN_INNER_TOP_LEFT]          = new(processor: ProcessPATTERN_INNER_TOP_LEFT);
    tps[(int)FPTile.PATTERN_INNER_TOP_RIGHT]         = new(processor: ProcessPATTERN_INNER_TOP_RIGHT);
    tps[(int)FPTile.PATTERN_INNER_LEFT]              = new(processor: ProcessPATTERN_INNER_LEFT);
    tps[(int)FPTile.PATTERN_INNER_RIGHT]             = new(processor: ProcessPATTERN_INNER_RIGHT);
    tps[(int)FPTile.PATTERN_INNER_TOP]               = new(processor: ProcessPATTERN_INNER_TOP);
    tps[(int)FPTile.PATTERN_INNER_BOTTOM]            = new(processor: ProcessPATTERN_INNER_BOTTOM);
    tps[(int)FPTile.PATTERN_JOINT_TOP_LEFT]          = new(processor: ProcessPATTERN_JOINT_TOP_LEFT);
    tps[(int)FPTile.PATTERN_JOINT_TOP_RIGHT]         = new(processor: ProcessPATTERN_JOINT_TOP_RIGHT);
    tps[(int)FPTile.PATTERN_JOINT_BOTTOM_LEFT]       = new(processor: ProcessPATTERN_JOINT_BOTTOM_LEFT);
    tps[(int)FPTile.PATTERN_JOINT_BOTTOM_RIGHT]      = new(processor: ProcessPATTERN_JOINT_BOTTOM_RIGHT);
    tps[(int)FPTile.PATTERN_TEE_LEFT]                = new(processor: ProcessPATTERN_TEE_LEFT);
    tps[(int)FPTile.PATTERN_TEE_RIGHT]               = new(processor: ProcessPATTERN_TEE_RIGHT);
    tps[(int)FPTile.PATTERN_TEE_TOP]                 = new(processor: ProcessPATTERN_TEE_TOP);
    tps[(int)FPTile.PATTERN_TEE_BOTTOM]              = new(processor: ProcessPATTERN_TEE_BOTTOM);
    tps[(int)FPTile.PATTERN_CAP_LEFT]                = new(processor: ProcessPATTERN_CAP_LEFT);
    tps[(int)FPTile.PATTERN_CAP_RIGHT]               = new(processor: ProcessPATTERN_CAP_RIGHT);
    tps[(int)FPTile.PATTERN_CAP_TOP]                 = new(processor: ProcessPATTERN_CAP_TOP);
    tps[(int)FPTile.PATTERN_CAP_BOTTOM]              = new(processor: ProcessPATTERN_CAP_BOTTOM);
    tps[(int)FPTile.PATTERN_RIGHT_AND_TOP_LEFT]      = new(processor: ProcessPATTERN_RIGHT_AND_TOP_LEFT);
    tps[(int)FPTile.PATTERN_RIGHT_AND_BOTTOM_LEFT]   = new(processor: ProcessPATTERN_RIGHT_AND_BOTTOM_LEFT);
    tps[(int)FPTile.PATTERN_LEFT_AND_TOP_RIGHT]      = new(processor: ProcessPATTERN_LEFT_AND_TOP_RIGHT);
    tps[(int)FPTile.PATTERN_LEFT_AND_BOTTOM_RIGHT]   = new(processor: ProcessPATTERN_LEFT_AND_BOTTOM_RIGHT);
    tps[(int)FPTile.PATTERN_TOP_AND_BOTTOM_LEFT]     = new(processor: ProcessPATTERN_TOP_AND_BOTTOM_LEFT);
    tps[(int)FPTile.PATTERN_TOP_AND_BOTTOM_RIGHT]    = new(processor: ProcessPATTERN_TOP_AND_BOTTOM_RIGHT);
    tps[(int)FPTile.PATTERN_BOTTOM_AND_TOP_LEFT]     = new(processor: ProcessPATTERN_BOTTOM_AND_TOP_LEFT);
    tps[(int)FPTile.PATTERN_BOTTOM_AND_TOP_RIGHT]    = new(processor: ProcessPATTERN_BOTTOM_AND_TOP_RIGHT);
    tps[(int)FPTile.PATTERN_DIAGONAL_TOP_LEFT]       = new(processor: ProcessPATTERN_DIAGONAL_TOP_LEFT);
    tps[(int)FPTile.PATTERN_DIAGONAL_BOTTOM_LEFT]    = new(processor: ProcessPATTERN_DIAGONAL_BOTTOM_LEFT);
    tps[(int)FPTile.PATTERN_JUNCTION]                = new(processor: ProcessPATTERN_JUNCTION);
    tps[(int)FPTile.PATTERN_ALL_SIDES]               = new(processor: ProcessPATTERN_ALL_SIDES);
    tps[(int)FPTile.PATTERN_HORIZONTAL]              = new(processor: ProcessPATTERN_HORIZONTAL);
    tps[(int)FPTile.PATTERN_VERTICAL]                = new(processor: ProcessPATTERN_VERTICAL);

    // multi-tile processors
    tps[(int)FPTile.PIT_WALL_HIGH_ALL]               = new(materialProcessor: ProcessMaterialPIT_WALL_HIGH_ALL);

    // raw processor
    tps[(int)FPTile.RAW]                             = new();

    return tps;
  }

  private static void ProcessMaterialCEILING_CENTER(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.centerIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_BOTTOM(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.bottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.leftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.rightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_TOP(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.topIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_BOTTOM_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.bottomLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_BOTTOM_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.bottomRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_TOP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.topLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_TOP_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.topRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_INNER_BOTTOM_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.bottomLeftNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_INNER_BOTTOM_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.bottomRightNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_INNER_TOP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.topLeftNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_INNER_TOP_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.topRightNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_INNER_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.doubleNubsLeft.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_INNER_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.doubleNubsRight.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_INNER_TOP(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.doubleNubsTop.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_INNER_BOTTOM(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.doubleNubsBottom.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_JOINT_TOP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.topLeftWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_JOINT_TOP_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.topRightWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_JOINT_BOTTOM_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.bottomLeftWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_JOINT_BOTTOM_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.bottomRightWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_TEE_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.borderRightNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_TEE_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.borderLeftNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_TEE_TOP(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.borderBottomNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_TEE_BOTTOM(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.borderTopNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_CAP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.leftCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_CAP_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.rightCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_CAP_TOP(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.topCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_CAP_BOTTOM(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.bottomCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_RIGHT_AND_TOP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.borderRightNubTopIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_RIGHT_AND_BOTTOM_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.borderRightNubBottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_LEFT_AND_TOP_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.borderLeftNubTopIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_LEFT_AND_BOTTOM_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.borderLeftNubBottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_TOP_AND_BOTTOM_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.borderTopNubLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_TOP_AND_BOTTOM_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.borderTopNubRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_BOTTOM_AND_TOP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.borderBottomNubLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_BOTTOM_AND_TOP_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.borderBottomNubRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_DIAGONAL_BOTTOM_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.diagonalNubsTopRightBottomLeft.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_DIAGONAL_TOP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.diagonalNubsTopLeftBottomRight.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_JUNCTION(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.quadNubs.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_ALL_SIDES(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.allSidesIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_HORIZONTAL(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.horizontalIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialCEILING_VERTICAL(int index, DungeonMaterial material, bool needsInit)
    => material.roomCeilingBorderGrid.verticalIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_WALL_HIGH(int index, DungeonMaterial material, bool needsInit)
    => material.pitLayoutGrid.topIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_WALL_LOW(int index, DungeonMaterial material, bool needsInit)
    => material.pitLayoutGrid.topCenterIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_FLOOR_HIGH(int index, DungeonMaterial material, bool needsInit)
    => material.pitLayoutGrid.centerIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_FLOOR_LOW(int index, DungeonMaterial material, bool needsInit)
    => material.pitLayoutGrid.bottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_CENTER(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.centerIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_BOTTOM(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.bottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.leftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.rightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_TOP(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.topIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_BOTTOM_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.bottomLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_BOTTOM_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.bottomRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_TOP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.topLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_TOP_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.topRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_INNER_BOTTOM_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.bottomLeftNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_INNER_BOTTOM_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.bottomRightNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_INNER_TOP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.topLeftNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_INNER_TOP_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.topRightNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_INNER_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.doubleNubsLeft.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_INNER_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.doubleNubsRight.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_INNER_TOP(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.doubleNubsTop.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_INNER_BOTTOM(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.doubleNubsBottom.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_JOINT_TOP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.topLeftWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_JOINT_TOP_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.topRightWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_JOINT_BOTTOM_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.bottomLeftWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_JOINT_BOTTOM_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.bottomRightWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_TEE_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.borderRightNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_TEE_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.borderLeftNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_TEE_TOP(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.borderBottomNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_TEE_BOTTOM(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.borderTopNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_CAP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.leftCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_CAP_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.rightCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_CAP_TOP(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.topCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_CAP_BOTTOM(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.bottomCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_RIGHT_AND_TOP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.borderRightNubTopIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_RIGHT_AND_BOTTOM_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.borderRightNubBottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_LEFT_AND_TOP_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.borderLeftNubTopIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_LEFT_AND_BOTTOM_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.borderLeftNubBottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_TOP_AND_BOTTOM_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.borderTopNubLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_TOP_AND_BOTTOM_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.borderTopNubRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_BOTTOM_AND_TOP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.borderBottomNubLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_BOTTOM_AND_TOP_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.borderBottomNubRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_DIAGONAL_BOTTOM_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.diagonalNubsTopRightBottomLeft.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_DIAGONAL_TOP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.diagonalNubsTopLeftBottomRight.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_JUNCTION(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.quadNubs.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_ALL_SIDES(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.allSidesIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_HORIZONTAL(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.horizontalIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialFLOOR_BORDER_VERTICAL(int index, DungeonMaterial material, bool needsInit)
    => material.roomFloorBorderGrid.verticalIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_CENTER(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.centerIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_BOTTOM(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.bottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.leftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.rightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_TOP(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.topIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_BOTTOM_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.bottomLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_BOTTOM_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.bottomRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_TOP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.topLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_TOP_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.topRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_INNER_BOTTOM_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.bottomLeftNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_INNER_BOTTOM_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.bottomRightNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_INNER_TOP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.topLeftNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_INNER_TOP_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.topRightNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_INNER_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.doubleNubsLeft.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_INNER_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.doubleNubsRight.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_INNER_TOP(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.doubleNubsTop.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_INNER_BOTTOM(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.doubleNubsBottom.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_JOINT_TOP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.topLeftWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_JOINT_TOP_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.topRightWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_JOINT_BOTTOM_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.bottomLeftWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_JOINT_BOTTOM_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.bottomRightWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_TEE_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.borderRightNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_TEE_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.borderLeftNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_TEE_TOP(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.borderBottomNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_TEE_BOTTOM(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.borderTopNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_CAP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.leftCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_CAP_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.rightCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_CAP_TOP(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.topCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_CAP_BOTTOM(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.bottomCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_RIGHT_AND_TOP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.borderRightNubTopIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_RIGHT_AND_BOTTOM_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.borderRightNubBottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_LEFT_AND_TOP_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.borderLeftNubTopIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_LEFT_AND_BOTTOM_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.borderLeftNubBottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_TOP_AND_BOTTOM_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.borderTopNubLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_TOP_AND_BOTTOM_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.borderTopNubRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_BOTTOM_AND_TOP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.borderBottomNubLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_BOTTOM_AND_TOP_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.borderBottomNubRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_DIAGONAL_BOTTOM_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.diagonalNubsTopRightBottomLeft.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_DIAGONAL_TOP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.diagonalNubsTopLeftBottomRight.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_JUNCTION(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.quadNubs.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_ALL_SIDES(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.allSidesIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_HORIZONTAL(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.horizontalIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_BORDER_VERTICAL(int index, DungeonMaterial material, bool needsInit)
    => material.pitBorderFlatGrid.verticalIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_CENTER(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.centerIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_BOTTOM(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.bottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.leftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.rightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_TOP(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.topIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_BOTTOM_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.bottomLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_BOTTOM_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.bottomRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_TOP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.topLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_TOP_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.topRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_INNER_BOTTOM_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.bottomLeftNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_INNER_BOTTOM_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.bottomRightNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_INNER_TOP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.topLeftNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_INNER_TOP_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.topRightNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_INNER_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.doubleNubsLeft.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_INNER_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.doubleNubsRight.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_INNER_TOP(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.doubleNubsTop.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_INNER_BOTTOM(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.doubleNubsBottom.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_JOINT_TOP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.topLeftWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_JOINT_TOP_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.topRightWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_JOINT_BOTTOM_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.bottomLeftWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_JOINT_BOTTOM_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.bottomRightWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_TEE_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.borderRightNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_TEE_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.borderLeftNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_TEE_TOP(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.borderBottomNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_TEE_BOTTOM(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.borderTopNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_CAP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.leftCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_CAP_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.rightCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_CAP_TOP(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.topCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_CAP_BOTTOM(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.bottomCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_RIGHT_AND_TOP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.borderRightNubTopIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_RIGHT_AND_BOTTOM_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.borderRightNubBottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_LEFT_AND_TOP_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.borderLeftNubTopIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_LEFT_AND_BOTTOM_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.borderLeftNubBottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_TOP_AND_BOTTOM_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.borderTopNubLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_TOP_AND_BOTTOM_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.borderTopNubRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_BOTTOM_AND_TOP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.borderBottomNubLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_BOTTOM_AND_TOP_RIGHT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.borderBottomNubRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_DIAGONAL_BOTTOM_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.diagonalNubsTopRightBottomLeft.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_DIAGONAL_TOP_LEFT(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.diagonalNubsTopLeftBottomRight.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_JUNCTION(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.quadNubs.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_ALL_SIDES(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.allSidesIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_HORIZONTAL(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.horizontalIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessMaterialPIT_OVERHANG_VERTICAL(int index, DungeonMaterial material, bool needsInit)
    => material.additionalPitBorderFlatGrid.verticalIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessFACE_WALL_TOP(int index, bool needsInit)
    => _ActiveFP._Facewall.grid.topIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessFACE_WALL_BOTTOM(int index, bool needsInit)
    => _ActiveFP._Facewall.grid.bottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_CENTER(int index, bool needsInit)
    => _ActiveFP._Carpet.centerIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_BOTTOM(int index, bool needsInit)
    => _ActiveFP._Carpet.bottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_LEFT(int index, bool needsInit)
    => _ActiveFP._Carpet.leftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_RIGHT(int index, bool needsInit)
    => _ActiveFP._Carpet.rightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_TOP(int index, bool needsInit)
    => _ActiveFP._Carpet.topIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_BOTTOM_LEFT(int index, bool needsInit)
    => _ActiveFP._Carpet.bottomLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_BOTTOM_RIGHT(int index, bool needsInit)
    => _ActiveFP._Carpet.bottomRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_TOP_LEFT(int index, bool needsInit)
    => _ActiveFP._Carpet.topLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_TOP_RIGHT(int index, bool needsInit)
    => _ActiveFP._Carpet.topRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_INNER_BOTTOM_LEFT(int index, bool needsInit)
    => _ActiveFP._Carpet.bottomLeftNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_INNER_BOTTOM_RIGHT(int index, bool needsInit)
    => _ActiveFP._Carpet.bottomRightNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_INNER_TOP_LEFT(int index, bool needsInit)
    => _ActiveFP._Carpet.topLeftNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_INNER_TOP_RIGHT(int index, bool needsInit)
    => _ActiveFP._Carpet.topRightNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_INNER_LEFT(int index, bool needsInit)
    => _ActiveFP._Carpet.doubleNubsLeft.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_INNER_RIGHT(int index, bool needsInit)
    => _ActiveFP._Carpet.doubleNubsRight.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_INNER_TOP(int index, bool needsInit)
    => _ActiveFP._Carpet.doubleNubsTop.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_INNER_BOTTOM(int index, bool needsInit)
    => _ActiveFP._Carpet.doubleNubsBottom.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_JOINT_TOP_LEFT(int index, bool needsInit)
    => _ActiveFP._Carpet.topLeftWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_JOINT_TOP_RIGHT(int index, bool needsInit)
    => _ActiveFP._Carpet.topRightWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_JOINT_BOTTOM_LEFT(int index, bool needsInit)
    => _ActiveFP._Carpet.bottomLeftWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_JOINT_BOTTOM_RIGHT(int index, bool needsInit)
    => _ActiveFP._Carpet.bottomRightWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_TEE_LEFT(int index, bool needsInit)
    => _ActiveFP._Carpet.borderRightNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_TEE_RIGHT(int index, bool needsInit)
    => _ActiveFP._Carpet.borderLeftNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_TEE_TOP(int index, bool needsInit)
    => _ActiveFP._Carpet.borderBottomNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_TEE_BOTTOM(int index, bool needsInit)
    => _ActiveFP._Carpet.borderTopNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_CAP_LEFT(int index, bool needsInit)
    => _ActiveFP._Carpet.leftCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_CAP_RIGHT(int index, bool needsInit)
    => _ActiveFP._Carpet.rightCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_CAP_TOP(int index, bool needsInit)
    => _ActiveFP._Carpet.topCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_CAP_BOTTOM(int index, bool needsInit)
    => _ActiveFP._Carpet.bottomCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_RIGHT_AND_TOP_LEFT(int index, bool needsInit)
    => _ActiveFP._Carpet.borderRightNubTopIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_RIGHT_AND_BOTTOM_LEFT(int index, bool needsInit)
    => _ActiveFP._Carpet.borderRightNubBottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_LEFT_AND_TOP_RIGHT(int index, bool needsInit)
    => _ActiveFP._Carpet.borderLeftNubTopIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_LEFT_AND_BOTTOM_RIGHT(int index, bool needsInit)
    => _ActiveFP._Carpet.borderLeftNubBottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_TOP_AND_BOTTOM_LEFT(int index, bool needsInit)
    => _ActiveFP._Carpet.borderTopNubLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_TOP_AND_BOTTOM_RIGHT(int index, bool needsInit)
    => _ActiveFP._Carpet.borderTopNubRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_BOTTOM_AND_TOP_LEFT(int index, bool needsInit)
    => _ActiveFP._Carpet.borderBottomNubLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_BOTTOM_AND_TOP_RIGHT(int index, bool needsInit)
    => _ActiveFP._Carpet.borderBottomNubRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_DIAGONAL_BOTTOM_LEFT(int index, bool needsInit)
    => _ActiveFP._Carpet.diagonalNubsTopRightBottomLeft.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_DIAGONAL_TOP_LEFT(int index, bool needsInit)
    => _ActiveFP._Carpet.diagonalNubsTopLeftBottomRight.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_JUNCTION(int index, bool needsInit)
    => _ActiveFP._Carpet.quadNubs.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_ALL_SIDES(int index, bool needsInit)
    => _ActiveFP._Carpet.allSidesIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_HORIZONTAL(int index, bool needsInit)
    => _ActiveFP._Carpet.horizontalIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCARPET_VERTICAL(int index, bool needsInit)
    => _ActiveFP._Carpet.verticalIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessBIG_FLOOR_CENTER(int index, bool needsInit)
    => _ActiveFP._BigFloor.centerIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessBIG_FLOOR_RIGHT(int index, bool needsInit)
    => _ActiveFP._BigFloor.rightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessBIG_FLOOR_LEFT(int index, bool needsInit)
    => _ActiveFP._BigFloor.leftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessBIG_FLOOR_TOP(int index, bool needsInit)
    => _ActiveFP._BigFloor.topIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessBIG_FLOOR_BOTTOM(int index, bool needsInit)
    => _ActiveFP._BigFloor.bottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessBIG_FLOOR_TOP_RIGHT(int index, bool needsInit)
    => _ActiveFP._BigFloor.topRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessBIG_FLOOR_TOP_LEFT(int index, bool needsInit)
    => _ActiveFP._BigFloor.topLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessBIG_FLOOR_BOTTOM_RIGHT(int index, bool needsInit)
    => _ActiveFP._BigFloor.bottomRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessBIG_FLOOR_BOTTOM_LEFT(int index, bool needsInit)
    => _ActiveFP._BigFloor.bottomLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_CENTER(int index, bool needsInit)
    => _ActiveFP._Channel.centerIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_BOTTOM(int index, bool needsInit)
    => _ActiveFP._Channel.bottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_LEFT(int index, bool needsInit)
    => _ActiveFP._Channel.leftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_RIGHT(int index, bool needsInit)
    => _ActiveFP._Channel.rightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_TOP(int index, bool needsInit)
    => _ActiveFP._Channel.topIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_BOTTOM_LEFT(int index, bool needsInit)
    => _ActiveFP._Channel.bottomLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_BOTTOM_RIGHT(int index, bool needsInit)
    => _ActiveFP._Channel.bottomRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_TOP_LEFT(int index, bool needsInit)
    => _ActiveFP._Channel.topLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_TOP_RIGHT(int index, bool needsInit)
    => _ActiveFP._Channel.topRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_INNER_BOTTOM_LEFT(int index, bool needsInit)
    => _ActiveFP._Channel.bottomLeftNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_INNER_BOTTOM_RIGHT(int index, bool needsInit)
    => _ActiveFP._Channel.bottomRightNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_INNER_TOP_LEFT(int index, bool needsInit)
    => _ActiveFP._Channel.topLeftNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_INNER_TOP_RIGHT(int index, bool needsInit)
    => _ActiveFP._Channel.topRightNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_INNER_LEFT(int index, bool needsInit)
    => _ActiveFP._Channel.doubleNubsLeft.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_INNER_RIGHT(int index, bool needsInit)
    => _ActiveFP._Channel.doubleNubsRight.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_INNER_TOP(int index, bool needsInit)
    => _ActiveFP._Channel.doubleNubsTop.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_INNER_BOTTOM(int index, bool needsInit)
    => _ActiveFP._Channel.doubleNubsBottom.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_JOINT_TOP_LEFT(int index, bool needsInit)
    => _ActiveFP._Channel.topLeftWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_JOINT_TOP_RIGHT(int index, bool needsInit)
    => _ActiveFP._Channel.topRightWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_JOINT_BOTTOM_LEFT(int index, bool needsInit)
    => _ActiveFP._Channel.bottomLeftWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_JOINT_BOTTOM_RIGHT(int index, bool needsInit)
    => _ActiveFP._Channel.bottomRightWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_TEE_LEFT(int index, bool needsInit)
    => _ActiveFP._Channel.borderRightNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_TEE_RIGHT(int index, bool needsInit)
    => _ActiveFP._Channel.borderLeftNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_TEE_TOP(int index, bool needsInit)
    => _ActiveFP._Channel.borderBottomNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_TEE_BOTTOM(int index, bool needsInit)
    => _ActiveFP._Channel.borderTopNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_CAP_LEFT(int index, bool needsInit)
    => _ActiveFP._Channel.leftCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_CAP_RIGHT(int index, bool needsInit)
    => _ActiveFP._Channel.rightCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_CAP_TOP(int index, bool needsInit)
    => _ActiveFP._Channel.topCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_CAP_BOTTOM(int index, bool needsInit)
    => _ActiveFP._Channel.bottomCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_RIGHT_AND_TOP_LEFT(int index, bool needsInit)
    => _ActiveFP._Channel.borderRightNubTopIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_RIGHT_AND_BOTTOM_LEFT(int index, bool needsInit)
    => _ActiveFP._Channel.borderRightNubBottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_LEFT_AND_TOP_RIGHT(int index, bool needsInit)
    => _ActiveFP._Channel.borderLeftNubTopIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_LEFT_AND_BOTTOM_RIGHT(int index, bool needsInit)
    => _ActiveFP._Channel.borderLeftNubBottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_TOP_AND_BOTTOM_LEFT(int index, bool needsInit)
    => _ActiveFP._Channel.borderTopNubLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_TOP_AND_BOTTOM_RIGHT(int index, bool needsInit)
    => _ActiveFP._Channel.borderTopNubRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_BOTTOM_AND_TOP_LEFT(int index, bool needsInit)
    => _ActiveFP._Channel.borderBottomNubLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_BOTTOM_AND_TOP_RIGHT(int index, bool needsInit)
    => _ActiveFP._Channel.borderBottomNubRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_DIAGONAL_BOTTOM_LEFT(int index, bool needsInit)
    => _ActiveFP._Channel.diagonalNubsTopRightBottomLeft.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_DIAGONAL_TOP_LEFT(int index, bool needsInit)
    => _ActiveFP._Channel.diagonalNubsTopLeftBottomRight.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_JUNCTION(int index, bool needsInit)
    => _ActiveFP._Channel.quadNubs.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_ALL_SIDES(int index, bool needsInit)
    => _ActiveFP._Channel.allSidesIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_HORIZONTAL(int index, bool needsInit)
    => _ActiveFP._Channel.horizontalIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessCHANNEL_VERTICAL(int index, bool needsInit)
    => _ActiveFP._Channel.verticalIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_CENTER(int index, bool needsInit)
    => _ActiveFP._Decal.centerIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_BOTTOM(int index, bool needsInit)
    => _ActiveFP._Decal.bottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_LEFT(int index, bool needsInit)
    => _ActiveFP._Decal.leftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_RIGHT(int index, bool needsInit)
    => _ActiveFP._Decal.rightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_TOP(int index, bool needsInit)
    => _ActiveFP._Decal.topIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_BOTTOM_LEFT(int index, bool needsInit)
    => _ActiveFP._Decal.bottomLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_BOTTOM_RIGHT(int index, bool needsInit)
    => _ActiveFP._Decal.bottomRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_TOP_LEFT(int index, bool needsInit)
    => _ActiveFP._Decal.topLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_TOP_RIGHT(int index, bool needsInit)
    => _ActiveFP._Decal.topRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_INNER_BOTTOM_LEFT(int index, bool needsInit)
    => _ActiveFP._Decal.bottomLeftNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_INNER_BOTTOM_RIGHT(int index, bool needsInit)
    => _ActiveFP._Decal.bottomRightNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_INNER_TOP_LEFT(int index, bool needsInit)
    => _ActiveFP._Decal.topLeftNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_INNER_TOP_RIGHT(int index, bool needsInit)
    => _ActiveFP._Decal.topRightNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_INNER_LEFT(int index, bool needsInit)
    => _ActiveFP._Decal.doubleNubsLeft.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_INNER_RIGHT(int index, bool needsInit)
    => _ActiveFP._Decal.doubleNubsRight.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_INNER_TOP(int index, bool needsInit)
    => _ActiveFP._Decal.doubleNubsTop.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_INNER_BOTTOM(int index, bool needsInit)
    => _ActiveFP._Decal.doubleNubsBottom.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_JOINT_TOP_LEFT(int index, bool needsInit)
    => _ActiveFP._Decal.topLeftWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_JOINT_TOP_RIGHT(int index, bool needsInit)
    => _ActiveFP._Decal.topRightWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_JOINT_BOTTOM_LEFT(int index, bool needsInit)
    => _ActiveFP._Decal.bottomLeftWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_JOINT_BOTTOM_RIGHT(int index, bool needsInit)
    => _ActiveFP._Decal.bottomRightWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_TEE_LEFT(int index, bool needsInit)
    => _ActiveFP._Decal.borderRightNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_TEE_RIGHT(int index, bool needsInit)
    => _ActiveFP._Decal.borderLeftNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_TEE_TOP(int index, bool needsInit)
    => _ActiveFP._Decal.borderBottomNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_TEE_BOTTOM(int index, bool needsInit)
    => _ActiveFP._Decal.borderTopNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_CAP_LEFT(int index, bool needsInit)
    => _ActiveFP._Decal.leftCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_CAP_RIGHT(int index, bool needsInit)
    => _ActiveFP._Decal.rightCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_CAP_TOP(int index, bool needsInit)
    => _ActiveFP._Decal.topCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_CAP_BOTTOM(int index, bool needsInit)
    => _ActiveFP._Decal.bottomCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_RIGHT_AND_TOP_LEFT(int index, bool needsInit)
    => _ActiveFP._Decal.borderRightNubTopIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_RIGHT_AND_BOTTOM_LEFT(int index, bool needsInit)
    => _ActiveFP._Decal.borderRightNubBottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_LEFT_AND_TOP_RIGHT(int index, bool needsInit)
    => _ActiveFP._Decal.borderLeftNubTopIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_LEFT_AND_BOTTOM_RIGHT(int index, bool needsInit)
    => _ActiveFP._Decal.borderLeftNubBottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_TOP_AND_BOTTOM_LEFT(int index, bool needsInit)
    => _ActiveFP._Decal.borderTopNubLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_TOP_AND_BOTTOM_RIGHT(int index, bool needsInit)
    => _ActiveFP._Decal.borderTopNubRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_BOTTOM_AND_TOP_LEFT(int index, bool needsInit)
    => _ActiveFP._Decal.borderBottomNubLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_BOTTOM_AND_TOP_RIGHT(int index, bool needsInit)
    => _ActiveFP._Decal.borderBottomNubRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_DIAGONAL_BOTTOM_LEFT(int index, bool needsInit)
    => _ActiveFP._Decal.diagonalNubsTopRightBottomLeft.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_DIAGONAL_TOP_LEFT(int index, bool needsInit)
    => _ActiveFP._Decal.diagonalNubsTopLeftBottomRight.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_JUNCTION(int index, bool needsInit)
    => _ActiveFP._Decal.quadNubs.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_ALL_SIDES(int index, bool needsInit)
    => _ActiveFP._Decal.allSidesIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_HORIZONTAL(int index, bool needsInit)
    => _ActiveFP._Decal.horizontalIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessDECAL_VERTICAL(int index, bool needsInit)
    => _ActiveFP._Decal.verticalIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_CENTER(int index, bool needsInit)
    => _ActiveFP._Pattern.centerIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_BOTTOM(int index, bool needsInit)
    => _ActiveFP._Pattern.bottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_LEFT(int index, bool needsInit)
    => _ActiveFP._Pattern.leftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_RIGHT(int index, bool needsInit)
    => _ActiveFP._Pattern.rightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_TOP(int index, bool needsInit)
    => _ActiveFP._Pattern.topIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_BOTTOM_LEFT(int index, bool needsInit)
    => _ActiveFP._Pattern.bottomLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_BOTTOM_RIGHT(int index, bool needsInit)
    => _ActiveFP._Pattern.bottomRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_TOP_LEFT(int index, bool needsInit)
    => _ActiveFP._Pattern.topLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_TOP_RIGHT(int index, bool needsInit)
    => _ActiveFP._Pattern.topRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_INNER_BOTTOM_LEFT(int index, bool needsInit)
    => _ActiveFP._Pattern.bottomLeftNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_INNER_BOTTOM_RIGHT(int index, bool needsInit)
    => _ActiveFP._Pattern.bottomRightNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_INNER_TOP_LEFT(int index, bool needsInit)
    => _ActiveFP._Pattern.topLeftNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_INNER_TOP_RIGHT(int index, bool needsInit)
    => _ActiveFP._Pattern.topRightNubIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_INNER_LEFT(int index, bool needsInit)
    => _ActiveFP._Pattern.doubleNubsLeft.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_INNER_RIGHT(int index, bool needsInit)
    => _ActiveFP._Pattern.doubleNubsRight.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_INNER_TOP(int index, bool needsInit)
    => _ActiveFP._Pattern.doubleNubsTop.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_INNER_BOTTOM(int index, bool needsInit)
    => _ActiveFP._Pattern.doubleNubsBottom.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_JOINT_TOP_LEFT(int index, bool needsInit)
    => _ActiveFP._Pattern.topLeftWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_JOINT_TOP_RIGHT(int index, bool needsInit)
    => _ActiveFP._Pattern.topRightWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_JOINT_BOTTOM_LEFT(int index, bool needsInit)
    => _ActiveFP._Pattern.bottomLeftWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_JOINT_BOTTOM_RIGHT(int index, bool needsInit)
    => _ActiveFP._Pattern.bottomRightWithNub.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_TEE_LEFT(int index, bool needsInit)
    => _ActiveFP._Pattern.borderRightNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_TEE_RIGHT(int index, bool needsInit)
    => _ActiveFP._Pattern.borderLeftNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_TEE_TOP(int index, bool needsInit)
    => _ActiveFP._Pattern.borderBottomNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_TEE_BOTTOM(int index, bool needsInit)
    => _ActiveFP._Pattern.borderTopNubBothIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_CAP_LEFT(int index, bool needsInit)
    => _ActiveFP._Pattern.leftCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_CAP_RIGHT(int index, bool needsInit)
    => _ActiveFP._Pattern.rightCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_CAP_TOP(int index, bool needsInit)
    => _ActiveFP._Pattern.topCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_CAP_BOTTOM(int index, bool needsInit)
    => _ActiveFP._Pattern.bottomCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_RIGHT_AND_TOP_LEFT(int index, bool needsInit)
    => _ActiveFP._Pattern.borderRightNubTopIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_RIGHT_AND_BOTTOM_LEFT(int index, bool needsInit)
    => _ActiveFP._Pattern.borderRightNubBottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_LEFT_AND_TOP_RIGHT(int index, bool needsInit)
    => _ActiveFP._Pattern.borderLeftNubTopIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_LEFT_AND_BOTTOM_RIGHT(int index, bool needsInit)
    => _ActiveFP._Pattern.borderLeftNubBottomIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_TOP_AND_BOTTOM_LEFT(int index, bool needsInit)
    => _ActiveFP._Pattern.borderTopNubLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_TOP_AND_BOTTOM_RIGHT(int index, bool needsInit)
    => _ActiveFP._Pattern.borderTopNubRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_BOTTOM_AND_TOP_LEFT(int index, bool needsInit)
    => _ActiveFP._Pattern.borderBottomNubLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_BOTTOM_AND_TOP_RIGHT(int index, bool needsInit)
    => _ActiveFP._Pattern.borderBottomNubRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_DIAGONAL_BOTTOM_LEFT(int index, bool needsInit)
    => _ActiveFP._Pattern.diagonalNubsTopRightBottomLeft.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_DIAGONAL_TOP_LEFT(int index, bool needsInit)
    => _ActiveFP._Pattern.diagonalNubsTopLeftBottomRight.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_JUNCTION(int index, bool needsInit)
    => _ActiveFP._Pattern.quadNubs.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_ALL_SIDES(int index, bool needsInit)
    => _ActiveFP._Pattern.allSidesIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_HORIZONTAL(int index, bool needsInit)
    => _ActiveFP._Pattern.horizontalIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  private static void ProcessPATTERN_VERTICAL(int index, bool needsInit)
    => _ActiveFP._Pattern.verticalIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);

  // handlers for Add___All() functions that operate on multiple tiles at once

  private static void ProcessMaterialPIT_WALL_HIGH_ALL(int index, DungeonMaterial material, bool needsInit)
  {
    material.pitLayoutGrid.topIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);
    material.pitLayoutGrid.topLeftIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);
    material.pitLayoutGrid.topRightIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);
    material.pitLayoutGrid.topCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);
    material.pitLayoutGrid.leftCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);
    material.pitLayoutGrid.rightCapIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);
    material.pitLayoutGrid.horizontalIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);
    material.pitLayoutGrid.allSidesIndices.AddUnique(index, weight: _ActiveWeight, clearFirst: needsInit);
  }
}

// internal helpers
internal static class FloorPlannerHelpers
{
  internal static void AddUnique<T>(this List<T> list, T item)
  {
    if (!list.Contains(item))
      list.Add(item);
  }

  internal static void AddUnique(this TileIndexList til, int index, float weight = 1.0f, bool clearFirst = false)
  {
    if (til == null)
      return;
    if (clearFirst)
    {
      til.indices.Clear();
      til.indexWeights.Clear();
    }
    if (til.indices.Contains(index))
      return;
    til.indices.Add(index);
    til.indexWeights.Add(weight);
  }

  internal static TileIndexGrid CreateEmptyTileIndexGrid()
  {
    TileIndexGrid tig = ScriptableObject.CreateInstance<TileIndexGrid>();
    tig.topLeftIndices                   = new();
    tig.topIndices                       = new();
    tig.topRightIndices                  = new();
    tig.leftIndices                      = new();
    tig.centerIndices                    = new();
    tig.rightIndices                     = new();
    tig.bottomLeftIndices                = new();
    tig.bottomIndices                    = new();
    tig.bottomRightIndices               = new();
    tig.horizontalIndices                = new();
    tig.verticalIndices                  = new();
    tig.topCapIndices                    = new();
    tig.rightCapIndices                  = new();
    tig.bottomCapIndices                 = new();
    tig.leftCapIndices                   = new();
    tig.allSidesIndices                  = new();
    tig.topLeftNubIndices                = new();
    tig.topRightNubIndices               = new();
    tig.bottomLeftNubIndices             = new();
    tig.bottomRightNubIndices            = new();
    tig.topCenterLeftIndices             = new();
    tig.topCenterIndices                 = new();
    tig.topCenterRightIndices            = new();
    tig.thirdTopRowLeftIndices           = new();
    tig.thirdTopRowCenterIndices         = new();
    tig.thirdTopRowRightIndices          = new();
    tig.internalBottomLeftCenterIndices  = new();
    tig.internalBottomCenterIndices      = new();
    tig.internalBottomRightCenterIndices = new();
    tig.borderTopNubLeftIndices          = new();
    tig.borderTopNubRightIndices         = new();
    tig.borderTopNubBothIndices          = new();
    tig.borderRightNubTopIndices         = new();
    tig.borderRightNubBottomIndices      = new();
    tig.borderRightNubBothIndices        = new();
    tig.borderBottomNubLeftIndices       = new();
    tig.borderBottomNubRightIndices      = new();
    tig.borderBottomNubBothIndices       = new();
    tig.borderLeftNubTopIndices          = new();
    tig.borderLeftNubBottomIndices       = new();
    tig.borderLeftNubBothIndices         = new();
    tig.diagonalNubsTopLeftBottomRight   = new();
    tig.diagonalNubsTopRightBottomLeft   = new();
    tig.doubleNubsTop                    = new();
    tig.doubleNubsRight                  = new();
    tig.doubleNubsBottom                 = new();
    tig.doubleNubsLeft                   = new();
    tig.quadNubs                         = new();
    tig.topRightWithNub                  = new();
    tig.topLeftWithNub                   = new();
    tig.bottomRightWithNub               = new();
    tig.bottomLeftWithNub                = new();
    tig.diagonalBorderNE                 = new();
    tig.diagonalBorderSE                 = new();
    tig.diagonalBorderSW                 = new();
    tig.diagonalBorderNW                 = new();
    tig.diagonalCeilingNE                = new();
    tig.diagonalCeilingSE                = new();
    tig.diagonalCeilingSW                = new();
    tig.diagonalCeilingNW                = new();
    tig.PitInternalSquareGrids           = new();
    tig.PathPitPosts                     = new();
    tig.PathPitPostsBL                   = new();
    tig.PathPitPostsBR                   = new();
    return tig;
  }

  internal static void EnsureValid(this TileIndexGrid tig)
  {
    tig.topLeftIndices.EnsureValid();
    tig.topIndices.EnsureValid();
    tig.topRightIndices.EnsureValid();
    tig.leftIndices.EnsureValid();
    tig.centerIndices.EnsureValid();
    tig.rightIndices.EnsureValid();
    tig.bottomLeftIndices.EnsureValid();
    tig.bottomIndices.EnsureValid();
    tig.bottomRightIndices.EnsureValid();
    tig.horizontalIndices.EnsureValid();
    tig.verticalIndices.EnsureValid();
    tig.topCapIndices.EnsureValid();
    tig.rightCapIndices.EnsureValid();
    tig.bottomCapIndices.EnsureValid();
    tig.leftCapIndices.EnsureValid();
    tig.allSidesIndices.EnsureValid();
    tig.topLeftNubIndices.EnsureValid();
    tig.topRightNubIndices.EnsureValid();
    tig.bottomLeftNubIndices.EnsureValid();
    tig.bottomRightNubIndices.EnsureValid();
    tig.topCenterLeftIndices.EnsureValid();
    tig.topCenterIndices.EnsureValid();
    tig.topCenterRightIndices.EnsureValid();
    tig.thirdTopRowLeftIndices.EnsureValid();
    tig.thirdTopRowCenterIndices.EnsureValid();
    tig.thirdTopRowRightIndices.EnsureValid();
    tig.internalBottomLeftCenterIndices.EnsureValid();
    tig.internalBottomCenterIndices.EnsureValid();
    tig.internalBottomRightCenterIndices.EnsureValid();
    tig.borderTopNubLeftIndices.EnsureValid();
    tig.borderTopNubRightIndices.EnsureValid();
    tig.borderTopNubBothIndices.EnsureValid();
    tig.borderRightNubTopIndices.EnsureValid();
    tig.borderRightNubBottomIndices.EnsureValid();
    tig.borderRightNubBothIndices.EnsureValid();
    tig.borderBottomNubLeftIndices.EnsureValid();
    tig.borderBottomNubRightIndices.EnsureValid();
    tig.borderBottomNubBothIndices.EnsureValid();
    tig.borderLeftNubTopIndices.EnsureValid();
    tig.borderLeftNubBottomIndices.EnsureValid();
    tig.borderLeftNubBothIndices.EnsureValid();
    tig.diagonalNubsTopLeftBottomRight.EnsureValid();
    tig.diagonalNubsTopRightBottomLeft.EnsureValid();
    tig.doubleNubsTop.EnsureValid();
    tig.doubleNubsRight.EnsureValid();
    tig.doubleNubsBottom.EnsureValid();
    tig.doubleNubsLeft.EnsureValid();
    tig.quadNubs.EnsureValid();
    tig.topRightWithNub.EnsureValid();
    tig.topLeftWithNub.EnsureValid();
    tig.bottomRightWithNub.EnsureValid();
    tig.bottomLeftWithNub.EnsureValid();
    tig.diagonalBorderNE.EnsureValid();
    tig.diagonalBorderSE.EnsureValid();
    tig.diagonalBorderSW.EnsureValid();
    tig.diagonalBorderNW.EnsureValid();
    tig.diagonalCeilingNE.EnsureValid();
    tig.diagonalCeilingSE.EnsureValid();
    tig.diagonalCeilingSW.EnsureValid();
    tig.diagonalCeilingNW.EnsureValid();
    tig.PathPitPosts.EnsureValid();
    tig.PathPitPostsBL.EnsureValid();
    tig.PathPitPostsBR.EnsureValid();

    if (tig.PitInternalSquareGrids != null)
      foreach (TileIndexGrid pitTig in tig.PitInternalSquareGrids)
        pitTig.EnsureValid();
  }

  internal static void EnsureValid(this TileIndexList til)
  {
    if (til.indices.Count > 0)
      return;
    til.indices.Add(-1);
    til.indexWeights.Add(1.0f);
  }

  internal static IEnumerable GetIndices(this AOTileIndices aoTileIndices)
  {
    yield return aoTileIndices.AOFloorTileIndex;                       // NOTE: normal floor with no notable neighbors
    yield return aoTileIndices.AOBottomWallBaseTileIndex;              // NOTE: very bottom tile of a wall (i.e., has a floor tile south of it)
    yield return aoTileIndices.AOBottomWallTileRightIndex;             // NOTE: very bottom tile of a wall with another wall to its east
    yield return aoTileIndices.AOBottomWallTileLeftIndex;              // NOTE: very bottom tile of a wall with another wall to its west
    yield return aoTileIndices.AOBottomWallTileBothIndex;              // NOTE: very bottom tile of a wall with another wall to its west and east
    yield return aoTileIndices.AOTopFacewallRightIndex;                // unused???
    yield return aoTileIndices.AOTopFacewallLeftIndex;                 // unused???
    yield return aoTileIndices.AOTopFacewallBothIndex;                 // unused???
    yield return aoTileIndices.AOFloorWallLeft;                        // NOTE: floor with wall on west
    yield return aoTileIndices.AOFloorWallRight;                       // NOTE: floor with wall on east
    yield return aoTileIndices.AOFloorWallBoth;                        // NOTE: floor with walls on west and east
    yield return aoTileIndices.AOFloorPizzaSliceLeft;                  // NOTE: floor with wall on northwest
    yield return aoTileIndices.AOFloorPizzaSliceRight;                 // NOTE: floor with wall on northeast
    yield return aoTileIndices.AOFloorPizzaSliceBoth;                  // NOTE: floor with walls on northwest and northeast
    yield return aoTileIndices.AOFloorPizzaSliceLeftWallRight;         // NOTE: floor with walls on northwest and east
    yield return aoTileIndices.AOFloorPizzaSliceRightWallLeft;         // NOTE: floor with walls on northeast and west
    yield return aoTileIndices.AOFloorWallUpAndLeft;                   // NOTE: floor with walls on north and west
    yield return aoTileIndices.AOFloorWallUpAndRight;                  // NOTE: floor with walls on north and east
    yield return aoTileIndices.AOFloorWallUpAndBoth;                   // NOTE: floor with walls on north, west, and east
    yield return aoTileIndices.AOFloorDiagonalWallNortheast;           //
    yield return aoTileIndices.AOFloorDiagonalWallNortheastLower;      //
    yield return aoTileIndices.AOFloorDiagonalWallNortheastLowerJoint; //
    yield return aoTileIndices.AOFloorDiagonalWallNorthwest;           //
    yield return aoTileIndices.AOFloorDiagonalWallNorthwestLower;      //
    yield return aoTileIndices.AOFloorDiagonalWallNorthwestLowerJoint; //
    yield return aoTileIndices.AOBottomWallDiagonalNortheast;          //
    yield return aoTileIndices.AOBottomWallDiagonalNorthwest;          //
  }

  internal static void SetAllIndices(this AOTileIndices aoTileIndices, int index)
  {
    aoTileIndices.AOFloorTileIndex                       = index;
    aoTileIndices.AOBottomWallBaseTileIndex              = index;
    aoTileIndices.AOBottomWallTileRightIndex             = index;
    aoTileIndices.AOBottomWallTileLeftIndex              = index;
    aoTileIndices.AOBottomWallTileBothIndex              = index;
    aoTileIndices.AOTopFacewallRightIndex                = index;
    aoTileIndices.AOTopFacewallLeftIndex                 = index;
    aoTileIndices.AOTopFacewallBothIndex                 = index;
    aoTileIndices.AOFloorWallLeft                        = index;
    aoTileIndices.AOFloorWallRight                       = index;
    aoTileIndices.AOFloorWallBoth                        = index;
    aoTileIndices.AOFloorPizzaSliceLeft                  = index;
    aoTileIndices.AOFloorPizzaSliceRight                 = index;
    aoTileIndices.AOFloorPizzaSliceBoth                  = index;
    aoTileIndices.AOFloorPizzaSliceLeftWallRight         = index;
    aoTileIndices.AOFloorPizzaSliceRightWallLeft         = index;
    aoTileIndices.AOFloorWallUpAndLeft                   = index;
    aoTileIndices.AOFloorWallUpAndRight                  = index;
    aoTileIndices.AOFloorWallUpAndBoth                   = index;
    aoTileIndices.AOFloorDiagonalWallNortheast           = index;
    aoTileIndices.AOFloorDiagonalWallNortheastLower      = index;
    aoTileIndices.AOFloorDiagonalWallNortheastLowerJoint = index;
    aoTileIndices.AOFloorDiagonalWallNorthwest           = index;
    aoTileIndices.AOFloorDiagonalWallNorthwestLower      = index;
    aoTileIndices.AOFloorDiagonalWallNorthwestLowerJoint = index;
    aoTileIndices.AOBottomWallDiagonalNortheast          = index;
    aoTileIndices.AOBottomWallDiagonalNorthwest          = index;
  }

  internal static TileIndices Clone(this TileIndices original)
  {
    if (original == null)
      return null;
    return new TileIndices() {
      tilesetId                              = original.tilesetId,
      dungeonCollection                      = null, // NOTE: properly cloned later
      dungeonCollectionSupportsDiagonalWalls = original.dungeonCollectionSupportsDiagonalWalls,
      aoTileIndices                          = new AOTileIndices() {
        AOFloorTileIndex                       = original.aoTileIndices.AOFloorTileIndex,
        AOBottomWallBaseTileIndex              = original.aoTileIndices.AOBottomWallBaseTileIndex,
        AOBottomWallTileRightIndex             = original.aoTileIndices.AOBottomWallTileRightIndex,
        AOBottomWallTileLeftIndex              = original.aoTileIndices.AOBottomWallTileLeftIndex,
        AOBottomWallTileBothIndex              = original.aoTileIndices.AOBottomWallTileBothIndex,
        AOTopFacewallRightIndex                = original.aoTileIndices.AOTopFacewallRightIndex,
        AOTopFacewallLeftIndex                 = original.aoTileIndices.AOTopFacewallLeftIndex,
        AOTopFacewallBothIndex                 = original.aoTileIndices.AOTopFacewallBothIndex,
        AOFloorWallLeft                        = original.aoTileIndices.AOFloorWallLeft,
        AOFloorWallRight                       = original.aoTileIndices.AOFloorWallRight,
        AOFloorWallBoth                        = original.aoTileIndices.AOFloorWallBoth,
        AOFloorPizzaSliceLeft                  = original.aoTileIndices.AOFloorPizzaSliceLeft,
        AOFloorPizzaSliceRight                 = original.aoTileIndices.AOFloorPizzaSliceRight,
        AOFloorPizzaSliceBoth                  = original.aoTileIndices.AOFloorPizzaSliceBoth,
        AOFloorPizzaSliceLeftWallRight         = original.aoTileIndices.AOFloorPizzaSliceLeftWallRight,
        AOFloorPizzaSliceRightWallLeft         = original.aoTileIndices.AOFloorPizzaSliceRightWallLeft,
        AOFloorWallUpAndLeft                   = original.aoTileIndices.AOFloorWallUpAndLeft,
        AOFloorWallUpAndRight                  = original.aoTileIndices.AOFloorWallUpAndRight,
        AOFloorWallUpAndBoth                   = original.aoTileIndices.AOFloorWallUpAndBoth,
        AOFloorDiagonalWallNortheast           = original.aoTileIndices.AOFloorDiagonalWallNortheast,
        AOFloorDiagonalWallNortheastLower      = original.aoTileIndices.AOFloorDiagonalWallNortheastLower,
        AOFloorDiagonalWallNortheastLowerJoint = original.aoTileIndices.AOFloorDiagonalWallNortheastLowerJoint,
        AOFloorDiagonalWallNorthwest           = original.aoTileIndices.AOFloorDiagonalWallNorthwest,
        AOFloorDiagonalWallNorthwestLower      = original.aoTileIndices.AOFloorDiagonalWallNorthwestLower,
        AOFloorDiagonalWallNorthwestLowerJoint = original.aoTileIndices.AOFloorDiagonalWallNorthwestLowerJoint,
        AOBottomWallDiagonalNortheast          = original.aoTileIndices.AOBottomWallDiagonalNortheast,
        AOBottomWallDiagonalNorthwest          = original.aoTileIndices.AOBottomWallDiagonalNorthwest,
      },
      placeBorders                           = original.placeBorders,
      placePits                              = original.placePits,
      chestHighWallIndices                   = original.chestHighWallIndices?.Select(tiv => tiv?.Clone())?.ToList(),
      decalIndexGrid                         = original.decalIndexGrid.Clone(),
      patternIndexGrid                       = original.patternIndexGrid.Clone(),
      globalSecondBorderTiles                = original.globalSecondBorderTiles != null ? new List<int>(original.globalSecondBorderTiles) : null,
      edgeDecorationTiles                    = original.edgeDecorationTiles.Clone(),
    };
  }

  private static TileIndexVariant Clone(this TileIndexVariant original)
  {
    if (original == null)
      return null;
    return new TileIndexVariant() {
      index              = original.index,
      likelihood         = original.likelihood,
      overrideLayerIndex = original.overrideLayerIndex,
      overrideIndex      = original.overrideIndex,
    };
  }

  private static TileIndexGrid Clone(this TileIndexGrid original, bool create = false)
  {
    if (original == null)
      return create ? CreateEmptyTileIndexGrid() : null;
    TileIndexGrid tig = ScriptableObject.CreateInstance<TileIndexGrid>();
    tig.roomTypeRestriction               = original.roomTypeRestriction;
    tig.topLeftIndices                    = original.topLeftIndices.Clone();
    tig.topIndices                        = original.topIndices.Clone();
    tig.topRightIndices                   = original.topRightIndices.Clone();
    tig.leftIndices                       = original.leftIndices.Clone();
    tig.centerIndices                     = original.centerIndices.Clone();
    tig.rightIndices                      = original.rightIndices.Clone();
    tig.bottomLeftIndices                 = original.bottomLeftIndices.Clone();
    tig.bottomIndices                     = original.bottomIndices.Clone();
    tig.bottomRightIndices                = original.bottomRightIndices.Clone();
    tig.horizontalIndices                 = original.horizontalIndices.Clone();
    tig.verticalIndices                   = original.verticalIndices.Clone();
    tig.topCapIndices                     = original.topCapIndices.Clone();
    tig.rightCapIndices                   = original.rightCapIndices.Clone();
    tig.bottomCapIndices                  = original.bottomCapIndices.Clone();
    tig.leftCapIndices                    = original.leftCapIndices.Clone();
    tig.allSidesIndices                   = original.allSidesIndices.Clone();
    tig.topLeftNubIndices                 = original.topLeftNubIndices.Clone();
    tig.topRightNubIndices                = original.topRightNubIndices.Clone();
    tig.bottomLeftNubIndices              = original.bottomLeftNubIndices.Clone();
    tig.bottomRightNubIndices             = original.bottomRightNubIndices.Clone();
    tig.extendedSet                       = original.extendedSet;
    tig.topCenterLeftIndices              = original.topCenterLeftIndices.Clone();
    tig.topCenterIndices                  = original.topCenterIndices.Clone();
    tig.topCenterRightIndices             = original.topCenterRightIndices.Clone();
    tig.thirdTopRowLeftIndices            = original.thirdTopRowLeftIndices.Clone();
    tig.thirdTopRowCenterIndices          = original.thirdTopRowCenterIndices.Clone();
    tig.thirdTopRowRightIndices           = original.thirdTopRowRightIndices.Clone();
    tig.internalBottomLeftCenterIndices   = original.internalBottomLeftCenterIndices.Clone();
    tig.internalBottomCenterIndices       = original.internalBottomCenterIndices.Clone();
    tig.internalBottomRightCenterIndices  = original.internalBottomRightCenterIndices.Clone();
    tig.borderTopNubLeftIndices           = original.borderTopNubLeftIndices.Clone();
    tig.borderTopNubRightIndices          = original.borderTopNubRightIndices.Clone();
    tig.borderTopNubBothIndices           = original.borderTopNubBothIndices.Clone();
    tig.borderRightNubTopIndices          = original.borderRightNubTopIndices.Clone();
    tig.borderRightNubBottomIndices       = original.borderRightNubBottomIndices.Clone();
    tig.borderRightNubBothIndices         = original.borderRightNubBothIndices.Clone();
    tig.borderBottomNubLeftIndices        = original.borderBottomNubLeftIndices.Clone();
    tig.borderBottomNubRightIndices       = original.borderBottomNubRightIndices.Clone();
    tig.borderBottomNubBothIndices        = original.borderBottomNubBothIndices.Clone();
    tig.borderLeftNubTopIndices           = original.borderLeftNubTopIndices.Clone();
    tig.borderLeftNubBottomIndices        = original.borderLeftNubBottomIndices.Clone();
    tig.borderLeftNubBothIndices          = original.borderLeftNubBothIndices.Clone();
    tig.diagonalNubsTopLeftBottomRight    = original.diagonalNubsTopLeftBottomRight.Clone();
    tig.diagonalNubsTopRightBottomLeft    = original.diagonalNubsTopRightBottomLeft.Clone();
    tig.doubleNubsTop                     = original.doubleNubsTop.Clone();
    tig.doubleNubsRight                   = original.doubleNubsRight.Clone();
    tig.doubleNubsBottom                  = original.doubleNubsBottom.Clone();
    tig.doubleNubsLeft                    = original.doubleNubsLeft.Clone();
    tig.quadNubs                          = original.quadNubs.Clone();
    tig.topRightWithNub                   = original.topRightWithNub.Clone();
    tig.topLeftWithNub                    = original.topLeftWithNub.Clone();
    tig.bottomRightWithNub                = original.bottomRightWithNub.Clone();
    tig.bottomLeftWithNub                 = original.bottomLeftWithNub.Clone();
    tig.diagonalBorderNE                  = original.diagonalBorderNE.Clone();
    tig.diagonalBorderSE                  = original.diagonalBorderSE.Clone();
    tig.diagonalBorderSW                  = original.diagonalBorderSW.Clone();
    tig.diagonalBorderNW                  = original.diagonalBorderNW.Clone();
    tig.diagonalCeilingNE                 = original.diagonalCeilingNE.Clone();
    tig.diagonalCeilingSE                 = original.diagonalCeilingSE.Clone();
    tig.diagonalCeilingSW                 = original.diagonalCeilingSW.Clone();
    tig.diagonalCeilingNW                 = original.diagonalCeilingNW.Clone();
    tig.CenterCheckerboard                = original.CenterCheckerboard;
    tig.CheckerboardDimension             = original.CheckerboardDimension;
    tig.CenterIndicesAreStrata            = original.CenterIndicesAreStrata;
    tig.PitInternalSquareGrids            = original.PitInternalSquareGrids?.Select(tig => tig?.Clone())?.ToList();
    tig.PitInternalSquareOptions          = original.PitInternalSquareOptions == null ? null : new PitSquarePlacementOptions() {
      PitSquareChance  = original.PitInternalSquareOptions.PitSquareChance,
      CanBeFlushLeft   = original.PitInternalSquareOptions.CanBeFlushLeft,
      CanBeFlushRight  = original.PitInternalSquareOptions.CanBeFlushRight,
      CanBeFlushBottom = original.PitInternalSquareOptions.CanBeFlushBottom,
    };
    tig.PitBorderIsInternal               = original.PitBorderIsInternal;
    tig.PitBorderOverridesFloorTile       = original.PitBorderOverridesFloorTile;
    tig.CeilingBorderUsesDistancedCenters = original.CeilingBorderUsesDistancedCenters;
    tig.UsesRatChunkBorders               = original.UsesRatChunkBorders;
    tig.RatChunkNormalSet                 = original.RatChunkNormalSet.Clone();
    tig.RatChunkBottomSet                 = original.RatChunkBottomSet.Clone();
    tig.PathFacewallStamp                 = original.PathFacewallStamp;
    tig.PathSidewallStamp                 = original.PathSidewallStamp;
    tig.PathPitPosts                      = original.PathPitPosts.Clone();
    tig.PathPitPostsBL                    = original.PathPitPostsBL.Clone();
    tig.PathPitPostsBR                    = original.PathPitPostsBR.Clone();
    tig.PathStubNorth                     = original.PathStubNorth;
    tig.PathStubEast                      = original.PathStubEast;
    tig.PathStubSouth                     = original.PathStubSouth;
    tig.PathStubWest                      = original.PathStubWest;
    return tig;
  }

  private static TileIndexList Clone(this TileIndexList original)
  {
    if (original == null)
      return null;
    return new TileIndexList() {
      indices      = new List<int>(original.indices),
      indexWeights = new List<float>(original.indexWeights),
    };
  }

  internal static DungeonMaterial Clone(this DungeonMaterial original)
  {
    if (original == null)
      return null;
    DungeonMaterial dm = ScriptableObject.CreateInstance<DungeonMaterial>();
    dm.wallShards                        = original.wallShards.Clone();
    dm.bigWallShards                     = original.bigWallShards.Clone();
    dm.bigWallShardDamageThreshold       = original.bigWallShardDamageThreshold;
    dm.fallbackVerticalTileMapEffects    = original.fallbackVerticalTileMapEffects != null
      ? (VFXComplex[])original.fallbackVerticalTileMapEffects.Clone()
      : null;
    dm.fallbackHorizontalTileMapEffects  = original.fallbackHorizontalTileMapEffects != null
      ? (VFXComplex[])original.fallbackHorizontalTileMapEffects.Clone()
      : null;
    dm.pitfallVFXPrefab                  = original.pitfallVFXPrefab;
    dm.UsePitAmbientVFX                  = original.UsePitAmbientVFX;
    dm.AmbientPitVFX                     = original.AmbientPitVFX != null ? new List<GameObject>(original.AmbientPitVFX) : null;
    dm.PitVFXMinCooldown                 = original.PitVFXMinCooldown;
    dm.PitVFXMaxCooldown                 = original.PitVFXMaxCooldown;
    dm.ChanceToSpawnPitVFXOnCooldown     = original.ChanceToSpawnPitVFXOnCooldown;
    dm.UseChannelAmbientVFX              = original.UseChannelAmbientVFX;
    dm.ChannelVFXMinCooldown             = original.ChannelVFXMinCooldown;
    dm.ChannelVFXMaxCooldown             = original.ChannelVFXMaxCooldown;
    dm.AmbientChannelVFX                 = original.AmbientChannelVFX != null ? new List<GameObject>(original.AmbientChannelVFX) : null;
    dm.stampFailChance                   = original.stampFailChance;
    dm.overrideTableTable                = original.overrideTableTable == null ? null : new GenericLootTable(){
      defaultItemDrops   = original.overrideTableTable.defaultItemDrops.Clone(),
      includedLootTables = new List<GenericLootTable>(original.overrideTableTable.includedLootTables),
      tablePrerequisites = original.overrideTableTable.tablePrerequisites.Clone() as DungeonPrerequisite[],
    };
    dm.supportsPits                      = original.supportsPits;
    dm.doPitAO                           = original.doPitAO;
    dm.pitsAreOneDeep                    = original.pitsAreOneDeep;
    dm.supportsDiagonalWalls             = original.supportsDiagonalWalls;
    dm.supportsUpholstery                = original.supportsUpholstery;
    dm.carpetIsMainFloor                 = original.carpetIsMainFloor;
    dm.carpetGrids                       = original.carpetGrids != null
      ? original.carpetGrids.Select(tig => tig.Clone()).ToArray()
      : null;
    dm.supportsChannels                  = original.supportsChannels;
    dm.minChannelPools                   = original.minChannelPools;
    dm.maxChannelPools                   = original.maxChannelPools;
    dm.channelTenacity                   = original.channelTenacity;
    dm.channelGrids                      = original.channelGrids != null
      ? original.channelGrids.Select(tig => tig.Clone()).ToArray()
      : null;
    dm.supportsLavaOrLavalikeSquares     = original.supportsLavaOrLavalikeSquares;
    dm.lavaGrids                         = original.lavaGrids != null
      ? original.lavaGrids.Select(tig => tig.Clone()).ToArray()
      : null;
    dm.supportsIceSquares                = original.supportsIceSquares;
    dm.iceGrids                          = original.iceGrids != null
      ? original.iceGrids.Select(tig => tig.Clone()).ToArray()
      : null;
    dm.roomFloorBorderGrid               = original.roomFloorBorderGrid.Clone(create: true);
    dm.roomCeilingBorderGrid             = original.roomCeilingBorderGrid.Clone(create: true);
    dm.pitLayoutGrid                     = original.pitLayoutGrid.Clone(create: true);
    dm.pitBorderFlatGrid                 = original.pitBorderFlatGrid.Clone(create: true);
    dm.pitBorderRaisedGrid               = original.pitBorderRaisedGrid.Clone(create: true);
    dm.additionalPitBorderFlatGrid       = original.additionalPitBorderFlatGrid.Clone(create: true);
    dm.outerCeilingBorderGrid            = original.outerCeilingBorderGrid.Clone(create: true);
    dm.floorSquareDensity                = original.floorSquareDensity;
    dm.floorSquares                      = original.floorSquares != null
      ? original.floorSquares.Select(tig => tig.Clone()).ToArray()
      : null;
    dm.usesFacewallGrids                 = original.usesFacewallGrids;
    dm.facewallGrids                     = original.facewallGrids != null
      ? original.facewallGrids.Select(figd => figd.Clone()).ToArray()
      : null;
    dm.usesInternalMaterialTransitions   = original.usesInternalMaterialTransitions;
    dm.usesProceduralMaterialTransitions = original.usesProceduralMaterialTransitions;
    dm.internalMaterialTransitions       = original.internalMaterialTransitions != null
      ? original.internalMaterialTransitions.Select(rimt => rimt.Clone()).ToArray()
      : null;
    dm.secretRoomWallShardCollections    = original.secretRoomWallShardCollections != null ? new List<GameObject>(original.secretRoomWallShardCollections) : null;
    dm.overrideStoneFloorType            = original.overrideStoneFloorType;
    dm.overrideFloorType                 = original.overrideFloorType;
    dm.useLighting                       = original.useLighting;
    dm.lightPrefabs                      = original.lightPrefabs.Clone();
    dm.facewallLightStamps               = original.facewallLightStamps != null ? new List<LightStampData>(original.facewallLightStamps) : null;;
    dm.sidewallLightStamps               = original.sidewallLightStamps != null ? new List<LightStampData>(original.sidewallLightStamps) : null;;
    dm.usesDecalLayer                    = original.usesDecalLayer;
    dm.decalIndexGrid                    = original.decalIndexGrid.Clone(create: true);
    dm.decalLayerStyle                   = original.decalLayerStyle;
    dm.decalSize                         = original.decalSize;
    dm.decalSpacing                      = original.decalSpacing;
    dm.usesPatternLayer                  = original.usesPatternLayer;
    dm.patternIndexGrid                  = original.patternIndexGrid.Clone(create: true);
    dm.patternLayerStyle                 = original.patternLayerStyle;
    dm.patternSize                       = original.patternSize;
    dm.patternSpacing                    = original.patternSpacing;
    dm.forceEdgesDiagonal                = original.forceEdgesDiagonal;
    dm.exteriorFacadeBorderGrid          = original.exteriorFacadeBorderGrid.Clone(create: true);
    dm.facadeTopGrid                     = original.facadeTopGrid.Clone(create: true);
    dm.bridgeGrid                        = original.bridgeGrid.Clone(create: true);
    return dm;
  }

  private static WeightedGameObjectCollection Clone(this WeightedGameObjectCollection original)
  {
    if (original == null)
      return null;
    return new WeightedGameObjectCollection() {
      elements = original.elements != null ? new List<WeightedGameObject>(original.elements) : null
    };
  }

  private static FacewallIndexGridDefinition Clone(this FacewallIndexGridDefinition original)
  {
    if (original == null)
      return null;
    return new FacewallIndexGridDefinition() {
      grid                      = original.grid != null ? original.grid.Clone() : null,
      minWidth                  = original.minWidth,
      maxWidth                  = original.maxWidth,
      hasIntermediaries         = original.hasIntermediaries,
      minIntermediaryBuffer     = original.minIntermediaryBuffer,
      maxIntermediaryBuffer     = original.maxIntermediaryBuffer,
      minIntermediaryLength     = original.minIntermediaryLength,
      maxIntermediaryLength     = original.maxIntermediaryLength,
      topsMatchBottoms          = original.topsMatchBottoms,
      middleSectionSequential   = original.middleSectionSequential,
      canExistInCorners         = original.canExistInCorners,
      forceEdgesInCorners       = original.forceEdgesInCorners,
      canAcceptWallDecoration   = original.canAcceptWallDecoration,
      canAcceptFloorDecoration  = original.canAcceptFloorDecoration,
      forcedStampMatchingStyle  = original.forcedStampMatchingStyle,
      canBePlacedInExits        = original.canBePlacedInExits,
      chanceToPlaceIfPossible   = original.chanceToPlaceIfPossible,
      perTileFailureRate        = original.perTileFailureRate,
    };
  }

  private static RoomInternalMaterialTransition Clone(this RoomInternalMaterialTransition original)
  {
    if (original == null)
      return null;
    return new RoomInternalMaterialTransition() {
      transitionGrid = original.transitionGrid.Clone(),
      materialTransition = original.materialTransition,
      proceduralThreshold = original.proceduralThreshold,
    };
  }
}
