using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public class WorkbenchInteractable : MonoBehaviour, IPlayerInteractable
{
    public string displayName = "Workbench";
    public Collider2D interactionZone;
    public Transform spawnOrigin;
    public WeaponDefinition[] weaponDefinitions;
    public Vector2 dropDirection = Vector2.down;
    public float horizontalDropSpread = 0.45f;
    public float throwDistanceMin = 0.9f;
    public float throwDistanceMax = 1.6f;
    public float interactPadding = 0.15f;
    public AudioClip spawnSfx;
    public float sfxVolumeMin = 0.92f;
    public float sfxVolumeMax = 1f;
    public float sfxPitchMin = 0.94f;
    public float sfxPitchMax = 1.06f;
    public float spawnSfxPitchMultiplier = 1.15f;

    Collider2D attachedCollider;
    AudioSource audioSource;

    void Awake()
    {
        CacheComponents();
    }

    void OnEnable()
    {
        CacheComponents();
        PlayerInteractableRegistry.Register(this);
    }

    void OnDisable()
    {
        PlayerInteractableRegistry.Unregister(this);
    }

    void OnValidate()
    {
        CacheComponents();
    }

    public float DistanceTo(Vector2 worldPosition)
    {
        Collider2D zone = GetInteractionCollider();
        if (zone == null)
        {
            return Vector2.Distance(transform.position, worldPosition);
        }

        Vector2 closestPoint = zone.ClosestPoint(worldPosition);
        return Vector2.Distance(closestPoint, worldPosition);
    }

    public bool IsPlayerInRange(Vector2 worldPosition, float extraRange)
    {
        Collider2D zone = GetInteractionCollider();
        float allowedPadding = Mathf.Max(extraRange, interactPadding);
        if (zone == null)
        {
            return Vector2.Distance(transform.position, worldPosition) <= allowedPadding;
        }

        if (zone.OverlapPoint(worldPosition))
        {
            return true;
        }

        Vector2 closestPoint = zone.ClosestPoint(worldPosition);
        return Vector2.Distance(closestPoint, worldPosition) <= allowedPadding;
    }

    public void Interact(GameObject interactor)
    {
        if (weaponDefinitions == null || weaponDefinitions.Length == 0)
        {
            Debug.LogWarning(displayName + " has no weapon definitions assigned.");
            return;
        }

        WeaponDefinition selectedWeapon = weaponDefinitions[Random.Range(0, weaponDefinitions.Length)];
        if (selectedWeapon == null)
        {
            Debug.LogWarning(displayName + " selected a null weapon definition.");
            return;
        }

        if (selectedWeapon.worldSprite == null)
        {
            Debug.LogWarning(displayName + " selected weapon " + selectedWeapon.name + " with no world sprite assigned.");
            return;
        }

        Vector2 origin = spawnOrigin != null ? (Vector2)spawnOrigin.position : (Vector2)transform.position;
        Vector2 direction = GetDropDirection();

        float distance = Random.Range(throwDistanceMin, throwDistanceMax);
        Vector2 destination = origin + direction * distance;

        DroppedWeaponSpawner.Spawn(selectedWeapon, origin, destination);
        AudioVariation.PlayVariedOneShot(
            audioSource,
            spawnSfx,
            sfxVolumeMin,
            sfxVolumeMax,
            sfxPitchMin,
            sfxPitchMax,
            spawnSfxPitchMultiplier);

        Debug.Log(displayName + " launched " + selectedWeapon.GetResolvedDisplayName() + ".");
    }

    Vector2 GetDropDirection()
    {
        Vector2 baseDirection = dropDirection.sqrMagnitude > 0.001f ? dropDirection.normalized : Vector2.down;
        Vector2 spreadDirection = baseDirection + new Vector2(Random.Range(-horizontalDropSpread, horizontalDropSpread), 0f);
        if (spreadDirection.sqrMagnitude < 0.001f)
        {
            return baseDirection;
        }

        if (spreadDirection.y > -0.05f)
        {
            spreadDirection.y = -0.05f;
        }

        return spreadDirection.normalized;
    }

    void CacheComponents()
    {
        if (attachedCollider == null)
        {
            attachedCollider = GetComponent<Collider2D>();
        }

        if (audioSource == null)
        {
            audioSource = AudioVariation.GetOrCreate2DSource(gameObject);
        }

        if (interactionZone == null)
        {
            interactionZone = FindInteractionZone();
        }
    }

    Collider2D GetInteractionCollider()
    {
        if (interactionZone != null)
        {
            return interactionZone;
        }

        return attachedCollider;
    }

    Collider2D FindInteractionZone()
    {
        foreach (var collider in GetComponentsInChildren<Collider2D>(true))
        {
            if (collider == attachedCollider)
            {
                continue;
            }

            if (collider.isTrigger)
            {
                return collider;
            }
        }

        return null;
    }
}
