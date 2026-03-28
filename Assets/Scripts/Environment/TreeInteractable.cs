using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public class TreeInteractable : MonoBehaviour, IPlayerInteractable
{
    public string displayName = "Tree";
    public Collider2D interactionZone;
    public float interactPadding = 0.1f;
    public float pushDistance = 0.08f;
    public float pushAngleDegrees = 4f;
    public float pushDuration = 0.25f;
    public float windAngleDegrees = 1.1f;
    public float windSpeed = 0.7f;
    public AudioClip interactSfx;
    public float sfxVolumeMin = 0.92f;
    public float sfxVolumeMax = 1f;
    public float sfxPitchMin = 0.94f;
    public float sfxPitchMax = 1.06f;

    Collider2D attachedCollider;
    AudioSource audioSource;
    Vector3 baseWorldPosition;
    Quaternion baseWorldRotation;
    Vector3 baseWorldEulerAngles;
    Vector3 pivotLocalPosition;
    Vector2 pushDirection = Vector2.right;
    float pushElapsed = -1f;

    void Awake()
    {
        CacheComponents();
        CacheBasePose();
    }

    void OnEnable()
    {
        CacheComponents();
        CacheBasePose();
        PlayerInteractableRegistry.Register(this);
    }

    void OnDisable()
    {
        PlayerInteractableRegistry.Unregister(this);
    }

    void Update()
    {
        float windRotationDelta = GetWindRotationDelta();

        if (pushElapsed < 0f)
        {
            ApplyRotationAroundPivot(windRotationDelta);
            return;
        }

        pushElapsed += Time.deltaTime;
        float t = Mathf.Clamp01(pushElapsed / Mathf.Max(0.01f, pushDuration));
        float envelope = 1f - t;
        float wave = Mathf.Sin(t * Mathf.PI);
        float amount = envelope * wave;

        float rotationDelta = windRotationDelta - (pushDirection.x * pushAngleDegrees * amount);
        ApplyRotationAroundPivot(rotationDelta);

        if (t >= 1f)
        {
            pushElapsed = -1f;
        }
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
        AudioVariation.PlayVariedOneShot(audioSource, interactSfx, sfxVolumeMin, sfxVolumeMax, sfxPitchMin, sfxPitchMax);

        Vector2 direction = ((Vector2)transform.position - (Vector2)interactor.transform.position);
        if (direction.sqrMagnitude < 0.0001f)
        {
            direction = Vector2.right;
        }

        Vector3 interactorLocalPosition = transform.InverseTransformPoint(interactor.transform.position);
        float horizontalSign = interactorLocalPosition.x >= 0f ? -1f : 1f;
        pushDirection = new Vector2(horizontalSign, 0f);
        pushElapsed = 0f;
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

    void CacheBasePose()
    {
        baseWorldPosition = transform.position;
        baseWorldRotation = transform.rotation;
        baseWorldEulerAngles = transform.eulerAngles;
        pivotLocalPosition = FindPivotLocalPosition();
    }

    Vector3 FindPivotLocalPosition()
    {
        if (attachedCollider == null)
        {
            return Vector3.zero;
        }

        Bounds bounds = attachedCollider.bounds;
        Vector3 pivotWorldPosition = new Vector3(bounds.center.x, bounds.min.y, transform.position.z);
        return transform.InverseTransformPoint(pivotWorldPosition);
    }

    void ApplyRotationAroundPivot(float rotationDeltaZ)
    {
        Quaternion rotation = Quaternion.Euler(
            baseWorldEulerAngles.x,
            baseWorldEulerAngles.y,
            baseWorldEulerAngles.z + rotationDeltaZ);
        Vector3 basePivotWorldPosition = baseWorldPosition + (baseWorldRotation * pivotLocalPosition);
        Vector3 rotatedPivotOffset = rotation * pivotLocalPosition;

        transform.rotation = rotation;
        transform.position = basePivotWorldPosition - rotatedPivotOffset;
    }

    float GetWindRotationDelta()
    {
        if (windAngleDegrees <= 0f || windSpeed <= 0f)
        {
            return 0f;
        }

        float phase = (baseWorldPosition.x * 0.37f) + (baseWorldPosition.y * 0.19f);
        return Mathf.Sin((Time.time * windSpeed) + phase) * windAngleDegrees;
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
