// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text;

using AiStackprint.Services;

namespace AiStackprint.Languages;

/// <summary>A language file from the bytes git has.</summary>
internal static class LanguageReader
{
    private static readonly UTF8Encoding _strict = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>The language, or in English why the file cannot be used.</summary>
    public static (LanguageFile? File, string? Error) Read(string path, byte[] bytes)
    {
        string json;
        try
        {
            json = _strict.GetString(bytes);
        }
        catch (DecoderFallbackException) { return (null, "The file is not UTF-8."); }

        if (json.StartsWith('\uFEFF'))
        {
            return (null, "The file starts with a byte order mark: save it as UTF-8 without BOM.");
        }

        var (file, why) = LanguageFile.Read(json);
        if (file == null)
        {
            return (null, why!.English);
        }

        return file.Locale == LanguagePath.Locale(path) ? (file, null) : (null, $"The file says locale \"{file.Locale}\", its name says \"{LanguagePath.Locale(path)}\".");
    }
}
