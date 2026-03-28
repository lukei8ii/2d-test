using UnityEngine;

[System.Serializable]
public enum WeaponRole
{
    Offensive,
    Defensive
}

[System.Serializable]
public enum WeaponPreviewFacing
{
    Right,
    Left,
    Up,
    Down
}

[CreateAssetMenu(menuName = "Game/Weapon Definition", fileName = "WeaponDefinition")]
public class WeaponDefinition : ScriptableObject
{
    public string weaponId;
    public string displayName;
    public Sprite worldSprite;
    public WeaponRole role = WeaponRole.Offensive;
    public bool requiresFreeOffHand;
    public Vector2 gripLocalOffset;
    public float rightEquippedRotationDegrees = 270f;
    public bool rightFlipXWhenEquipped;
    public bool rightFlipYWhenEquipped;
    public bool renderOnTopWhenFacingRight;
    public float leftEquippedRotationDegrees = 90f;
    public bool leftFlipXWhenEquipped;
    public bool leftFlipYWhenEquipped;
    public bool renderOnTopWhenFacingLeft;
    public float upEquippedRotationDegrees;
    public bool upFlipXWhenEquipped;
    public bool upFlipYWhenEquipped;
    public bool renderOnTopWhenFacingUp;
    public float downEquippedRotationDegrees = 180f;
    public bool downFlipXWhenEquipped;
    public bool downFlipYWhenEquipped;
    public bool renderOnTopWhenFacingDown;
    public Vector2 equippedLocalScale = Vector2.one;

    public string GetResolvedId()
    {
        if (!string.IsNullOrWhiteSpace(weaponId))
        {
            return weaponId.Trim();
        }

        return name;
    }

    public string GetResolvedDisplayName()
    {
        if (!string.IsNullOrWhiteSpace(displayName))
        {
            return displayName.Trim();
        }

        if (worldSprite != null && !string.IsNullOrWhiteSpace(worldSprite.name))
        {
            return worldSprite.name;
        }

        return name;
    }

    public float GetEquippedRotationDegrees(Vector2 facing)
    {
        if (Mathf.Abs(facing.x) > Mathf.Abs(facing.y))
        {
            return facing.x >= 0f ? rightEquippedRotationDegrees : leftEquippedRotationDegrees;
        }

        return facing.y >= 0f ? upEquippedRotationDegrees : downEquippedRotationDegrees;
    }

    public bool GetFlipXWhenEquipped(Vector2 facing)
    {
        if (Mathf.Abs(facing.x) > Mathf.Abs(facing.y))
        {
            return facing.x >= 0f ? rightFlipXWhenEquipped : leftFlipXWhenEquipped;
        }

        return facing.y >= 0f ? upFlipXWhenEquipped : downFlipXWhenEquipped;
    }

    public bool GetFlipYWhenEquipped(Vector2 facing)
    {
        if (Mathf.Abs(facing.x) > Mathf.Abs(facing.y))
        {
            return facing.x >= 0f ? rightFlipYWhenEquipped : leftFlipYWhenEquipped;
        }

        return facing.y >= 0f ? upFlipYWhenEquipped : downFlipYWhenEquipped;
    }

    public bool ShouldRenderOnTopWhenFacingUp()
    {
        return renderOnTopWhenFacingUp;
    }

    public bool ShouldRenderOnTopWhenFacingDown()
    {
        return renderOnTopWhenFacingDown;
    }

    public bool ShouldRenderOnTop(Vector2 facing)
    {
        if (Mathf.Abs(facing.x) > Mathf.Abs(facing.y))
        {
            return facing.x >= 0f ? renderOnTopWhenFacingRight : renderOnTopWhenFacingLeft;
        }

        return facing.y >= 0f ? renderOnTopWhenFacingUp : renderOnTopWhenFacingDown;
    }
}
