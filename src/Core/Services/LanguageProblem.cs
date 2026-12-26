// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>A text of a language that cannot be used: English shows for it. <paramref name="Why"/> says it to the translator.</summary>
public sealed record LanguageProblem(string Id, Phrase Why);
