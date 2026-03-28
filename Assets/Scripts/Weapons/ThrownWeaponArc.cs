using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public class ThrownWeaponArc : MonoBehaviour
{
    public float flightDuration = 0.45f;
    public float bounceDuration = 0.18f;
    public float arcHeight = 0.9f;
    public float bounceHeight = 0.25f;
    public float bounceDistance = 0.2f;
    public float flightSpinDegrees = 540f;
    public float bounceSpinDegrees = 6f;

    Vector2 launchStart;
    Vector2 landingPoint;
    Vector2 bounceEnd;
    Vector2 travelDirection;
    float elapsed;
    float startRotationZ;
    float bounceStartRotationZ;
    float restRotationZ;
    SpriteRenderer spriteRenderer;
    bool hasLanded;

    public bool IsInFlight { get; private set; }
    public System.Action Landed;

    public void Initialize(Vector2 start, Vector2 destination, Sprite sprite)
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
        {
            spriteRenderer.sprite = sprite;
            spriteRenderer.sortingOrder = 5000;
        }

        launchStart = start;
        landingPoint = destination;
        travelDirection = (landingPoint - launchStart).sqrMagnitude > 0.0001f
            ? (landingPoint - launchStart).normalized
            : Vector2.right;
        bounceEnd = landingPoint + travelDirection * bounceDistance;
        startRotationZ = Random.Range(0f, 360f);
        bounceStartRotationZ = startRotationZ + flightSpinDegrees;
        restRotationZ = CalculateRestRotation();
        elapsed = 0f;
        hasLanded = false;
        IsInFlight = true;
        transform.position = launchStart;
        transform.rotation = Quaternion.Euler(0f, 0f, startRotationZ);
    }

    void Update()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        elapsed += Time.deltaTime;

        if (elapsed <= flightDuration)
        {
            float t = Mathf.Clamp01(elapsed / flightDuration);
            Vector2 ground = Vector2.Lerp(launchStart, landingPoint, t);
            float height = 4f * arcHeight * t * (1f - t);
            transform.position = new Vector3(ground.x, ground.y + height, 0f);
            SetRotation(Mathf.Lerp(startRotationZ, bounceStartRotationZ, t));
            return;
        }

        float bounceElapsed = elapsed - flightDuration;
        if (bounceElapsed <= bounceDuration)
        {
            float t = Mathf.Clamp01(bounceElapsed / bounceDuration);
            Vector2 ground = Vector2.Lerp(landingPoint, bounceEnd, t);
            float height = 4f * bounceHeight * t * (1f - t);
            transform.position = new Vector3(ground.x, ground.y + height, 0f);
            float quickSettleT = 1f - Mathf.Pow(1f - t, 4f);
            float impactRotation = restRotationZ + bounceSpinDegrees;
            float dampedRotation = Mathf.LerpAngle(impactRotation, restRotationZ, quickSettleT);
            SetRotation(dampedRotation);
            return;
        }

        transform.position = new Vector3(bounceEnd.x, bounceEnd.y, 0f);
        SetRotation(restRotationZ);
        if (spriteRenderer != null)
        {
            spriteRenderer.sortingOrder = 0;
        }

        if (GetComponent<VerticalSpriteSorter>() == null)
        {
            gameObject.AddComponent<VerticalSpriteSorter>();
        }

        if (!hasLanded)
        {
            hasLanded = true;
            IsInFlight = false;
            Landed?.Invoke();
        }

        Destroy(this);
    }

    float CalculateRestRotation()
    {
        float facingAngle = Mathf.Atan2(travelDirection.y, travelDirection.x) * Mathf.Rad2Deg;
        float snappedOffset = Random.value < 0.5f ? 0f : 180f;
        return facingAngle + snappedOffset + Random.Range(-18f, 18f);
    }

    void SetRotation(float rotationZ)
    {
        transform.rotation = Quaternion.Euler(0f, 0f, rotationZ);
    }
}
