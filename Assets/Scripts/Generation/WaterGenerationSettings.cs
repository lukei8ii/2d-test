using UnityEngine;

[CreateAssetMenu(menuName = "Game/Generation/Water Generation Settings", fileName = "WaterGenerationSettings")]
public class WaterGenerationSettings : ScriptableObject
{
    [Header("Coastline")]
    public bool allowCoastline;
    [Range(0, 100)] public int coastlineChancePercent = 25;
    public int coastlineMinDepth = 4;
    public int coastlineMaxDepth = 9;

    [Header("Thin River")]
    public bool allowThinRiver = true;
    [Range(0, 100)] public int thinRiverChancePercent = 40;
    public Vector2Int thinRiverLengthRange = new Vector2Int(10, 26);
    public int thinRiverMinTurns = 2;
    public int thinRiverMaxTurns = 7;

    [Header("Wide River")]
    public bool allowWideRiver = true;
    [Range(0, 100)] public int wideRiverChancePercent = 35;
    public Vector2Int wideRiverLengthRange = new Vector2Int(10, 28);
    public int wideRiverMinTurns = 1;
    public int wideRiverMaxTurns = 5;

    [Header("Shared Rules")]
    public int interiorSourceMarginTiles = 4;
    public int maxPlacementRetries = 24;
}
