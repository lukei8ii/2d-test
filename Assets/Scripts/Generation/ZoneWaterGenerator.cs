using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[DisallowMultipleComponent]
public class ZoneWaterGenerator : MonoBehaviour
{
    enum EdgeSide
    {
        Bottom,
        Right,
        Top,
        Left,
    }

    public enum GenerationMode
    {
        Normal,
        ThinRiverCalibration,
    }

    public Tilemap groundTilemap;
    public WaterGenerationSettings waterSettings;
    public WaterTileSetDefinition waterTileSet;
    public GenerationMode generationMode = GenerationMode.Normal;
    public bool generateOnStart = true;
    public bool regenerateOnE = true;
    public bool randomizeSeedEachGeneration = true;
    public int seed = 1;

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

    [ContextMenu("Generate Water")]
    public void Generate()
    {
        if (groundTilemap == null || waterSettings == null || waterTileSet == null)
        {
            Debug.LogWarning("ZoneWaterGenerator is missing required references.");
            return;
        }

        groundTilemap.CompressBounds();
        BoundsInt bounds = groundTilemap.cellBounds;
        if (bounds.size.x <= 0 || bounds.size.y <= 0)
        {
            Debug.LogWarning("ZoneWaterGenerator could not find painted ground bounds.");
            return;
        }

        int generationSeed = randomizeSeedEachGeneration ? Random.Range(int.MinValue, int.MaxValue) : seed;
        Random.State previousState = Random.state;
        Random.InitState(generationSeed);

        var terrainGrid = new TerrainTypeGrid(bounds.min, bounds.size.x, bounds.size.y, TerrainType.Land);

        if (generationMode == GenerationMode.ThinRiverCalibration)
        {
            GenerateThinRiverCalibration(terrainGrid);
        }
        else
        {
            GenerateCoastline(terrainGrid, waterSettings);
            GenerateThinRiver(terrainGrid, waterSettings);
            GenerateWideRiver(terrainGrid, waterSettings);
        }

        RenderTerrain(terrainGrid);

        Random.state = previousState;
    }

