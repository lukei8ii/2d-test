using UnityEngine;

public class TerrainTypeGrid
{
    readonly TerrainType[] cells;

    public Vector3Int Origin { get; }
    public int Width { get; }
    public int Height { get; }

    public TerrainTypeGrid(Vector3Int origin, int width, int height, TerrainType defaultType = TerrainType.Land)
    {
        Origin = origin;
        Width = Mathf.Max(0, width);
        Height = Mathf.Max(0, height);
        cells = new TerrainType[Width * Height];

        for (int i = 0; i < cells.Length; i++)
        {
            cells[i] = defaultType;
        }
    }

    public bool Contains(Vector3Int cell)
    {
        return cell.x >= Origin.x
            && cell.y >= Origin.y
            && cell.x < Origin.x + Width
            && cell.y < Origin.y + Height;
    }

    public TerrainType Get(Vector3Int cell)
    {
        return Contains(cell) ? cells[GetIndex(cell)] : TerrainType.Land;
    }

    public void Set(Vector3Int cell, TerrainType terrainType)
    {
        if (!Contains(cell))
        {
            return;
        }

        cells[GetIndex(cell)] = terrainType;
    }

    int GetIndex(Vector3Int cell)
    {
        int x = cell.x - Origin.x;
        int y = cell.y - Origin.y;
        return x + (y * Width);
    }
}
