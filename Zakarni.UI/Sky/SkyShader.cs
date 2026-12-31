using ComputeSharp;

namespace Zakarni.UI.Sky;

/// <summary>
/// Physically based sky over the Nile: single-scattering atmosphere, clouds, stars, moon phase,
/// a mosque skyline and its reflection. Coordinates: x and y in 0..1, y up.
/// </summary>
/// <param name="res">Output size in pixels.</param>
/// <param name="sun">x, y position, then altitude in radians.</param>
/// <param name="moon">x, y position, then brightness (0 hides it).</param>
/// <param name="moonLight">Direction the moon is lit from; encodes its phase.</param>
/// <param name="time">Seconds, for water and cloud movement.</param>
/// <param name="horizon">Height of the horizon, 0..1. Negative hides land and water.</param>
/// <param name="altRange">Degrees of sky shown between the horizon and the top edge.</param>
/// <param name="zoom">Scale of the sun, moon and skyline. 1 for a full window.</param>
[ThreadGroupSize(DefaultThreadGroupSizes.XY)]
[GeneratedComputeShaderDescriptor]
internal readonly partial struct SkyShader(
    float2 res, float3 sun, float3 moon, float3 moonLight,
    float time, float horizon, float altRange, float zoom) : IComputeShader<float4>
{
    private float Aspect() => res.X / res.Y;

    /// <summary>
    /// Random 0..1 per whole-number cell. Integer maths, because GPUs round float hashes
    /// differently on each side of a cell edge, which tears the clouds.
    /// </summary>
    private static float Hash(float2 p)
    {
        uint x = (uint)(int)Hlsl.Floor(p.X), y = (uint)(int)Hlsl.Floor(p.Y);
        uint h = x * 374761393u + y * 668265263u;
        h = (h ^ (h >> 13)) * 1274126177u;
        h = (h ^ (h >> 16)) * 2246822519u;
        return ((h ^ (h >> 15)) & 0xFFFFFFu) / 16777216f;
    }

    private static float Noise(float2 p)
    {
        float2 i = Hlsl.Floor(p);
        float2 f = Hlsl.Frac(p);
        f = f * f * (3f - 2f * f);
        return Hlsl.Lerp(
            Hlsl.Lerp(Hash(i), Hash(i + new float2(1, 0)), f.X),
            Hlsl.Lerp(Hash(i + new float2(0, 1)), Hash(i + new float2(1, 1)), f.X), f.Y);
    }

    private static float Fbm(float2 p)
    {
        float a = 0.5f, s = 0f;
        for (int i = 0; i < 6; i++)
        {
            s += a * Noise(p);
            p = new float2(1.6f * p.X - 1.2f * p.Y, 1.2f * p.X + 1.6f * p.Y) + 7.3f;
            a *= 0.5f;
        }
        return s;
    }

    /// <summary>Near and far distances to a sphere at the origin.</summary>
    private static float2 RaySphere(float3 o, float3 d, float r)
    {
        float b = Hlsl.Dot(o, d);
        float q = b * b - (Hlsl.Dot(o, o) - r * r);
        if (q < 0f) return new float2(1e9f, -1e9f);
        q = Hlsl.Sqrt(q);
        return new float2(-b - q, -b + q);
    }

    private static float3 Atmosphere(float3 d, float3 s)
    {
        float3 rayleigh = new float3(5.5e-6f, 13.0e-6f, 22.4e-6f);
        float3 extinction = rayleigh + new float3(0.65e-6f, 1.88e-6f, 0.085e-6f);
        float3 o = new float3(0f, 6371200f, 0f);
        float len = RaySphere(o, d, 6471e3f).Y / 10f;
        float mu = Hlsl.Dot(d, s);
        float pr = 0.0597f * (1f + mu * mu);
        float g = 0.76f;
        float pm = 0.1194f * ((1f - g * g) * (1f + mu * mu)) / (Hlsl.Pow(Hlsl.Max(1f + g * g - 2f * mu * g, 1e-4f), 1.5f) * (2f + g * g));
        float3 sumR = 0f, sumM = 0f;
        float a = 0f, b = 0f;

        for (int i = 0; i < 10; i++)
        {
            float3 p = o + d * (len * (i + 0.5f));
            float h = Hlsl.Length(p) - 6371e3f;
            float r = Hlsl.Exp(-h / 8e3f) * len, m = Hlsl.Exp(-h / 1200f) * len;
            a += r;
            b += m;
            float2 earth = RaySphere(p, s, 6371e3f);
            if (earth.X > 0f && earth.Y > 0f) continue;

            float step = RaySphere(p, s, 6471e3f).Y / 4f, x = 0f, y = 0f;
            for (int j = 0; j < 4; j++)
            {
                float k = Hlsl.Length(p + s * (step * (j + 0.5f))) - 6371e3f;
                x += Hlsl.Exp(-k / 8e3f) * step;
                y += Hlsl.Exp(-k / 1200f) * step;
            }
            float3 t = Hlsl.Exp(-(extinction * (a + x) + 9e-6f * (b + y)));
            sumR += r * t;
            sumM += m * t;
        }
        return 20f * (pr * rayleigh * sumR + pm * 8e-6f * sumM);
    }

    private float3 Direction(float2 u)
    {
        float per = altRange / (1f - horizon);
        float az = Hlsl.Min(per, 130f / Aspect());
        float al = Hlsl.Radians((u.Y - horizon) * per);
        float z = Hlsl.Radians((u.X - 0.5f) * Aspect() * az);
        return new float3(Hlsl.Sin(z) * Hlsl.Cos(al), Hlsl.Sin(al), Hlsl.Cos(z) * Hlsl.Cos(al));
    }

    private static float3 SunColor(float alt)
    {
        float airMass = 1f / (Hlsl.Max(Hlsl.Sin(alt), 0f) + 0.15f * Hlsl.Pow(Hlsl.Max(Hlsl.Degrees(alt) + 3.9f, 0.4f), -1.25f));
        return Hlsl.Exp(-new float3(0.045f, 0.12f, 0.27f) * Hlsl.Min(airMass, 8.5f));
    }

    private float Day() => Hlsl.SmoothStep(-0.10f, 0.12f, sun.Z);

    private float3 SkyColor(float2 u, bool stars)
    {
        float asp = Aspect();
        float3 d = Direction(new float2(u.X, Hlsl.Max(u.Y, horizon + 0.004f)));
        float3 s = Direction(sun.XY);
        float3 c = Atmosphere(d, s);

        float tw = Hlsl.SmoothStep(-0.36f, -0.06f, sun.Z);
        float up = Hlsl.Clamp((u.Y - horizon) / (1f - horizon), 0f, 1f);
        c += Hlsl.Lerp(new float3(0.0035f, 0.006f, 0.014f), new float3(0.010f, 0.022f, 0.055f), tw * (1f - Day())) * (1.15f - 0.6f * up);

        float dx = (u.X - sun.X) * asp * 1.1f;
        c += new float3(0.16f, 0.055f, 0.018f) * (Hlsl.SmoothStep(-0.32f, -0.03f, sun.Z) * (1f - Hlsl.SmoothStep(-0.03f, 0.10f, sun.Z))
            * Hlsl.Exp(-up * 7f) * (0.35f + Hlsl.Exp(-dx * dx)));

        float r = Hlsl.Length((u - sun.XY) * new float2(asp, 1f) / zoom);
        float3 sc = SunColor(sun.Z);
        float vis = Hlsl.SmoothStep(-0.03f, 0f, sun.Z);
        float exposure = Hlsl.Lerp(7.5f, 0.80f, Hlsl.SmoothStep(-0.25f, 0.13f, sun.Z));

        if (stars)
        {
            float n = Hlsl.Max(1f - tw, 0.55f * (1f - Hlsl.SmoothStep(-0.3f, -0.12f, sun.Z)));
            float2 g = new float2(u.X * asp, u.Y) * 95f;
            float2 id = Hlsl.Floor(g);
            if (Hash(id) > 0.80f)
            {
                float2 o = Hlsl.Frac(g) - 0.5f - 0.6f * (new float2(Hash(id + 3.1f), Hash(id + 7.7f)) - 0.5f);
                float mag = Hlsl.Pow(Hash(id + 1.7f), 7f);
                c += Hlsl.Lerp(new float3(0.75f, 0.85f, 1f), new float3(1f, 0.86f, 0.7f), Hash(id + 9f))
                    * (n * (0.012f + 0.35f * mag) * Hlsl.Exp(-Hlsl.Dot(o, o) * Hlsl.Lerp(260f, 70f, mag)) * Hlsl.SmoothStep(0f, 0.25f, up));
            }
        }

        float2 pl = new float2((u.X - 0.5f) * asp * 1.5f + up * 0.5f, 2.6f) / (up + 0.42f);
        pl += 0.35f * new float2(Fbm(pl * 1.3f), Fbm(pl * 1.3f + 5f));
        float cl = Fbm(pl * new float2(0.8f, 2.6f) + new float2(time * 0.006f, 3f)) * (0.45f + 0.95f * Fbm(pl * 0.7f + 21f));
        float dn = Hlsl.SmoothStep(0.30f, 0.68f, cl) * Hlsl.SmoothStep(0.01f, 0.16f, up);
        float mu = Hlsl.Max(Hlsl.Dot(d, s), 0f);
        float3 lit = sc * (Hlsl.SmoothStep(-0.12f, 0.02f, sun.Z) * (0.20f + 0.55f * Hlsl.Pow(mu, 5f) + 0.9f * Hlsl.Pow(mu, 60f))) + c * 0.75f;
        c = Hlsl.Lerp(c, lit, dn * 0.62f);

        c += sc * (vis * (0.55f * Hlsl.Exp(-r * r * 900f) + 0.10f * Hlsl.Exp(-r * 18f) + 0.045f * Hlsl.Exp(-r * 5f)) * (1f - dn * 0.45f));
        c += sc * (vis * (22f * Hlsl.SmoothStep(0.0245f, 0.0195f, r) + 1.6f * Hlsl.Exp(-Hlsl.Max(r - 0.021f, 0f) * 70f)) * (1f - dn * 0.55f));

        if (moon.Z > 0f)
        {
            float2 m = (u - moon.XY) * new float2(asp, 1f) / (0.030f * zoom);
            float l = Hlsl.Length(m);
            if (l < 1.06f)
            {
                float3 nn = new float3(m, Hlsl.Sqrt(Hlsl.Max(0f, 1f - l * l)));
                float lt = Hlsl.SmoothStep(-0.06f, 0.45f, Hlsl.Dot(nn, moonLight));
                float tx = 0.62f + 0.5f * Fbm(m * 2.3f + 4f) - 0.35f * Hlsl.SmoothStep(0.5f, 0.68f, Fbm(m * 1.4f + 1.2f));
                float3 face = c * Hlsl.Lerp(0.8f, 1f, Day()) + new float3(1f, 0.96f, 0.88f) * ((0.22f * tx * lt * (1f + 5f * Day()) + 0.0018f) * moon.Z);
                c = Hlsl.Lerp(c, face, Hlsl.SmoothStep(1.03f, 0.97f, l));
            }
            c += new float3(0.8f, 0.88f, 1f) * (moon.Z * 0.012f * Hlsl.Exp(-l * 0.55f));
        }
        return c * exposure;
    }

    private static float Box(float2 p, float2 c, float2 b)
    {
        float2 q = Hlsl.Abs(p - c) - b;
        return Hlsl.Max(q.X, q.Y);
    }

    private static float Dome(float2 p, float2 c, float r)
    {
        p -= c;
        p.Y /= 1.12f;
        return Hlsl.Max(Hlsl.Length(p) - r, -p.Y - 0.002f);
    }

    private static float Minaret(float2 p, float x, float h)
    {
        p.X -= x;
        float w = 0.0042f - 0.0008f * Hlsl.Step(h * 0.55f, p.Y);
        float d = Hlsl.Max(Hlsl.Abs(p.X) - w, p.Y - h * 0.80f);
        d = Hlsl.Min(d, Box(p, new float2(0f, h * 0.55f), new float2(0.0068f, 0.0022f)));
        d = Hlsl.Min(d, Box(p, new float2(0f, h * 0.74f), new float2(0.0060f, 0.0020f)));
        d = Hlsl.Min(d, Hlsl.Max(Hlsl.Abs(p.X) - 0.0044f * (1f - (p.Y - h * 0.8f) / (h * 0.2f)), Hlsl.Max(h * 0.8f - p.Y, p.Y - h)));
        return Hlsl.Min(d, Hlsl.Max(Hlsl.Abs(p.X) - 0.0006f, p.Y - h * 1.06f));
    }

    private static float City(float2 p, float k, float height)
    {
        float i = Hlsl.Floor(p.X * k), f = Hlsl.Frac(p.X * k);
        float h = height * (0.35f + 0.65f * Hash(new float2(i, k)));
        h += height * 0.22f * Hlsl.Step(0.3f, f) * Hlsl.Step(f, 0.62f) * Hlsl.Step(0.55f, Hash(new float2(i, 3f)));
        return p.Y - h;
    }

    private static float Mosque(float2 p)
    {
        float2 q = new float2(Hlsl.Abs(p.X), p.Y);
        float d = Box(p, new float2(0f, 0.016f), new float2(0.098f, 0.018f));
        d = Hlsl.Min(d, Box(p, new float2(0f, 0.036f), new float2(0.050f, 0.012f)));
        d = Hlsl.Min(d, Dome(p, new float2(0f, 0.048f), 0.036f));
        d = Hlsl.Min(d, Dome(q, new float2(0.056f, 0.032f), 0.020f));
        d = Hlsl.Min(d, Dome(q, new float2(0.082f, 0.032f), 0.011f));
        d = Hlsl.Min(d, Hlsl.Max(q.X - 0.0007f, p.Y - 0.105f));
        return Hlsl.Min(d, Minaret(q, 0.104f, 0.175f));
    }

    /// <summary>Coverage of the far and near skyline, then the position in skyline units.</summary>
    private float4 Land(float2 u)
    {
        float w = Aspect() / zoom;
        float2 p = new float2(u.X * w, (u.Y - horizon) / zoom);
        float a = 1.2f / res.Y / zoom;
        float far = Hlsl.Min(City(new float2(p.X + 3f, p.Y), 34f, 0.022f), City(new float2(p.X + 9f, p.Y), 71f, 0.017f));
        float near = Hlsl.Min(City(p, 23f, 0.030f), Mosque(p - new float2(w * 0.40f, 0f)));
        near = Hlsl.Min(near, Minaret(p, w * 0.79f, 0.115f));
        near = Hlsl.Min(near, Dome(p, new float2(w * 0.79f + 0.034f, 0.026f), 0.017f));
        near = Hlsl.Min(near, Box(p, new float2(w * 0.79f + 0.03f, 0.014f), new float2(0.032f, 0.015f)));
        return new float4(Hlsl.SmoothStep(a, -a, far), Hlsl.SmoothStep(a, -a, near), p);
    }

    private float3 Scene(float2 u, bool stars)
    {
        float3 c = SkyColor(u, stars);
        float4 l = Land(u);
        if (l.X + l.Y < 0.001f) return c;

        float3 haze = SkyColor(new float2(u.X, horizon + 0.03f), false);
        float3 stone = new float3(0.115f, 0.10f, 0.09f) * Hlsl.Lerp(0.12f, 1.7f, Day());
        float3 far = Hlsl.Lerp(stone, haze, 0.62f);
        float3 near = Hlsl.Lerp(stone * 0.62f, haze, 0.15f);

        // City windows at night
        float night = 1f - Hlsl.SmoothStep(-0.12f, 0.03f, sun.Z);
        float2 g = l.ZW * new float2(230f, 210f);
        float2 id = Hlsl.Floor(g);
        float2 fr = Hlsl.Abs(Hlsl.Frac(g) - 0.5f);
        float win = Hlsl.Step(0.80f, Hash(id + 2f)) * Hlsl.Step(fr.X, 0.27f) * Hlsl.Step(fr.Y, 0.30f) * night * Hlsl.Step(l.W, 0.032f);
        float3 glow = Hlsl.Lerp(new float3(1f, 0.62f, 0.26f), new float3(1f, 0.84f, 0.6f), Hash(id + 5f)) * (0.35f + 0.65f * Hash(id + 8f));
        c = Hlsl.Lerp(c, far + glow * (win * 0.35f), l.X);

        // Mosque: round the domes and minarets toward the sun, then cut the arches
        float2 q = new float2(l.Z - Aspect() / zoom * 0.40f, l.W);
        float ax = Hlsl.Abs(q.X);
        float inside = Hlsl.Step(ax, 0.115f);
        float side = Hlsl.Clamp((sun.X - u.X) * 5f, -1f, 1f);
        float nx = q.X / 0.098f, ny = 0f;
        if (q.Y > 0.048f && ax < 0.037f)
        {
            nx = q.X / 0.036f;
            ny = (q.Y - 0.048f) / 0.04f;
        }
        else if (q.Y > 0.034f && Hlsl.Abs(ax - 0.056f) < 0.021f)
        {
            nx = (ax - 0.056f) * Hlsl.Sign(q.X) / 0.020f;
            ny = 0.4f;
        }
        if (Hlsl.Abs(ax - 0.104f) < 0.0072f) nx = (ax - 0.104f) * Hlsl.Sign(q.X) / 0.0045f;

        float shade = 0.72f + 0.42f * nx * side + 0.25f * ny;
        shade *= 1f - 0.10f * Hlsl.Step(0.82f, Hlsl.Abs(Hlsl.Sin(nx * 14f))) * Hlsl.Step(0.048f, q.Y) * Hlsl.Step(ax, 0.037f);
        near *= Hlsl.Lerp(1f, Hlsl.Clamp(shade, 0.35f, 1.5f), inside);

        float bay = Hlsl.Abs(Hlsl.Frac(q.X / 0.0131f) - 0.5f) * 0.0131f;
        float arch = (1f - Hlsl.Step(0.0026f, bay)) * Hlsl.Step(0.009f, q.Y) * Hlsl.Step(q.Y, 0.0215f - bay * bay * 500f) * Hlsl.Step(ax, 0.094f);
        float drum = (1f - Hlsl.Step(0.0011f, Hlsl.Abs(Hlsl.Frac(q.X / 0.0056f) - 0.5f) * 0.0056f)) * Hlsl.Step(0.041f, q.Y) * Hlsl.Step(q.Y, 0.0465f) * Hlsl.Step(ax, 0.035f);
        float opening = Hlsl.Max(arch, drum) * inside;

        near += new float3(0.52f, 0.32f, 0.12f) * (inside * night * 0.62f * Hlsl.Exp(-q.Y * 11f) * Hlsl.Clamp(0.95f - 0.45f * nx * nx + 0.15f * ny, 0.25f, 1.2f));
        near = Hlsl.Lerp(near, near * 0.42f + new float3(1f, 0.70f, 0.32f) * (night * 0.9f), opening);
        return Hlsl.Lerp(c, near + glow * (win * 0.8f * (1f - inside)), l.Y);
    }

    private float3 Water(float2 u)
    {
        float w = (horizon - u.Y) / horizon;
        float z = 1f / (w + 0.035f);
        float2 q = new float2((u.X - 0.5f) * Aspect() * z * 2.6f, z * 7f);
        float n = Fbm(q + new float2(time * 0.10f, time * 0.35f)) - 0.5f;
        float n2 = Fbm(q * 2.3f - new float2(time * 0.17f, time * 0.22f)) - 0.5f;
        float2 v = new float2(
            u.X + (n * 0.5f + n2) * 0.030f * (0.25f + w),
            Hlsl.Max(horizon + w * horizon * 0.80f + (n + n2 * 0.7f) * 0.13f * (0.10f + w), horizon + 0.001f));
        float3 c = Scene(v, false) * Hlsl.Lerp(0.80f, 0.50f, w) + new float3(0.004f, 0.012f, 0.016f) * Hlsl.Lerp(0.3f, 1.6f, Day());

        float sx = (u.X - sun.X) * Aspect();
        float wd = 0.022f + w * 0.15f;
        float glint = Hlsl.Exp(-sx * sx / (wd * wd)) * Hlsl.SmoothStep(-0.03f, 0.03f, sun.Z);
        c += SunColor(sun.Z) * (glint * (Hlsl.SmoothStep(0.06f, 0.30f, n + n2 * 0.9f) * 2.2f + 0.10f) * Hlsl.Lerp(1.2f, 0.5f, w));
        return c * Hlsl.Lerp(0.72f, 1f, Hlsl.SmoothStep(0f, 0.03f, w));
    }

    public float4 Execute()
    {
        float2 u = new float2(ThreadIds.X + 0.5f, res.Y - ThreadIds.Y - 0.5f) / res;
        float3 c;
        if (u.Y > horizon) c = Scene(u, true);
        else c = Water(u);

        float lum = Hlsl.Dot(c, new float3(0.25f, 0.6f, 0.15f));
        c = Hlsl.Max(Hlsl.Lerp(lum, c, Hlsl.Lerp(1.38f, 0.82f, Hlsl.SmoothStep(0.35f, 1.8f, lum))), 0f);
        c = Hlsl.Pow(1f - Hlsl.Exp(-c), 1f / 2.2f);
        c = Hlsl.Lerp(c, c * c * (3f - 2f * c), 0.35f);
        c += (Hash(new float2(ThreadIds.X, ThreadIds.Y)) - 0.5f) / 200f; // dither away banding
        return new float4(Hlsl.Saturate(c), 1f);
    }
}
