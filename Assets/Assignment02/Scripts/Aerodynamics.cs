using UnityEngine;

// Формулы из «Аэродинамика. Введение»: AoA, q = rho*V²/2, L = q*S*CL, D = q*S*CD.
// https://buildin.ai/share/3a900b27-fa97-444b-9cba-350a0aa5d3a0
// Численные кривые ниже выбраны для учебной модели: готового класса/кривых в справке нет.
public static class Aerodynamics
{
    public static float AngleOfAttack(float verticalVelocity, float forwardVelocity)
    {
        return Mathf.Atan2(-verticalVelocity, forwardVelocity) * Mathf.Rad2Deg;
    }

    public static float LiftCoefficient(float angle, float zeroLift, float slope)
    {
        float absolute = Mathf.Abs(angle);
        if (absolute >= 90f) return 0f;
        // Линейный участок до 14°, максимум до 16°, затем потеря подъёмной силы.
        float coefficient = zeroLift + slope * Mathf.Clamp(angle, -14f, 14f);
        if (absolute > 16f)
            coefficient *= Mathf.Lerp(1f, 0.18f, Mathf.InverseLerp(16f, 24f, absolute));
        if (absolute > 60f)
            coefficient *= Mathf.InverseLerp(90f, 60f, absolute);
        return coefficient;
    }

    public static float DragCoefficient(float angle, float liftCoefficient, float baseDrag, bool brake)
    {
        float sine = Mathf.Sin(angle * Mathf.Deg2Rad);
        return baseDrag + 0.055f * liftCoefficient * liftCoefficient + 0.65f * sine * sine + (brake ? 0.18f : 0f);
    }
}
