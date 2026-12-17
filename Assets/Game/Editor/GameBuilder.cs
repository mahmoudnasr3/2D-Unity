using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Sets up TopDownWorld and PlatformerWorld as finished games (health, sound, animations)
/// and builds each one as its own Windows game.
/// Menu: Game > 1. Set Up Both Scenes,  Game > 2. Build Both Scenes.
/// Command line: -executeMethod GameBuilder.SetupAndBuild
/// </summary>
public static class GameBuilder
{
    const string Root = "Assets/Game";
    const string Frames = Root + "/Art/Frames";
    const string UI = Root + "/Art/UI";
    const string Audio = Root + "/Audio";
    const string AnimDir = Root + "/Animations";
    const string PrefabDir = Root + "/Prefabs";
    const string PhysicsDir = Root + "/Physics";
    const string Pack = "Assets/Pixel Adventure 1/Assets";

    public const string TopDownScene = "Assets/Scenes/TopDownWorld.unity";
    public const string PlatformerScene = "Assets/Scenes/PlatformerWorld.unity";

    // ------------------------------------------------------------------ entry points

    public static void SetupAndBuild()
    {
        SetupScenes();
        BuildBoth();
    }

    [MenuItem("Game/1. Set Up Both Scenes")]
    public static void SetupScenes()
    {
        ImportArt();
        var anims = BuildAnimations();
        SetupTopDown(anims);
        SetupPlatformer(anims);
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(TopDownScene, true),
            new EditorBuildSettingsScene(PlatformerScene, true),
        };
        AssetDatabase.SaveAssets();
        Debug.Log("[GameBuilder] Scenes set up.");
    }

    [MenuItem("Game/2. Build Both Scenes")]
    public static void BuildBoth()
    {
        string oldName = PlayerSettings.productName;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        try
        {
            BuildOne(TopDownScene, "TopDownWorld", "Top-Down World");
            BuildOne(PlatformerScene, "PlatformerWorld", "Platformer World");
        }
        finally
        {
            PlayerSettings.productName = oldName;
            AssetDatabase.SaveAssets();
        }
    }

    static void BuildOne(string scene, string folder, string title)
    {
        PlayerSettings.productName = title;
        var options = new BuildPlayerOptions
        {
            scenes = new[] { scene },
            locationPathName = $"Builds/{folder}/{folder}.exe",
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log($"[GameBuilder] Build {folder}: {report.summary.result}, {report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalErrors} errors");
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception($"Build of {folder} failed: {report.summary.result}");
    }

    // ------------------------------------------------------------------ art import

    static void ImportArt()
    {
        AssetDatabase.Refresh();
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Art" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) continue;
            bool isUI = path.StartsWith(UI);
            if (ti.textureType == TextureImporterType.Sprite && ti.spriteImportMode == SpriteImportMode.Single &&
                Mathf.Approximately(ti.spritePixelsPerUnit, 100) && ti.filterMode == FilterMode.Point &&
                ti.textureCompression == TextureImporterCompression.Uncompressed && !ti.mipmapEnabled)
                continue;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 100;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = isUI ? TextureWrapMode.Clamp : ti.wrapMode;
            ti.SaveAndReimport();
        }
    }

    static Sprite[] FramesOf(string name)
    {
        string dir = $"{Frames}/{name}";
        var sprites = Directory.GetFiles(dir, "*.png").OrderBy(p => p)
            .Select(p => AssetDatabase.LoadAssetAtPath<Sprite>(p.Replace('\\', '/')))
            .Where(s => s != null).ToArray();
        if (sprites.Length == 0) throw new System.Exception("No frames in " + dir);
        return sprites;
    }

    static Sprite PackSprite(string relPath)
    {
        string path = $"{Pack}/{relPath}";
        Sprite s = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        if (s == null) throw new System.Exception("No sprite at " + path);
        return s;
    }

    // ------------------------------------------------------------------ animations

    class Anims
    {
        public RuntimeAnimatorController frogPlatformer, frogTopDown, mask, virtualGuy, pinkMan,
            apple, cherries, saw, spikeHead, trampoline, trophy;
    }

    static AnimationClip Clip(string name, Sprite[] frames, float fps, bool loop)
    {
        var clip = new AnimationClip { frameRate = fps, name = name };
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        var keys = new ObjectReferenceKeyframe[frames.Length + 1];
        for (int i = 0; i < frames.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
        keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / fps, value = frames[frames.Length - 1] };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        string path = $"{AnimDir}/Clips/{name}.anim";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    /// <summary>Controller whose states are played by name from code. First state is the default.
    /// returnTo: one-shot states that go back to the first state when finished.</summary>
    static AnimatorController Controller(string name, (string state, AnimationClip clip)[] states, params string[] returnToDefault)
    {
        string path = $"{AnimDir}/{name}.controller";
        AssetDatabase.DeleteAsset(path);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        var sm = ctrl.layers[0].stateMachine;
        var created = new Dictionary<string, AnimatorState>();
        foreach (var (state, clip) in states)
        {
            var st = sm.AddState(state);
            st.motion = clip;
            st.writeDefaultValues = false;
            created[state] = st;
        }
        sm.defaultState = created[states[0].state];
        foreach (string s in returnToDefault)
        {
            var t = created[s].AddTransition(sm.defaultState);
            t.hasExitTime = true;
            t.exitTime = 1f;
            t.duration = 0f;
        }
        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    static Anims BuildAnimations()
    {
        Directory.CreateDirectory($"{AnimDir}/Clips");
        AssetDatabase.Refresh();

        // player (Ninja Frog)
        var idle = Clip("Frog_Idle", FramesOf("Frog_Idle"), 20, true);
        var run = Clip("Frog_Run", FramesOf("Frog_Run"), 20, true);
        var jump = Clip("Frog_Jump", FramesOf("Frog_Jump"), 10, true);
        var fall = Clip("Frog_Fall", FramesOf("Frog_Fall"), 10, true);
        var dbl = Clip("Frog_DoubleJump", FramesOf("Frog_DoubleJump"), 20, true);
        var hit = Clip("Frog_Hit", FramesOf("Frog_Hit"), 20, true);

        var a = new Anims();
        a.frogPlatformer = Controller("Player_Platformer",
            new[] { ("Idle", idle), ("Run", run), ("Jump", jump), ("Fall", fall), ("DoubleJump", dbl), ("Hit", hit) });
        a.frogTopDown = Controller("Player_TopDown", new[] { ("Idle", idle), ("Run", run), ("Hit", hit) });

        // enemies
        a.mask = Controller("Enemy_MaskDude", new[] {
            ("Run", Clip("Mask_Run", FramesOf("Mask_Run"), 20, true)), ("Hit", Clip("Mask_Hit", FramesOf("Mask_Hit"), 20, true)) });
        a.virtualGuy = Controller("Enemy_VirtualGuy", new[] {
            ("Run", Clip("Virtual_Run", FramesOf("Virtual_Run"), 20, true)), ("Hit", Clip("Virtual_Hit", FramesOf("Virtual_Hit"), 20, true)) });
        a.pinkMan = Controller("Enemy_PinkMan", new[] {
            ("Run", Clip("Pink_Run", FramesOf("Pink_Run"), 20, true)), ("Hit", Clip("Pink_Hit", FramesOf("Pink_Hit"), 20, true)) });

        // fruit
        var collected = Clip("Fruit_Collected", FramesOf("Collected"), 20, false);
        a.apple = Controller("Fruit_Apple", new[] { ("Idle", Clip("Apple_Spin", FramesOf("Apple"), 20, true)), ("Collected", collected) });
        a.cherries = Controller("Fruit_Cherries", new[] { ("Idle", Clip("Cherries_Spin", FramesOf("Cherries"), 20, true)), ("Collected", collected) });

        // traps
        a.saw = Controller("Trap_Saw", new[] { ("Spin", Clip("Saw_Spin", FramesOf("Saw_On"), 16, true)) });

        Sprite headIdle = PackSprite("Traps/Spike Head/Idle.png");
        var blinkFrames = Enumerable.Repeat(headIdle, 16).Concat(FramesOf("SpikeHead_Blink")).ToArray();
        a.spikeHead = Controller("Trap_SpikeHead", new[] { ("Blink", Clip("SpikeHead_Blink", blinkFrames, 10, true)) });

        a.trampoline = Controller("Trap_Trampoline", new[] {
                ("Idle", Clip("Trampoline_Idle", new[] { PackSprite("Traps/Trampoline/Idle.png") }, 10, true)),
                ("Jump", Clip("Trampoline_Jump", FramesOf("Trampoline_Jump"), 20, false)) },
            "Jump");

        a.trophy = Controller("Goal_Trophy", new[] {
            ("Idle", Clip("Trophy_Idle", new[] { PackSprite("Items/Checkpoints/End/End (Idle).png") }, 10, true)),
            ("Pressed", Clip("Trophy_Pressed", FramesOf("Trophy_Pressed"), 15, false)) });

        AssetDatabase.SaveAssets();
        return a;
    }

    // ------------------------------------------------------------------ helpers

    static T GetOrAdd<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }

    static void Remove<T>(GameObject go) where T : Component
    {
        foreach (T c in go.GetComponents<T>()) Object.DestroyImmediate(c);
    }

    static List<GameObject> All(Scene scene) =>
        scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject).ToList();

    static GameObject Find(List<GameObject> all, string name)
    {
        GameObject go = all.FirstOrDefault(g => g.name == name);
        if (go == null) throw new System.Exception("Missing object: " + name);
        return go;
    }

    static void Animate(GameObject go, RuntimeAnimatorController ctrl)
    {
        Animator anim = GetOrAdd<Animator>(go);
        anim.runtimeAnimatorController = ctrl;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
    }

    static T Load<T>(string path) where T : Object
    {
        T a = AssetDatabase.LoadAssetAtPath<T>(path);
        if (a == null) throw new System.Exception("Missing asset: " + path);
        return a;
    }

    static void AddGameObjects(Scene scene, GameObject player, string title, WinRule rule, float killY, string controls)
    {
        GameObject old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Game");
        if (old != null) Object.DestroyImmediate(old);
        var game = new GameObject("Game");
        SceneManager.MoveGameObjectToScene(game, scene);

        var sb = game.AddComponent<SoundBank>();
        sb.jump = Load<AudioClip>($"{Audio}/Jump.wav");
        sb.pickup = Load<AudioClip>($"{Audio}/Pickup.wav");
        sb.hurt = Load<AudioClip>($"{Audio}/Hurt.wav");
        sb.death = Load<AudioClip>($"{Audio}/Death.wav");
        sb.shoot = Load<AudioClip>($"{Audio}/Shoot.wav");
        sb.enemyHit = Load<AudioClip>($"{Audio}/EnemyHit.wav");
        sb.enemyDeath = Load<AudioClip>($"{Audio}/EnemyDeath.wav");
        sb.stomp = Load<AudioClip>($"{Audio}/Stomp.wav");
        sb.bounce = Load<AudioClip>($"{Audio}/Bounce.wav");
        sb.win = Load<AudioClip>($"{Audio}/Win.wav");
        sb.music = Load<AudioClip>($"{Audio}/Music.wav");

        var gm = game.AddComponent<GameManager>();
        gm.levelTitle = title;
        gm.winRule = rule;
        gm.player = player.GetComponent<Health>();
        gm.killY = killY;
        gm.heartFull = Load<Texture2D>($"{UI}/Heart_Full.png");
        gm.heartEmpty = Load<Texture2D>($"{UI}/Heart_Empty.png");
        gm.controlsHint = controls;
    }

    static void SetupPlayerBody(GameObject player, float gravity)
    {
        Remove<ConstantForce2D>(player);
        Transform sensor = player.transform.Find("PickupSensor");
        if (sensor != null) Object.DestroyImmediate(sensor.gameObject);
        player.tag = "Player";

        var rb = player.GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = gravity;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.excludeLayers = 0;
        foreach (var c in player.GetComponents<Collider2D>()) c.excludeLayers = 0;
    }

    static void MakeCollectible(GameObject fruit, RuntimeAnimatorController ctrl)
    {
        Remove<Rigidbody2D>(fruit);
        fruit.layer = 0;
        foreach (var c in fruit.GetComponents<Collider2D>())
        {
            c.isTrigger = true;
            c.excludeLayers = 0;
        }
        GetOrAdd<Collectible>(fruit).heal = 1;
        Animate(fruit, ctrl);
    }

    static void Save(Scene scene)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new System.Exception("Could not save " + scene.path);
    }

    // ------------------------------------------------------------------ top-down scene

    static Bullet MakeBulletPrefab()
    {
        Directory.CreateDirectory(PrefabDir);
        var go = new GameObject("Bullet");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Load<Sprite>($"{UI}/Bullet.png");
        sr.sortingLayerName = "Player";
        sr.sortingOrder = 5;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.035f;
        go.AddComponent<Bullet>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/Bullet.prefab");
        Object.DestroyImmediate(go);
        return prefab.GetComponent<Bullet>();
    }

    static void SetupTopDown(Anims a)
    {
        Bullet bullet = MakeBulletPrefab();
        Scene scene = EditorSceneManager.OpenScene(TopDownScene, OpenSceneMode.Single);
        var all = All(scene);

        // camera: orthographic, whole room visible
        var cam = Find(all, "Main Camera").GetComponent<Camera>();
        cam.orthographic = true;
        GetOrAdd<CameraFit>(cam.gameObject).viewSize = new Vector2(11.2f, 5.4f);

        // player
        GameObject player = Find(all, "Player");
        SetupPlayerBody(player, 0f);
        player.GetComponent<Rigidbody2D>().linearDamping = 0.5f;
        var hp = GetOrAdd<Health>(player);
        hp.maxHealth = 5; hp.invincibleTime = 1f; hp.isPlayer = true;
        GetOrAdd<TopDownPlayer>(player).bulletPrefab = bullet;
        Animate(player, a.frogTopDown);
        all = All(scene); // the pickup sensor was deleted

        // fruit
        foreach (var go in all.Where(g => g.name.StartsWith("Apple")))
            MakeCollectible(go, a.apple);

        // enemies
        foreach (var go in all.Where(g => g.name.StartsWith("Enemy_")))
        {
            go.layer = 0;
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sortingLayerName = "Player";
            var rb = GetOrAdd<Rigidbody2D>(go);
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var col = GetOrAdd<CircleCollider2D>(go);
            col.radius = 0.11f;
            col.offset = new Vector2(0f, -0.04f);
            var h = GetOrAdd<Health>(go);
            h.maxHealth = 3; h.invincibleTime = 0.15f; h.isPlayer = false; h.destroyDelay = 0.5f;

            var brain = GetOrAdd<EnemyBrain>(go);
            brain.contactDamage = 1; brain.knockback = 3f; brain.knockUp = 0f; brain.stompable = false;
            if (go.name.StartsWith("Enemy_Runner"))
            {
                brain.move = EnemyMove.Chase; brain.speed = 0.9f; brain.chaseRange = 3.5f; brain.startDelay = 3f;
                Animate(go, a.mask);
            }
            else if (go.name.StartsWith("Enemy_Up_Down"))
            {
                brain.move = EnemyMove.PatrolVertical; brain.speed = 0.9f; brain.patrolDistance = 0.7f; brain.startDelay = 0.5f;
                Animate(go, a.virtualGuy);
            }
            else
            {
                brain.move = EnemyMove.Chase; brain.speed = 0.8f; brain.chaseRange = 2.5f; brain.startDelay = 1.5f;
                Animate(go, a.pinkMan);
            }
        }

        AddGameObjects(scene, player, "Top-Down World", WinRule.CollectAllAndDefeatAll, -100f,
            "Move: WASD / arrows   Shoot: left click (aims at mouse) or Space");
        Save(scene);
    }

    // ------------------------------------------------------------------ platformer scene

    static void SetupPlatformer(Anims a)
    {
        Directory.CreateDirectory(PhysicsDir);
        string matPath = $"{PhysicsDir}/Player_Controller.physicsMaterial2D";
        var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(matPath);
        if (mat == null)
        {
            mat = new PhysicsMaterial2D("Player_Controller") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(mat, matPath);
        }

        Scene scene = EditorSceneManager.OpenScene(PlatformerScene, OpenSceneMode.Single);
        var all = All(scene);

        var cam = Find(all, "Main Camera").GetComponent<Camera>();
        cam.orthographic = true;
        GetOrAdd<CameraFit>(cam.gameObject).viewSize = new Vector2(8.6f, 5.5f);

        // player
        GameObject player = Find(all, "Player");
        SetupPlayerBody(player, 1.6f);
        player.GetComponent<Collider2D>().sharedMaterial = mat;
        var hp = GetOrAdd<Health>(player);
        hp.maxHealth = 3; hp.invincibleTime = 1.2f; hp.isPlayer = true;
        GetOrAdd<PlatformerPlayer>(player);
        Animate(player, a.frogPlatformer);
        all = All(scene); // the pickup sensor was deleted

        // fruit
        foreach (var go in all.Where(g => g.name.StartsWith("Fruit")))
        {
            var sr = go.GetComponent<SpriteRenderer>();
            bool cherries = sr != null && sr.sprite != null && sr.sprite.texture.name.Contains("Cherries");
            MakeCollectible(go, cherries ? a.cherries : a.apple);
        }

        // walking enemy: stomp it, or get hurt from the side
        GameObject mask = Find(all, "MaskDude");
        var mh = GetOrAdd<Health>(mask);
        mh.maxHealth = 1; mh.invincibleTime = 0f; mh.isPlayer = false; mh.destroyDelay = 0.5f;
        var brain = GetOrAdd<EnemyBrain>(mask);
        brain.move = EnemyMove.None; brain.stompable = true; brain.stompBounce = 4.5f;
        brain.contactDamage = 1; brain.knockback = 2.5f; brain.knockUp = 2.5f;
        Animate(mask, a.mask);

        // hazards
        foreach (string name in new[] { "Saw", "Enemy_OrbitSaw", "Enemy_Pendulum (Spiked Ball)", "SpikeHead", "Spikes (static hazard)" })
        {
            var d = GetOrAdd<DamageOnContact>(Find(all, name));
            d.damage = 1; d.knockback = 2.5f; d.knockUp = name.StartsWith("Spikes") ? 3.5f : 2.5f;
        }
        Animate(Find(all, "Saw"), a.saw);
        Animate(Find(all, "Enemy_OrbitSaw"), a.saw);
        Animate(Find(all, "SpikeHead"), a.spikeHead);

        // trampoline
        GameObject tramp = Find(all, "Trampoline (bouncy material)");
        GetOrAdd<Trampoline>(tramp);
        Animate(tramp, a.trampoline);

        // goal
        GameObject trophy = all.FirstOrDefault(g => g.name.StartsWith("Goal_Trophy"))
                            ?? throw new System.Exception("Missing object: Goal_Trophy");
        trophy.name = "Goal_Trophy";
        var box = GetOrAdd<BoxCollider2D>(trophy);
        box.isTrigger = true;
        box.size = new Vector2(0.3f, 0.45f);
        box.offset = new Vector2(0f, -0.08f);
        GetOrAdd<Goal>(trophy);
        Animate(trophy, a.trophy);

        AddGameObjects(scene, player, "Platformer World", WinRule.ReachGoal, -3.5f,
            "Move: A/D / arrows   Jump: Space (again in the air = double jump)   Reach the trophy!");
        Save(scene);
    }
}
