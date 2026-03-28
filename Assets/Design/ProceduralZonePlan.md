# Procedural Zone Plan

## Goal

Build a reusable procedural world-generation stack for the `Tiles Prototype` scene that:

- uses a hand-authored `Ground` tilemap as the base
- places points of interest at predefined candidate spots
- scatters natural props randomly with restrictions
- can regenerate on scene start and when the player presses `E`
- can later support building interiors using a related but separate generator

This should be a prototype-friendly system, not a full procgen framework yet.

## High-Level Approach

Split generation into two layers of logic:

1. `Overworld generation`
   - driven by a hand-authored zone tilemap plus marker layers
   - places POIs first
   - then scatters natural props into remaining valid cells

2. `Interior generation`
   - driven by a building type definition
   - assembles rooms/hallways from modular pieces inside a building footprint
   - more structured than overworld scatter

The key idea is:

- overworld = constrained random placement on a mostly open map
- interior = constrained connection of room modules inside a local layout

## Recommended Scene Structure

For the `Tiles Prototype` scene:

- `Grid`
- `Ground` tilemap
  - visible, hand-authored, real floor
- `Props` tilemap
  - optional generated static tile props/stamps
- `Overlay` tilemap
  - optional foreground tiles
- `PoiMarkers` tilemap
  - hidden helper layer
- `NatureMarkers` tilemap
  - hidden helper layer
- `GeneratedObjects`
  - empty parent object for spawned prefabs

Only `Ground` must exist at first.

## Marker Workflow

Use hidden helper tilemaps to visually define where generation is allowed.

### `PoiMarkers`

Paint candidate anchors for special things like:

- house
- cave entrance
- shrine
- ruin

The generator reads these marker cells and randomly selects a subset.

### `NatureMarkers`

Paint regions where random natural props are allowed, such as:

- trees
- rocks
- bushes

If needed later, you can split this into separate marker maps:

- `TreeMarkers`
- `RockMarkers`
- `FoliageMarkers`

But one map is enough for the first pass.

## Generation Order

The overworld generator should run in this order:

1. Read tilemap bounds from `Ground`
2. Build or refresh a logical terrain grid
3. Generate water into the terrain grid
4. Render terrain tiles to the tilemaps
5. Clear previous generated objects
6. Read POI candidate cells from `PoiMarkers`
7. Randomly choose a subset of POIs to place
8. Mark occupied cells and exclusion radii around placed POIs
9. Read nature candidate cells from `NatureMarkers`
10. Filter out cells blocked by:
   - POI footprint
   - POI exclusion radius
   - water
   - shoreline buffer, if required
   - map edge rule
   - occupied cells from earlier placements
11. Place natural props by count and restriction rules

This gives strong control for special content and enough randomness for the rest.

## Water Generation

Water should be treated as terrain generation, not prefab placement.

Important rule:

- water tiles are not prefabs
- they are selected and painted onto the `Ground` tilemap based on feature-specific rules

The current tileset is best modeled as three separate feature families:

- `Coast / large water`
- `Thin river`
- `Wide river`

These should be generated and rendered separately, not as one universal water blob system.

### Why Water Comes First

Water strongly shapes the map.

It should exist before:

- POI placement
- tree/rock scatter
- exclusion-zone calculation

That way POIs and natural props can avoid water naturally.

### Recommended Water Features

For the first pass, support these water shapes:

- coastline / large body of water
- one thin river
- one wide river

Not all features need to appear every run.

Important tileset constraints:

- thin and wide rivers do **not** connect visually
- thin rivers should stay simple and non-branching
- wide rivers can branch because the tileset supports `T` and `4-way` intersections
- the thin-river `pond end` tile is a terminal/source tile for that path family
- the wide-river `rounded end` tile is a terminal tile for that path family

### Suggested Water Pipeline

1. Start from an all-land terrain grid
2. Apply one or more feature generators:
   - coastline generator
   - thin-river generator
   - wide-river generator
3. Mark generated feature cells in the terrain grid
4. Render each feature using its own tile family and connection rules

### Tile Data Model

Do not define water pieces as prefabs.

Instead, define one tile-definition asset that groups the canonical tiles for each feature family.

Suggested asset:

- `WaterTileSetDefinition`

Suggested fields:

- `TileBase landTile`

Coast / large water:

- `TileBase coastFullWaterTile`
- `TileBase coastSideTile`
- `TileBase coastOuterCurveTile`
- `TileBase coastInnerCurveTile`

Thin river:

- `TileBase thinRiverStraightTile`
- `TileBase thinRiverBendTile`
- `TileBase thinRiverPondEndTile`

Wide river:

- `TileBase wideRiverStraightTile`
- `TileBase wideRiverBendTile`
- `TileBase wideRiverTIntersectionTile`
- `TileBase wideRiverFourWayIntersectionTile`
- `TileBase wideRiverRoundedEndTile`

The renderer rotates these canonical tiles as needed.

### Logical Scripts

Suggested scripts/helpers for water:

- `ZoneWaterGenerator`
- `TerrainTypeGrid`
- `TerrainType`
- `WaterGenerationSettings`
- `WaterTileSetDefinition`

