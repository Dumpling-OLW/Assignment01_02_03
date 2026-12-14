using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[InitializeOnLoad]
public static class AssignmentPlayVerification
{
    private const string Active = "Assignment01.Check.Active";
    private const string Phase = "Assignment01.Check.Phase";
    private const string Passed = "Assignment01.Check.Passed";
    private const string Deadline = "Assignment01.Check.Deadline";
    private static CannonController _cannon;
    private static TargetSpawner _spawner;
    private static ShootingStats _statistics;
    private static Keyboard _keyboard;
    private static Keyboard _previousKeyboard;
    private static Vector3 _startPosition;
    private static float _startSpeed;
    private static float _startElevation;
    private static float _phaseTime;
    private static float _shotMass;
    private static float _shotRadius;
    private static int _shotsBefore;
    private static int _hitsBefore;
    private static GameObject _collisionProjectile;
    private static GameObject _collisionTarget;
    private static readonly List<InputDevice> DisabledDevices = new List<InputDevice>();
    private static InputSettings.BackgroundBehavior _previousBackground;
    private static InputSettings.EditorInputBehaviorInPlayMode _previousEditorInput;
    private static bool _previousRunInBackground;
    private static bool _inputConfigured;

    static AssignmentPlayVerification() { EditorApplication.update += Poll; }

    public static void Run()
    {
        EditorSceneManager.OpenScene(AssignmentProjectBuilder.ScenePath);
        SessionState.SetBool(Active, true);
        SessionState.SetBool(Passed, false);
        SessionState.SetInt(Phase, 0);
        SessionState.SetFloat(Deadline, (float)EditorApplication.timeSinceStartup + 60);
        EditorApplication.isPlaying = true;
    }

