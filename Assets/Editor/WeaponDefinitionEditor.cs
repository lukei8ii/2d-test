using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(WeaponDefinition))]
public class WeaponDefinitionEditor : Editor
{
    const float PreviewHeight = 240f;
    const float MarkerRadius = 5f;
    const float PreviewPadding = 12f;

    SerializedProperty weaponIdProperty;
    SerializedProperty displayNameProperty;
    SerializedProperty worldSpriteProperty;
    SerializedProperty roleProperty;
    SerializedProperty requiresFreeOffHandProperty;
    SerializedProperty gripLocalOffsetProperty;
    SerializedProperty rightEquippedRotationDegreesProperty;
    SerializedProperty rightFlipXWhenEquippedProperty;
    SerializedProperty rightFlipYWhenEquippedProperty;
    SerializedProperty renderOnTopWhenFacingRightProperty;
    SerializedProperty leftEquippedRotationDegreesProperty;
    SerializedProperty leftFlipXWhenEquippedProperty;
    SerializedProperty leftFlipYWhenEquippedProperty;
    SerializedProperty renderOnTopWhenFacingLeftProperty;
    SerializedProperty upEquippedRotationDegreesProperty;
    SerializedProperty upFlipXWhenEquippedProperty;
    SerializedProperty upFlipYWhenEquippedProperty;
    SerializedProperty renderOnTopWhenFacingUpProperty;
    SerializedProperty downEquippedRotationDegreesProperty;
    SerializedProperty downFlipXWhenEquippedProperty;
    SerializedProperty downFlipYWhenEquippedProperty;
    SerializedProperty renderOnTopWhenFacingDownProperty;
    SerializedProperty equippedLocalScaleProperty;

