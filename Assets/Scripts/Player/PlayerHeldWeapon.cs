using UnityEngine;

[DisallowMultipleComponent]
public class PlayerHeldWeapon : MonoBehaviour
{
    public string frontHandSocketName = "FrontHandSocket";
    public string backHandSocketName = "BackHandSocket";
    public bool useSocketRotation = true;
    public Vector2 frontHandHorizontalOffset = new Vector2(0.45f, 0.15f);
    public Vector2 frontHandVerticalOffset = new Vector2(0f, 0.55f);
    public Vector2 backHandHorizontalOffset = new Vector2(-0.2f, 0.05f);
    public Vector2 backHandVerticalOffset = new Vector2(0f, -0.15f);
    public int frontHandSortingOrderOffset = 1;
    public int backHandSortingOrderOffset = -1;
    public float dropDistanceMin = 0.45f;
    public float dropDistanceMax = 0.8f;
    public AudioClip equipSfx;
    public float equipSfxVolumeMin = 0.92f;
    public float equipSfxVolumeMax = 1f;
    public float equipSfxPitchMin = 0.94f;
    public float equipSfxPitchMax = 1.06f;

    SpriteRenderer playerRenderer;
    SpriteRenderer frontHandRenderer;
    SpriteRenderer backHandRenderer;
    PlayerController playerController;
    AudioSource audioSource;
    Transform frontHandSocket;
    Transform backHandSocket;
    WeaponDefinition frontHandWeapon;
    WeaponDefinition backHandWeapon;

    public WeaponDefinition FrontHandWeapon => frontHandWeapon;
    public WeaponDefinition BackHandWeapon => backHandWeapon;

    void Awake()
    {
        playerRenderer = GetComponent<SpriteRenderer>();
        playerController = GetComponent<PlayerController>();
        audioSource = AudioVariation.GetOrCreate2DSource(gameObject);
        CacheSockets();
        EnsureWeaponRenderers();
        RefreshVisuals();
    }

    void LateUpdate()
    {
        if (frontHandRenderer == null || backHandRenderer == null)
        {
            EnsureWeaponRenderers();
        }

        if (frontHandSocket == null || backHandSocket == null)
        {
            CacheSockets();
        }

        if (frontHandRenderer == null || backHandRenderer == null || playerController == null)
        {
            return;
        }

        Vector2 facing = playerController.GetLastMoveDirection();
        if (facing.sqrMagnitude < 0.001f)
        {
            facing = Vector2.down;
        }

        UpdateHandVisual(frontHandRenderer, true, facing);
        UpdateHandVisual(backHandRenderer, false, facing);
    }

    public void Equip(WeaponDefinition weapon)
    {
        if (weapon == null)
        {
            return;
        }

        Vector2 dropOrigin = transform.position;
        bool equippedChanged = false;

        if (weapon.role == WeaponRole.Defensive)
        {
            if (frontHandWeapon != null && frontHandWeapon.requiresFreeOffHand)
            {
                DropEquippedWeapon(ref frontHandWeapon, dropOrigin, true);
            }

            DropEquippedWeapon(ref backHandWeapon, dropOrigin, false);
            backHandWeapon = weapon;
            equippedChanged = true;
        }
        else
        {
            DropEquippedWeapon(ref frontHandWeapon, dropOrigin, true);
            frontHandWeapon = weapon;
            equippedChanged = true;

            if (weapon.requiresFreeOffHand)
            {
                DropEquippedWeapon(ref backHandWeapon, dropOrigin, false);
            }
        }

        RefreshVisuals();

        if (equippedChanged)
        {
            AudioVariation.PlayVariedOneShot(
                audioSource,
                equipSfx,
                equipSfxVolumeMin,
                equipSfxVolumeMax,
                equipSfxPitchMin,
                equipSfxPitchMax);
        }
    }

