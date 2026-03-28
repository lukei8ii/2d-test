using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PlayerAnimationAssetsSetup
{
    const string AnimationFolder = "Assets/Animations";
    const string PlayerAnimationFolder = AnimationFolder + "/Player";
    const string ControllerPath = PlayerAnimationFolder + "/Player.controller";

    const string IdleDownSheetPath = "Assets/Art/Pixel Crawler/Entities/Characters/Body_A/Animations/Idle_Base/Idle_Down-Sheet.png";
    const string IdleSideSheetPath = "Assets/Art/Pixel Crawler/Entities/Characters/Body_A/Animations/Idle_Base/Idle_Side-Sheet.png";
    const string IdleUpSheetPath = "Assets/Art/Pixel Crawler/Entities/Characters/Body_A/Animations/Idle_Base/Idle_Up-Sheet.png";
    const string WalkDownSheetPath = "Assets/Art/Pixel Crawler/Entities/Characters/Body_A/Animations/Walk_Base/Walk_Down-Sheet.png";
    const string WalkSideSheetPath = "Assets/Art/Pixel Crawler/Entities/Characters/Body_A/Animations/Walk_Base/Walk_Side-Sheet.png";
    const string WalkUpSheetPath = "Assets/Art/Pixel Crawler/Entities/Characters/Body_A/Animations/Walk_Base/Walk_Up-Sheet.png";

    const string IdleDownClipPath = PlayerAnimationFolder + "/IdleDown.anim";
    const string IdleSideClipPath = PlayerAnimationFolder + "/IdleSide.anim";
    const string IdleUpClipPath = PlayerAnimationFolder + "/IdleUp.anim";
    const string WalkDownClipPath = PlayerAnimationFolder + "/WalkDown.anim";
    const string WalkSideClipPath = PlayerAnimationFolder + "/WalkSide.anim";
    const string WalkUpClipPath = PlayerAnimationFolder + "/WalkUp.anim";

    const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
    const string PrototypeScenePath = "Assets/Scenes/Prototype.unity";

    [InitializeOnLoadMethod]
    static void EnsurePlayerAnimationAssets()
    {
        EditorApplication.delayCall += EnsurePlayerAnimationAssetsDelayed;
    }

    static void EnsurePlayerAnimationAssetsDelayed()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        EnsureFolder("Assets", "Animations");
        EnsureFolder(AnimationFolder, "Player");

        EnsurePixelsPerUnit(IdleDownSheetPath, 32f);
        EnsurePixelsPerUnit(IdleSideSheetPath, 32f);
        EnsurePixelsPerUnit(IdleUpSheetPath, 32f);
        EnsurePixelsPerUnit(WalkDownSheetPath, 32f);
        EnsurePixelsPerUnit(WalkSideSheetPath, 32f);
        EnsurePixelsPerUnit(WalkUpSheetPath, 32f);

        var idleDown = EnsureSpriteClip(IdleDownClipPath, IdleDownSheetPath, 4f);
        var idleSide = EnsureSpriteClip(IdleSideClipPath, IdleSideSheetPath, 4f);
        var idleUp = EnsureSpriteClip(IdleUpClipPath, IdleUpSheetPath, 4f);
        var walkDown = EnsureSpriteClip(WalkDownClipPath, WalkDownSheetPath, 10f);
        var walkSide = EnsureSpriteClip(WalkSideClipPath, WalkSideSheetPath, 10f);
        var walkUp = EnsureSpriteClip(WalkUpClipPath, WalkUpSheetPath, 10f);

        if (idleDown == null || idleSide == null || idleUp == null || walkDown == null || walkSide == null || walkUp == null)
        {
            return;
        }

        var idleDownDefaultSprite = LoadFirstSprite(IdleDownSheetPath);
        if (idleDownDefaultSprite == null)
        {
            return;
        }

        var controller = EnsureController(
            idleDown,
            idleSide,
            idleUp,
            walkDown,
            walkSide,
            walkUp);

        if (controller == null)
        {
            return;
        }

        EnsurePlayerPrefabAnimator(controller, idleDownDefaultSprite);
        EnsurePrototypePlayerAnimator(controller, idleDownDefaultSprite);

        AssetDatabase.SaveAssets();
    }

    static void EnsurePixelsPerUnit(string texturePath, float pixelsPerUnit)
    {
        var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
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

        if (!Mathf.Approximately(importer.spritePixelsPerUnit, pixelsPerUnit))
        {
            importer.spritePixelsPerUnit = pixelsPerUnit;
            changed = true;
        }

        if (!changed)
        {
            return;
        }

        importer.SaveAndReimport();
    }

    static void EnsureFolder(string parentFolder, string childFolderName)
    {
        string folderPath = parentFolder + "/" + childFolderName;
        if (!AssetDatabase.IsValidFolder(folderPath))
        {
            AssetDatabase.CreateFolder(parentFolder, childFolderName);
        }
    }

    static AnimationClip EnsureSpriteClip(string clipPath, string spriteSheetPath, float frameRate)
    {
        var sprites = AssetDatabase.LoadAllAssetRepresentationsAtPath(spriteSheetPath)
            .OfType<Sprite>()
            .OrderBy(sprite => sprite.name)
            .ToArray();
        if (sprites.Length == 0)
        {
            Debug.LogWarning("PlayerAnimationAssetsSetup could not load sprites from " + spriteSheetPath + ".");
            return null;
        }

        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, clipPath);
        }

        clip.frameRate = frameRate;

        var binding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = string.Empty,
            propertyName = "m_Sprite"
        };

        var keyframes = new ObjectReferenceKeyframe[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
        {
            keyframes[i] = new ObjectReferenceKeyframe
            {
                time = i / frameRate,
                value = sprites[i]
            };
        }

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        EditorUtility.SetDirty(clip);
        return clip;
    }

    static Sprite LoadFirstSprite(string spriteSheetPath)
    {
        return AssetDatabase.LoadAllAssetRepresentationsAtPath(spriteSheetPath)
            .OfType<Sprite>()
            .OrderBy(sprite => sprite.name)
            .FirstOrDefault();
    }

    static AnimatorController EnsureController(
        AnimationClip idleDown,
        AnimationClip idleSide,
        AnimationClip idleUp,
        AnimationClip walkDown,
        AnimationClip walkSide,
        AnimationClip walkUp)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        }

        controller.parameters = new AnimatorControllerParameter[0];
        controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Direction", AnimatorControllerParameterType.Int);

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        stateMachine.anyStateTransitions = new AnimatorStateTransition[0];
        stateMachine.states = new ChildAnimatorState[0];

        var idleDownState = AddState(stateMachine, "IdleDown", idleDown, new Vector3(240f, 0f));
        var idleSideState = AddState(stateMachine, "IdleSide", idleSide, new Vector3(460f, 0f));
        var idleUpState = AddState(stateMachine, "IdleUp", idleUp, new Vector3(680f, 0f));
        var walkDownState = AddState(stateMachine, "WalkDown", walkDown, new Vector3(240f, 160f));
        var walkSideState = AddState(stateMachine, "WalkSide", walkSide, new Vector3(460f, 160f));
        var walkUpState = AddState(stateMachine, "WalkUp", walkUp, new Vector3(680f, 160f));

        stateMachine.defaultState = idleDownState;

        AddAnyStateTransition(stateMachine, idleDownState, false, 0);
        AddAnyStateTransition(stateMachine, idleSideState, false, 1);
        AddAnyStateTransition(stateMachine, idleUpState, false, 2);
        AddAnyStateTransition(stateMachine, walkDownState, true, 0);
        AddAnyStateTransition(stateMachine, walkSideState, true, 1);
        AddAnyStateTransition(stateMachine, walkUpState, true, 2);

        EditorUtility.SetDirty(controller);
        return controller;
    }

    static AnimatorState AddState(AnimatorStateMachine stateMachine, string name, Motion motion, Vector3 position)
    {
        var state = stateMachine.AddState(name, position);
        state.motion = motion;
        state.writeDefaultValues = true;
        return state;
    }

    static void AddAnyStateTransition(AnimatorStateMachine stateMachine, AnimatorState destination, bool isMoving, int direction)
    {
        var transition = stateMachine.AddAnyStateTransition(destination);
        transition.hasExitTime = false;
        transition.hasFixedDuration = true;
        transition.duration = 0f;
        transition.offset = 0f;
        transition.canTransitionToSelf = false;
        transition.AddCondition(isMoving ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, "IsMoving");
        transition.AddCondition(AnimatorConditionMode.Equals, direction, "Direction");
    }

    static void EnsurePlayerPrefabAnimator(AnimatorController controller, Sprite defaultSprite)
    {
        var prefabRoot = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        if (prefabRoot == null)
        {
            return;
        }

        bool changed = false;

        var animator = prefabRoot.GetComponent<Animator>();
        if (animator == null)
        {
            animator = prefabRoot.AddComponent<Animator>();
            changed = true;
        }

        if (animator.runtimeAnimatorController != controller)
        {
            animator.runtimeAnimatorController = controller;
            changed = true;
        }

        if (prefabRoot.GetComponent<PlayerAnimationDriver>() == null)
        {
            prefabRoot.AddComponent<PlayerAnimationDriver>();
            changed = true;
        }

        var spriteRenderer = prefabRoot.GetComponent<SpriteRenderer>();
        if (spriteRenderer != null && spriteRenderer.sprite != defaultSprite)
        {
            spriteRenderer.sprite = defaultSprite;
            changed = true;
        }

        var legacyAnimator = prefabRoot.GetComponent("PlayerSpriteAnimator");
        if (legacyAnimator != null)
        {
            Object.DestroyImmediate(legacyAnimator, true);
            changed = true;
        }

        if (changed)
        {
            EditorUtility.SetDirty(prefabRoot);
            PrefabUtility.SavePrefabAsset(prefabRoot);
        }
    }

    static void EnsurePrototypePlayerAnimator(AnimatorController controller, Sprite defaultSprite)
    {
        var scene = EditorSceneManager.GetSceneByPath(PrototypeScenePath);
        if (!scene.IsValid() || !scene.isLoaded)
        {
            return;
        }

        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name != "Player")
            {
                continue;
            }

            bool changed = false;
            var animator = root.GetComponent<Animator>();
            if (animator == null)
            {
                animator = root.AddComponent<Animator>();
                changed = true;
            }

            if (animator.runtimeAnimatorController != controller)
            {
                animator.runtimeAnimatorController = controller;
                changed = true;
            }

            if (root.GetComponent<PlayerAnimationDriver>() == null)
            {
                root.AddComponent<PlayerAnimationDriver>();
                changed = true;
            }

            var spriteRenderer = root.GetComponent<SpriteRenderer>();
            if (spriteRenderer != null && spriteRenderer.sprite != defaultSprite)
            {
                spriteRenderer.sprite = defaultSprite;
                changed = true;
            }

            var legacyAnimator = root.GetComponent("PlayerSpriteAnimator");
            if (legacyAnimator != null)
            {
                Object.DestroyImmediate(legacyAnimator);
                changed = true;
            }

            if (changed)
            {
                EditorUtility.SetDirty(root);
                EditorSceneManager.MarkSceneDirty(scene);
            }
        }
    }
}