    void OnEnable()
    {
        weaponIdProperty = serializedObject.FindProperty("weaponId");
        displayNameProperty = serializedObject.FindProperty("displayName");
        worldSpriteProperty = serializedObject.FindProperty("worldSprite");
        roleProperty = serializedObject.FindProperty("role");
        requiresFreeOffHandProperty = serializedObject.FindProperty("requiresFreeOffHand");
        gripLocalOffsetProperty = serializedObject.FindProperty("gripLocalOffset");
        rightEquippedRotationDegreesProperty = serializedObject.FindProperty("rightEquippedRotationDegrees");
        rightFlipXWhenEquippedProperty = serializedObject.FindProperty("rightFlipXWhenEquipped");
        rightFlipYWhenEquippedProperty = serializedObject.FindProperty("rightFlipYWhenEquipped");
        renderOnTopWhenFacingRightProperty = serializedObject.FindProperty("renderOnTopWhenFacingRight");
        leftEquippedRotationDegreesProperty = serializedObject.FindProperty("leftEquippedRotationDegrees");
        leftFlipXWhenEquippedProperty = serializedObject.FindProperty("leftFlipXWhenEquipped");
        leftFlipYWhenEquippedProperty = serializedObject.FindProperty("leftFlipYWhenEquipped");
        renderOnTopWhenFacingLeftProperty = serializedObject.FindProperty("renderOnTopWhenFacingLeft");
        upEquippedRotationDegreesProperty = serializedObject.FindProperty("upEquippedRotationDegrees");
        upFlipXWhenEquippedProperty = serializedObject.FindProperty("upFlipXWhenEquipped");
        upFlipYWhenEquippedProperty = serializedObject.FindProperty("upFlipYWhenEquipped");
        renderOnTopWhenFacingUpProperty = serializedObject.FindProperty("renderOnTopWhenFacingUp");
        downEquippedRotationDegreesProperty = serializedObject.FindProperty("downEquippedRotationDegrees");
        downFlipXWhenEquippedProperty = serializedObject.FindProperty("downFlipXWhenEquipped");
        downFlipYWhenEquippedProperty = serializedObject.FindProperty("downFlipYWhenEquipped");
        renderOnTopWhenFacingDownProperty = serializedObject.FindProperty("renderOnTopWhenFacingDown");
        equippedLocalScaleProperty = serializedObject.FindProperty("equippedLocalScale");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.PropertyField(weaponIdProperty);
        EditorGUILayout.PropertyField(displayNameProperty);
        EditorGUILayout.PropertyField(worldSpriteProperty);
        EditorGUILayout.Space(4f);
        EditorGUILayout.LabelField("Behavior", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(roleProperty);
        EditorGUILayout.PropertyField(requiresFreeOffHandProperty);
        EditorGUILayout.Space(4f);
        EditorGUILayout.LabelField("Grip", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(gripLocalOffsetProperty);
        EditorGUILayout.PropertyField(equippedLocalScaleProperty);
        EditorGUILayout.Space(4f);
        EditorGUILayout.LabelField("Right", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(rightEquippedRotationDegreesProperty, new GUIContent("Rotation Degrees"));
        EditorGUILayout.PropertyField(rightFlipXWhenEquippedProperty, new GUIContent("Flip X"));
        EditorGUILayout.PropertyField(rightFlipYWhenEquippedProperty, new GUIContent("Flip Y"));
        EditorGUILayout.PropertyField(renderOnTopWhenFacingRightProperty, new GUIContent("Render On Top"));
        EditorGUILayout.LabelField("Left", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(leftEquippedRotationDegreesProperty, new GUIContent("Rotation Degrees"));
        EditorGUILayout.PropertyField(leftFlipXWhenEquippedProperty, new GUIContent("Flip X"));
        EditorGUILayout.PropertyField(leftFlipYWhenEquippedProperty, new GUIContent("Flip Y"));
        EditorGUILayout.PropertyField(renderOnTopWhenFacingLeftProperty, new GUIContent("Render On Top"));
        EditorGUILayout.LabelField("Up", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(upEquippedRotationDegreesProperty, new GUIContent("Rotation Degrees"));
        EditorGUILayout.PropertyField(upFlipXWhenEquippedProperty, new GUIContent("Flip X"));
        EditorGUILayout.PropertyField(upFlipYWhenEquippedProperty, new GUIContent("Flip Y"));
        EditorGUILayout.PropertyField(renderOnTopWhenFacingUpProperty, new GUIContent("Render On Top"));
        EditorGUILayout.LabelField("Down", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(downEquippedRotationDegreesProperty, new GUIContent("Rotation Degrees"));
        EditorGUILayout.PropertyField(downFlipXWhenEquippedProperty, new GUIContent("Flip X"));
        EditorGUILayout.PropertyField(downFlipYWhenEquippedProperty, new GUIContent("Flip Y"));
        EditorGUILayout.PropertyField(renderOnTopWhenFacingDownProperty, new GUIContent("Render On Top"));

        DrawGripPreview();

        serializedObject.ApplyModifiedProperties();
    }

    void DrawGripPreview()
    {
        Sprite sprite = worldSpriteProperty.objectReferenceValue as Sprite;
        if (sprite == null || sprite.texture == null)
        {
            EditorGUILayout.HelpBox("Assign a world sprite to preview and place the grip point.", MessageType.Info);
            return;
        }

        EditorGUILayout.Space(6f);
        EditorGUILayout.LabelField("Grip Preview", EditorStyles.boldLabel);
        Rect previewRect = GUILayoutUtility.GetRect(10f, PreviewHeight, GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(previewRect, new Color(0.14f, 0.14f, 0.14f));

        Matrix4x4 previewMatrix = GetPreviewMatrix(sprite, previewRect);
        DrawSprite(sprite, previewMatrix);
        DrawPivotMarker(previewMatrix);
        DrawGripMarker(sprite, previewMatrix);
        HandleGripInput(sprite, previewRect, previewMatrix);

        EditorGUILayout.HelpBox("Grip preview is only for setting Grip Local Offset. Drag the yellow marker onto the handle. Cyan marks the sprite pivot.", MessageType.None);
    }

    Matrix4x4 GetPreviewMatrix(Sprite sprite, Rect bounds)
    {
        Vector2 spriteSize = sprite.rect.size;
        float scaleX = 1f;
        float scaleY = 1f;
        float signedScaleX = scaleX;
        float signedScaleY = scaleY;

        Vector2 scaledSpriteSize = new Vector2(spriteSize.x * scaleX, spriteSize.y * scaleY);
        float previewRotationDegrees = 0f;
        float radians = previewRotationDegrees * Mathf.Deg2Rad;
        float cos = Mathf.Abs(Mathf.Cos(radians));
        float sin = Mathf.Abs(Mathf.Sin(radians));
        float rotatedWidth = (scaledSpriteSize.x * cos) + (scaledSpriteSize.y * sin);
        float rotatedHeight = (scaledSpriteSize.x * sin) + (scaledSpriteSize.y * cos);

        float availableWidth = Mathf.Max(1f, bounds.width - (PreviewPadding * 2f));
        float availableHeight = Mathf.Max(1f, bounds.height - (PreviewPadding * 2f));
        float fitScale = Mathf.Min(
            availableWidth / Mathf.Max(1f, rotatedWidth),
            availableHeight / Mathf.Max(1f, rotatedHeight));

        if (!float.IsFinite(fitScale) || fitScale <= 0f)
        {
            fitScale = 1f;
        }

        Vector2 center = bounds.center;
        Quaternion rotation = Quaternion.Euler(0f, 0f, previewRotationDegrees);
        Vector3 scale = new Vector3(signedScaleX * fitScale, signedScaleY * fitScale, 1f);
        return Matrix4x4.TRS(center, rotation, scale);
    }

    static void DrawSprite(Sprite sprite, Matrix4x4 previewMatrix)
    {
        Matrix4x4 previousMatrix = GUI.matrix;
        GUI.matrix = previewMatrix;

        Rect textureRect = sprite.textureRect;
        Texture2D texture = sprite.texture;
        Rect uv = new Rect(
            textureRect.x / texture.width,
            textureRect.y / texture.height,
            textureRect.width / texture.width,
            textureRect.height / texture.height);

        Rect localRect = GetLocalSpriteRect(sprite);
        GUI.DrawTextureWithTexCoords(localRect, texture, uv, true);
        GUI.matrix = previousMatrix;
    }

    static void DrawPivotMarker(Matrix4x4 previewMatrix)
    {
        Vector2 pivotPosition = TransformPoint(previewMatrix, Vector2.zero);
        DrawCrosshair(pivotPosition, Color.cyan);
    }

    void DrawGripMarker(Sprite sprite, Matrix4x4 previewMatrix)
    {
        Vector2 gripPosition = TransformPoint(previewMatrix, LocalUnitsToLocalGuiPixels(sprite, gripLocalOffsetProperty.vector2Value));
        DrawCrosshair(gripPosition, Color.yellow);
    }

    void HandleGripInput(Sprite sprite, Rect previewRect, Matrix4x4 previewMatrix)
    {
        Event current = Event.current;
        int controlId = GUIUtility.GetControlID(FocusType.Passive);
        Vector2 transformedMouse = current.mousePosition;

        switch (current.GetTypeForControl(controlId))
        {
            case EventType.MouseDown:
                if (current.button == 0 && previewRect.Contains(current.mousePosition))
                {
                    GUIUtility.hotControl = controlId;
                    UpdateGripFromMouse(sprite, previewMatrix, transformedMouse);
                    current.Use();
                }
                break;

            case EventType.MouseDrag:
                if (GUIUtility.hotControl == controlId)
                {
                    UpdateGripFromMouse(sprite, previewMatrix, transformedMouse);
                    current.Use();
                }
                break;

            case EventType.MouseUp:
                if (GUIUtility.hotControl == controlId)
                {
                    GUIUtility.hotControl = 0;
                    current.Use();
                }
                break;
        }
    }

    void UpdateGripFromMouse(Sprite sprite, Matrix4x4 previewMatrix, Vector2 mousePosition)
    {
        Matrix4x4 inverseMatrix = previewMatrix.inverse;
        Vector2 localGuiPixels = TransformPoint(inverseMatrix, mousePosition);
        Vector2 gripUnits = LocalGuiPixelsToLocalUnits(sprite, localGuiPixels);
        gripLocalOffsetProperty.vector2Value = gripUnits;
        serializedObject.ApplyModifiedProperties();
        Repaint();
    }

    static Rect GetLocalSpriteRect(Sprite sprite)
    {
        float x = -sprite.pivot.x;
        float y = -(sprite.rect.height - sprite.pivot.y);
        return new Rect(x, y, sprite.rect.width, sprite.rect.height);
    }

    static Vector2 LocalUnitsToLocalGuiPixels(Sprite sprite, Vector2 localUnits)
    {
        return new Vector2(localUnits.x * sprite.pixelsPerUnit, -localUnits.y * sprite.pixelsPerUnit);
    }

    static Vector2 LocalGuiPixelsToLocalUnits(Sprite sprite, Vector2 localGuiPixels)
    {
        return new Vector2(localGuiPixels.x / sprite.pixelsPerUnit, -localGuiPixels.y / sprite.pixelsPerUnit);
    }

    static Vector2 TransformPoint(Matrix4x4 matrix, Vector2 point)
    {
        Vector3 transformed = matrix.MultiplyPoint3x4(point);
        return new Vector2(transformed.x, transformed.y);
    }

    static void DrawCrosshair(Vector2 position, Color color)
    {
        Rect horizontal = new Rect(position.x - MarkerRadius, position.y - 0.5f, MarkerRadius * 2f, 1f);
        Rect vertical = new Rect(position.x - 0.5f, position.y - MarkerRadius, 1f, MarkerRadius * 2f);
        Rect center = new Rect(position.x - 1.5f, position.y - 1.5f, 3f, 3f);
        EditorGUI.DrawRect(horizontal, color);
        EditorGUI.DrawRect(vertical, color);
        EditorGUI.DrawRect(center, color);
    }
}
