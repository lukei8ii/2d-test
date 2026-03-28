using UnityEngine;

public static class DroppedWeaponSpawner
{
    public static GameObject Spawn(WeaponDefinition weapon, Vector2 origin, Vector2 destination)
    {
        if (weapon == null || weapon.worldSprite == null)
        {
            return null;
        }

        var droppedWeapon = new GameObject(weapon.GetResolvedDisplayName());
        droppedWeapon.transform.position = origin;

        var spriteRenderer = droppedWeapon.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = weapon.worldSprite;

        var collider = droppedWeapon.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;

        var thrownWeaponArc = droppedWeapon.AddComponent<ThrownWeaponArc>();
        thrownWeaponArc.Initialize(origin, destination, weapon.worldSprite);

        droppedWeapon.AddComponent<DroppedWeaponInteractable>().Initialize(weapon);
        return droppedWeapon;
    }
}
