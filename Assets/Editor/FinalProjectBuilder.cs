using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// Editor tool: Tools > Final Project > Build Everything.
// Sets up tags / layers, imports the generated art, creates the animations, prefabs, difficulty assets,
// and builds the MainMenu and Game scenes. Running it again rebuilds everything the same way.
public static class FinalProjectBuilder
{
    // ---------- Paths ----------
    private const string ArtFolder = "Assets/Art/Generated";
    private const string AudioFolder = "Assets/Audio";
    private const string AnimFolder = "Assets/Animations";
    private const string PrefabFolder = "Assets/Prefabs";
    private const string DifficultyFolder = "Assets/Settings/Difficulty";
    private const string MaterialFolder = "Assets/Art/Materials";
    private const string SceneFolder = "Assets/Scenes";
    private const string AxelFolder = "Assets/ThirdParty/Axel - Pixel Character/PNG";
    private const string OutlineMaterialPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Outline.mat";

    private const int PixelsPerUnit = 16;
    private const int GroundLayerIndex = 6;
    private const float CameraY = 3f;
    private const float CameraSize = 5.5f;
    private const float MaxLevelLength = 1000f;
    private const float WallDistance = 10f;       // the wall waits just outside the left edge of the screen
    private const float HealthBarScale = 0.02f;  // bigger health bars above the characters

    private static UnityEngine.Rendering.VolumeProfile postProfile;

    // Sorting orders (back to front)
    private const int SortSky = -100, SortMountains = -90, SortClouds = -85, SortHills = -80, SortGround = 0;
    private const int SortObstacle = 1, SortGate = 3, SortCoin = 5, SortWall = 10, SortParticles = 30, SortText = 50;

    private static readonly Color PanelColor = new Color(0.08f, 0.06f, 0.15f, 0.85f);
    private static readonly Color Gold = new Color(1f, 0.82f, 0.2f);

    [MenuItem("Tools/Final Project/Build Everything")]
    public static void BuildEverything()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Final Project", "Stop Play mode first, then run Build Everything again.", "OK");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        SetupTagsAndLayers();
        ImportArt();
        ImportAudio();
        Material particleMaterial = CreateParticleMaterial();
        CreateAnimations();
        CreatePrefabs(particleMaterial);
        CreateDifficultyAssets();
        postProfile = CreatePostProcessProfile();
        AssetDatabase.SaveAssets();

