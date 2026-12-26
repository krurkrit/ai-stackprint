// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>Names of the standard weights, as shown in the lists: <c>Normal (400)</c>, <c>Bold (700)</c>.</summary>
public static class FontWeights
{
    public static Phrase Label(double weight)
    {
        var w = (int)Math.Round(weight);
        var name = w switch
        {
            100 => Phrase.Of("fonts.weight.thin"),
            200 => Phrase.Of("fonts.weight.extraLight"),
            300 => Phrase.Of("fonts.weight.light"),
            400 => Phrase.Of("fonts.weight.normal"),
            500 => Phrase.Of("fonts.weight.medium"),
            600 => Phrase.Of("fonts.weight.semiBold"),
            700 => Phrase.Of("fonts.weight.bold"),
            800 => Phrase.Of("fonts.weight.extraBold"),
            900 => Phrase.Of("fonts.weight.black"),
            _ => Phrase.Of("fonts.weight.other")
        };
        return Phrase.Of("fonts.weight", ("name", name), ("weight", w));
    }
}
