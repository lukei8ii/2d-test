using UnityEngine;

[DisallowMultipleComponent]
public class ColliderDebugView : MonoBehaviour
{
    public static bool IsEnabled = false;

    public Color debugColor = new Color(1f, 0.92f, 0.16f, 0.95f);
    public KeyCode toggleKey = KeyCode.F3;

    static Material sharedMaterial;
    static int lastToggleFrame = -1;

    Collider2D targetCollider;
    LineRenderer lineRenderer;

    void Awake()
    {
        targetCollider = GetComponent<Collider2D>();
        EnsureLineRenderer();
        UpdateVisibility();
    }

    void Update()
    {
        if (lastToggleFrame != Time.frameCount && WasTogglePressed())
        {
            IsEnabled = !IsEnabled;
            lastToggleFrame = Time.frameCount;
        }

        UpdateVisibility();
        if (IsEnabled)
        {
            RefreshShape();
        }
    }

    bool WasTogglePressed()
    {
        if (TryGetInputSystemToggleKeyDown())
        {
            return true;
        }

        try
        {
            return Input.GetKeyDown(toggleKey);
        }
        catch
        {
            return false;
        }
    }

    bool TryGetInputSystemToggleKeyDown()
    {
        var assemblies = System.AppDomain.CurrentDomain.GetAssemblies();
        foreach (var asm in assemblies)
        {
            var keyboardType = asm.GetType("UnityEngine.InputSystem.Keyboard");
            if (keyboardType == null)
            {
                continue;
            }

            var currentProp = keyboardType.GetProperty("current");
            if (currentProp == null)
            {
                continue;
            }

            var keyboard = currentProp.GetValue(null);
            if (keyboard == null)
            {
                return false;
            }

            string controlName = GetInputSystemControlName(toggleKey);
            if (string.IsNullOrEmpty(controlName))
            {
                return false;
            }

            var keyProp = keyboardType.GetProperty(controlName);
            if (keyProp == null)
            {
                return false;
            }

            var keyControl = keyProp.GetValue(keyboard);
            if (keyControl == null)
            {
                return false;
            }

            var wasPressedThisFrameProp = keyControl.GetType().GetProperty("wasPressedThisFrame");
            if (wasPressedThisFrameProp == null)
            {
                return false;
            }

            var value = wasPressedThisFrameProp.GetValue(keyControl);
            return value is bool pressed && pressed;
        }

        return false;
    }

    string GetInputSystemControlName(KeyCode keyCode)
    {
        switch (keyCode)
        {
            case KeyCode.F1: return "f1Key";
            case KeyCode.F2: return "f2Key";
            case KeyCode.F3: return "f3Key";
            case KeyCode.F4: return "f4Key";
            case KeyCode.F5: return "f5Key";
            case KeyCode.F6: return "f6Key";
            case KeyCode.F7: return "f7Key";
            case KeyCode.F8: return "f8Key";
            case KeyCode.F9: return "f9Key";
            case KeyCode.F10: return "f10Key";
            case KeyCode.F11: return "f11Key";
            case KeyCode.F12: return "f12Key";
            default: return null;
        }
    }

    void OnEnable()
    {
        UpdateVisibility();
    }

    void EnsureLineRenderer()
    {
        if (lineRenderer != null)
        {
            return;
        }

        lineRenderer = GetComponent<LineRenderer>();
        if (lineRenderer == null)
        {
            lineRenderer = gameObject.AddComponent<LineRenderer>();
        }

        lineRenderer.loop = false;
        lineRenderer.useWorldSpace = true;
        lineRenderer.widthMultiplier = 0.05f;
        lineRenderer.numCapVertices = 0;
        lineRenderer.numCornerVertices = 0;
        lineRenderer.sortingOrder = 5000;
        lineRenderer.sharedMaterial = GetSharedMaterial();
        lineRenderer.startColor = debugColor;
        lineRenderer.endColor = debugColor;
        lineRenderer.enabled = false;
    }

    void UpdateVisibility()
    {
        if (lineRenderer == null)
        {
            return;
        }

        bool shouldShow = IsEnabled && targetCollider != null && targetCollider.enabled;
        lineRenderer.enabled = shouldShow;
    }

    void RefreshShape()
    {
        if (targetCollider == null || lineRenderer == null)
        {
            return;
        }

        if (targetCollider is BoxCollider2D box)
        {
            DrawBox(box);
            return;
        }

        if (targetCollider is CircleCollider2D circle)
        {
            DrawCircle(circle);
            return;
        }

        if (targetCollider is CapsuleCollider2D capsule)
        {
            DrawBounds(capsule.bounds);
            return;
        }

        DrawBounds(targetCollider.bounds);
    }

    void DrawBox(BoxCollider2D box)
    {
        Vector2 size = Vector2.Scale(box.size, box.transform.lossyScale);
        Vector2 offset = box.offset;
        Vector3 center = box.transform.TransformPoint(offset);
        float halfWidth = size.x * 0.5f;
        float halfHeight = size.y * 0.5f;

        Vector3[] corners =
        {
            center + new Vector3(-halfWidth, -halfHeight, 0f),
            center + new Vector3(-halfWidth, halfHeight, 0f),
            center + new Vector3(halfWidth, halfHeight, 0f),
            center + new Vector3(halfWidth, -halfHeight, 0f),
            center + new Vector3(-halfWidth, -halfHeight, 0f)
        };

        SetPoints(corners);
    }

    void DrawCircle(CircleCollider2D circle)
    {
        const int segments = 24;
        float maxScale = Mathf.Max(
            Mathf.Abs(circle.transform.lossyScale.x),
            Mathf.Abs(circle.transform.lossyScale.y));
        float radius = circle.radius * maxScale;
        Vector3 center = circle.transform.TransformPoint(circle.offset);

        Vector3[] points = new Vector3[segments + 1];
        for (int i = 0; i <= segments; i++)
        {
            float t = (float)i / segments;
            float angle = t * Mathf.PI * 2f;
            points[i] = center + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
        }

        SetPoints(points);
    }

    void DrawBounds(Bounds bounds)
    {
        Vector3 min = bounds.min;
        Vector3 max = bounds.max;
        Vector3[] corners =
        {
            new Vector3(min.x, min.y, 0f),
            new Vector3(min.x, max.y, 0f),
            new Vector3(max.x, max.y, 0f),
            new Vector3(max.x, min.y, 0f),
            new Vector3(min.x, min.y, 0f)
        };

        SetPoints(corners);
    }

    void SetPoints(Vector3[] points)
    {
        lineRenderer.positionCount = points.Length;
        lineRenderer.SetPositions(points);
    }

    static Material GetSharedMaterial()
    {
        if (sharedMaterial == null)
        {
            sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        }

        return sharedMaterial;
    }
}
