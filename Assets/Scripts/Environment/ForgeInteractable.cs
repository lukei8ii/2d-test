using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Collider2D))]
public class ForgeInteractable : MonoBehaviour, IPlayerInteractable
{
    public string displayName = "Forge";
    public Collider2D interactionZone;
    [SerializeField] bool isOn;
    public Sprite offSprite;
    public Sprite onSprite;
    public AudioClip loopSfx;
    public float sfxVolumeMin = 0.92f;
    public float sfxVolumeMax = 1f;
    public float sfxPitchMin = 0.94f;
    public float sfxPitchMax = 1.06f;

    SpriteRenderer spriteRenderer;
    Collider2D attachedCollider;
    AudioSource audioSource;

    public bool IsOn => isOn;

    void Awake()
    {
        CacheComponents();
        ApplyVisualState();
    }

    void OnEnable()
    {
        CacheComponents();
        PlayerInteractableRegistry.Register(this);
        ApplyVisualState();
    }

    void OnDisable()
    {
        StopLoop();
        PlayerInteractableRegistry.Unregister(this);
    }

    void OnValidate()
    {
        CacheComponents();
        ApplyVisualState();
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
        if (zone == null)
        {
            return Vector2.Distance(transform.position, worldPosition) <= extraRange;
        }

        if (zone.OverlapPoint(worldPosition))
        {
            return true;
        }

        Vector2 closestPoint = zone.ClosestPoint(worldPosition);
        return Vector2.Distance(closestPoint, worldPosition) <= extraRange;
    }

    public void Interact(GameObject interactor)
    {
        isOn = !isOn;
        ApplyVisualState();
        Debug.Log(displayName + (isOn ? " turned on." : " turned off."));
    }

    void CacheComponents()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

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

    void ApplyVisualState()
    {
        if (spriteRenderer == null)
        {
            return;
        }

        Sprite targetSprite = isOn ? onSprite : offSprite;
        if (targetSprite != null && spriteRenderer.sprite != targetSprite)
        {
            spriteRenderer.sprite = targetSprite;
        }

        if (!Application.isPlaying)
        {
            return;
        }

        if (isOn)
        {
            AudioVariation.PlayVariedLoop(audioSource, loopSfx, sfxVolumeMin, sfxVolumeMax, sfxPitchMin, sfxPitchMax);
        }
        else
        {
            StopLoop();
        }
    }

    void StopLoop()
    {
        if (audioSource == null)
        {
            return;
        }

        if (audioSource.isPlaying)
        {
            audioSource.Stop();
        }

        audioSource.clip = null;
    }
}
