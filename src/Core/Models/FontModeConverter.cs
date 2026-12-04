// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Serialization;

namespace AiStackprint.Models;

/// <summary>Writes the mode in camel case ("set", "link", "adjust"), as default/settings.json has it.</summary>
internal sealed class FontModeConverter : JsonStringEnumConverter<FontMode>
{
    public FontModeConverter() : base(System.Text.Json.JsonNamingPolicy.CamelCase) { }
}
