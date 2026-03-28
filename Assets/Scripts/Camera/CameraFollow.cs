using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector2 deadZoneSize = new Vector2(3.5f, 2f);
    public float followSmoothTime = 0.12f;
    public Tilemap clampTilemap;
    public bool useClampTilemapBounds = true;

    Camera cachedCamera;
    Vector3 velocity;

    void Awake()
    {
        cachedCamera = GetComponent<Camera>();
    }

    void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        if (cachedCamera == null)
        {
            cachedCamera = GetComponent<Camera>();
        }

        Vector3 currentPosition = transform.position;
        Vector3 targetPosition = currentPosition;
        Vector3 targetWorldPosition = target.position;

        float halfDeadZoneWidth = Mathf.Max(0f, deadZoneSize.x * 0.5f);
        float halfDeadZoneHeight = Mathf.Max(0f, deadZoneSize.y * 0.5f);

        float minX = currentPosition.x - halfDeadZoneWidth;
        float maxX = currentPosition.x + halfDeadZoneWidth;
        float minY = currentPosition.y - halfDeadZoneHeight;
        float maxY = currentPosition.y + halfDeadZoneHeight;

        if (targetWorldPosition.x < minX)
        {
            targetPosition.x = targetWorldPosition.x + halfDeadZoneWidth;
        }
        else if (targetWorldPosition.x > maxX)
        {
            targetPosition.x = targetWorldPosition.x - halfDeadZoneWidth;
        }

        if (targetWorldPosition.y < minY)
        {
            targetPosition.y = targetWorldPosition.y + halfDeadZoneHeight;
        }
        else if (targetWorldPosition.y > maxY)
        {
            targetPosition.y = targetWorldPosition.y - halfDeadZoneHeight;
        }

        targetPosition.z = currentPosition.z;

        if (useClampTilemapBounds && clampTilemap != null)
        {
            targetPosition = ClampToTilemapBounds(targetPosition);
        }

        if (followSmoothTime <= 0f)
        {
            transform.position = targetPosition;
        }
        else
        {
            Vector3 smoothedPosition = Vector3.SmoothDamp(currentPosition, targetPosition, ref velocity, followSmoothTime);
            transform.position = useClampTilemapBounds && clampTilemap != null
                ? ClampToTilemapBounds(smoothedPosition)
                : smoothedPosition;
        }
    }

    Vector3 ClampToTilemapBounds(Vector3 position)
    {
        if (cachedCamera == null || clampTilemap == null)
        {
            return position;
        }

        clampTilemap.CompressBounds();
        Bounds localBounds = clampTilemap.localBounds;
        Vector3 worldMin = clampTilemap.transform.TransformPoint(localBounds.min);
        Vector3 worldMax = clampTilemap.transform.TransformPoint(localBounds.max);

        float halfHeight = cachedCamera.orthographicSize;
        float halfWidth = halfHeight * cachedCamera.aspect;

        float minX = worldMin.x + halfWidth;
        float maxX = worldMax.x - halfWidth;
        float minY = worldMin.y + halfHeight;
        float maxY = worldMax.y - halfHeight;

        if (minX > maxX)
        {
            position.x = (worldMin.x + worldMax.x) * 0.5f;
        }
        else
        {
            position.x = Mathf.Clamp(position.x, minX, maxX);
        }

        if (minY > maxY)
        {
            position.y = (worldMin.y + worldMax.y) * 0.5f;
        }
        else
        {
            position.y = Mathf.Clamp(position.y, minY, maxY);
        }

        return position;
    }
}
