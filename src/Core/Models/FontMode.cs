// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json.Serialization;

namespace AiStackprint.Models;

/// <summary>How one field of a font setting gets its value.</summary>
[JsonConverter(typeof(FontModeConverter))]
public enum FontMode
{
    /// <summary>The setting's own value.</summary>
    Set,
    /// <summary>The parent's resolved value ("Use Body").</summary>
    Link,
    /// <summary>The parent's resolved value plus an offset (size and weight only).</summary>
    Adjust
}
