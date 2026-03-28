using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Collider2D))]
public class BushPushOnContact : MonoBehaviour
{
    public float pushAngleDegrees = 4.5f;
    public float pushDuration = 0.14f;
    public float retriggerDelay = 0.2f;
    public float windAngleDegrees = 0.7f;
    public float windSpeed = 1f;
    public AudioClip shakeSfx;
    public float sfxVolumeMin = 0.92f;
    public float sfxVolumeMax = 1f;
    public float sfxPitchMin = 0.94f;
    public float sfxPitchMax = 1.06f;

    SpriteRenderer spriteRenderer;
    Collider2D triggerCollider;
    AudioSource audioSource;
    Vector3 baseWorldPosition;
    Quaternion baseWorldRotation;
    Vector3 baseWorldEulerAngles;
    Vector3 pivotLocalPosition;
    float pushDirectionX = 1f;
    float pushElapsed = -1f;
    float lastTriggerTime = -999f;

    void Awake()
    {
        CacheComponents();
        CacheBasePose();
    }

    void OnEnable()
    {
        CacheComponents();
        CacheBasePose();
    }

    void LateUpdate()
    {
        float windRotationDelta = GetWindRotationDelta();

        if (pushElapsed < 0f)
        {
            ApplyRotationAroundPivot(windRotationDelta);
            return;
        }

        pushElapsed += Time.deltaTime;
        float t = Mathf.Clamp01(pushElapsed / Mathf.Max(0.01f, pushDuration));
        float amount = (1f - t) * Mathf.Sin(t * Mathf.PI);
        float rotationDelta = windRotationDelta + (pushDirectionX * pushAngleDegrees * amount);
        ApplyRotationAroundPivot(rotationDelta);

        if (t >= 1f)
        {
            pushElapsed = -1f;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        TryPush(other);
    }

    void CacheComponents()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        if (triggerCollider == null)
        {
            triggerCollider = GetComponent<Collider2D>();
        }

        if (audioSource == null)
        {
            audioSource = AudioVariation.GetOrCreate2DSource(gameObject);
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
        if (spriteRenderer == null)
        {
            return Vector3.zero;
        }

        Bounds bounds = spriteRenderer.bounds;
        Vector3 pivotWorldPosition = new Vector3(bounds.center.x, bounds.min.y, transform.position.z);
        return transform.InverseTransformPoint(pivotWorldPosition);
    }

    void TryPush(Collider2D other)
    {
        if (other == null || !other.CompareTag("Player"))
        {
            return;
        }

        if (Time.time < lastTriggerTime + retriggerDelay)
        {
            return;
        }

        Vector3 interactorLocalPosition = transform.InverseTransformPoint(other.transform.position);
        pushDirectionX = interactorLocalPosition.x >= 0f ? -1f : 1f;
        pushElapsed = 0f;
        lastTriggerTime = Time.time;
        AudioVariation.PlayVariedOneShot(audioSource, shakeSfx, sfxVolumeMin, sfxVolumeMax, sfxPitchMin, sfxPitchMax);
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

        float phase = (baseWorldPosition.x * 0.41f) + (baseWorldPosition.y * 0.23f);
        return Mathf.Sin((Time.time * windSpeed) + phase) * windAngleDegrees;
    }
}
