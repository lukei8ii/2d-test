using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PrototypeSetup
{
    struct SpriteAssetSpec
    {
        public string AssetPath;
        public int FrameWidth;
        public int FrameHeight;
        public int FrameIndex;
        public string GeneratedAssetPath;
        public RectInt CropRectTopLeft;
    }

    public const string PrototypeScenePath = "Assets/Scenes/Prototype.unity";
    const string GeneratedFolder = "Assets/Generated";
    const string GeneratedSpritePath = GeneratedFolder + "/proto_pixel.png";
    const string PrefabFolder = "Assets/Prefabs";
    const string PlayerPrefabPath = PrefabFolder + "/Player.prefab";
    const string Tree1PrefabPath = PrefabFolder + "/Tree1.prefab";
    const string Tree2PrefabPath = PrefabFolder + "/Tree2.prefab";
    const string WorkbenchPrefabPath = PrefabFolder + "/Workbench.prefab";
    const string BrickForgePrefabPath = PrefabFolder + "/BrickForge.prefab";
    const string IronForgePrefabPath = PrefabFolder + "/IronForge.prefab";
    const string TrainPrefabPath = PrefabFolder + "/Train.prefab";
    const string TracksPrefabPath = PrefabFolder + "/Tracks.prefab";
    static readonly SpriteAssetSpec PlayerSpriteSpec = new SpriteAssetSpec
    {
        AssetPath = "Assets/Art/Pixel Crawler/Entities/Npc's/Knight/Idle/Idle-Sheet.png",
        FrameWidth = 32,
        FrameHeight = 32,
        FrameIndex = 0
    };

    [MenuItem("Treasure Train/Open Prototype Scene")]
    public static void OpenPrototypeScene()
    {
        if (File.Exists(PrototypeScenePath))
        {
            EditorSceneManager.OpenScene(PrototypeScenePath, OpenSceneMode.Single);
            return;
        }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EnsurePrototypeScene(scene);
        SaveSceneIfDirty(scene);
    }

    public static bool EnsurePrototypeScene(Scene scene)
    {
        if (!scene.IsValid())
        {
            return false;
        }

        EnsureFolders();
        Sprite fallbackSprite = LoadOrCreatePrototypeSprite();
        Sprite playerSprite = LoadPreferredSprite(PlayerSpriteSpec, fallbackSprite);

        bool changed = false;
        changed |= RemoveRootIfPresent(scene, "Building2TopCollider");
        changed |= RemoveRootIfPresent(scene, "Building1");
        changed |= RemoveRootIfPresent(scene, "Building2");
        changed |= RemoveRootIfPresent(scene, "CollisionTuningController");
        changed |= RemoveRootIfPresent(scene, "BrickForgeCollider");
        changed |= RemoveLegacyRootIfPresent(scene, "Train", TrainPrefabPath);
        changed |= RemoveLegacyRootIfPresent(scene, "Tracks", TracksPrefabPath);
        changed |= RemoveLegacyRootIfPresent(scene, "Tree1", Tree1PrefabPath);
        changed |= RemoveLegacyRootIfPresent(scene, "Tree2", Tree2PrefabPath);
        changed |= RemoveLegacyRootIfPresent(scene, "Workbench", WorkbenchPrefabPath);
        changed |= RemoveLegacyRootIfPresent(scene, "BrickForge", BrickForgePrefabPath);
        changed |= RemoveRootIfPresent(scene, "MetalForge");
        changed |= RemoveLegacyRootIfPresent(scene, "IronForge", IronForgePrefabPath);
        changed |= EnsurePlayerOrPrefab(scene, playerSprite, fallbackSprite);
        changed |= EnsureVerticalSpriteSorter(scene, "Player");
        changed |= EnsurePrefabInstance(scene, "Train", TrainPrefabPath, new Vector3(0f, -4f, 0f), new Vector3(2f, 1f, 1f));
        changed |= EnsurePrefabInstance(scene, "Tracks", TracksPrefabPath, new Vector3(0f, -3.6f, 0f), new Vector3(10f, 0.5f, 1f));
        changed |= EnsurePrefabInstance(scene, "Tree1", Tree1PrefabPath, new Vector3(-3f, 2f, 0f), Vector3.one);
        changed |= EnsurePrefabInstance(scene, "Tree2", Tree2PrefabPath, new Vector3(3f, 1.5f, 0f), Vector3.one);
        changed |= EnsurePrefabInstance(scene, "Workbench", WorkbenchPrefabPath, new Vector3(-5f, -1f, 0f), Vector3.one);
        changed |= EnsurePrefabInstance(scene, "BrickForge", BrickForgePrefabPath, new Vector3(5.55f, 0.52f, 0f), Vector3.one);
        changed |= EnsurePrefabInstance(scene, "IronForge", IronForgePrefabPath, new Vector3(5f, -0.8f, 0f), Vector3.one);
        changed |= EnsureVerticalSpriteSorter(scene, "Train");
        changed |= EnsureVerticalSpriteSorter(scene, "Tree1");
        changed |= EnsureVerticalSpriteSorter(scene, "Tree2");
        changed |= EnsureVerticalSpriteSorter(scene, "Workbench");
        changed |= EnsureVerticalSpriteSorter(scene, "BrickForge");
        changed |= EnsureVerticalSpriteSorter(scene, "IronForge");
        changed |= EnsureMainCamera(scene);

        if (changed)
        {
            EditorSceneManager.MarkSceneDirty(scene);
        }

        return changed;
    }

    public static bool SaveSceneIfDirty(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded)
        {
            return false;
        }

        if (!scene.isDirty)
        {
            return false;
        }

        return EditorSceneManager.SaveScene(scene, PrototypeScenePath);
    }

    static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(GeneratedFolder))
        {
            AssetDatabase.CreateFolder("Assets", "Generated");
        }

        if (!AssetDatabase.IsValidFolder(PrefabFolder))
        {
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        }

        if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
        {
            AssetDatabase.CreateFolder("Assets", "Scenes");
        }
    }

    static Sprite LoadOrCreatePrototypeSprite()
    {
        if (!File.Exists(GeneratedSpritePath))
        {
            Texture2D tex = new Texture2D(32, 32);
            Color32 c = new Color32(160, 160, 160, 255);
            for (int x = 0; x < tex.width; x++)
            {
                for (int y = 0; y < tex.height; y++)
                {
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes(GeneratedSpritePath, png);
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(GeneratedSpritePath);
            var importer = AssetImporter.GetAtPath(GeneratedSpritePath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.filterMode = FilterMode.Point;
                importer.spritePixelsPerUnit = 32;
                importer.SaveAndReimport();
            }
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(GeneratedSpritePath);
    }

    static Sprite LoadPreferredSprite(SpriteAssetSpec spec, Sprite fallbackSprite)
    {
        if (!File.Exists(spec.AssetPath))
        {
            return fallbackSprite;
        }

        if (!string.IsNullOrEmpty(spec.GeneratedAssetPath))
        {
            EnsureCroppedSpriteAsset(spec);
            ConfigureSpriteImporter(spec.GeneratedAssetPath, 0, 0);
            var generatedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(spec.GeneratedAssetPath);
            return generatedSprite != null ? generatedSprite : fallbackSprite;
        }

        ConfigureSpriteImporter(spec.AssetPath, spec.FrameWidth, spec.FrameHeight);

        var sprites = AssetDatabase.LoadAllAssetRepresentationsAtPath(spec.AssetPath)
            .OfType<Sprite>()
            .OrderBy(sprite => sprite.name)
            .ToArray();
        if (sprites.Length > 0)
        {
            int index = Mathf.Clamp(spec.FrameIndex, 0, sprites.Length - 1);
            return sprites[index];
        }

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spec.AssetPath);
        return sprite != null ? sprite : fallbackSprite;
    }

    static void EnsureCroppedSpriteAsset(SpriteAssetSpec spec)
    {
        if (string.IsNullOrEmpty(spec.GeneratedAssetPath))
        {
            return;
        }

        var importer = AssetImporter.GetAtPath(spec.AssetPath) as TextureImporter;
        if (importer == null)
        {
            return;
        }

        bool reimportSource = false;
        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            reimportSource = true;
        }

        if (importer.filterMode != FilterMode.Point)
        {
            importer.filterMode = FilterMode.Point;
            reimportSource = true;
        }

        if (!importer.isReadable)
        {
            importer.isReadable = true;
            reimportSource = true;
        }

        if (reimportSource)
        {
            importer.SaveAndReimport();
        }

        var source = AssetDatabase.LoadAssetAtPath<Texture2D>(spec.AssetPath);
        if (source == null)
        {
            return;
        }

        int sourceY = source.height - spec.CropRectTopLeft.y - spec.CropRectTopLeft.height;
        var pixels = source.GetPixels(spec.CropRectTopLeft.x, sourceY, spec.CropRectTopLeft.width, spec.CropRectTopLeft.height);
        var output = new Texture2D(spec.CropRectTopLeft.width, spec.CropRectTopLeft.height, TextureFormat.RGBA32, false);
        output.filterMode = FilterMode.Point;
        output.SetPixels(pixels);
        output.Apply();

        byte[] png = output.EncodeToPNG();
        Object.DestroyImmediate(output);

        File.WriteAllBytes(spec.GeneratedAssetPath, png);
        AssetDatabase.ImportAsset(spec.GeneratedAssetPath, ImportAssetOptions.ForceUpdate);
    }

    static void ConfigureSpriteImporter(string assetPath, int frameWidth, int frameHeight)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            return;
        }

        bool changed = false;

        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            changed = true;
        }

        if (importer.filterMode != FilterMode.Point)
        {
            importer.filterMode = FilterMode.Point;
            changed = true;
        }

        if (!Mathf.Approximately(importer.spritePixelsPerUnit, 32f))
        {
            importer.spritePixelsPerUnit = 32f;
            changed = true;
        }

        if (frameWidth > 0 && frameHeight > 0)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (texture != null)
            {
                int columns = texture.width / frameWidth;
                int rows = texture.height / frameHeight;
                if (importer.spriteImportMode != SpriteImportMode.Multiple)
                {
                    importer.spriteImportMode = SpriteImportMode.Multiple;
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                    changed = false;
                }

                ApplySpriteSheetMetadata(importer, texture.width, texture.height, frameWidth, frameHeight, columns, rows);
            }
        }
        else if (importer.spriteImportMode != SpriteImportMode.Single)
        {
            importer.spriteImportMode = SpriteImportMode.Single;
            changed = true;
        }

        if (changed)
        {
            importer.SaveAndReimport();
        }
    }

    static void ApplySpriteSheetMetadata(TextureImporter importer, int textureWidth, int textureHeight, int frameWidth, int frameHeight, int columns, int rows)
    {
        var factory = new SpriteDataProviderFactories();
        factory.Init();

        var dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
        if (dataProvider == null)
        {
            return;
        }

        dataProvider.InitSpriteEditorDataProvider();

        var spriteRects = new SpriteRect[columns * rows];
        int index = 0;
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                spriteRects[index] = new SpriteRect
                {
                    name = "frame_" + index,
                    spriteID = GUID.Generate(),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    rect = new Rect(column * frameWidth, textureHeight - ((row + 1) * frameHeight), frameWidth, frameHeight)
                };
                index++;
            }
        }

        dataProvider.SetSpriteRects(spriteRects);

        var nameFileIdProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (nameFileIdProvider != null)
        {
            var pairs = spriteRects
                .Select(spriteRect => new SpriteNameFileIdPair(spriteRect.name, spriteRect.spriteID))
                .ToArray();
            nameFileIdProvider.SetNameFileIdPairs(pairs);
        }

        dataProvider.Apply();
        importer.SaveAndReimport();
    }

    static bool EnsurePlayerOrPrefab(Scene scene, Sprite sprite, Sprite fallbackSprite)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath) != null)
        {
            return EnsurePrefabInstance(scene, "Player", PlayerPrefabPath, Vector3.zero, Vector3.one);
        }

        return EnsurePlayer(scene, sprite, fallbackSprite);
    }

    static bool EnsurePlayer(Scene scene, Sprite sprite, Sprite fallbackSprite)
    {
        var player = FindOrCreateRoot(scene, "Player", out bool created);
        bool changed = created;

        changed |= SetTag(player, "Player");
        changed |= SetLocalTransform(player.transform, Vector3.zero, Vector3.one);

        var spriteRenderer = GetOrAddComponent<SpriteRenderer>(player, ref changed);
        Color playerColor = sprite == fallbackSprite ? Color.green : Color.white;
        changed |= SetSpriteRenderer(spriteRenderer, sprite, playerColor, 0);

        var rigidbody = GetOrAddComponent<Rigidbody2D>(player, ref changed);
        changed |= SetRigidbody2D(rigidbody, 0f, true);

        var collider = GetOrAddComponent<BoxCollider2D>(player, ref changed);
        changed |= SetBoxCollider(collider, Vector2.zero, new Vector2(0.65f, 0.95f), false);
        GetOrAddComponent<PlayerController>(player, ref changed);
        var playerVisual = GetOrAddComponent<PlayerVisual>(player, ref changed);
        changed |= SetPlayerVisual(playerVisual, playerColor);
        GetOrAddComponent<ColliderDebugView>(player, ref changed);

        return changed;
    }

    static bool EnsureMainCamera(Scene scene)
    {
        var cameraObject = FindOrCreateRoot(scene, "Main Camera", out bool created);
        bool changed = created;

        changed |= SetTag(cameraObject, "MainCamera");
        changed |= SetLocalTransform(cameraObject.transform, new Vector3(0f, 0f, -10f), Vector3.one);

        var camera = GetOrAddComponent<Camera>(cameraObject, ref changed);
        changed |= SetCamera(camera);

        var follow = GetOrAddComponent<CameraFollow>(cameraObject, ref changed);
        var player = FindRoot(scene, "Player");
        if (player != null && follow.target != player.transform)
        {
            follow.target = player.transform;
            changed = true;
        }

        return changed;
    }

    static bool RemoveRootIfPresent(Scene scene, string name)
    {
        var go = FindRoot(scene, name);
        if (go == null)
        {
            return false;
        }

        Object.DestroyImmediate(go);
        return true;
    }

    static bool RemoveLegacyRootIfPresent(Scene scene, string objectName, string prefabPath)
    {
        var existing = FindRoot(scene, objectName);
        if (existing == null)
        {
            return false;
        }

        var expectedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (expectedPrefab == null)
        {
            return false;
        }

        if (PrefabUtility.GetCorrespondingObjectFromSource(existing) == expectedPrefab)
        {
            return false;
        }

        Object.DestroyImmediate(existing);
        return true;
    }

    static bool EnsurePrefabInstance(Scene scene, string objectName, string prefabPath, Vector3 position, Vector3 scale)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            Debug.LogWarning("PrototypeSetup could not find prefab at " + prefabPath + " for " + objectName + ".");
            return false;
        }

        var existing = FindRoot(scene, objectName);
        bool needsReplacement = existing == null || PrefabUtility.GetCorrespondingObjectFromSource(existing) != prefab;
        if (needsReplacement)
        {
            if (existing != null)
            {
                Object.DestroyImmediate(existing);
            }

            var instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
            if (instance == null)
            {
                return false;
            }

            instance.name = objectName;
            instance.transform.position = position;
            instance.transform.rotation = Quaternion.identity;
            instance.transform.localScale = scale;
            return true;
        }

        bool changed = false;
        if (existing.transform.position != position)
        {
            existing.transform.position = position;
            changed = true;
        }

        if (existing.transform.rotation != Quaternion.identity)
        {
            existing.transform.rotation = Quaternion.identity;
            changed = true;
        }

        if (existing.transform.localScale != scale)
        {
            existing.transform.localScale = scale;
            changed = true;
        }

        if (existing.name != objectName)
        {
            existing.name = objectName;
            changed = true;
        }

        return changed;
    }

    static bool EnsureVerticalSpriteSorter(Scene scene, string objectName)
    {
        var existing = FindRoot(scene, objectName);
        if (existing == null)
        {
            return false;
        }

        bool changed = false;
        GetOrAddComponent<VerticalSpriteSorter>(existing, ref changed);
        return changed;
    }

    static GameObject FindOrCreateRoot(Scene scene, string name, out bool created)
    {
        var existing = FindRoot(scene, name);
        if (existing != null)
        {
            created = false;
            return existing;
        }

        created = true;
        var go = new GameObject(name);
        SceneManager.MoveGameObjectToScene(go, scene);
        return go;
    }

    static GameObject FindRoot(Scene scene, string name)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == name)
            {
                return root;
            }
        }

        return null;
    }

    static T GetOrAddComponent<T>(GameObject go, ref bool changed) where T : Component
    {
        var component = go.GetComponent<T>();
        if (component == null)
        {
            component = go.AddComponent<T>();
            changed = true;
        }

        return component;
    }

    static bool SetTag(GameObject go, string tag)
    {
        if (go.tag == tag)
        {
            return false;
        }

        go.tag = tag;
        return true;
    }

    static bool SetLocalTransform(Transform transformToUpdate, Vector3 position, Vector3 scale)
    {
        bool changed = false;
        if (transformToUpdate.position != position)
        {
            transformToUpdate.position = position;
            changed = true;
        }

        if (transformToUpdate.localScale != scale)
        {
            transformToUpdate.localScale = scale;
            changed = true;
        }

        if (transformToUpdate.rotation != Quaternion.identity)
        {
            transformToUpdate.rotation = Quaternion.identity;
            changed = true;
        }

        return changed;
    }

    static bool SetSpriteRenderer(SpriteRenderer spriteRenderer, Sprite sprite, Color color, int sortingOrder)
    {
        bool changed = false;
        if (spriteRenderer.sprite != sprite)
        {
            spriteRenderer.sprite = sprite;
            changed = true;
        }

        if (spriteRenderer.color != color)
        {
            spriteRenderer.color = color;
            changed = true;
        }

        if (spriteRenderer.sortingOrder != sortingOrder)
        {
            spriteRenderer.sortingOrder = sortingOrder;
            changed = true;
        }

        return changed;
    }

    static bool SetRigidbody2D(Rigidbody2D rigidbody, float gravityScale, bool freezeRotation)
    {
        bool changed = false;
        if (!Mathf.Approximately(rigidbody.gravityScale, gravityScale))
        {
            rigidbody.gravityScale = gravityScale;
            changed = true;
        }

        if (rigidbody.freezeRotation != freezeRotation)
        {
            rigidbody.freezeRotation = freezeRotation;
            changed = true;
        }

        return changed;
    }

    static bool SetBoxCollider(BoxCollider2D collider, Vector2 offset, Vector2 size, bool isTrigger)
    {
        bool changed = false;
        if (collider.offset != offset)
        {
            collider.offset = offset;
            changed = true;
        }

        if (collider.size != size)
        {
            collider.size = size;
            changed = true;
        }

        if (collider.isTrigger != isTrigger)
        {
            collider.isTrigger = isTrigger;
            changed = true;
        }

        return changed;
    }

    static bool SetCircleCollider(CircleCollider2D collider, Vector2 offset, float radius, bool isTrigger)
    {
        bool changed = false;
        if (collider.offset != offset)
        {
            collider.offset = offset;
            changed = true;
        }

        if (!Mathf.Approximately(collider.radius, radius))
        {
            collider.radius = radius;
            changed = true;
        }

        if (collider.isTrigger != isTrigger)
        {
            collider.isTrigger = isTrigger;
            changed = true;
        }

        return changed;
    }

    static bool SetPlayerVisual(PlayerVisual playerVisual, Color bodyColor)
    {
        bool changed = false;
        if (playerVisual.bodyColor != bodyColor)
        {
            playerVisual.bodyColor = bodyColor;
            changed = true;
        }

        return changed;
    }

    static bool SetCamera(Camera camera)
    {
        bool changed = false;
        if (!camera.orthographic)
        {
            camera.orthographic = true;
            changed = true;
        }

        if (!Mathf.Approximately(camera.orthographicSize, 5f))
        {
            camera.orthographicSize = 5f;
            changed = true;
        }

        return changed;
    }
}
