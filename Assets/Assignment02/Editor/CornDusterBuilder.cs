using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

public static class CornDusterBuilder
{
    public const string Root = "Assets/Assignment02";
    public const string ScenePath = "Assets/Scenes/Assignment02_CornDuster.unity";
    public const string PrefabPath = Root + "/Prefabs/CornDuster.prefab";
    public const string InputPath = Root + "/Input/FlightControls.inputactions";

    public static void BuildAndVerify()
    {
        Build();
        VerifyExisting();
        Debug.Log("ASSIGNMENT02_BUILD_AND_CHECKS_PASSED");
    }

    public static void VerifyExisting()
    {
        CornDusterVerification.RunAll();
        AssignmentVerification.RunAll();
        Selection.objects = new UnityEngine.Object[0];
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Debug.Log("ASSIGNMENT02_EXISTING_SCENES_CHECKS_PASSED");
    }

    [MenuItem("Practices/Build assignment 2 (Corn Duster)")]
    public static void Build()
    {
        foreach (string dir in new[] { "/Materials", "/Prefabs", "/Input" })
            Directory.CreateDirectory(Root + dir);
        AssetDatabase.Refresh();
        InputActionAsset input = BuildInput();
        var yellow = Material("AirframeYellow", new Color(1f, 0.72f, 0.08f));
        var dark = Material("EngineAndWheels", new Color(0.1f, 0.14f, 0.17f));
        var glass = Material("CockpitBlue", new Color(0.12f, 0.42f, 0.58f));
        var red = Material("MarkingRed", new Color(0.78f, 0.12f, 0.08f));
        var grass = Material("Grass", new Color(0.32f, 0.46f, 0.19f));
        var field = Material("Corn", new Color(0.60f, 0.63f, 0.20f));
        var soil = Material("Earth", new Color(0.43f, 0.32f, 0.18f));
        var asphalt = Material("Runway", new Color(0.23f, 0.25f, 0.26f));
        var white = Material("RunwayPaint", new Color(0.95f, 0.92f, 0.75f));
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject plane = new GameObject("PlaneRoot");
        var body = plane.AddComponent<Rigidbody>();
        body.mass = 450f;
        body.linearDamping = 0.03f;
        body.angularDamping = 0.1f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.centerOfMass = new Vector3(0, -0.15f, 0);
        Shape("Fuselage", PrimitiveType.Capsule, plane.transform, new Vector3(0, 0, 0.2f), new Vector3(1.1f, 1.55f, 1.1f), yellow, true, new Vector3(90, 0, 0));
        Shape("TailBoom", PrimitiveType.Capsule, plane.transform, new Vector3(0, 0, -2f), new Vector3(0.42f, 1.15f, 0.42f), yellow, true, new Vector3(90, 0, 0));
        Shape("Cockpit", PrimitiveType.Sphere, plane.transform, new Vector3(0, 0.56f, -0.1f), new Vector3(0.75f, 0.75f, 1.2f), glass);
        Transform wings = Child("Wings", plane.transform, Vector3.zero);
        WingAerodynamics left = Wing("WingLeft", wings, -1, yellow, dark, red);
        WingAerodynamics right = Wing("WingRight", wings, 1, yellow, dark, red);
        Transform tail = Child("Tail", plane.transform, Vector3.zero);
        Transform horizontal = Child("Horizontal", tail, new Vector3(0, 0.25f, -3.3f));
        var pitch = horizontal.gameObject.AddComponent<TailAerodynamics>();
        Set(pitch, "_area", 2.4f);
        Shape("Stabilizer", PrimitiveType.Cube, horizontal, Vector3.zero, new Vector3(3f, 0.1f, 0.8f), yellow, true);
        Shape("ElevatorMarking", PrimitiveType.Cube, horizontal, new Vector3(0, 0.055f, -0.25f), new Vector3(2.8f, 0.012f, 0.22f), red);
        Transform vertical = Child("Vertical", tail, new Vector3(0, 0.9f, -3.3f));
        var yaw = vertical.gameObject.AddComponent<TailAerodynamics>();
        Set(yaw, "_vertical", true);
        Set(yaw, "_area", 1.6f);
        Shape("Fin", PrimitiveType.Cube, vertical, Vector3.zero, new Vector3(0.12f, 1.7f, 0.95f), yellow, true);
        Shape("RudderMarking", PrimitiveType.Cube, vertical, new Vector3(0, 0, -0.3f), new Vector3(0.125f, 1.65f, 0.22f), red);
        Transform engineObject = Child("Engine", plane.transform, new Vector3(0, 0.1f, 2.6f));
        var engine = engineObject.gameObject.AddComponent<Engine>();
        Shape("Cowling", PrimitiveType.Cylinder, engineObject, new Vector3(0, 0, -0.25f), new Vector3(0.9f, 0.35f, 0.9f), dark, false, new Vector3(90, 0, 0));
        Transform propeller = Child("Propeller", engineObject, new Vector3(0, 0, 0.16f));
        Shape("BladeA", PrimitiveType.Cube, propeller, Vector3.zero, new Vector3(0.12f, 2.2f, 0.06f), dark);
        Shape("BladeB", PrimitiveType.Cube, propeller, Vector3.zero, new Vector3(2.2f, 0.12f, 0.06f), dark);
        Shape("Spinner", PrimitiveType.Sphere, propeller, new Vector3(0, 0, 0.1f), Vector3.one * 0.28f, red);
        Set(engine, "_propeller", propeller);
        foreach (float side in new[] { -1f, 1f })
        {
            Shape("LandingStrut", PrimitiveType.Cube, plane.transform, new Vector3(side * 0.65f, -0.72f, 0.55f), new Vector3(0.08f, 1.2f, 0.08f), dark, false, new Vector3(0, 0, side * -30f));
            Shape("MainWheel", PrimitiveType.Cylinder, plane.transform, new Vector3(side, -1.15f, 0.55f), new Vector3(0.55f, 0.12f, 0.55f), dark, true, new Vector3(0, 0, 90));
        }
        Shape("TailWheel", PrimitiveType.Sphere, plane.transform, new Vector3(0, -0.4f, -3), Vector3.one * 0.22f, dark, true);

        var controller = plane.AddComponent<PlaneController>();
        Set(controller, "_inputActions", input);
        Set(controller, "_engine", engine);
        Set(controller, "_leftWing", left);
        Set(controller, "_rightWing", right);
        Set(controller, "_horizontalTail", pitch);
        Set(controller, "_verticalTail", yaw);
        var hud = Child("HUD", plane.transform, Vector3.zero).gameObject.AddComponent<PlaneHUD>();
        Set(hud, "_plane", controller);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(plane, PrefabPath);
        UnityEngine.Object.DestroyImmediate(plane);
        plane = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        plane.transform.position = new Vector3(0, 75, -200);

        Transform terrain = new GameObject("AirfieldAndCornFields").transform;
        Shape("Ground", PrimitiveType.Cube, terrain, new Vector3(0, -0.6f, 200), new Vector3(2400, 1, 2400), grass, true);
        Shape("Runway", PrimitiveType.Cube, terrain, new Vector3(0, -0.02f, 40), new Vector3(30, 0.12f, 700), asphalt, true);
        for (int z = -280; z <= 360; z += 40)
            Shape("Centerline", PrimitiveType.Cube, terrain, new Vector3(0, 0.05f, z), new Vector3(0.6f, 0.025f, 15), white);
        for (int x = -4; x <= 4; x += 2)
            Shape("Threshold", PrimitiveType.Cube, terrain, new Vector3(x * 2, 0.05f, -295), new Vector3(1, 0.025f, 12), white);
        for (int x = -3; x <= 3; x++)
            for (int z = -3; z <= 5; z++)
            {
                if (x == 0) continue;
                Material crop = ((x + z) & 1) == 0 ? field : soil;
                Shape("Field", PrimitiveType.Cube, terrain, new Vector3(x * 165, -0.07f, z * 165 + 100), new Vector3(153, 0.07f, 153), crop);
                for (int row = -3; row <= 3; row++)
                    Shape("CropRow", PrimitiveType.Cube, terrain, new Vector3(x * 165 + row * 18, -0.02f, z * 165 + 100), new Vector3(1.1f, 0.04f, 150), grass);
            }
        Shape("Hangar", PrimitiveType.Cube, terrain, new Vector3(65, 5, -220), new Vector3(30, 10, 25), dark, true);
        Shape("HangarDoor", PrimitiveType.Cube, terrain, new Vector3(65, 4, -232.6f), new Vector3(24, 8, 0.1f), glass);
        Shape("Roof", PrimitiveType.Cube, terrain, new Vector3(65, 10.2f, -220), new Vector3(32, 0.5f, 27), red);
        var light = new GameObject("Sun").AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.15f;
        light.shadows = LightShadows.Soft;
        light.transform.rotation = Quaternion.Euler(45, -30, 0);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.62f, 0.68f, 0.72f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.67f, 0.80f, 0.88f);
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 450;
        RenderSettings.fogEndDistance = 1800;
        var camera = new GameObject("Main Camera").AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = RenderSettings.fogColor;
        camera.nearClipPlane = 0.2f;
        camera.farClipPlane = 2500;
        camera.fieldOfView = 63;
        camera.transform.position = plane.transform.position + new Vector3(0, 4, -12);
        camera.transform.LookAt(plane.transform.position + new Vector3(0, 1.3f, 8));
        Set(camera.gameObject.AddComponent<PlaneFollowCamera>(), "_target", plane.transform);
        camera.gameObject.AddComponent<AudioListener>();
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
        var scenes = EditorBuildSettings.scenes.ToList();
        if (!scenes.Any(scene => scene.path == ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("ASSIGNMENT02_SCENE_CREATED: " + ScenePath);
    }

    private static InputActionAsset BuildInput()
    {
        var asset = ScriptableObject.CreateInstance<InputActionAsset>();
        asset.name = "FlightControls";
        InputActionMap map = asset.AddActionMap("Plane");
        Axis(map, "Pitch", "w", "s");
        map.FindAction("Pitch").AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/upArrow").With("Positive", "<Keyboard>/downArrow");
        Axis(map, "Roll", "a", "d");
        Axis(map, "Yaw", "q", "e");
        Axis(map, "Throttle", "leftCtrl", "leftShift");
        map.AddAction("Brake", InputActionType.Button, "<Keyboard>/space");
        map.AddAction("Reset", InputActionType.Button, "<Keyboard>/r");
        File.WriteAllText(InputPath, asset.ToJson());
        UnityEngine.Object.DestroyImmediate(asset);
        AssetDatabase.ImportAsset(InputPath, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
    }

    private static void Axis(InputActionMap map, string name, string negative, string positive)
    {
        map.AddAction(name, InputActionType.Value, expectedControlLayout: "Axis")
            .AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/" + negative).With("Positive", "<Keyboard>/" + positive);
    }

    private static WingAerodynamics Wing(string name, Transform parent, float side, Material yellow, Material dark, Material red)
    {
        Transform wing = Child(name, parent, new Vector3(side * 2.35f, 0.3f, 0));
        wing.localRotation = Quaternion.Euler(-6, 0, 0);
        var module = wing.gameObject.AddComponent<WingAerodynamics>();
        Set(module, "_rollSign", -side);
        foreach (float y in new[] { -0.5f, 0.9f })
        {
            Shape("WingPanel", PrimitiveType.Cube, wing, new Vector3(0, y, 0), new Vector3(4.3f, 0.12f, 1.85f), yellow, true);
            Shape("Wingtip", PrimitiveType.Cube, wing, new Vector3(side * 1.95f, y + 0.065f, 0), new Vector3(0.3f, 0.015f, 1.8f), red);
        }
        foreach (float z in new[] { -0.55f, 0.55f })
            Shape("InterplaneStrut", PrimitiveType.Cube, wing, new Vector3(side * 1.2f, 0.2f, z), new Vector3(0.07f, 1.4f, 0.07f), dark);
        return module;
    }

    private static Transform Child(string name, Transform parent, Vector3 position)
    {
        Transform child = new GameObject(name).transform;
        child.SetParent(parent, false);
        child.localPosition = position;
        return child;
    }

    private static GameObject Shape(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 scale,
        Material material, bool collider = false, Vector3 euler = default)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.GetComponent<Renderer>().sharedMaterial = material;
        if (!collider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    private static Material Material(string name, Color color)
    {
        string path = Root + "/Materials/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = color;
        return material;
    }

    public static void Set(object target, string field, object value)
    {
        target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        if (target is UnityEngine.Object obj) EditorUtility.SetDirty(obj);
    }

    public static void RenderPreview()
    {
        EditorSceneManager.OpenScene(ScenePath);
        Camera camera = Camera.main;
        var texture = new RenderTexture(1600, 900, 24);
        camera.targetTexture = texture;
        camera.Render();
        RenderTexture.active = texture;
        var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        image.Apply();
        Directory.CreateDirectory("Verification/Assignment02");
        File.WriteAllBytes("Verification/Assignment02/camera-preview.png", image.EncodeToPNG());
        RenderTexture.active = null;
        camera.targetTexture = null;
        texture.Release();
        UnityEngine.Object.DestroyImmediate(texture);
        UnityEngine.Object.DestroyImmediate(image);
        Selection.objects = new UnityEngine.Object[0];
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Debug.Log("ASSIGNMENT02_PREVIEW_RENDERED");
    }
}