    void GenerateThinRiverCalibration(TerrainTypeGrid terrainGrid)
    {
        int left = terrainGrid.Origin.x + 6;
        int bottom = terrainGrid.Origin.y + 6;
        int top = terrainGrid.Origin.y + terrainGrid.Height - 7;
        int midY = terrainGrid.Origin.y + terrainGrid.Height / 2;
        int shortLen = 6;
        int gapX = 10;
        int gapY = 8;
        int bendLeft = left + 24;
        int bendTop = top;

        // Horizontal straights.
        PaintThinRiverLine(terrainGrid, new Vector3Int(left, top, 0), new Vector3Int(left + shortLen, top, 0));
        PaintThinRiverLine(terrainGrid, new Vector3Int(left, top - gapY, 0), new Vector3Int(left + shortLen, top - gapY, 0));
        PaintThinRiverLine(terrainGrid, new Vector3Int(left, top - (gapY * 2), 0), new Vector3Int(left + shortLen, top - (gapY * 2), 0));

        // Vertical straights.
        PaintThinRiverLine(terrainGrid, new Vector3Int(left + gapX, bottom, 0), new Vector3Int(left + gapX, bottom + shortLen, 0));
        PaintThinRiverLine(terrainGrid, new Vector3Int(left + (gapX * 2), bottom, 0), new Vector3Int(left + (gapX * 2), bottom + shortLen, 0));
        PaintThinRiverLine(terrainGrid, new Vector3Int(left + (gapX * 3), bottom, 0), new Vector3Int(left + (gapX * 3), bottom + shortLen, 0));

        // Four isolated bend orientations in a visible 2x2 grid.
        // right -> bottom
        PaintThinRiverLine(terrainGrid, new Vector3Int(bendLeft, bendTop, 0), new Vector3Int(bendLeft + shortLen, bendTop, 0));
        PaintThinRiverLine(terrainGrid, new Vector3Int(bendLeft + shortLen, bendTop - shortLen, 0), new Vector3Int(bendLeft + shortLen, bendTop, 0));

        // top -> right
        PaintThinRiverLine(terrainGrid, new Vector3Int(bendLeft + 14, bendTop - shortLen, 0), new Vector3Int(bendLeft + 14, bendTop, 0));
        PaintThinRiverLine(terrainGrid, new Vector3Int(bendLeft + 14, bendTop, 0), new Vector3Int(bendLeft + 14 + shortLen, bendTop, 0));

        // left -> bottom
        PaintThinRiverLine(terrainGrid, new Vector3Int(bendLeft, midY, 0), new Vector3Int(bendLeft + shortLen, midY, 0));
        PaintThinRiverLine(terrainGrid, new Vector3Int(bendLeft, midY - shortLen, 0), new Vector3Int(bendLeft, midY, 0));

        // top -> left
        PaintThinRiverLine(terrainGrid, new Vector3Int(bendLeft + 14, midY - shortLen, 0), new Vector3Int(bendLeft + 14, midY, 0));
        PaintThinRiverLine(terrainGrid, new Vector3Int(bendLeft + 14 - shortLen, midY, 0), new Vector3Int(bendLeft + 14, midY, 0));

        // Explicit pond connection directions.
        PaintThinRiverLine(terrainGrid, new Vector3Int(left + 48, top, 0), new Vector3Int(left + 54, top, 0));
        PaintThinRiverLine(terrainGrid, new Vector3Int(left + 48, top - gapY, 0), new Vector3Int(left + 54, top - gapY, 0));
        PaintThinRiverLine(terrainGrid, new Vector3Int(left + 48, bottom, 0), new Vector3Int(left + 48, bottom + shortLen, 0));
        PaintThinRiverLine(terrainGrid, new Vector3Int(left + 54, bottom, 0), new Vector3Int(left + 54, bottom + shortLen, 0));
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

    void GenerateCoastline(TerrainTypeGrid terrainGrid, WaterGenerationSettings settings)
    {
        if (!settings.allowCoastline || Random.Range(0, 100) >= settings.coastlineChancePercent)
        {
            return;
        }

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
            return;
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

    void GenerateThinRiver(TerrainTypeGrid terrainGrid, WaterGenerationSettings settings)
    {
        if (!settings.allowThinRiver || Random.Range(0, 100) >= settings.thinRiverChancePercent)
        {
            return;
        }

        TryGenerateRiverPath(
            terrainGrid,
            TerrainType.ThinRiver,
            settings.thinRiverLengthRange,
            settings.thinRiverMinTurns,
            settings.thinRiverMaxTurns,
            settings.interiorSourceMarginTiles);
    }

    void GenerateWideRiver(TerrainTypeGrid terrainGrid, WaterGenerationSettings settings)
    {
        if (!settings.allowWideRiver || Random.Range(0, 100) >= settings.wideRiverChancePercent)
        {
            return;
        }

        TryGenerateRiverPath(
            terrainGrid,
            TerrainType.WideRiver,
            settings.wideRiverLengthRange,
            settings.wideRiverMinTurns,
            settings.wideRiverMaxTurns,
            settings.interiorSourceMarginTiles);
    }

    void TryGenerateRiverPath(
        TerrainTypeGrid terrainGrid,
        TerrainType riverType,
        Vector2Int lengthRange,
        int minTurns,
        int maxTurns,
        int sourceMargin)
    {
        int retries = Mathf.Max(1, waterSettings.maxPlacementRetries);
        for (int i = 0; i < retries; i++)
        {
            List<Vector3Int> path = BuildRiverPath(terrainGrid, riverType, lengthRange, minTurns, maxTurns, sourceMargin);
            if (path == null || path.Count < 2)
            {
                continue;
            }

            foreach (Vector3Int cell in path)
            {
                terrainGrid.Set(cell, riverType);
            }

            return;
        }
    }

    List<Vector3Int> BuildRiverPath(
        TerrainTypeGrid terrainGrid,
        TerrainType riverType,
        Vector2Int lengthRange,
        int minTurns,
        int maxTurns,
        int sourceMargin)
    {
        int minLength = Mathf.Min(lengthRange.x, lengthRange.y);
        int maxLength = Mathf.Max(lengthRange.x, lengthRange.y);
        int targetLength = Random.Range(minLength, maxLength + 1);
        int targetTurns = Random.Range(Mathf.Min(minTurns, maxTurns), Mathf.Max(minTurns, maxTurns) + 1);

        Vector3Int current = GetRandomInteriorCell(terrainGrid, sourceMargin);
        EdgeSide targetSide = PickTargetEdgeSide(terrainGrid, current);
        var path = new List<Vector3Int> { current };
        var visited = new HashSet<Vector3Int> { current };
        Vector3Int previousDirection = Vector3Int.zero;
        int turns = 0;
        int safety = terrainGrid.Width * terrainGrid.Height * 4;

        while (safety-- > 0)
        {
            bool canExit = path.Count >= targetLength && IsOnTargetEdge(terrainGrid, current, targetSide);
            if (canExit && turns >= targetTurns)
            {
                return path;
            }

            Vector3Int targetEdge = GetTargetPointOnEdge(terrainGrid, current, targetSide);
            List<Vector3Int> candidates = GetOrderedRiverStepCandidates(
                terrainGrid,
                current,
                targetEdge,
                targetSide,
                previousDirection,
                visited,
                riverType,
                path.Count >= targetLength);

            bool moved = false;
            foreach (Vector3Int next in candidates)
            {
                if (!IsValidRiverCell(terrainGrid, next, riverType, visited))
                {
                    continue;
                }

                Vector3Int direction = next - current;
                if (previousDirection != Vector3Int.zero && direction != previousDirection)
                {
                    turns++;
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
                break;
            }
        }

        return null;
    }

    List<Vector3Int> GetOrderedRiverStepCandidates(
        TerrainTypeGrid terrainGrid,
        Vector3Int current,
        Vector3Int targetEdge,
        EdgeSide targetSide,
        Vector3Int previousDirection,
        HashSet<Vector3Int> visited,
        TerrainType riverType,
        bool allowTargetEdgeExit)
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
            int aScore = ScoreRiverCandidate(terrainGrid, a, targetEdge, targetSide, previousDirection, current, visited, riverType, allowTargetEdgeExit);
            int bScore = ScoreRiverCandidate(terrainGrid, b, targetEdge, targetSide, previousDirection, current, visited, riverType, allowTargetEdgeExit);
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
        bool allowTargetEdgeExit)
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

        Vector3Int direction = candidate - current;
        if (previousDirection != Vector3Int.zero && direction != previousDirection)
        {
            score += 2;
        }

        if (TouchesExistingRiverNeighbor(terrainGrid, candidate, current, riverType))
        {
            score += 100;
        }

        return score;
    }

    bool IsValidRiverCell(TerrainTypeGrid terrainGrid, Vector3Int cell, TerrainType riverType, HashSet<Vector3Int> visited)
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
            case TerrainType.CoastWater:
                SetTile(cell, waterTileSet.coastFullWaterTile, 0f);
                return;
            case TerrainType.ThinRiver:
                RenderThinRiverCell(terrainGrid, cell);
                return;
            case TerrainType.WideRiver:
                RenderWideRiverCell(terrainGrid, cell);
                return;
            default:
                RenderLandOrCoastEdge(terrainGrid, cell);
                return;
        }
    }

    void RenderLandOrCoastEdge(TerrainTypeGrid terrainGrid, Vector3Int cell)
    {
        int mask = 0;
        if (terrainGrid.Get(cell + Vector3Int.up) == TerrainType.CoastWater) mask |= 1;
        if (terrainGrid.Get(cell + Vector3Int.right) == TerrainType.CoastWater) mask |= 2;
        if (terrainGrid.Get(cell + Vector3Int.down) == TerrainType.CoastWater) mask |= 4;
        if (terrainGrid.Get(cell + Vector3Int.left) == TerrainType.CoastWater) mask |= 8;

        switch (mask)
        {
            case 0:
                SetTile(cell, waterTileSet.landTile, 0f);
                return;
            case 1:
                SetTile(cell, waterTileSet.coastSideTile, waterTileSet.coastSideBaseRotationDegrees + 0f);
                return;
            case 2:
                SetTile(cell, waterTileSet.coastSideTile, waterTileSet.coastSideBaseRotationDegrees + 90f);
                return;
            case 4:
                SetTile(cell, waterTileSet.coastSideTile, waterTileSet.coastSideBaseRotationDegrees + 180f);
                return;
            case 8:
                SetTile(cell, waterTileSet.coastSideTile, waterTileSet.coastSideBaseRotationDegrees + 270f);
                return;
            case 3:
                SetTile(cell, waterTileSet.coastOuterCurveTile, waterTileSet.coastOuterCurveBaseRotationDegrees + 0f);
                return;
            case 6:
                SetTile(cell, waterTileSet.coastOuterCurveTile, waterTileSet.coastOuterCurveBaseRotationDegrees + 90f);
                return;
            case 12:
                SetTile(cell, waterTileSet.coastOuterCurveTile, waterTileSet.coastOuterCurveBaseRotationDegrees + 180f);
                return;
            case 9:
                SetTile(cell, waterTileSet.coastOuterCurveTile, waterTileSet.coastOuterCurveBaseRotationDegrees + 270f);
                return;
            case 7:
                SetTile(cell, waterTileSet.coastInnerCurveTile, waterTileSet.coastInnerCurveBaseRotationDegrees + 90f);
                return;
            case 11:
                SetTile(cell, waterTileSet.coastInnerCurveTile, waterTileSet.coastInnerCurveBaseRotationDegrees + 180f);
                return;
            case 13:
                SetTile(cell, waterTileSet.coastInnerCurveTile, waterTileSet.coastInnerCurveBaseRotationDegrees + 270f);
                return;
            case 14:
                SetTile(cell, waterTileSet.coastInnerCurveTile, waterTileSet.coastInnerCurveBaseRotationDegrees + 0f);
                return;
            default:
                SetTile(cell, waterTileSet.landTile, 0f);
                return;
        }
    }

    void RenderThinRiverCell(TerrainTypeGrid terrainGrid, Vector3Int cell)
    {
        int mask = 0;
        if (terrainGrid.Get(cell + Vector3Int.up) == TerrainType.ThinRiver) mask |= 1;
        if (terrainGrid.Get(cell + Vector3Int.right) == TerrainType.ThinRiver) mask |= 2;
        if (terrainGrid.Get(cell + Vector3Int.down) == TerrainType.ThinRiver) mask |= 4;
        if (terrainGrid.Get(cell + Vector3Int.left) == TerrainType.ThinRiver) mask |= 8;

        switch (mask)
        {
            case 5:
                SetTile(cell, waterTileSet.thinRiverStraightTile, waterTileSet.thinRiverStraightBaseRotationDegrees + 0f);
                return;
            case 10:
                SetTile(cell, waterTileSet.thinRiverStraightTile, waterTileSet.thinRiverStraightBaseRotationDegrees + 90f);
                return;
            case 3:
                SetTile(cell, waterTileSet.thinRiverBendTile, waterTileSet.thinRiverBendBaseRotationDegrees + 270f);
                return;
            case 6:
                SetTile(cell, waterTileSet.thinRiverBendTile, waterTileSet.thinRiverBendBaseRotationDegrees + 0f);
                return;
            case 12:
                SetTile(cell, waterTileSet.thinRiverBendTile, waterTileSet.thinRiverBendBaseRotationDegrees + 270f);
                return;
            case 9:
                SetTile(cell, waterTileSet.thinRiverBendTile, waterTileSet.thinRiverBendBaseRotationDegrees + 180f);
                return;
            case 1:
                SetTile(cell, waterTileSet.thinRiverPondEndTile, waterTileSet.thinRiverPondEndBaseRotationDegrees + 0f);
                return;
            case 2:
                SetTile(cell, waterTileSet.thinRiverPondEndTile, waterTileSet.thinRiverPondEndBaseRotationDegrees + 270f);
                return;
            case 4:
                SetTile(cell, waterTileSet.thinRiverPondEndTile, waterTileSet.thinRiverPondEndBaseRotationDegrees + 180f);
                return;
            case 8:
                SetTile(cell, waterTileSet.thinRiverPondEndTile, waterTileSet.thinRiverPondEndBaseRotationDegrees + 90f);
                return;
            default:
                SetTile(cell, waterTileSet.thinRiverStraightTile, 0f);
                return;
        }
    }

    void RenderWideRiverCell(TerrainTypeGrid terrainGrid, Vector3Int cell)
    {
        int mask = 0;
        if (terrainGrid.Get(cell + Vector3Int.up) == TerrainType.WideRiver) mask |= 1;
        if (terrainGrid.Get(cell + Vector3Int.right) == TerrainType.WideRiver) mask |= 2;
        if (terrainGrid.Get(cell + Vector3Int.down) == TerrainType.WideRiver) mask |= 4;
        if (terrainGrid.Get(cell + Vector3Int.left) == TerrainType.WideRiver) mask |= 8;

        switch (mask)
        {
            case 15:
                SetTile(cell, waterTileSet.wideRiverFourWayIntersectionTile, waterTileSet.wideRiverFourWayIntersectionBaseRotationDegrees + 0f);
                return;
            case 7:
                SetTile(cell, waterTileSet.wideRiverTIntersectionTile, waterTileSet.wideRiverTIntersectionBaseRotationDegrees + 0f);
                return;
            case 14:
                SetTile(cell, waterTileSet.wideRiverTIntersectionTile, waterTileSet.wideRiverTIntersectionBaseRotationDegrees + 90f);
                return;
            case 13:
                SetTile(cell, waterTileSet.wideRiverTIntersectionTile, waterTileSet.wideRiverTIntersectionBaseRotationDegrees + 180f);
                return;
            case 11:
                SetTile(cell, waterTileSet.wideRiverTIntersectionTile, waterTileSet.wideRiverTIntersectionBaseRotationDegrees + 270f);
                return;
            case 5:
                SetTile(cell, waterTileSet.wideRiverStraightTile, waterTileSet.wideRiverStraightBaseRotationDegrees + 0f);
                return;
            case 10:
                SetTile(cell, waterTileSet.wideRiverStraightTile, waterTileSet.wideRiverStraightBaseRotationDegrees + 90f);
                return;
            case 3:
                SetTile(cell, waterTileSet.wideRiverBendTile, waterTileSet.wideRiverBendBaseRotationDegrees + 0f);
                return;
            case 6:
                SetTile(cell, waterTileSet.wideRiverBendTile, waterTileSet.wideRiverBendBaseRotationDegrees + 90f);
                return;
            case 12:
                SetTile(cell, waterTileSet.wideRiverBendTile, waterTileSet.wideRiverBendBaseRotationDegrees + 180f);
                return;
            case 9:
                SetTile(cell, waterTileSet.wideRiverBendTile, waterTileSet.wideRiverBendBaseRotationDegrees + 270f);
                return;
            case 1:
                SetTile(cell, waterTileSet.wideRiverRoundedEndTile, waterTileSet.wideRiverRoundedEndBaseRotationDegrees + 0f);
                return;
            case 2:
                SetTile(cell, waterTileSet.wideRiverRoundedEndTile, waterTileSet.wideRiverRoundedEndBaseRotationDegrees + 90f);
                return;
            case 4:
                SetTile(cell, waterTileSet.wideRiverRoundedEndTile, waterTileSet.wideRiverRoundedEndBaseRotationDegrees + 180f);
                return;
            case 8:
                SetTile(cell, waterTileSet.wideRiverRoundedEndTile, waterTileSet.wideRiverRoundedEndBaseRotationDegrees + 270f);
                return;
            default:
                SetTile(cell, waterTileSet.wideRiverStraightTile, 0f);
                return;
        }
    }

    void SetTile(Vector3Int cell, TileBase tile, float rotationDegrees)
    {
        groundTilemap.SetTile(cell, tile);
        groundTilemap.SetTransformMatrix(
            cell,
            Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, 0f, rotationDegrees), Vector3.one));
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
