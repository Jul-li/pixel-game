using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MageAttackSetup
{
    private const string AnimationFolder = "Assets/Animations";
    private const string PrefabFolder = "Assets/Prefabs";
    private const string SceneFolder = "Assets/Scenes";
    private const string ProjectileSpritePath = "Assets/GameAssets/03_VFX/Magic/pixgame_vfx_magic_projectile.png";
    private const string MagePortraitSpritePath = "Assets/Art/MagePortrait.png";
    private const string UiAvatarFramePath = "Assets/GameAssets/04_UI/AvatarFrame/pixgame_ui_avatar_frame.png";
    private const string UiHpBarPath = "Assets/GameAssets/04_UI/HPBar/pixgame_ui_hp_bar.png";
    private const string UiMpBarPath = "Assets/GameAssets/04_UI/MPBar/pixgame_ui_mp_bar.png";
    private const string UiStatusBarPath = "Assets/GameAssets/04_UI/StatusBar/pixgame_ui_status_bar.png";
    private const string UiMonsterHpFramePath = "Assets/GameAssets/04_UI/MonsterHPFrame/pixgame_ui_monster_hp_frame.png";
    private const string UiMonsterHpBarPath = "Assets/GameAssets/04_UI/MonsterHPBar/pixgame_ui_monster_hp_bar.png";
    private const string SkillIcePath = "Assets/GameAssets/02_Character/Mage/Skill/Ice/pixgame_mage_skill_ice.png";
    private const string SkillFirePath = "Assets/GameAssets/02_Character/Mage/Skill/Fire/pixgame_mage_skill_fire.png";
    private const string SkillLightningPath = "Assets/GameAssets/02_Character/Mage/Skill/Lightning/pixgame_mage_skill_lightning.png";
    private const string DisabledSkillIconFolder = "Assets/Art/DisabledSkillIcons";
    private const string CrystalBugFrameFolderPath = "Assets/GameAssets/02_Character/CrystalBug";
    private const string CrystalBugWalkFolderPath = CrystalBugFrameFolderPath + "/Walk";
    private const string CrystalBugAttackFolderPath = CrystalBugFrameFolderPath + "/Attack";
    private const string CrystalBugDeathFolderPath = CrystalBugFrameFolderPath + "/Death";
    private const string ControllerPath = AnimationFolder + "/Mage.controller";
    private const string PrefabPath = PrefabFolder + "/Mage_Player.prefab";
    private const string ProjectilePrefabPath = PrefabFolder + "/Magic_Projectile.prefab";
    private const string CrystalBugPrefabPath = PrefabFolder + "/CrystalBug_Enemy.prefab";
    private const string ScenePath = SceneFolder + "/MageAttackDemo.unity";
    private const float DefaultFrameRate = 12f;
    private const float ScenePixelsPerUnit = 100f;
    private const float SceneLayerHorizontalScale = 1.015f;

    private static readonly SceneLayerSpec[] SceneLayerSpecs =
    {
        new SceneLayerSpec("Background", "Assets/GameAssets/01_Scene/Background/pixgame_scene_background_night_sky.png", -60, new Vector3(0f, 0f, 5f)),
        new SceneLayerSpec("Far", "Assets/GameAssets/01_Scene/Far/pixgame_scene_far_castle_mountains.png", -50, new Vector3(0f, 0f, 4f)),
        new SceneLayerSpec("Midground", "Assets/GameAssets/01_Scene/Midground/pixgame_scene_midground_castle_ruins.png", -40, new Vector3(0f, 0f, 3f)),
        new SceneLayerSpec("Ground", "Assets/GameAssets/01_Scene/Ground/pixgame_scene_ground_ruins_platform.png", -20, new Vector3(0f, 0f, 2f)),
        new SceneLayerSpec("Props", "Assets/GameAssets/01_Scene/Props/pixgame_scene_props_ruins_gate_lanterns.png", -10, new Vector3(0f, 0f, 1f)),
        new SceneLayerSpec("Foreground", "Assets/GameAssets/01_Scene/Foreground/pixgame_scene_foreground_ruins_frame.png", 30, new Vector3(0f, 0f, -1f)),
    };

    private static readonly MageAnimationSpec[] AnimationSpecs =
    {
        new MageAnimationSpec("Idle", "Assets/GameAssets/02_Character/Mage/Idle", AnimationFolder + "/Mage_Idle.anim", 4f, true, null, 16, 1.25f),
        new MageAnimationSpec("Run", "Assets/GameAssets/02_Character/Mage/Run", AnimationFolder + "/Mage_Run.anim", 12f, true, null, 16, 0f),
        new MageAnimationSpec("Jump", "Assets/GameAssets/02_Character/Mage/Jump", AnimationFolder + "/Mage_Jump.anim", 12f, false, null, 16, 0f),
        new MageAnimationSpec("Attack", "Assets/GameAssets/02_Character/Mage/Attack", AnimationFolder + "/Mage_Attack.anim", DefaultFrameRate, false, "SpawnMagicProjectile", 16, 0f),
        new MageAnimationSpec("Death", "Assets/GameAssets/02_Character/Mage/Death", AnimationFolder + "/Mage_Death.anim", DefaultFrameRate, false, null, 16, 0f),
    };

    [MenuItem("Tools/Mage Attack/Setup From GameAssets")]
    public static void SetupFromSpriteSheet()
    {
        SyncWorkspaceGameAssets();

        Directory.CreateDirectory(AnimationFolder);
        Directory.CreateDirectory(PrefabFolder);
        Directory.CreateDirectory(SceneFolder);
        Directory.CreateDirectory("Assets/Art");

        Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
        Dictionary<string, Sprite[]> spritesByState = new Dictionary<string, Sprite[]>();

        foreach (MageAnimationSpec spec in AnimationSpecs)
        {
            if (!Directory.Exists(spec.FrameFolderPath))
            {
                Debug.LogError($"Missing animation frame folder: {spec.FrameFolderPath}");
                return;
            }

            string[] framePaths = GetFramePaths(spec.FrameFolderPath);
            if (framePaths.Length < spec.FrameCount)
            {
                Debug.LogError($"Expected at least {spec.FrameCount} PNG frames in {spec.FrameFolderPath}, but found {framePaths.Length}.");
                return;
            }

            string[] animationFramePaths = framePaths.Take(spec.FrameCount).ToArray();
            ConfigureFrameImporters(animationFramePaths);
            Sprite[] sprites = LoadFrameSprites(animationFramePaths);
            if (sprites.Length < spec.FrameCount)
            {
                Debug.LogError($"Expected at least {spec.FrameCount} sprites in {spec.FrameFolderPath}, but found {sprites.Length}.");
                return;
            }

            spritesByState[spec.StateName] = sprites;
            clips[spec.StateName] = CreateSpriteAnimation(spec, sprites);
        }

        GameObject projectilePrefab = CreateOrUpdateProjectilePrefab();
        CreateOrUpdatePrefab(spritesByState);
        AssignProjectilePrefab(projectilePrefab);
        GameObject crystalBugPrefab = CreateOrUpdateCrystalBugPrefab();
        CreateOrUpdateDemoScene(crystalBugPrefab);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        Debug.Log("Mage setup complete from GameAssets. Open Assets/Scenes/MageAttackDemo.unity, press A/D to run, Space to jump, J to attack.");
    }

    [MenuItem("Tools/Mage Attack/Force Rebuild From GameAssets")]
    public static void ForceRebuildFromGameAssets()
    {
        SetupFromSpriteSheet();
    }

    [MenuItem("Tools/Mage Attack/Setup From Sprite Sheet")]
    public static void LegacySetupFromSpriteSheet()
    {
        SetupFromSpriteSheet();
    }

    private static void SyncWorkspaceGameAssets()
    {
        string workspaceGameAssets = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "GameAssets"));
        string projectGameAssets = Path.Combine(Application.dataPath, "GameAssets");
        if (!Directory.Exists(workspaceGameAssets))
        {
            return;
        }

        CopyDirectory(workspaceGameAssets, projectGameAssets);
        AssetDatabase.Refresh();
    }

    private static void CopyDirectory(string sourceDirectory, string destinationDirectory)
    {
        Directory.CreateDirectory(destinationDirectory);

        foreach (string sourceFile in Directory.GetFiles(sourceDirectory))
        {
            if (sourceFile.EndsWith(".meta"))
            {
                continue;
            }

            string destinationFile = Path.Combine(destinationDirectory, Path.GetFileName(sourceFile));
            File.Copy(sourceFile, destinationFile, true);
        }

        foreach (string sourceChildDirectory in Directory.GetDirectories(sourceDirectory))
        {
            string destinationChildDirectory = Path.Combine(destinationDirectory, Path.GetFileName(sourceChildDirectory));
            CopyDirectory(sourceChildDirectory, destinationChildDirectory);
        }
    }

    private static string[] GetFramePaths(string folderPath)
    {
        return Directory.GetFiles(folderPath, "*.png")
            .OrderBy(GetTrailingFrameNumber)
            .ThenBy(path => path)
            .ToArray();
    }

    private static int GetTrailingFrameNumber(string path)
    {
        string fileName = Path.GetFileNameWithoutExtension(path);
        int end = fileName.Length - 1;
        while (end >= 0 && char.IsDigit(fileName[end]))
        {
            end--;
        }

        if (end == fileName.Length - 1)
        {
            return int.MaxValue;
        }

        string number = fileName.Substring(end + 1);
        return int.TryParse(number, out int frameNumber) ? frameNumber : int.MaxValue;
    }

    private static void ConfigureFrameImporters(string[] framePaths)
    {
        Vector2 stablePivot = CalculateMedianFootPivot(framePaths);
        for (int i = 0; i < framePaths.Length; i++)
        {
            ConfigureSingleFrameImporter(framePaths[i], stablePivot);
        }
    }

    private static void ConfigureSingleFrameImporter(string framePath, Vector2 pivot)
    {
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(framePath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100f;
        importer.spritePivot = pivot;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.alphaIsTransparency = true;

        TextureImporterSettings textureSettings = new TextureImporterSettings();
        importer.ReadTextureSettings(textureSettings);
        textureSettings.spriteAlignment = (int)SpriteAlignment.Custom;
        textureSettings.spriteMeshType = SpriteMeshType.FullRect;
        textureSettings.spriteExtrude = 2;
        importer.SetTextureSettings(textureSettings);
        importer.SaveAndReimport();
    }

    private static Texture2D LoadReadableTexture(string path)
    {
        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!texture.LoadImage(File.ReadAllBytes(path)))
        {
            Debug.LogError($"Could not read texture data at {path}.");
        }
        return texture;
    }

    private static Vector2 CalculateMedianFootPivot(string[] framePaths)
    {
        List<float> pivotXs = new List<float>(framePaths.Length);
        List<float> pivotYs = new List<float>(framePaths.Length);

        foreach (string framePath in framePaths)
        {
            Texture2D texture = LoadReadableTexture(framePath);
            Vector2 pivot = CalculateFootPivot(texture);
            Object.DestroyImmediate(texture);
            pivotXs.Add(pivot.x);
            pivotYs.Add(pivot.y);
        }

        return new Vector2(Median(pivotXs), Median(pivotYs));
    }

    private static float Median(List<float> values)
    {
        values.Sort();
        int middle = values.Count / 2;
        if (values.Count % 2 == 1)
        {
            return values[middle];
        }

        return (values[middle - 1] + values[middle]) * 0.5f;
    }

    private static Vector2 CalculateFootPivot(Texture2D texture)
    {
        int frameWidth = texture.width;
        int frameHeight = texture.height;
        int minY = frameHeight - 1;
        int minX = frameWidth - 1;
        int maxX = 0;
        bool foundOpaquePixel = false;

        for (int y = 0; y < frameHeight; y++)
        {
            for (int x = 0; x < frameWidth; x++)
            {
                Color32 pixel = texture.GetPixel(x, y);
                if (pixel.a <= 16)
                {
                    continue;
                }

                minY = Mathf.Min(minY, y);
                foundOpaquePixel = true;
            }
        }

        if (!foundOpaquePixel)
        {
            return new Vector2(0.5f, 0f);
        }

        int footY = FindStableFootY(texture, minY);
        int footBandTop = Mathf.Min(frameHeight - 1, footY + Mathf.RoundToInt(frameHeight * 0.2f));
        for (int y = footY; y <= footBandTop; y++)
        {
            for (int x = 0; x < frameWidth; x++)
            {
                Color32 pixel = texture.GetPixel(x, y);
                if (pixel.a <= 16)
                {
                    continue;
                }

                minX = Mathf.Min(minX, x);
                maxX = Mathf.Max(maxX, x);
            }
        }

        float footCenterX = (minX + maxX) * 0.5f;
        float pivotX = Mathf.Clamp01(footCenterX / frameWidth);
        float pivotY = Mathf.Clamp01(footY / (float)frameHeight);
        return new Vector2(pivotX, pivotY);
    }

    private static int FindStableFootY(Texture2D texture, int bottomOpaqueY)
    {
        int minimumFootWidth = Mathf.Max(10, Mathf.RoundToInt(texture.width * 0.055f));
        int searchTopY = Mathf.Min(texture.height - 1, bottomOpaqueY + Mathf.RoundToInt(texture.height * 0.36f));
        for (int y = bottomOpaqueY; y <= searchTopY; y++)
        {
            int opaquePixels = 0;
            for (int x = 0; x < texture.width; x++)
            {
                if (texture.GetPixel(x, y).a > 16)
                {
                    opaquePixels++;
                }
            }

            if (opaquePixels >= minimumFootWidth)
            {
                return y;
            }
        }

        return bottomOpaqueY;
    }

    private static Sprite[] LoadFrameSprites(string[] framePaths)
    {
        return framePaths
            .Select(AssetDatabase.LoadAssetAtPath<Sprite>)
            .Where(sprite => sprite != null)
            .ToArray();
    }

    private static AnimationClip CreateSpriteAnimation(MageAnimationSpec spec, Sprite[] sprites)
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(spec.ClipPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, spec.ClipPath);
        }

        clip.ClearCurves();
        clip.frameRate = spec.FrameRate;
        clip.wrapMode = spec.Loop ? WrapMode.Loop : WrapMode.Once;

        EditorCurveBinding binding = new EditorCurveBinding
        {
            type = typeof(SpriteRenderer),
            path = "",
            propertyName = "m_Sprite"
        };

        List<ObjectReferenceKeyframe> frames = new List<ObjectReferenceKeyframe>();
        if (spec.InitialHoldSeconds > 0f && sprites.Length > 0)
        {
            frames.Add(new ObjectReferenceKeyframe
            {
                time = 0f,
                value = sprites[0]
            });
            frames.Add(new ObjectReferenceKeyframe
            {
                time = spec.InitialHoldSeconds,
                value = sprites[0]
            });
        }

        float animationStartTime = spec.InitialHoldSeconds;
        for (int i = 0; i < sprites.Length; i++)
        {
            frames.Add(new ObjectReferenceKeyframe
            {
                time = animationStartTime + i / spec.FrameRate,
                value = sprites[i]
            });
        }

        AnimationUtility.SetObjectReferenceCurve(clip, binding, frames.ToArray());
        SetClipLooping(clip, spec.Loop);

        if (!string.IsNullOrEmpty(spec.EventFunction))
        {
            AnimationUtility.SetAnimationEvents(clip, new[]
            {
                new AnimationEvent
                {
                    time = 10f / spec.FrameRate,
                    functionName = spec.EventFunction
                }
            });
        }
        else
        {
            AnimationUtility.SetAnimationEvents(clip, new AnimationEvent[0]);
        }

        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static void SetClipLooping(AnimationClip clip, bool loop)
    {
        SerializedObject serializedClip = new SerializedObject(clip);
        SerializedProperty settings = serializedClip.FindProperty("m_AnimationClipSettings");
        if (settings != null)
        {
            settings.FindPropertyRelative("m_LoopTime").boolValue = loop;
            serializedClip.ApplyModifiedProperties();
        }
    }

    private static AnimatorController CreateAnimatorController(Dictionary<string, AnimationClip> clips)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
        {
            AssetDatabase.DeleteAsset(ControllerPath);
        }

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("Run", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Airborne", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        AnimatorState idleState = stateMachine.AddState("Idle");
        idleState.motion = clips["Idle"];
        stateMachine.defaultState = idleState;

        AnimatorState runState = stateMachine.AddState("Run");
        runState.motion = clips["Run"];

        AnimatorState jumpState = stateMachine.AddState("Jump");
        jumpState.motion = clips["Jump"];

        AnimatorState attackState = stateMachine.AddState("Attack");
        attackState.motion = clips["Attack"];

        AddConditionTransition(idleState, runState, AnimatorConditionMode.If, "Run", false);
        AddConditionTransition(runState, idleState, AnimatorConditionMode.IfNot, "Run", false);
        AddConditionTransition(idleState, jumpState, AnimatorConditionMode.If, "Airborne", false);
        AddConditionTransition(runState, jumpState, AnimatorConditionMode.If, "Airborne", false);
        AddConditionTransition(jumpState, idleState, AnimatorConditionMode.IfNot, "Airborne", false);

        AnimatorStateTransition toAttack = stateMachine.AddAnyStateTransition(attackState);
        toAttack.hasExitTime = false;
        toAttack.duration = 0f;
        toAttack.canTransitionToSelf = false;
        toAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");

        AnimatorStateTransition attackToIdle = attackState.AddTransition(idleState);
        attackToIdle.hasExitTime = true;
        attackToIdle.exitTime = 1f;
        attackToIdle.duration = 0f;

        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void AddConditionTransition(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, string parameter, bool hasExitTime)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = hasExitTime;
        transition.duration = 0f;
        transition.AddCondition(mode, 0f, parameter);
    }

    private static void CreateOrUpdatePrefab(Dictionary<string, Sprite[]> spritesByState)
    {
        bool loadedFromPrefab = File.Exists(PrefabPath);
        GameObject instance = loadedFromPrefab ? PrefabUtility.LoadPrefabContents(PrefabPath) : new GameObject("Mage_Player");

        SpriteRenderer renderer = GetOrAdd<SpriteRenderer>(instance);
        renderer.sprite = spritesByState["Idle"][0];
        renderer.sortingOrder = 40;
        instance.transform.localScale = Vector3.one * 0.58f;

        RemoveIfPresent<Animator>(instance);

        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(instance);
        MagePlayerController playerController = GetOrAdd<MagePlayerController>(instance);
        SerializedObject serializedPlayerController = new SerializedObject(playerController);
        AssignSpriteArray(serializedPlayerController.FindProperty("idleFrames"), spritesByState["Idle"]);
        AssignSpriteArray(serializedPlayerController.FindProperty("runFrames"), spritesByState["Run"]);
        AssignSpriteArray(serializedPlayerController.FindProperty("jumpFrames"), spritesByState["Jump"]);
        AssignSpriteArray(serializedPlayerController.FindProperty("attackFrames"), spritesByState["Attack"]);
        AssignSpriteArray(serializedPlayerController.FindProperty("deathFrames"), spritesByState["Death"]);
        serializedPlayerController.FindProperty("idleFrameRate").floatValue = 4f;
        serializedPlayerController.FindProperty("idleHoldSeconds").floatValue = 1.25f;
        serializedPlayerController.FindProperty("runFrameRate").floatValue = DefaultFrameRate;
        serializedPlayerController.FindProperty("jumpFrameRate").floatValue = DefaultFrameRate;
        serializedPlayerController.FindProperty("attackFrameRate").floatValue = DefaultFrameRate;
        serializedPlayerController.FindProperty("deathFrameRate").floatValue = DefaultFrameRate;
        serializedPlayerController.FindProperty("projectileFrameIndex").intValue = 9;
        serializedPlayerController.FindProperty("moveSpeed").floatValue = 2.6f;
        serializedPlayerController.FindProperty("airMoveSpeedMultiplier").floatValue = 1f;
        serializedPlayerController.FindProperty("jumpHeight").floatValue = 0.9f;
        serializedPlayerController.FindProperty("jumpDuration").floatValue = 1.15f;
        serializedPlayerController.FindProperty("landingFrameCount").intValue = 4;
        serializedPlayerController.FindProperty("maxHealth").intValue = 350;
        serializedPlayerController.FindProperty("maxMana").intValue = 150;
        serializedPlayerController.FindProperty("attackManaCost").intValue = 15;
        serializedPlayerController.FindProperty("deathGroundOffset").floatValue = -0.28f;
        serializedPlayerController.ApplyModifiedPropertiesWithoutUndo();
        GetOrAdd<MageAttackEvents>(instance);

        Transform firePoint = instance.transform.Find("FirePoint");
        if (firePoint == null)
        {
            firePoint = new GameObject("FirePoint").transform;
            firePoint.SetParent(instance.transform);
        }
        firePoint.localPosition = new Vector3(1.15f, 0.85f, 0f);

        PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
        FinishPrefabContents(instance, loadedFromPrefab);
    }

    private static void AssignSpriteArray(SerializedProperty property, Sprite[] sprites)
    {
        property.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
        {
            property.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        }
    }

    private static GameObject CreateOrUpdateProjectilePrefab()
    {
        bool loadedFromPrefab = File.Exists(ProjectilePrefabPath);
        GameObject instance = loadedFromPrefab ? PrefabUtility.LoadPrefabContents(ProjectilePrefabPath) : new GameObject("Magic_Projectile");
        instance.transform.localScale = Vector3.one * 0.35f;

        SpriteRenderer renderer = GetOrAdd<SpriteRenderer>(instance);
        renderer.sprite = CreateOrUpdateProjectileSprite();
        renderer.color = Color.white;
        renderer.sortingOrder = 45;

        Rigidbody2D body = GetOrAdd<Rigidbody2D>(instance);
        body.gravityScale = 0f;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        RemoveIfPresent<CircleCollider2D>(instance);
        BoxCollider2D collider = GetOrAdd<BoxCollider2D>(instance);
        collider.isTrigger = true;
        collider.offset = new Vector2(0.25f, 0f);
        collider.size = new Vector2(2f, 0.9f);

        MagicProjectile projectile = GetOrAdd<MagicProjectile>(instance);
        SerializedObject serializedProjectile = new SerializedObject(projectile);
        serializedProjectile.FindProperty("damageMask").FindPropertyRelative("m_Bits").intValue = -1;
        serializedProjectile.FindProperty("hitboxSize").vector2Value = new Vector2(0.9f, 0.45f);
        serializedProjectile.FindProperty("hitboxOffset").vector2Value = new Vector2(0.2f, 0f);
        serializedProjectile.ApplyModifiedPropertiesWithoutUndo();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, ProjectilePrefabPath);
        FinishPrefabContents(instance, loadedFromPrefab);
        return saved;
    }

    private static Sprite CreateOrUpdateProjectileSprite()
    {
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(ProjectileSpritePath);
        if (importer == null)
        {
            Debug.LogError($"Missing projectile VFX sprite: {ProjectileSpritePath}");
            return null;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.alphaIsTransparency = true;
        importer.spritePixelsPerUnit = 700f;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(ProjectileSpritePath);
    }

    private static void AssignProjectilePrefab(GameObject projectilePrefab)
    {
        GameObject prefab = PrefabUtility.LoadPrefabContents(PrefabPath);
        MageAttackEvents events = prefab.GetComponent<MageAttackEvents>();
        Transform firePoint = prefab.transform.Find("FirePoint");

        SerializedObject serializedEvents = new SerializedObject(events);
        serializedEvents.FindProperty("projectilePrefab").objectReferenceValue = projectilePrefab;
        serializedEvents.FindProperty("firePoint").objectReferenceValue = firePoint;
        serializedEvents.FindProperty("hitboxSize").vector2Value = new Vector2(1.8f, 1.3f);
        serializedEvents.FindProperty("damageMask").FindPropertyRelative("m_Bits").intValue = -1;
        serializedEvents.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(prefab, PrefabPath);
        PrefabUtility.UnloadPrefabContents(prefab);
    }

    private static GameObject CreateOrUpdateCrystalBugPrefab()
    {
        if (!Directory.Exists(CrystalBugWalkFolderPath))
        {
            Debug.LogWarning($"Missing CrystalBug walk frame folder: {CrystalBugWalkFolderPath}");
            return null;
        }

        Sprite[] walkFrames = LoadCrystalBugStateSprites(CrystalBugWalkFolderPath);
        Sprite[] attackFrames = LoadCrystalBugStateSprites(CrystalBugAttackFolderPath);
        Sprite[] deathFrames = LoadCrystalBugStateSprites(CrystalBugDeathFolderPath);
        if (walkFrames.Length == 0)
        {
            Debug.LogWarning($"No CrystalBug walk sprites found in {CrystalBugWalkFolderPath}");
            return null;
        }

        bool loadedFromPrefab = File.Exists(CrystalBugPrefabPath);
        GameObject instance = loadedFromPrefab ? PrefabUtility.LoadPrefabContents(CrystalBugPrefabPath) : new GameObject("CrystalBug_Enemy");

        SpriteRenderer renderer = GetOrAdd<SpriteRenderer>(instance);
        renderer.sprite = walkFrames[0];
        renderer.sortingOrder = 38;
        instance.transform.localScale = Vector3.one * 0.5f;

        BoxCollider2D collider = GetOrAdd<BoxCollider2D>(instance);
        collider.isTrigger = false;
        collider.size = new Vector2(1.25f, 0.8f);
        collider.offset = new Vector2(0f, 0.42f);

        Rigidbody2D body = GetOrAdd<Rigidbody2D>(instance);
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;

        Transform healthBarRoot = CreateOrUpdateEnemyHealthBar(instance.transform);
        Transform healthBarFill = healthBarRoot != null ? healthBarRoot.Find("MonsterHPBar") : null;

        CrystalBugController controller = GetOrAdd<CrystalBugController>(instance);
        SerializedObject serializedController = new SerializedObject(controller);
        AssignSpriteArray(serializedController.FindProperty("walkFrames"), walkFrames);
        AssignSpriteArray(serializedController.FindProperty("attackFrames"), attackFrames.Length > 0 ? attackFrames : walkFrames);
        serializedController.FindProperty("walkFrameRate").floatValue = 10f;
        serializedController.FindProperty("attackFrameRate").floatValue = 12f;
        serializedController.FindProperty("moveSpeed").floatValue = 0.7f;
        serializedController.FindProperty("stopX").floatValue = 5.8f;
        serializedController.FindProperty("attackDistance").floatValue = 1.35f;
        serializedController.FindProperty("chaseResumeDistance").floatValue = 1.6f;
        serializedController.FindProperty("attackVerticalRange").floatValue = 0.58f;
        serializedController.FindProperty("attackDamage").intValue = 25;
        serializedController.FindProperty("attackDamageFrameIndex").intValue = 8;
        serializedController.FindProperty("player").objectReferenceValue = null;
        serializedController.FindProperty("flipSpriteToFaceLeft").boolValue = false;
        serializedController.ApplyModifiedPropertiesWithoutUndo();

        SimpleEnemyHealth health = GetOrAdd<SimpleEnemyHealth>(instance);
        SerializedObject serializedHealth = new SerializedObject(health);
        serializedHealth.FindProperty("health").intValue = 3;
        AssignSpriteArray(serializedHealth.FindProperty("deathFrames"), deathFrames);
        serializedHealth.FindProperty("deathFrameRate").floatValue = 12f;
        serializedHealth.FindProperty("destroyDelayAfterDeath").floatValue = 0.15f;
        serializedHealth.FindProperty("healthBarRoot").objectReferenceValue = healthBarRoot;
        serializedHealth.FindProperty("healthBarFill").objectReferenceValue = healthBarFill;
        serializedHealth.FindProperty("healthBarFillFullWidth").floatValue = 2.68f;
        serializedHealth.FindProperty("healthBarFillCenterX").floatValue = 0f;
        serializedHealth.ApplyModifiedPropertiesWithoutUndo();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, CrystalBugPrefabPath);
        FinishPrefabContents(instance, loadedFromPrefab);
        return saved;
    }

    private static Transform CreateOrUpdateEnemyHealthBar(Transform parent)
    {
        Transform existing = parent.Find("EnemyHealthBar");
        if (existing != null)
        {
            Object.DestroyImmediate(existing.gameObject);
        }

        Sprite frameSprite = ConfigureUiSprite(UiMonsterHpFramePath);
        Sprite barSprite = ConfigureUiSprite(UiMonsterHpBarPath);
        if (frameSprite == null || barSprite == null)
        {
            Debug.LogWarning("Missing monster HP UI sprites.");
            return null;
        }

        GameObject root = new GameObject("EnemyHealthBar");
        root.transform.SetParent(parent);
        root.transform.localPosition = new Vector3(0f, 2.8f, 0f);
        root.transform.localRotation = Quaternion.identity;
        root.transform.localScale = Vector3.one * 1.6f;

        CreateSpriteRendererObject("MonsterHPFrame", frameSprite, root.transform, Vector2.zero, new Vector2(2.15f, 0.38f), 70);
        CreateSpriteRendererObject("MonsterHPBar", barSprite, root.transform, Vector2.zero, new Vector2(2.68f, 0.36f), 71);

        return root.transform;
    }

    private static Sprite[] LoadCrystalBugStateSprites(string folderPath)
    {
        if (!Directory.Exists(folderPath))
        {
            Debug.LogWarning($"Missing CrystalBug state folder: {folderPath}");
            return new Sprite[0];
        }

        string[] framePaths = GetFramePaths(folderPath).Take(16).ToArray();
        if (framePaths.Length == 0)
        {
            return new Sprite[0];
        }

        ConfigureFrameImporters(framePaths);
        return LoadFrameSprites(framePaths);
    }

    private static void CreateOrUpdateDemoScene(GameObject crystalBugPrefab)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Camera camera = new GameObject("Main Camera").AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.orthographic = true;
        camera.orthographicSize = 4.72f;
        camera.transform.position = new Vector3(0f, 0f, -10f);
        camera.backgroundColor = new Color(0.04f, 0.04f, 0.06f, 1f);

        GameObject sceneRoot = new GameObject("Scene_Art");
        foreach (SceneLayerSpec spec in SceneLayerSpecs)
        {
            CreateSceneLayer(sceneRoot.transform, spec);
        }
        CreateGameUi();

        GameObject playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
        player.transform.position = new Vector3(-4.45f, -3.68f, 0f);

        if (crystalBugPrefab != null)
        {
            GameObject crystalBug = (GameObject)PrefabUtility.InstantiatePrefab(crystalBugPrefab);
            crystalBug.transform.position = new Vector3(8.9f, -3.68f, 0f);

            CrystalBugController controller = crystalBug.GetComponent<CrystalBugController>();
            if (controller != null)
            {
                SerializedObject serializedController = new SerializedObject(controller);
                serializedController.FindProperty("player").objectReferenceValue = player.transform;
                serializedController.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        SceneParallaxController parallax = sceneRoot.AddComponent<SceneParallaxController>();
        SerializedObject serializedParallax = new SerializedObject(parallax);
        serializedParallax.FindProperty("player").objectReferenceValue = player.transform;
        serializedParallax.FindProperty("midground").objectReferenceValue = sceneRoot.transform.Find("Midground");
        serializedParallax.FindProperty("props").objectReferenceValue = sceneRoot.transform.Find("Props");
        serializedParallax.FindProperty("midgroundFactor").floatValue = -0.035f;
        serializedParallax.FindProperty("propsFactor").floatValue = -0.018f;
        serializedParallax.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, ScenePath);
    }

    private static void CreateGameUi()
    {
        GameObject canvasObject = new GameObject("Game_UI");
        canvasObject.transform.position = new Vector3(-8.1f, 4.35f, 0f);

        GameObject hudObject = new GameObject("Player_Status_HUD");
        hudObject.transform.SetParent(canvasObject.transform);
        hudObject.transform.localPosition = Vector3.zero;

        CreateUiSprite("MagePortrait", MagePortraitSpritePath, hudObject.transform, new Vector2(0.38f, -0.43f), new Vector2(0.62f, 0.62f), 105);
        CreateUiSprite("AvatarFrame", UiAvatarFramePath, hudObject.transform, new Vector2(0.44f, -0.43f), new Vector2(0.82f, 0.82f), 104);

        CreateUiSprite("HPStatusBar", UiStatusBarPath, hudObject.transform, new Vector2(1.93f, -0.26f), new Vector2(2.55f, 0.255f), 100);
        CreateUiSprite("HPBar", UiHpBarPath, hudObject.transform, new Vector2(1.93f, -0.26f), new Vector2(2.38f, 0.105f), 101);
        CreateUiText("HPText", "350/350", hudObject.transform, new Vector2(1.92f, -0.255f), 103);

        CreateUiSprite("MPStatusBar", UiStatusBarPath, hudObject.transform, new Vector2(1.93f, -0.55f), new Vector2(2.55f, 0.255f), 100);
        CreateUiSprite("MPBar", UiMpBarPath, hudObject.transform, new Vector2(1.93f, -0.55f), new Vector2(2.38f, 0.1f), 101);
        CreateUiText("MPText", "150/150", hudObject.transform, new Vector2(1.92f, -0.545f), 103);

        CreateSkillIcon("Skill_Ice_Disabled", SkillIcePath, hudObject.transform, new Vector2(0.78f, -1.02f));
        CreateSkillIcon("Skill_Fire_Disabled", SkillFirePath, hudObject.transform, new Vector2(1.24f, -1.02f));
        CreateSkillIcon("Skill_Lightning_Disabled", SkillLightningPath, hudObject.transform, new Vector2(1.7f, -1.02f));
    }

    private static void CreateSkillIcon(string name, string sourcePath, Transform parent, Vector2 localPosition)
    {
        Sprite sprite = CreateOrUpdateDisabledSkillSprite(sourcePath);
        if (sprite == null)
        {
            Debug.LogWarning($"Missing skill icon sprite: {sourcePath}");
            return;
        }

        CreateSpriteRendererObject(name, sprite, parent, localPosition, new Vector2(0.34f, 0.34f), 106);
    }

    private static Sprite CreateOrUpdateDisabledSkillSprite(string sourcePath)
    {
        Texture2D sourceTexture = LoadReadableTexture(sourcePath);
        if (sourceTexture == null)
        {
            return null;
        }

        Directory.CreateDirectory(DisabledSkillIconFolder);
        Texture2D disabledTexture = new Texture2D(sourceTexture.width, sourceTexture.height, TextureFormat.RGBA32, false);
        Color32[] pixels = sourceTexture.GetPixels32();
        for (int i = 0; i < pixels.Length; i++)
        {
            Color32 pixel = pixels[i];
            byte luminance = (byte)Mathf.Clamp(Mathf.RoundToInt((pixel.r * 0.299f + pixel.g * 0.587f + pixel.b * 0.114f) * 0.45f), 0, 255);
            pixels[i] = new Color32(luminance, luminance, luminance, (byte)Mathf.RoundToInt(pixel.a * 0.72f));
        }

        disabledTexture.SetPixels32(pixels);
        disabledTexture.Apply();

        string destinationPath = DisabledSkillIconFolder + "/" + Path.GetFileNameWithoutExtension(sourcePath) + "_disabled.png";
        File.WriteAllBytes(destinationPath, disabledTexture.EncodeToPNG());
        Object.DestroyImmediate(sourceTexture);
        Object.DestroyImmediate(disabledTexture);

        AssetDatabase.ImportAsset(destinationPath, ImportAssetOptions.ForceUpdate);
        return ConfigureUiSprite(destinationPath);
    }

    private static Sprite CreateOrUpdateMagePortraitSprite()
    {
        string sourcePath = AnimationSpecs[0].FrameFolderPath + "/pixgame_mage_idle_sheet_1.png";
        Texture2D sourceTexture = LoadReadableTexture(sourcePath);
        if (sourceTexture == null)
        {
            return null;
        }

        int cropX = 54;
        int cropY = 98;
        int cropSize = 168;
        Texture2D portraitTexture = new Texture2D(cropSize, cropSize, TextureFormat.RGBA32, false);
        portraitTexture.SetPixels(sourceTexture.GetPixels(cropX, cropY, cropSize, cropSize));
        portraitTexture.Apply();

        File.WriteAllBytes(MagePortraitSpritePath, portraitTexture.EncodeToPNG());
        Object.DestroyImmediate(sourceTexture);
        Object.DestroyImmediate(portraitTexture);

        AssetDatabase.ImportAsset(MagePortraitSpritePath, ImportAssetOptions.ForceUpdate);
        return ConfigureUiSprite(MagePortraitSpritePath);
    }

    private static void CreateUiSprite(string name, string assetPath, Transform parent, Vector2 localPosition, Vector2 targetWorldSize, int sortingOrder)
    {
        Sprite sprite = assetPath == MagePortraitSpritePath
            ? CreateOrUpdateMagePortraitSprite()
            : ConfigureUiSprite(assetPath);
        if (sprite == null)
        {
            Debug.LogWarning($"Missing UI sprite: {assetPath}");
            return;
        }

        CreateSpriteRendererObject(name, sprite, parent, localPosition, targetWorldSize, sortingOrder);
    }

    private static void CreateSpriteRendererObject(string name, Sprite sprite, Transform parent, Vector2 localPosition, Vector2 targetWorldSize, int sortingOrder)
    {
        GameObject spriteObject = new GameObject(name);
        spriteObject.transform.SetParent(parent);
        spriteObject.transform.localPosition = new Vector3(localPosition.x, localPosition.y, 0f);

        SpriteRenderer renderer = spriteObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = sortingOrder;

        Vector2 spriteSize = sprite.bounds.size;
        spriteObject.transform.localScale = new Vector3(
            targetWorldSize.x / spriteSize.x,
            targetWorldSize.y / spriteSize.y,
            1f);
    }

    private static void CreateUiText(string name, string text, Transform parent, Vector2 localPosition, int sortingOrder)
    {
        GameObject textRoot = new GameObject(name);
        textRoot.transform.SetParent(parent);
        textRoot.transform.localPosition = new Vector3(localPosition.x, localPosition.y, 0f);

        CreateUiTextLayer(name + "_Shadow", text, textRoot.transform, new Vector2(0.018f, -0.018f), new Color(0.02f, 0.02f, 0.03f, 0.95f), sortingOrder);
        CreateUiTextLayer(name + "_OutlineLeft", text, textRoot.transform, new Vector2(-0.012f, 0f), new Color(0.02f, 0.02f, 0.03f, 1f), sortingOrder);
        CreateUiTextLayer(name + "_OutlineRight", text, textRoot.transform, new Vector2(0.012f, 0f), new Color(0.02f, 0.02f, 0.03f, 1f), sortingOrder);
        CreateUiTextLayer(name + "_Face", text, textRoot.transform, Vector2.zero, new Color(1f, 0.98f, 0.86f, 1f), sortingOrder + 1);
    }

    private static void CreateUiTextLayer(string name, string text, Transform parent, Vector2 localPosition, Color color, int sortingOrder)
    {
        GameObject textObject = new GameObject(name);
        textObject.transform.SetParent(parent);
        textObject.transform.localPosition = new Vector3(localPosition.x, localPosition.y, 0f);

        TextMesh textMesh = textObject.AddComponent<TextMesh>();
        textMesh.text = text;
        textMesh.anchor = TextAnchor.MiddleCenter;
        textMesh.alignment = TextAlignment.Center;
        textMesh.fontSize = 72;
        textMesh.characterSize = 0.02f;
        textMesh.color = color;

        MeshRenderer renderer = textObject.GetComponent<MeshRenderer>();
        renderer.sortingOrder = sortingOrder;
    }

    private static void CreateSceneLayer(Transform parent, SceneLayerSpec spec)
    {
        Sprite sprite = ConfigureSceneSprite(spec.AssetPath);
        if (sprite == null)
        {
            Debug.LogWarning($"Missing scene layer sprite: {spec.AssetPath}");
            return;
        }

        GameObject layer = new GameObject(spec.Name);
        layer.transform.SetParent(parent);
        layer.transform.position = spec.Position;
        layer.transform.localScale = new Vector3(SceneLayerHorizontalScale, 1f, 1f);

        SpriteRenderer renderer = layer.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = spec.SortingOrder;
    }

    private static Sprite ConfigureSceneSprite(string assetPath)
    {
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
        if (importer == null)
        {
            return null;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = ScenePixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.alphaIsTransparency = true;

        TextureImporterSettings textureSettings = new TextureImporterSettings();
        importer.ReadTextureSettings(textureSettings);
        textureSettings.spriteMeshType = SpriteMeshType.FullRect;
        textureSettings.spriteExtrude = 2;
        importer.SetTextureSettings(textureSettings);
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static Sprite ConfigureUiSprite(string assetPath)
    {
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
        if (importer == null)
        {
            return null;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100f;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.alphaIsTransparency = true;

        TextureImporterSettings textureSettings = new TextureImporterSettings();
        importer.ReadTextureSettings(textureSettings);
        textureSettings.spriteMeshType = SpriteMeshType.FullRect;
        textureSettings.spriteExtrude = 2;
        importer.SetTextureSettings(textureSettings);
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static T GetOrAdd<T>(GameObject target) where T : Component
    {
        T component = target.GetComponent<T>();
        return component != null ? component : target.AddComponent<T>();
    }

    private static void RemoveIfPresent<T>(GameObject target) where T : Component
    {
        T component = target.GetComponent<T>();
        if (component != null)
        {
            Object.DestroyImmediate(component, true);
        }
    }

    private static void FinishPrefabContents(GameObject instance, bool loadedFromPrefab)
    {
        if (loadedFromPrefab)
        {
            PrefabUtility.UnloadPrefabContents(instance);
        }
        else
        {
            Object.DestroyImmediate(instance);
        }
    }

    private readonly struct MageAnimationSpec
    {
        public readonly string StateName;
        public readonly string FrameFolderPath;
        public readonly string ClipPath;
        public readonly float FrameRate;
        public readonly bool Loop;
        public readonly string EventFunction;
        public readonly int FrameCount;
        public readonly float InitialHoldSeconds;

        public MageAnimationSpec(
            string stateName,
            string frameFolderPath,
            string clipPath,
            float frameRate,
            bool loop,
            string eventFunction,
            int frameCount,
            float initialHoldSeconds)
        {
            StateName = stateName;
            FrameFolderPath = frameFolderPath;
            ClipPath = clipPath;
            FrameRate = frameRate;
            Loop = loop;
            EventFunction = eventFunction;
            FrameCount = frameCount;
            InitialHoldSeconds = initialHoldSeconds;
        }
    }

    private readonly struct SceneLayerSpec
    {
        public readonly string Name;
        public readonly string AssetPath;
        public readonly int SortingOrder;
        public readonly Vector3 Position;

        public SceneLayerSpec(string name, string assetPath, int sortingOrder, Vector3 position)
        {
            Name = name;
            AssetPath = assetPath;
            SortingOrder = sortingOrder;
            Position = position;
        }
    }
}
