using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

[CustomEditor(typeof(WaterTileSetDefinition))]
public class WaterTileSetDefinitionEditor : Editor
{
    const float PreviewTileSize = 72f;
    const float PreviewPadding = 8f;

    SerializedProperty landTileProperty;
    SerializedProperty lowlandGroundTileProperty;
    SerializedProperty deepWaterTileProperty;
    SerializedProperty coastFullWaterTileProperty;
    SerializedProperty coastSideTileProperty;
    SerializedProperty coastOuterCurveTileProperty;
    SerializedProperty coastInnerCurveTileProperty;
    SerializedProperty coastSideBaseRotationDegreesProperty;
    SerializedProperty coastOuterCurveBaseRotationDegreesProperty;
    SerializedProperty coastInnerCurveBaseRotationDegreesProperty;

    SerializedProperty thinRiverStraightTileProperty;
    SerializedProperty thinRiverBendTileProperty;
    SerializedProperty thinRiverPondEndTileProperty;
    SerializedProperty thinRiverStraightBaseRotationDegreesProperty;
    SerializedProperty thinRiverBendBaseRotationDegreesProperty;
    SerializedProperty thinRiverPondEndBaseRotationDegreesProperty;

    SerializedProperty wideRiverStraightTileProperty;
    SerializedProperty wideRiverBendTileProperty;
    SerializedProperty wideRiverTIntersectionTileProperty;
    SerializedProperty wideRiverFourWayIntersectionTileProperty;
    SerializedProperty wideRiverRoundedEndTileProperty;
    SerializedProperty wideRiverStraightBaseRotationDegreesProperty;
    SerializedProperty wideRiverBendBaseRotationDegreesProperty;
    SerializedProperty wideRiverTIntersectionBaseRotationDegreesProperty;
    SerializedProperty wideRiverFourWayIntersectionBaseRotationDegreesProperty;
    SerializedProperty wideRiverRoundedEndBaseRotationDegreesProperty;

    SerializedProperty notesProperty;

    void OnEnable()
    {
        landTileProperty = serializedObject.FindProperty("landTile");
        lowlandGroundTileProperty = serializedObject.FindProperty("lowlandGroundTile");
        deepWaterTileProperty = serializedObject.FindProperty("deepWaterTile");
        coastFullWaterTileProperty = serializedObject.FindProperty("coastFullWaterTile");
        coastSideTileProperty = serializedObject.FindProperty("coastSideTile");
        coastOuterCurveTileProperty = serializedObject.FindProperty("coastOuterCurveTile");
        coastInnerCurveTileProperty = serializedObject.FindProperty("coastInnerCurveTile");
        coastSideBaseRotationDegreesProperty = serializedObject.FindProperty("coastSideBaseRotationDegrees");
        coastOuterCurveBaseRotationDegreesProperty = serializedObject.FindProperty("coastOuterCurveBaseRotationDegrees");
        coastInnerCurveBaseRotationDegreesProperty = serializedObject.FindProperty("coastInnerCurveBaseRotationDegrees");

        thinRiverStraightTileProperty = serializedObject.FindProperty("thinRiverStraightTile");
        thinRiverBendTileProperty = serializedObject.FindProperty("thinRiverBendTile");
        thinRiverPondEndTileProperty = serializedObject.FindProperty("thinRiverPondEndTile");
        thinRiverStraightBaseRotationDegreesProperty = serializedObject.FindProperty("thinRiverStraightBaseRotationDegrees");
        thinRiverBendBaseRotationDegreesProperty = serializedObject.FindProperty("thinRiverBendBaseRotationDegrees");
        thinRiverPondEndBaseRotationDegreesProperty = serializedObject.FindProperty("thinRiverPondEndBaseRotationDegrees");

        wideRiverStraightTileProperty = serializedObject.FindProperty("wideRiverStraightTile");
        wideRiverBendTileProperty = serializedObject.FindProperty("wideRiverBendTile");
        wideRiverTIntersectionTileProperty = serializedObject.FindProperty("wideRiverTIntersectionTile");
        wideRiverFourWayIntersectionTileProperty = serializedObject.FindProperty("wideRiverFourWayIntersectionTile");
        wideRiverRoundedEndTileProperty = serializedObject.FindProperty("wideRiverRoundedEndTile");
        wideRiverStraightBaseRotationDegreesProperty = serializedObject.FindProperty("wideRiverStraightBaseRotationDegrees");
        wideRiverBendBaseRotationDegreesProperty = serializedObject.FindProperty("wideRiverBendBaseRotationDegrees");
        wideRiverTIntersectionBaseRotationDegreesProperty = serializedObject.FindProperty("wideRiverTIntersectionBaseRotationDegrees");
        wideRiverFourWayIntersectionBaseRotationDegreesProperty = serializedObject.FindProperty("wideRiverFourWayIntersectionBaseRotationDegrees");
        wideRiverRoundedEndBaseRotationDegreesProperty = serializedObject.FindProperty("wideRiverRoundedEndBaseRotationDegrees");

        notesProperty = serializedObject.FindProperty("notes");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        DrawBaseSection();
        EditorGUILayout.Space(8f);
        DrawCoastSection();
        EditorGUILayout.Space(8f);
        DrawThinRiverSection();
        EditorGUILayout.Space(8f);
        DrawWideRiverSection();
        EditorGUILayout.Space(8f);
        EditorGUILayout.PropertyField(notesProperty);

        serializedObject.ApplyModifiedProperties();
    }

