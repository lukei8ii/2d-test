using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Collider2D))]
public class DroppedWeaponInteractable : MonoBehaviour, IPlayerInteractable
{
    public WeaponDefinition weapon;
    public float interactPadding = 0.15f;
    public float groundedLifetime = 5f;

    SpriteRenderer spriteRenderer;
    Collider2D interactionCollider;
    bool canBePickedUp;
    float groundedElapsed = -1f;

    void Awake()
    {
        CacheComponents();
        SyncPickupState();
    }

    void OnEnable()
    {
        CacheComponents();
        PlayerInteractableRegistry.Register(this);
        SyncPickupState();
        SubscribeToArc();
    }

    void OnDisable()
    {
        PlayerInteractableRegistry.Unregister(this);
        UnsubscribeFromArc();
    }

    void Update()
    {
        if (groundedElapsed < 0f || !canBePickedUp)
        {
            return;
        }

        groundedElapsed += Time.deltaTime;
        if (groundedElapsed >= groundedLifetime)
        {
            Destroy(gameObject);
        }
    }

    public void Initialize(WeaponDefinition definition)
    {
        CacheComponents();
        weapon = definition;
        Sprite weaponSprite = weapon != null ? weapon.worldSprite : null;

        if (spriteRenderer != null)
        {
            spriteRenderer.sprite = weaponSprite;
        }

        gameObject.name = weapon != null ? weapon.GetResolvedDisplayName() : "Weapon";
        ResizeColliderToSprite();
        SyncPickupState();
        SubscribeToArc();
    }

    public float DistanceTo(Vector2 worldPosition)
    {
        if (interactionCollider == null)
        {
            return Vector2.Distance(transform.position, worldPosition);
        }

        Vector2 closestPoint = interactionCollider.ClosestPoint(worldPosition);
        return Vector2.Distance(closestPoint, worldPosition);
    }

    public bool IsPlayerInRange(Vector2 worldPosition, float extraRange)
    {
        if (!canBePickedUp)
        {
            return false;
        }

        float allowedPadding = Mathf.Max(extraRange, interactPadding);
        if (interactionCollider == null)
        {
            return Vector2.Distance(transform.position, worldPosition) <= allowedPadding;
        }

        if (interactionCollider.OverlapPoint(worldPosition))
        {
            return true;
        }

        Vector2 closestPoint = interactionCollider.ClosestPoint(worldPosition);
        return Vector2.Distance(closestPoint, worldPosition) <= allowedPadding;
    }

    public void Interact(GameObject interactor)
    {
        if (!canBePickedUp || interactor == null)
        {
            return;
        }

        var heldWeapon = interactor.GetComponent<PlayerHeldWeapon>();
        if (heldWeapon != null && weapon != null)
        {
            heldWeapon.Equip(weapon);
        }

        string weaponName = weapon != null ? weapon.GetResolvedDisplayName() : gameObject.name;
        string weaponId = weapon != null ? weapon.GetResolvedId() : weaponName;
        Debug.Log(interactor.name + " picked up " + weaponName + " (" + weaponId + ").");
        Destroy(gameObject);
    }

    void CacheComponents()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        if (interactionCollider == null)
        {
            interactionCollider = GetComponent<Collider2D>();
        }
    }

    void ResizeColliderToSprite()
    {
        BoxCollider2D boxCollider = interactionCollider as BoxCollider2D;
        if (boxCollider == null || spriteRenderer == null || spriteRenderer.sprite == null)
        {
            return;
        }

        Bounds spriteBounds = spriteRenderer.sprite.bounds;
        boxCollider.offset = spriteBounds.center;
        boxCollider.size = spriteBounds.size;
    }

    void SubscribeToArc()
    {
        var arc = GetComponent<ThrownWeaponArc>();
        if (arc == null)
        {
            canBePickedUp = true;
            StartGroundedLifetime();
            UpdateColliderState();
            return;
        }

        arc.Landed -= HandleLanded;
        arc.Landed += HandleLanded;
        canBePickedUp = !arc.IsInFlight;
        UpdateColliderState();
    }

    void UnsubscribeFromArc()
    {
        var arc = GetComponent<ThrownWeaponArc>();
        if (arc != null)
        {
            arc.Landed -= HandleLanded;
        }
    }

    void HandleLanded()
    {
        canBePickedUp = true;
        StartGroundedLifetime();
        UpdateColliderState();
    }

    void SyncPickupState()
    {
        var arc = GetComponent<ThrownWeaponArc>();
        canBePickedUp = arc == null || !arc.IsInFlight;
        if (canBePickedUp)
        {
            StartGroundedLifetime();
        }
        UpdateColliderState();
    }

    void UpdateColliderState()
    {
        if (interactionCollider != null)
        {
            interactionCollider.enabled = canBePickedUp;
        }
    }

    void StartGroundedLifetime()
    {
        if (groundedElapsed < 0f)
        {
            groundedElapsed = 0f;
        }
    }
}
