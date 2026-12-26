// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Languages;

// dotnet run --project tools/Languages -- check <from> <to> --author <GitHub name> [--report <full.md>] [--summary <short.md>]
// dotnet run --project tools/Languages -- list [<commit>] [--out languages/index.json]
// Exit 0: fine; 1: the pull request has errors; 2: wrong arguments. What a file says is never printed (GitHub reads commands from the output), only written to the reports.
var values = args.TakeWhile(a => !a.StartsWith("--", StringComparison.Ordinal)).ToList();
var opt = new Dictionary<string, string>(StringComparer.Ordinal);
for (var i = values.Count; i + 1 < args.Length; i += 2)
{
    opt[args[i]] = args[i + 1];
}

switch (values)
{
    case ["check", var from, var to] when opt.TryGetValue("--author", out var author):
        const int SummaryBytes = 900 * 1024;   // GitHub takes 1 MB for a step
        var result = PullRequestCheck.Run(Repository.Changes(from, to), author);
        if (opt.TryGetValue("--report", out var full))
        {
            File.WriteAllText(full, Report.Write(result));
        }

        if (opt.TryGetValue("--summary", out var summary))
        {
            File.AppendAllText(summary, Report.Write(result, SummaryBytes));
        }

        Console.WriteLine($"{result.Files.Count} language files, {result.ErrorCount} errors, {result.WarningCount} warnings. Details are in the run summary.");
        return result.ErrorCount > 0 ? 1 : 0;

    case ["list", .. var rest] when rest.Count <= 1:
        var (json, leftOut) = LanguageIndex.Build(Repository.Languages(rest.Count == 1 ? rest[0] : "HEAD"));
        File.WriteAllText(opt.GetValueOrDefault("--out", LanguagePath.Index), json);
        foreach (var (path, _) in leftOut)
        {
            Console.WriteLine($"::warning::{path} cannot be read and is left out of the list.");   // the name has passed LanguagePath.Locale
        }

        return 0;

    default:
        Console.Error.WriteLine("Usage: check <from> <to> --author <name> [--report <file>] [--summary <file>] | list [<commit>] [--out <file>]");
        return 2;
}
