using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
[DefaultExecutionOrder(-1000)]
public class VerticalSpriteSorter : MonoBehaviour
{
    public bool useColliderBottom = true;
    public float worldOffsetY = 0f;
    public int orderOffset = 0;
    public int pixelsPerUnitSort = 100;

    SpriteRenderer spriteRenderer;
    readonly System.Collections.Generic.List<BoxCollider2D> boxColliders = new System.Collections.Generic.List<BoxCollider2D>(16);

    void Awake()
    {
        CacheComponents();
        ApplySorting();
    }

    void OnEnable()
    {
        CacheComponents();
        ApplySorting();
    }

    void OnValidate()
    {
        CacheComponents();
        ApplySorting();
    }

    void LateUpdate()
    {
        ApplySorting();
    }

    void CacheComponents()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }
    }

    void ApplySorting()
    {
        if (spriteRenderer == null)
        {
            return;
        }

        float anchorY = transform.position.y + worldOffsetY;
        if (useColliderBottom && TryGetTopmostBoxColliderBottom(out float colliderBottomY))
        {
            anchorY = colliderBottomY + worldOffsetY;
        }
        else
        {
            anchorY = spriteRenderer.bounds.min.y + worldOffsetY;
        }

        int targetOrder = orderOffset - Mathf.RoundToInt(anchorY * pixelsPerUnitSort);
        if (spriteRenderer.sortingOrder != targetOrder)
        {
            spriteRenderer.sortingOrder = targetOrder;
        }
    }

    bool TryGetTopmostBoxColliderBottom(out float bottomY)
    {
        bottomY = 0f;

        boxColliders.Clear();
        GetComponentsInChildren(true, boxColliders);
        int colliderCount = boxColliders.Count;
        if (colliderCount == 0)
        {
            return false;
        }

        BoxCollider2D selectedCollider = null;
        float highestCenterY = float.NegativeInfinity;

        for (int i = 0; i < colliderCount; i++)
        {
            BoxCollider2D collider = boxColliders[i];
            if (collider == null || !collider.enabled)
            {
                continue;
            }

            float centerY = collider.bounds.center.y;
            if (selectedCollider == null || centerY > highestCenterY)
            {
                selectedCollider = collider;
                highestCenterY = centerY;
            }
        }

        if (selectedCollider == null)
        {
            return false;
        }

        bottomY = selectedCollider.bounds.min.y;
        return true;
    }
}
