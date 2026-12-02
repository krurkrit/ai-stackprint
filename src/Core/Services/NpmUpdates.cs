// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text.Json;
using System.Text.RegularExpressions;

using AiStackprint.Models;

namespace AiStackprint.Services;

/// <summary>
/// Apps published as an npm package (Claude Code, Gemini CLI, Qwen Code, OpenCode …): the latest version is asked of registry.npmjs.org, one request per package that
/// names only the package. The installed version is read from files, never by running the app: the global npm package's package.json, else the newest name in the
/// app's own versions folder (a native install keeps one entry per version). An app installed some other way (Codex's own installer records no version) says it cannot be checked.
/// </summary>
public sealed partial class NpmUpdates(Func<IEnumerable<string>>? roots = null) : IUpdateSource
{
    public const string RegistryHost = "registry.npmjs.org";
    private const int MaxReply = 200_000;

    public string Id => "npm";
    public string? Host => RegistryHost;
    public string UsedFor => "Apps installed from npm, and their native installs";

    /// <summary>A package name as npm writes it: lowercase, an optional @scope/. Anything else is never put in a URL or a command.</summary>
    [GeneratedRegex(@"^(@[a-z0-9][a-z0-9._-]*/)?[a-z0-9][a-z0-9._-]*$")]
    internal static partial Regex PackageName();

    public async Task<IReadOnlyList<UpdateItem>> CheckAsync(UpdateContext context, CancellationToken ct)
    {
        var res = new List<UpdateItem>();
        var latest = new Dictionary<string, string?>(StringComparer.Ordinal);   // one request per package
        foreach (var d in context.Defs.Where(d => d.Update?.Npm is { } n && PackageName().IsMatch(n)))
        {
            var package = d.Update!.Npm!;
            var (installed, via) = Installed(d, context, (roots ?? GlobalRoots).Invoke());
            if (installed == null && via == null && !context.Items.Any(i => i.App == d.Id))
            {
                continue;   // not installed on this computer
            }

            var source = $"npm package {package}";
            if (installed == null)
            {
                res.Add(new("App", package, d.Name, d.Id, null, null, UpdateStatus.Unknown, "its version is not recorded where AI Stackprint can read it", source));
                continue;
            }

            if (!latest.TryGetValue(package, out var version))
            {
                latest[package] = version = await Latest(context.Http, package, ct).ConfigureAwait(false);
            }

            res.Add(version == null
                ? new("App", package, d.Name, d.Id, installed, null, UpdateStatus.Unknown, "the registry has no version of this package", source)
                : new("App", package, d.Name, d.Id, installed, version, UpdateStatus.Of(installed, version), null, source) { Via = via });
        }

        return res;
    }

    /// <summary>The installed version and how it was installed ("npm" for a global package; null for a versions folder): none when neither is found.</summary>
    internal static (string? Version, string? Via) Installed(AppDefinition d, UpdateContext context, IEnumerable<string> roots)
    {
        foreach (var root in roots)
        {
            var file = Path.Combine(root, d.Update!.Npm!.Replace('/', Path.DirectorySeparatorChar), "package.json");
            if (File.Exists(file) && PackageVersion(file) is { } v)
            {
                return (v, "npm");
            }
        }

        if (d.Update!.Versions is { Length: > 0 } folder && NewestEntry(Expand(folder, context.Home)) is { } newest)
        {
            return (newest, null);
        }

        return (null, null);
    }

    private static string? PackageVersion(string file)
    {
        try
        {
            using var doc = JsonDocument.Parse(ContextBudget.ReadText(file));
            return doc.RootElement.TryGetProperty("version", out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    /// <summary>The newest version among a folder's entry names (2.1.326, 2.1.332 …); names that are not versions are ignored.</summary>
    internal static string? NewestEntry(string folder)
    {
        if (!Directory.Exists(folder))
        {
            return null;
        }

        string? best = null;
        try
        {
            foreach (var name in Directory.EnumerateFileSystemEntries(folder).Select(Path.GetFileName).OfType<string>())
            {
                var stem = name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name[..^4] : name;
                if (Versions.Compare("0.0.0", stem) != VersionOrder.Different && (best == null || Versions.IsNewer(best, stem)))
                {
                    best = stem;
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return best;
    }

    private static string Expand(string path, string home) => path.StartsWith("~/", StringComparison.Ordinal) ? Path.Combine(home, path[2..].Replace('/', Path.DirectorySeparatorChar)) : PathUtil.Expand(path);

    /// <summary>The folders global npm packages live in on this computer (the ones that exist).</summary>
    internal static IEnumerable<string> GlobalRoots()
    {
        var home = PathUtil.Home;
        var all = new List<string>();
        if (Environment.GetEnvironmentVariable("NPM_CONFIG_PREFIX") is { Length: > 0 } prefix)
        {
            all.Add(OperatingSystem.IsWindows() ? Path.Combine(prefix, "node_modules") : Path.Combine(prefix, "lib", "node_modules"));
        }

        if (OperatingSystem.IsWindows())
        {
            all.Add(Path.Combine(PathUtil.SystemFolder(Environment.SpecialFolder.ApplicationData), "npm", "node_modules"));
        }
        else
        {
            all.AddRange(["/usr/local/lib/node_modules", "/usr/lib/node_modules", "/opt/homebrew/lib/node_modules", Path.Combine(home, ".npm-global", "lib", "node_modules")]);
            var nvm = Path.Combine(home, ".nvm", "versions", "node");
            if (Directory.Exists(nvm))
            {
                all.AddRange(Directory.EnumerateDirectories(nvm).Select(v => Path.Combine(v, "lib", "node_modules")));
            }
        }

        return all.Where(Directory.Exists);
    }

    /// <summary>The latest version npm lists for a package, or null when the registry has none (404) or the reply is not a version.</summary>
    private static async Task<string?> Latest(HttpClient http, string package, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, $"https://{RegistryHost}/{package.Replace("/", "%2F", StringComparison.Ordinal)}/latest");
        req.Headers.UserAgent.ParseAdd("AiStackprint/" + UpdateCheck.Current);
        req.Headers.Accept.ParseAdd("application/json");
        using var res = await http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        if (res.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        if (!res.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"{RegistryHost} answered {(int)res.StatusCode}.", null, res.StatusCode);
        }

        if (res.Content.Headers.ContentLength > MaxReply)
        {
            throw new HttpRequestException($"{RegistryHost} sent a larger reply than expected.");
        }

        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
        return doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("version", out var v) && v.ValueKind == JsonValueKind.String
            && Versions.Compare("0.0.0", v.GetString()) != VersionOrder.Different ? v.GetString() : null;
    }
}
