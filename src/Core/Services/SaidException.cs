// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>Something could not be done, for a reason the app words itself: the page shows <see cref="Said"/> in the language on screen; the message is English, for logs.</summary>
public sealed class SaidException(Phrase said) : IOException(said.English)
{
    public Phrase Said { get; } = said;
}
