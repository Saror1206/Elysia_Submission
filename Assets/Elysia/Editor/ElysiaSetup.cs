using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using StarterAssets;
using Unity.Cinemachine;

public static class ElysiaSetup
{
    const string Scene = "Assets/Elysia/Scenes/EnchantedForest.unity";
    const string Arena = "Assets/Elysia/Arena/map.fbx";

    public static void Probe()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Arena);
        Debug.Log("ELYSIA arena prefab=" + (prefab ? prefab.name : "MISSING"));
        if (prefab)
        {
            var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                Debug.Log("ELYSIA arena mesh " + renderer.name + " bounds=" + renderer.bounds + " materials=" + string.Join(",", System.Array.ConvertAll(renderer.sharedMaterials, m => m ? m.name + ":" + m.shader.name : "null")));
            Object.DestroyImmediate(root);
        }
        var golem = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Mini Legion Rock Golem PBR HP Polyart/Meshes/Golem.fbx");
        Debug.Log("ELYSIA golem=" + (golem ? golem.name : "MISSING"));
        var scene = EditorSceneManager.OpenScene(Scene);
        foreach (var root in scene.GetRootGameObjects())
            Debug.Log("ELYSIA scene root " + root.name + " at " + root.transform.position);
    }

    public static void Integrate()
    {
        var scene = EditorSceneManager.OpenScene(Scene);
        var existing = GameObject.Find("Sara Arena");
        if (existing) Object.DestroyImmediate(existing);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Arena);
        if (!prefab) throw new System.Exception("Arena FBX was not imported");
        var arena = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        PrefabUtility.UnpackPrefabInstance(arena, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        arena.name = "Sara Arena";
        arena.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        arena.transform.localScale = Vector3.one;
        int colliders = 0;
        foreach (var filter in arena.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.name == "Ground" || filter.name == "Map_Walls" || filter.name.StartsWith("Gate_") || filter.name.StartsWith("GateDoor"))
            {
                var collider = filter.gameObject.GetComponent<MeshCollider>();
                if (collider == null) collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
                ++colliders;
            }
        }
        foreach (var root in scene.GetRootGameObjects())
            if (root.name == "Ground") Object.DestroyImmediate(root);

        var player = GameObject.Find("PlayerArmature");
        var guardian = GameObject.Find("Guardian");
        if (!player || !guardian) throw new System.Exception("Core gameplay objects are missing");
        player.transform.position = new Vector3(0, .1f, -12);
        guardian.transform.position = new Vector3(0, 1, 12);
        var points = new [] { new Vector3(9,1.5f,-8), new Vector3(-10,1.5f,-7), new Vector3(-12,1.5f,3), new Vector3(10,1.5f,5), new Vector3(0,1.5f,17) };
        var fragments = Object.FindObjectsByType<NewMonoBehaviourScript>(FindObjectsSortMode.None);
        System.Array.Sort(fragments, (a,b) => string.CompareOrdinal(a.name,b.name));
        if (fragments.Length != 5) throw new System.Exception("Expected exactly five energy fragments");
        for (int i = 0; i < fragments.Length; ++i) fragments[i].transform.position = points[i];

        // Keep the Guardian root and its existing serialized gameplay references.
        guardian.GetComponent<MeshRenderer>().enabled = false;
        var oldVisual = guardian.transform.Find("Rock Golem Visual");
        if (oldVisual) Object.DestroyImmediate(oldVisual.gameObject);
        var golemPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Mini Legion Rock Golem PBR HP Polyart/Meshes/Golem.fbx");
        var visual = (GameObject)PrefabUtility.InstantiatePrefab(golemPrefab, scene);
        visual.name = "Rock Golem Visual";
        visual.transform.SetParent(guardian.transform, false);
        visual.transform.localPosition = new Vector3(0,-1,0);
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale = Vector3.one;
        var golemRenderers = visual.GetComponentsInChildren<Renderer>(true);
        if (golemRenderers.Length == 0) throw new System.Exception("Golem model has no renderer");
        var golemBounds = golemRenderers[0].bounds;
        foreach (var renderer in golemRenderers) golemBounds.Encapsulate(renderer.bounds);
        visual.transform.localScale = Vector3.one * (2.8f / golemBounds.size.y);
        golemBounds = golemRenderers[0].bounds;
        foreach (var renderer in golemRenderers) golemBounds.Encapsulate(renderer.bounds);
        visual.transform.position += Vector3.up * (-golemBounds.min.y);
        var animator = visual.GetComponent<Animator>();
        if (animator == null) animator = visual.AddComponent<Animator>();
        animator.runtimeAnimatorController = MakeGolemController();
        animator.applyRootMotion = false;
        animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        var sourceMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Mini Legion Rock Golem PBR HP Polyart/Materials/PBR_Golem.mat");
        const string materialPath = "Assets/Elysia/Materials/Guardian_URP.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, materialPath);
        }
        material.SetTexture("_BaseMap", sourceMaterial.GetTexture("_MainTex"));
        material.SetTexture("_BumpMap", sourceMaterial.GetTexture("_BumpMap"));
        material.SetTexture("_MetallicGlossMap", sourceMaterial.GetTexture("_MetallicGlossMap"));
        material.SetTexture("_EmissionMap", sourceMaterial.GetTexture("_EmissionMap"));
        material.SetTexture("_OcclusionMap", sourceMaterial.GetTexture("_OcclusionMap"));
        material.EnableKeyword("_NORMALMAP");
        material.EnableKeyword("_EMISSION");
        EditorUtility.SetDirty(material);
        foreach (var renderer in visual.GetComponentsInChildren<Renderer>(true))
        {
            var materials = renderer.sharedMaterials;
            for (int i=0;i<materials.Length;i++) materials[i] = material;
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }
        var guardianAI = guardian.GetComponent<GuardianAI>();
        guardianAI.detectionRange = 32;
        var light = GameObject.Find("Directional Light").GetComponent<Light>();
        light.shadows = LightShadows.Soft;
        light.shadowStrength = .8f;
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(.13f,.22f,.21f);
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 35;
        RenderSettings.fogEndDistance = 110;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("ELYSIA INTEGRATED arenaRenderers=" + arena.GetComponentsInChildren<Renderer>(true).Length + " arenaColliders=" + colliders + " fragments=" + fragments.Length + " golemRenderers=" + visual.GetComponentsInChildren<Renderer>(true).Length);
    }

    static RuntimeAnimatorController MakeGolemController()
    {
        const string path = "Assets/Elysia/Animations/Guardian.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (controller) AssetDatabase.DeleteAsset(path);
        controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        var machine = controller.layers[0].stateMachine;
        string folder = "Assets/Mini Legion Rock Golem PBR HP Polyart/Animations/";
        foreach (var name in new [] { "Idle", "Walk", "Attack01", "GetHit", "Die" })
        {
            var state = machine.AddState(name);
            state.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(folder + name + ".anim");
            if (!state.motion) throw new System.Exception("Missing golem clip " + name);
            if (name == "Idle") machine.defaultState = state;
        }
        return controller;
    }

    public static void BuildWindows()
    {
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new [] { Scene },
            locationPathName = "Builds/Windows/Elysia.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        Debug.Log("ELYSIA BUILD " + report.summary.result + " errors=" + report.summary.totalErrors + " warnings=" + report.summary.totalWarnings);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            throw new System.Exception("Windows build failed");
    }

    public static void Validate()
    {
        var scene = EditorSceneManager.OpenScene(Scene);
        var arena = GameObject.Find("Sara Arena");
        var player = GameObject.Find("PlayerArmature");
        var guardian = GameObject.Find("Guardian");
        var ground = arena ? arena.GetComponentsInChildren<MeshCollider>(true) : new MeshCollider[0];
        var fragments = Object.FindObjectsByType<NewMonoBehaviourScript>(FindObjectsSortMode.None);
        Check(arena && ground.Length >= 2, "arena and colliders");
        Check(player && player.GetComponent<CharacterController>() && player.GetComponent("ThirdPersonController") && player.GetComponent("StarterAssetsInputs"), "player movement and input components");
        Check(guardian && guardian.GetComponent<GuardianAI>() && guardian.GetComponent<GuardianHealth>() && guardian.GetComponentInChildren<Animator>(), "guardian scripts and animation");
        Check(guardian.GetComponent<GuardianAI>().player == player.transform && player.GetComponent<PlayerCombat>().guardian == guardian.transform, "player and guardian targeting references");
        var guardianController = guardian.GetComponentInChildren<Animator>().runtimeAnimatorController as AnimatorController;
        Check(guardianController && guardianController.layers[0].stateMachine.states.Length >= 5, "guardian idle, walk, attack, hit, death clips");
        var golemMaterial = guardian.transform.Find("Rock Golem Visual").GetComponentInChildren<Renderer>().sharedMaterial;
        Check(golemMaterial && golemMaterial.shader.name == "Universal Render Pipeline/Lit" && golemMaterial.GetTexture("_BaseMap"), "golem URP texture");
        Check(RenderSettings.fog && GameObject.Find("Directional Light").GetComponent<Light>().shadows != LightShadows.None, "fog and shadows");
        Check(Camera.main && !Camera.main.orthographic, "perspective camera");
        Check(Camera.main.GetComponent("CinemachineBrain") && GameObject.Find("PlayerFollowCamera").GetComponent("CinemachineCamera"), "dynamic follow camera");
        Check(fragments.Length == 5, "five fragments");
        foreach (var fragment in fragments)
            Check(fragment.GetComponent<Collider>() && fragment.GetComponent<Collider>().isTrigger, "fragment trigger " + fragment.name);
        var floor = System.Array.Find(ground, x => x.name == "Ground");
        Check(floor, "arena floor collider");
        foreach (var point in new [] { player.transform.position, guardian.transform.position, fragments[0].transform.position, fragments[1].transform.position, fragments[2].transform.position, fragments[3].transform.position, fragments[4].transform.position })
            Check(floor.Raycast(new Ray(point + Vector3.up * 20, Vector3.down), out _, 50), "floor below " + point);
        var energy = player.GetComponent<PlayerEnergy>();
        var health = guardian.GetComponent<GuardianHealth>();
        Check(energy && energy.energyText && energy.objectiveText && health.healthBar && health.victoryPanel && health.playerEnergy == energy, "objective and guardian UI references");
        var originalHealth = health.guardianHealth;
        health.TakeDamage(20);
        Check(health.guardianHealth == originalHealth, "combat locked before collection");
        for (int i=0;i<5;i++) energy.AddEnergy();
        Check(energy.energy == 5 && energy.objectiveText.text.Contains("Defeat"), "five energy unlocks objective");
        health.TakeDamage(20);
        Check(health.guardianHealth == originalHealth - 20, "guardian receives unlocked damage");
        var playerHealth = player.GetComponent<PlayerHealth>();
        Check(playerHealth && playerHealth.healthBar && playerHealth.gameOverPanel, "player health UI references");
        var originalPlayerHealth = playerHealth.Health;
        playerHealth.TakeDamage(5);
        Check(playerHealth.Health == originalPlayerHealth - 5, "player receives damage");
        health.TakeDamage(1000);
        Check(health.victoryPanel.activeSelf && Time.timeScale == 0, "victory state");
        Check(health.victoryPanel.GetComponentInChildren<UnityEngine.UI.Button>(true).onClick.GetPersistentEventCount() > 0, "victory retry wiring");
        Time.timeScale = 1;
        playerHealth.TakeDamage(1000);
        Check(playerHealth.gameOverPanel.activeSelf && Time.timeScale == 0, "game over state");
        Check(playerHealth.gameOverPanel.GetComponentInChildren<UnityEngine.UI.Button>(true).onClick.GetPersistentEventCount() > 0, "retry button wiring");
        Time.timeScale = 1;
        Debug.Log("ELYSIA VALIDATED scene references, floor coverage, collection counter, combat lock, health, victory, game over, retry wiring");
        EditorSceneManager.OpenScene(Scene); // Discard test mutations.
    }

    static void Check(bool condition, string label)
    {
        if (!condition) throw new System.Exception("ELYSIA validation failed: " + label);
        Debug.Log("ELYSIA PASS " + label);
    }

    public static void DiagnosePlayer()
    {
        var scene = EditorSceneManager.OpenScene(Scene);
        var player = GameObject.Find("PlayerArmature");
        var input = player.GetComponent<PlayerInput>();
        var controller = player.GetComponent<ThirdPersonController>();
        Debug.Log("DIAG player active=" + player.activeInHierarchy + " position=" + player.transform.position + " tag=" + player.tag + " input=" + (input ? (input.actions ? input.actions.name : "NO ACTIONS") + " enabled=" + input.enabled + " map=" + input.defaultActionMap + " behavior=" + input.notificationBehavior : "MISSING") + " controller=" + controller.enabled + " charController=" + player.GetComponent<CharacterController>().enabled + " timeScale=" + Time.timeScale);
        foreach (var component in player.GetComponents<Component>()) Debug.Log("DIAG player component " + (component ? component.GetType().FullName : "MISSING"));
        foreach (var animator in player.GetComponentsInChildren<Animator>(true)) Debug.Log("DIAG player animator " + Path(animator.transform) + " active=" + animator.gameObject.activeInHierarchy + " enabled=" + animator.enabled + " controller=" + (animator.runtimeAnimatorController ? animator.runtimeAnimatorController.name : "MISSING"));
        foreach (var renderer in player.GetComponentsInChildren<Renderer>(true)) Debug.Log("DIAG player renderer " + Path(renderer.transform) + " active=" + renderer.gameObject.activeInHierarchy + " enabled=" + renderer.enabled + " bounds=" + renderer.bounds);
        foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Debug.Log("DIAG camera " + Path(camera.transform) + " active=" + camera.gameObject.activeInHierarchy + " enabled=" + camera.enabled + " tag=" + camera.tag);
        var arena = GameObject.Find("Sara Arena");
        foreach (var renderer in arena.GetComponentsInChildren<Renderer>(true))
            if (renderer.name == "Guardian_Hero" || renderer.GetComponent<Camera>()) Debug.Log("DIAG arena unwanted " + Path(renderer.transform) + " enabled=" + renderer.enabled);
        var visual = player.transform.Find("base_mesh");
        Debug.Log("DIAG assassin visual=" + (visual ? Path(visual) + " active=" + visual.gameObject.activeInHierarchy : "MISSING"));
        if (visual) foreach (var component in visual.GetComponents<Component>()) Debug.Log("DIAG assassin component " + (component ? component.GetType().FullName : "MISSING"));
        var inactiveModel = player.transform.Find("base_mesh_1_set_1");
        if (inactiveModel)
        {
            var assAnimator = inactiveModel.GetComponent<Animator>();
            Debug.Log("DIAG inactive assassin animator avatar=" + (assAnimator && assAnimator.avatar ? assAnimator.avatar.name : "MISSING") + " controller=" + (assAnimator && assAnimator.runtimeAnimatorController ? assAnimator.runtimeAnimatorController.name : "MISSING"));
        }
    }

    public static void RepairGameplay()
    {
        var scene = EditorSceneManager.OpenScene(Scene);
        var arena = GameObject.Find("Sara Arena");
        var player = GameObject.Find("PlayerArmature");
        if (!arena || !player) throw new System.Exception("Scene is missing arena or player");
        // Sara's environment includes a demonstration hero and camera. Preserve the meshes but hide the demo objects.
        var placeholder = arena.transform.Find("Guardian_Hero");
        if (placeholder) placeholder.gameObject.SetActive(false);
        int arenaCameras = 0;
        foreach (var camera in arena.GetComponentsInChildren<Camera>(true))
        {
            camera.gameObject.SetActive(false);
            arenaCameras++;
        }
        var visual = player.transform.Find("base_mesh");
        var model = player.transform.Find("base_mesh_1_set_1");
        if (!visual || !model || !model.GetComponent<Animator>() || !model.GetComponent<Animator>().avatar)
            throw new System.Exception("Medieval Assassin Girl rig is missing");
        visual.gameObject.SetActive(true);
        model.gameObject.SetActive(false);
        var animator = visual.GetComponent<Animator>();
        if (!animator) animator = visual.gameObject.AddComponent<Animator>();
        animator.avatar = model.GetComponent<Animator>().avatar;
        animator.runtimeAnimatorController = MakeAssassinController();
        animator.applyRootMotion = false;
        var driver = visual.GetComponent<ElysiaPlayerVisual>();
        if (!driver) driver = visual.gameObject.AddComponent<ElysiaPlayerVisual>();
        driver.input = player.GetComponent<StarterAssetsInputs>();
        driver.characterController = player.GetComponent<CharacterController>();
        var playerInput = player.GetComponent<PlayerInput>();
        playerInput.enabled = true;
        playerInput.defaultActionMap = "Player";
        player.GetComponent<ThirdPersonController>().enabled = true;
        player.GetComponent<CharacterController>().enabled = true;
        var target = player.GetComponent<ThirdPersonController>().CinemachineCameraTarget;
        var follow = GameObject.Find("PlayerFollowCamera").GetComponent<CinemachineCamera>();
        follow.Follow = target.transform;
        var mainCamera = GameObject.Find("MainCamera").GetComponent<Camera>();
        mainCamera.enabled = true;
        mainCamera.gameObject.tag = "MainCamera";
        mainCamera.GetComponent<AudioListener>().enabled = true;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("ELYSIA REPAIRED arenaCameras=" + arenaCameras + " placeholderHidden=" + !placeholder.gameObject.activeSelf + " assassinAvatar=" + animator.avatar.name + " playerInput=" + playerInput.actions.name);
    }

    public static void AuditScene()
    {
        var scene = EditorSceneManager.OpenScene(Scene);
        int objects = 0, missingScripts = 0;
        foreach (var root in scene.GetRootGameObjects())
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
            {
                objects++;
                int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject);
                if (missing > 0) Debug.LogError("ELYSIA missing script: " + Path(transform) + " count=" + missing);
                missingScripts += missing;
            }
        if (missingScripts > 0) throw new System.Exception("Scene contains " + missingScripts + " missing scripts");
        Debug.Log("ELYSIA AUDIT objects=" + objects + " missingScripts=0");
    }

    static RuntimeAnimatorController MakeAssassinController()
    {
        const string path = "Assets/Elysia/Animations/AssassinVisual.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (controller) return controller;
        controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        var source = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Medieval_Assassin_Girl/assassin_Animator Controller 1.controller");
        var attacks = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Starter Assets/Runtime/ThirdPersonController/Character/Animations/StarterAssetsThirdPerson.controller");
        string[] sourceNames = { "assassin_idle_1", "assassin_Walk", "assassin_run", "assassin_Jump", "Attack" };
        string[] stateNames = { "Idle", "Walk", "Run", "Jump", "Attack" };
        for (int i = 0; i < stateNames.Length; i++)
        {
            var machine = i == 4 ? attacks.layers[0].stateMachine : source.layers[0].stateMachine;
            Motion motion = null;
            foreach (var child in machine.states)
                if (child.state.name == sourceNames[i]) motion = child.state.motion;
            if (!motion) throw new System.Exception("Missing Assassin animation " + sourceNames[i]);
            var state = controller.layers[0].stateMachine.AddState(stateNames[i]);
            state.motion = motion;
            if (i == 0) controller.layers[0].stateMachine.defaultState = state;
            if (i == 4) state.speed = 3;
        }
        return controller;
    }

    static string Path(Transform transform)
    {
        string path = transform.name;
        while (transform.parent) { transform = transform.parent; path = transform.name + "/" + path; }
        return path;
    }
}
