using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AssignmentVerification
{
    private static readonly List<string> Results = new List<string>();
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static string ReportDirectory => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Verification");

    public static void RunAll()
    {
        Results.Clear();
        Directory.CreateDirectory(ReportDirectory);
        var randomState = UnityEngine.Random.state;
        UnityEngine.Random.InitState(20261022);
        try
        {
            EditorSceneManager.OpenScene(AssignmentProjectBuilder.ScenePath);
            CannonController cannon = UnityEngine.Object.FindFirstObjectByType<CannonController>();
            TargetSpawner spawner = UnityEngine.Object.FindFirstObjectByType<TargetSpawner>();
            Require(cannon != null && spawner != null, "Cannon and spawner exist");
            Require(cannon.Muzzle != null && cannon.Muzzle.name == "Muzzle", "Muzzle is connected");
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (Transform child in root.GetComponentsInChildren<Transform>())
                    Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) == 0, "No missing scripts");
            Pass("Scene, prefab references and components resolve");

            TrajectoryRenderer trajectory = cannon.GetComponent<TrajectoryRenderer>();
            AssignmentProjectBuilder.InvokeAwake(trajectory);
            AssignmentProjectBuilder.InvokeAwake(cannon);
            Require(Mathf.Abs(trajectory.TimeStep - Time.fixedDeltaTime) < 1e-6f, "Preview and physics use the same timestep");
            Pass("Preview timestep matches Unity physics");
            VerifyAim(cannon);
            VerifyShots(cannon, trajectory);
            VerifyTargets(spawner);
            VerifyClipping(cannon, trajectory);
            VerifyPhysics(trajectory, 0.5f, 0.08f);
            VerifyPhysics(trajectory, 3f, 0.22f);
            VerifyScoring(cannon, spawner);
            WriteRangeAnalysis(cannon, trajectory);
            Pass("Mass/radius range experiment exported");
            File.WriteAllLines(Path.Combine(ReportDirectory, "checks.txt"), Results);
            Debug.Log("ASSIGNMENT01_CHECKS_PASSED: " + Results.Count);
        }
        catch (Exception exception)
        {
            Results.Add("FAIL: " + exception);
            File.WriteAllLines(Path.Combine(ReportDirectory, "checks.txt"), Results);
            throw;
        }
        finally { UnityEngine.Random.state = randomState; }
    }

    private static void VerifyAim(CannonController cannon)
    {
        Vector3 position = cannon.transform.position;
        Quaternion rotation = cannon.transform.rotation;
        float speed = cannon.LaunchSpeed;
        float angle = cannon.Elevation;
        float mass = cannon.CurrentMass;
        float radius = cannon.CurrentRadius;
        cannon.SetAim(speed, angle);
        var line = cannon.GetComponent<LineRenderer>();
        Vector3 previousEnd = line.GetPosition(line.positionCount - 1);
        cannon.Aim(1, 1, 1, 0.5f);
        Require(Vector3.Distance(cannon.transform.position, position) < 1e-6f, "Cannon must stay stationary");
        Require(Mathf.Abs(cannon.LaunchSpeed - 24) < 0.001f && Mathf.Abs(cannon.Elevation - 45) < 0.001f, "Power and elevation change");
        Require(Mathf.Abs(Mathf.DeltaAngle(cannon.transform.eulerAngles.y, 30)) < 0.001f, "Y rotation");
        Require(cannon.InitialVelocity.x > 0, "Launch direction follows the cannon");
        Require(Mathf.Abs(cannon.InitialVelocity.magnitude - cannon.LaunchSpeed) < 0.001f, "Launch speed matches power setting");
        Require(Vector3.Dot(cannon.InitialVelocity.normalized, cannon.BarrelPivot.forward) > 0.99999f, "Barrel follows the physical firing direction");
        Require(Vector3.Distance(line.GetPosition(0), cannon.Muzzle.position) < 0.0001f, "Preview follows the tilted barrel tip");
        Require(Vector3.Distance(previousEnd, line.GetPosition(line.positionCount - 1)) > 0.1f, "Aim changes the preview");
        Require(cannon.CurrentMass == mass && cannon.CurrentRadius == radius, "Aiming does not reroll the next projectile");
        Camera camera = Camera.main;
        Require(camera.transform.parent == cannon.transform && !camera.orthographic, "Perspective camera follows cannon yaw");
        Require(Vector3.Dot(camera.transform.position - position, cannon.transform.forward) < -1, "Camera is behind the cannon");
        Require(Vector3.Dot(camera.transform.forward, cannon.transform.forward) > 0.95f, "Camera looks along the shooting direction");
        cannon.SetAim(1000, -100);
        Require(cannon.LaunchSpeed == cannon.SpeedLimits.y && cannon.Elevation == cannon.AngleLimits.x, "Upper speed/lower elevation limits");
        cannon.SetAim(-100, 1000);
        Require(cannon.LaunchSpeed == cannon.SpeedLimits.x && cannon.Elevation == cannon.AngleLimits.y, "Lower speed/upper elevation limits");
        cannon.transform.SetPositionAndRotation(position, rotation);
        cannon.SetAim(speed, angle);
        Pass("Stationary cannon; power/elevation/yaw; live preview; barrel alignment; limits; rear camera");
    }

    private static void VerifyShots(CannonController cannon, TrajectoryRenderer trajectory)
    {
        var masses = new HashSet<float>();
        var radii = new HashSet<float>();
        for (int i = 0; i < 40; i++)
        {
            float mass = cannon.CurrentMass;
            float radius = cannon.CurrentRadius;
            Require(mass >= 0.5f && mass <= 3 && radius >= 0.08f && radius <= 0.22f, "Shot ranges");
            Require(trajectory.Mass == mass && trajectory.Radius == radius, "Current preview parameters");
            GameObject shot = cannon.Fire();
            try
            {
                QuadraticDrag drag = shot.GetComponent<QuadraticDrag>();
                Rigidbody body = shot.GetComponent<Rigidbody>();
                Require(drag.Mass == mass && drag.Radius == radius && body.mass == mass, "Shot keeps the preview parameters");
                Require(Vector3.Distance(body.linearVelocity, cannon.InitialVelocity) < 0.0001f, "Launch velocity");
                Require(Vector3.Distance(shot.transform.position, cannon.Muzzle.position) < 0.0001f, "Launch from Muzzle");
                Require(Mathf.Abs(shot.GetComponent<SphereCollider>().radius * shot.transform.localScale.x - radius) < 1e-5f, "Projectile collider radius");
                Require(body.linearDamping == 0 && body.useGravity, "Drag is applied by QuadraticDrag");
                Require(trajectory.Mass == cannon.CurrentMass && trajectory.Radius == cannon.CurrentRadius, "Next preview parameters");
                masses.Add(mass); radii.Add(radius);
            }
            finally { UnityEngine.Object.DestroyImmediate(shot); }
        }
        Require(masses.Count > 30 && radii.Count > 30, "Mass and radius vary between shots");
        Pass("40 random shots: ranges, preview synchronization, Rigidbody and collider scale");
    }

    private static void VerifyTargets(TargetSpawner spawner)
    {
        var masses = new HashSet<float>();
        var radii = new HashSet<float>();
        for (int i = 0; i < 40; i++)
        {
            Target target = spawner.SpawnTarget();
            try
            {
                Rigidbody body = target.GetComponent<Rigidbody>();
                Require(target.Mass >= 0.5f && target.Mass <= 5 && target.Radius >= 0.35f && target.Radius <= 0.8f, "Target ranges");
                Require(body.mass == target.Mass, "Target Rigidbody mass");
                Require(body.linearVelocity.y == 0 && Mathf.Abs(body.linearVelocity.x) >= 1.5f, "Horizontal target velocity");
                Require(Mathf.Abs(target.GetComponent<SphereCollider>().radius * target.transform.localScale.x - target.Radius) < 1e-5f, "Target collider radius");
                masses.Add(target.Mass); radii.Add(target.Radius);
            }
            finally { UnityEngine.Object.DestroyImmediate(target.gameObject); }
        }
        Require(masses.Count > 30 && radii.Count > 30, "Target randomization");
        Pass("40 targets: random mass/radius, Rigidbody, horizontal velocity and collider scale");
    }

    private static void VerifyClipping(CannonController cannon, TrajectoryRenderer trajectory)
    {
        trajectory.SetPhysicalParams(1, 0.1f, 0.47f, 1.225f, Vector3.zero);
        Physics.SyncTransforms();
        trajectory.DrawWithAirEuler(cannon.Muzzle.position, cannon.InitialVelocity);
        LineRenderer line = trajectory.GetComponent<LineRenderer>();
        Require(line.positionCount > 2 && line.positionCount < 501, "Trajectory stops on the ground");
        Require(Vector3.Distance(line.GetPosition(0), cannon.Muzzle.position) < 1e-5f, "Trajectory starts at Muzzle");
        Require(Mathf.Abs(line.GetPosition(line.positionCount - 1).y - 0.1f) < 0.005f, "SphereCast stops the sphere center at radius height");
        Pass("SphereCast clips the preview at the ground using projectile radius");
    }

    private static void VerifyPhysics(TrajectoryRenderer trajectory, float mass, float radius)
    {
        GameObject core = new GameObject("Physics comparison projectile");
        SimulationMode previousMode = Physics.simulationMode;
        Physics.simulationMode = SimulationMode.Script;
        core.AddComponent<SphereCollider>();
        Rigidbody body = core.AddComponent<Rigidbody>();
        QuadraticDrag drag = core.AddComponent<QuadraticDrag>();
        Vector3 wind = new Vector3(2, 0, 0);
        // Высоко над сценой: в проверке свободного полёта нет контакта с землёй.
        Vector3 p = new Vector3(0, 100, 0);
        Vector3 v = new Vector3(0, 10, 18);
        core.transform.position = p;
        drag.SetPhysicalParams(mass, radius, 0.47f, 1.225f, wind, v);
        body.position = p;
        trajectory.SetPhysicalParams(mass, radius, 0.47f, 1.225f, wind);
        Physics.SyncTransforms();
        float maximumError = 0;
        try
        {
            for (int i = 0; i < 100; i++)
            {
                p = trajectory.StepWithAir(ref v, p, Time.fixedDeltaTime);
                typeof(QuadraticDrag).GetMethod("FixedUpdate", Private).Invoke(drag, null);
                Physics.Simulate(Time.fixedDeltaTime);
                maximumError = Mathf.Max(maximumError, Vector3.Distance(p, body.position));
            }
            Require(maximumError < 0.005f, "Preview/Rigidbody position error: " + maximumError);
            Pass($"Preview matches real PhysX simulation: m={mass}, r={radius}; max error={maximumError:F6} m");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(core);
            Physics.simulationMode = previousMode;
        }
    }

    private static void VerifyScoring(CannonController cannon, TargetSpawner spawner)
    {
        ShootingStats statistics = UnityEngine.Object.FindFirstObjectByType<ShootingStats>();
        int initialShots = statistics.Shots;
        int initialHits = statistics.Hits;
        GameObject first = cannon.Fire();
        GameObject second = cannon.Fire();
        Target a = spawner.SpawnTarget();
        Target b = spawner.SpawnTarget();
        try
        {
            Require(statistics.Shots == initialShots + 2, "Shot counter");
            Require(first.GetComponent<Projectile>().TryHit(a), "First target hit");
            Require(!first.GetComponent<Projectile>().TryHit(b), "One hit per projectile");
            Require(!second.GetComponent<Projectile>().TryHit(a), "One count per target");
            Require(statistics.Hits == initialHits + 1, "No duplicate hit counts");
            Pass("Shot/hit counters reject repeated projectile and target hits");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(first);
            UnityEngine.Object.DestroyImmediate(second);
            UnityEngine.Object.DestroyImmediate(a.gameObject);
            UnityEngine.Object.DestroyImmediate(b.gameObject);
        }
    }

    private static void WriteRangeAnalysis(CannonController cannon, TrajectoryRenderer trajectory)
    {
        var rows = new List<string> { "mass_kg,radius_m,range_m,flight_time_s,peak_height_m" };
        foreach (float mass in new[] { 0.5f, 3f })
        foreach (float radius in new[] { 0.08f, 0.22f })
        {
            trajectory.SetPhysicalParams(mass, radius, 0.47f, 1.225f, Vector3.zero);
            Vector3 start = cannon.Muzzle.position;
            Vector3 p = start;
            Vector3 v = cannon.InitialVelocity;
            float peak = p.y;
            float time = 0;
            for (int i = 0; i < 2000; i++)
            {
                Vector3 next = trajectory.StepWithAir(ref v, p, Time.fixedDeltaTime);
                peak = Mathf.Max(peak, next.y);
                if (next.y <= radius)
                {
                    float fraction = Mathf.Clamp01((p.y - radius) / (p.y - next.y));
                    p = Vector3.Lerp(p, next, fraction);
                    time += Time.fixedDeltaTime * fraction;
                    break;
                }
                p = next;
                time += Time.fixedDeltaTime;
            }
            float range = Vector3.ProjectOnPlane(p - start, Vector3.up).magnitude;
            rows.Add(string.Join(",", new[] { mass, radius, range, time, peak }.SelectInvariant()));
        }
        File.WriteAllLines(Path.Combine(ReportDirectory, "range-analysis.csv"), rows);
    }

    private static IEnumerable<string> SelectInvariant(this IEnumerable<float> values)
    {
        foreach (float value in values) yield return value.ToString("F4", CultureInfo.InvariantCulture);
    }

    private static void Pass(string message) { Results.Add("PASS: " + message); }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
