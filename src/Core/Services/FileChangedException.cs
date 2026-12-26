// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>Thrown when a file changed on disk after it was opened for editing.</summary>
public class FileChangedException(string path) : SaidException(Phrase.Of("editor.fileChanged", ("file", Path.GetFileName(path))));