#### `TerrainType`

Enum for logical terrain / water features:

- `Land`
- `CoastWater`
- `ThinRiver`
- `WideRiver`

#### `TerrainTypeGrid`

Internal grid storing terrain state per tile cell.

Responsibilities:

- read/write terrain types
- expose bounds and neighbor queries

#### `WaterGenerationSettings`

ScriptableObject describing what water features may appear in a zone.

Suggested fields:

- `bool allowCoastline`
- `int coastlineChancePercent`
- `int coastlineMinDepth`
- `int coastlineMaxDepth`
- `bool allowThinRiver`
- `int thinRiverChancePercent`
- `Vector2Int thinRiverLengthRange`
- `int thinRiverMinTurns`
- `int thinRiverMaxTurns`
- `bool allowWideRiver`
- `int wideRiverChancePercent`
- `Vector2Int wideRiverLengthRange`
- `int wideRiverMinTurns`
- `int wideRiverMaxTurns`
- `int interiorSourceMarginTiles`
- `int maxPlacementRetries`

#### `ZoneWaterGenerator`

Owns the first-pass feature generation and rendering for water in `Tiles Prototype`.

Responsibilities:

- generate coast / thin-river / wide-river features
- clear/repaint terrain tiles
- choose coast tiles based on neighboring coast water
- choose thin-river tiles based on thin-river neighbors
- choose wide-river tiles based on wide-river neighbors

### Water Rules

#### Thin-river rules

- at most one thin river in the first pass
- thin river is a simple non-branching path
- it uses only straight, bend, and pond-end tiles
- it should start from an interior source and eventually reach a map edge

#### Wide-river rules

- at most one wide river in the first pass
- wide river may branch because `T` and `4-way` tiles exist
- it uses straight, bend, T, 4-way, and rounded-end tiles
- it may start from an interior terminus and eventually reach a map edge

#### Coastline rules

- coastline enters from one map edge
- coastline depth varies along that edge
- coastline should create a readable landmass, not isolated water noise
- coastline rendering uses side, outer-curve, inner-curve, and full-water tiles

### Manual Authoring For Water

You will manually:

- identify the useful coast, thin-river, and wide-river tiles in the tileset
- create the `WaterTileSetDefinition` asset
- assign each canonical tile into that definition
- tune `WaterGenerationSettings` values

No new sprites need to be created.

### Interaction With Later Systems

Once water generation exists:

- POIs should avoid water
- trees/rocks should avoid water
- some POIs may later be allowed near shoreline only
- some scatter types may later prefer shoreline adjacency

This makes water the foundation for later exterior rules.

## Script/Data Plan

### `ZoneGenerator`

Main MonoBehaviour for the scene.

Responsibilities:

- references the tilemaps
- owns the seed and regenerate flow
- clears previous generated objects
- runs POI placement
- runs natural scatter placement

Suggested fields:

- `Tilemap groundTilemap`
- `Tilemap poiMarkerTilemap`
- `Tilemap natureMarkerTilemap`
- `Transform generatedObjectsRoot`
- `bool generateOnStart`
- `bool regenerateOnE`
- `int seed`
- `bool randomizeSeedEachRun`
- `PointOfInterestTable poiTable`
- `ScatterTable scatterTable`

### `PointOfInterestDefinition`

ScriptableObject describing one POI option.

Responsibilities:

- identifies a POI category and prefab
- defines footprint and spawn constraints

Suggested fields:

- `string poiId`
- `string displayName`
- `GameObject prefab`
- `int weight`
- `Vector2Int footprintSize`
- `int exclusionRadiusTiles`
- `TileBase markerTile`

Optional later:

- `BuildingInteriorDefinition interiorDefinition`
- `Vector2Int doorwayOffset`

### `PointOfInterestTable`

ScriptableObject holding a list of POI definitions.

Responsibilities:

- groups all POI definitions used by the zone generator

Suggested fields:

- `PointOfInterestDefinition[] entries`

### `ScatterDefinition`

ScriptableObject describing one natural-scatter rule.

Responsibilities:

- defines what prefab to place
- how many to place
- where it is allowed
- how far it must stay from POIs and from itself

Suggested fields:

- `string scatterId`
- `GameObject prefab`
- `int minCount`
- `int maxCount`
- `int weight`
- `int minDistanceFromPoiTiles`
- `int minDistanceFromSameTypeTiles`
- `int minDistanceFromMapEdgeTiles`
- `TileBase markerTile`

### `ScatterTable`

ScriptableObject holding all scatter definitions.

Suggested fields:

- `ScatterDefinition[] entries`

### `GeneratedFootprintOccupancy`

Utility class or internal helper used by `ZoneGenerator`.

Responsibilities:

- track blocked/occupied cells
- reserve footprints
- test radius-based exclusion

This does not need to be a MonoBehaviour.

## Regeneration Input

`ZoneGenerator` should support:

- generate on scene start
- regenerate on `E`

Important note:

