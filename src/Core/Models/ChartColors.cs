// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Models;

/// <summary>
/// How a chart gets colors past the palette (<see cref="ThemeColors.Chart"/>): one of the <see cref="Modes"/>, with the values it uses
/// (<see cref="Services.PaletteGenerator"/>). The defaults and what each value means are in default/settings.json.
/// </summary>
public class ChartColors
{
    public const string Gray = "gray", PhaseLoop = "phaseLoop", GoldenAngle = "goldenAngle", HueStep = "hueStep", ArcSpan = "arcSpan", Ramp = "ramp", Combined = "combined";

    /// <summary>Every mode, in the order Settings lists them.</summary>
    public static readonly string[] Modes = [Gray, PhaseLoop, GoldenAngle, HueStep, ArcSpan, Ramp, Combined];

    public string Mode { get; set; } = "";

    /// <summary>Colors per round (k; n in the modes that split a range): every mode but golden angle. Each later round falls between the colors before it.</summary>
    public int PerRound { get; set; }

    /// <summary>Lightness added each round (phase-shifted loop) or to every second color (golden angle), −1 to 1.</summary>
    public double LightnessStep { get; set; }

    /// <summary>Chroma added each round (phase-shifted loop).</summary>
    public double ChromaStep { get; set; }

    /// <summary>Degrees the hue turns from the first color to the last (arc span, combined).</summary>
    public double HueSpan { get; set; }

    /// <summary>The last color's lightness (0 to 1) and chroma (ramp, combined).</summary>
    public double LightnessEnd { get; set; }

    public double ChromaEnd { get; set; }
}
