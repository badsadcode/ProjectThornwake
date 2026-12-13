using Godot;
using System.Globalization;

// F8 look debug: the first press shows the live atmosphere values on screen; each further press
// switches one layer off (named on screen) so you can see which one makes a view bland; the last
// press returns to normal. For judging the look together from screenshots.
public partial class Main
{
    static readonly string[] lookModes = ["", "values", "no fog", "no height fog", "no volumetric fog", "no distance haze", "no bloom"];
    int lookDebug;
    string lookValues = "";

    void CycleLookDebug()
    {
        lookDebug = (lookDebug + 1) % lookModes.Length;
        Tell(lookDebug == 0 ? "Look debug off" : $"Look debug   ·   {lookModes[lookDebug]}");
    }

    // Called at the end of Light(): records the values, then switches off the chosen layer.
    void ApplyLookDebug(float mist, float twilight)
    {
        env.GlowEnabled = true;
        if (lookDebug == 0) { lookValues = ""; return; }
        lookValues = string.Create(CultureInfo.InvariantCulture,
            $"{lookModes[lookDebug].ToUpperInvariant()}   ·   {data.Hour:00.0} h   rain {storm:0.00}   mist {mist:0.00}   twilight {twilight:0.00}   ·   " +
            $"fog {env.FogDepthBegin:0}–{env.FogDepthEnd:0} m  curve {env.FogDepthCurve:0.00}   height {env.FogHeightDensity:0.0000} at {env.FogHeight:0} m   " +
            $"volume {(env.VolumetricFogEnabled ? env.VolumetricFogDensity : 0):0.000}   haze {env.FogAerialPerspective:0.00}   exposure {env.TonemapExposure:0.00}");
        switch (lookModes[lookDebug])
        {
            case "no fog": env.FogDensity = 0; env.FogHeightDensity = 0; break;
            case "no height fog": env.FogHeightDensity = 0; break;
            case "no volumetric fog": env.VolumetricFogEnabled = false; break;
            case "no distance haze": env.FogAerialPerspective = 0; break;
            case "no bloom": env.GlowEnabled = false; break;
        }
    }
}
