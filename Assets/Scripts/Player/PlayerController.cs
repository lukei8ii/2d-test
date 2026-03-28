using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    public float speed = 2.8f;
    public Tilemap movementBoundsTilemap;
    public bool clampToMovementBoundsTilemap;
    Rigidbody2D rb;
    Collider2D cachedCollider;
    Vector2 move;
    Vector2 lastMoveDirection = Vector2.up;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        cachedCollider = GetComponent<Collider2D>();
    }

    void Update()
    {
        float h = 0f;
        float v = 0f;

        // 1) Try legacy Input axes (guarded because project may use the new Input System only)
        try
        {
            h = Input.GetAxis("Horizontal");
            v = Input.GetAxis("Vertical");
        }
        catch (System.InvalidOperationException)
        {
            // Legacy input unavailable (project set to new Input System). We'll fall through to new Input System reflection or keyboard.
            h = 0f;
            v = 0f;
        }

        // 2) If legacy axes are zero, attempt to read new Input System gamepad left stick via reflection
        if (Mathf.Approximately(h, 0f) && Mathf.Approximately(v, 0f))
        {
            Vector2 gs = Vector2.zero;
            if (TryGetNewInputSystemLeftStick(ref gs))
            {
                h = gs.x;
                v = gs.y;
            }
        }

        // 3) Try new Input System keyboard via reflection.
        if (Mathf.Approximately(h, 0f) && Mathf.Approximately(v, 0f))
        {
            Vector2 keyboardMove = Vector2.zero;
            if (TryGetNewInputSystemKeyboard(ref keyboardMove))
            {
                h = keyboardMove.x;
                v = keyboardMove.y;
            }
        }

        // 4) Legacy keyboard fallback (guarded because new Input System may disable UnityEngine.Input APIs)
        if (Mathf.Approximately(h, 0f) && Mathf.Approximately(v, 0f))
        {
            try
            {
                h = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                v = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
            }
            catch (System.InvalidOperationException)
            {
                // Input.GetKey unavailable under new Input System-only project settings. Leave h/v as zero.
            }
            catch (System.Exception)
            {
                // Other unexpected input errors; ignore for prototype.
            }
        }
 
        move = new Vector2(h, v);
        if (move.sqrMagnitude > 0.001f)
        {
            // Record last movement direction for visuals/aiming but do NOT rotate the transform.
            lastMoveDirection = move.normalized;
        }

        // Debug: small output to help diagnose input source if needed (comment out later)
        // Debug.Log($"[PlayerController] move={move} (h={h},v={v})");
    }

    bool TryGetNewInputSystemLeftStick(ref Vector2 outStick)
    {
        // Use reflection so this compiles even if the Input System package is not installed
        var assemblies = System.AppDomain.CurrentDomain.GetAssemblies();
        foreach (var asm in assemblies)
        {
            var gpType = asm.GetType("UnityEngine.InputSystem.Gamepad");
            if (gpType == null) continue;

            var currentProp = gpType.GetProperty("current");
            if (currentProp == null) continue;

            var current = currentProp.GetValue(null);
            if (current == null) return false;

            // leftStick is a StickControl; access its ReadValue()
            var leftStickProp = gpType.GetProperty("leftStick");
            if (leftStickProp == null) continue;
            var leftStick = leftStickProp.GetValue(current);
            if (leftStick == null) return false;

            var readValueMethod = leftStick.GetType().GetMethod("ReadValue", new System.Type[0]);
            if (readValueMethod == null) return false;
            var val = readValueMethod.Invoke(leftStick, null);
            if (val is Vector2 v)
            {
                outStick = v;
                return true;
            }
            // Some versions return UnityEngine.Vector2 from a different assembly; try dynamic conversion
            try
            {
                outStick = (Vector2)System.Convert.ChangeType(val, typeof(Vector2));
                return true;
            }
            catch { return false; }
        }
        return false;
    }

    bool TryGetNewInputSystemKeyboard(ref Vector2 outMove)
    {
        var assemblies = System.AppDomain.CurrentDomain.GetAssemblies();
        foreach (var asm in assemblies)
        {
            var keyboardType = asm.GetType("UnityEngine.InputSystem.Keyboard");
            if (keyboardType == null) continue;

            var currentProp = keyboardType.GetProperty("current");
            if (currentProp == null) continue;

            var current = currentProp.GetValue(null);
            if (current == null) return false;

            bool left = IsKeyboardControlPressed(keyboardType, current, "aKey")
                || IsKeyboardControlPressed(keyboardType, current, "leftArrowKey");
            bool right = IsKeyboardControlPressed(keyboardType, current, "dKey")
                || IsKeyboardControlPressed(keyboardType, current, "rightArrowKey");
            bool up = IsKeyboardControlPressed(keyboardType, current, "wKey")
                || IsKeyboardControlPressed(keyboardType, current, "upArrowKey");
            bool down = IsKeyboardControlPressed(keyboardType, current, "sKey")
                || IsKeyboardControlPressed(keyboardType, current, "downArrowKey");

            outMove = new Vector2((right ? 1f : 0f) - (left ? 1f : 0f), (up ? 1f : 0f) - (down ? 1f : 0f));
            return outMove.sqrMagnitude > 0f;
        }

        return false;
    }

    bool IsKeyboardControlPressed(System.Type keyboardType, object keyboard, string propertyName)
    {
        var keyProp = keyboardType.GetProperty(propertyName);
        if (keyProp == null) return false;

        var keyControl = keyProp.GetValue(keyboard);
        if (keyControl == null) return false;

        var isPressedProp = keyControl.GetType().GetProperty("isPressed");
        if (isPressedProp == null) return false;

        var pressed = isPressedProp.GetValue(keyControl);
        return pressed is bool isPressed && isPressed;
    }

    void FixedUpdate()
    {
        if (rb != null)
        {
            Vector2 targetPosition = rb.position + move * speed * Time.fixedDeltaTime;
            rb.MovePosition(ClampToMovementBounds(targetPosition));
        }
    }

    Vector2 ClampToMovementBounds(Vector2 targetPosition)
    {
        if (!clampToMovementBoundsTilemap || movementBoundsTilemap == null)
        {
            return targetPosition;
        }

        movementBoundsTilemap.CompressBounds();
        Bounds localBounds = movementBoundsTilemap.localBounds;
        Vector3 worldMin = movementBoundsTilemap.transform.TransformPoint(localBounds.min);
        Vector3 worldMax = movementBoundsTilemap.transform.TransformPoint(localBounds.max);

        Vector2 halfExtents = GetHalfExtents();
        float minX = worldMin.x + halfExtents.x;
        float maxX = worldMax.x - halfExtents.x;
        float minY = worldMin.y + halfExtents.y;
        float maxY = worldMax.y - halfExtents.y;

        if (minX > maxX)
        {
            targetPosition.x = (worldMin.x + worldMax.x) * 0.5f;
        }
        else
        {
            targetPosition.x = Mathf.Clamp(targetPosition.x, minX, maxX);
        }

        if (minY > maxY)
        {
            targetPosition.y = (worldMin.y + worldMax.y) * 0.5f;
        }
        else
        {
            targetPosition.y = Mathf.Clamp(targetPosition.y, minY, maxY);
        }

        return targetPosition;
    }

    Vector2 GetHalfExtents()
    {
        if (cachedCollider == null)
        {
            cachedCollider = GetComponent<Collider2D>();
        }

        if (cachedCollider == null)
        {
            return Vector2.zero;
        }

        Bounds bounds = cachedCollider.bounds;
        return new Vector2(bounds.extents.x, bounds.extents.y);
    }

    public Vector2 GetLastMoveDirection()
    {
        return lastMoveDirection;
    }

    public Vector2 GetMoveInput()
    {
        return move;
    }
}
