// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>
/// The web images of a previewed document, fetched only while <see cref="Models.Settings.LoadWebImages"/> is on: a plain HTTPS GET of the
/// address written in the file, without cookies, kept in memory only. This computer's own addresses are never asked.
/// </summary>
public static class WebImages
{
    private const int MaxBytes = 5 << 20;
    private const int MaxKept = 50;

    /// <summary>Tests give it a client that answers from a function.</summary>
    internal static HttpClient Http { get; set; } = new(new SocketsHttpHandler { UseCookies = false }) { Timeout = TimeSpan.FromSeconds(10), MaxResponseContentBufferSize = MaxBytes };

    private static readonly Dictionary<string, Task<byte[]?>> _kept = [];

    public static bool IsWeb(string source) => source.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || source.StartsWith("http://", StringComparison.OrdinalIgnoreCase);

    /// <summary>The image's bytes; null when it is not HTTPS, points at this computer, is too large or cannot be read.</summary>
    public static Task<byte[]?> Get(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || uri.IsLoopback)
        {
            return Task.FromResult<byte[]?>(null);
        }

        lock (_kept)
        {
            if (!_kept.TryGetValue(uri.AbsoluteUri, out var task) || (task.IsCompletedSuccessfully && task.Result == null))
            {
                if (_kept.Count >= MaxKept)
                {
                    _kept.Clear();
                }

                _kept[uri.AbsoluteUri] = task = Read(uri);
            }

            return task;
        }
    }

    private static async Task<byte[]?> Read(Uri uri)
    {
        try
        {
            return await Http.GetByteArrayAsync(uri).ConfigureAwait(false);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or IOException)
        {
            return null;
        }
    }
}