- if `E` is already used by player interaction in another scene, keep this scoped to `Tiles Prototype` only
- for the tile prototype, it is fine to let `ZoneGenerator` handle `E` directly

## Prefab Placement Rules

For the first pass, place POIs and natural props as prefabs, not tile stamps.

This is easier to reason about and lets you iterate visually.

Placement rule:

- one cell = one anchor point
- prefab root should be positioned at that anchor cell center

If a prefab occupies multiple tiles, its footprint still uses a single anchor plus a defined `footprintSize`.

## What You Will Add Manually

### In the scene

You will manually:

- paint the `Ground` tilemap
- create and paint `PoiMarkers`
- create and paint `NatureMarkers`
- add a `GeneratedObjects` empty object
- add `ZoneGenerator` to a scene object
- assign tilemap references in the inspector

### For POIs

You will manually:

- create POI prefabs like houses, caves, shrines, ruins
- make sure each prefab has a sensible root pivot/anchor
- create `PointOfInterestDefinition` assets
- assign marker tile, footprint, exclusion radius, and prefab

### For natural props

You will manually:

- create prefabs for trees, rocks, bushes, etc.
- create `ScatterDefinition` assets
- assign marker tile, count ranges, spacing, and prefab

## Very Brief Prefab Setup Notes

For both POIs and natural props:

- root transform should sit at the tile anchor you want to place on
- put sprites under that root
- add collider/interactable scripts only if needed
- use `VerticalSpriteSorter` when the object should sort by Y
- keep decorative prefabs separate from gameplay-interactable prefabs if that becomes useful

For a beginner-friendly first pass:

- natural prop prefabs can be single-sprite or small multi-sprite prefabs
- POIs can be one prefab each

## Recommended Folder Structure

- `Assets/Prefabs/Procgen/Poi`
- `Assets/Prefabs/Procgen/Nature`
- `Assets/Data/Procgen/Poi`
- `Assets/Data/Procgen/Scatter`
- `Assets/Scripts/Generation`

## Building Interiors

### Goal

Interiors should feel more structured than the overworld.

Examples:

- small house
- tavern
- dungeon room cluster
- cave interior

These should not use the same "sprinkle objects onto open ground" logic as trees and rocks.

### Recommended Mental Model

Treat interiors as:

- a local grid
- a building type definition
- a set of modular room pieces and connectors

The generator picks a building type, then assembles a valid interior layout inside its local bounds.

### Best Beginner-Friendly Interior System

Do not start with arbitrary room prefabs connecting in every possible direction.

Instead, use:

- `BuildingTypeDefinition`
- `RoomModuleDefinition`
- a simple connection grammar

Each building type defines:

- theme/aesthetic
- allowed room module list
- layout rules
- min/max room count
- whether hallways are required

Each room module defines:

- size in tiles
- doorway positions
- category
- visual prefab or tile stamp

This means the generator can:

1. pick a building type
2. place a start room
3. expand by attaching valid modules to open doorways
4. stop when room count is satisfied
5. fill dead ends or decorate

### Why This Is Better Than Freeform Placement

Overworld objects mostly should not touch.

Interior rooms must connect deliberately.

So interior generation should be based on:

- connectors
- doorway compatibility
- room categories

not on "find any valid random empty spot."

### Suggested First Interior Scope

Start with only one building type:

- `House`

Rules:

- one entrance room
- one main room
- optional bedroom or storage room
- no branching hallways required

Then add a second type later:

- `Dungeon`

Rules:

- start room
- 3 to 6 connected rooms
- hallways allowed
- dead ends acceptable

### Interior Script/Data Plan

Suggested scripts/assets:

- `BuildingTypeDefinition`
- `RoomModuleDefinition`
- `InteriorGenerator`
- `DoorSocket` helper data or doorway structs

`BuildingTypeDefinition` fields:

- `string buildingTypeId`
- `RoomModuleDefinition[] allowedModules`
- `int minRooms`
- `int maxRooms`
- `bool allowHallways`
- `TilePalette` or aesthetic reference if needed later

`RoomModuleDefinition` fields:

- `string moduleId`
- `Vector2Int size`
- `RoomCategory category`
- `GameObject prefab` or tile stamp reference
- `DoorwayDefinition[] doorways`

### Manual Authoring For Interiors

You will manually:

- create room module prefabs or tile-stamp assets
- define doorway locations for each module
- create building type assets listing allowed modules

For a first pass, keep module count very small:

- 3 to 5 modules for a house
- 5 to 8 modules for a dungeon

## Recommended Implementation Order

1. Build `ZoneGenerator` for the overworld scene
2. Build terrain/water generation
3. Add POI marker support
4. Add natural scatter support
5. Regenerate on `E`
6. Build a small library of POI and nature prefabs
7. Add one building type definition
8. Build a minimal `InteriorGenerator`

## First Deliverable

The first complete milestone should be:

- hand-painted `Ground`
- terrain/water generation rules in place
- `PoiMarkers` and `NatureMarkers`
- generator runs on start
- `E` regenerates
- 2 to 3 POI types
- trees and rocks placed with POI exclusion rules

That is enough to prove the overall system before building interiors.
