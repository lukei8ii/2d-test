using UnityEngine;

public static class WaterTileOrientationUtility
{
    public static readonly NamedRotation[] ThinRiverStraightPreviewRotations =
    {
        new NamedRotation("Up+Down", 0f),
        new NamedRotation("Left+Right", 90f),
    };

    public static readonly NamedRotation[] ThinRiverBendPreviewRotations =
    {
        new NamedRotation("Up+Right", GetThinRiverRotationForMask(3)),
        new NamedRotation("Right+Down", GetThinRiverRotationForMask(6)),
        new NamedRotation("Down+Left", GetThinRiverRotationForMask(12)),
        new NamedRotation("Up+Left", GetThinRiverRotationForMask(9)),
    };

    public static readonly NamedRotation[] ThinRiverPondEndPreviewRotations =
    {
        new NamedRotation("Connected Up", GetThinRiverPondEndRotationForMask(1)),
        new NamedRotation("Connected Right", GetThinRiverPondEndRotationForMask(2)),
        new NamedRotation("Connected Down", GetThinRiverPondEndRotationForMask(4)),
        new NamedRotation("Connected Left", GetThinRiverPondEndRotationForMask(8)),
    };

    public static float GetCoastSideRotationForMask(int mask, float baseRotationDegrees = 0f)
    {
        switch (mask)
        {
            case 1: return baseRotationDegrees + 0f;
            case 2: return baseRotationDegrees + 270f;
            case 4: return baseRotationDegrees + 180f;
            case 8: return baseRotationDegrees + 90f;
            default: return baseRotationDegrees;
        }
    }

    public static float GetCoastOuterCurveRotationForMask(int mask, float baseRotationDegrees = 0f)
    {
        switch (mask)
        {
            case 3: return baseRotationDegrees + 0f;
            case 6: return baseRotationDegrees + 270f;
            case 12: return baseRotationDegrees + 180f;
            case 9: return baseRotationDegrees + 90f;
            default: return baseRotationDegrees;
        }
    }

    public static float GetCoastInnerCurveRotationForMask(int mask, float baseRotationDegrees = 0f)
    {
        switch (mask)
        {
            case 7: return baseRotationDegrees + 90f;
            case 11: return baseRotationDegrees + 0f;
            case 13: return baseRotationDegrees + 270f;
            case 14: return baseRotationDegrees + 180f;
            default: return baseRotationDegrees;
        }
    }

    public static float GetCoastSideRotationForWaterMask(int waterMask, float baseRotationDegrees = 0f)
    {
        switch (waterMask)
        {
            // Water-cell coast rendering uses "missing side" semantics:
            // 14 = missing Up, 13 = missing Right, 11 = missing Down, 7 = missing Left.
            // We derive the sprite orientation from the existing side preview contract.
            case 14: return GetCoastSideRotationForMask(4, baseRotationDegrees);
            case 13: return GetCoastSideRotationForMask(8, baseRotationDegrees);
            case 11: return GetCoastSideRotationForMask(1, baseRotationDegrees);
            case 7: return GetCoastSideRotationForMask(2, baseRotationDegrees);
            default: return baseRotationDegrees;
        }
    }

    public static float GetThinRiverRotationForMask(int mask, float baseRotationDegrees = 0f)
    {
        switch (mask)
        {
            case 5: return baseRotationDegrees + 0f;
            case 10: return baseRotationDegrees + 90f;
            case 3: return baseRotationDegrees + 90f;
            case 6: return baseRotationDegrees + 0f;
            case 12: return baseRotationDegrees + 270f;
            case 9: return baseRotationDegrees + 180f;
            default: return baseRotationDegrees;
        }
    }

    public static float GetThinRiverPondEndRotationForMask(int mask, float baseRotationDegrees = 0f)
    {
        switch (mask)
        {
            case 1: return baseRotationDegrees + 0f;
            case 2: return baseRotationDegrees + 270f;
            case 4: return baseRotationDegrees + 180f;
            case 8: return baseRotationDegrees + 90f;
            default: return baseRotationDegrees;
        }
    }

    public static float GetWideRiverRotationForMask(int mask, float baseRotationDegrees = 0f)
    {
        switch (mask)
        {
            case 15: return baseRotationDegrees + 0f;
            case 7: return baseRotationDegrees + 0f;
            case 14: return baseRotationDegrees + 270f;
            case 13: return baseRotationDegrees + 180f;
            case 11: return baseRotationDegrees + 90f;
            case 5: return baseRotationDegrees + 0f;
            case 10: return baseRotationDegrees + 270f;
            case 3: return baseRotationDegrees + 0f;
            case 6: return baseRotationDegrees + 270f;
            case 12: return baseRotationDegrees + 180f;
            case 9: return baseRotationDegrees + 90f;
            case 1: return baseRotationDegrees + 0f;
            case 2: return baseRotationDegrees + 270f;
            case 4: return baseRotationDegrees + 180f;
            case 8: return baseRotationDegrees + 90f;
            default: return baseRotationDegrees;
        }
    }

    public readonly struct NamedRotation
    {
        public NamedRotation(string label, float rotationDegrees)
        {
            Label = label;
            RotationDegrees = rotationDegrees;
        }

        public string Label { get; }
        public float RotationDegrees { get; }
    }
}
