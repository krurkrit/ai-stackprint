// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>One text of <c>default/strings.json</c>.</summary>
/// <param name="Text">The English text.</param>
/// <param name="Note">What a translator should know about it.</param>
/// <param name="Safety">It is in a dialog that asks before something is sent, changed or deleted: a changed translation is reviewed first.</param>
public sealed record EnglishText(LanguageText Text, string? Note, bool Safety);
