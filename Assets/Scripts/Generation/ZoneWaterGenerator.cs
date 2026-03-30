using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[DisallowMultipleComponent]
public class ZoneWaterGenerator : MonoBehaviour
{
    const int ThinRiverMinTilesBetweenTurns = 2;
    const int ThinRiverMinStraightRun = 3;
    const int WideRiverMinStraightRun = 5;
    const int ThinRiverIdealStraightRun = 8;
    const int WideRiverIdealStraightRun = 12;
    const int ThinRiverAttemptsPerRequestedRiver = 10;
    const int LakePlacementAttemptBudget = 24;
    const int RiverFedLakeAttemptBudget = 12;
    const int RiverBuildAttemptBudget = 24;
    const int MainWideRiverAttemptBudgetPerRequestedRiver = 48;
    const int WideRiverBranchAttemptBudget = 24;
    const int GuaranteedWideRiverAttemptBudget = 16;
    const int GuaranteedWideRiverFallbackAttemptBudget = 24;
    const int RiverSourceAttemptBudget = 24;
    const int MinimumDrainageRiverLength = 8;

    enum EdgeSide
    {
        Bottom,
        Right,
        Top,
        Left,
    }

    public Tilemap groundTilemap;
    public WaterGenerationSettings waterSettings;
    public WaterTileSetDefinition waterTileSet;
    [Header("Ground Bounds")]
    public bool useProceduralBounds = true;
    public Vector3Int proceduralGridOrigin = Vector3Int.zero;
    public Vector2Int proceduralGridSize = new Vector2Int(48, 36);
    public bool keepSingleTilePreviewInEditor = true;
    public bool generateOnStart = true;
    public bool regenerateOnE = true;
    public bool randomizeSeedEachGeneration = true;
    public int seed = 1;

    readonly HashSet<Vector3Int> debugRiverOriginCells = new HashSet<Vector3Int>();
    readonly List<Vector3Int> riverOriginCells = new List<Vector3Int>();
    int currentGenerationSeed;

    void Start()
    {
        if (generateOnStart)
        {
            Generate();
        }
    }

    void Update()
    {
        if (regenerateOnE && IsRegeneratePressed())
        {
            Generate();
        }
    }

    void OnValidate()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            EnsureEditorGroundPlaceholder();
        }
#endif
    }

    [ContextMenu("Generate Water")]
    public void Generate()
    {
        if (groundTilemap == null || waterSettings == null || waterTileSet == null)
        {
            Debug.LogWarning("ZoneWaterGenerator is missing required references.");
            return;
        }

        BoundsInt bounds = GetGenerationBounds();
        if (bounds.size.x <= 0 || bounds.size.y <= 0)
        {
            Debug.LogWarning("ZoneWaterGenerator could not resolve valid ground bounds.");
            return;
        }

        int generationSeed = randomizeSeedEachGeneration ? Random.Range(int.MinValue, int.MaxValue) : seed;
        currentGenerationSeed = generationSeed;
        Random.State previousState = Random.state;
        Random.InitState(generationSeed);
        debugRiverOriginCells.Clear();
        riverOriginCells.Clear();

        var terrainGrid = new TerrainTypeGrid(bounds.min, bounds.size.x, bounds.size.y, TerrainType.Land);
        groundTilemap.ClearAllTiles();
        GenerateTopography(terrainGrid, waterSettings);
        RenderTerrain(terrainGrid);

        Random.state = previousState;
    }

    [ContextMenu("Reset Ground To 1x1 Placeholder")]
    void ResetGroundToSingleTilePlaceholder()
    {
        EnsureEditorGroundPlaceholder(force: true);
    }

    BoundsInt GetGenerationBounds()
    {
        if (useProceduralBounds)
        {
            int width = Mathf.Max(1, proceduralGridSize.x);
            int height = Mathf.Max(1, proceduralGridSize.y);
            return new BoundsInt(proceduralGridOrigin, new Vector3Int(width, height, 1));
        }

        groundTilemap.CompressBounds();
        return groundTilemap.cellBounds;
    }

    void EnsureEditorGroundPlaceholder(bool force = false)
    {
        if (groundTilemap == null || !useProceduralBounds)
        {
            return;
        }

        if (!force && !keepSingleTilePreviewInEditor)
        {
            return;
        }

        Vector3Int placeholderCell = proceduralGridOrigin;
        if (groundTilemap.GetTile(placeholderCell) == waterTileSet?.landTile
            && groundTilemap.cellBounds.size.x == 1
            && groundTilemap.cellBounds.size.y == 1)
        {
            return;
        }

        groundTilemap.ClearAllTiles();
        if (waterTileSet != null && waterTileSet.landTile != null)
        {
            groundTilemap.SetTile(placeholderCell, waterTileSet.landTile);
            groundTilemap.SetTransformMatrix(placeholderCell, Matrix4x4.identity);
        }

        groundTilemap.CompressBounds();
    }

    void PaintThinRiverLine(TerrainTypeGrid terrainGrid, Vector3Int start, Vector3Int end)
    {
        Vector3Int current = start;
        Vector3Int step = new Vector3Int(
            Mathf.Clamp(end.x - start.x, -1, 1),
            Mathf.Clamp(end.y - start.y, -1, 1),
            0);

        while (true)
        {
            terrainGrid.Set(current, TerrainType.ThinRiver);
            if (current == end)
            {
                break;
            }

            current += step;
        }
    }

    void GenerateTopography(TerrainTypeGrid terrainGrid, WaterGenerationSettings settings)
    {
        float[,] heights = BuildTopographyHeightMap(terrainGrid, settings);
        ClassifyTopography(terrainGrid, settings, heights);
        NormalizeTopographyWaterMask(terrainGrid);
        GenerateDrainageWideRivers(terrainGrid, settings, heights);
    }

    float[,] BuildTopographyHeightMap(TerrainTypeGrid terrainGrid, WaterGenerationSettings settings)
    {
        var heights = new float[terrainGrid.Width, terrainGrid.Height];
        float baseOffsetX = Random.Range(-10000f, 10000f);
        float baseOffsetY = Random.Range(-10000f, 10000f);
        float detailOffsetX = Random.Range(-10000f, 10000f);
        float detailOffsetY = Random.Range(-10000f, 10000f);

        for (int y = 0; y < terrainGrid.Height; y++)
        {
            for (int x = 0; x < terrainGrid.Width; x++)
            {
                float worldX = terrainGrid.Origin.x + x;
                float worldY = terrainGrid.Origin.y + y;
                float baseNoise = Mathf.PerlinNoise(
                    baseOffsetX + (worldX * settings.baseNoiseScale),
                    baseOffsetY + (worldY * settings.baseNoiseScale));
                float detailNoise = Mathf.PerlinNoise(
                    detailOffsetX + (worldX * settings.detailNoiseScale),
                    detailOffsetY + (worldY * settings.detailNoiseScale));

                float elevation = Mathf.Lerp(baseNoise, detailNoise, settings.detailNoiseStrength);
                elevation = Mathf.Lerp(elevation, GetCoastGradientValue(terrainGrid, x, y, settings.coastSide), settings.coastFalloffStrength);
                heights[x, y] = Mathf.Clamp01(elevation);
            }
        }

        for (int pass = 0; pass < settings.blurPasses; pass++)
        {
            heights = BlurHeightMap(terrainGrid, heights);
        }

        return heights;
    }

    float[,] BlurHeightMap(TerrainTypeGrid terrainGrid, float[,] source)
    {
        var blurred = new float[terrainGrid.Width, terrainGrid.Height];
        for (int y = 0; y < terrainGrid.Height; y++)
        {
            for (int x = 0; x < terrainGrid.Width; x++)
            {
                float total = 0f;
                int count = 0;
                for (int offsetY = -1; offsetY <= 1; offsetY++)
                {
                    for (int offsetX = -1; offsetX <= 1; offsetX++)
                    {
                        int sampleX = Mathf.Clamp(x + offsetX, 0, terrainGrid.Width - 1);
                        int sampleY = Mathf.Clamp(y + offsetY, 0, terrainGrid.Height - 1);
                        total += source[sampleX, sampleY];
                        count++;
                    }
                }

                blurred[x, y] = total / count;
            }
        }

        return blurred;
    }

    void ClassifyTopography(TerrainTypeGrid terrainGrid, WaterGenerationSettings settings, float[,] heights)
    {
        for (int y = 0; y < terrainGrid.Height; y++)
        {
            for (int x = 0; x < terrainGrid.Width; x++)
            {
                float value = heights[x, y];
                TerrainType terrainType = TerrainType.Land;
                if (value <= settings.deepWaterThreshold)
                {
                    terrainType = TerrainType.DeepWater;
                }
                else if (value <= settings.shallowWaterThreshold)
                {
                    terrainType = TerrainType.CoastWater;
                }
                else if (value <= settings.lowlandThreshold)
                {
                    terrainType = TerrainType.Lowland;
                }

                terrainGrid.Set(new Vector3Int(terrainGrid.Origin.x + x, terrainGrid.Origin.y + y, 0), terrainType);
            }
        }
    }

    float GetCoastGradientValue(TerrainTypeGrid terrainGrid, int localX, int localY, TopographyCoastSide coastSide)
    {
        float normalizedX = terrainGrid.Width <= 1 ? 0f : localX / (float)(terrainGrid.Width - 1);
        float normalizedY = terrainGrid.Height <= 1 ? 0f : localY / (float)(terrainGrid.Height - 1);
        switch (coastSide)
        {
            case TopographyCoastSide.Bottom:
                return normalizedY;
            case TopographyCoastSide.Right:
                return 1f - normalizedX;
            case TopographyCoastSide.Top:
                return 1f - normalizedY;
            default:
                return normalizedX;
        }
    }

    void GenerateDrainageWideRivers(TerrainTypeGrid terrainGrid, WaterGenerationSettings settings, float[,] heights)
    {
        int width = terrainGrid.Width;
        int height = terrainGrid.Height;
        var receivers = new Vector2Int?[width, height];
        var accumulation = new int[width, height];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector3Int cell = new Vector3Int(terrainGrid.Origin.x + x, terrainGrid.Origin.y + y, 0);
                TerrainType terrain = terrainGrid.Get(cell);
                if (IsWaterTerrain(terrain))
                {
                    continue;
                }

                receivers[x, y] = GetDrainageReceiver(terrainGrid, settings, heights, x, y);
            }
        }

        for (int startY = 0; startY < height; startY++)
        {
            for (int startX = 0; startX < width; startX++)
            {
                Vector3Int startCell = new Vector3Int(terrainGrid.Origin.x + startX, terrainGrid.Origin.y + startY, 0);
                if (IsWaterTerrain(terrainGrid.Get(startCell)))
                {
                    continue;
                }

                var visited = new HashSet<Vector2Int>();
                Vector2Int current = new Vector2Int(startX, startY);
                while (true)
                {
                    if (!visited.Add(current))
                    {
                        break;
                    }

                    accumulation[current.x, current.y]++;
                    Vector2Int? next = receivers[current.x, current.y];
                    if (!next.HasValue)
                    {
                        break;
                    }

                    current = next.Value;
                }
            }
        }

        int flowThreshold = Mathf.Max(1, settings.riverFlowThreshold);
        var riverCandidate = new bool[width, height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector3Int cell = new Vector3Int(terrainGrid.Origin.x + x, terrainGrid.Origin.y + y, 0);
                TerrainType terrain = terrainGrid.Get(cell);
                riverCandidate[x, y] = !IsWaterTerrain(terrain)
                    && accumulation[x, y] >= flowThreshold
                    && HasWaterTerminationPath(terrainGrid, receivers, x, y);
            }
        }

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (!riverCandidate[x, y] || HasUpstreamRiverCandidate(receivers, riverCandidate, x, y))
                {
                    continue;
                }

                FollowDrainageRiverPath(terrainGrid, receivers, riverCandidate, x, y);
            }
        }

        PruneUnsupportedWideRiverStubs(terrainGrid);
    }

    void FollowDrainageRiverPath(
        TerrainTypeGrid terrainGrid,
        Vector2Int?[,] receivers,
        bool[,] riverCandidate,
        int startX,
        int startY)
    {
        var visited = new HashSet<Vector2Int>();
        var path = new List<Vector3Int>();
        Vector2Int current = new Vector2Int(startX, startY);
        while (true)
        {
            if (!visited.Add(current))
            {
                break;
            }

            Vector3Int currentCell = new Vector3Int(terrainGrid.Origin.x + current.x, terrainGrid.Origin.y + current.y, 0);
            path.Add(currentCell);

            Vector2Int? next = receivers[current.x, current.y];
            if (!next.HasValue)
            {
                break;
            }

            Vector3Int nextCell = new Vector3Int(terrainGrid.Origin.x + next.Value.x, terrainGrid.Origin.y + next.Value.y, 0);
            if (IsWaterTerrain(terrainGrid.Get(nextCell)))
            {
                break;
            }

            if (!riverCandidate[next.Value.x, next.Value.y])
            {
                break;
            }

            current = next.Value;
        }

        if (path.Count < MinimumDrainageRiverLength)
        {
            return;
        }

        foreach (Vector3Int cell in path)
        {
            if (!IsWaterTerrain(terrainGrid.Get(cell)))
            {
                terrainGrid.Set(cell, TerrainType.WideRiver);
            }
        }
    }

    bool HasUpstreamRiverCandidate(Vector2Int?[,] receivers, bool[,] riverCandidate, int localX, int localY)
    {
        int width = riverCandidate.GetLength(0);
        int height = riverCandidate.GetLength(1);
        Vector2Int[] directions =
        {
            new Vector2Int(0, 1),
            new Vector2Int(1, 0),
            new Vector2Int(0, -1),
            new Vector2Int(-1, 0),
        };

        Vector2Int target = new Vector2Int(localX, localY);
        foreach (Vector2Int direction in directions)
        {
            int nx = localX + direction.x;
            int ny = localY + direction.y;
            if (nx < 0 || ny < 0 || nx >= width || ny >= height || !riverCandidate[nx, ny])
            {
                continue;
            }

            Vector2Int? receiver = receivers[nx, ny];
            if (receiver.HasValue && receiver.Value == target)
            {
                return true;
            }
        }

        return false;
    }

    int GetNearestWaterDistance(TerrainTypeGrid terrainGrid, Vector3Int startCell, int maxDistance)
    {
        for (int distance = 1; distance <= maxDistance; distance++)
        {
            for (int offsetY = -distance; offsetY <= distance; offsetY++)
            {
                int remaining = distance - Mathf.Abs(offsetY);
                Vector3Int left = startCell + new Vector3Int(-remaining, offsetY, 0);
                if (terrainGrid.Contains(left) && IsWaterTerrain(terrainGrid.Get(left)))
                {
                    return distance;
                }

                if (remaining == 0)
                {
                    continue;
                }

                Vector3Int right = startCell + new Vector3Int(remaining, offsetY, 0);
                if (terrainGrid.Contains(right) && IsWaterTerrain(terrainGrid.Get(right)))
                {
                    return distance;
                }
            }
        }

        return maxDistance + 1;
    }

    void PruneUnsupportedWideRiverStubs(TerrainTypeGrid terrainGrid)
    {
        bool changed;
        do
        {
            changed = false;
            var cellsToTrim = new List<Vector3Int>();
            for (int y = terrainGrid.Origin.y; y < terrainGrid.Origin.y + terrainGrid.Height; y++)
            {
                for (int x = terrainGrid.Origin.x; x < terrainGrid.Origin.x + terrainGrid.Width; x++)
                {
                    Vector3Int cell = new Vector3Int(x, y, 0);
                    if (terrainGrid.Get(cell) != TerrainType.WideRiver)
                    {
                        continue;
                    }

                    int riverNeighborCount = CountWideRiverNeighbors(terrainGrid, cell);
                    if (riverNeighborCount != 0)
                    {
                        continue;
                    }

                    cellsToTrim.Add(cell);
                }
            }

            foreach (Vector3Int cell in cellsToTrim)
            {
                if (terrainGrid.Get(cell) == TerrainType.WideRiver)
                {
                    terrainGrid.Set(cell, TerrainType.Lowland);
                    changed = true;
                }
            }
        }
        while (changed);
    }

    int CountWideRiverNeighbors(TerrainTypeGrid terrainGrid, Vector3Int cell)
    {
        int riverNeighborCount = 0;
        if (terrainGrid.Get(cell + Vector3Int.up) == TerrainType.WideRiver) riverNeighborCount++;
        if (terrainGrid.Get(cell + Vector3Int.right) == TerrainType.WideRiver) riverNeighborCount++;
        if (terrainGrid.Get(cell + Vector3Int.down) == TerrainType.WideRiver) riverNeighborCount++;
        if (terrainGrid.Get(cell + Vector3Int.left) == TerrainType.WideRiver) riverNeighborCount++;
        return riverNeighborCount;
    }

    void NormalizeTopographyWaterMask(TerrainTypeGrid terrainGrid)
    {
        bool changed;
        do
        {
            changed = false;
            var cellsToDry = new List<Vector3Int>();
            for (int y = terrainGrid.Origin.y; y < terrainGrid.Origin.y + terrainGrid.Height; y++)
            {
                for (int x = terrainGrid.Origin.x; x < terrainGrid.Origin.x + terrainGrid.Width; x++)
                {
                    Vector3Int cell = new Vector3Int(x, y, 0);
                    TerrainType terrain = terrainGrid.Get(cell);
                    if (!IsWaterTerrain(terrain))
                    {
                        continue;
                    }

                    if (IsOnEdge(terrainGrid, cell))
                    {
                        continue;
                    }

                    int waterNeighbors = CountWaterNeighbors(terrainGrid, cell);
                    if (waterNeighbors <= 1)
                    {
                        cellsToDry.Add(cell);
                    }
                }
            }

            foreach (Vector3Int cell in cellsToDry)
            {
                if (IsWaterTerrain(terrainGrid.Get(cell)))
                {
                    terrainGrid.Set(cell, TerrainType.Lowland);
                    changed = true;
                }
            }
        }
        while (changed);
    }

    int CountWaterNeighbors(TerrainTypeGrid terrainGrid, Vector3Int cell)
    {
        int count = 0;
        if (IsWaterTerrain(terrainGrid.Get(cell + Vector3Int.up))) count++;
        if (IsWaterTerrain(terrainGrid.Get(cell + Vector3Int.right))) count++;
        if (IsWaterTerrain(terrainGrid.Get(cell + Vector3Int.down))) count++;
        if (IsWaterTerrain(terrainGrid.Get(cell + Vector3Int.left))) count++;
        return count;
    }

    void TrimInvalidWideRiverWaterMouths(TerrainTypeGrid terrainGrid)
    {
        bool changed;
        do
        {
            changed = false;
            var cellsToTrim = new List<Vector3Int>();
            for (int y = terrainGrid.Origin.y; y < terrainGrid.Origin.y + terrainGrid.Height; y++)
            {
                for (int x = terrainGrid.Origin.x; x < terrainGrid.Origin.x + terrainGrid.Width; x++)
                {
                    Vector3Int cell = new Vector3Int(x, y, 0);
                    if (terrainGrid.Get(cell) != TerrainType.WideRiver || !IsWideRiverEndpoint(terrainGrid, cell))
                    {
                        continue;
                    }

                    if (!TryGetInvalidWideRiverTouchedWaterCell(terrainGrid, cell, out Vector3Int waterCell))
                    {
                        continue;
                    }

                    cellsToTrim.Add(cell);
                }
            }

            foreach (Vector3Int cell in cellsToTrim)
            {
                if (terrainGrid.Get(cell) == TerrainType.WideRiver)
                {
                    terrainGrid.Set(cell, TerrainType.Lowland);
                    changed = true;
                }
            }
        }
        while (changed);
    }

    bool IsWideRiverEndpoint(TerrainTypeGrid terrainGrid, Vector3Int cell)
    {
        return CountWideRiverNeighbors(terrainGrid, cell) == 1;
    }

    bool TryGetInvalidWideRiverTouchedWaterCell(TerrainTypeGrid terrainGrid, Vector3Int riverCell, out Vector3Int waterCell)
    {
        waterCell = Vector3Int.zero;

        Vector3Int[] directions = { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };
        bool touchesAnyWater = false;
        foreach (Vector3Int direction in directions)
        {
            Vector3Int candidate = riverCell + direction;
            if (!terrainGrid.Contains(candidate) || !IsWaterTerrain(terrainGrid.Get(candidate)))
            {
                continue;
            }

            touchesAnyWater = true;
            if (IsValidRenderedRiverWaterMouthCell(terrainGrid, riverCell, candidate))
            {
                return false;
            }

            if (waterCell == Vector3Int.zero)
            {
                waterCell = candidate;
            }
        }

        if (!touchesAnyWater)
        {
            return false;
        }

        return true;
    }

    Vector2Int? GetDrainageReceiver(TerrainTypeGrid terrainGrid, WaterGenerationSettings settings, float[,] heights, int localX, int localY)
    {
        int currentCoastDistance = GetCoastDistance(localX, localY, terrainGrid.Width, terrainGrid.Height, settings.coastSide);
        float currentHeight = heights[localX, localY] + GetHeightJitter(localX, localY, 1);

        Vector2Int[] directions =
        {
            new Vector2Int(0, 1),
            new Vector2Int(1, 0),
            new Vector2Int(0, -1),
            new Vector2Int(-1, 0),
        };

        bool foundLower = false;
        Vector2Int? bestLower = null;
        float bestLowerHeight = float.PositiveInfinity;
        int bestLowerCoastDistance = int.MaxValue;

        Vector2Int? bestTowardCoast = null;
        float bestTowardCoastHeight = float.PositiveInfinity;
        int bestTowardCoastDistance = int.MaxValue;

        foreach (Vector2Int direction in directions)
        {
            int nx = localX + direction.x;
            int ny = localY + direction.y;
            if (nx < 0 || ny < 0 || nx >= terrainGrid.Width || ny >= terrainGrid.Height)
            {
                continue;
            }

            int neighborCoastDistance = GetCoastDistance(nx, ny, terrainGrid.Width, terrainGrid.Height, settings.coastSide);
            float neighborHeight = heights[nx, ny] + GetHeightJitter(nx, ny, 1);
            Vector3Int neighborCell = new Vector3Int(terrainGrid.Origin.x + nx, terrainGrid.Origin.y + ny, 0);
            bool neighborIsWater = IsWaterTerrain(terrainGrid.Get(neighborCell));

            if (neighborIsWater)
            {
                return new Vector2Int(nx, ny);
            }

            if (neighborHeight < currentHeight)
            {
                foundLower = true;
                if (neighborHeight < bestLowerHeight
                    || (Mathf.Approximately(neighborHeight, bestLowerHeight) && neighborCoastDistance < bestLowerCoastDistance))
                {
                    bestLowerHeight = neighborHeight;
                    bestLowerCoastDistance = neighborCoastDistance;
                    bestLower = new Vector2Int(nx, ny);
                }
            }

            if (neighborCoastDistance < currentCoastDistance)
            {
                if (neighborHeight < bestTowardCoastHeight
                    || (Mathf.Approximately(neighborHeight, bestTowardCoastHeight) && neighborCoastDistance < bestTowardCoastDistance))
                {
                    bestTowardCoastHeight = neighborHeight;
                    bestTowardCoastDistance = neighborCoastDistance;
                    bestTowardCoast = new Vector2Int(nx, ny);
                }
            }
        }

        if (foundLower && bestLower.HasValue)
        {
            return bestLower;
        }

        if (bestTowardCoast.HasValue)
        {
            return bestTowardCoast;
        }

        return null;
    }

    bool HasWaterTerminationPath(TerrainTypeGrid terrainGrid, Vector2Int?[,] receivers, int localX, int localY)
    {
        var visited = new HashSet<Vector2Int>();
        Vector2Int current = new Vector2Int(localX, localY);
        while (true)
        {
            if (!visited.Add(current))
            {
                return false;
            }

            Vector2Int? next = receivers[current.x, current.y];
            if (!next.HasValue)
            {
                Vector3Int edgeCell = new Vector3Int(terrainGrid.Origin.x + current.x, terrainGrid.Origin.y + current.y, 0);
                return IsOnEdge(terrainGrid, edgeCell);
            }

            Vector3Int nextCell = new Vector3Int(terrainGrid.Origin.x + next.Value.x, terrainGrid.Origin.y + next.Value.y, 0);
            if (IsWaterTerrain(terrainGrid.Get(nextCell)))
            {
                return true;
            }

            current = next.Value;
        }
    }

    int GetCoastDistance(int localX, int localY, int width, int height, TopographyCoastSide coastSide)
    {
        switch (coastSide)
        {
            case TopographyCoastSide.Bottom:
                return localY;
            case TopographyCoastSide.Right:
                return (width - 1) - localX;
            case TopographyCoastSide.Top:
                return (height - 1) - localY;
            default:
                return localX;
        }
    }

    float GetHeightJitter(int localX, int localY, int salt)
    {
        int hash = currentGenerationSeed;
        unchecked
        {
            hash = (hash * 397) ^ localX;
            hash = (hash * 397) ^ localY;
            hash = (hash * 397) ^ salt;
        }

        int bucket = Mathf.Abs(hash % 1024);
        return bucket / 1024f * 0.0001f;
    }