    void UpdateHandVisual(SpriteRenderer handRenderer, bool isFrontHand, Vector2 facing)
    {
        if (handRenderer == null)
        {
            return;
        }

        WeaponDefinition equippedWeapon = isFrontHand ? frontHandWeapon : backHandWeapon;
        Transform socket = isFrontHand ? frontHandSocket : backHandSocket;
        if (socket != null)
        {
            ApplySocketPose(handRenderer.transform, socket, facing, equippedWeapon);
        }
        else
        {
            bool isHorizontal = Mathf.Abs(facing.x) > Mathf.Abs(facing.y);
            Vector2 offset = GetHandOffset(isFrontHand, isHorizontal, facing);
            handRenderer.transform.localPosition = offset;

            float equippedRotation = equippedWeapon != null ? equippedWeapon.GetEquippedRotationDegrees(facing) : 0f;
            handRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, equippedRotation);
            ApplyGripOffset(handRenderer.transform, equippedWeapon, facing);
            ApplySpriteFlip(handRenderer, equippedWeapon, facing);
        }

        if (socket != null)
        {
            ApplySpriteFlip(handRenderer, equippedWeapon, facing);
        }

        if (playerRenderer != null)
        {
            int orderOffset = GetSortingOrderOffset(isFrontHand, facing);
            handRenderer.sortingLayerID = playerRenderer.sortingLayerID;
            handRenderer.sortingLayerName = playerRenderer.sortingLayerName;
            handRenderer.sortingOrder = playerRenderer.sortingOrder + orderOffset;
        }
    }

    int GetSortingOrderOffset(bool isFrontHand, Vector2 facing)
    {
        WeaponDefinition equippedWeapon = isFrontHand ? frontHandWeapon : backHandWeapon;
        if (equippedWeapon == null || !equippedWeapon.ShouldRenderOnTop(facing))
        {
            return backHandSortingOrderOffset;
        }

        return frontHandSortingOrderOffset;
    }

    Vector2 GetHandOffset(bool isFrontHand, bool isHorizontal, Vector2 facing)
    {
        if (isHorizontal)
        {
            float xSign = Mathf.Sign(facing.x);
            Vector2 source = isFrontHand ? frontHandHorizontalOffset : backHandHorizontalOffset;
            return new Vector2(xSign * Mathf.Abs(source.x), source.y);
        }

        Vector2 verticalSource = isFrontHand ? frontHandVerticalOffset : backHandVerticalOffset;
        return new Vector2(verticalSource.x, Mathf.Sign(facing.y) * Mathf.Abs(verticalSource.y));
    }

    void ApplySocketPose(Transform weaponTransform, Transform socket, Vector2 facing, WeaponDefinition equippedWeapon)
    {
        Vector3 socketLocalPosition = socket.localPosition;
        bool mirrorX = playerRenderer != null && playerRenderer.flipX && Mathf.Abs(facing.x) > Mathf.Abs(facing.y);
        if (mirrorX)
        {
            socketLocalPosition.x = -socketLocalPosition.x;
        }

        weaponTransform.localPosition = socketLocalPosition;
        float equippedRotation = equippedWeapon != null ? equippedWeapon.GetEquippedRotationDegrees(facing) : 0f;
        weaponTransform.localRotation = Quaternion.Euler(0f, 0f, equippedRotation);

        ApplyGripOffset(weaponTransform, equippedWeapon, facing);
    }

    void ApplyGripOffset(Transform weaponTransform, WeaponDefinition equippedWeapon, Vector2 facing)
    {
        if (equippedWeapon == null)
        {
            weaponTransform.localScale = Vector3.one;
            return;
        }

        Vector2 gripOffset = equippedWeapon.gripLocalOffset;
        bool shouldFlipX = equippedWeapon.GetFlipXWhenEquipped(facing);
        bool shouldFlipY = equippedWeapon.GetFlipYWhenEquipped(facing);

        if (shouldFlipX)
        {
            gripOffset.x = -gripOffset.x;
        }

        if (shouldFlipY)
        {
            gripOffset.y = -gripOffset.y;
        }

        weaponTransform.localPosition -= weaponTransform.localRotation * (Vector3)gripOffset;

        Vector2 equippedScale = equippedWeapon.equippedLocalScale;
        float scaleX = Mathf.Approximately(equippedScale.x, 0f) ? 1f : Mathf.Abs(equippedScale.x);
        float scaleY = Mathf.Approximately(equippedScale.y, 0f) ? 1f : Mathf.Abs(equippedScale.y);
        weaponTransform.localScale = new Vector3(scaleX, scaleY, 1f);
    }

    void ApplySpriteFlip(SpriteRenderer handRenderer, WeaponDefinition equippedWeapon, Vector2 facing)
    {
        if (handRenderer == null)
        {
            return;
        }

        if (equippedWeapon == null)
        {
            handRenderer.flipX = false;
            handRenderer.flipY = false;
            return;
        }

        handRenderer.flipX = equippedWeapon.GetFlipXWhenEquipped(facing);
        handRenderer.flipY = equippedWeapon.GetFlipYWhenEquipped(facing);
    }

    void CacheSockets()
    {
        if (frontHandSocket == null && !string.IsNullOrWhiteSpace(frontHandSocketName))
        {
            frontHandSocket = transform.Find(frontHandSocketName);
        }

        if (backHandSocket == null && !string.IsNullOrWhiteSpace(backHandSocketName))
        {
            backHandSocket = transform.Find(backHandSocketName);
        }
    }

    void EnsureWeaponRenderers()
    {
        frontHandRenderer = EnsureWeaponRenderer("FrontHandWeapon");
        backHandRenderer = EnsureWeaponRenderer("BackHandWeapon");
    }

    SpriteRenderer EnsureWeaponRenderer(string childName)
    {
        Transform existing = transform.Find(childName);
        if (existing != null)
        {
            var existingRenderer = existing.GetComponent<SpriteRenderer>();
            if (existingRenderer != null)
            {
                return existingRenderer;
            }
        }

        var weaponObject = new GameObject(childName);
        weaponObject.transform.SetParent(transform, false);
        return weaponObject.AddComponent<SpriteRenderer>();
    }

    void RefreshVisuals()
    {
        RefreshHandVisual(frontHandRenderer, frontHandWeapon);
        RefreshHandVisual(backHandRenderer, backHandWeapon);
    }

    void RefreshHandVisual(SpriteRenderer handRenderer, WeaponDefinition weapon)
    {
        if (handRenderer == null)
        {
            return;
        }

        Sprite equippedSprite = weapon != null ? weapon.worldSprite : null;
        handRenderer.sprite = equippedSprite;
        handRenderer.enabled = equippedSprite != null;
    }

    void DropEquippedWeapon(ref WeaponDefinition equippedWeapon, Vector2 origin, bool isFrontHand)
    {
        if (equippedWeapon == null)
        {
            return;
        }

        Vector2 direction = GetDropDirection(isFrontHand);
        float distance = Random.Range(dropDistanceMin, dropDistanceMax);
        Vector2 destination = origin + direction * distance;
        DroppedWeaponSpawner.Spawn(equippedWeapon, origin, destination);
        equippedWeapon = null;
    }

    Vector2 GetDropDirection(bool isFrontHand)
    {
        Vector2 facing = playerController != null ? playerController.GetLastMoveDirection() : Vector2.down;
        if (facing.sqrMagnitude < 0.001f)
        {
            facing = Vector2.down;
        }

        Vector2 forward = facing.normalized;
        Vector2 sideways = new Vector2(forward.y, -forward.x);
        Vector2 direction = isFrontHand ? forward + (sideways * 0.35f) : (forward * 0.35f) - (sideways * 0.45f);
        if (direction.sqrMagnitude < 0.001f)
        {
            direction = Vector2.down;
        }

        if (direction.y > -0.05f)
        {
            direction.y = -0.05f;
        }

        return direction.normalized;
    }
}
