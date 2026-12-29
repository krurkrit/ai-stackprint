// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace AiStackprint.Services;

/// <summary>The events of a <c>text/event-stream</c> answer.</summary>
internal sealed class ServerEvents(Stream from, int most) : IDisposable
{
    private readonly LimitedReader _lines = new(from, most);

    /// <summary>The next event with data, or null at the end.</summary>
    public async Task<(string Name, string Data)?> Next(CancellationToken ct)
    {
        var name = "message";
        var data = new List<string>();
        while (await _lines.Line(ct).ConfigureAwait(false) is { } line)
        {
            if (line.Length == 0)
            {
                if (data.Count > 0)
                {
                    return (name, string.Join('\n', data));
                }

                name = "message";
                continue;
            }

            var colon = line.IndexOf(':', StringComparison.Ordinal);
            var value = colon < 0 ? "" : line[(colon + 1)..];
            value = value.StartsWith(' ') ? value[1..] : value;
            switch (colon < 0 ? line : line[..colon])
            {
                case "event":
                    name = value;
                    break;
                case "data":
                    data.Add(value);
                    break;
                default:
                    break;   // a comment, an id or a retry time
            }
        }

        return data.Count > 0 ? (name, string.Join('\n', data)) : null;
    }

    public void Dispose() => _lines.Dispose();
}
