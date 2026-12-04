// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>A long-context price: a request whose input is over <see cref="Tokens"/> is priced at this tier; a field left out uses the base price.</summary>
public sealed class PriceTier : ModelPrice
{
    public long Tokens { get; set; }
}