    private static void Poll()
    {
        if (!SessionState.GetBool(Active, false)) return;
        int phase = SessionState.GetInt(Phase, 0);
        if (phase == 5)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            SessionState.SetBool(Active, false);
            Selection.objects = new UnityEngine.Object[0];
            EditorApplication.Exit(SessionState.GetBool(Passed, false) ? 0 : 1);
            return;
        }
        try
        {
            Require(EditorApplication.timeSinceStartup < SessionState.GetFloat(Deadline, 0), "Play Mode verification timed out");
            if (!EditorApplication.isPlaying || Time.time < 0.05f) return;
            if (phase == 0)
            {
                _cannon = UnityEngine.Object.FindFirstObjectByType<CannonController>();
                _spawner = UnityEngine.Object.FindFirstObjectByType<TargetSpawner>();
                _statistics = UnityEngine.Object.FindFirstObjectByType<ShootingStats>();
                Require(_spawner.ActiveTargets >= 6, "Initial flying targets spawn through Start");
                _startPosition = _cannon.transform.position;
                _startSpeed = _cannon.LaunchSpeed;
                _startElevation = _cannon.Elevation;
                _previousKeyboard = Keyboard.current;
                _previousBackground = InputSystem.settings.backgroundBehavior;
                _previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
                _previousRunInBackground = Application.runInBackground;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                Application.runInBackground = true;
                _inputConfigured = true;
                // Отключаются только устройства внутри тестового Unity, а не физическая клавиатура ОС.
                foreach (InputDevice device in InputSystem.devices)
                    if (device is Keyboard && device.enabled)
                    {
                        DisabledDevices.Add(device);
                        InputSystem.DisableDevice(device);
                    }
                _keyboard = InputSystem.AddDevice<Keyboard>();
                _keyboard.MakeCurrent();
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.W, Key.E, Key.UpArrow));
                Next(1);
            }
            else if (phase == 1 && Elapsed(0.2f))
            {
                Require(Vector3.Distance(_cannon.transform.position, _startPosition) < 1e-6f, "Aim keys must not move the cannon");
                Require(_cannon.LaunchSpeed > _startSpeed + 0.1f, "Up arrow increases shot power");
                Require(_cannon.Elevation > _startElevation + 0.1f, "W raises the barrel");
                Require(_cannon.transform.eulerAngles.y > 1, "E turns the cannon");
                Require(Vector3.Dot(_cannon.InitialVelocity.normalized, _cannon.BarrelPivot.forward) > 0.99999f, "Barrel and shot directions agree");
                Require(Vector3.Dot(Camera.main.transform.position - _cannon.transform.position, _cannon.transform.forward) < -1, "Camera remains behind the cannon while turning");
                var line = _cannon.GetComponent<LineRenderer>();
                Require(Vector3.Distance(line.GetPosition(0), _cannon.Muzzle.position) < 0.001f, "Preview follows the barrel tip");
                _shotMass = _cannon.CurrentMass;
                _shotRadius = _cannon.CurrentRadius;
                _shotsBefore = _statistics.Shots;
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Space));
                Next(2);
            }
            else if (phase == 2 && Elapsed(0.2f))
            {
                Require(_statistics.Shots == _shotsBefore + 1, "Space fires exactly once while held");
                Projectile[] projectiles = UnityEngine.Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None);
                Require(projectiles.Length == 1, "A physical projectile is spawned");
                QuadraticDrag drag = projectiles[0].GetComponent<QuadraticDrag>();
                Require(drag.Mass == _shotMass && drag.Radius == _shotRadius, "Live shot uses the parameters of its preview");
                UnityEngine.Object.Destroy(projectiles[0].gameObject);
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
                Next(3);
            }
            else if (phase == 3 && Elapsed(0.1f))
            {
                Require(_statistics.Shots == _shotsBefore + 1, "Key release does not fire again");
                _spawner.enabled = false;
                foreach (Target target in UnityEngine.Object.FindObjectsByType<Target>(FindObjectsSortMode.None))
                    UnityEngine.Object.Destroy(target.gameObject);

                _collisionTarget = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(AssignmentProjectBuilder.TargetPath),
                    new Vector3(0, 10, 0), Quaternion.identity);
                _collisionTarget.GetComponent<Target>().Initialize(2, 0.5f, Vector3.zero, 20);
                _collisionProjectile = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(AssignmentProjectBuilder.ProjectilePath),
                    new Vector3(0, 10, -3), Quaternion.identity);
                _collisionProjectile.GetComponent<QuadraticDrag>().SetPhysicalParams(1, 0.15f, 0.47f, 1.225f, Vector3.zero, Vector3.forward * 15);
                _collisionProjectile.GetComponent<Projectile>().Initialize(_statistics);
                _statistics.RegisterShot();
                _hitsBefore = _statistics.Hits;
                Next(4);
            }
            else if (phase == 4 && Elapsed(0.6f))
            {
                Require(_statistics.Hits == _hitsBefore + 1, "OnCollisionEnter counts a real projectile/target collision once");
                Require(_collisionTarget == null && _collisionProjectile == null, "Hit removes the target and projectile");
                Require(Vector3.Distance(_cannon.transform.position, _startPosition) < 1e-6f, "Cannon remains stationary after firing");
                Finish(true, "PASS: real Play Mode; stationary cannon; keyboard power/elevation/yaw; rear camera; bound preview; Space firing; synchronized mass/radius; key release; native collision; hit count and cleanup");
            }
        }
        catch (Exception exception) { Finish(false, "FAIL: " + exception); }
    }

    private static void Next(int phase) { _phaseTime = Time.time; SessionState.SetInt(Phase, phase); }
    private static bool Elapsed(float seconds) => Time.time - _phaseTime >= seconds;
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }

    private static void Finish(bool passed, string message)
    {
        if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
        foreach (InputDevice device in DisabledDevices)
            if (device.added) InputSystem.EnableDevice(device);
        DisabledDevices.Clear();
        if (_previousKeyboard != null && _previousKeyboard.added) _previousKeyboard.MakeCurrent();
        if (_inputConfigured)
        {
            InputSystem.settings.backgroundBehavior = _previousBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = _previousEditorInput;
            Application.runInBackground = _previousRunInBackground;
        }
        string directory = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Verification");
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "play-mode.txt"), message + Environment.NewLine);
        Debug.Log(message);
        SessionState.SetBool(Passed, passed);
        SessionState.SetInt(Phase, 5);
        EditorApplication.isPlaying = false;
    }
}
