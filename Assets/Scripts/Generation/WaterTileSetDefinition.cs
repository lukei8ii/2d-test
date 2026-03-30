using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(menuName = "Game/Generation/Water Tile Set", fileName = "WaterTileSetDefinition")]
public class WaterTileSetDefinition : ScriptableObject
{
    [Header("Base")]
    public TileBase landTile;
    public TileBase lowlandGroundTile;
    public TileBase deepWaterTile;
    
    [Header("Coast / Large Water")]
    public TileBase coastFullWaterTile;
    public TileBase coastSideTile;
    public TileBase coastOuterCurveTile;
    public TileBase coastInnerCurveTile;
    public float coastSideBaseRotationDegrees;
    public float coastOuterCurveBaseRotationDegrees;
    public float coastInnerCurveBaseRotationDegrees;

    [Header("Thin River")]
    public TileBase thinRiverStraightTile;
    public TileBase thinRiverBendTile;
    public TileBase thinRiverPondEndTile;
    public float thinRiverStraightBaseRotationDegrees;
    public float thinRiverBendBaseRotationDegrees;
    public float thinRiverPondEndBaseRotationDegrees;

    [Header("Wide River")]
    public TileBase wideRiverStraightTile;
    public TileBase wideRiverBendTile;
    public TileBase wideRiverTIntersectionTile;
    public TileBase wideRiverFourWayIntersectionTile;
    public TileBase wideRiverRoundedEndTile;
    public float wideRiverStraightBaseRotationDegrees;
    public float wideRiverBendBaseRotationDegrees;
    public float wideRiverTIntersectionBaseRotationDegrees;
    public float wideRiverFourWayIntersectionBaseRotationDegrees;
    public float wideRiverRoundedEndBaseRotationDegrees;

    [Header("Preview Notes")]
    [TextArea(2, 6)]
    public string notes =
        "Assign one canonical tile for each feature family. Land tile is used for highland terrain, lowland and deep water can be rotated for variation. Coast tiles are rotated for all sides/corners. " +
        "Thin rivers use straight, bend, and pond-end tiles. Wide rivers use straight, bend, T, 4-way, and rounded-end tiles.";
}
