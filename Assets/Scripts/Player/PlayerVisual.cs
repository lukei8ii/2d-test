using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class PlayerVisual : MonoBehaviour
{
    public Color bodyColor = Color.green;
    public Vector2 indicatorSize = new Vector2(0.25f, 0.25f);

    static Sprite indicatorSprite;

    SpriteRenderer sr;
    GameObject indicator;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = bodyColor;

        // Create a small child indicator that shows facing/aim direction
        indicator = new GameObject("AimIndicator");
        indicator.transform.parent = transform;
        var indSr = indicator.AddComponent<SpriteRenderer>();
        indSr.sprite = GetIndicatorSprite();
        indSr.color = Color.yellow;
        indSr.sortingOrder = sr.sortingOrder + 1;
        indicator.transform.localScale = new Vector3(indicatorSize.x, indicatorSize.y, 1f);
        indicator.transform.localPosition = Vector3.up * 0.6f;
    }

    static Sprite GetIndicatorSprite()
    {
        if (indicatorSprite != null)
        {
            return indicatorSprite;
        }

        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, Color.white);
        tex.filterMode = FilterMode.Point;
        tex.Apply();

        indicatorSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        return indicatorSprite;
    }

    void LateUpdate()
    {
        var pc = GetComponent<PlayerController>();
        if (pc == null || indicator == null) return;

        if (indicator.activeSelf != ColliderDebugView.IsEnabled)
        {
            indicator.SetActive(ColliderDebugView.IsEnabled);
        }

        if (!ColliderDebugView.IsEnabled) return;

        Vector2 dir = pc.GetLastMoveDirection();
        if (dir.sqrMagnitude < 0.01f) return;

        // Determine primary compass direction
        if (Mathf.Abs(dir.x) > Mathf.Abs(dir.y))
        {
            // Left or Right
            indicator.transform.localPosition = new Vector3(Mathf.Sign(dir.x) * 0.6f, 0f, 0f);
            indicator.transform.localRotation = Quaternion.identity;
        }
        else
        {
            // Up or Down
            indicator.transform.localPosition = new Vector3(0f, Mathf.Sign(dir.y) * 0.6f, 0f);
            indicator.transform.localRotation = Quaternion.identity;
        }

        var indicatorRenderer = indicator.GetComponent<SpriteRenderer>();
        if (sr != null && indicatorRenderer != null)
        {
            indicatorRenderer.sortingOrder = sr.sortingOrder + 1;
        }
    }
}
