// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One file of <see cref="OwnLanguages.List()"/>: the language, or why it cannot be read.</summary>
public sealed record OwnLanguageFile(string Id, string Path, OwnLanguage? Language, Phrase? Error, DateTime Changed);
