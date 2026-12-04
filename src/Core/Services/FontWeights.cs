// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>Names of the standard weights, as shown in the lists: <c>Normal (400)</c>, <c>Bold (700)</c>.</summary>
public static class FontWeights
{
    public static string Label(double weight)
    {
        var w = (int)Math.Round(weight);
        var name = w switch
        {
            100 => "Thin",
            200 => "ExtraLight",
            300 => "Light",
            400 => "Normal",
            500 => "Medium",
            600 => "SemiBold",
            700 => "Bold",
            800 => "ExtraBold",
            900 => "Black",
            _ => "Weight"
        };
        return $"{name} ({w})";
    }
}
