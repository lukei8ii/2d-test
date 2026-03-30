using UnityEngine;

public enum TopographyCoastSide
{
    Bottom,
    Right,
    Top,
    Left,
}

[CreateAssetMenu(menuName = "Game/Generation/Water Generation Settings", fileName = "WaterGenerationSettings")]
public class WaterGenerationSettings : ScriptableObject
{
    [Header("Topography")]
    public TopographyCoastSide coastSide = TopographyCoastSide.Bottom;
    [Min(0.001f)] public float baseNoiseScale = 0.035f;
    [Min(0.001f)] public float detailNoiseScale = 0.08f;
    [Range(0f, 1f)] public float detailNoiseStrength = 0.35f;
    [Range(0f, 1f)] public float coastFalloffStrength = 0.55f;
    [Range(0f, 1f)] public float deepWaterThreshold = 0.24f;
    [Range(0f, 1f)] public float shallowWaterThreshold = 0.34f;
    [Range(0f, 1f)] public float lowlandThreshold = 0.58f;
    [Min(0)] public int blurPasses = 1;

    [Header("Rivers")]
    [Min(1)] public int riverFlowThreshold = 40;
}