        BuildMainMenuScene();
        BuildGameScene(particleMaterial);
        SetBuildScenes();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.OpenScene($"{SceneFolder}/{SceneNames.MainMenu}.unity");
        Debug.Log("Final Project: build finished. Press Play in the MainMenu scene.");
    }

    // =====================================================================
    // Organize project (structure taught in class) and packaged build
    // =====================================================================
    [MenuItem("Tools/Final Project/Organize Project")]
    public static void OrganizeProject()
    {
        // Asset Store packs go next to the other third-party art (AssetDatabase.MoveAsset keeps the references)
        MoveFolder("Assets/Martial Hero", "Assets/ThirdParty/Martial Hero");
        MoveFolder("Assets/Bringer Of Death", "Assets/ThirdParty/Bringer Of Death");
        MoveFolder("Assets/Bandits - Pixel Art", "Assets/ThirdParty/Bandits - Pixel Art");
        MoveFolder("Assets/Hero Knight - Pixel Art", "Assets/ThirdParty/Hero Knight - Pixel Art");

        // demo scenes of the packs and the old Strong enemy are not used by the game
        string[] unused =
        {
            "Assets/ThirdParty/Martial Hero/Demo",
            "Assets/ThirdParty/Bringer Of Death/Demo.unity",
            "Assets/ThirdParty/Bandits - Pixel Art/Demo",
            "Assets/ThirdParty/Bandits - Pixel Art/Environment",
            "Assets/ThirdParty/Hero Knight - Pixel Art/Demo",
            "Assets/ThirdParty/Hero Knight - Pixel Art/Environment",
            "Assets/ThirdParty/Hero Knight - Pixel Art/ColorSwap",
            $"{PrefabFolder}/Enemy_Strong.prefab"
        };
        foreach (string path in unused)
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null || AssetDatabase.IsValidFolder(path))
                AssetDatabase.DeleteAsset(path);
        }

        PlayerSettings.companyName = "University of Haifa";
        PlayerSettings.productName = "Coin Brawler";
        AssetDatabase.SaveAssets();
        Debug.Log("Final Project: project organized.");
    }

    // An unsaved scene with every enemy side by side (and the player), to compare their sizes and weapon reach.
    [MenuItem("Tools/Final Project/Preview Enemies")]
    public static void PreviewEnemies()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Camera camera = Camera.main;
        camera.orthographic = true;
        camera.orthographicSize = 3.2f;
        camera.transform.position = new Vector3(0f, 2.2f, -10f);
        camera.backgroundColor = new Color(0.35f, 0.55f, 0.85f);
        camera.clearFlags = CameraClearFlags.SolidColor;

        string[] names = { "Player", "Enemy_Weak", "Enemy_Normal", "Enemy_LightBandit", "Enemy_HeavyBandit", "Enemy_Hero", "Enemy_Knight", "Enemy_Boss" };
        for (int i = 0; i < names.Length; i++)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{names[i]}.prefab");
            if (prefab == null)
                continue;

            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.position = new Vector3(-8.4f + i * 2.4f, 0f, 0f);
            if (i > 0)
                UtilityFunctions.FaceDirection(go.transform, -1f);
        }

        GameObject ground = CreateSprite("Ground", null, LoadSprite("Ground"), -1);
        ground.transform.position = new Vector3(0f, -0.5f, 0f);
        ground.transform.localScale = new Vector3(40f, 1f, 1f);
    }

    private static void MoveFolder(string from, string to)
    {
        if (!AssetDatabase.IsValidFolder(from) || AssetDatabase.IsValidFolder(to))
            return;

        string error = AssetDatabase.MoveAsset(from, to);
        if (!string.IsNullOrEmpty(error))
            Debug.LogError($"Final Project: could not move {from}: {error}");
    }

    [MenuItem("Tools/Final Project/Build Windows Game")]
    public static void BuildWindowsGame()
    {
        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { $"{SceneFolder}/{SceneNames.MainMenu}.unity", $"{SceneFolder}/{SceneNames.Game}.unity" },
            locationPathName = "Builds/Windows/CoinBrawler.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        UnityEditor.Build.Reporting.BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log($"Final Project: Windows build {report.summary.result} ({report.summary.totalErrors} errors) - Builds/Windows/CoinBrawler.exe");
    }

    // =====================================================================
    // Tags and layers
    // =====================================================================
    private static void SetupTagsAndLayers()
    {
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tags = tagManager.FindProperty("tags");

        foreach (string tag in new[] { Tags.Coin, Tags.ChasingWall })
        {
            bool exists = false;
            for (int i = 0; i < tags.arraySize; i++)
                exists |= tags.GetArrayElementAtIndex(i).stringValue == tag;

            if (!exists)
            {
                tags.arraySize++;
                tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
            }
        }

        SerializedProperty layers = tagManager.FindProperty("layers");
        layers.GetArrayElementAtIndex(GroundLayerIndex).stringValue = Layers.Ground;
        tagManager.ApplyModifiedPropertiesWithoutUndo();
    }

    // =====================================================================
    // Art / audio import
    // =====================================================================
    private static void ImportArt()
    {
        string[] bottomPivot = { "Crate", "SpikeBar", "SpikeStick", "GatePillar", "GateBars", "Mountains", "Hills", "SpikeWall" };

        foreach (string path in Directory.GetFiles(ArtFolder, "*.png"))
        {
            string assetPath = path.Replace('\\', '/');
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            if (importer == null)
                continue;

            string fileName = Path.GetFileNameWithoutExtension(assetPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = fileName == "Particle" || fileName == "RedEdges" ? FilterMode.Bilinear : FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;   // needed for the Tiled draw mode
            settings.spriteAlignment = (int)(System.Array.IndexOf(bottomPivot, fileName) >= 0
                ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
    }

    private static void ImportAudio()
    {
        foreach (string path in Directory.GetFiles(AudioFolder, "Music_*.wav"))
        {
            AudioImporter importer = (AudioImporter)AssetImporter.GetAtPath(path.Replace('\\', '/'));
            if (importer == null)
                continue;

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            importer.defaultSampleSettings = settings;
            importer.loadInBackground = true;
            importer.SaveAndReimport();
        }
    }

    private static Sprite LoadSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtFolder}/{name}.png");
    private static AudioClip LoadClip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/{name}.wav");
    private static Sprite LoadAxel(string folder, string file) => AssetDatabase.LoadAssetAtPath<Sprite>($"{AxelFolder}/{folder}/{file}.png.png");

    private static Material CreateParticleMaterial()
    {
        EnsureFolder(MaterialFolder);
        string path = $"{MaterialFolder}/Particle.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }

        material.mainTexture = LoadSprite("Particle").texture;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static UnityEngine.Rendering.VolumeProfile CreatePostProcessProfile()
    {
        EnsureFolder(MaterialFolder);
        string path = $"{MaterialFolder}/GamePostProcess.asset";
        AssetDatabase.DeleteAsset(path);

        var profile = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);

        ColorAdjustments color = profile.Add<ColorAdjustments>(true);
        color.contrast.Override(20f);
        color.saturation.Override(30f);
        color.postExposure.Override(0.05f);
        AssetDatabase.AddObjectToAsset(color, profile);

        Bloom bloom = profile.Add<Bloom>(true);
        bloom.intensity.Override(0.6f);
        bloom.threshold.Override(0.9f);
        AssetDatabase.AddObjectToAsset(bloom, profile);

        Vignette vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.25f);
        vignette.smoothness.Override(0.45f);
        AssetDatabase.AddObjectToAsset(vignette, profile);

        EditorUtility.SetDirty(profile);
        return profile;
    }

    // =====================================================================
    // Animations
    // =====================================================================
    private static void CreateAnimations()
    {
        CreateCoinAnimation();
        CreatePlayerAnimations();
        AddEnemyWalkState();
        AddFootstepEvents();
        AddPunchSoundEvents();
    }

    // Star Boy has no walk sprites: Enemy_Walk is a copy of its idle, so the
    // Asset Store characters can override Idle and Walk with different clips.
    private static void AddEnemyWalkState()
    {
        string folder = $"{AnimFolder}/Enemy";
        string walkPath = $"{folder}/Enemy_Walk.anim";
        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(walkPath) == null)
            AssetDatabase.CopyAsset($"{folder}/Enemy_Idle.anim", walkPath);

        string castPath = $"{folder}/Enemy_Cast.anim";
        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(castPath) == null)
            AssetDatabase.CopyAsset($"{folder}/Enemy_Idle.anim", castPath);

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>($"{folder}/Enemy.controller");
        GetOrAddState(controller, AnimationNames.WalkState, AssetDatabase.LoadAssetAtPath<AnimationClip>(walkPath), false);
        GetOrAddState(controller, AnimationNames.CastState, AssetDatabase.LoadAssetAtPath<AnimationClip>(castPath), false);
        controller.layers[0].stateMachine.defaultState = FindState(controller.layers[0].stateMachine, AnimationNames.IdleState);
    }

    private static void CreateCoinAnimation()
    {
        EnsureFolder($"{AnimFolder}/Coin");
        AnimationClip spin = GetOrCreateClip($"{AnimFolder}/Coin/Coin_Spin.anim");
        var frames = new List<Sprite>();
        for (int i = 0; i < 6; i++)
            frames.Add(LoadSprite($"Coin_{i}"));
        SetSpriteFrames(spin, frames, 10f);
        SetLoop(spin, true);

        AnimatorController controller = GetOrCreateController($"{AnimFolder}/Coin/Coin.controller");
        GetOrAddState(controller, AnimationNames.SpinState, spin, true);
    }

    // The Axel sprites have only Idle / Walk / Punch, so Jump, Duck, Hurt and Die are keyframed:
    // a sprite frame plus scale / rotation curves on the Visual transform.
    private static void CreatePlayerAnimations()
    {
        string folder = $"{AnimFolder}/Player";
        Sprite idle = LoadAxel("_idle", "Idle_1");
        Sprite jumpFrame = LoadAxel("_walk", "Walk_3");

        AnimationClip jump = GetOrCreateClip($"{folder}/Player_Jump.anim");
        SetSpriteFrames(jump, new List<Sprite> { jumpFrame }, 12f);
        jump.SetCurve("", typeof(Transform), "m_LocalScale.x", new AnimationCurve(new Keyframe(0f, 1.1f), new Keyframe(0.15f, 0.92f)));
        jump.SetCurve("", typeof(Transform), "m_LocalScale.y", new AnimationCurve(new Keyframe(0f, 0.85f), new Keyframe(0.15f, 1.08f)));

        AnimationClip duck = GetOrCreateClip($"{folder}/Player_Duck.anim");
        SetSpriteFrames(duck, new List<Sprite> { idle }, 12f);
        duck.SetCurve("", typeof(Transform), "m_LocalScale.x", AnimationCurve.Constant(0f, 0.1f, 1.15f));
        duck.SetCurve("", typeof(Transform), "m_LocalScale.y", new AnimationCurve(new Keyframe(0f, 0.8f), new Keyframe(0.1f, 0.55f)));

        AnimationClip hurt = GetOrCreateClip($"{folder}/Player_Hurt.anim");
        SetSpriteFrames(hurt, new List<Sprite> { idle }, 12f);
        hurt.SetCurve("", typeof(Transform), "localEulerAnglesRaw.z",
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.08f, 14f), new Keyframe(0.3f, 0f)));

        AnimationClip die = GetOrCreateClip($"{folder}/Player_Die.anim");
        SetSpriteFrames(die, new List<Sprite> { idle }, 12f);
        die.SetCurve("", typeof(Transform), "localEulerAnglesRaw.z",
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.15f, 20f), new Keyframe(0.6f, 90f)));
        AnimationUtility.SetAnimationEvents(die, new[] { SoundEvent(0.6f, "SFX_PunchHit") });

        // Player.controller: all states are played from code (Animator.Play), so the old
        // bool parameters and transitions are removed.
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>($"{folder}/Player.controller");
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        foreach (ChildAnimatorState child in machine.states)
        {
            foreach (AnimatorStateTransition transition in child.state.transitions)
                child.state.RemoveTransition(transition);
        }
        foreach (AnimatorStateTransition transition in machine.anyStateTransitions)
            machine.RemoveAnyStateTransition(transition);
        foreach (AnimatorControllerParameter parameter in controller.parameters)
            controller.RemoveParameter(parameter);

        GetOrAddState(controller, AnimationNames.JumpState, jump, false);
        GetOrAddState(controller, AnimationNames.DuckState, duck, false);
        GetOrAddState(controller, AnimationNames.HurtState, hurt, false);
        GetOrAddState(controller, AnimationNames.DieState, die, false);
        machine.defaultState = FindState(machine, AnimationNames.IdleState);
        EditorUtility.SetDirty(controller);
    }

    // Animation Events (as shown in class): the punch clips call PlaySoundEffect(AudioClip)
    // on the AnimationEventReceiver at the frame the fist moves.
    private static void AddPunchSoundEvents()
    {
        AnimationClip playerPunch = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{AnimFolder}/Player/Player_Punch.anim");
        AnimationClip enemyPunch = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{AnimFolder}/Enemy/Enemy_Punch.anim");
        if (playerPunch != null)
            AnimationUtility.SetAnimationEvents(playerPunch, new[] { SoundEvent(0.15f, "SFX_PunchSwing") });
        if (enemyPunch != null)
            AnimationUtility.SetAnimationEvents(enemyPunch, new[] { SoundEvent(0.1f, "SFX_PunchSwing") });
    }

    // Footstep sounds: two Animation Events in the player's walk cycle.
    private static void AddFootstepEvents()
    {
        AnimationClip walk = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{AnimFolder}/Player/Player_Walk.anim");
        if (walk != null)
            AnimationUtility.SetAnimationEvents(walk, new[] { SoundEvent(0.1f, "SFX_Step"), SoundEvent(0.5f, "SFX_Step") });
    }

    private static AnimationEvent SoundEvent(float time, string clipName)
    {
        return new AnimationEvent
        {
            time = time,
            functionName = nameof(AnimationEventReceiver.PlaySoundEffect),
            objectReferenceParameter = LoadClip(clipName)
        };
    }

    private static AnimationClip GetOrCreateClip(string path)
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }
        else
        {
            clip.ClearCurves();
            AnimationUtility.SetObjectReferenceCurve(clip, SpriteBinding(), null);
            AnimationUtility.SetAnimationEvents(clip, new AnimationEvent[0]);
        }

        clip.frameRate = 12f;
        return clip;
    }

    private static EditorCurveBinding SpriteBinding()
    {
        return EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
    }

    private static void SetSpriteFrames(AnimationClip clip, List<Sprite> frames, float framesPerSecond)
    {
        var keys = new ObjectReferenceKeyframe[frames.Count];
        for (int i = 0; i < frames.Count; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / framesPerSecond, value = frames[i] };

        AnimationUtility.SetObjectReferenceCurve(clip, SpriteBinding(), keys);
        EditorUtility.SetDirty(clip);
    }

    private static void SetLoop(AnimationClip clip, bool loop)
    {
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
    }

    private static AnimatorController GetOrCreateController(string path)
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        return controller != null ? controller : AnimatorController.CreateAnimatorControllerAtPath(path);
    }

    private static AnimatorState FindState(AnimatorStateMachine machine, string name)
    {
        foreach (ChildAnimatorState child in machine.states)
        {
            if (child.state.name == name)
                return child.state;
        }

        return null;
    }

    private static void GetOrAddState(AnimatorController controller, string name, Motion motion, bool makeDefault)
    {
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState state = FindState(machine, name);
        if (state == null)
            state = machine.AddState(name);

        state.motion = motion;
        state.writeDefaultValues = true;
        if (makeDefault)
            machine.defaultState = state;
        EditorUtility.SetDirty(controller);
    }

    // =====================================================================
    // Prefabs
    // =====================================================================
    private static void CreatePrefabs(Material particleMaterial)
    {
        EnsureFolder($"{PrefabFolder}/Level");
        EnsureFolder($"{PrefabFolder}/Effects");

        UpdatePlayerPrefab();
        UpdateEnemyBasePrefab();
        CreateEnemyVariant("Enemy_Weak", new Color(0.55f, 0.75f, 1f), 0.9f);
        CreateAssetStoreEnemies();

        CreateCoinPrefab();
        CreateCratePrefab();
        CreateSpikeBarPrefab();
        CreateSpikeStickPrefab();
        CreateHintPrefab();
        CreateArenaPrefab();
        CreateFloatingTextPrefab();
        CreateBurstPrefab("CoinBurst", particleMaterial, new Color(1f, 0.9f, 0.3f), new Color(1f, 0.6f, 0.1f), 18, 1f);
        CreateBurstPrefab("HitSparks", particleMaterial, Color.white, new Color(1f, 0.5f, 0.2f), 14, 0.3f);
    }

    private static void UpdatePlayerPrefab()
    {
        string path = $"{PrefabFolder}/Player.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        root.transform.localPosition = Vector3.zero;

        Rigidbody2D rb = root.GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 3f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        root.GetComponent<BoxCollider2D>().sharedMaterial = GetNoFrictionMaterial();

        Transform visual = root.transform.Find("Visual");
        AddIfMissing<AnimationEventReceiver>(visual.gameObject);

        Player player = root.GetComponent<Player>();
        SetRef(player, "animator", visual.GetComponent<Animator>());
        SetRef(player, "punchHitbox", root.GetComponentInChildren<PunchHitbox>(true));
        SetRef(player, "damageFlash", root.GetComponent<DamageFlash>());
        SetInt(player, "groundLayer", 1 << GroundLayerIndex);
        SetFloat(player, "speed", 5f);
        SetFloat(player, "jumpVelocity", 12f);
        SetFloat(player, "duckSpeedFactor", 0.8f);

        SetInt(root.GetComponent<Health>(), "maxHealth", 100);
        ResizeHealthBar(root, 3.1f);

        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }

    // Makes the world-space health bar above a character bigger and easier to read.
    private static void ResizeHealthBar(GameObject root, float height)
    {
        RectTransform bar = root.transform.Find("HealthBar") as RectTransform;
        if (bar == null)
            return;

        bar.localScale = new Vector3(HealthBarScale, HealthBarScale, 1f);
        bar.anchoredPosition = new Vector2(0f, height);
        foreach (TMP_Text text in bar.GetComponentsInChildren<TMP_Text>(true))
        {
            text.fontSize = 16f;
            text.fontStyle = FontStyles.Bold;
        }
    }

    private static PhysicsMaterial2D GetNoFrictionMaterial()
    {
        string path = $"{MaterialFolder}/NoFriction.physicsMaterial2D";
        PhysicsMaterial2D material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
        if (material == null)
        {
            material = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(material, path);
        }

        return material;
    }

    private static void UpdateEnemyBasePrefab()
    {
        string path = $"{PrefabFolder}/Enemy_Base.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        root.transform.localPosition = Vector3.zero;

        Transform visual = root.transform.Find("Visual");
        AddIfMissing<AnimationEventReceiver>(visual.gameObject);

        // the "!" warning icon above the head
        Transform icon = root.transform.Find("WarningIcon");
        if (icon == null)
        {
            icon = new GameObject("WarningIcon").transform;
            icon.SetParent(root.transform, false);
        }
        icon.localPosition = new Vector3(0f, 4.3f, 0f);
        ResizeHealthBar(root, 3.5f);
        SpriteRenderer iconRenderer = AddIfMissing<SpriteRenderer>(icon.gameObject);
        iconRenderer.sprite = LoadSprite("Exclamation");
        iconRenderer.sortingOrder = 20;

        AttackWarning warning = AddIfMissing<AttackWarning>(root);
        SetRef(warning, "warningIcon", icon.gameObject);

        SetString(root.GetComponent<Enemy>(), "displayName", "Star Boy");
        EnemyAttack attack = root.GetComponent<EnemyAttack>();
        SetRef(attack, "punchHitbox", root.GetComponentInChildren<PunchHitbox>(true));
        SetRef(attack, "attackWarning", warning);

        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }

    // Prefab Variant of Enemy_Base with its own color and size.
    private static void CreateEnemyVariant(string name, Color color, float scale)
    {
        GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/Enemy_Base.prefab");
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
        instance.name = name;
        instance.transform.localScale = Vector3.one * scale;
        instance.transform.Find("Visual").GetComponent<SpriteRenderer>().color = color;
        SetString(instance.GetComponent<Enemy>(), "displayName", name == "Enemy_Weak" ? "Weak Star Boy" : name);

        PrefabUtility.SaveAsPrefabAsset(instance, $"{PrefabFolder}/{name}.prefab");
        Object.DestroyImmediate(instance);
    }

    // =====================================================================
    // Asset Store characters (Martial Hero = strong enemy, Bringer of Death = boss,
    // Bandits and Hero Knight = the Medium / Hard enemies)
    // =====================================================================
    private const string HeroFolder = "Assets/ThirdParty/Martial Hero/Sprites";
    private const string BanditsFolder = "Assets/ThirdParty/Bandits - Pixel Art/Sprites";
    private const string KnightFolder = "Assets/ThirdParty/Hero Knight - Pixel Art/Sprites";
    private const string BringerFolder = "Assets/ThirdParty/Bringer Of Death/Animation";
    private const string HitboxPath = "PunchHitbox";

    private static void CreateAssetStoreEnemies()
    {
        string folder = $"{AnimFolder}/AssetStoreEnemies";
        EnsureFolder(folder);

        // Martial Hero: sprite sheets sliced by the publisher, 12 frames per second
        AnimationClip heroIdle = SpriteClip($"{folder}/Hero_Idle.anim", HeroSprites("Idle"), 12f, true);
        AnimationClip heroWalk = SpriteClip($"{folder}/Hero_Walk.anim", HeroSprites("Run"), 12f, true);
        AnimationClip heroHurt = SpriteClip($"{folder}/Hero_Hurt.anim", HeroSprites("Take Hit"), 12f, false);
        AnimationClip heroDie = SpriteClip($"{folder}/Hero_Die.anim", HeroSprites("Death"), 10f, false);
        AnimationClip heroAttack = SpriteClip($"{folder}/Hero_Attack.anim", HeroSprites("Attack1"), 12f, false);
        AddHitWindow(heroAttack, 4f / 12f, 6f / 12f, "SFX_SwordSwing");   // the sword swing is in frames 4-5

        // Bringer of Death: the publisher's clips (no-effect versions) copied with our hitbox curve
        AnimationClip bossIdle = CopySpriteClip($"{BringerFolder}/Idle.anim", $"{folder}/Boss_Idle.anim", true);
        AnimationClip bossWalk = CopySpriteClip($"{BringerFolder}/Walk.anim", $"{folder}/Boss_Walk.anim", true);
        AnimationClip bossHurt = CopySpriteClip($"{BringerFolder}/Hurt-NoEffect.anim", $"{folder}/Boss_Hurt.anim", false);
        AnimationClip bossDie = CopySpriteClip($"{BringerFolder}/Death-NoEffect.anim", $"{folder}/Boss_Die.anim", false);
        AnimationClip bossAttack = CopySpriteClip($"{BringerFolder}/Attack-NoEffect.anim", $"{folder}/Boss_Attack.anim", false);
        AddHitWindow(bossAttack, 0.4f, 0.8f, "SFX_HeavySwing");           // the scythe sweep is in frames 4-7
        AnimationClip bossCast = CopySpriteClip($"{BringerFolder}/Cast-NoEffect.anim", $"{folder}/Boss_Cast.anim", false);
        AnimationClip bossSpell = CopySpriteClip($"{BringerFolder}/Spell.anim", $"{folder}/Boss_Spell.anim", false);

        AnimatorOverrideController heroController = CreateOverride($"{folder}/Hero.overrideController", heroIdle, heroWalk, heroAttack, heroHurt, heroDie);
        AnimatorOverrideController bossController = CreateOverride($"{folder}/Boss.overrideController", bossIdle, bossWalk, bossAttack, bossHurt, bossDie);
        bossController[LoadEnemyClip("Enemy_Cast")] = bossCast;
        EditorUtility.SetDirty(bossController);
        SpellStrike spellPrefab = CreateSpellPrefab(folder, bossSpell);

        // Martial Hero faces right; the figure is 52 px tall in a 200 px frame
        CreateCharacterVariant("Enemy_Hero", "Martial Hero", heroController, HeroSprites("Idle")[0], 5f, new Vector2(0.3f, 1.1f), false,
            new Vector2(0.23f, 0.13f), new Vector2(0.38f, 0.68f), new Vector2(1.3f, 1.3f), new Vector2(1.6f, 2.6f),
            new Vector2(1.2f, 2.5f), 3.4f);   // sword reaches ~2.4 units - close enough for the player to punch back

        // Bringer of Death faces left (flipped); the figure is 54 px tall in a 140 x 93 frame
        CreateCharacterVariant("Enemy_Boss", "Bringer of Death", bossController, FirstSprite(bossIdle), 6.5f, new Vector2(2.28f, 2.9f), true,
            new Vector2(-0.06f, -0.1f), new Vector2(0.34f, 0.5f), new Vector2(1.6f, 1.7f), new Vector2(2.4f, 3.4f),
            new Vector2(2f, 3.4f), 4.3f);   // scythe reaches ~3 units
        AddBossSpecialAttack(spellPrefab);

        CreateBanditEnemy(folder, "LightBandit", "Enemy_LightBandit", "Bandit", 6f, 10f, 2.1f, 3.0f, "SFX_SwordSwing");
        CreateBanditEnemy(folder, "HeavyBandit", "Enemy_HeavyBandit", "Heavy Bandit", 4f, 9f, 2.4f, 3.4f, "SFX_HeavySwing");
        CreateKnightEnemy(folder);
    }

    // Bandits (Sven Thole): 48 x 48 frames, 32 px per unit, pivot at the feet, the figure faces left (flipped).
    // Same frame layout for both: combat idle 4-7, run 8-15, attack 16-23 (swing in 20-22), hurt 32-33, dead 35.
    private static void CreateBanditEnemy(string folder, string sheet, string prefabName, string displayName,
        float idleFps, float attackFps, float scale, float barHeight, string swingSound)
    {
        string path = $"{BanditsFolder}/{sheet}.png";
        AnimationClip idle = SpriteClip($"{folder}/{sheet}_Idle.anim", SheetFrames(path, 4, 5, 6, 7), idleFps, true);
        AnimationClip walk = SpriteClip($"{folder}/{sheet}_Walk.anim", SheetFrames(path, 8, 9, 10, 11, 12, 13, 14, 15), 10f, true);
        AnimationClip attack = SpriteClip($"{folder}/{sheet}_Attack.anim", SheetFrames(path, 16, 17, 18, 19, 20, 21, 22, 23), attackFps, false);
        AddHitWindow(attack, 4f / attackFps, 7f / attackFps, swingSound);
        AnimationClip hurt = SpriteClip($"{folder}/{sheet}_Hurt.anim", SheetFrames(path, 32, 33), 8f, false);
        AnimationClip die = SpriteClip($"{folder}/{sheet}_Die.anim", SheetFrames(path, 32, 33, 35, 35), 6f, false);
        AnimatorOverrideController controller = CreateOverride($"{folder}/{sheet}.overrideController", idle, walk, attack, hurt, die);

        // the figure is ~37 px tall with 2 empty px under the feet; the sword reaches 24 px in front
        float bodyHeight = 37f / 32f * scale;
        CreateCharacterVariant(prefabName, displayName, controller, FirstSprite(idle), scale, new Vector2(0f, -2f / 32f * scale), true,
            new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.75f), new Vector2(0.35f + 0.3f * scale, 1.2f), new Vector2(0.6f * scale, bodyHeight),
            new Vector2(0.9f, bodyHeight - 0.1f), barHeight);
    }

    // Hero Knight (Sven Thole): 100 x 55 frames, 32 px per unit, pivot at the feet, faces right.
    private static void CreateKnightEnemy(string folder)
    {
        string path = $"{KnightFolder}/HeroKnight.png";
        AnimationClip idle = SpriteClip($"{folder}/Knight_Idle.anim", SheetFrames(path, 0, 1, 2, 3, 4, 5, 6, 7), 8f, true);
        AnimationClip walk = SpriteClip($"{folder}/Knight_Walk.anim", SheetFrames(path, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17), 12f, true);
        AnimationClip attack = SpriteClip($"{folder}/Knight_Attack.anim", SheetFrames(path, 18, 19, 20, 21, 22, 23), 12f, false);
        AddHitWindow(attack, 2f / 12f, 4f / 12f, "SFX_SwordSwing");   // the sword swing is in frames 20-21
        AnimationClip hurt = SpriteClip($"{folder}/Knight_Hurt.anim", SheetFrames(path, 45, 46, 47), 11f, false);
        AnimationClip die = SpriteClip($"{folder}/Knight_Die.anim",
            SheetFrames($"{KnightFolder}/HeroKnight_DeathNoBlood.png", 0, 1, 2, 3, 4, 5, 6, 7, 8, 9), 10f, false);
        AnimatorOverrideController controller = CreateOverride($"{folder}/Knight.overrideController", idle, walk, attack, hurt, die);

        // the figure is ~40 px tall; the hitbox is shorter than the sword's full arc (~34 px) so the player can punch back
        CreateCharacterVariant("Enemy_Knight", "Hero Knight", controller, FirstSprite(idle), 2.2f, new Vector2(0f, -0.14f), false,
            new Vector2(0.69f, 0.78f), new Vector2(0.75f, 0.94f), new Vector2(1.3f, 1.3f), new Vector2(1.6f, 2.6f),
            new Vector2(1f, 2.6f), 3.3f);
    }

    // The frames "<sheet>_<index>" of a sliced sprite sheet, in the given order.
    private static List<Sprite> SheetFrames(string sheetPath, params int[] indices)
    {
        string prefix = Path.GetFileNameWithoutExtension(sheetPath);
        Dictionary<string, Sprite> sprites = AssetDatabase.LoadAllAssetsAtPath(sheetPath).OfType<Sprite>()
            .ToDictionary(sprite => sprite.name);
        return indices.Where(i => sprites.ContainsKey($"{prefix}_{i}")).Select(i => sprites[$"{prefix}_{i}"]).ToList();
    }

    // The Boss's spell: a blinking red mark, then a dark hand strikes from above (Bringer "Spell" frames).
    private static SpellStrike CreateSpellPrefab(string folder, AnimationClip spellClip)
    {
        AnimatorController controller = GetOrCreateController($"{folder}/Spell.controller");
        GetOrAddState(controller, "Spell", spellClip, true);

        GameObject root = new GameObject("SpellStrike");
        GameObject marker = CreateSprite("Marker", root.transform, LoadSprite("SpellMarker"), 14);
        marker.transform.localPosition = new Vector3(0f, 0.15f, 0f);

        GameObject visual = CreateSprite("Visual", root.transform, FirstSprite(spellClip), 15);
        visual.transform.localScale = new Vector3(5f, 5f, 1f);
        visual.transform.localPosition = new Vector3(0f, 2.22f, 0f);   // the hand's lowest frame touches the ground
        visual.AddComponent<Animator>().runtimeAnimatorController = controller;

        BoxCollider2D trigger = root.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(1.2f, 2.6f);
        trigger.offset = new Vector2(0f, 1.3f);

        SpellStrike spell = root.AddComponent<SpellStrike>();
        SetRef(spell, "marker", marker.GetComponent<SpriteRenderer>());
        SetRef(spell, "strikeTrigger", trigger);
        SavePrefab(root, $"{PrefabFolder}/Effects/SpellStrike.prefab");
        return AssetDatabase.LoadAssetAtPath<SpellStrike>($"{PrefabFolder}/Effects/SpellStrike.prefab");
    }

    private static void AddBossSpecialAttack(SpellStrike spellPrefab)
    {
        string path = $"{PrefabFolder}/Enemy_Boss.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        BossSpecialAttack special = AddIfMissing<BossSpecialAttack>(root);
        SetRef(special, "enemy", root.GetComponent<Enemy>());
        SetRef(special, "attack", root.GetComponent<EnemyAttack>());
        SetRef(special, "animator", root.transform.Find("Visual").GetComponent<Animator>());
        SetRef(special, "spellPrefab", spellPrefab);
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }

    private static List<Sprite> HeroSprites(string sheet)
    {
        return AssetDatabase.LoadAllAssetsAtPath($"{HeroFolder}/{sheet}.png").OfType<Sprite>()
            .OrderBy(sprite => int.Parse(sprite.name.Substring(sprite.name.LastIndexOf('_') + 1)))
            .ToList();
    }

    private static Sprite FirstSprite(AnimationClip clip)
    {
        ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, SpriteBinding());
        return keys != null && keys.Length > 0 ? keys[0].value as Sprite : null;
    }

    private static AnimationClip SpriteClip(string path, List<Sprite> frames, float fps, bool loop)
    {
        AnimationClip clip = GetOrCreateClip(path);
        SetSpriteFrames(clip, frames, fps);
        SetLoop(clip, loop);
        return clip;
    }

    private static AnimationClip CopySpriteClip(string sourcePath, string path, bool loop)
    {
        AnimationClip source = AssetDatabase.LoadAssetAtPath<AnimationClip>(sourcePath);
        AnimationClip clip = GetOrCreateClip(path);
        AnimationUtility.SetObjectReferenceCurve(clip, SpriteBinding(), AnimationUtility.GetObjectReferenceCurve(source, SpriteBinding()));
        SetLoop(clip, loop);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    // Turns the fist / weapon collider on only between "from" and "to", and plays the swing sound.
    private static void AddHitWindow(AnimationClip clip, float from, float to, string swingSound = "SFX_PunchSwing")
    {
        AnimationCurve curve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(from, 1f), new Keyframe(to, 0f));
        for (int i = 0; i < curve.length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Constant);
            AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Constant);
        }

        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(HitboxPath, typeof(BoxCollider2D), "m_Enabled"), curve);
        AnimationUtility.SetAnimationEvents(clip, new[] { SoundEvent(Mathf.Max(0f, from - 0.05f), swingSound) });
        EditorUtility.SetDirty(clip);
    }

    // Uses the enemy's own Animator Controller (same states) with the new character's clips.
    private static AnimatorOverrideController CreateOverride(string path, AnimationClip idle, AnimationClip walk,
        AnimationClip attack, AnimationClip hurt, AnimationClip die)
    {
        AnimatorController baseController = AssetDatabase.LoadAssetAtPath<AnimatorController>($"{AnimFolder}/Enemy/Enemy.controller");
        AnimatorOverrideController overrideController = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
        if (overrideController == null)
        {
            overrideController = new AnimatorOverrideController(baseController);
            AssetDatabase.CreateAsset(overrideController, path);
        }

        overrideController.runtimeAnimatorController = baseController;
        overrideController[LoadEnemyClip("Enemy_Idle")] = idle;
        overrideController[LoadEnemyClip("Enemy_Walk")] = walk;
        overrideController[LoadEnemyClip("Enemy_Punch")] = attack;
        overrideController[LoadEnemyClip("Enemy_Hurt")] = hurt;
        overrideController[LoadEnemyClip("Enemy_Die")] = die;
        EditorUtility.SetDirty(overrideController);
        return overrideController;
    }

    private static AnimationClip LoadEnemyClip(string name) => AssetDatabase.LoadAssetAtPath<AnimationClip>($"{AnimFolder}/Enemy/{name}.anim");

    // A Prefab Variant of Enemy_Base with another character's sprites, size, weapon reach and attack range.
    private static void CreateCharacterVariant(string name, string displayName, AnimatorOverrideController controller, Sprite firstSprite,
        float visualScale, Vector2 visualPosition, bool flipX, Vector2 hitboxOffset, Vector2 hitboxSize,
        Vector2 rangeOffset, Vector2 rangeSize, Vector2 bodySize, float barHeight)
    {
        GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/Enemy_Base.prefab");
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
        instance.name = name;

        Transform visual = instance.transform.Find("Visual");
        visual.localScale = new Vector3(visualScale, visualScale, 1f);
        visual.localPosition = new Vector3(visualPosition.x, visualPosition.y, 0f);
        // the controller first: assigning it re-binds the Animator, which resets the sprite
        visual.GetComponent<Animator>().runtimeAnimatorController = controller;
        SpriteRenderer renderer = visual.GetComponent<SpriteRenderer>();
        SetRef(renderer, "m_Sprite", firstSprite);   // recorded as a Prefab Variant override
        renderer.flipX = flipX;
        renderer.color = Color.white;

        BoxCollider2D hitbox = visual.Find(HitboxPath).GetComponent<BoxCollider2D>();
        hitbox.offset = hitboxOffset;
        hitbox.size = hitboxSize;

        BoxCollider2D range = instance.transform.Find("AttackRange").GetComponent<BoxCollider2D>();
        range.offset = rangeOffset;
        range.size = rangeSize;

        BoxCollider2D body = instance.GetComponent<BoxCollider2D>();
        body.size = bodySize;
        body.offset = new Vector2(0f, bodySize.y / 2f);

        SetString(instance.GetComponent<Enemy>(), "displayName", displayName);
        ResizeHealthBar(instance, barHeight);
        instance.transform.Find("WarningIcon").localPosition = new Vector3(0f, barHeight + 0.8f, 0f);

        PrefabUtility.SaveAsPrefabAsset(instance, $"{PrefabFolder}/{name}.prefab");
        Object.DestroyImmediate(instance);
    }

    private static void CreateCoinPrefab()
    {
        GameObject coin = new GameObject("Coin");
        coin.tag = Tags.Coin;

        SpriteRenderer renderer = coin.AddComponent<SpriteRenderer>();
        renderer.sprite = LoadSprite("Coin_0");
        renderer.sortingOrder = SortCoin;

        Animator animator = coin.AddComponent<Animator>();
        animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>($"{AnimFolder}/Coin/Coin.controller");

        CircleCollider2D trigger = coin.AddComponent<CircleCollider2D>();
        trigger.isTrigger = true;
        trigger.radius = 0.45f;

        coin.AddComponent<Coin>();
        SavePrefab(coin, $"{PrefabFolder}/Level/Coin.prefab");
    }

    private static void CreateCratePrefab()
    {
        GameObject crate = new GameObject("Crate");
        crate.layer = GroundLayerIndex;

        SpriteRenderer renderer = crate.AddComponent<SpriteRenderer>();
        renderer.sprite = LoadSprite("Crate");
        renderer.sortingOrder = SortObstacle;

        BoxCollider2D box = crate.AddComponent<BoxCollider2D>();
        box.size = new Vector2(1f, 1f);
        box.offset = new Vector2(0f, 0.5f);

        SavePrefab(crate, $"{PrefabFolder}/Level/Crate.prefab");
    }

    // A spiked block hanging on a chain: its bottom is at 1.7 units - stand = blocked, duck = pass.
    private static void CreateSpikeBarPrefab()
    {
        GameObject root = new GameObject("SpikeBar");
        GameObject bar = new GameObject("Bar");
        bar.transform.SetParent(root.transform, false);
        bar.transform.localPosition = new Vector3(0f, 1.7f, 0f);
        bar.layer = GroundLayerIndex;

        SpriteRenderer renderer = bar.AddComponent<SpriteRenderer>();
        renderer.sprite = LoadSprite("SpikeBar");
        renderer.sortingOrder = SortObstacle;

        BoxCollider2D box = bar.AddComponent<BoxCollider2D>();
        box.size = new Vector2(1f, 7f);
        box.offset = new Vector2(0f, 3.5f);

        SavePrefab(root, $"{PrefabFolder}/Level/SpikeBar.prefab");
    }

    // A deadly spiked stick (trigger): jump over it - touching it is game over.
    private static void CreateSpikeStickPrefab()
    {
        GameObject stick = new GameObject("SpikeStick");
        SpriteRenderer renderer = stick.AddComponent<SpriteRenderer>();
        renderer.sprite = LoadSprite("SpikeStick");
        renderer.sortingOrder = SortObstacle;

        BoxCollider2D trigger = stick.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(0.4f, 1.45f);   // a bit smaller than the picture, to be fair
        trigger.offset = new Vector2(0f, 0.72f);

        stick.AddComponent<DeadlyObstacle>();
        SavePrefab(stick, $"{PrefabFolder}/Level/SpikeStick.prefab");
    }

    private static void CreateHintPrefab()
    {
        GameObject hint = new GameObject("HintTrigger");
        BoxCollider2D trigger = hint.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(1f, 12f);
        trigger.offset = new Vector2(0f, 5f);
        hint.AddComponent<HintTrigger>();
        SavePrefab(hint, $"{PrefabFolder}/Level/HintTrigger.prefab");
    }

    private static void CreateArenaPrefab()
    {
        const float width = 18f;
        GameObject arena = new GameObject("Arena");

        BoxCollider2D trigger = arena.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.offset = new Vector2(3f, 4f);
        trigger.size = new Vector2(1f, 10f);

        ArenaGate leftGate = CreateGate(arena.transform, "LeftGate", 0f, -0.7f, true);
        ArenaGate rightGate = CreateGate(arena.transform, "RightGate", width, 0.7f, false);

        Transform spawnPoint = new GameObject("EnemySpawnPoint").transform;
        spawnPoint.SetParent(arena.transform, false);
        spawnPoint.localPosition = new Vector3(width - 4f, 0f, 0f);

        Transform cameraCenter = new GameObject("CameraCenter").transform;
        cameraCenter.SetParent(arena.transform, false);
        cameraCenter.localPosition = new Vector3(width / 2f, 0f, 0f);

        FightArena fightArena = arena.AddComponent<FightArena>();
        SetRef(fightArena, "leftGate", leftGate);
        SetRef(fightArena, "rightGate", rightGate);
        SetRef(fightArena, "enemySpawnPoint", spawnPoint);
        SetRef(fightArena, "cameraCenter", cameraCenter);
        SetFloat(fightArena, "width", width);

        SavePrefab(arena, $"{PrefabFolder}/Level/Arena.prefab");
    }

    private static ArenaGate CreateGate(Transform parent, string name, float x, float pillarOffset, bool startsOpen)
    {
        GameObject gate = new GameObject(name);
        gate.transform.SetParent(parent, false);
        gate.transform.localPosition = new Vector3(x, 0f, 0f);

        GameObject pillar = new GameObject("Pillar");
        pillar.transform.SetParent(gate.transform, false);
        pillar.transform.localPosition = new Vector3(pillarOffset, 0f, 0f);
        SpriteRenderer pillarRenderer = pillar.AddComponent<SpriteRenderer>();
        pillarRenderer.sprite = LoadSprite("GatePillar");
        pillarRenderer.sortingOrder = SortGate + 1;

        GameObject bars = new GameObject("Bars");
        bars.transform.SetParent(gate.transform, false);
        SpriteRenderer barsRenderer = bars.AddComponent<SpriteRenderer>();
        barsRenderer.sprite = LoadSprite("GateBars");
        barsRenderer.sortingOrder = SortGate;
        BoxCollider2D barsCollider = bars.AddComponent<BoxCollider2D>();
        barsCollider.size = new Vector2(1f, 5f);
        barsCollider.offset = new Vector2(0f, 2.5f);

        ArenaGate arenaGate = gate.AddComponent<ArenaGate>();
        SetRef(arenaGate, "bars", bars.transform);
        SetRef(arenaGate, "barsCollider", barsCollider);
        SetBool(arenaGate, "startsOpen", startsOpen);
        return arenaGate;
    }

    private static void CreateFloatingTextPrefab()
    {
        GameObject go = new GameObject("FloatingText");
        TextMeshPro text = go.AddComponent<TextMeshPro>();
        text.text = "+10";
        text.fontSize = 6f;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.rectTransform.sizeDelta = new Vector2(6f, 2f);
        text.sortingOrder = SortText;
        Material outline = AssetDatabase.LoadAssetAtPath<Material>(OutlineMaterialPath);
        if (outline != null)
            text.fontSharedMaterial = outline;

        FloatingText floating = go.AddComponent<FloatingText>();
        SetRef(floating, "text", text);
        SavePrefab(go, $"{PrefabFolder}/Effects/FloatingText.prefab");
    }

    // A one-shot burst of particles (coin pickup / punch hit).
    private static void CreateBurstPrefab(string name, Material material, Color colorA, Color colorB, int count, float gravity)
    {
        GameObject go = new GameObject(name);
        ParticleSystem particles = go.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = particles.main;
        main.duration = 0.3f;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
        main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.2f;

        SetFadeAndShrink(particles);
        SetParticleRenderer(go, material);
        SavePrefab(go, $"{PrefabFolder}/Effects/{name}.prefab");
    }

    private static void SetFadeAndShrink(ParticleSystem particles)
    {
        ParticleSystem.ColorOverLifetimeModule color = particles.colorOverLifetime;
        color.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        color.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
    }

    private static void SetParticleRenderer(GameObject go, Material material)
    {
        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.sortingOrder = SortParticles;
    }

    // =====================================================================
    // Difficulty assets
    // =====================================================================
    private static void CreateDifficultyAssets()
    {
        EnsureFolder(DifficultyFolder);

        // Easy: 7 enemies, 7 coins (5-20) before each one, no coins between the 6th and 7th
        SaveDifficulty("Easy", "Easy", "Easy", 100,
            Stages(new[] { 0.8f, 0.9f, 0.95f, 1f, 1.1f, 1.2f, 1.2f }, new[] { 7, 7, 7, 7, 7, 7, 0 }),
            CoinLayout.Ground, 5, 20, 3f, 4, 2.2f, 0.8f, 2.2f, 3.6f, false, 0);
        LoadDifficulty("Easy").EditorSetCoinCombo(false);      // no combo bonus on Easy
        LoadDifficulty("Easy").EditorSetEnemyTiers(null);      // Star Boy (the spawner's default types)

        // Medium: 10 enemies x1.1 .. x2.0, 10 coins (20-30) in the air
        SaveDifficulty("Medium", "Medium", "Medium", 150,
            Stages(new[] { 1.1f, 1.2f, 1.3f, 1.4f, 1.5f, 1.6f, 1.7f, 1.8f, 1.9f, 2f }, Repeat(10, 10)),
            CoinLayout.Air, 20, 30, 3f, 3, 1.9f, 0.65f, 2.6f, 4f, false, 0);
        LoadDifficulty("Medium").EditorSetEarlySticks(new[] { 1, 1, 1, 2, 2 });   // enemies 1-3: one stick, 4-5: two
        LoadDifficulty("Medium").EditorSetDeadlySticks(6, 3);   // from the 6th enemy: every third coin
        LoadDifficulty("Medium").EditorSetCoinCombo(true);
        LoadDifficulty("Medium").EditorSetEnemyTiers(new[] { Tier(1.5f, "Enemy_LightBandit"), Tier(100f, "Enemy_Hero") });

        // Hard: obstacles, 10 coins (25-40), 12 / 14 / 15 enemies for 5 / 6 / 7 minutes
        float[] hardBase = { 0.5f, 0.6f, 0.7f, 0.8f, 0.9f, 1.2f, 1.4f, 1.6f, 1.8f, 2f };
        SaveHard(5, Concat(hardBase, new[] { 2.5f, 3f }));
        SaveHard(6, Concat(hardBase, new[] { 2.25f, 2.5f, 2.75f, 3f }));
        SaveHard(7, Concat(hardBase, new[] { 2.25f, 2.5f, 2.75f, 3f, 3f }));
    }

    private static void SaveHard(int minutes, float[] multipliers)
    {
        SaveDifficulty($"Hard_{minutes}min", $"Hard ({minutes} min)", $"Hard{minutes}", 200,
            Stages(multipliers, Repeat(10, multipliers.Length)),
            CoinLayout.AroundObstacles, 25, 40, 3.3f, 2, 1.7f, 0.55f, 3f, 4.3f, true, minutes);
        LoadDifficulty($"Hard_{minutes}min").EditorSetDeadlySticks(5, 3);   // sticks from the 5th enemy on
        LoadDifficulty($"Hard_{minutes}min").EditorSetCoinCombo(true);
        LoadDifficulty($"Hard_{minutes}min").EditorSetEnemyTiers(new[]
            { Tier(0.99f, "Enemy_LightBandit"), Tier(1.5f, "Enemy_HeavyBandit"), Tier(100f, "Enemy_Knight") });
    }

    private static EnemyTier Tier(float maxMultiplier, string prefabName)
    {
        return new EnemyTier { maxMultiplier = maxMultiplier, prefab = LoadEnemy(prefabName) };
    }

    private static void SaveDifficulty(string fileName, string displayName, string saveKey, int health,
        StageSettings[] stages, CoinLayout layout, int minCoin, int maxCoin, float spacing, int enemyHits,
        float cooldown, float warning, float enemySpeed, float wallSpeed, bool timeLimit, int minutes)
    {
        string path = $"{DifficultyFolder}/{fileName}.asset";
        DifficultySettings asset = AssetDatabase.LoadAssetAtPath<DifficultySettings>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<DifficultySettings>();
            AssetDatabase.CreateAsset(asset, path);
        }

        asset.EditorSetup(displayName, saveKey, health, stages, layout, minCoin, maxCoin, spacing, enemyHits,
            cooldown, warning, enemySpeed, wallSpeed, WallDistance, WallDistance, timeLimit, minutes);
        EditorUtility.SetDirty(asset);
    }

    private static DifficultySettings LoadDifficulty(string fileName)
    {
        return AssetDatabase.LoadAssetAtPath<DifficultySettings>($"{DifficultyFolder}/{fileName}.asset");
    }

    private static StageSettings[] Stages(float[] multipliers, int[] coins)
    {
        var stages = new StageSettings[multipliers.Length];
        for (int i = 0; i < stages.Length; i++)
            stages[i] = new StageSettings { enemyHealthMultiplier = multipliers[i], coinsBefore = coins[i] };
        return stages;
    }

    private static int[] Repeat(int value, int count)
    {
        int[] result = new int[count];
        for (int i = 0; i < count; i++)
            result[i] = value;
        return result;
    }

    private static float[] Concat(float[] a, float[] b)
    {
        float[] result = new float[a.Length + b.Length];
        a.CopyTo(result, 0);
        b.CopyTo(result, a.Length);
        return result;
    }

    // =====================================================================
    // Scenes - shared parts
    // =====================================================================
    private static Camera CreateCamera()
    {
        GameObject go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        go.transform.position = new Vector3(3f, CameraY, -10f);
        Camera camera = go.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = CameraSize;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.45f, 0.6f, 0.9f);
        go.AddComponent<AudioListener>();
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;

        // Global post-processing: stronger colors and contrast, a soft glow and a vignette
        GameObject volumeObject = new GameObject("Global Volume");
        UnityEngine.Rendering.Volume volume = volumeObject.AddComponent<UnityEngine.Rendering.Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = postProfile;

        GameObject light = new GameObject("Global Light 2D");
        Light2D light2D = light.AddComponent<Light2D>();
        SerializedObject lightObject = new SerializedObject(light2D);
        lightObject.FindProperty("m_LightType").intValue = (int)Light2D.LightType.Global;
        lightObject.ApplyModifiedPropertiesWithoutUndo();
        return camera;
    }

    // Sky (follows the camera), far mountains, clouds and near hills with parallax.
    private static void CreateBackground(Transform parent, Camera camera)
    {
        GameObject sky = CreateSprite("Sky", camera.transform, LoadSprite("Sky"), SortSky);
        sky.transform.localPosition = new Vector3(0f, 0f, 10f);
        sky.transform.localScale = new Vector3(100f, 1.6f, 1f);

        CreateParallax(parent, camera, "Mountains", 0.85f, 0.6f, SortMountains);
        CreateParallax(parent, camera, "Hills", 0.6f, -0.2f, SortHills);

        GameObject clouds = new GameObject("Clouds");
        clouds.transform.SetParent(parent, false);
        ParallaxLayer cloudLayer = clouds.AddComponent<ParallaxLayer>();
        SetRef(cloudLayer, "cameraTransform", camera.transform);
        SetFloat(cloudLayer, "followFactor", 0.92f);
        Random.InitState(5);
        for (int i = 0; i < 40; i++)
        {
            GameObject cloud = CreateSprite($"Cloud_{i}", clouds.transform, LoadSprite("Cloud"), SortClouds);
            cloud.transform.localPosition = new Vector3(-20f + i * Random.Range(5f, 9f), Random.Range(5.5f, 8f), 0f);
            float size = Random.Range(0.8f, 1.5f);
            cloud.transform.localScale = new Vector3(size, size, 1f);
        }
    }

    private static void CreateParallax(Transform parent, Camera camera, string spriteName, float factor, float y, int order)
    {
        float travel = (1f - factor) * MaxLevelLength;   // how far the layer falls behind the camera
        GameObject layer = CreateSprite(spriteName, parent, LoadSprite(spriteName), order);
        SpriteRenderer renderer = layer.GetComponent<SpriteRenderer>();
        renderer.drawMode = SpriteDrawMode.Tiled;
        renderer.size = new Vector2(travel + 60f, renderer.sprite.bounds.size.y);
        layer.transform.position = new Vector3(camera.transform.position.x - travel / 2f + 10f, y, 0f);

        ParallaxLayer parallax = layer.AddComponent<ParallaxLayer>();
        SetRef(parallax, "cameraTransform", camera.transform);
        SetFloat(parallax, "followFactor", factor);
    }

    private static GameObject CreateGround(Transform parent, float width)
    {
        GameObject ground = CreateSprite("Ground", parent, LoadSprite("Ground"), SortGround);
        ground.layer = GroundLayerIndex;
        ground.transform.position = new Vector3(0f, -1.5f, 0f);
        SpriteRenderer renderer = ground.GetComponent<SpriteRenderer>();
        renderer.drawMode = SpriteDrawMode.Tiled;
        renderer.size = new Vector2(width, 3f);
        BoxCollider2D box = ground.AddComponent<BoxCollider2D>();
        box.size = new Vector2(width, 3f);
        return ground;
    }

    private static AudioManager CreateAudioManager()
    {
        GameObject go = new GameObject("AudioManager");
        AudioSource music = go.AddComponent<AudioSource>();
        AudioSource sfx = go.AddComponent<AudioSource>();
        music.playOnAwake = false;
        sfx.playOnAwake = false;

        AudioManager manager = go.AddComponent<AudioManager>();
        SetRef(manager, "musicSource", music);
        SetRef(manager, "sfxSource", sfx);

        SerializedObject so = new SerializedObject(manager);
        SerializedProperty sounds = so.FindProperty("soundEffects");
        SoundEffect[] allSounds = (SoundEffect[])System.Enum.GetValues(typeof(SoundEffect));
        sounds.arraySize = allSounds.Length;
        for (int i = 0; i < allSounds.Length; i++)
        {
            SerializedProperty entry = sounds.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("sound").intValue = (int)allSounds[i];
            entry.FindPropertyRelative("clip").objectReferenceValue = LoadClip($"SFX_{allSounds[i]}");
        }

        SerializedProperty tracks = so.FindProperty("musicTracks");
        MusicTrack[] allTracks = { MusicTrack.Menu, MusicTrack.Run, MusicTrack.Fight, MusicTrack.Boss };
        tracks.arraySize = allTracks.Length;
        for (int i = 0; i < allTracks.Length; i++)
        {
            SerializedProperty entry = tracks.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("track").intValue = (int)allTracks[i];
            entry.FindPropertyRelative("clip").objectReferenceValue = LoadClip($"Music_{allTracks[i]}");
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        return manager;
    }

    private static void CreateEventSystem()
    {
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    // =====================================================================
    // Main menu scene
    // =====================================================================
    private static void BuildMainMenuScene()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Camera camera = CreateCamera();
        GameObject environment = new GameObject("Environment");
        CreateBackground(environment.transform, camera);
        CreateGround(environment.transform, 80f);

        GameObject coinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/Level/Coin.prefab");
        for (int i = 0; i < 5; i++)
        {
            GameObject coin = (GameObject)PrefabUtility.InstantiatePrefab(coinPrefab, environment.transform);
            coin.transform.position = new Vector3(-6f + i * 1.1f, 4.4f + Mathf.Sin(i) * 0.3f, 0f);
        }

        // Enemy lineup on both sides of the buttons, facing them (only animations run - no AI)
        CreateShowcaseEnemy(environment.transform, "Enemy_Boss", -4.6f, 1f);
        CreateShowcaseEnemy(environment.transform, "Enemy_Hero", -1.9f, 1f);
        CreateShowcaseEnemy(environment.transform, "Enemy_LightBandit", 7.6f, -1f);
        CreateShowcaseEnemy(environment.transform, "Enemy_Knight", 10.2f, -1f);

        GameObject managers = new GameObject("Managers");
        CreateAudioManager();   // a root object - DontDestroyOnLoad works only on root objects
        CreateEventSystem();

        Canvas canvas = CreateCanvas("UI");
        Transform root = canvas.transform;

        TMP_Text title = CreateText(root, "Title", "COIN BRAWLER", 140, new Vector2(0f, -150f), new Vector2(1600f, 180f), true);
        Anchor(title.rectTransform, new Vector2(0.5f, 1f));
        title.color = Gold;
        // the tagline on a dark bar, so it stands out (and stays readable when a cloud passes behind it)
        GameObject subtitleBar = CreatePanel(root, "SubtitleBar", new Vector2(1340f, 62f), new Vector2(0f, -258f));
        Anchor(subtitleBar.GetComponent<RectTransform>(), new Vector2(0.5f, 1f));
        TMP_Text subtitle = CreateText(subtitleBar.transform, "Subtitle", "Coins are health. Knock out every enemy. Don't let the wall catch you!",
            36, Vector2.zero, new Vector2(1310f, 56f), true);
        subtitle.color = Gold;
        subtitle.textWrappingMode = TextWrappingModes.NoWrap;   // one line - shrinks a little on narrow screens
        subtitle.enableAutoSizing = true;
        subtitle.fontSizeMin = 22f;
        subtitle.fontSizeMax = 36f;

        // Main panel
        GameObject mainPanel = CreateEmpty(root, "MainPanel");
        Button easyButton = CreateButton(mainPanel.transform, "EasyButton", "EASY  -  7 enemies", new Vector2(0f, 110f), new Color(0.2f, 0.65f, 0.3f));
        Button mediumButton = CreateButton(mainPanel.transform, "MediumButton", "MEDIUM  -  10 enemies", new Vector2(0f, 15f), new Color(0.9f, 0.55f, 0.1f));
        Button hardButton = CreateButton(mainPanel.transform, "HardButton", "HARD  -  obstacles + timer", new Vector2(0f, -80f), new Color(0.8f, 0.2f, 0.2f));
        Button howButton = CreateButton(mainPanel.transform, "HowToPlayButton", "HOW TO PLAY", new Vector2(0f, -175f), new Color(0.25f, 0.35f, 0.7f));
        Button settingsButton = CreateButton(mainPanel.transform, "SettingsButton", "SETTINGS", new Vector2(0f, -270f), new Color(0.25f, 0.35f, 0.7f));
        Button quitButton = CreateButton(mainPanel.transform, "QuitButton", "QUIT", new Vector2(0f, -365f), new Color(0.35f, 0.35f, 0.4f));
        // best scores on the ground, on both sides of the buttons: Easy + Medium on the left, Hard on the right
        TMP_Text bestText = CreateBestScoresBox(mainPanel.transform, "BestScoresBox", -640f);
        TMP_Text bestHardText = CreateBestScoresBox(mainPanel.transform, "BestScoresHardBox", 640f);

        // Hard time panel
        GameObject hardPanel = CreateEmpty(root, "HardTimePanel");
        CreateText(hardPanel.transform, "Header", "HARD - choose your time limit", 54, new Vector2(0f, 160f), new Vector2(1200f, 80f), true);
        Button hard5 = CreateButton(hardPanel.transform, "Hard5Button", "5 MINUTES  -  12 enemies", new Vector2(0f, 50f), new Color(0.8f, 0.2f, 0.2f));
        Button hard6 = CreateButton(hardPanel.transform, "Hard6Button", "6 MINUTES  -  14 enemies", new Vector2(0f, -45f), new Color(0.7f, 0.15f, 0.25f));
        Button hard7 = CreateButton(hardPanel.transform, "Hard7Button", "7 MINUTES  -  15 enemies", new Vector2(0f, -140f), new Color(0.6f, 0.1f, 0.3f));
        Button hardBack = CreateButton(hardPanel.transform, "BackButton", "BACK", new Vector2(0f, -260f), new Color(0.35f, 0.35f, 0.4f));

        // How to play panel
        GameObject howPanel = CreateEmpty(root, "HowToPlayPanel");
        GameObject howBox = CreatePanel(howPanel.transform, "Box", new Vector2(1500f, 700f), new Vector2(0f, -110f));
        TMP_Text rules = CreateText(howBox.transform, "Rules", HowToPlayText, 28, new Vector2(0f, 40f), new Vector2(1420f, 600f), false);
        rules.alignment = TextAlignmentOptions.TopLeft;
        Button howBack = CreateButton(howBox.transform, "BackButton", "BACK", new Vector2(0f, -300f), new Color(0.35f, 0.35f, 0.4f));

        // Settings panel
        GameObject settingsPanel = CreateEmpty(root, "SettingsPanel");
        GameObject settingsBox = CreatePanel(settingsPanel.transform, "Box", new Vector2(900f, 560f), new Vector2(0f, -100f));
        CreateText(settingsBox.transform, "Header", "SETTINGS", 54, new Vector2(0f, 210f), new Vector2(800f, 80f), true);
        CreateText(settingsBox.transform, "MusicLabel", "Music", 36, new Vector2(-260f, 110f), new Vector2(250f, 60f), false);
        Slider musicSlider = CreateSlider(settingsBox.transform, "MusicSlider", new Vector2(120f, 110f));
        CreateText(settingsBox.transform, "SfxLabel", "Sound Effects", 36, new Vector2(-260f, 10f), new Vector2(300f, 60f), false);
        Slider sfxSlider = CreateSlider(settingsBox.transform, "SfxSlider", new Vector2(120f, 10f));
        Button resetScores = CreateButton(settingsBox.transform, "ResetScoresButton", "RESET BEST SCORES", new Vector2(0f, -100f), new Color(0.6f, 0.25f, 0.2f));
        Button settingsBack = CreateButton(settingsBox.transform, "BackButton", "BACK", new Vector2(0f, -210f), new Color(0.35f, 0.35f, 0.4f));

        MainMenu menu = managers.AddComponent<MainMenu>();
        SetRef(menu, "mainPanel", mainPanel);
        SetRef(menu, "hardTimePanel", hardPanel);
        SetRef(menu, "howToPlayPanel", howPanel);
        SetRef(menu, "settingsPanel", settingsPanel);
        SetRef(menu, "easy", LoadDifficulty("Easy"));
        SetRef(menu, "medium", LoadDifficulty("Medium"));
        SetRef(menu, "hard5Minutes", LoadDifficulty("Hard_5min"));
        SetRef(menu, "hard6Minutes", LoadDifficulty("Hard_6min"));
        SetRef(menu, "hard7Minutes", LoadDifficulty("Hard_7min"));
        SetRef(menu, "easyButton", easyButton);
        SetRef(menu, "mediumButton", mediumButton);
        SetRef(menu, "hardButton", hardButton);
        SetRef(menu, "howToPlayButton", howButton);
        SetRef(menu, "settingsButton", settingsButton);
        SetRef(menu, "quitButton", quitButton);
        SetRef(menu, "bestScoresText", bestText);
        SetRef(menu, "bestScoresHardText", bestHardText);
        SetRef(menu, "hard5Button", hard5);
        SetRef(menu, "hard6Button", hard6);
        SetRef(menu, "hard7Button", hard7);
        SetRef(menu, "musicSlider", musicSlider);
        SetRef(menu, "sfxSlider", sfxSlider);
        SetRef(menu, "resetScoresButton", resetScores);
        SetRef(menu, "resetScoresLabel", resetScores.GetComponentInChildren<TMP_Text>());
        SetRefArray(menu, "backButtons", new Object[] { hardBack, howBack, settingsBack });
        CreateSceneFader(root);

        SaveScene(SceneNames.MainMenu);
    }

    // A best-scores box anchored to the bottom of the screen (on the ground), every level on its own line.
    private static TMP_Text CreateBestScoresBox(Transform parent, string name, float x)
    {
        GameObject box = CreatePanel(parent, name, new Vector2(420f, 180f), new Vector2(x, 115f));
        Anchor(box.GetComponent<RectTransform>(), new Vector2(0.5f, 0f));
        box.GetComponent<Image>().color = new Color(PanelColor.r, PanelColor.g, PanelColor.b, 0.92f);
        TMP_Text text = CreateText(box.transform, "Text", "BEST SCORES", 28, Vector2.zero, new Vector2(390f, 165f), false);
        text.lineSpacing = 8f;
        return text;
    }

    private static void CreateShowcaseEnemy(Transform parent, string prefabName, float x, float facing)
    {
        GameObject enemy = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{prefabName}.prefab"), parent);
        enemy.transform.position = new Vector3(x, 0f, 0f);
        UtilityFunctions.FaceDirection(enemy.transform, facing);
        enemy.GetComponent<Enemy>().enabled = false;
        enemy.GetComponent<EnemyAttack>().enabled = false;
        enemy.transform.Find("HealthBar").gameObject.SetActive(false);
    }

    private const string HowToPlayText =
        "<b><color=#FFD633>GOAL</color></b>  Knock out every enemy to win.\n" +
        "<b><color=#FFD633>COINS = HEALTH</color></b>  Every coin adds its value to your health.\n" +
        "<b><color=#FFD633>FIGHTS</color></b>  The arena gate closes behind you. The enemy's health is a multiple of YOUR health " +
        "(x0.5 ... x3) - collect coins before you fight! Your punch takes 1/3 of your health from the enemy.\n" +
        "Enemy punches that knock you out:  Easy 4  -  Medium 3  -  Hard 2, +1 for every extra starting health you collected (up to double).\n" +
        "<b><color=#FFD633>WATCH THE \"!\"</color></b>  It means the enemy is about to punch and can't be stopped - jump away or step back!\n" +
        "<b><color=#FFD633>THE WALL</color></b>  A spiked wall chases you while you collect coins. If it catches you - game over.\n" +
        "<b>Easy</b> coins on the ground.  <b>Medium</b> most coins in the air - jump!  " +
        "<b>Hard</b> crates and spike bars, coins above and below them, and a 5 / 6 / 7 minute time limit.\n" +
        "<b><color=#FF5544>SPIKED STICKS</color></b>  On Medium (from the 1st enemy) and Hard (from the 5th): jump right over them to grab the coin - touch one and you are out!\n\n" +
        "<b><color=#FFD633>CONTROLS</color></b>   A / D  move     W  jump     S  duck     Left Mouse  punch     Esc  pause";

    // =====================================================================
    // Game scene
    // =====================================================================
    private static void BuildGameScene(Material particleMaterial)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Camera camera = CreateCamera();
        GameObject managers = new GameObject("Managers");
        GameObject environment = new GameObject("Environment");
        GameObject characters = new GameObject("Characters");

        CreateBackground(environment.transform, camera);
        GameObject ground = CreateGround(environment.transform, 100f);
        Transform levelRoot = new GameObject("Level").transform;
        levelRoot.SetParent(environment.transform);

        // Characters
        GameObject playerObject = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/Player.prefab"), characters.transform);
        playerObject.transform.position = Vector3.zero;
        Player player = playerObject.GetComponent<Player>();
        Health playerHealth = playerObject.GetComponent<Health>();

        ChasingWall wall = CreateChasingWall(characters.transform, player, particleMaterial);

        CameraController cameraController = camera.gameObject.AddComponent<CameraController>();
        SetRef(cameraController, "target", playerObject.transform);

        // Managers
        GameManager gameManager = managers.AddComponent<GameManager>();
        SetRef(gameManager, "defaultDifficulty", LoadDifficulty("Easy"));
        ScoreTracker scoreTracker = managers.AddComponent<ScoreTracker>();
        SetRef(scoreTracker, "playerHealth", playerHealth);
        GameTimer gameTimer = managers.AddComponent<GameTimer>();
        GameMusic gameMusic = managers.AddComponent<GameMusic>();
        managers.AddComponent<HitStop>();
        CoinCombo coinCombo = managers.AddComponent<CoinCombo>();
        SetRef(coinCombo, "playerHealth", playerHealth);

        EnemySpawner spawner = managers.AddComponent<EnemySpawner>();
        SerializedObject spawnerObject = new SerializedObject(spawner);
        SerializedProperty tiers = spawnerObject.FindProperty("tiers");
        (float max, string prefab)[] tierData = { (0.99f, "Enemy_Weak"), (1.5f, "Enemy_Normal"), (100f, "Enemy_Hero") };
        tiers.arraySize = tierData.Length;
        for (int i = 0; i < tierData.Length; i++)
        {
            SerializedProperty tier = tiers.GetArrayElementAtIndex(i);
            tier.FindPropertyRelative("maxMultiplier").floatValue = tierData[i].max;
            tier.FindPropertyRelative("prefab").objectReferenceValue = LoadEnemy(tierData[i].prefab);
        }
        spawnerObject.FindProperty("bossPrefab").objectReferenceValue = LoadEnemy("Enemy_Boss");
        spawnerObject.ApplyModifiedPropertiesWithoutUndo();

        FightController fightController = managers.AddComponent<FightController>();
        SetRef(fightController, "player", player);
        SetRef(fightController, "enemySpawner", spawner);
        SetRef(fightController, "cameraController", cameraController);
        SetRef(fightController, "chasingWall", wall);
        SetRef(gameMusic, "fightController", fightController);

        LevelBuilder levelBuilder = managers.AddComponent<LevelBuilder>();
        SetRef(levelBuilder, "player", player);
        SetRef(levelBuilder, "chasingWall", wall);
        SetRef(levelBuilder, "fightController", fightController);
        SetRef(levelBuilder, "groundRenderer", ground.GetComponent<SpriteRenderer>());
        SetRef(levelBuilder, "groundCollider", ground.GetComponent<BoxCollider2D>());
        SetRef(levelBuilder, "levelRoot", levelRoot);
        SetRef(levelBuilder, "coinPrefab", AssetDatabase.LoadAssetAtPath<Coin>($"{PrefabFolder}/Level/Coin.prefab"));
        SetRef(levelBuilder, "arenaPrefab", AssetDatabase.LoadAssetAtPath<FightArena>($"{PrefabFolder}/Level/Arena.prefab"));
        SetRef(levelBuilder, "cratePrefab", AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/Level/Crate.prefab"));
        SetRef(levelBuilder, "spikeBarPrefab", AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/Level/SpikeBar.prefab"));
        SetRef(levelBuilder, "hintPrefab", AssetDatabase.LoadAssetAtPath<HintTrigger>($"{PrefabFolder}/Level/HintTrigger.prefab"));
        SetRef(levelBuilder, "spikeStickPrefab", AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/Level/SpikeStick.prefab"));

        GameObject effects = new GameObject("EffectsManager");
        effects.transform.SetParent(managers.transform);
        ParticleSpawner coinParticles = CreateParticleSpawner(effects.transform, "CoinParticles", "CoinBurst");
        ParticleSpawner hitParticles = CreateParticleSpawner(effects.transform, "HitParticles", "HitSparks");
        EffectsManager effectsManager = effects.AddComponent<EffectsManager>();
        SetRef(effectsManager, "coinParticles", coinParticles);
        SetRef(effectsManager, "hitParticles", hitParticles);
        SetRef(effectsManager, "floatingTextPrefab", AssetDatabase.LoadAssetAtPath<FloatingText>($"{PrefabFolder}/Effects/FloatingText.prefab"));
        SetRef(effectsManager, "cameraController", cameraController);
        SetRef(effectsManager, "coinCombo", coinCombo);

        CreateAudioManager();   // a root object - DontDestroyOnLoad works only on root objects
        CreateEventSystem();

        BuildGameUI(playerHealth, scoreTracker, fightController, gameTimer, wall);
        SaveScene(SceneNames.Game);
    }

    private static Enemy LoadEnemy(string name) => AssetDatabase.LoadAssetAtPath<Enemy>($"{PrefabFolder}/{name}.prefab");

    private static ParticleSpawner CreateParticleSpawner(Transform parent, string name, string prefabName)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent);
        ParticleSpawner spawner = go.AddComponent<ParticleSpawner>();
        SetRef(spawner, "particlePrefab", AssetDatabase.LoadAssetAtPath<ParticleSystem>($"{PrefabFolder}/Effects/{prefabName}.prefab"));
        return spawner;
    }

    private static ChasingWall CreateChasingWall(Transform parent, Player player, Material particleMaterial)
    {
        GameObject wall = new GameObject("ChasingWall");
        wall.tag = Tags.ChasingWall;
        wall.transform.SetParent(parent);
        wall.transform.position = new Vector3(-14f, 0f, 0f);

        GameObject visual = CreateSprite("Visual", wall.transform, LoadSprite("SpikeWall"), SortWall);
        visual.transform.localPosition = new Vector3(-0.4f, -1f, 0f);

        Rigidbody2D rb = wall.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        BoxCollider2D trigger = wall.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(1.6f, 12f);
        trigger.offset = new Vector2(0f, 5f);

        // dark dust rising along the wall (looping particles)
        GameObject dust = new GameObject("Dust");
        dust.transform.SetParent(wall.transform, false);
        dust.transform.localPosition = new Vector3(0.5f, 0.3f, 0f);
        ParticleSystem particles = dust.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.35f, 0.1f, 0.3f, 0.7f), new Color(0.15f, 0.05f, 0.1f, 0.6f));
        main.gravityModifier = -0.2f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 18f;
        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.5f;
        SetFadeAndShrink(particles);
        SetParticleRenderer(dust, particleMaterial);

        ChasingWall chasingWall = wall.AddComponent<ChasingWall>();
        SetRef(chasingWall, "player", player.transform);
        return chasingWall;
    }

    private static void BuildGameUI(Health playerHealth, ScoreTracker scoreTracker, FightController fightController,
        GameTimer gameTimer, ChasingWall wall)
    {
        Canvas canvas = CreateCanvas("UI");
        Transform root = canvas.transform;

        // ----- HUD -----
        GameObject hud = CreateEmpty(root, "HUD");
        GameObject statsBox = CreatePanel(hud.transform, "StatsBox", new Vector2(460f, 190f), new Vector2(250f, -115f));
        Anchor(statsBox.GetComponent<RectTransform>(), new Vector2(0f, 1f));
        CreateIcon(statsBox.transform, "HeartIcon", LoadSprite("Heart"), new Vector2(-180f, 45f), 64f);
        GameObject barBack = CreatePanel(statsBox.transform, "HealthBarBack", new Vector2(330f, 50f), new Vector2(40f, 45f));
        barBack.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
        Image healthFill = CreateBarFill(barBack.transform, "HealthFill");
        TMP_Text healthText = CreateText(barBack.transform, "HealthText", "0", 34, Vector2.zero, new Vector2(330f, 50f), true);
        CreateIcon(statsBox.transform, "CoinIcon", LoadSprite("Coin_0"), new Vector2(-180f, -25f), 52f);
        TMP_Text coinsText = CreateText(statsBox.transform, "CoinsText", "0", 40, new Vector2(-20f, -25f), new Vector2(260f, 60f), true);
        coinsText.alignment = TextAlignmentOptions.Left;
        TMP_Text difficultyText = CreateText(statsBox.transform, "DifficultyText", "Easy", 28, new Vector2(120f, -25f), new Vector2(200f, 50f), false);
        difficultyText.alignment = TextAlignmentOptions.Right;

        TMP_Text stageText = CreateText(hud.transform, "StageText", "Defeated 0 / 7", 42, new Vector2(0f, -50f), new Vector2(700f, 60f), true);
        Anchor(stageText.rectTransform, new Vector2(0.5f, 1f));
        GameObject timerGroup = CreatePanel(hud.transform, "TimerGroup", new Vector2(220f, 70f), new Vector2(0f, -120f));
        Anchor(timerGroup.GetComponent<RectTransform>(), new Vector2(0.5f, 1f));
        TMP_Text timerText = CreateText(timerGroup.transform, "TimerText", "5:00", 50, Vector2.zero, new Vector2(220f, 70f), true);

        Button pauseButton = CreateButton(hud.transform, "PauseButton", "II", new Vector2(-70f, -60f), new Color(0.25f, 0.35f, 0.7f), new Vector2(90f, 90f));
        Anchor(pauseButton.GetComponent<RectTransform>(), new Vector2(1f, 1f));
        Button menuButton = CreateButton(hud.transform, "MenuButton", "MENU", new Vector2(-220f, -60f), new Color(0.35f, 0.35f, 0.4f), new Vector2(180f, 90f));
        Anchor(menuButton.GetComponent<RectTransform>(), new Vector2(1f, 1f));

        GameObject controlsBar = CreatePanel(hud.transform, "ControlsBar", new Vector2(1400f, 56f), new Vector2(0f, 40f));
        Anchor(controlsBar.GetComponent<RectTransform>(), new Vector2(0.5f, 0f));
        CreateText(controlsBar.transform, "ControlsText",
            "A / D  Move      W  Jump      S  Duck      Left Mouse  Punch      Esc  Pause      Watch out for the \"!\"",
            26, Vector2.zero, new Vector2(1380f, 56f), false);

        HUDController hudController = hud.AddComponent<HUDController>();
        SetRef(hudController, "playerHealth", playerHealth);
        SetRef(hudController, "scoreTracker", scoreTracker);
        SetRef(hudController, "fightController", fightController);
        SetRef(hudController, "gameTimer", gameTimer);
        SetRef(hudController, "healthText", healthText);
        SetRef(hudController, "healthFill", healthFill);
        SetRef(hudController, "coinsText", coinsText);
        SetRef(hudController, "stageText", stageText);
        SetRef(hudController, "timerText", timerText);
        SetRef(hudController, "difficultyText", difficultyText);
        SetRef(hudController, "timerGroup", timerGroup);
        SetRef(hudController, "pauseButton", pauseButton);
        SetRef(hudController, "menuButton", menuButton);

        // ----- Fight info: enemy name, health and damage of both sides -----
        GameObject fightInfo = CreateEmpty(root, "FightInfo");
        GameObject infoBox = CreatePanel(fightInfo.transform, "Panel", new Vector2(900f, 140f), new Vector2(0f, -240f));
        Anchor(infoBox.GetComponent<RectTransform>(), new Vector2(0.5f, 1f));
        TMP_Text enemyName = CreateText(infoBox.transform, "EnemyName", "Star Boy", 34, new Vector2(0f, 42f), new Vector2(860f, 46f), true);
        enemyName.color = new Color(1f, 0.55f, 0.35f);
        GameObject enemyBarBack = CreatePanel(infoBox.transform, "EnemyBarBack", new Vector2(600f, 38f), new Vector2(0f, 0f));
        enemyBarBack.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
        Image enemyFill = CreateBarFill(enemyBarBack.transform, "EnemyHealthFill");
        enemyFill.color = new Color(0.9f, 0.2f, 0.2f);
        TMP_Text enemyHealthText = CreateText(enemyBarBack.transform, "EnemyHealthText", "0 / 0", 28, Vector2.zero, new Vector2(600f, 38f), true);
        TMP_Text damageText = CreateText(infoBox.transform, "DamageText", "", 26, new Vector2(0f, -44f), new Vector2(880f, 40f), false);
        FightInfoPanel fightPanel = fightInfo.AddComponent<FightInfoPanel>();
        SetRef(fightPanel, "fightController", fightController);
        SetRef(fightPanel, "panel", infoBox);
        SetRef(fightPanel, "enemyNameText", enemyName);
        SetRef(fightPanel, "enemyHealthFill", enemyFill);
        SetRef(fightPanel, "enemyHealthText", enemyHealthText);
        SetRef(fightPanel, "damageText", damageText);

        // ----- Low health warning (red screen edges + heartbeat) -----
        GameObject danger = CreateFullScreen(root, "LowHealthWarning", Color.white);
        Image dangerImage = danger.GetComponent<Image>();
        dangerImage.sprite = LoadSprite("RedEdges");
        dangerImage.raycastTarget = false;
        CanvasGroup dangerGroup = danger.AddComponent<CanvasGroup>();
        dangerGroup.blocksRaycasts = false;
        LowHealthWarning lowHealth = danger.AddComponent<LowHealthWarning>();
        SetRef(lowHealth, "playerHealth", playerHealth);
        SetRef(lowHealth, "fightController", fightController);
        SetRef(lowHealth, "redEdges", dangerGroup);

        // ----- Tutorial hints -----
        GameObject hintBox = CreatePanel(root, "HintDisplay", new Vector2(1300f, 80f), new Vector2(0f, 150f));
        Anchor(hintBox.GetComponent<RectTransform>(), new Vector2(0.5f, 0f));
        CanvasGroup hintGroup = hintBox.AddComponent<CanvasGroup>();
        hintGroup.blocksRaycasts = false;
        TMP_Text hintText = CreateText(hintBox.transform, "HintText", "", 40, Vector2.zero, new Vector2(1280f, 80f), true);
        hintText.color = Gold;
        HintDisplay hintDisplay = hintBox.AddComponent<HintDisplay>();
        SetRef(hintDisplay, "group", hintGroup);
        SetRef(hintDisplay, "hintText", hintText);

        // ----- Wall warning -----
        GameObject warning = CreateEmpty(root, "WallWarning");
        RectTransform warningRect = warning.GetComponent<RectTransform>();
        Anchor(warningRect, new Vector2(0f, 0.5f));
        warningRect.anchoredPosition = new Vector2(90f, 0f);
        warningRect.sizeDelta = new Vector2(160f, 200f);
        CanvasGroup warningGroup = warning.AddComponent<CanvasGroup>();
        warningGroup.blocksRaycasts = false;
        CreateIcon(warning.transform, "Arrow", LoadSprite("WarningArrow"), new Vector2(0f, 20f), 120f);
        TMP_Text wallText = CreateText(warning.transform, "Text", "WALL!", 36, new Vector2(0f, -60f), new Vector2(160f, 50f), true);
        wallText.color = new Color(1f, 0.3f, 0.25f);
        WallWarning wallWarning = warning.AddComponent<WallWarning>();
        SetRef(wallWarning, "chasingWall", wall);
        SetRef(wallWarning, "warningGroup", warningGroup);

        // ----- Fight banner -----
        GameObject bannerObject = CreateEmpty(root, "FightBanner");
        TMP_Text bannerText = CreateText(bannerObject.transform, "BannerText", "FIGHT!", 96, new Vector2(0f, 20f), new Vector2(1400f, 260f), true);
        FightBanner banner = bannerObject.AddComponent<FightBanner>();
        SetRef(banner, "fightController", fightController);
        SetRef(banner, "bannerText", bannerText);

        // ----- Pause panel -----
        GameObject pauseRoot = CreateEmpty(root, "PauseMenu");
        GameObject pausePanel = CreateFullScreen(pauseRoot.transform, "PausePanel", new Color(0f, 0f, 0f, 0.7f));
        CreateText(pausePanel.transform, "Title", "PAUSED", 110, new Vector2(0f, 220f), new Vector2(900f, 150f), true);
        Button resumeButton = CreateButton(pausePanel.transform, "ResumeButton", "RESUME", new Vector2(0f, 40f), new Color(0.2f, 0.65f, 0.3f));
        Button restartButton = CreateButton(pausePanel.transform, "RestartButton", "RESTART", new Vector2(0f, -60f), new Color(0.9f, 0.55f, 0.1f));
        Button pauseMenuButton = CreateButton(pausePanel.transform, "MainMenuButton", "MAIN MENU", new Vector2(0f, -160f), new Color(0.35f, 0.35f, 0.4f));
        PauseMenu pauseMenu = pauseRoot.AddComponent<PauseMenu>();
        SetRef(pauseMenu, "pausePanel", pausePanel);
        SetRef(pauseMenu, "resumeButton", resumeButton);
        SetRef(pauseMenu, "restartButton", restartButton);
        SetRef(pauseMenu, "mainMenuButton", pauseMenuButton);

        // ----- Result panel -----
        GameObject resultRoot = CreateEmpty(root, "ResultScreen");
        GameObject resultPanel = CreateFullScreen(resultRoot.transform, "ResultPanel", new Color(0.05f, 0.02f, 0.1f, 0.85f));
        CanvasGroup resultGroup = resultPanel.AddComponent<CanvasGroup>();
        TMP_Text resultTitle = CreateText(resultPanel.transform, "Title", "VICTORY!", 120, new Vector2(0f, 300f), new Vector2(1200f, 160f), true);
        TMP_Text reasonText = CreateText(resultPanel.transform, "Reason", "", 44, new Vector2(0f, 190f), new Vector2(1400f, 70f), false);
        TMP_Text statsText = CreateText(resultPanel.transform, "Stats", "", 36, new Vector2(0f, 10f), new Vector2(1200f, 300f), false);
        Button playAgain = CreateButton(resultPanel.transform, "PlayAgainButton", "PLAY AGAIN", new Vector2(-240f, -260f), new Color(0.2f, 0.65f, 0.3f));
        Button resultMenu = CreateButton(resultPanel.transform, "MainMenuButton", "MAIN MENU", new Vector2(240f, -260f), new Color(0.35f, 0.35f, 0.4f));
        ResultScreen resultScreen = resultRoot.AddComponent<ResultScreen>();
        SetRef(resultScreen, "panel", resultGroup);
        SetRef(resultScreen, "titleText", resultTitle);
        SetRef(resultScreen, "reasonText", reasonText);
        SetRef(resultScreen, "statsText", statsText);
        SetRef(resultScreen, "playAgainButton", playAgain);
        SetRef(resultScreen, "mainMenuButton", resultMenu);
        SetRef(resultScreen, "scoreTracker", scoreTracker);
        SetRef(resultScreen, "fightController", fightController);

        CreateSceneFader(root);
    }

    // A black full-screen image above everything: fades in / out between scenes.
    private static void CreateSceneFader(Transform canvasRoot)
    {
        GameObject black = CreateFullScreen(canvasRoot, "SceneFader", Color.black);
        black.GetComponent<Image>().raycastTarget = false;
        CanvasGroup group = black.AddComponent<CanvasGroup>();
        SceneFader fader = black.AddComponent<SceneFader>();
        SetRef(fader, "blackScreen", group);
    }

    // =====================================================================
    // UI helpers
    // =====================================================================
    private static Canvas CreateCanvas(string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    // An empty full-screen RectTransform used as a group.
    private static GameObject CreateEmpty(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Stretch(go.GetComponent<RectTransform>());
        return go;
    }

    private static GameObject CreateFullScreen(Transform parent, string name, Color color)
    {
        GameObject go = CreateEmpty(parent, name);
        Image image = go.AddComponent<Image>();
        image.color = color;
        return go;
    }

    private static GameObject CreatePanel(Transform parent, string name, Vector2 size, Vector2 position)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        AddBackground(go);
        return go;
    }

    private static void AddBackground(GameObject go)
    {
        Image image = go.AddComponent<Image>();
        image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        image.type = Image.Type.Sliced;
        image.color = PanelColor;
        image.raycastTarget = false;
    }

    private static TMP_Text CreateText(Transform parent, string name, string content, float size, Vector2 position, Vector2 box, bool bold)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        text.text = content;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        if (bold)
        {
            text.fontStyle = FontStyles.Bold;
            Material outline = AssetDatabase.LoadAssetAtPath<Material>(OutlineMaterialPath);
            if (outline != null)
                text.fontSharedMaterial = outline;
        }

        RectTransform rect = text.rectTransform;
        rect.sizeDelta = box;
        rect.anchoredPosition = position;
        return text;
    }

    private static Button CreateButton(Transform parent, string name, string label, Vector2 position, Color color, Vector2? size = null)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = size ?? new Vector2(560f, 80f);
        rect.anchoredPosition = position;

        Image image = go.AddComponent<Image>();
        image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        image.type = Image.Type.Sliced;
        image.color = color;

        Button button = go.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f);
        colors.pressedColor = new Color(0.75f, 0.75f, 0.75f);
        button.colors = colors;
        go.AddComponent<ButtonClickSound>();

        TMP_Text text = CreateText(go.transform, "Label", label, 34, Vector2.zero, rect.sizeDelta, true);
        Stretch(text.rectTransform);
        return button;
    }

    private static Slider CreateSlider(Transform parent, string name, Vector2 position)
    {
        DefaultControls.Resources resources = new DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd")
        };

        GameObject go = DefaultControls.CreateSlider(resources);
        go.name = name;
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(400f, 30f);
        rect.anchoredPosition = position;

        Slider slider = go.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0.7f;
        return slider;
    }

    private static void CreateIcon(Transform parent, string name, Sprite sprite, Vector2 position, float size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        rect.sizeDelta = new Vector2(size, size);
        rect.anchoredPosition = position;
    }

    // A horizontal "Filled" image that stretches over its parent (fillAmount 1 = full).
    private static Image CreateBarFill(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Horizontal;
        image.fillOrigin = (int)Image.OriginHorizontal.Left;
        image.color = new Color(0.3f, 0.9f, 0.35f);
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        Stretch(rect);
        rect.offsetMin = new Vector2(4f, 4f);
        rect.offsetMax = new Vector2(-4f, -4f);
        return image;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    // Moves the anchors and pivot to one point (keeps the anchored position).
    private static void Anchor(RectTransform rect, Vector2 point)
    {
        Vector2 position = rect.anchoredPosition;
        rect.anchorMin = point;
        rect.anchorMax = point;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
    }

    // =====================================================================
    // General helpers
    // =====================================================================
    private static GameObject CreateSprite(string name, Transform parent, Sprite sprite, int order)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        return go;
    }

    private static T AddIfMissing<T>(GameObject go) where T : Component
    {
        T component = go.GetComponent<T>();
        return component != null ? component : go.AddComponent<T>();
    }

    private static void SavePrefab(GameObject go, string path)
    {
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
    }

    private static void SaveScene(string sceneName)
    {
        EnsureFolder(SceneFolder);
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), $"{SceneFolder}/{sceneName}.unity");
    }

    private static void SetBuildScenes()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene($"{SceneFolder}/{SceneNames.MainMenu}.unity", true),
            new EditorBuildSettingsScene($"{SceneFolder}/{SceneNames.Game}.unity", true)
        };

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>($"{SceneFolder}/SampleScene.unity") != null)
            AssetDatabase.DeleteAsset($"{SceneFolder}/SampleScene.unity");
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    // Serialized private fields are set through SerializedObject (like dragging in the Inspector).
    private static void SetRef(Object target, string field, Object value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty property = so.FindProperty(field);
        if (property == null)
        {
            Debug.LogError($"Builder: field '{field}' not found on {target.GetType().Name}.");
            return;
        }

        property.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetRefArray(Object target, string field, Object[] values)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty property = so.FindProperty(field);
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetString(Object target, string field, string value)
    {
        SerializedObject so = new SerializedObject(target);
        so.FindProperty(field).stringValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetFloat(Object target, string field, float value)
    {
        SerializedObject so = new SerializedObject(target);
        so.FindProperty(field).floatValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetInt(Object target, string field, int value)
    {
        SerializedObject so = new SerializedObject(target);
        so.FindProperty(field).intValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetBool(Object target, string field, bool value)
    {
        SerializedObject so = new SerializedObject(target);
        so.FindProperty(field).boolValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
