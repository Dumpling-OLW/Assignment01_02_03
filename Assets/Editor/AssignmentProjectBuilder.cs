using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class AssignmentProjectBuilder
{
    public const string ScenePath = "Assets/Scenes/Assignment01_TargetShooting.unity";
    public const string ProjectilePath = "Assets/Prefabs/Projectile.prefab";
    public const string TargetPath = "Assets/Prefabs/Target.prefab";

    public static void BuildAndVerify()
    {
        Build();
        AssignmentVerification.RunAll();
        Selection.objects = new UnityEngine.Object[0];
        Debug.Log("ASSIGNMENT01_BUILD_AND_CHECKS_PASSED");
    }

    public static void BuildVerifyAndRender()
    {
        BuildAndVerify();
        RenderPreview();
        Selection.objects = new UnityEngine.Object[0];
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }

    public static void Build()
    {
        foreach (string directory in new[] { "Assets/Scenes", "Assets/Prefabs", "Assets/Materials" })
            Directory.CreateDirectory(directory);
        AssetDatabase.Refresh();
        ConfigureLayers();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Material groundMaterial = MaterialAsset("Ground", new Color(0.20f, 0.28f, 0.32f));
        Material cannonMaterial = MaterialAsset("Cannon", new Color(0.12f, 0.48f, 0.70f));
        Material barrelMaterial = MaterialAsset("Barrel", new Color(0.28f, 0.34f, 0.40f));
        Material targetMaterial = MaterialAsset("Target", new Color(1f, 0.35f, 0.10f));
        Material coreMaterial = MaterialAsset("Projectile", new Color(1f, 0.83f, 0.24f));
        Material trajectoryMaterial = MaterialAsset("Trajectory", Color.white, "Sprites/Default");

        GameObject projectile = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        projectile.name = "Projectile";
        projectile.layer = 9;
        projectile.GetComponent<Renderer>().sharedMaterial = coreMaterial;
        projectile.AddComponent<Rigidbody>();
        projectile.AddComponent<QuadraticDrag>();
        projectile.AddComponent<Projectile>();
        GameObject projectilePrefab = PrefabUtility.SaveAsPrefabAsset(projectile, ProjectilePath);
        UnityEngine.Object.DestroyImmediate(projectile);

        GameObject target = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        target.name = "Target";
        target.layer = 10;
        target.GetComponent<Renderer>().sharedMaterial = targetMaterial;
        Rigidbody targetBody = target.AddComponent<Rigidbody>();
        targetBody.useGravity = false;
        target.AddComponent<Target>();
        GameObject targetPrefab = PrefabUtility.SaveAsPrefabAsset(target, TargetPath);
        UnityEngine.Object.DestroyImmediate(target);

        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.layer = 11;
        ground.transform.position = new Vector3(0, 0, 5);
        ground.transform.localScale = new Vector3(30, 1, 30);
        ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;

        GameObject cannonRoot = new GameObject("CannonRoot");
        cannonRoot.layer = 8;
        cannonRoot.transform.position = new Vector3(0, 0, -14);
        Visual(cannonRoot.transform, "Base", PrimitiveType.Cube,
            new Vector3(0, 0.2f, 0), new Vector3(2.2f, 0.4f, 2.2f), Vector3.zero, cannonMaterial);
        Visual(cannonRoot.transform, "Pedestal", PrimitiveType.Cylinder,
            new Vector3(0, 0.5f, 0), new Vector3(1.2f, 0.3f, 1.2f), Vector3.zero, barrelMaterial);
        Transform barrelPivot = new GameObject("BarrelPivot").transform;
        barrelPivot.SetParent(cannonRoot.transform, false);
        barrelPivot.localPosition = new Vector3(0, 0.8f, 0);
        Visual(barrelPivot, "Barrel", PrimitiveType.Cylinder,
            new Vector3(0, 0, 0.9f), new Vector3(0.38f, 0.9f, 0.38f), new Vector3(90, 0, 0), barrelMaterial);

        Transform muzzle = new GameObject("Muzzle").transform;
        muzzle.SetParent(cannonRoot.transform, false);
        muzzle.localPosition = new Vector3(0, 1.70f, 1.43f);
        // Forward горизонтален, up направлен вверх, как у LaunchPoint в справке.
        muzzle.localRotation = Quaternion.identity;

        LineRenderer line = cannonRoot.AddComponent<LineRenderer>();
        line.sharedMaterial = trajectoryMaterial;
        line.startColor = new Color(0.25f, 1f, 0.6f);
        line.endColor = line.startColor;
        line.startWidth = line.endWidth = 0.02f;
        TrajectoryRenderer trajectory = cannonRoot.AddComponent<TrajectoryRenderer>();
        Integer(trajectory, "_collisionMask", (1 << 10) | (1 << 11));
        Number(trajectory, "_timeStep", Time.fixedDeltaTime);
        CannonController cannon = cannonRoot.AddComponent<CannonController>();
        Reference(cannon, "_muzzle", muzzle);
        Reference(cannon, "_barrelPivot", barrelPivot);
        Reference(cannon, "_projectilePrefab", projectilePrefab);

        GameObject targetsRoot = new GameObject("TargetSpawner");
        targetsRoot.transform.position = new Vector3(0, 5, 10);
        TargetSpawner spawner = targetsRoot.AddComponent<TargetSpawner>();
        Reference(spawner, "_targetPrefab", targetPrefab);

        ShootingStats statistics = new GameObject("Shooting Statistics").AddComponent<ShootingStats>();
        Reference(statistics, "_cannon", cannon);
        Reference(statistics, "_spawner", spawner);
        Reference(cannon, "_statistics", statistics);

        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.AddComponent<Camera>();
        cameraObject.AddComponent<AudioListener>();
        camera.transform.SetParent(cannonRoot.transform, false);
        camera.transform.localPosition = new Vector3(1.8f, 4f, -9);
        camera.transform.LookAt(cannonRoot.transform.TransformPoint(new Vector3(0, 2.5f, 18)));
        camera.orthographic = false;
        camera.fieldOfView = 60;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 180;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.05f, 0.08f, 0.13f);

        Light light = new GameObject("Directional Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(50, -35, 0);
        light.intensity = 1.2f;
        light.shadows = LightShadows.Soft;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.65f);

        InvokeAwake(trajectory);
        InvokeAwake(cannon);
        Physics.SyncTransforms();
        trajectory.DrawWithAirEuler(muzzle.position, cannon.InitialVelocity);

        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath);
        // Повторная сборка первой практики сохраняет остальные сцены проекта.
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        EditorBuildSettingsScene entry = scenes.Find(scene => scene.path == ScenePath);
        if (entry == null) scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        else entry.enabled = true;
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("ASSIGNMENT01_SCENE_CREATED: " + ScenePath);
    }

    // Не управляет экраном: рендерит камеру в текстуру из фонового Unity с графическим устройством.
    public static void RenderPreview()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var randomState = UnityEngine.Random.state;
        UnityEngine.Random.InitState(22);
        TargetSpawner spawner = UnityEngine.Object.FindFirstObjectByType<TargetSpawner>();
        for (int i = 0; i < 8; i++) spawner.SpawnTarget();
        CannonController cannon = UnityEngine.Object.FindFirstObjectByType<CannonController>();
        InvokeAwake(cannon.GetComponent<TrajectoryRenderer>());
        InvokeAwake(cannon);
        Physics.SyncTransforms();
        cannon.GetComponent<TrajectoryRenderer>().DrawWithAirEuler(cannon.Muzzle.position, cannon.InitialVelocity);
        Camera camera = Camera.main;
        var render = new RenderTexture(1600, 1000, 24) { antiAliasing = 4 };
        camera.targetTexture = render;
        camera.Render();
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = render;
        var image = new Texture2D(1600, 1000, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1600, 1000), 0, 0);
        image.Apply();
        string directory = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Verification");
        Directory.CreateDirectory(directory);
        File.WriteAllBytes(Path.Combine(directory, "ScenePreview.png"), image.EncodeToPNG());
        camera.targetTexture = null;
        RenderTexture.active = previous;
        UnityEngine.Object.DestroyImmediate(image);
        UnityEngine.Object.DestroyImmediate(render);
        UnityEngine.Random.state = randomState;
        Debug.Log("ASSIGNMENT01_PREVIEW_RENDERED");
    }

    private static Material MaterialAsset(string name, Color color, string shader = "Standard")
    {
        string path = "Assets/Materials/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = color;
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.1f);
        return material;
    }

    private static void Visual(Transform parent, string name, PrimitiveType type, Vector3 position,
        Vector3 scale, Vector3 rotation, Material material)
    {
        GameObject visual = GameObject.CreatePrimitive(type);
        visual.name = name;
        visual.layer = 8;
        visual.transform.SetParent(parent, false);
        visual.transform.localPosition = position;
        visual.transform.localScale = scale;
        visual.transform.localEulerAngles = rotation;
        visual.GetComponent<Renderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(visual.GetComponent<Collider>());
    }

    private static void ConfigureLayers()
    {
        var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tags.FindProperty("layers");
        foreach (var pair in new[] { (8, "Cannon"), (9, "Projectile"), (10, "Target"), (11, "Environment") })
            layers.GetArrayElementAtIndex(pair.Item1).stringValue = pair.Item2;
        tags.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void Reference(UnityEngine.Object target, string name, UnityEngine.Object value)
    {
        var serialized = new SerializedObject(target);
        serialized.FindProperty(name).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void Number(UnityEngine.Object target, string name, float value)
    {
        var serialized = new SerializedObject(target);
        serialized.FindProperty(name).floatValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void Integer(UnityEngine.Object target, string name, int value)
    {
        var serialized = new SerializedObject(target);
        serialized.FindProperty(name).intValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void InvokeAwake(MonoBehaviour target)
    {
        target.GetType().GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
    }
}