    void DrawBaseSection()
    {
        EditorGUILayout.LabelField("Base", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(landTileProperty, new GUIContent("Highland Ground"));
        EditorGUILayout.PropertyField(lowlandGroundTileProperty, new GUIContent("Lowland Ground"));
        EditorGUILayout.PropertyField(deepWaterTileProperty, new GUIContent("Deep Water"));
    }

    void DrawCoastSection()
    {
        EditorGUILayout.LabelField("Coast / Large Water", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(coastFullWaterTileProperty);
        EditorGUILayout.PropertyField(coastSideTileProperty);
        EditorGUILayout.PropertyField(coastSideBaseRotationDegreesProperty, new GUIContent("Side Rotation Offset"));
        EditorGUILayout.PropertyField(coastOuterCurveTileProperty);
        EditorGUILayout.PropertyField(coastOuterCurveBaseRotationDegreesProperty, new GUIContent("Outer Curve Rotation Offset"));
        EditorGUILayout.PropertyField(coastInnerCurveTileProperty);
        EditorGUILayout.PropertyField(coastInnerCurveBaseRotationDegreesProperty, new GUIContent("Inner Curve Rotation Offset"));

        EditorGUILayout.Space(4f);
        EditorGUILayout.HelpBox(
            "Each offset rotates the assigned sprite before the coastline orientation is applied. The previews below use the exact same rotations as runtime.",
            MessageType.Info);

        EditorGUILayout.LabelField("Script Assumptions", EditorStyles.miniBoldLabel);
        EditorGUILayout.LabelField("Coast side canonical shape: Water on Up side", EditorStyles.miniLabel);
        EditorGUILayout.LabelField("Outer curve canonical shape: Water on Up+Right sides", EditorStyles.miniLabel);
        EditorGUILayout.LabelField("Inner curve canonical shape: Land corner opens toward Bottom+Left", EditorStyles.miniLabel);

        DrawOrientationPreviewRow(
            "Side Preview",
            coastSideTileProperty.objectReferenceValue as TileBase,
            new[]
            {
                new WaterTileOrientationUtility.NamedRotation("Water Up", WaterTileOrientationUtility.GetCoastSideRotationForMask(1, coastSideBaseRotationDegreesProperty.floatValue)),
                new WaterTileOrientationUtility.NamedRotation("Water Right", WaterTileOrientationUtility.GetCoastSideRotationForMask(2, coastSideBaseRotationDegreesProperty.floatValue)),
                new WaterTileOrientationUtility.NamedRotation("Water Down", WaterTileOrientationUtility.GetCoastSideRotationForMask(4, coastSideBaseRotationDegreesProperty.floatValue)),
                new WaterTileOrientationUtility.NamedRotation("Water Left", WaterTileOrientationUtility.GetCoastSideRotationForMask(8, coastSideBaseRotationDegreesProperty.floatValue)),
            });

        DrawOrientationPreviewRow(
            "Outer Curve Preview",
            coastOuterCurveTileProperty.objectReferenceValue as TileBase,
            new[]
            {
                new WaterTileOrientationUtility.NamedRotation("Water Up+Right", WaterTileOrientationUtility.GetCoastOuterCurveRotationForMask(3, coastOuterCurveBaseRotationDegreesProperty.floatValue)),
                new WaterTileOrientationUtility.NamedRotation("Water Right+Down", WaterTileOrientationUtility.GetCoastOuterCurveRotationForMask(6, coastOuterCurveBaseRotationDegreesProperty.floatValue)),
                new WaterTileOrientationUtility.NamedRotation("Water Down+Left", WaterTileOrientationUtility.GetCoastOuterCurveRotationForMask(12, coastOuterCurveBaseRotationDegreesProperty.floatValue)),
                new WaterTileOrientationUtility.NamedRotation("Water Up+Left", WaterTileOrientationUtility.GetCoastOuterCurveRotationForMask(9, coastOuterCurveBaseRotationDegreesProperty.floatValue)),
            });

        DrawOrientationPreviewRow(
            "Inner Curve Preview",
            coastInnerCurveTileProperty.objectReferenceValue as TileBase,
            new[]
            {
                new WaterTileOrientationUtility.NamedRotation("Land Opens Bottom+Left", WaterTileOrientationUtility.GetCoastInnerCurveRotationForMask(7, coastInnerCurveBaseRotationDegreesProperty.floatValue)),
                new WaterTileOrientationUtility.NamedRotation("Land Opens Up+Left", WaterTileOrientationUtility.GetCoastInnerCurveRotationForMask(11, coastInnerCurveBaseRotationDegreesProperty.floatValue)),
                new WaterTileOrientationUtility.NamedRotation("Land Opens Up+Right", WaterTileOrientationUtility.GetCoastInnerCurveRotationForMask(13, coastInnerCurveBaseRotationDegreesProperty.floatValue)),
                new WaterTileOrientationUtility.NamedRotation("Land Opens Bottom+Right", WaterTileOrientationUtility.GetCoastInnerCurveRotationForMask(14, coastInnerCurveBaseRotationDegreesProperty.floatValue)),
            });
    }

    void DrawThinRiverSection()
    {
        EditorGUILayout.LabelField("Thin River", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(thinRiverStraightTileProperty);
        EditorGUILayout.PropertyField(thinRiverStraightBaseRotationDegreesProperty, new GUIContent("Straight Rotation Offset"));
        EditorGUILayout.PropertyField(thinRiverBendTileProperty);
        EditorGUILayout.PropertyField(thinRiverBendBaseRotationDegreesProperty, new GUIContent("Bend Rotation Offset"));
        EditorGUILayout.PropertyField(thinRiverPondEndTileProperty);
        EditorGUILayout.PropertyField(thinRiverPondEndBaseRotationDegreesProperty, new GUIContent("Pond-End Rotation Offset"));

        EditorGUILayout.Space(4f);
        EditorGUILayout.HelpBox(
            "Each offset rotates the assigned sprite before the script-specific orientation is applied. The previews below use the exact same math as runtime.",
            MessageType.Info);

        EditorGUILayout.LabelField("Script Assumptions", EditorStyles.miniBoldLabel);
        EditorGUILayout.LabelField("Straight canonical shape: Up+Down", EditorStyles.miniLabel);
        EditorGUILayout.LabelField("Bend canonical shape: Right+Down", EditorStyles.miniLabel);
        EditorGUILayout.LabelField("Pond-end canonical shape: Connected Up", EditorStyles.miniLabel);

        DrawOrientationPreviewRow(
            "Straight Preview",
            thinRiverStraightTileProperty.objectReferenceValue as TileBase,
            new[]
            {
                new WaterTileOrientationUtility.NamedRotation("Up+Down", WaterTileOrientationUtility.GetThinRiverRotationForMask(5, thinRiverStraightBaseRotationDegreesProperty.floatValue)),
                new WaterTileOrientationUtility.NamedRotation("Left+Right", WaterTileOrientationUtility.GetThinRiverRotationForMask(10, thinRiverStraightBaseRotationDegreesProperty.floatValue)),
            });

        DrawOrientationPreviewRow(
            "Bend Preview",
            thinRiverBendTileProperty.objectReferenceValue as TileBase,
            new[]
            {
                new WaterTileOrientationUtility.NamedRotation("Up+Right", WaterTileOrientationUtility.GetThinRiverRotationForMask(3, thinRiverBendBaseRotationDegreesProperty.floatValue)),
                new WaterTileOrientationUtility.NamedRotation("Right+Down", WaterTileOrientationUtility.GetThinRiverRotationForMask(6, thinRiverBendBaseRotationDegreesProperty.floatValue)),
                new WaterTileOrientationUtility.NamedRotation("Down+Left", WaterTileOrientationUtility.GetThinRiverRotationForMask(12, thinRiverBendBaseRotationDegreesProperty.floatValue)),
                new WaterTileOrientationUtility.NamedRotation("Up+Left", WaterTileOrientationUtility.GetThinRiverRotationForMask(9, thinRiverBendBaseRotationDegreesProperty.floatValue)),
            });

        DrawOrientationPreviewRow(
            "Pond-End Preview",
            thinRiverPondEndTileProperty.objectReferenceValue as TileBase,
            new[]
            {
                new WaterTileOrientationUtility.NamedRotation("Connected Up", WaterTileOrientationUtility.GetThinRiverPondEndRotationForMask(1, thinRiverPondEndBaseRotationDegreesProperty.floatValue)),
                new WaterTileOrientationUtility.NamedRotation("Connected Right", WaterTileOrientationUtility.GetThinRiverPondEndRotationForMask(2, thinRiverPondEndBaseRotationDegreesProperty.floatValue)),
                new WaterTileOrientationUtility.NamedRotation("Connected Down", WaterTileOrientationUtility.GetThinRiverPondEndRotationForMask(4, thinRiverPondEndBaseRotationDegreesProperty.floatValue)),
                new WaterTileOrientationUtility.NamedRotation("Connected Left", WaterTileOrientationUtility.GetThinRiverPondEndRotationForMask(8, thinRiverPondEndBaseRotationDegreesProperty.floatValue)),
            });
    }

    void DrawWideRiverSection()
    {
        EditorGUILayout.LabelField("Wide River", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(wideRiverStraightTileProperty);
        EditorGUILayout.PropertyField(wideRiverStraightBaseRotationDegreesProperty, new GUIContent("Straight Rotation Offset"));
        EditorGUILayout.PropertyField(wideRiverBendTileProperty);
        EditorGUILayout.PropertyField(wideRiverBendBaseRotationDegreesProperty, new GUIContent("Bend Rotation Offset"));
        EditorGUILayout.PropertyField(wideRiverTIntersectionTileProperty);
        EditorGUILayout.PropertyField(wideRiverTIntersectionBaseRotationDegreesProperty, new GUIContent("T Intersection Rotation Offset"));
        EditorGUILayout.PropertyField(wideRiverFourWayIntersectionTileProperty);
        EditorGUILayout.PropertyField(wideRiverFourWayIntersectionBaseRotationDegreesProperty, new GUIContent("Four-Way Rotation Offset"));
        EditorGUILayout.PropertyField(wideRiverRoundedEndTileProperty);
        EditorGUILayout.PropertyField(wideRiverRoundedEndBaseRotationDegreesProperty, new GUIContent("Rounded-End Rotation Offset"));

        EditorGUILayout.Space(4f);
        EditorGUILayout.HelpBox(
            "Each offset rotates the assigned sprite before the wide-river orientation is applied. The previews below use the exact same rotations as runtime.",
            MessageType.Info);

        EditorGUILayout.LabelField("Script Assumptions", EditorStyles.miniBoldLabel);
        EditorGUILayout.LabelField("Straight canonical shape: Up+Down", EditorStyles.miniLabel);
        EditorGUILayout.LabelField("Bend canonical shape: Up+Right", EditorStyles.miniLabel);
        EditorGUILayout.LabelField("T intersection canonical shape: Missing Left", EditorStyles.miniLabel);
        EditorGUILayout.LabelField("Four-way canonical shape: all four connected", EditorStyles.miniLabel);
        EditorGUILayout.LabelField("Rounded-end canonical shape: Connected Up", EditorStyles.miniLabel);

        DrawOrientationPreviewRow(
            "Straight Preview",
            wideRiverStraightTileProperty.objectReferenceValue as TileBase,
            new[]
            {
                new WaterTileOrientationUtility.NamedRotation("Up+Down", WaterTileOrientationUtility.GetWideRiverRotationForMask(5, wideRiverStraightBaseRotationDegreesProperty.floatValue)),
                new WaterTileOrientationUtility.NamedRotation("Left+Right", WaterTileOrientationUtility.GetWideRiverRotationForMask(10, wideRiverStraightBaseRotationDegreesProperty.floatValue)),
            });

        DrawOrientationPreviewRow(
            "Bend Preview",
            wideRiverBendTileProperty.objectReferenceValue as TileBase,
            new[]
            {
                new WaterTileOrientationUtility.NamedRotation("Up+Right", WaterTileOrientationUtility.GetWideRiverRotationForMask(3, wideRiverBendBaseRotationDegreesProperty.floatValue)),
                new WaterTileOrientationUtility.NamedRotation("Right+Down", WaterTileOrientationUtility.GetWideRiverRotationForMask(6, wideRiverBendBaseRotationDegreesProperty.floatValue)),
                new WaterTileOrientationUtility.NamedRotation("Down+Left", WaterTileOrientationUtility.GetWideRiverRotationForMask(12, wideRiverBendBaseRotationDegreesProperty.floatValue)),
                new WaterTileOrientationUtility.NamedRotation("Up+Left", WaterTileOrientationUtility.GetWideRiverRotationForMask(9, wideRiverBendBaseRotationDegreesProperty.floatValue)),
            });

        DrawOrientationPreviewRow(
            "T Intersection Preview",
            wideRiverTIntersectionTileProperty.objectReferenceValue as TileBase,
            new[]
            {
                new WaterTileOrientationUtility.NamedRotation("Missing Left", WaterTileOrientationUtility.GetWideRiverRotationForMask(7, wideRiverTIntersectionBaseRotationDegreesProperty.floatValue)),
                new WaterTileOrientationUtility.NamedRotation("Missing Up", WaterTileOrientationUtility.GetWideRiverRotationForMask(14, wideRiverTIntersectionBaseRotationDegreesProperty.floatValue)),
                new WaterTileOrientationUtility.NamedRotation("Missing Right", WaterTileOrientationUtility.GetWideRiverRotationForMask(13, wideRiverTIntersectionBaseRotationDegreesProperty.floatValue)),
                new WaterTileOrientationUtility.NamedRotation("Missing Down", WaterTileOrientationUtility.GetWideRiverRotationForMask(11, wideRiverTIntersectionBaseRotationDegreesProperty.floatValue)),
            });

        DrawOrientationPreviewRow(
            "Four-Way Preview",
            wideRiverFourWayIntersectionTileProperty.objectReferenceValue as TileBase,
            new[]
            {
                new WaterTileOrientationUtility.NamedRotation("All Four", WaterTileOrientationUtility.GetWideRiverRotationForMask(15, wideRiverFourWayIntersectionBaseRotationDegreesProperty.floatValue)),
            });

        DrawOrientationPreviewRow(
            "Rounded-End Preview",
            wideRiverRoundedEndTileProperty.objectReferenceValue as TileBase,
            new[]
            {
                new WaterTileOrientationUtility.NamedRotation("Connected Up", WaterTileOrientationUtility.GetWideRiverRotationForMask(1, wideRiverRoundedEndBaseRotationDegreesProperty.floatValue)),
                new WaterTileOrientationUtility.NamedRotation("Connected Right", WaterTileOrientationUtility.GetWideRiverRotationForMask(2, wideRiverRoundedEndBaseRotationDegreesProperty.floatValue)),
                new WaterTileOrientationUtility.NamedRotation("Connected Down", WaterTileOrientationUtility.GetWideRiverRotationForMask(4, wideRiverRoundedEndBaseRotationDegreesProperty.floatValue)),
                new WaterTileOrientationUtility.NamedRotation("Connected Left", WaterTileOrientationUtility.GetWideRiverRotationForMask(8, wideRiverRoundedEndBaseRotationDegreesProperty.floatValue)),
            });
    }

    void DrawOrientationPreviewRow(string label, TileBase tile, WaterTileOrientationUtility.NamedRotation[] previews)
    {
        EditorGUILayout.Space(6f);
        EditorGUILayout.LabelField(label, EditorStyles.miniBoldLabel);

        if (tile == null)
        {
            EditorGUILayout.HelpBox("Assign a tile to see the rendered preview.", MessageType.None);
            return;
        }

        Rect totalRect = GUILayoutUtility.GetRect(
            10f,
            PreviewTileSize + 28f,
            GUILayout.ExpandWidth(true));

        EditorGUI.DrawRect(totalRect, new Color(0.14f, 0.14f, 0.14f));

        int count = previews.Length;
        float availableWidth = totalRect.width - (PreviewPadding * 2f);
        float cellWidth = availableWidth / Mathf.Max(1, count);

        for (int i = 0; i < count; i++)
        {
            Rect cellRect = new Rect(
                totalRect.x + PreviewPadding + (i * cellWidth),
                totalRect.y + PreviewPadding,
                cellWidth,
                PreviewTileSize);

            WaterTileOrientationUtility.NamedRotation preview = previews[i];
            DrawTilePreviewCell(tile, cellRect, preview.RotationDegrees);

            Rect labelRect = new Rect(cellRect.x, cellRect.yMax + 2f, cellRect.width, 20f);
            EditorGUI.LabelField(labelRect, preview.Label, CenteredMiniLabel);
        }
    }

    void DrawTilePreviewCell(TileBase tile, Rect rect, float rotationDegrees)
    {
        EditorGUI.DrawRect(rect, new Color(0.08f, 0.08f, 0.08f));
        Rect innerRect = new Rect(rect.x + 3f, rect.y + 3f, rect.width - 6f, rect.height - 6f);
        EditorGUI.DrawRect(innerRect, new Color(0.18f, 0.18f, 0.18f));

        Sprite sprite = ExtractSprite(tile);
        if (sprite == null || sprite.texture == null)
        {
            EditorGUI.LabelField(innerRect, "No Sprite", CenteredMiniLabel);
            return;
        }

        Matrix4x4 previousMatrix = GUI.matrix;
        Matrix4x4 matrix = GetPreviewMatrix(sprite, innerRect, rotationDegrees);
        GUI.matrix = matrix;
        DrawSprite(sprite);
        GUI.matrix = previousMatrix;
    }

    static Matrix4x4 GetPreviewMatrix(Sprite sprite, Rect bounds, float rotationDegrees)
    {
        Rect localRect = GetLocalSpriteRect(sprite);
        float spriteWidth = Mathf.Max(1f, localRect.width);
        float spriteHeight = Mathf.Max(1f, localRect.height);
        float radians = rotationDegrees * Mathf.Deg2Rad;
        float cos = Mathf.Abs(Mathf.Cos(radians));
        float sin = Mathf.Abs(Mathf.Sin(radians));
        float rotatedWidth = (spriteWidth * cos) + (spriteHeight * sin);
        float rotatedHeight = (spriteWidth * sin) + (spriteHeight * cos);
        float scale = Mathf.Min(bounds.width / rotatedWidth, bounds.height / rotatedHeight);

        if (!float.IsFinite(scale) || scale <= 0f)
        {
            scale = 1f;
        }

        // IMGUI uses a Y-down coordinate system, so we negate the angle here to
        // match the visual result of positive Z rotation in the Tilemap/world.
        return Matrix4x4.TRS(bounds.center, Quaternion.Euler(0f, 0f, -rotationDegrees), new Vector3(scale, scale, 1f));
    }

    static void DrawSprite(Sprite sprite)
    {
        Rect textureRect = sprite.textureRect;
        Texture2D texture = sprite.texture;
        Rect uv = new Rect(
            textureRect.x / texture.width,
            textureRect.y / texture.height,
            textureRect.width / texture.width,
            textureRect.height / texture.height);

        GUI.DrawTextureWithTexCoords(GetLocalSpriteRect(sprite), texture, uv, true);
    }

    static Rect GetLocalSpriteRect(Sprite sprite)
    {
        float x = -sprite.pivot.x;
        float y = -(sprite.rect.height - sprite.pivot.y);
        return new Rect(x, y, sprite.rect.width, sprite.rect.height);
    }

    static Sprite ExtractSprite(TileBase tile)
    {
        if (tile is Tile unityTile)
        {
            return unityTile.sprite;
        }

        return null;
    }

    static GUIStyle CenteredMiniLabel
    {
        get
        {
            var style = new GUIStyle(EditorStyles.miniLabel);
            style.alignment = TextAnchor.MiddleCenter;
            style.wordWrap = true;
            return style;
        }
    }
}