#if false
    void GenerateCoastline(TerrainTypeGrid terrainGrid, WaterGenerationSettings settings)
    {
        int coastlineCount = GetFeatureInstanceCount(settings.coastlineCountRange);
        for (int coastlineIndex = 0; coastlineIndex < coastlineCount; coastlineIndex++)
        {
            int depth = Random.Range(settings.coastlineMinDepth, settings.coastlineMaxDepth + 1);
            int side = Random.Range(0, 4);

            if (side == 0 || side == 1)
            {
                for (int x = 0; x < terrainGrid.Width; x++)
                {
                    int wobble = Random.Range(-1, 2);
                    int localDepth = Mathf.Max(1, depth + wobble);
                    for (int i = 0; i < localDepth; i++)
                    {
                        int y = side == 0 ? terrainGrid.Origin.y + i : terrainGrid.Origin.y + terrainGrid.Height - 1 - i;
                        terrainGrid.Set(new Vector3Int(terrainGrid.Origin.x + x, y, 0), TerrainType.CoastWater);
                    }
                }

                continue;
            }

            for (int y = 0; y < terrainGrid.Height; y++)
            {
                int wobble = Random.Range(-1, 2);
                int localDepth = Mathf.Max(1, depth + wobble);
                for (int i = 0; i < localDepth; i++)
                {
                    int x = side == 2 ? terrainGrid.Origin.x + i : terrainGrid.Origin.x + terrainGrid.Width - 1 - i;
                    terrainGrid.Set(new Vector3Int(x, terrainGrid.Origin.y + y, 0), TerrainType.CoastWater);
                }
            }
        }
    }

    void GenerateLakes(TerrainTypeGrid terrainGrid, WaterGenerationSettings settings)
    {
        int lakeCount = GetFeatureInstanceCount(settings.lakeCountRange);
        for (int i = 0; i < lakeCount; i++)
        {
            PaintGuaranteedLakeBlob(terrainGrid, settings.lakeRadiusRange, noiseChancePercent: 18);
        }
    }

    void PaintGuaranteedLakeBlob(
        TerrainTypeGrid terrainGrid,
        Vector2Int radiusRange,
        int noiseChancePercent)
    {
        int radiusMin = Mathf.Max(1, Mathf.Min(radiusRange.x, radiusRange.y));
        int radiusMax = Mathf.Max(radiusMin, Mathf.Max(radiusRange.x, radiusRange.y));
        int radiusX = Random.Range(radiusMin, radiusMax + 1);
        int radiusY = Random.Range(radiusMin, radiusMax + 1);
        Vector3Int center = GetGuaranteedLakeCenterNearCoast(terrainGrid, radiusX, radiusY);
        PaintInlandWaterBlob(terrainGrid, center, radiusX, radiusY, noiseChancePercent);
    }

    Vector3Int GetGuaranteedLakeCenterNearCoast(TerrainTypeGrid terrainGrid, int radiusX, int radiusY)
    {
        EdgeSide coastSide = PickRiverExitSide(terrainGrid);
        int maxDistanceFromCoast = Mathf.Max(1, Mathf.Max(radiusX, radiusY) * 2);
        int minX = terrainGrid.Origin.x;
        int maxX = terrainGrid.Origin.x + terrainGrid.Width - 1;
        int minY = terrainGrid.Origin.y;
        int maxY = terrainGrid.Origin.y + terrainGrid.Height - 1;

        for (int attempt = 0; attempt < LakePlacementAttemptBudget; attempt++)
        {
            int x = Random.Range(minX, maxX + 1);
            int y = Random.Range(minY, maxY + 1);
            switch (coastSide)
            {
                case EdgeSide.Bottom:
                    y = Random.Range(terrainGrid.Origin.y + waterSettings.coastlineMaxDepth, Mathf.Min(maxY + 1, terrainGrid.Origin.y + waterSettings.coastlineMaxDepth + maxDistanceFromCoast + 1));
                    break;
                case EdgeSide.Top:
                    y = Random.Range(Mathf.Max(minY, terrainGrid.Origin.y + terrainGrid.Height - 1 - waterSettings.coastlineMaxDepth - maxDistanceFromCoast), terrainGrid.Origin.y + terrainGrid.Height - waterSettings.coastlineMaxDepth);
                    break;
                case EdgeSide.Left:
                    x = Random.Range(terrainGrid.Origin.x + waterSettings.coastlineMaxDepth, Mathf.Min(maxX + 1, terrainGrid.Origin.x + waterSettings.coastlineMaxDepth + maxDistanceFromCoast + 1));
                    break;
                case EdgeSide.Right:
                    x = Random.Range(Mathf.Max(minX, terrainGrid.Origin.x + terrainGrid.Width - 1 - waterSettings.coastlineMaxDepth - maxDistanceFromCoast), terrainGrid.Origin.x + terrainGrid.Width - waterSettings.coastlineMaxDepth);
                    break;
            }

            Vector3Int candidate = new Vector3Int(x, y, 0);
            if (terrainGrid.Contains(candidate))
            {
                return candidate;
            }
        }

        return new Vector3Int((minX + maxX) / 2, (minY + maxY) / 2, 0);
    }

    void PaintInlandWaterBlob(TerrainTypeGrid terrainGrid, Vector3Int center, int radiusX, int radiusY, int noiseChancePercent)
    {
        for (int offsetY = -radiusY - 1; offsetY <= radiusY + 1; offsetY++)
        {
            for (int offsetX = -radiusX - 1; offsetX <= radiusX + 1; offsetX++)
            {
                Vector3Int cell = center + new Vector3Int(offsetX, offsetY, 0);
                if (!terrainGrid.Contains(cell) || IsOnEdge(terrainGrid, cell))
                {
                    continue;
                }

                float normalizedX = radiusX > 0 ? (offsetX / (float)radiusX) : 0f;
                float normalizedY = radiusY > 0 ? (offsetY / (float)radiusY) : 0f;
                float ellipseDistance = (normalizedX * normalizedX) + (normalizedY * normalizedY);
                if (ellipseDistance > 1.15f)
                {
                    continue;
                }

                bool insideCore = ellipseDistance <= 0.82f;
                bool paintBorder = Random.Range(0, 100) >= noiseChancePercent;
                if (insideCore || paintBorder)
                {
                    terrainGrid.Set(cell, TerrainType.CoastWater);
                }
            }
        }

        SmoothInlandWaterBlob(terrainGrid, center, radiusX, radiusY);
    }

    void SmoothInlandWaterBlob(TerrainTypeGrid terrainGrid, Vector3Int center, int radiusX, int radiusY)
    {
        int minX = center.x - radiusX - 3;
        int maxX = center.x + radiusX + 3;
        int minY = center.y - radiusY - 3;
        int maxY = center.y + radiusY + 3;

        for (int pass = 0; pass < 3; pass++)
        {
            var updates = new List<(Vector3Int cell, TerrainType terrain)>();
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector3Int cell = new Vector3Int(x, y, 0);
                    if (!terrainGrid.Contains(cell) || IsOnEdge(terrainGrid, cell))
                    {
                        continue;
                    }

                    int adjacentWaterCount = CountAdjacentTerrain(terrainGrid, cell, TerrainType.CoastWater);
                    int surroundingWaterCount = CountSurroundingTerrain(terrainGrid, cell, TerrainType.CoastWater);
                    TerrainType current = terrainGrid.Get(cell);
                    if (current == TerrainType.Land
                        && (adjacentWaterCount >= 3
                        || surroundingWaterCount >= 5
                        || FormsThinLandPeninsula(terrainGrid, cell)))
                    {
                        updates.Add((cell, TerrainType.CoastWater));
                    }
                    else if (current == TerrainType.CoastWater
                        && (adjacentWaterCount <= 1
                        || (adjacentWaterCount <= 2 && surroundingWaterCount <= 2)))
                    {
                        updates.Add((cell, TerrainType.Land));
                    }
                }
            }

            foreach ((Vector3Int cell, TerrainType terrain) in updates)
            {
                terrainGrid.Set(cell, terrain);
            }
        }
    }

    void NormalizeCoastlineMasks(TerrainTypeGrid terrainGrid)
    {
        for (int pass = 0; pass < 3; pass++)
        {
            var cellsToFlood = new List<Vector3Int>();
            var cellsToDry = new List<Vector3Int>();
            for (int y = terrainGrid.Origin.y; y < terrainGrid.Origin.y + terrainGrid.Height; y++)
            {
                for (int x = terrainGrid.Origin.x; x < terrainGrid.Origin.x + terrainGrid.Width; x++)
                {
                    Vector3Int cell = new Vector3Int(x, y, 0);
                    if (IsOnEdge(terrainGrid, cell))
                    {
                        continue;
                    }

                    TerrainType terrain = terrainGrid.Get(cell);
                    if (terrain == TerrainType.Land)
                    {
                        int coastMask = GetCoastWaterNeighborMask(terrainGrid, cell);
                        int surroundingWaterCount = CountSurroundingTerrain(terrainGrid, cell, TerrainType.CoastWater);
                        if (coastMask == 5 || coastMask == 10 || coastMask == 15 || surroundingWaterCount >= 6)
                        {
                            cellsToFlood.Add(cell);
                        }
                    }
                    else if (terrain == TerrainType.CoastWater)
                    {
                        int adjacentWaterCount = CountAdjacentTerrain(terrainGrid, cell, TerrainType.CoastWater);
                        int surroundingWaterCount = CountSurroundingTerrain(terrainGrid, cell, TerrainType.CoastWater);
                        if (adjacentWaterCount <= 1 || (adjacentWaterCount == 2 && surroundingWaterCount <= 3))
                        {
                            cellsToDry.Add(cell);
                        }
                    }
                }
            }

            if (cellsToFlood.Count == 0 && cellsToDry.Count == 0)
            {
                return;
            }

            foreach (Vector3Int cell in cellsToFlood)
            {
                terrainGrid.Set(cell, TerrainType.CoastWater);
            }

            foreach (Vector3Int cell in cellsToDry)
            {
                terrainGrid.Set(cell, TerrainType.Land);
            }
        }
    }

    bool FormsThinLandPeninsula(TerrainTypeGrid terrainGrid, Vector3Int cell)
    {
        bool up = terrainGrid.Get(cell + Vector3Int.up) == TerrainType.CoastWater;
        bool right = terrainGrid.Get(cell + Vector3Int.right) == TerrainType.CoastWater;
        bool down = terrainGrid.Get(cell + Vector3Int.down) == TerrainType.CoastWater;
        bool left = terrainGrid.Get(cell + Vector3Int.left) == TerrainType.CoastWater;

        bool verticalPinch = left && right && (up || down);
        bool horizontalPinch = up && down && (left || right);
        bool outerCornerNotch =
            (up && left && terrainGrid.Get(cell + Vector3Int.up + Vector3Int.left) == TerrainType.CoastWater)
            || (up && right && terrainGrid.Get(cell + Vector3Int.up + Vector3Int.right) == TerrainType.CoastWater)
            || (down && left && terrainGrid.Get(cell + Vector3Int.down + Vector3Int.left) == TerrainType.CoastWater)
            || (down && right && terrainGrid.Get(cell + Vector3Int.down + Vector3Int.right) == TerrainType.CoastWater);

        return verticalPinch || horizontalPinch || outerCornerNotch;
    }

    bool TryGetLakeCenterFromRiverEndpoint(TerrainTypeGrid terrainGrid, int radiusX, int radiusY, out Vector3Int center)
    {
        var candidateEndpoints = new List<(Vector3Int cell, Vector3Int outflowDirection)>();
        for (int y = terrainGrid.Origin.y; y < terrainGrid.Origin.y + terrainGrid.Height; y++)
        {
            for (int x = terrainGrid.Origin.x; x < terrainGrid.Origin.x + terrainGrid.Width; x++)
            {
                Vector3Int cell = new Vector3Int(x, y, 0);
                if (!TryGetRiverEndpointOutflowDirection(terrainGrid, cell, out Vector3Int outflowDirection))
                {
                    continue;
                }

                candidateEndpoints.Add((cell, outflowDirection));
            }
        }

        int retries = Mathf.Min(candidateEndpoints.Count, RiverFedLakeAttemptBudget);
        for (int attempt = 0; attempt < retries; attempt++)
        {
            int index = Random.Range(0, candidateEndpoints.Count);
            (Vector3Int endpoint, Vector3Int outflowDirection) = candidateEndpoints[index];
            candidateEndpoints.RemoveAt(index);

            int offsetDistance = Mathf.Max(1, Mathf.Min(radiusX, radiusY) - 1);
            Vector3Int candidateCenter = endpoint + (outflowDirection * offsetDistance);
            if (!terrainGrid.Contains(candidateCenter) || IsOnEdge(terrainGrid, candidateCenter))
            {
                continue;
            }

            if (!IsInlandWaterBlobPlacementValid(terrainGrid, candidateCenter, radiusX, radiusY, riverClearance: 1, attachedEndpoint: endpoint))
            {
                continue;
            }

            center = candidateCenter;
            return true;
        }

        center = Vector3Int.zero;
        return false;
    }

    bool TryGetRiverEndpointOutflowDirection(TerrainTypeGrid terrainGrid, Vector3Int cell, out Vector3Int outflowDirection)
    {
        TerrainType terrain = terrainGrid.Get(cell);
        if (!IsRiverTerrain(terrain))
        {
            outflowDirection = Vector3Int.zero;
            return false;
        }

        Vector3Int[] directions = { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };
        Vector3Int neighborDirection = Vector3Int.zero;
        int riverNeighborCount = 0;
        foreach (Vector3Int direction in directions)
        {
            if (terrainGrid.Get(cell + direction) == terrain)
            {
                neighborDirection = direction;
                riverNeighborCount++;
            }
        }

        if (riverNeighborCount != 1 || IsOnEdge(terrainGrid, cell))
        {
            outflowDirection = Vector3Int.zero;
            return false;
        }

        outflowDirection = -neighborDirection;
        return true;
    }

    bool IsInlandWaterBlobPlacementValid(
        TerrainTypeGrid terrainGrid,
        Vector3Int center,
        int radiusX,
        int radiusY,
        int riverClearance,
        Vector3Int? attachedEndpoint)
    {
        for (int offsetY = -radiusY - 2; offsetY <= radiusY + 2; offsetY++)
        {
            for (int offsetX = -radiusX - 2; offsetX <= radiusX + 2; offsetX++)
            {
                Vector3Int cell = center + new Vector3Int(offsetX, offsetY, 0);
                if (!terrainGrid.Contains(cell))
                {
                    continue;
                }

                if (IsOnEdge(terrainGrid, cell))
                {
                    continue;
                }

                float normalizedX = radiusX > 0 ? (offsetX / (float)Mathf.Max(1, radiusX + 1)) : 0f;
                float normalizedY = radiusY > 0 ? (offsetY / (float)Mathf.Max(1, radiusY + 1)) : 0f;
                if ((normalizedX * normalizedX) + (normalizedY * normalizedY) > 1.2f)
                {
                    continue;
                }

                TerrainType terrain = terrainGrid.Get(cell);
                if (terrain == TerrainType.CoastWater)
                {
                    return false;
                }

                if (!HasNearbyForeignRiver(terrainGrid, cell, riverClearance, attachedEndpoint))
                {
                    continue;
                }

                return false;
            }
        }

        return true;
    }

    bool HasNearbyForeignRiver(TerrainTypeGrid terrainGrid, Vector3Int cell, int clearance, Vector3Int? attachedEndpoint)
    {
        if (clearance < 0)
        {
            return false;
        }

        for (int offsetY = -clearance; offsetY <= clearance; offsetY++)
        {
            for (int offsetX = -clearance; offsetX <= clearance; offsetX++)
            {
                int manhattanDistance = Mathf.Abs(offsetX) + Mathf.Abs(offsetY);
                if (manhattanDistance > clearance)
                {
                    continue;
                }

                Vector3Int neighbor = cell + new Vector3Int(offsetX, offsetY, 0);
                if (!terrainGrid.Contains(neighbor))
                {
                    continue;
                }

                if (attachedEndpoint.HasValue && neighbor == attachedEndpoint.Value)
                {
                    continue;
                }

                if (IsRiverTerrain(terrainGrid.Get(neighbor)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    int CountAdjacentTerrain(TerrainTypeGrid terrainGrid, Vector3Int cell, TerrainType terrainType)
    {
        int count = 0;
        if (terrainGrid.Get(cell + Vector3Int.up) == terrainType) count++;
        if (terrainGrid.Get(cell + Vector3Int.right) == terrainType) count++;
        if (terrainGrid.Get(cell + Vector3Int.down) == terrainType) count++;
        if (terrainGrid.Get(cell + Vector3Int.left) == terrainType) count++;
        return count;
    }

    int CountSurroundingTerrain(TerrainTypeGrid terrainGrid, Vector3Int cell, TerrainType terrainType)
    {
        int count = 0;
        for (int offsetY = -1; offsetY <= 1; offsetY++)
        {
            for (int offsetX = -1; offsetX <= 1; offsetX++)
            {
                if (offsetX == 0 && offsetY == 0)
                {
                    continue;
                }

                if (terrainGrid.Get(cell + new Vector3Int(offsetX, offsetY, 0)) == terrainType)
                {
                    count++;
                }
            }
        }

        return count;
    }

    void GenerateThinRiver(TerrainTypeGrid terrainGrid, WaterGenerationSettings settings)
    {
        int riverCount = Mathf.Max(0, settings.thinRiverMaxCount) > 0
            ? Random.Range(0, settings.thinRiverMaxCount + 1)
            : 0;
        EdgeSide coastSide = PickRiverExitSide(terrainGrid);
        int generatedCount = 0;
        int attemptsRemaining = Mathf.Max(riverCount * ThinRiverAttemptsPerRequestedRiver, 1);
        while (generatedCount < riverCount && attemptsRemaining-- > 0)
        {
            List<Vector3Int> path = TryBuildOrganicRiverPath(
                terrainGrid,
                TerrainType.ThinRiver,
                0,
                null,
                null,
                coastSide);
            if (path == null)
            {
                path = BuildGuaranteedRiverPath(
                    terrainGrid,
                    TerrainType.ThinRiver,
                    0,
                    coastSide,
                    null,
                    null);
            }

            if (path == null || path.Count < 2)
            {
                continue;
            }

            path = FinalizeThinRiverPath(terrainGrid, path);
            PaintRiverPath(terrainGrid, path, TerrainType.ThinRiver);
            generatedCount++;
        }

        if (generatedCount < riverCount)
        {
            Debug.LogWarning($"ZoneWaterGenerator generated {generatedCount}/{riverCount} thin rivers.");
        }
    }

    void GenerateWideRiver(TerrainTypeGrid terrainGrid, WaterGenerationSettings settings)
    {
        int riverCount = GetFeatureInstanceCount(settings.wideRiverCountRange);
        EdgeSide coastSide = PickRiverExitSide(terrainGrid);
        List<Vector3Int> plannedStarts = GetWideRiverStartCells(terrainGrid, coastSide, riverCount);
        int generatedCount = 0;
        int attemptsRemaining = Mathf.Max(riverCount * MainWideRiverAttemptBudgetPerRequestedRiver, 1);
        int startIndex = 0;
        while (generatedCount < riverCount && attemptsRemaining-- > 0 && startIndex < plannedStarts.Count)
        {
            Vector3Int startCell = plannedStarts[startIndex++];
            List<Vector3Int> path = TryBuildMainWideRiverPath(terrainGrid, settings, coastSide, startCell);
            if (path == null || path.Count < 2)
            {
                path = BuildGuaranteedRiverPath(
                    terrainGrid,
                    TerrainType.WideRiver,
                    0,
                    coastSide,
                    null,
                    startCell);
                if (path == null || path.Count < 2)
                {
                    continue;
                }
            }

            PaintRiverPath(terrainGrid, path, TerrainType.WideRiver);
            GenerateWideRiverBranches(terrainGrid, settings, coastSide, path);
            generatedCount++;
        }

        if (generatedCount < riverCount)
        {
            Debug.LogWarning($"ZoneWaterGenerator generated {generatedCount}/{riverCount} wide rivers.");
        }
    }

    List<Vector3Int> TryBuildMainWideRiverPath(
        TerrainTypeGrid terrainGrid,
        WaterGenerationSettings settings,
        EdgeSide coastSide,
        Vector3Int startCell)
    {
        for (int attempt = 0; attempt < RiverBuildAttemptBudget; attempt++)
        {
            List<Vector3Int> path = BuildWideRiverTrunkPath(
                terrainGrid,
                startCell,
                coastSide);
            if (path != null && path.Count >= 2)
            {
                return path;
            }
        }

        return BuildWideRiverTrunkPath(
            terrainGrid,
            startCell,
            coastSide);
    }

    List<Vector3Int> BuildWideRiverTrunkPath(
        TerrainTypeGrid terrainGrid,
        Vector3Int startCell,
        EdgeSide coastSide)
    {
        if (!terrainGrid.Contains(startCell) || terrainGrid.Get(startCell) != TerrainType.Land)
        {
            return null;
        }

        Vector3Int coastDirection = GetDirectionForEdgeSide(coastSide);
        Vector3Int current = startCell;
        var path = new List<Vector3Int> { current };
        var visited = new HashSet<Vector3Int> { current };

        Vector3Int firstStep = current + coastDirection;
        if (!IsValidOrganicRiverCell(terrainGrid, firstStep, current, TerrainType.WideRiver, visited, null))
        {
            return null;
        }

        current = firstStep;
        path.Add(current);
        visited.Add(current);

        int safety = terrainGrid.Width * terrainGrid.Height * 4;
        int lateralBias = Random.value < 0.5f ? -1 : 1;
        Vector3Int[] lateralDirections = GetPerpendicularDirections(coastDirection);

        while (safety-- > 0)
        {
            if (IsRiverTerminated(terrainGrid, current, TerrainType.WideRiver, null))
            {
                return path;
            }

            Vector3Int preferredLateral = lateralBias < 0 ? lateralDirections[0] : lateralDirections[1];
            int lateralSweep = Random.Range(10, 22);
            int coastAdvance = Random.Range(8, 16);
            int lateralError = 0;

            for (int stepIndex = 0; stepIndex < coastAdvance && safety-- > 0; stepIndex++)
            {
                if (IsRiverTerminated(terrainGrid, current, TerrainType.WideRiver, null))
                {
                    return path;
                }

                lateralError += lateralSweep;
                if (lateralError >= coastAdvance)
                {
                    lateralError -= coastAdvance;
                    Vector3Int lateralCandidate = current + preferredLateral;
                    if (IsValidOrganicRiverCell(terrainGrid, lateralCandidate, current, TerrainType.WideRiver, visited, null))
                    {
                        current = lateralCandidate;
                        path.Add(current);
                        visited.Add(current);
                    }
                }

                if (IsRiverTerminated(terrainGrid, current, TerrainType.WideRiver, null))
                {
                    return path;
                }

                Vector3Int coastCandidate = current + coastDirection;
                if (IsValidOrganicRiverCell(terrainGrid, coastCandidate, current, TerrainType.WideRiver, visited, null))
                {
                    current = coastCandidate;
                    path.Add(current);
                    visited.Add(current);
                    continue;
                }

                Vector3Int alternateLateral = preferredLateral == lateralDirections[0] ? lateralDirections[1] : lateralDirections[0];
                Vector3Int alternateCandidate = current + alternateLateral;
                if (IsValidOrganicRiverCell(terrainGrid, alternateCandidate, current, TerrainType.WideRiver, visited, null))
                {
                    current = alternateCandidate;
                    path.Add(current);
                    visited.Add(current);
                    continue;
                }

                break;
            }

            lateralBias *= -1;
        }

        return IsRiverTerminated(terrainGrid, current, TerrainType.WideRiver, null) ? path : null;
    }

    void GenerateWideRiverBranches(
        TerrainTypeGrid terrainGrid,
        WaterGenerationSettings settings,
        EdgeSide coastSide,
        List<Vector3Int> mainPath)
    {
        if (mainPath == null || mainPath.Count < 8)
        {
            return;
        }

        int branchChancePercent = Mathf.Clamp(settings.wideRiverBranchChancePercent, 0, 100);
        if (branchChancePercent <= 0)
        {
            return;
        }

        Vector2Int branchLengthRange = new Vector2Int(
            Mathf.Max(8, Mathf.RoundToInt(mainPath.Count * 0.18f)),
            Mathf.Max(12, Mathf.RoundToInt(mainPath.Count * 0.32f)));
        int minimumJoinIndex = 1;

        for (int index = minimumJoinIndex; index < mainPath.Count - 1; index++)
        {
            if (Random.Range(0, 100) >= branchChancePercent)
            {
                continue;
            }

            List<Vector3Int> branchPath = TryBuildWideRiverBranchPath(
                terrainGrid,
                settings,
                coastSide,
                mainPath,
                branchLengthRange,
                index);

            if (branchPath == null || branchPath.Count < 2)
            {
                continue;
            }

            PaintRiverPath(terrainGrid, branchPath, TerrainType.WideRiver);
        }
    }

    int GetFeatureInstanceCount(Vector2Int countRange)
    {
        int minCount = Mathf.Max(0, Mathf.Min(countRange.x, countRange.y));
        int maxCount = Mathf.Max(minCount, Mathf.Max(countRange.x, countRange.y));
        return Random.Range(minCount, maxCount + 1);
    }

    void PaintRiverPath(TerrainTypeGrid terrainGrid, List<Vector3Int> path, TerrainType riverType)
    {
        List<Vector3Int> renderedPath = riverType == TerrainType.ThinRiver
            ? new List<Vector3Int>(path)
            : riverType == TerrainType.WideRiver
            ? new List<Vector3Int>(path)
            : new List<Vector3Int>(BuildMeanderingRiverPath(terrainGrid, path, riverType));
        renderedPath = SimplifyRiverNoise(renderedPath, riverType);
        path.Clear();
        path.AddRange(renderedPath);
        if (renderedPath.Count > 0)
        {
            Vector3Int originCell = renderedPath[0];
            if (riverType == TerrainType.WideRiver
                && renderedPath.Count > 1
                && terrainGrid.Get(renderedPath[0]) == TerrainType.WideRiver)
            {
                originCell = renderedPath[1];
            }

            debugRiverOriginCells.Add(originCell);
            riverOriginCells.Add(originCell);
        }

        foreach (Vector3Int cell in renderedPath)
        {
            terrainGrid.Set(cell, riverType);
        }
    }

    List<Vector3Int> TryBuildWideRiverBranchPath(
        TerrainTypeGrid terrainGrid,
        WaterGenerationSettings settings,
        EdgeSide coastSide,
        List<Vector3Int> mainPath,
        Vector2Int branchLengthRange,
        int joinIndex)
    {
        for (int attempt = 0; attempt < WideRiverBranchAttemptBudget; attempt++)
        {
            Vector3Int joinCell = mainPath[Mathf.Clamp(joinIndex, 1, mainPath.Count - 2)];
            List<Vector3Int> branchMergeTargets = GetWideRiverBranchMergeTargets(mainPath, joinCell);
            if (branchMergeTargets == null || branchMergeTargets.Count == 0)
            {
                continue;
            }

            if (!TryGetWideRiverBranchSeedCell(
                terrainGrid,
                mainPath,
                joinIndex,
                joinCell,
                out Vector3Int startCell))
            {
                continue;
            }

            List<Vector3Int> path = TryBuildOrganicRiverPath(
                terrainGrid,
                TerrainType.WideRiver,
                0,
                branchMergeTargets,
                startCell,
                coastSide);

            if (path != null && path.Count >= 2)
            {
                path.Insert(0, joinCell);
                return path;
            }

            List<Vector3Int> fallbackPath = BuildGuaranteedRiverPath(
                terrainGrid,
                TerrainType.WideRiver,
                0,
                coastSide,
                branchMergeTargets,
                startCell);
            if (fallbackPath != null && fallbackPath.Count >= 2)
            {
                fallbackPath.Insert(0, joinCell);
                return fallbackPath;
            }
        }

        return null;
    }

    List<Vector3Int> GetWideRiverBranchMergeTargets(List<Vector3Int> mainPath, Vector3Int joinCell)
    {
        if (mainPath == null || mainPath.Count == 0)
        {
            return null;
        }

        int minimumReconnectDistance = waterSettings != null ? Mathf.Max(1, waterSettings.minRiverSeparationTiles) : 1;
        var filteredTargets = new List<Vector3Int>();
        foreach (Vector3Int cell in mainPath)
        {
            int manhattanDistance = Mathf.Abs(cell.x - joinCell.x) + Mathf.Abs(cell.y - joinCell.y);
            if (manhattanDistance > minimumReconnectDistance)
            {
                filteredTargets.Add(cell);
            }
        }

        return filteredTargets;
    }

    List<Vector3Int> BuildRelaxedOrganicWideRiverPath(
        TerrainTypeGrid terrainGrid,
        Vector3Int start,
        EdgeSide targetSide)
    {
        if (!terrainGrid.Contains(start) || terrainGrid.Get(start) != TerrainType.Land)
        {
            return null;
        }

        int directDistance = targetSide == EdgeSide.Left || targetSide == EdgeSide.Right
            ? terrainGrid.Width
            : terrainGrid.Height;
        int preferredCompletionLength = Mathf.Max(12, directDistance / 3);
        int softStepBudget = Mathf.Max(preferredCompletionLength + 24, directDistance + 12);

        Vector3Int current = start;
        var path = new List<Vector3Int> { current };
        var visited = new HashSet<Vector3Int> { current };
        Vector3Int previousDirection = Vector3Int.zero;
        int straightRunLength = 0;
        int lateralBias = Random.value < 0.5f ? -1 : 1;
        Vector3Int preferredWideDirection = GetPreferredWideSweepDirection(targetSide, lateralBias);
        float noiseOffsetX = Random.value * 1000f;
        float noiseOffsetY = Random.value * 1000f;
        int safety = terrainGrid.Width * terrainGrid.Height * 2;

        while (safety-- > 0)
        {
            if (IsRiverTerminated(terrainGrid, current, TerrainType.WideRiver, null))
            {
                return path;
            }

            Vector3Int targetPoint = start + (GetDirectionForEdgeSide(targetSide) * Mathf.Max(6, directDistance / 4));
            List<Vector3Int> candidates = GetOrderedOrganicRiverStepCandidates(
                terrainGrid,
                current,
                start,
                targetPoint,
                targetSide,
                previousDirection,
                visited,
                TerrainType.WideRiver,
                straightRunLength,
                lateralBias,
                preferredWideDirection,
                noiseOffsetX,
                noiseOffsetY,
                null);

            bool moved = false;
            foreach (Vector3Int next in candidates)
            {
                if (!terrainGrid.Contains(next) || visited.Contains(next))
                {
                    continue;
                }

                TerrainType terrain = terrainGrid.Get(next);
                if (terrain != TerrainType.Land && terrain != TerrainType.WideRiver)
                {
                    continue;
                }

                Vector3Int direction = next - current;
                if (previousDirection != Vector3Int.zero && direction != previousDirection)
                {
                    straightRunLength = 1;
                    if (Random.value < 0.7f)
                    {
                        lateralBias *= -1;
                    }
                }
                else
                {
                    straightRunLength++;
                }

                previousDirection = direction;
                current = next;
                visited.Add(current);
                path.Add(current);
                moved = true;
                break;
            }

            if (!moved)
            {
                return IsRiverTerminated(terrainGrid, current, TerrainType.WideRiver, null) ? path : null;
            }

            if (path.Count >= softStepBudget)
            {
                return IsRiverTerminated(terrainGrid, current, TerrainType.WideRiver, null) ? path : null;
            }
        }

        return IsRiverTerminated(terrainGrid, current, TerrainType.WideRiver, null) ? path : null;
    }

    bool ValidateWideRiverBranchPath(TerrainTypeGrid terrainGrid, List<Vector3Int> path)
    {
        if (path == null || path.Count < 2)
        {
            return false;
        }

        var visited = new HashSet<Vector3Int>();
        for (int index = 0; index < path.Count; index++)
        {
            Vector3Int cell = path[index];
            if (!terrainGrid.Contains(cell) || !visited.Add(cell))
            {
                return false;
            }

            TerrainType terrain = terrainGrid.Get(cell);
            bool isLast = index == path.Count - 1;
            if (isLast)
            {
                if (terrain != TerrainType.WideRiver)
                {
                    return false;
                }

                continue;
            }

            if (terrain != TerrainType.Land)
            {
                return false;
            }
        }

        return true;
    }

    bool HasAnyValidRiverMouthCell(TerrainTypeGrid terrainGrid, EdgeSide side)
    {
        for (int y = terrainGrid.Origin.y; y < terrainGrid.Origin.y + terrainGrid.Height; y++)
        {
            for (int x = terrainGrid.Origin.x; x < terrainGrid.Origin.x + terrainGrid.Width; x++)
            {
                if (IsValidRiverMouthCell(terrainGrid, new Vector3Int(x, y, 0), side))
                {
                    return true;
                }
            }
        }

        return false;
    }

    EdgeSide GetOppositeEdgeSide(EdgeSide side)
    {
        switch (side)
        {
            case EdgeSide.Bottom: return EdgeSide.Top;
            case EdgeSide.Right: return EdgeSide.Left;
            case EdgeSide.Top: return EdgeSide.Bottom;
            default: return EdgeSide.Right;
        }
    }

    Vector3Int GetRandomLandCellNearEdge(TerrainTypeGrid terrainGrid, EdgeSide side, int sourceMargin)
    {
        int bandDepth = Mathf.Clamp(Mathf.Min(terrainGrid.Width, terrainGrid.Height) / 8, 3, 10);
        for (int attempt = 0; attempt < 32; attempt++)
        {
            int x = Random.Range(terrainGrid.Origin.x + sourceMargin, terrainGrid.Origin.x + terrainGrid.Width - sourceMargin);
            int y = Random.Range(terrainGrid.Origin.y + sourceMargin, terrainGrid.Origin.y + terrainGrid.Height - sourceMargin);
            switch (side)
            {
                case EdgeSide.Left:
                    x = Random.Range(terrainGrid.Origin.x + sourceMargin, terrainGrid.Origin.x + sourceMargin + bandDepth);
                    break;
                case EdgeSide.Right:
                    x = Random.Range(terrainGrid.Origin.x + terrainGrid.Width - sourceMargin - bandDepth, terrainGrid.Origin.x + terrainGrid.Width - sourceMargin);
                    break;
                case EdgeSide.Bottom:
                    y = Random.Range(terrainGrid.Origin.y + sourceMargin, terrainGrid.Origin.y + sourceMargin + bandDepth);
                    break;
                case EdgeSide.Top:
                    y = Random.Range(terrainGrid.Origin.y + terrainGrid.Height - sourceMargin - bandDepth, terrainGrid.Origin.y + terrainGrid.Height - sourceMargin);
                    break;
            }

            Vector3Int cell = new Vector3Int(x, y, 0);
            if (terrainGrid.Contains(cell) && terrainGrid.Get(cell) == TerrainType.Land)
            {
                return cell;
            }
        }

        return GetRandomInteriorCell(terrainGrid, sourceMargin);
    }

    Vector3Int GetRandomLandCellOnStartLine(TerrainTypeGrid terrainGrid, EdgeSide side, int sourceMargin, TerrainType riverType)
    {
        int minX = terrainGrid.Origin.x;
        int maxX = terrainGrid.Origin.x + terrainGrid.Width - 1;
        int minY = terrainGrid.Origin.y;
        int maxY = terrainGrid.Origin.y + terrainGrid.Height - 1;

        for (int attempt = 0; attempt < 48; attempt++)
        {
            int x = Random.Range(minX, maxX + 1);
            int y = Random.Range(minY, maxY + 1);
            switch (side)
            {
                case EdgeSide.Left:
                    x = minX;
                    break;
                case EdgeSide.Right:
                    x = maxX;
                    break;
                case EdgeSide.Bottom:
                    y = minY;
                    break;
                case EdgeSide.Top:
                    y = maxY;
                    break;
            }

            Vector3Int candidate = new Vector3Int(x, y, 0);
            if (terrainGrid.Contains(candidate)
                && terrainGrid.Get(candidate) == TerrainType.Land)
            {
                return candidate;
            }
        }

        for (int attempt = 0; attempt < 48; attempt++)
        {
            int x = Random.Range(terrainGrid.Origin.x + sourceMargin, terrainGrid.Origin.x + terrainGrid.Width - sourceMargin);
            int y = Random.Range(terrainGrid.Origin.y + sourceMargin, terrainGrid.Origin.y + terrainGrid.Height - sourceMargin);
            switch (side)
            {
                case EdgeSide.Left:
                    x = terrainGrid.Origin.x;
                    break;
                case EdgeSide.Right:
                    x = terrainGrid.Origin.x + terrainGrid.Width - 1;
                    break;
                case EdgeSide.Bottom:
                    y = terrainGrid.Origin.y;
                    break;
                case EdgeSide.Top:
                    y = terrainGrid.Origin.y + terrainGrid.Height - 1;
                    break;
            }

            Vector3Int candidate = new Vector3Int(x, y, 0);
            if (terrainGrid.Contains(candidate)
                && terrainGrid.Get(candidate) == TerrainType.Land)
            {
                return candidate;
            }
        }

        return GetRandomLandCellNearEdge(terrainGrid, side, sourceMargin);
    }

    List<Vector3Int> GetWideRiverStartCells(TerrainTypeGrid terrainGrid, EdgeSide coastSide, int riverCount)
    {
        var starts = new List<Vector3Int>();
        if (riverCount <= 0)
        {
            return starts;
        }

        EdgeSide sourceSide = GetOppositeEdgeSide(coastSide);
        int edgeLength = sourceSide == EdgeSide.Left || sourceSide == EdgeSide.Right ? terrainGrid.Height : terrainGrid.Width;
        int sectionCount = Mathf.Max(1, riverCount);

        for (int sectionIndex = 0; sectionIndex < sectionCount; sectionIndex++)
        {
            int sectionStart = Mathf.FloorToInt((sectionIndex * edgeLength) / (float)sectionCount);
            int sectionEndExclusive = Mathf.FloorToInt(((sectionIndex + 1) * edgeLength) / (float)sectionCount);
            Vector3Int startCell = GetRandomLandCellOnEdgeSection(terrainGrid, sourceSide, sectionStart, Mathf.Max(sectionStart + 1, sectionEndExclusive));
            starts.Add(startCell);
        }

        return starts;
    }

    Vector3Int GetRandomLandCellOnEdgeSection(TerrainTypeGrid terrainGrid, EdgeSide side, int sectionStart, int sectionEndExclusive)
    {
        int minX = terrainGrid.Origin.x;
        int maxX = terrainGrid.Origin.x + terrainGrid.Width - 1;
        int minY = terrainGrid.Origin.y;
        int maxY = terrainGrid.Origin.y + terrainGrid.Height - 1;
        int sectionLength = Mathf.Max(1, sectionEndExclusive - sectionStart);

        for (int attempt = 0; attempt < Mathf.Max(8, sectionLength * 2); attempt++)
        {
            int offset = Random.Range(0, sectionLength);
            Vector3Int candidate;
            switch (side)
            {
                case EdgeSide.Left:
                    candidate = new Vector3Int(minX, minY + sectionStart + offset, 0);
                    break;
                case EdgeSide.Right:
                    candidate = new Vector3Int(maxX, minY + sectionStart + offset, 0);
                    break;
                case EdgeSide.Bottom:
                    candidate = new Vector3Int(minX + sectionStart + offset, minY, 0);
                    break;
                default:
                    candidate = new Vector3Int(minX + sectionStart + offset, maxY, 0);
                    break;
            }

            if (terrainGrid.Contains(candidate) && terrainGrid.Get(candidate) == TerrainType.Land)
            {
                return candidate;
            }
        }

        switch (side)
        {
            case EdgeSide.Left: return new Vector3Int(minX, minY + Mathf.Clamp(sectionStart, 0, terrainGrid.Height - 1), 0);
            case EdgeSide.Right: return new Vector3Int(maxX, minY + Mathf.Clamp(sectionStart, 0, terrainGrid.Height - 1), 0);
            case EdgeSide.Bottom: return new Vector3Int(minX + Mathf.Clamp(sectionStart, 0, terrainGrid.Width - 1), minY, 0);
            default: return new Vector3Int(minX + Mathf.Clamp(sectionStart, 0, terrainGrid.Width - 1), maxY, 0);
        }
    }

    void AppendLine(Vector3Int from, Vector3Int to, List<Vector3Int> cells)
    {
        int x0 = from.x;
        int y0 = from.y;
        int x1 = to.x;
        int y1 = to.y;
        int dx = Mathf.Abs(x1 - x0);
        int dy = Mathf.Abs(y1 - y0);
        int sx = x0 < x1 ? 1 : -1;
        int sy = y0 < y1 ? 1 : -1;
        int err = dx - dy;

        while (true)
        {
            Vector3Int cell = new Vector3Int(x0, y0, 0);
            if (cells.Count == 0 || cells[cells.Count - 1] != cell)
            {
                cells.Add(cell);
            }

            if (x0 == x1 && y0 == y1)
            {
                break;
            }

            int e2 = err * 2;
            if (e2 > -dy)
            {
                err -= dy;
                x0 += sx;
            }

            if (e2 < dx)
            {
                err += dx;
                y0 += sy;
            }
        }
    }

    List<Vector3Int> DeduplicateSequentialCells(List<Vector3Int> cells)
    {
        var result = new List<Vector3Int>();
        foreach (Vector3Int cell in cells)
        {
            if (result.Count == 0 || result[result.Count - 1] != cell)
            {
                result.Add(cell);
            }
        }

        return result;
    }

    List<Vector3Int> AddRiverBackboneNoise(TerrainTypeGrid terrainGrid, List<Vector3Int> basePath, TerrainType riverType, EdgeSide targetSide)
    {
        if (basePath == null || basePath.Count < 4)
        {
            return basePath;
        }

        var noisy = new List<Vector3Int> { basePath[0] };
        var occupied = new HashSet<Vector3Int> { basePath[0] };
        for (int i = 1; i < basePath.Count; i++)
        {
            Vector3Int previous = noisy[noisy.Count - 1];
            Vector3Int next = basePath[i];
            Vector3Int delta = next - previous;
            if (Mathf.Abs(delta.x) + Mathf.Abs(delta.y) != 1)
            {
                AppendLine(previous, next, noisy);
                continue;
            }

            bool nearStart = i < 4;
            bool nearEnd = i >= basePath.Count - 4;
            bool towardCoast = delta == GetDirectionForEdgeSide(targetSide);
            if (!nearStart && !nearEnd && !towardCoast && Random.value < 0.22f)
            {
                Vector3Int[] perpendiculars = GetPerpendicularDirections(delta);
                Vector3Int side = perpendiculars[Random.Range(0, perpendiculars.Length)];
                Vector3Int sideCell = previous + side;
                Vector3Int returnCell = sideCell + delta;
                if (CanUseRiverWiggleCell(terrainGrid, sideCell, occupied, riverType)
                    && CanUseRiverWiggleCell(terrainGrid, returnCell, occupied, riverType))
                {
                    noisy.Add(sideCell);
                    noisy.Add(returnCell);
                    occupied.Add(sideCell);
                    occupied.Add(returnCell);
                    previous = returnCell;
                }
            }

            if (occupied.Add(next))
            {
                noisy.Add(next);
            }
        }

        return noisy;
    }

    bool ValidateCurvedRiverPath(TerrainTypeGrid terrainGrid, List<Vector3Int> path, TerrainType riverType, EdgeSide targetSide)
    {
        return ValidateGeneratedRiverPath(terrainGrid, path, riverType, targetSide);
    }

    bool ValidateGeneratedRiverPath(TerrainTypeGrid terrainGrid, List<Vector3Int> path, TerrainType riverType, EdgeSide targetSide)
    {
        if (path == null || path.Count < 2)
        {
            return false;
        }

        var visited = new HashSet<Vector3Int>();
        for (int i = 0; i < path.Count; i++)
        {
            Vector3Int cell = path[i];
            if (!terrainGrid.Contains(cell) || !visited.Add(cell))
            {
                return false;
            }

            TerrainType terrain = terrainGrid.Get(cell);
            bool isEndpoint = i == 0 || i == path.Count - 1;
            if (terrain != TerrainType.Land && terrain != riverType && !(isEndpoint && terrain == TerrainType.CoastWater))
            {
                return false;
            }

            if (i > 0)
            {
                Vector3Int previous = path[i - 1];
                if (Mathf.Abs(cell.x - previous.x) + Mathf.Abs(cell.y - previous.y) != 1)
                {
                    return false;
                }
            }
        }

        if (CountCoastWaterOnEdge(terrainGrid, targetSide) > 0 && HasAnyValidRiverMouthCell(terrainGrid, targetSide))
        {
            if (!IsAtRiverOutlet(terrainGrid, path[path.Count - 1], targetSide))
            {
                return false;
            }
        }

        if (riverType == TerrainType.ThinRiver && !SupportsThinRiverTileSet(path))
        {
            return false;
        }

        Vector3Int end = path[path.Count - 1];
        return IsOnTargetEdge(terrainGrid, end, targetSide)
            || GetDistanceToTargetEdge(terrainGrid, end, targetSide) <= 2;
    }

    bool SupportsThinRiverTileSet(List<Vector3Int> path)
    {
        var pathSet = new HashSet<Vector3Int>(path);
        for (int i = 0; i < path.Count; i++)
        {
            Vector3Int cell = path[i];
            int sequentialNeighborCount = 0;
            int totalNeighborCount = 0;
            Vector3Int[] directions = { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };
            foreach (Vector3Int direction in directions)
            {
                Vector3Int neighbor = cell + direction;
                if (!pathSet.Contains(neighbor))
                {
                    continue;
                }

                totalNeighborCount++;
                bool isSequentialNeighbor =
                    (i > 0 && path[i - 1] == neighbor)
                    || (i < path.Count - 1 && path[i + 1] == neighbor);
                if (isSequentialNeighbor)
                {
                    sequentialNeighborCount++;
                }
            }

            if (totalNeighborCount != sequentialNeighborCount)
            {
                return false;
            }

            if (totalNeighborCount > 2)
            {
                return false;
            }
        }

        return true;
    }

    List<Vector3Int> BuildMeanderingRiverPath(TerrainTypeGrid terrainGrid, List<Vector3Int> path, TerrainType riverType)
    {
        if (path == null || path.Count < 8)
        {
            return path;
        }

        int protectedPrefix = 2;
        int protectedSuffix = 3;
        int threshold = riverType == TerrainType.WideRiver ? 5 : 6;
        int minChunk = riverType == TerrainType.WideRiver ? 2 : 3;
        int maxChunk = riverType == TerrainType.WideRiver ? 4 : 5;
        var rebuilt = new List<Vector3Int> { path[0] };
        var occupied = new HashSet<Vector3Int> { path[0] };

        int segmentStart = 0;
        while (segmentStart < path.Count - 1)
        {
            Vector3Int direction = path[segmentStart + 1] - path[segmentStart];
            int segmentEnd = segmentStart + 1;
            while (segmentEnd < path.Count - 1 && path[segmentEnd + 1] - path[segmentEnd] == direction)
            {
                segmentEnd++;
            }

            int segmentLength = segmentEnd - segmentStart;
            bool canMeanderSegment = segmentLength >= threshold
                && segmentStart >= protectedPrefix
                && segmentEnd <= path.Count - 1 - protectedSuffix;

            if (!canMeanderSegment)
            {
                AppendOriginalSegment(path, segmentStart, segmentEnd, rebuilt, occupied);
                segmentStart = segmentEnd;
                continue;
            }

            Vector3Int lateral = GetPerpendicularDirections(direction)[Random.Range(0, 2)];
            Vector3Int current = rebuilt[rebuilt.Count - 1];
            int progressRemaining = segmentLength;
            while (progressRemaining > 0)
            {
                int straightProgress = Mathf.Min(progressRemaining, Random.Range(minChunk, maxChunk + 1));
                if (progressRemaining > threshold)
                {
                    straightProgress = Mathf.Min(straightProgress, progressRemaining - 1);
                }

                for (int step = 0; step < straightProgress; step++)
                {
                    current += direction;
                    rebuilt.Add(current);
                    occupied.Add(current);
                }

                progressRemaining -= straightProgress;
                if (progressRemaining <= 1)
                {
                    continue;
                }

                if (TryAppendRiverWiggle(terrainGrid, rebuilt, occupied, direction, lateral, riverType, ref current))
                {
                    progressRemaining -= 1;
                    lateral *= -1;
                }
            }

            segmentStart = segmentEnd;
        }

        return rebuilt;
    }

    void AppendOriginalSegment(
        List<Vector3Int> originalPath,
        int segmentStart,
        int segmentEnd,
        List<Vector3Int> rebuilt,
        HashSet<Vector3Int> occupied)
    {
        for (int i = segmentStart + 1; i <= segmentEnd; i++)
        {
            Vector3Int cell = originalPath[i];
            if (occupied.Add(cell))
            {
                rebuilt.Add(cell);
            }
        }
    }

    bool TryAppendRiverWiggle(
        TerrainTypeGrid terrainGrid,
        List<Vector3Int> rebuilt,
        HashSet<Vector3Int> occupied,
        Vector3Int direction,
        Vector3Int lateral,
        TerrainType riverType,
        ref Vector3Int current)
    {
        Vector3Int sideCell = current + lateral;
        Vector3Int forwardCell = sideCell + direction;
        Vector3Int returnCell = forwardCell - lateral;
        if (!CanUseRiverWiggleCell(terrainGrid, sideCell, occupied, riverType)
            || !CanUseRiverWiggleCell(terrainGrid, forwardCell, occupied, riverType)
            || !CanUseRiverWiggleCell(terrainGrid, returnCell, occupied, riverType))
        {
            return false;
        }

        rebuilt.Add(sideCell);
        rebuilt.Add(forwardCell);
        rebuilt.Add(returnCell);
        occupied.Add(sideCell);
        occupied.Add(forwardCell);
        occupied.Add(returnCell);
        current = returnCell;
        return true;
    }

    bool CanUseRiverWiggleCell(TerrainTypeGrid terrainGrid, Vector3Int cell, HashSet<Vector3Int> occupied, TerrainType riverType)
    {
        if (!terrainGrid.Contains(cell) || occupied.Contains(cell))
        {
            return false;
        }

        TerrainType terrain = terrainGrid.Get(cell);
        return terrain == TerrainType.Land || terrain == riverType;
    }

    List<Vector3Int> TryBuildOrganicRiverPath(
        TerrainTypeGrid terrainGrid,
        TerrainType riverType,
        int sourceMargin,
        List<Vector3Int> mergeTargets = null,
        Vector3Int? explicitStart = null,
        EdgeSide? forcedTargetSide = null)
    {
        int retries = riverType == TerrainType.WideRiver ? RiverBuildAttemptBudget * 2 : RiverBuildAttemptBudget;
        for (int i = 0; i < retries; i++)
        {
            List<Vector3Int> path = BuildOrganicRiverPath(
                terrainGrid,
                riverType,
                sourceMargin,
                mergeTargets,
                explicitStart,
                forcedTargetSide);
            if (path != null && path.Count >= 2)
            {
                return path;
            }
        }

        return null;
    }

    List<Vector3Int> BuildGuaranteedRiverPath(
        TerrainTypeGrid terrainGrid,
        TerrainType riverType,
        int sourceMargin,
        EdgeSide coastSide,
        List<Vector3Int> mergeTargets,
        Vector3Int? explicitStart)
    {
        Vector3Int start = explicitStart ?? (riverType == TerrainType.WideRiver
            ? GetRandomLandCellOnStartLine(
                terrainGrid,
                GetOppositeEdgeSide(coastSide),
                sourceMargin,
                riverType)
            : GetRandomRiverSourceCell(terrainGrid, riverType, sourceMargin, coastSide, mergeTargets));

        if (!terrainGrid.Contains(start))
        {
            return null;
        }

        var path = new List<Vector3Int> { start };
        var visited = new HashSet<Vector3Int> { start };
        Vector3Int current = start;
        Vector3Int previousDirection = Vector3Int.zero;
        int straightRunLength = 0;
        int lateralBias = Random.value < 0.5f ? -1 : 1;
        Vector3Int preferredWideDirection = riverType == TerrainType.WideRiver && mergeTargets == null
            ? GetPreferredWideSweepDirection(coastSide, lateralBias)
            : Vector3Int.zero;
        int preferredWideRunRemaining = riverType == TerrainType.WideRiver && mergeTargets == null
            ? Random.Range(8, 16)
            : 0;
        float noiseOffsetX = Random.value * 1000f;
        float noiseOffsetY = Random.value * 1000f;
        int safety = terrainGrid.Width * terrainGrid.Height * 4;

        if (!explicitStart.HasValue)
        {
            Vector3Int firstDirection = GetDirectionForEdgeSide(coastSide);
            Vector3Int firstStep = current + firstDirection;
            if (IsValidOrganicRiverCell(terrainGrid, firstStep, current, riverType, visited, mergeTargets))
            {
                current = firstStep;
                visited.Add(current);
                path.Add(current);
                previousDirection = firstDirection;
                straightRunLength = 1;
            }
        }

        while (safety-- > 0)
        {
            if (IsRiverTerminated(terrainGrid, current, riverType, mergeTargets))
            {
                return path;
            }

            Vector3Int targetPoint = mergeTargets != null
                ? GetNearestRiverTargetCell(current, mergeTargets)
                : TryGetNearbyRiverTerminationTarget(terrainGrid, current, riverType, visited, out Vector3Int nearbyRiverTarget)
                    ? nearbyRiverTarget
                : start + (GetDirectionForEdgeSide(coastSide) * Mathf.Max(6, Mathf.Max(terrainGrid.Width, terrainGrid.Height) / 4));

            List<Vector3Int> candidates = GetOrderedOrganicRiverStepCandidates(
                terrainGrid,
                current,
                start,
                targetPoint,
                coastSide,
                previousDirection,
                visited,
                riverType,
                straightRunLength,
                lateralBias,
                preferredWideDirection,
                noiseOffsetX,
                noiseOffsetY,
                mergeTargets);

            Vector3Int? chosen = null;
            foreach (Vector3Int candidate in candidates)
            {
                if (IsValidOrganicRiverCell(terrainGrid, candidate, current, riverType, visited, mergeTargets))
                {
                    chosen = candidate;
                    break;
                }
            }

            if (!chosen.HasValue)
            {
                chosen = GetForcedRiverContinuationStep(terrainGrid, current, coastSide, riverType, visited, mergeTargets);
                if (!chosen.HasValue)
                {
                    break;
                }
            }

            Vector3Int direction = chosen.Value - current;
            if (previousDirection != Vector3Int.zero && direction != previousDirection)
            {
                straightRunLength = 1;
                if (Random.value < 0.7f)
                {
                    lateralBias *= -1;
                }
            }
            else
            {
                straightRunLength++;
            }

            previousDirection = direction;
            current = chosen.Value;
            visited.Add(current);
            path.Add(current);

            UpdateWideRiverPreferredDirection(
                riverType,
                mergeTargets,
                coastSide,
                ref lateralBias,
                ref preferredWideDirection,
                ref preferredWideRunRemaining);
        }

        ForceRiverTerminationPath(terrainGrid, path, coastSide, riverType, visited, mergeTargets);
        return IsRiverTerminated(terrainGrid, path[path.Count - 1], riverType, mergeTargets) && path.Count >= 2 ? path : null;
    }

    Vector3Int? GetForcedRiverContinuationStep(
        TerrainTypeGrid terrainGrid,
        Vector3Int current,
        EdgeSide coastSide,
        TerrainType riverType,
        HashSet<Vector3Int> visited,
        List<Vector3Int> mergeTargets)
    {
        var directions = new List<Vector3Int> { GetDirectionForEdgeSide(coastSide) };
        directions.AddRange(GetPerpendicularDirections(GetDirectionForEdgeSide(coastSide)));
        directions.Add(-GetDirectionForEdgeSide(coastSide));

        if (mergeTargets != null)
        {
            directions.Sort((a, b) =>
            {
                int aDistance = GetNearestRiverTargetDistance(current + a, mergeTargets);
                int bDistance = GetNearestRiverTargetDistance(current + b, mergeTargets);
                return aDistance.CompareTo(bDistance);
            });
        }

        foreach (Vector3Int direction in directions)
        {
            Vector3Int candidate = current + direction;
            if (IsValidOrganicRiverCell(terrainGrid, candidate, current, riverType, visited, mergeTargets))
            {
                return candidate;
            }
        }

        return null;
    }

    void ForceRiverTerminationPath(
        TerrainTypeGrid terrainGrid,
        List<Vector3Int> path,
        EdgeSide coastSide,
        TerrainType riverType,
        HashSet<Vector3Int> visited,
        List<Vector3Int> mergeTargets)
    {
        int safety = terrainGrid.Width + terrainGrid.Height;
        while (safety-- > 0)
        {
            Vector3Int current = path[path.Count - 1];
            if (IsRiverTerminated(terrainGrid, current, riverType, mergeTargets))
            {
                return;
            }

            Vector3Int? next = GetForcedTerminationStep(terrainGrid, current, coastSide, riverType, visited, mergeTargets);
            if (!next.HasValue)
            {
                return;
            }

            visited.Add(next.Value);
            path.Add(next.Value);
        }
    }

    Vector3Int? GetForcedTerminationStep(
        TerrainTypeGrid terrainGrid,
        Vector3Int current,
        EdgeSide coastSide,
        TerrainType riverType,
        HashSet<Vector3Int> visited,
        List<Vector3Int> mergeTargets)
    {
        var directions = new List<Vector3Int>();
        if (mergeTargets != null)
        {
            Vector3Int target = GetNearestRiverTargetCell(current, mergeTargets);
            Vector3Int primary = GetPrimaryDirectionTowardTarget(current, target);
            if (primary != Vector3Int.zero)
            {
                directions.Add(primary);
                directions.AddRange(GetPerpendicularDirections(primary));
                directions.Add(-primary);
            }
        }
        else
        {
            Vector3Int towardNearestEdge = GetDirectionTowardNearestEdge(terrainGrid, current);
            directions.Add(towardNearestEdge);
            directions.AddRange(GetPerpendicularDirections(towardNearestEdge));
            directions.Add(-towardNearestEdge);
        }

        foreach (Vector3Int direction in directions)
        {
            Vector3Int candidate = current + direction;
            if (IsValidOrganicRiverCell(terrainGrid, candidate, current, riverType, visited, mergeTargets))
            {
                return candidate;
            }
        }

        return GetForcedRiverContinuationStep(terrainGrid, current, coastSide, riverType, visited, mergeTargets);
    }

    Vector3Int GetDirectionTowardNearestEdge(TerrainTypeGrid terrainGrid, Vector3Int current)
    {
        int distanceLeft = current.x - terrainGrid.Origin.x;
        int distanceRight = (terrainGrid.Origin.x + terrainGrid.Width - 1) - current.x;
        int distanceBottom = current.y - terrainGrid.Origin.y;
        int distanceTop = (terrainGrid.Origin.y + terrainGrid.Height - 1) - current.y;
        int minDistance = Mathf.Min(distanceLeft, distanceRight, distanceBottom, distanceTop);
        if (minDistance == distanceLeft) return Vector3Int.left;
        if (minDistance == distanceRight) return Vector3Int.right;
        if (minDistance == distanceBottom) return Vector3Int.down;
        return Vector3Int.up;
    }

    List<Vector3Int> BuildOrganicRiverPath(
        TerrainTypeGrid terrainGrid,
        TerrainType riverType,
        int sourceMargin,
        List<Vector3Int> mergeTargets,
        Vector3Int? explicitStart,
        EdgeSide? forcedTargetSide)
    {
        EdgeSide targetSide = forcedTargetSide ?? PickRiverExitSide(terrainGrid);
        Vector3Int start = explicitStart ?? GetRandomRiverSourceCell(terrainGrid, riverType, sourceMargin, targetSide, mergeTargets);
        if (riverType == TerrainType.WideRiver && mergeTargets == null && !explicitStart.HasValue)
        {
            start = GetRandomLandCellOnStartLine(terrainGrid, GetOppositeEdgeSide(targetSide), sourceMargin, riverType);
        }

        int directDistance = mergeTargets != null
            ? GetNearestRiverTargetDistance(start, mergeTargets)
            : (targetSide == EdgeSide.Left || targetSide == EdgeSide.Right ? terrainGrid.Width : terrainGrid.Height);
        int minStraightRun = riverType == TerrainType.ThinRiver ? ThinRiverMinStraightRun : WideRiverMinStraightRun;
        int preferredCompletionLength = mergeTargets != null
            ? Mathf.Max(8, directDistance / 2)
            : Mathf.Max(riverType == TerrainType.WideRiver ? 12 : 8, directDistance / 3);
        int softStepBudget = mergeTargets != null
            ? Mathf.Max(preferredCompletionLength + 18, directDistance + 8)
            : Mathf.Max(preferredCompletionLength + 24, directDistance + 12);
        Vector3Int current = start;
        var path = new List<Vector3Int> { current };
        var visited = new HashSet<Vector3Int> { current };
        Vector3Int previousDirection = Vector3Int.zero;
        int straightRunLength = 0;
        int lateralBias = Random.value < 0.5f ? -1 : 1;
        int meanderRunRemaining = riverType == TerrainType.WideRiver ? Random.Range(10, 20) : Random.Range(5, 11);
        Vector3Int preferredWideDirection = riverType == TerrainType.WideRiver && mergeTargets == null
            ? GetPreferredWideSweepDirection(targetSide, lateralBias)
            : Vector3Int.zero;
        int preferredWideRunRemaining = riverType == TerrainType.WideRiver && mergeTargets == null
            ? Random.Range(8, 16)
            : 0;
        float noiseOffsetX = Random.value * 1000f;
        float noiseOffsetY = Random.value * 1000f;
        int safety = terrainGrid.Width * terrainGrid.Height * 4;

        if (mergeTargets == null)
        {
            Vector3Int firstDirection = GetDirectionForEdgeSide(targetSide);
            Vector3Int firstStep = current + firstDirection;
            if (!IsValidOrganicRiverCell(terrainGrid, firstStep, current, riverType, visited, mergeTargets))
            {
                return null;
            }

            current = firstStep;
            visited.Add(current);
            path.Add(current);
            previousDirection = firstDirection;
            straightRunLength = 1;
        }

        while (safety-- > 0)
        {
            if (IsRiverTerminated(terrainGrid, current, riverType, mergeTargets))
            {
                return path;
            }

            Vector3Int targetPoint = mergeTargets != null
                ? GetNearestRiverTargetCell(current, mergeTargets)
                : TryGetNearbyRiverTerminationTarget(terrainGrid, current, riverType, visited, out Vector3Int nearbyRiverTarget)
                    ? nearbyRiverTarget
                : start + (GetDirectionForEdgeSide(targetSide) * Mathf.Max(6, directDistance / 4));

            List<Vector3Int> candidates = GetOrderedOrganicRiverStepCandidates(
                terrainGrid,
                current,
                start,
                targetPoint,
                targetSide,
                previousDirection,
                visited,
                riverType,
                straightRunLength,
                lateralBias,
                preferredWideDirection,
                noiseOffsetX,
                noiseOffsetY,
                mergeTargets);

            bool moved = false;
            foreach (Vector3Int next in candidates)
            {
                if (!IsValidOrganicRiverCell(terrainGrid, next, current, riverType, visited, mergeTargets))
                {
                    continue;
                }

                Vector3Int direction = next - current;
                if (previousDirection != Vector3Int.zero && direction != previousDirection)
                {
                    straightRunLength = 1;
                    if (Random.value < 0.7f)
                    {
                        lateralBias *= -1;
                    }
                }
                else
                {
                    straightRunLength++;
                }

                previousDirection = direction;
                current = next;
                visited.Add(current);
                path.Add(current);
                moved = true;

                meanderRunRemaining--;
                if (meanderRunRemaining <= 0)
                {
                    meanderRunRemaining = riverType == TerrainType.WideRiver ? Random.Range(10, 20) : Random.Range(5, 11);
                    lateralBias = riverType == TerrainType.WideRiver
                        ? -lateralBias
                        : (Random.value < 0.5f ? -1 : 1);
                }

                UpdateWideRiverPreferredDirection(
                    riverType,
                    mergeTargets,
                    targetSide,
                    ref lateralBias,
                    ref preferredWideDirection,
                    ref preferredWideRunRemaining);

                break;
            }

            if (!moved)
            {
                break;
            }

            if (path.Count >= softStepBudget)
            {
                return IsRiverTerminated(terrainGrid, current, riverType, mergeTargets) ? path : null;
            }
        }

        return IsRiverTerminated(terrainGrid, current, riverType, mergeTargets) ? path : null;
    }

    bool HasFlatWaterTermination(TerrainTypeGrid terrainGrid, Vector3Int cell)
    {
        return IsValidRiverMouthCell(terrainGrid, cell, EdgeSide.Top)
            || IsValidRiverMouthCell(terrainGrid, cell, EdgeSide.Right)
            || IsValidRiverMouthCell(terrainGrid, cell, EdgeSide.Bottom)
            || IsValidRiverMouthCell(terrainGrid, cell, EdgeSide.Left);
    }

    bool IsRiverTerminated(
        TerrainTypeGrid terrainGrid,
        Vector3Int cell,
        TerrainType riverType,
        List<Vector3Int> mergeTargets)
    {
        if (mergeTargets != null && IsOnWideRiverMergeTarget(cell, mergeTargets))
        {
            return true;
        }

        if (mergeTargets != null)
        {
            return false;
        }

        if (IsOnEdge(terrainGrid, cell))
        {
            return true;
        }

        if (riverType == TerrainType.WideRiver && terrainGrid.Get(cell) == TerrainType.WideRiver)
        {
            return true;
        }

        if (riverType == TerrainType.ThinRiver && ShouldThinRiverTerminate(terrainGrid, cell))
        {
            return true;
        }

        return HasFlatWaterTermination(terrainGrid, cell);
    }

    bool IsAdjacentToAnyWaterOrRiver(TerrainTypeGrid terrainGrid, Vector3Int cell)
    {
        Vector3Int[] directions = { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };
        foreach (Vector3Int direction in directions)
        {
            TerrainType neighbor = terrainGrid.Get(cell + direction);
            if (neighbor == TerrainType.CoastWater || IsRiverTerrain(neighbor))
            {
                return true;
            }
        }

        return false;
    }

    bool ShouldThinRiverTerminate(TerrainTypeGrid terrainGrid, Vector3Int cell)
    {
        if (IsAdjacentToAnyWaterOrRiver(terrainGrid, cell))
        {
            return true;
        }

        int minSeparation = waterSettings != null ? Mathf.Max(0, waterSettings.minRiverSeparationTiles) : 0;
        if (minSeparation <= 0)
        {
            return false;
        }

        for (int offsetY = -minSeparation; offsetY <= minSeparation; offsetY++)
        {
            for (int offsetX = -minSeparation; offsetX <= minSeparation; offsetX++)
            {
                int manhattanDistance = Mathf.Abs(offsetX) + Mathf.Abs(offsetY);
                if (manhattanDistance == 0 || manhattanDistance > minSeparation)
                {
                    continue;
                }

                Vector3Int neighbor = cell + new Vector3Int(offsetX, offsetY, 0);
                if (!terrainGrid.Contains(neighbor))
                {
                    continue;
                }

                if (IsRiverTerrain(terrainGrid.Get(neighbor)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    bool TryGetNearbyRiverTerminationTarget(
        TerrainTypeGrid terrainGrid,
        Vector3Int cell,
        TerrainType riverType,
        HashSet<Vector3Int> visited,
        out Vector3Int targetCell)
    {
        int minSeparation = waterSettings != null ? Mathf.Max(0, waterSettings.minRiverSeparationTiles) : 0;
        if (minSeparation <= 0)
        {
            targetCell = Vector3Int.zero;
            return false;
        }

        int bestDistance = int.MaxValue;
        Vector3Int bestTarget = Vector3Int.zero;
        for (int offsetY = -minSeparation; offsetY <= minSeparation; offsetY++)
        {
            for (int offsetX = -minSeparation; offsetX <= minSeparation; offsetX++)
            {
                int manhattanDistance = Mathf.Abs(offsetX) + Mathf.Abs(offsetY);
                if (manhattanDistance == 0 || manhattanDistance > minSeparation)
                {
                    continue;
                }

                Vector3Int neighbor = cell + new Vector3Int(offsetX, offsetY, 0);
                if (!terrainGrid.Contains(neighbor) || visited.Contains(neighbor))
                {
                    continue;
                }

                TerrainType neighborTerrain = terrainGrid.Get(neighbor);
                if (!IsRiverTerrain(neighborTerrain))
                {
                    continue;
                }

                if (manhattanDistance < bestDistance)
                {
                    bestDistance = manhattanDistance;
                    bestTarget = neighbor;
                }
            }
        }

        if (bestDistance != int.MaxValue)
        {
            targetCell = bestTarget;
            return true;
        }

        targetCell = Vector3Int.zero;
        return false;
    }

    List<Vector3Int> FinalizeThinRiverPath(TerrainTypeGrid terrainGrid, List<Vector3Int> path)
    {
        if (path == null || path.Count == 0)
        {
            return path;
        }

        Vector3Int endpoint = path[path.Count - 1];
        if (!ShouldThinRiverTerminate(terrainGrid, endpoint))
        {
            return path;
        }

        int trimCount = waterSettings != null ? Mathf.Max(0, waterSettings.minRiverSeparationTiles) : 0;
        int keepCount = Mathf.Max(1, path.Count - trimCount);
        return path.GetRange(0, keepCount);
    }

    List<Vector3Int> SimplifyRiverNoise(List<Vector3Int> path, TerrainType riverType)
    {
        if (path == null || path.Count < 5)
        {
            return path;
        }

        var simplified = new List<Vector3Int> { path[0] };
        for (int i = 1; i < path.Count - 1; i++)
        {
            Vector3Int previous = path[i - 1];
            Vector3Int current = path[i];
            Vector3Int next = path[i + 1];
            Vector3Int incoming = current - previous;
            Vector3Int outgoing = next - current;

            bool isTinyZigZag = i < path.Count - 2
                && incoming == -outgoing
                && (current.x != previous.x || current.y != previous.y);
            if (isTinyZigZag)
            {
                continue;
            }

            simplified.Add(current);
        }

        simplified.Add(path[path.Count - 1]);
        return DeduplicateSequentialCells(simplified);
    }

    List<Vector3Int> GetOrderedOrganicRiverStepCandidates(
        TerrainTypeGrid terrainGrid,
        Vector3Int current,
        Vector3Int start,
        Vector3Int targetPoint,
        EdgeSide targetSide,
        Vector3Int previousDirection,
        HashSet<Vector3Int> visited,
        TerrainType riverType,
        int straightRunLength,
        int lateralBias,
        Vector3Int preferredWideDirection,
        float noiseOffsetX,
        float noiseOffsetY,
        List<Vector3Int> mergeTargets)
    {
        var candidates = new List<Vector3Int>
        {
            current + Vector3Int.up,
            current + Vector3Int.right,
            current + Vector3Int.down,
            current + Vector3Int.left,
        };

        var scored = new List<(Vector3Int cell, int score)>(candidates.Count);
        foreach (Vector3Int candidate in candidates)
        {
            int score = ScoreOrganicRiverCandidate(
                terrainGrid, candidate, current, start, targetPoint, targetSide, previousDirection, visited, riverType,
                straightRunLength, lateralBias, preferredWideDirection, noiseOffsetX, noiseOffsetY, mergeTargets);
            scored.Add((candidate, score));
        }

        var ordered = new List<Vector3Int>(candidates.Count);
        while (scored.Count > 0)
        {
            int totalWeight = 0;
            for (int i = 0; i < scored.Count; i++)
            {
                totalWeight += GetOrganicRiverSelectionWeight(scored[i].score);
            }

            if (totalWeight <= 0)
            {
                ordered.Add(scored[0].cell);
                scored.RemoveAt(0);
                continue;
            }

            int roll = Random.Range(0, totalWeight);
            int cumulative = 0;
            for (int i = 0; i < scored.Count; i++)
            {
                cumulative += GetOrganicRiverSelectionWeight(scored[i].score);
                if (roll >= cumulative)
                {
                    continue;
                }

                ordered.Add(scored[i].cell);
                scored.RemoveAt(i);
                break;
            }
        }

        return ordered;
    }

    int ScoreOrganicRiverCandidate(
        TerrainTypeGrid terrainGrid,
        Vector3Int candidate,
        Vector3Int current,
        Vector3Int start,
        Vector3Int targetPoint,
        EdgeSide targetSide,
        Vector3Int previousDirection,
        HashSet<Vector3Int> visited,
        TerrainType riverType,
        int straightRunLength,
        int lateralBias,
        Vector3Int preferredWideDirection,
        float noiseOffsetX,
        float noiseOffsetY,
        List<Vector3Int> mergeTargets)
    {
        if (!terrainGrid.Contains(candidate))
        {
            return int.MaxValue;
        }

        int candidateDistance = Mathf.Abs(targetPoint.x - candidate.x) + Mathf.Abs(targetPoint.y - candidate.y);
        int currentDistance = Mathf.Abs(targetPoint.x - current.x) + Mathf.Abs(targetPoint.y - current.y);
        int candidateDistanceFromSource = Mathf.Abs(candidate.x - start.x) + Mathf.Abs(candidate.y - start.y);
        int currentDistanceFromSource = Mathf.Abs(current.x - start.x) + Mathf.Abs(current.y - start.y);
        if (candidateDistanceFromSource < currentDistanceFromSource)
        {
            return int.MaxValue;
        }

        int distanceWeight = riverType == TerrainType.WideRiver ? 2 : 8;
        int progressWeight = riverType == TerrainType.WideRiver ? 2 : 10;
        int score = candidateDistance * distanceWeight;
        score -= (currentDistance - candidateDistance) * progressWeight;
        if (candidateDistanceFromSource > currentDistanceFromSource)
        {
            score -= riverType == TerrainType.WideRiver ? 18 : 10;
        }

        int minStraightRun = riverType == TerrainType.ThinRiver ? ThinRiverMinStraightRun : WideRiverMinStraightRun;
        int idealStraightRun = riverType == TerrainType.ThinRiver ? ThinRiverIdealStraightRun : WideRiverIdealStraightRun;

        if (visited.Contains(candidate))
        {
            score += 5000;
        }

        TerrainType existing = terrainGrid.Get(candidate);
        if (existing != TerrainType.Land && existing != riverType)
        {
            score += 5000;
        }

        bool mergingWideRiver = mergeTargets != null && riverType == TerrainType.WideRiver && existing == TerrainType.WideRiver;
        if (mergingWideRiver)
        {
            score -= 500;
        }

        if (mergeTargets == null)
        {
            bool onAnyEdge = IsOnEdge(terrainGrid, candidate);
            bool atRiverOutlet = IsAtRiverOutlet(terrainGrid, candidate, targetSide);
            if (onAnyEdge && !atRiverOutlet)
            {
                score += 3000;
            }
        }

        Vector3Int direction = candidate - current;
        Vector3Int coastDirection = GetDirectionForEdgeSide(targetSide);
        if (previousDirection != Vector3Int.zero)
        {
            if (direction == previousDirection)
            {
                if (straightRunLength < minStraightRun)
                {
                    score -= riverType == TerrainType.WideRiver ? 36 : 16;
                }
                else
                {
                    score -= riverType == TerrainType.WideRiver ? 8 : 10;
                }
            }
            else if (direction == -previousDirection)
            {
                score += 4000;
            }
            else
            {
                score += riverType == TerrainType.WideRiver ? 2 : 8;
            }
        }
        if (previousDirection != Vector3Int.zero && direction == previousDirection)
        {
            if (straightRunLength >= idealStraightRun)
            {
                score += riverType == TerrainType.WideRiver ? 90 : 45;
            }
            else if (straightRunLength >= idealStraightRun - 2)
            {
                score += riverType == TerrainType.WideRiver ? 36 : 18;
            }
        }

        if (previousDirection != Vector3Int.zero && direction != previousDirection)
        {
            if (straightRunLength < minStraightRun)
            {
                score += riverType == TerrainType.WideRiver ? 520 : 180;
            }
            else if (straightRunLength >= idealStraightRun)
            {
                score -= riverType == TerrainType.WideRiver ? 80 : 36;
            }

            if (riverType == TerrainType.WideRiver)
            {
                score -= 42;
            }
        }

        if (riverType == TerrainType.WideRiver && mergeTargets == null && preferredWideDirection != Vector3Int.zero)
        {
            if (direction == preferredWideDirection)
            {
                score -= preferredWideDirection == coastDirection ? 120 : 220;
            }
            else if (direction == -preferredWideDirection)
            {
                score += 420;
            }
            else if (preferredWideDirection != coastDirection && direction == coastDirection)
            {
                score += 110;
            }
        }

        Vector3Int primaryDirection = GetPrimaryDirectionTowardTarget(current, targetPoint);
        if (direction == primaryDirection)
        {
            score -= riverType == TerrainType.WideRiver ? 6 : 14;
        }
        else
        {
            int preferredLateral = GetLateralBias(direction, primaryDirection);
            if (preferredLateral == lateralBias)
            {
                score -= riverType == TerrainType.WideRiver ? 96 : 8;
            }
            else if (preferredLateral != 0)
            {
                score += riverType == TerrainType.WideRiver ? 48 : 6;
            }
        }

        float noise = Mathf.PerlinNoise((candidate.x + noiseOffsetX) * 0.08f, (candidate.y + noiseOffsetY) * 0.08f);
        float noiseAmplitude = riverType == TerrainType.WideRiver ? 20f : 8f;
        score += Mathf.RoundToInt((0.5f - noise) * noiseAmplitude);

        if (TouchesExistingRiverNeighbor(terrainGrid, candidate, current, riverType))
        {
            score += riverType == TerrainType.ThinRiver ? 2000 : 0;
        }

        if (riverType == TerrainType.ThinRiver && IsMovingAwayFromTargetSide(candidate, current, targetSide))
        {
            score += 1000;
        }

        if (riverType == TerrainType.WideRiver && mergeTargets == null)
        {
            if (candidateDistance <= 4)
            {
                if (direction == coastDirection)
                {
                    score -= 120;
                }
                else
                {
                    score += 180;
                }
            }
        }

        return score;
    }

    void UpdateWideRiverPreferredDirection(
        TerrainType riverType,
        List<Vector3Int> mergeTargets,
        EdgeSide targetSide,
        ref int lateralBias,
        ref Vector3Int preferredWideDirection,
        ref int preferredWideRunRemaining)
    {
        if (riverType != TerrainType.WideRiver || mergeTargets != null || preferredWideDirection == Vector3Int.zero)
        {
            return;
        }

        preferredWideRunRemaining--;
        if (preferredWideRunRemaining > 0)
        {
            return;
        }

        Vector3Int coastDirection = GetDirectionForEdgeSide(targetSide);
        if (preferredWideDirection == coastDirection)
        {
            lateralBias *= -1;
            preferredWideDirection = GetPreferredWideSweepDirection(targetSide, lateralBias);
            preferredWideRunRemaining = Random.Range(8, 16);
            return;
        }

        preferredWideDirection = coastDirection;
        preferredWideRunRemaining = Random.Range(2, 5);
    }

    Vector3Int GetPreferredWideSweepDirection(EdgeSide targetSide, int lateralBias)
    {
        Vector3Int coastDirection = GetDirectionForEdgeSide(targetSide);
        Vector3Int[] perpendiculars = GetPerpendicularDirections(coastDirection);
        foreach (Vector3Int perpendicular in perpendiculars)
        {
            if (GetLateralBias(perpendicular, coastDirection) == lateralBias)
            {
                return perpendicular;
            }
        }

        return perpendiculars[0];
    }

    int GetOrganicRiverSelectionWeight(int score)
    {
        if (score == int.MaxValue)
        {
            return 0;
        }

        int clampedScore = Mathf.Clamp(score, -400, 900);
        return Mathf.Clamp(950 - clampedScore, 1, 2000);
    }

    EdgeSide PickRiverExitSide(TerrainTypeGrid terrainGrid)
    {
        int bottomCount = CountCoastWaterOnEdge(terrainGrid, EdgeSide.Bottom);
        int rightCount = CountCoastWaterOnEdge(terrainGrid, EdgeSide.Right);
        int topCount = CountCoastWaterOnEdge(terrainGrid, EdgeSide.Top);
        int leftCount = CountCoastWaterOnEdge(terrainGrid, EdgeSide.Left);

        int bestCount = 0;
        EdgeSide bestSide = EdgeSide.Bottom;
        if (bottomCount > bestCount)
        {
            bestCount = bottomCount;
            bestSide = EdgeSide.Bottom;
        }

        if (rightCount > bestCount)
        {
            bestCount = rightCount;
            bestSide = EdgeSide.Right;
        }

        if (topCount > bestCount)
        {
            bestCount = topCount;
            bestSide = EdgeSide.Top;
        }

        if (leftCount > bestCount)
        {
            bestCount = leftCount;
            bestSide = EdgeSide.Left;
        }

        if (bestCount > 0)
        {
            return bestSide;
        }

        return (EdgeSide)Random.Range(0, 4);
    }

    int CountCoastWaterOnEdge(TerrainTypeGrid terrainGrid, EdgeSide side)
    {
        int count = 0;
        switch (side)
        {
            case EdgeSide.Bottom:
                for (int x = terrainGrid.Origin.x; x < terrainGrid.Origin.x + terrainGrid.Width; x++)
                {
                    if (terrainGrid.Get(new Vector3Int(x, terrainGrid.Origin.y, 0)) == TerrainType.CoastWater)
                    {
                        count++;
                    }
                }

                break;
            case EdgeSide.Right:
                for (int y = terrainGrid.Origin.y; y < terrainGrid.Origin.y + terrainGrid.Height; y++)
                {
                    if (terrainGrid.Get(new Vector3Int(terrainGrid.Origin.x + terrainGrid.Width - 1, y, 0)) == TerrainType.CoastWater)
                    {
                        count++;
                    }
                }

                break;
            case EdgeSide.Top:
                for (int x = terrainGrid.Origin.x; x < terrainGrid.Origin.x + terrainGrid.Width; x++)
                {
                    if (terrainGrid.Get(new Vector3Int(x, terrainGrid.Origin.y + terrainGrid.Height - 1, 0)) == TerrainType.CoastWater)
                    {
                        count++;
                    }
                }

                break;
            case EdgeSide.Left:
                for (int y = terrainGrid.Origin.y; y < terrainGrid.Origin.y + terrainGrid.Height; y++)
                {
                    if (terrainGrid.Get(new Vector3Int(terrainGrid.Origin.x, y, 0)) == TerrainType.CoastWater)
                    {
                        count++;
                    }
                }

                break;
        }

        return count;
    }

    Vector3Int GetRandomRiverSourceCell(
        TerrainTypeGrid terrainGrid,
        TerrainType riverType,
        int sourceMargin,
        EdgeSide targetSide,
        List<Vector3Int> mergeTargets)
    {
        int retries = RiverSourceAttemptBudget;
        int minimumDistanceFromTarget = Mathf.Max(terrainGrid.Width, terrainGrid.Height) / 3;
        if (targetSide == EdgeSide.Top || targetSide == EdgeSide.Bottom)
        {
            minimumDistanceFromTarget = terrainGrid.Height / 3;
        }
        else
        {
            minimumDistanceFromTarget = terrainGrid.Width / 3;
        }

        for (int attempt = 0; attempt < retries; attempt++)
        {
            Vector3Int candidate = GetRandomInteriorCell(terrainGrid, sourceMargin);
            if (terrainGrid.Get(candidate) != TerrainType.Land)
            {
                continue;
            }

            if (riverType == TerrainType.ThinRiver && IsTooCloseToAnyRiverForThinStart(terrainGrid, candidate))
            {
                continue;
            }

            if (mergeTargets != null)
            {
                if (GetNearestRiverTargetDistance(candidate, mergeTargets) < minimumDistanceFromTarget)
                {
                    continue;
                }
            }
            else if (GetDistanceToTargetEdge(terrainGrid, candidate, targetSide) < minimumDistanceFromTarget
                || !IsInOppositeSourceBand(terrainGrid, candidate, targetSide))
            {
                continue;
            }

            return candidate;
        }

        for (int attempt = 0; attempt < retries; attempt++)
        {
            Vector3Int candidate = GetRandomInteriorCell(terrainGrid, sourceMargin);
            if (terrainGrid.Get(candidate) == TerrainType.Land
                && IsInOppositeSourceBand(terrainGrid, candidate, targetSide)
                && !(riverType == TerrainType.ThinRiver && IsTooCloseToAnyRiverForThinStart(terrainGrid, candidate)))
            {
                return candidate;
            }
        }

        if (riverType == TerrainType.ThinRiver)
        {
            return new Vector3Int(int.MinValue, int.MinValue, 0);
        }

        return GetRandomInteriorCell(terrainGrid, sourceMargin);
    }

    bool IsTooCloseToAnyRiverForThinStart(TerrainTypeGrid terrainGrid, Vector3Int cell)
    {
        int minSeparation = waterSettings != null ? Mathf.Max(0, waterSettings.minRiverSeparationTiles) : 0;
        if (minSeparation <= 0)
        {
            return false;
        }

        for (int offsetY = -minSeparation; offsetY <= minSeparation; offsetY++)
        {
            for (int offsetX = -minSeparation; offsetX <= minSeparation; offsetX++)
            {
                int manhattanDistance = Mathf.Abs(offsetX) + Mathf.Abs(offsetY);
                if (manhattanDistance > minSeparation)
                {
                    continue;
                }

                Vector3Int neighbor = cell + new Vector3Int(offsetX, offsetY, 0);
                if (!terrainGrid.Contains(neighbor))
                {
                    continue;
                }

                if (IsRiverTerrain(terrainGrid.Get(neighbor)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    bool IsOnWideRiverMergeTarget(Vector3Int cell, List<Vector3Int> mergeTargets)
    {
        if (mergeTargets == null)
        {
            return false;
        }

        foreach (Vector3Int target in mergeTargets)
        {
            if (cell == target)
            {
                return true;
            }
        }

        return false;
    }

    Vector3Int GetNearestRiverTargetCell(Vector3Int current, List<Vector3Int> mergeTargets)
    {
        Vector3Int best = current;
        int bestDistance = int.MaxValue;
        foreach (Vector3Int target in mergeTargets)
        {
            int distance = Mathf.Abs(target.x - current.x) + Mathf.Abs(target.y - current.y);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = target;
            }
        }

        return best;
    }

    int GetNearestRiverTargetDistance(Vector3Int current, List<Vector3Int> mergeTargets)
    {
        int bestDistance = int.MaxValue;
        foreach (Vector3Int target in mergeTargets)
        {
            int distance = Mathf.Abs(target.x - current.x) + Mathf.Abs(target.y - current.y);
            if (distance < bestDistance)
            {
                bestDistance = distance;
            }
        }

        return bestDistance;
    }

    bool IsInOppositeSourceBand(TerrainTypeGrid terrainGrid, Vector3Int cell, EdgeSide targetSide)
    {
        float horizontalT = Mathf.InverseLerp(terrainGrid.Origin.x, terrainGrid.Origin.x + terrainGrid.Width - 1, cell.x);
        float verticalT = Mathf.InverseLerp(terrainGrid.Origin.y, terrainGrid.Origin.y + terrainGrid.Height - 1, cell.y);

        switch (targetSide)
        {
            case EdgeSide.Left:
                return horizontalT >= 0.6f;
            case EdgeSide.Right:
                return horizontalT <= 0.4f;
            case EdgeSide.Bottom:
                return verticalT >= 0.6f;
            case EdgeSide.Top:
                return verticalT <= 0.4f;
            default:
                return true;
        }
    }

    Vector3Int GetRandomWideRiverBranchJoinCell(List<Vector3Int> mainPath)
    {
        if (mainPath == null || mainPath.Count < 6)
        {
            return mainPath != null && mainPath.Count > 0 ? mainPath[mainPath.Count / 2] : Vector3Int.zero;
        }

        int minIndex = Mathf.Max(1, Mathf.RoundToInt(mainPath.Count * 0.2f));
        int maxIndex = Mathf.Min(mainPath.Count - 2, Mathf.RoundToInt(mainPath.Count * 0.8f));
        return mainPath[Random.Range(minIndex, maxIndex + 1)];
    }

    bool TryGetWideRiverBranchSeedCell(
        TerrainTypeGrid terrainGrid,
        List<Vector3Int> mainPath,
        int joinIndex,
        Vector3Int joinCell,
        out Vector3Int seedCell)
    {
        seedCell = Vector3Int.zero;
        if (mainPath == null || joinIndex <= 0 || joinIndex >= mainPath.Count - 1)
        {
            return false;
        }

        Vector3Int previous = mainPath[joinIndex - 1];
        Vector3Int next = mainPath[joinIndex + 1];
        Vector3Int incoming = joinCell - previous;
        Vector3Int outgoing = next - joinCell;

        if (incoming != outgoing && incoming != -outgoing)
        {
            return false;
        }

        Vector3Int trunkDirection = incoming != Vector3Int.zero ? incoming : outgoing;
        if (trunkDirection == Vector3Int.zero)
        {
            return false;
        }

        Vector3Int[] sideDirections = GetPerpendicularDirections(trunkDirection);
        var candidateDirections = new List<Vector3Int>
        {
            sideDirections[0],
            sideDirections[1],
        };

        for (int i = 0; i < candidateDirections.Count; i++)
        {
            int swapIndex = Random.Range(i, candidateDirections.Count);
            (candidateDirections[i], candidateDirections[swapIndex]) = (candidateDirections[swapIndex], candidateDirections[i]);
        }

        foreach (Vector3Int direction in candidateDirections)
        {
            Vector3Int candidate = joinCell + direction;
            if (!terrainGrid.Contains(candidate))
            {
                continue;
            }

            if (terrainGrid.Get(candidate) != TerrainType.Land)
            {
                continue;
            }

            if (WouldBranchSeedTouchOtherWater(terrainGrid, joinCell, candidate))
            {
                continue;
            }

            seedCell = candidate;
            return true;
        }

        seedCell = Vector3Int.zero;
        return false;
    }

    bool WouldBranchSeedTouchOtherWater(TerrainTypeGrid terrainGrid, Vector3Int joinCell, Vector3Int seedCell)
    {
        Vector3Int[] directions = { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };
        foreach (Vector3Int direction in directions)
        {
            Vector3Int neighbor = seedCell + direction;
            if (!terrainGrid.Contains(neighbor) || neighbor == joinCell)
            {
                continue;
            }

            TerrainType terrain = terrainGrid.Get(neighbor);
            if (terrain == TerrainType.CoastWater || IsRiverTerrain(terrain))
            {
                return true;
            }
        }

        return false;
    }

    bool IsValidOrganicRiverCell(
        TerrainTypeGrid terrainGrid,
        Vector3Int cell,
        Vector3Int current,
        TerrainType riverType,
        HashSet<Vector3Int> visited,
        List<Vector3Int> mergeTargets)
    {
        if (!terrainGrid.Contains(cell) || visited.Contains(cell))
        {
            return false;
        }

        TerrainType existing = terrainGrid.Get(cell);
        bool isMergeCell = mergeTargets != null && riverType == TerrainType.WideRiver && existing == TerrainType.WideRiver;
        if (existing != TerrainType.Land && existing != riverType && !isMergeCell)
        {
            return false;
        }

        if (riverType == TerrainType.ThinRiver && HasThinRiverAdjacencyConflict(terrainGrid, cell, visited))
        {
            return false;
        }

        if (riverType == TerrainType.ThinRiver && IsTooCloseToExistingThinRiver(terrainGrid, cell, current, visited))
        {
            return false;
        }

        return true;
    }

    Vector3Int GetPrimaryDirectionTowardTarget(Vector3Int current, Vector3Int target)
    {
        int deltaX = target.x - current.x;
        int deltaY = target.y - current.y;
        if (Mathf.Abs(deltaX) >= Mathf.Abs(deltaY))
        {
            if (deltaX > 0) return Vector3Int.right;
            if (deltaX < 0) return Vector3Int.left;
        }

        if (deltaY > 0) return Vector3Int.up;
        if (deltaY < 0) return Vector3Int.down;
        return Vector3Int.zero;
    }

    int GetLateralBias(Vector3Int direction, Vector3Int primaryDirection)
    {
        if (primaryDirection == Vector3Int.left || primaryDirection == Vector3Int.right)
        {
            if (direction == Vector3Int.up) return 1;
            if (direction == Vector3Int.down) return -1;
            return 0;
        }

        if (direction == Vector3Int.right) return 1;
        if (direction == Vector3Int.left) return -1;
        return 0;
    }

    List<Vector3Int> GetOrderedRiverStepCandidates(
        TerrainTypeGrid terrainGrid,
        Vector3Int current,
        Vector3Int targetEdge,
        EdgeSide targetSide,
        Vector3Int previousDirection,
        HashSet<Vector3Int> visited,
        TerrainType riverType,
        bool allowTargetEdgeExit,
        int straightRunLength,
        int thinRiverLateralSign)
    {
        var candidates = new List<Vector3Int>
        {
            current + Vector3Int.up,
            current + Vector3Int.right,
            current + Vector3Int.down,
            current + Vector3Int.left,
        };

        candidates.Sort((a, b) =>
        {
            int aScore = ScoreRiverCandidate(terrainGrid, a, targetEdge, targetSide, previousDirection, current, visited, riverType, allowTargetEdgeExit, straightRunLength, thinRiverLateralSign);
            int bScore = ScoreRiverCandidate(terrainGrid, b, targetEdge, targetSide, previousDirection, current, visited, riverType, allowTargetEdgeExit, straightRunLength, thinRiverLateralSign);
            if (aScore == bScore)
            {
                return Random.value < 0.5f ? -1 : 1;
            }

            return aScore.CompareTo(bScore);
        });

        return candidates;
    }

    int ScoreRiverCandidate(
        TerrainTypeGrid terrainGrid,
        Vector3Int candidate,
        Vector3Int targetEdge,
        EdgeSide targetSide,
        Vector3Int previousDirection,
        Vector3Int current,
        HashSet<Vector3Int> visited,
        TerrainType riverType,
        bool allowTargetEdgeExit,
        int straightRunLength,
        int thinRiverLateralSign)
    {
        if (!terrainGrid.Contains(candidate))
        {
            return int.MaxValue;
        }

        int score = Mathf.Abs(targetEdge.x - candidate.x) + Mathf.Abs(targetEdge.y - candidate.y);
        if (visited.Contains(candidate))
        {
            score += 1000;
        }

        TerrainType existing = terrainGrid.Get(candidate);
        if (existing != TerrainType.Land && existing != riverType)
        {
            score += 1000;
        }

        bool onAnyEdge = IsOnEdge(terrainGrid, candidate);
        bool onTargetEdge = IsOnTargetEdge(terrainGrid, candidate, targetSide);
        if (onAnyEdge && !onTargetEdge)
        {
            score += 2000;
        }
        else if (onTargetEdge && !allowTargetEdgeExit)
        {
            score += 500;
        }

        if (IsMovingAwayFromTargetSide(candidate, current, targetSide))
        {
            score += riverType == TerrainType.ThinRiver ? 3000 : 500;
        }

        Vector3Int direction = candidate - current;
        if (riverType == TerrainType.ThinRiver)
        {
            int lateralSign = GetThinRiverLateralSign(direction, targetSide);
            if (thinRiverLateralSign != 0 && lateralSign != 0 && lateralSign != thinRiverLateralSign)
            {
                score += 5000;
            }
        }

        if (previousDirection != Vector3Int.zero && direction != previousDirection)
        {
            score += 2;

            if (riverType == TerrainType.ThinRiver && straightRunLength < ThinRiverMinTilesBetweenTurns)
            {
                score += 500;
            }
        }

        if (TouchesExistingRiverNeighbor(terrainGrid, candidate, current, riverType))
        {
            score += riverType == TerrainType.ThinRiver ? 2000 : 100;
        }

        return score;
    }

    bool TryAppendRiverSegment(
        TerrainTypeGrid terrainGrid,
        List<Vector3Int> path,
        HashSet<Vector3Int> visited,
        ref Vector3Int current,
        Vector3Int direction,
        int length,
        TerrainType riverType)
    {
        for (int i = 0; i < length; i++)
        {
            Vector3Int next = current + direction;
            if (!IsValidRiverCell(terrainGrid, next, current, riverType, visited))
            {
                return false;
            }

            current = next;
            visited.Add(current);
            path.Add(current);
        }

        return true;
    }

    int GetValidRiverLateralLength(
        TerrainTypeGrid terrainGrid,
        Vector3Int origin,
        Vector3Int lateralDirection,
        int sourceMargin,
        int maxLateralLength)
    {
        int maxLength = 0;
        Vector3Int probe = origin;
        while (maxLength < maxLateralLength)
        {
            Vector3Int next = probe + lateralDirection;
            if (!terrainGrid.Contains(next))
            {
                break;
            }

            if (next.x <= terrainGrid.Origin.x + sourceMargin
                || next.x >= terrainGrid.Origin.x + terrainGrid.Width - 1 - sourceMargin
                || next.y <= terrainGrid.Origin.y + sourceMargin
                || next.y >= terrainGrid.Origin.y + terrainGrid.Height - 1 - sourceMargin)
            {
                break;
            }

            maxLength++;
            probe = next;
        }

        if (maxLength < 2)
        {
            return 0;
        }

        return Random.Range(2, maxLength + 1);
    }

    int GetDistanceToTargetEdge(TerrainTypeGrid terrainGrid, Vector3Int cell, EdgeSide side)
    {
        switch (side)
        {
            case EdgeSide.Bottom:
                return cell.y - terrainGrid.Origin.y;
            case EdgeSide.Right:
                return (terrainGrid.Origin.x + terrainGrid.Width - 1) - cell.x;
            case EdgeSide.Top:
                return (terrainGrid.Origin.y + terrainGrid.Height - 1) - cell.y;
            default:
                return cell.x - terrainGrid.Origin.x;
        }
    }

    Vector3Int GetDirectionForEdgeSide(EdgeSide side)
    {
        switch (side)
        {
            case EdgeSide.Bottom:
                return Vector3Int.down;
            case EdgeSide.Right:
                return Vector3Int.right;
            case EdgeSide.Top:
                return Vector3Int.up;
            default:
                return Vector3Int.left;
        }
    }

    Vector3Int[] GetPerpendicularDirections(Vector3Int direction)
    {
        if (direction == Vector3Int.left || direction == Vector3Int.right)
        {
            return new[] { Vector3Int.up, Vector3Int.down };
        }

        return new[] { Vector3Int.left, Vector3Int.right };
    }

    int GetThinRiverLateralSign(Vector3Int direction, EdgeSide targetSide)
    {
        switch (targetSide)
        {
            case EdgeSide.Left:
            case EdgeSide.Right:
                return direction.y == 0 ? 0 : (direction.y > 0 ? 1 : -1);
            case EdgeSide.Top:
            case EdgeSide.Bottom:
                return direction.x == 0 ? 0 : (direction.x > 0 ? 1 : -1);
            default:
                return 0;
        }
    }

    bool IsMovingAwayFromTargetSide(Vector3Int candidate, Vector3Int current, EdgeSide targetSide)
    {
        switch (targetSide)
        {
            case EdgeSide.Bottom:
                return candidate.y > current.y;
            case EdgeSide.Right:
                return candidate.x < current.x;
            case EdgeSide.Top:
                return candidate.y < current.y;
            default:
                return candidate.x > current.x;
        }
    }

    bool IsValidRiverCell(TerrainTypeGrid terrainGrid, Vector3Int cell, Vector3Int current, TerrainType riverType, HashSet<Vector3Int> visited)
    {
        if (!terrainGrid.Contains(cell) || visited.Contains(cell))
        {
            return false;
        }

        TerrainType existing = terrainGrid.Get(cell);
        if (existing != TerrainType.Land && existing != riverType)
        {
            return false;
        }

        if (riverType == TerrainType.ThinRiver && HasThinRiverAdjacencyConflict(terrainGrid, cell, visited))
        {
            return false;
        }

        if (riverType == TerrainType.ThinRiver && IsTooCloseToExistingThinRiver(terrainGrid, cell, current, visited))
        {
            return false;
        }

        if (HasRiverSeparationConflict(terrainGrid, cell, current, riverType, visited))
        {
            return false;
        }

        return true;
    }

    bool HasThinRiverAdjacencyConflict(TerrainTypeGrid terrainGrid, Vector3Int cell, HashSet<Vector3Int> visited)
    {
        int connectedNeighborCount = 0;
        Vector3Int[] directions = { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };
        foreach (Vector3Int direction in directions)
        {
            Vector3Int neighbor = cell + direction;
            bool neighborIsThinRiver = terrainGrid.Get(neighbor) == TerrainType.ThinRiver || visited.Contains(neighbor);
            if (neighborIsThinRiver)
            {
                connectedNeighborCount++;
                if (connectedNeighborCount > 1)
                {
                    return true;
                }
            }
        }

        return false;
    }

    bool TouchesExistingRiverNeighbor(TerrainTypeGrid terrainGrid, Vector3Int cell, Vector3Int current, TerrainType riverType)
    {
        Vector3Int[] directions = { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };
        foreach (Vector3Int direction in directions)
        {
            Vector3Int neighbor = cell + direction;
            if (neighbor == current)
            {
                continue;
            }

            if (terrainGrid.Get(neighbor) == riverType)
            {
                return true;
            }
        }

        return false;
    }

    bool IsTooCloseToExistingThinRiver(
        TerrainTypeGrid terrainGrid,
        Vector3Int cell,
        Vector3Int current,
        HashSet<Vector3Int> visited)
    {
        Vector3Int[] directions = { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };
        foreach (Vector3Int direction in directions)
        {
            Vector3Int neighbor = cell + direction;
            if (neighbor == current)
            {
                continue;
            }

            if (visited.Contains(neighbor) || terrainGrid.Get(neighbor) == TerrainType.ThinRiver)
            {
                return true;
            }
        }

        return false;
    }

    bool HasRiverSeparationConflict(
        TerrainTypeGrid terrainGrid,
        Vector3Int cell,
        Vector3Int current,
        TerrainType riverType,
        HashSet<Vector3Int> visited)
    {
        if (riverType == TerrainType.WideRiver)
        {
            return false;
        }

        int minSeparation = waterSettings != null ? Mathf.Max(0, waterSettings.minRiverSeparationTiles) : 0;
        if (minSeparation <= 0)
        {
            return false;
        }

        for (int offsetY = -minSeparation; offsetY <= minSeparation; offsetY++)
        {
            for (int offsetX = -minSeparation; offsetX <= minSeparation; offsetX++)
            {
                if (offsetX == 0 && offsetY == 0)
                {
                    continue;
                }

                int manhattanDistance = Mathf.Abs(offsetX) + Mathf.Abs(offsetY);
                if (manhattanDistance > minSeparation)
                {
                    continue;
                }

                Vector3Int neighbor = cell + new Vector3Int(offsetX, offsetY, 0);
                if (!terrainGrid.Contains(neighbor) || neighbor == current || visited.Contains(neighbor))
                {
                    continue;
                }

                TerrainType neighborTerrain = terrainGrid.Get(neighbor);
                if (!IsRiverTerrain(neighborTerrain))
                {
                    continue;
                }

                // Allow direct overlap with an existing wide river so later wide rivers
                // can still create intentional T / 4-way intersections.
                if (riverType == TerrainType.WideRiver
                    && neighbor == cell
                    && neighborTerrain == TerrainType.WideRiver)
                {
                    continue;
                }

                return true;
            }
        }

        return false;
    }
#endif

    Vector3Int GetDirectionForEdgeSide(EdgeSide side)
    {
        switch (side)
        {
            case EdgeSide.Bottom:
                return Vector3Int.down;
            case EdgeSide.Right:
                return Vector3Int.right;
            case EdgeSide.Top:
                return Vector3Int.up;
            default:
                return Vector3Int.left;
        }
    }

    Vector3Int[] GetPerpendicularDirections(Vector3Int direction)
    {
        if (direction == Vector3Int.left || direction == Vector3Int.right)
        {
            return new[] { Vector3Int.up, Vector3Int.down };
        }

        return new[] { Vector3Int.left, Vector3Int.right };
    }

    bool IsWaterTerrain(TerrainType terrainType)
    {
        return terrainType == TerrainType.CoastWater || terrainType == TerrainType.DeepWater;
    }

    bool IsRiverTerrain(TerrainType terrainType)
    {
        return terrainType == TerrainType.ThinRiver || terrainType == TerrainType.WideRiver;
    }

    void RenderTerrain(TerrainTypeGrid terrainGrid)
    {
        for (int y = terrainGrid.Origin.y; y < terrainGrid.Origin.y + terrainGrid.Height; y++)
        {
            for (int x = terrainGrid.Origin.x; x < terrainGrid.Origin.x + terrainGrid.Width; x++)
            {
                RenderCell(terrainGrid, new Vector3Int(x, y, 0));
            }
        }
    }

    void RenderCell(TerrainTypeGrid terrainGrid, Vector3Int cell)
    {
        TerrainType terrain = terrainGrid.Get(cell);
        switch (terrain)
        {
            case TerrainType.DeepWater:
                RenderDeepWaterCell(cell);
                return;
            case TerrainType.CoastWater:
                RenderCoastWaterCell(terrainGrid, cell);
                return;
            case TerrainType.ThinRiver:
                RenderThinRiverCell(terrainGrid, cell);
                return;
            case TerrainType.WideRiver:
                RenderWideRiverCell(terrainGrid, cell);
                return;
            case TerrainType.Lowland:
                SetTile(cell, waterTileSet.lowlandGroundTile != null ? waterTileSet.lowlandGroundTile : waterTileSet.landTile, 0f);
                return;
            default:
                SetRandomQuarterTurnTile(cell, waterTileSet.landTile, 71);
                return;
        }
    }

    void RenderDeepWaterCell(Vector3Int cell)
    {
        SetRandomQuarterTurnTile(cell, waterTileSet.deepWaterTile != null ? waterTileSet.deepWaterTile : waterTileSet.coastFullWaterTile, 53);
    }

    void RenderCoastWaterCell(TerrainTypeGrid terrainGrid, Vector3Int cell)
    {
        if (IsOnEdge(terrainGrid, cell) && !TouchesLandNeighbor(terrainGrid, cell))
        {
            RenderDeepWaterCell(cell);
            return;
        }

        if (ShouldRenderFullWaterForRiverMouth(terrainGrid, cell))
        {
            SetTile(cell, waterTileSet.coastFullWaterTile, 0f);
            return;
        }

        int waterMask = GetRenderedCoastWaterNeighborMask(terrainGrid, cell);
        int waterNeighborCount = CountMaskBits(waterMask);

        if (waterMask == 15)
        {
            SetTile(cell, waterTileSet.coastFullWaterTile, 0f);
            return;
        }

        if (waterNeighborCount == 3)
        {
            SetTile(cell, waterTileSet.coastSideTile, WaterTileOrientationUtility.GetCoastSideRotationForWaterMask(waterMask, waterTileSet.coastSideBaseRotationDegrees));
            return;
        }

        if (waterNeighborCount == 2 && IsAdjacentCoastWaterMask(waterMask))
        {
            SetTile(cell, waterTileSet.coastOuterCurveTile, WaterTileOrientationUtility.GetCoastOuterCurveRotationForMask(waterMask, waterTileSet.coastOuterCurveBaseRotationDegrees));
            return;
        }

        if (waterNeighborCount >= 2)
        {
            SetTile(cell, waterTileSet.coastFullWaterTile, 0f);
            return;
        }

        // Unsupported one-neighbor/isolated lake cells render as full water until the
        // generation mask is cleaned up further, which avoids fake land-edge tiles.
        SetTile(cell, waterTileSet.coastFullWaterTile, 0f);
    }

    int GetCoastWaterNeighborMask(TerrainTypeGrid terrainGrid, Vector3Int cell)
    {
        int mask = 0;
        if (IsWaterTerrain(terrainGrid.Get(cell + Vector3Int.up))) mask |= 1;
        if (IsWaterTerrain(terrainGrid.Get(cell + Vector3Int.right))) mask |= 2;
        if (IsWaterTerrain(terrainGrid.Get(cell + Vector3Int.down))) mask |= 4;
        if (IsWaterTerrain(terrainGrid.Get(cell + Vector3Int.left))) mask |= 8;
        return mask;
    }

    int GetRenderedCoastWaterNeighborMask(TerrainTypeGrid terrainGrid, Vector3Int cell)
    {
        int mask = 0;
        Vector3Int up = cell + Vector3Int.up;
        Vector3Int right = cell + Vector3Int.right;
        Vector3Int down = cell + Vector3Int.down;
        Vector3Int left = cell + Vector3Int.left;

        if (!terrainGrid.Contains(up) || IsWaterTerrain(terrainGrid.Get(up))) mask |= 1;
        if (!terrainGrid.Contains(right) || IsWaterTerrain(terrainGrid.Get(right))) mask |= 2;
        if (!terrainGrid.Contains(down) || IsWaterTerrain(terrainGrid.Get(down))) mask |= 4;
        if (!terrainGrid.Contains(left) || IsWaterTerrain(terrainGrid.Get(left))) mask |= 8;
        return mask;
    }

    bool TouchesLandNeighbor(TerrainTypeGrid terrainGrid, Vector3Int cell)
    {
        Vector3Int[] directions = { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };
        foreach (Vector3Int direction in directions)
        {
            if (!terrainGrid.Contains(cell + direction))
            {
                continue;
            }

            TerrainType neighbor = terrainGrid.Get(cell + direction);
            if (neighbor == TerrainType.Land || neighbor == TerrainType.Lowland)
            {
                return true;
            }
        }

        return false;
    }

    bool ShouldRenderFullWaterForRiverMouth(TerrainTypeGrid terrainGrid, Vector3Int waterCell)
    {
        Vector3Int[] directions = { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };
        foreach (Vector3Int direction in directions)
        {
            Vector3Int riverCell = waterCell + direction;
            TerrainType terrain = terrainGrid.Get(riverCell);
            if (!IsRiverTerrain(terrain))
            {
                continue;
            }

            if (!TryGetRiverForwardDirection(terrainGrid, riverCell, out Vector3Int forwardDirection))
            {
                continue;
            }

            Vector3Int primaryWaterCell = riverCell + forwardDirection;
            if (primaryWaterCell == waterCell)
            {
                return true;
            }
        }

        return false;
    }

    bool IsAdjacentCoastWaterMask(int waterMask)
    {
        switch (waterMask)
        {
            case 3:
            case 6:
            case 12:
            case 9:
                return true;
            default:
                return false;
        }
    }

    int CountMaskBits(int mask)
    {
        int count = 0;
        while (mask != 0)
        {
            count += mask & 1;
            mask >>= 1;
        }

        return count;
    }

    bool IsAtRiverOutlet(TerrainTypeGrid terrainGrid, Vector3Int cell, EdgeSide side)
    {
        return IsValidRiverMouthCell(terrainGrid, cell, side);
    }

    Vector3Int GetRiverOutletTargetPoint(TerrainTypeGrid terrainGrid, Vector3Int current, EdgeSide side)
    {
        Vector3Int? bestCandidate = null;
        int bestDistance = int.MaxValue;

        for (int y = terrainGrid.Origin.y; y < terrainGrid.Origin.y + terrainGrid.Height; y++)
        {
            for (int x = terrainGrid.Origin.x; x < terrainGrid.Origin.x + terrainGrid.Width; x++)
            {
                Vector3Int candidate = new Vector3Int(x, y, 0);
                if (!IsValidRiverMouthCell(terrainGrid, candidate, side))
                {
                    continue;
                }

                int distance = Mathf.Abs(candidate.x - current.x) + Mathf.Abs(candidate.y - current.y);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestCandidate = candidate;
                }
            }
        }

        if (bestCandidate.HasValue)
        {
            return bestCandidate.Value;
        }

        return GetFallbackRiverOutletTargetPoint(terrainGrid, current, side);
    }

    bool IsValidRiverMouthCell(TerrainTypeGrid terrainGrid, Vector3Int cell, EdgeSide side)
    {
        if (!terrainGrid.Contains(cell) || terrainGrid.Get(cell) != TerrainType.Land)
        {
            return false;
        }

        Vector3Int forward = cell + GetDirectionForEdgeSide(side);
        if (!terrainGrid.Contains(forward) || terrainGrid.Get(forward) != TerrainType.CoastWater)
        {
            return false;
        }

        if (side == EdgeSide.Left || side == EdgeSide.Right)
        {
            Vector3Int up = cell + Vector3Int.up;
            Vector3Int down = cell + Vector3Int.down;
            if (!terrainGrid.Contains(up) || !terrainGrid.Contains(down))
            {
                return false;
            }

            if (terrainGrid.Get(up) != TerrainType.Land || terrainGrid.Get(down) != TerrainType.Land)
            {
                return false;
            }

            if (terrainGrid.Get(up + GetDirectionForEdgeSide(side)) != TerrainType.CoastWater
                || terrainGrid.Get(down + GetDirectionForEdgeSide(side)) != TerrainType.CoastWater)
            {
                return false;
            }

            return true;
        }

        Vector3Int left = cell + Vector3Int.left;
        Vector3Int right = cell + Vector3Int.right;
        if (!terrainGrid.Contains(left) || !terrainGrid.Contains(right))
        {
            return false;
        }

        if (terrainGrid.Get(left) != TerrainType.Land || terrainGrid.Get(right) != TerrainType.Land)
        {
            return false;
        }

        if (terrainGrid.Get(left + GetDirectionForEdgeSide(side)) != TerrainType.CoastWater
            || terrainGrid.Get(right + GetDirectionForEdgeSide(side)) != TerrainType.CoastWater)
        {
            return false;
        }

        return true;
    }

    bool IsValidRenderedRiverWaterMouthCell(TerrainTypeGrid terrainGrid, Vector3Int riverCell, Vector3Int waterCell)
    {
        if (!terrainGrid.Contains(riverCell) || !IsRiverTerrain(terrainGrid.Get(riverCell)))
        {
            return false;
        }

        if (!TryGetRiverForwardDirection(terrainGrid, riverCell, out Vector3Int forwardDirection))
        {
            return false;
        }

        Vector3Int forward = riverCell + forwardDirection;
        if (forward != waterCell)
        {
            return false;
        }

        if (!IsWaterTerrain(terrainGrid.Get(waterCell)))
        {
            return false;
        }

        Vector3Int[] perpendiculars = GetPerpendicularDirections(forwardDirection);
        foreach (Vector3Int perpendicular in perpendiculars)
        {
            Vector3Int sideWater = waterCell + perpendicular;
            if (!terrainGrid.Contains(sideWater) || !IsWaterTerrain(terrainGrid.Get(sideWater)))
            {
                return false;
            }
        }

        Vector3Int interiorWater = waterCell + forwardDirection;
        if (terrainGrid.Contains(interiorWater) && !IsWaterTerrain(terrainGrid.Get(interiorWater)))
        {
            return false;
        }

        return true;
    }

    bool TryGetRiverForwardDirection(TerrainTypeGrid terrainGrid, Vector3Int riverCell, out Vector3Int forwardDirection)
    {
        forwardDirection = Vector3Int.zero;
        if (!terrainGrid.Contains(riverCell) || !IsRiverTerrain(terrainGrid.Get(riverCell)))
        {
            return false;
        }

        int riverMask = 0;
        TerrainType riverType = terrainGrid.Get(riverCell);
        if (terrainGrid.Get(riverCell + Vector3Int.up) == riverType) riverMask |= 1;
        if (terrainGrid.Get(riverCell + Vector3Int.right) == riverType) riverMask |= 2;
        if (terrainGrid.Get(riverCell + Vector3Int.down) == riverType) riverMask |= 4;
        if (terrainGrid.Get(riverCell + Vector3Int.left) == riverType) riverMask |= 8;

        forwardDirection = GetForwardDirectionForSingleRiverMask(riverMask);
        return forwardDirection != Vector3Int.zero;
    }

    Vector3Int GetFallbackRiverOutletTargetPoint(TerrainTypeGrid terrainGrid, Vector3Int current, EdgeSide side)
    {
        switch (side)
        {
            case EdgeSide.Bottom:
            {
                int y = terrainGrid.Origin.y;
                while (y < terrainGrid.Origin.y + terrainGrid.Height - 1
                    && terrainGrid.Get(new Vector3Int(current.x, y, 0)) == TerrainType.CoastWater)
                {
                    y++;
                }

                return new Vector3Int(current.x, y, 0);
            }
            case EdgeSide.Right:
            {
                int x = terrainGrid.Origin.x + terrainGrid.Width - 1;
                while (x > terrainGrid.Origin.x
                    && terrainGrid.Get(new Vector3Int(x, current.y, 0)) == TerrainType.CoastWater)
                {
                    x--;
                }

                return new Vector3Int(x, current.y, 0);
            }
            case EdgeSide.Top:
            {
                int y = terrainGrid.Origin.y + terrainGrid.Height - 1;
                while (y > terrainGrid.Origin.y
                    && terrainGrid.Get(new Vector3Int(current.x, y, 0)) == TerrainType.CoastWater)
                {
                    y--;
                }

                return new Vector3Int(current.x, y, 0);
            }
            default:
            {
                int x = terrainGrid.Origin.x;
                while (x < terrainGrid.Origin.x + terrainGrid.Width - 1
                    && terrainGrid.Get(new Vector3Int(x, current.y, 0)) == TerrainType.CoastWater)
                {
                    x++;
                }

                return new Vector3Int(x, current.y, 0);
            }
        }
    }

    void RenderThinRiverCell(TerrainTypeGrid terrainGrid, Vector3Int cell)
    {
        int mask = 0;
        if (terrainGrid.Get(cell + Vector3Int.up) == TerrainType.ThinRiver) mask |= 1;
        if (terrainGrid.Get(cell + Vector3Int.right) == TerrainType.ThinRiver) mask |= 2;
        if (terrainGrid.Get(cell + Vector3Int.down) == TerrainType.ThinRiver) mask |= 4;
        if (terrainGrid.Get(cell + Vector3Int.left) == TerrainType.ThinRiver) mask |= 8;

        if (TryRenderRiverWaterMouth(terrainGrid, cell, mask, isWideRiver: false))
        {
            return;
        }

        if (IsThinRiverEdgeExit(terrainGrid, cell, mask))
        {
            switch (mask)
            {
                case 1:
                case 4:
                    SetTile(cell, waterTileSet.thinRiverStraightTile, WaterTileOrientationUtility.GetThinRiverRotationForMask(5, waterTileSet.thinRiverStraightBaseRotationDegrees));
                    return;
                case 2:
                case 8:
                    SetTile(cell, waterTileSet.thinRiverStraightTile, WaterTileOrientationUtility.GetThinRiverRotationForMask(10, waterTileSet.thinRiverStraightBaseRotationDegrees));
                    return;
            }
        }

        switch (mask)
        {
            case 5:
                SetTile(cell, waterTileSet.thinRiverStraightTile, WaterTileOrientationUtility.GetThinRiverRotationForMask(mask, waterTileSet.thinRiverStraightBaseRotationDegrees));
                return;
            case 10:
                SetTile(cell, waterTileSet.thinRiverStraightTile, WaterTileOrientationUtility.GetThinRiverRotationForMask(mask, waterTileSet.thinRiverStraightBaseRotationDegrees));
                return;
            case 3:
                SetTile(cell, waterTileSet.thinRiverBendTile, WaterTileOrientationUtility.GetThinRiverRotationForMask(mask, waterTileSet.thinRiverBendBaseRotationDegrees));
                return;
            case 6:
                SetTile(cell, waterTileSet.thinRiverBendTile, WaterTileOrientationUtility.GetThinRiverRotationForMask(mask, waterTileSet.thinRiverBendBaseRotationDegrees));
                return;
            case 12:
                SetTile(cell, waterTileSet.thinRiverBendTile, WaterTileOrientationUtility.GetThinRiverRotationForMask(mask, waterTileSet.thinRiverBendBaseRotationDegrees));
                return;
            case 9:
                SetTile(cell, waterTileSet.thinRiverBendTile, WaterTileOrientationUtility.GetThinRiverRotationForMask(mask, waterTileSet.thinRiverBendBaseRotationDegrees));
                return;
            case 1:
                SetTile(cell, waterTileSet.thinRiverPondEndTile, WaterTileOrientationUtility.GetThinRiverPondEndRotationForMask(mask, waterTileSet.thinRiverPondEndBaseRotationDegrees));
                return;
            case 2:
                SetTile(cell, waterTileSet.thinRiverPondEndTile, WaterTileOrientationUtility.GetThinRiverPondEndRotationForMask(mask, waterTileSet.thinRiverPondEndBaseRotationDegrees));
                return;
            case 4:
                SetTile(cell, waterTileSet.thinRiverPondEndTile, WaterTileOrientationUtility.GetThinRiverPondEndRotationForMask(mask, waterTileSet.thinRiverPondEndBaseRotationDegrees));
                return;
            case 8:
                SetTile(cell, waterTileSet.thinRiverPondEndTile, WaterTileOrientationUtility.GetThinRiverPondEndRotationForMask(mask, waterTileSet.thinRiverPondEndBaseRotationDegrees));
                return;
            default:
                SetTile(cell, waterTileSet.thinRiverStraightTile, 0f);
                return;
        }
    }

    bool IsThinRiverEdgeExit(TerrainTypeGrid terrainGrid, Vector3Int cell, int mask)
    {
        if (mask != 1 && mask != 2 && mask != 4 && mask != 8)
        {
            return false;
        }

        return IsOnEdge(terrainGrid, cell);
    }

    void RenderWideRiverCell(TerrainTypeGrid terrainGrid, Vector3Int cell)
    {
        int mask = 0;
        if (terrainGrid.Get(cell + Vector3Int.up) == TerrainType.WideRiver) mask |= 1;
        if (terrainGrid.Get(cell + Vector3Int.right) == TerrainType.WideRiver) mask |= 2;
        if (terrainGrid.Get(cell + Vector3Int.down) == TerrainType.WideRiver) mask |= 4;
        if (terrainGrid.Get(cell + Vector3Int.left) == TerrainType.WideRiver) mask |= 8;

        if (TryRenderRiverWaterMouth(terrainGrid, cell, mask, isWideRiver: true))
        {
            return;
        }

        if (IsWideRiverEdgeExit(terrainGrid, cell, mask))
        {
            switch (mask)
            {
                case 1:
                case 4:
                    SetTile(cell, waterTileSet.wideRiverStraightTile, WaterTileOrientationUtility.GetWideRiverRotationForMask(5, waterTileSet.wideRiverStraightBaseRotationDegrees));
                    return;
                case 2:
                case 8:
                    SetTile(cell, waterTileSet.wideRiverStraightTile, WaterTileOrientationUtility.GetWideRiverRotationForMask(10, waterTileSet.wideRiverStraightBaseRotationDegrees));
                    return;
            }
        }

        switch (mask)
        {
            case 15:
                SetTile(cell, waterTileSet.wideRiverFourWayIntersectionTile, WaterTileOrientationUtility.GetWideRiverRotationForMask(mask, waterTileSet.wideRiverFourWayIntersectionBaseRotationDegrees));
                return;
            case 7:
                SetTile(cell, waterTileSet.wideRiverTIntersectionTile, WaterTileOrientationUtility.GetWideRiverRotationForMask(mask, waterTileSet.wideRiverTIntersectionBaseRotationDegrees));
                return;
            case 14:
                SetTile(cell, waterTileSet.wideRiverTIntersectionTile, WaterTileOrientationUtility.GetWideRiverRotationForMask(mask, waterTileSet.wideRiverTIntersectionBaseRotationDegrees));
                return;
            case 13:
                SetTile(cell, waterTileSet.wideRiverTIntersectionTile, WaterTileOrientationUtility.GetWideRiverRotationForMask(mask, waterTileSet.wideRiverTIntersectionBaseRotationDegrees));
                return;
            case 11:
                SetTile(cell, waterTileSet.wideRiverTIntersectionTile, WaterTileOrientationUtility.GetWideRiverRotationForMask(mask, waterTileSet.wideRiverTIntersectionBaseRotationDegrees));
                return;
            case 5:
                SetTile(cell, waterTileSet.wideRiverStraightTile, WaterTileOrientationUtility.GetWideRiverRotationForMask(mask, waterTileSet.wideRiverStraightBaseRotationDegrees));
                return;
            case 10:
                SetTile(cell, waterTileSet.wideRiverStraightTile, WaterTileOrientationUtility.GetWideRiverRotationForMask(mask, waterTileSet.wideRiverStraightBaseRotationDegrees));
                return;
            case 3:
                SetTile(cell, waterTileSet.wideRiverBendTile, WaterTileOrientationUtility.GetWideRiverRotationForMask(mask, waterTileSet.wideRiverBendBaseRotationDegrees));
                return;
            case 6:
                SetTile(cell, waterTileSet.wideRiverBendTile, WaterTileOrientationUtility.GetWideRiverRotationForMask(mask, waterTileSet.wideRiverBendBaseRotationDegrees));
                return;
            case 12:
                SetTile(cell, waterTileSet.wideRiverBendTile, WaterTileOrientationUtility.GetWideRiverRotationForMask(mask, waterTileSet.wideRiverBendBaseRotationDegrees));
                return;
            case 9:
                SetTile(cell, waterTileSet.wideRiverBendTile, WaterTileOrientationUtility.GetWideRiverRotationForMask(mask, waterTileSet.wideRiverBendBaseRotationDegrees));
                return;
            case 1:
                SetTile(cell, waterTileSet.wideRiverRoundedEndTile, WaterTileOrientationUtility.GetWideRiverRotationForMask(mask, waterTileSet.wideRiverRoundedEndBaseRotationDegrees));
                return;
            case 2:
                SetTile(cell, waterTileSet.wideRiverRoundedEndTile, WaterTileOrientationUtility.GetWideRiverRotationForMask(mask, waterTileSet.wideRiverRoundedEndBaseRotationDegrees));
                return;
            case 4:
                SetTile(cell, waterTileSet.wideRiverRoundedEndTile, WaterTileOrientationUtility.GetWideRiverRotationForMask(mask, waterTileSet.wideRiverRoundedEndBaseRotationDegrees));
                return;
            case 8:
                SetTile(cell, waterTileSet.wideRiverRoundedEndTile, WaterTileOrientationUtility.GetWideRiverRotationForMask(mask, waterTileSet.wideRiverRoundedEndBaseRotationDegrees));
                return;
            default:
                SetTile(cell, waterTileSet.wideRiverStraightTile, 0f);
                return;
        }
    }

    bool IsWideRiverEdgeExit(TerrainTypeGrid terrainGrid, Vector3Int cell, int mask)
    {
        if (mask != 1 && mask != 2 && mask != 4 && mask != 8)
        {
            return false;
        }

        return IsOnEdge(terrainGrid, cell);
    }

    bool TryRenderRiverWaterMouth(TerrainTypeGrid terrainGrid, Vector3Int cell, int riverMask, bool isWideRiver)
    {
        if (riverMask != 1 && riverMask != 2 && riverMask != 4 && riverMask != 8)
        {
            return false;
        }

        Vector3Int forwardDirection = GetForwardDirectionForSingleRiverMask(riverMask);
        if (forwardDirection == Vector3Int.zero)
        {
            return false;
        }

        Vector3Int waterCell = cell + forwardDirection;
        if (!terrainGrid.Contains(waterCell) || !IsWaterTerrain(terrainGrid.Get(waterCell)))
        {
            return false;
        }

        int waterMask = 0;
        if (IsWaterTerrain(terrainGrid.Get(cell + Vector3Int.up))) waterMask |= 1;
        if (IsWaterTerrain(terrainGrid.Get(cell + Vector3Int.right))) waterMask |= 2;
        if (IsWaterTerrain(terrainGrid.Get(cell + Vector3Int.down))) waterMask |= 4;
        if (IsWaterTerrain(terrainGrid.Get(cell + Vector3Int.left))) waterMask |= 8;

        int straightMask = ((riverMask | waterMask) & 5) != 0 && ((riverMask | waterMask) & 10) == 0
            ? 5
            : (((riverMask | waterMask) & 10) != 0 ? 10 : 0);
        if (straightMask == 0)
        {
            return false;
        }

        if (isWideRiver)
        {
            SetTile(cell, waterTileSet.wideRiverStraightTile, WaterTileOrientationUtility.GetWideRiverRotationForMask(straightMask, waterTileSet.wideRiverStraightBaseRotationDegrees));
            return true;
        }

        SetTile(cell, waterTileSet.thinRiverStraightTile, WaterTileOrientationUtility.GetThinRiverRotationForMask(straightMask, waterTileSet.thinRiverStraightBaseRotationDegrees));
        return true;
    }

    Vector3Int GetForwardDirectionForSingleRiverMask(int riverMask)
    {
        switch (riverMask)
        {
            case 1:
                return Vector3Int.down;
            case 2:
                return Vector3Int.left;
            case 4:
                return Vector3Int.up;
            case 8:
                return Vector3Int.right;
            default:
                return Vector3Int.zero;
        }
    }

    void SetTile(Vector3Int cell, TileBase tile, float rotationDegrees)
    {
        groundTilemap.SetTile(cell, tile);
        groundTilemap.SetTileFlags(cell, TileFlags.None);
        groundTilemap.SetColor(cell, Color.white);
        groundTilemap.SetTransformMatrix(
            cell,
            Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, 0f, rotationDegrees), Vector3.one));
    }

    void SetRandomQuarterTurnTile(Vector3Int cell, TileBase tile, int salt)
    {
        if (tile == null)
        {
            groundTilemap.SetTile(cell, null);
            return;
        }

        int hash = currentGenerationSeed;
        unchecked
        {
            hash = (hash * 397) ^ cell.x;
            hash = (hash * 397) ^ cell.y;
            hash = (hash * 397) ^ salt;
        }

        int quarterTurns = Mathf.Abs(hash % 4);
        SetTile(cell, tile, quarterTurns * 90f);
    }

    Vector3Int GetRandomInteriorCell(TerrainTypeGrid terrainGrid, int margin)
    {
        int minX = terrainGrid.Origin.x + margin;
        int maxX = terrainGrid.Origin.x + terrainGrid.Width - 1 - margin;
        int minY = terrainGrid.Origin.y + margin;
        int maxY = terrainGrid.Origin.y + terrainGrid.Height - 1 - margin;

        if (minX > maxX || minY > maxY)
        {
            return new Vector3Int(
                terrainGrid.Origin.x + terrainGrid.Width / 2,
                terrainGrid.Origin.y + terrainGrid.Height / 2,
                0);
        }

        return new Vector3Int(Random.Range(minX, maxX + 1), Random.Range(minY, maxY + 1), 0);
    }

    bool IsOnEdge(TerrainTypeGrid terrainGrid, Vector3Int cell)
    {
        return cell.x == terrainGrid.Origin.x
            || cell.x == terrainGrid.Origin.x + terrainGrid.Width - 1
            || cell.y == terrainGrid.Origin.y
            || cell.y == terrainGrid.Origin.y + terrainGrid.Height - 1;
    }

    bool IsOnTargetEdge(TerrainTypeGrid terrainGrid, Vector3Int cell, EdgeSide side)
    {
        switch (side)
        {
            case EdgeSide.Bottom:
                return cell.y == terrainGrid.Origin.y;
            case EdgeSide.Right:
                return cell.x == terrainGrid.Origin.x + terrainGrid.Width - 1;
            case EdgeSide.Top:
                return cell.y == terrainGrid.Origin.y + terrainGrid.Height - 1;
            default:
                return cell.x == terrainGrid.Origin.x;
        }
    }

    EdgeSide PickTargetEdgeSide(TerrainTypeGrid terrainGrid, Vector3Int current)
    {
        int leftDistance = Mathf.Abs(current.x - terrainGrid.Origin.x);
        int rightDistance = Mathf.Abs((terrainGrid.Origin.x + terrainGrid.Width - 1) - current.x);
        int bottomDistance = Mathf.Abs(current.y - terrainGrid.Origin.y);
        int topDistance = Mathf.Abs((terrainGrid.Origin.y + terrainGrid.Height - 1) - current.y);

        EdgeSide bestSide = EdgeSide.Bottom;
        int bestDistance = bottomDistance;

        if (rightDistance > bestDistance)
        {
            bestDistance = rightDistance;
            bestSide = EdgeSide.Right;
        }

        if (topDistance > bestDistance)
        {
            bestDistance = topDistance;
            bestSide = EdgeSide.Top;
        }

        if (leftDistance > bestDistance)
        {
            bestSide = EdgeSide.Left;
        }

        return bestSide;
    }

    Vector3Int GetTargetPointOnEdge(TerrainTypeGrid terrainGrid, Vector3Int current, EdgeSide side)
    {
        switch (side)
        {
            case EdgeSide.Bottom:
                return new Vector3Int(current.x, terrainGrid.Origin.y, 0);
            case EdgeSide.Right:
                return new Vector3Int(terrainGrid.Origin.x + terrainGrid.Width - 1, current.y, 0);
            case EdgeSide.Top:
                return new Vector3Int(current.x, terrainGrid.Origin.y + terrainGrid.Height - 1, 0);
            default:
                return new Vector3Int(terrainGrid.Origin.x, current.y, 0);
        }
    }

    bool IsRegeneratePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }
}
