using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

public static class CornDusterVerification
{
    private static readonly List<string> Results = new List<string>();
    private const float Step = 0.02f;

    public static void RunAll()
    {
        Results.Clear();
        Directory.CreateDirectory("Verification/Assignment02");
        EditorSceneManager.OpenScene(CornDusterBuilder.ScenePath);
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CornDusterBuilder.PrefabPath);
        Require(prefab != null, "Modular aircraft prefab exists");
        Rigidbody setup = prefab.GetComponent<Rigidbody>();
        Require(setup.mass >= 300 && setup.mass <= 600 && !setup.isKinematic && setup.useGravity, "Mass 450 kg; native Rigidbody with gravity");
        Require(setup.linearDamping >= 0.02f && setup.linearDamping <= 0.2f && setup.angularDamping >= 0.02f && setup.angularDamping <= 0.2f, "Damping in required range");
        Require(setup.interpolation == RigidbodyInterpolation.Interpolate && setup.collisionDetectionMode == CollisionDetectionMode.ContinuousDynamic && Mathf.Abs(setup.centerOfMass.y + 0.15f) < 0.001f, "Interpolation, continuous collisions, lowered COM");
        Require(prefab.GetComponentsInChildren<WingAerodynamics>().Length == 2 && prefab.GetComponentsInChildren<TailAerodynamics>().Length == 2
            && prefab.GetComponentInChildren<Engine>() && prefab.GetComponent<PlaneController>() && prefab.GetComponentInChildren<PlaneHUD>(), "All five required modules and two independent wings/tails");
        var input = AssetDatabase.LoadAssetAtPath<InputActionAsset>(CornDusterBuilder.InputPath);
        InputActionMap map = input.FindActionMap("Plane", true);
        Require(new[] { "Pitch", "Roll", "Yaw", "Throttle" }.All(name => map.FindAction(name, true).type == InputActionType.Value
                && map.FindAction(name, true).expectedControlType == "Axis")
            && map.FindAction("Brake", true).type == InputActionType.Button && map.FindAction("Reset", true).type == InputActionType.Button,
            "Plane action map: four Value axes, brake and reset buttons");
        Require(Mathf.Abs(Aerodynamics.AngleOfAttack(-1, 1) - 45) < 0.001f && Aerodynamics.AngleOfAttack(1, 1) < 0, "AoA uses signed forward/up projections");
        float cl14 = Aerodynamics.LiftCoefficient(14, 0.2f, 0.08f);
        Require(Mathf.Abs(Aerodynamics.LiftCoefficient(10, 0.2f, 0.08f) - 1f) < 0.001f
            && Aerodynamics.LiftCoefficient(24, 0.2f, 0.08f) < cl14 * 0.25f, "Linear CL then substantial lift loss above 16 degrees");
        Require(Aerodynamics.DragCoefficient(20, 1, 0.025f, false) > Aerodynamics.DragCoefficient(0, 1, 0.025f, false), "Drag grows with angle of attack");
        SimulationMode old = Physics.simulationMode;
        Physics.simulationMode = SimulationMode.Script;
        try
        {
            GameObject test = Spawn(prefab, 20);
            var wing = test.GetComponentInChildren<WingAerodynamics>();
            wing.ApplyAerodynamics();
            float lift20 = wing.LiftForce.magnitude;
            float alpha20 = wing.AngleOfAttack;
            test.GetComponent<Rigidbody>().linearVelocity = new Vector3(15, 0, 20);
            wing.ApplyAerodynamics();
            Require(Mathf.Abs(wing.LiftForce.magnitude / lift20 - 625f / 400f) < 0.001f
                && Mathf.Abs(wing.AngleOfAttack - alpha20) < 0.001f, "Wing uses full airspeed for q; AoA keeps forward/up projections");
            test.GetComponent<Rigidbody>().linearVelocity = Vector3.forward * 20;
            wing.SetControl(0, false, Vector3.left * 15);
            wing.ApplyAerodynamics();
            Require(Mathf.Abs(wing.LiftForce.magnitude / lift20 - 625f / 400f) < 0.001f, "Crosswind contributes through velocity minus wind");
            wing.SetControl(0, false, Vector3.zero);
            foreach (var surface in test.GetComponentsInChildren<TailAerodynamics>())
            {
                test.GetComponent<Rigidbody>().linearVelocity = Vector3.forward * 20;
                surface.ApplyAerodynamics();
                float drag20 = surface.DragForce.magnitude;
                test.GetComponent<Rigidbody>().linearVelocity = Vector3.forward * 20
                    + (surface.IsVertical ? Vector3.up : Vector3.right) * 15;
                surface.ApplyAerodynamics();
                if (Mathf.Abs(surface.DragForce.magnitude / drag20 - 625f / 400f) > 0.001f)
                    throw new Exception("FAIL: Tail dynamic pressure omits a velocity component");
            }
            Require(true, "Both tail modules use full relative airspeed for dynamic pressure");
            test.GetComponent<Rigidbody>().linearVelocity = Vector3.forward * 40;
            wing.ApplyAerodynamics();
            Require(Mathf.Abs(wing.LiftForce.magnitude / lift20 - 4) < 0.001f, "Lift scales with speed squared");
            test.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
            wing.ApplyAerodynamics();
            Require(wing.LiftForce.sqrMagnitude == 0 && wing.DragForce.sqrMagnitude == 0, "No artificial lift at zero airspeed");
            Engine engine = test.GetComponentInChildren<Engine>();
            engine.InitializeThrottle(0);
            engine.SetThrottle(1);
            engine.ApplyThrust(Step);
            Require(engine.Throttle > 0 && engine.Throttle < 0.1f && engine.MaximumThrust >= 2000 && engine.MaximumThrust <= 5000, "Engine 3.5 kN with smooth throttle response");
            UnityEngine.Object.DestroyImmediate(test);

            Vector3 rollRight = ControlResponse(prefab, 0, 1, 0);
            Vector3 rollLeft = ControlResponse(prefab, 0, -1, 0);
            Require(rollRight.z < -0.03f && rollLeft.z > 0.03f, "Differential wing lift rolls aircraft in both directions");
            Vector3 pitchUp = ControlResponse(prefab, 1, 0, 0);
            Vector3 pitchDown = ControlResponse(prefab, -1, 0, 0);
            Require(pitchUp.x < -0.03f && pitchDown.x > 0.03f, "Horizontal tail produces pitch moments in both directions");
            Vector3 yawRight = ControlResponse(prefab, 0, 0, 1);
            Vector3 yawLeft = ControlResponse(prefab, 0, 0, -1);
            Require(yawRight.y > 0.03f && yawLeft.y < -0.03f, "Vertical tail produces yaw moments in both directions");

            test = Spawn(prefab, 26);
            Rigidbody body = test.GetComponent<Rigidbody>();
            var rows = new List<string> { "time_s,height_m,speed_m_s,vertical_m_s,pitch_deg,roll_deg,alpha_deg" };
            float maxPitch = 0;
            for (int i = 0; i < 1500; i++)
            {
                Simulate(test);
                float pitch = -Mathf.DeltaAngle(0, body.rotation.eulerAngles.x);
                maxPitch = Mathf.Max(maxPitch, Mathf.Abs(pitch));
                if (i % 100 == 99)
                    rows.Add(string.Join(",", new[] { (i + 1) * Step, body.position.y, body.linearVelocity.magnitude, body.linearVelocity.y,
                        pitch, -Mathf.DeltaAngle(0, body.rotation.eulerAngles.z), test.GetComponentInChildren<WingAerodynamics>().AngleOfAttack }
                        .Select(v => v.ToString("F4", CultureInfo.InvariantCulture))));
                RequireFinite(body.position.x, body.position.y, body.linearVelocity.magnitude);
            }
            File.WriteAllLines("Verification/Assignment02/neutral-flight.csv", rows);
            Debug.Log("NEUTRAL_FLIGHT: " + rows[rows.Count - 1] + "; maxPitch=" + maxPitch);
            Require(body.position.y > 950 && body.position.y < 1150 && body.linearVelocity.magnitude > 15 && body.linearVelocity.magnitude < 55 && maxPitch < 35,
                "Native PhysX: 30 seconds neutral flight remains airborne and stable");
            UnityEngine.Object.DestroyImmediate(test);
        }
        finally { Physics.simulationMode = old; }
        Require(EditorBuildSettings.scenes.Any(s => s.path == AssignmentProjectBuilder.ScenePath && s.enabled)
            && EditorBuildSettings.scenes.Any(s => s.path == CornDusterBuilder.ScenePath && s.enabled), "Both assignments remain in build scene list");
        File.WriteAllLines("Verification/Assignment02/checks.txt", Results);
        Debug.Log("ASSIGNMENT02_EDIT_CHECKS_PASSED: " + Results.Count);
    }

    private static GameObject Spawn(GameObject prefab, float speed)
    {
        GameObject plane = UnityEngine.Object.Instantiate(prefab, new Vector3(0, 1000, 0), Quaternion.identity);
        Rigidbody body = plane.GetComponent<Rigidbody>();
        body.centerOfMass = new Vector3(0, -0.15f, 0);
        body.maxAngularVelocity = 3;
        body.linearVelocity = Vector3.forward * speed;
        plane.GetComponentInChildren<Engine>().InitializeThrottle(0.4f);
        Physics.SyncTransforms();
        return plane;
    }

    private static Vector3 ControlResponse(GameObject prefab, float pitch, float roll, float yaw)
    {
        GameObject test = Spawn(prefab, 26);
        test.GetComponent<PlaneController>().ApplyControls(pitch, roll, yaw, false);
        for (int i = 0; i < 15; i++) Simulate(test);
        Vector3 angular = test.transform.InverseTransformDirection(test.GetComponent<Rigidbody>().angularVelocity);
        Debug.Log($"CONTROL {pitch},{roll},{yaw}: {angular}");
        UnityEngine.Object.DestroyImmediate(test);
        return angular;
    }

    private static void Simulate(GameObject plane)
    {
        plane.GetComponentInChildren<Engine>().ApplyThrust(Step);
        foreach (var wing in plane.GetComponentsInChildren<WingAerodynamics>()) wing.ApplyAerodynamics();
        foreach (var tail in plane.GetComponentsInChildren<TailAerodynamics>()) tail.ApplyAerodynamics();
        Physics.Simulate(Step);
    }

    private static void RequireFinite(params float[] values)
    {
        if (values.Any(v => float.IsNaN(v) || float.IsInfinity(v))) throw new Exception("Non-finite physics state");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception("FAIL: " + message);
        Results.Add("PASS: " + message);
    }
}
