// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Text;

namespace AiStackprint.Services;

/// <summary>Reads text from a server up to a number of bytes: an answer without end cannot fill the memory.</summary>
internal sealed class LimitedReader(Stream from, int most) : IDisposable
{
    private readonly StreamReader _text = new(from, Encoding.UTF8);
    private readonly char[] _block = new char[8192];
    private readonly StringBuilder _line = new();
    private int _at, _have, _read;

    /// <summary>The next line, or null at the end.</summary>
    public async Task<string?> Line(CancellationToken ct)
    {
        while (true)
        {
            var end = Array.IndexOf(_block, '\n', _at, _have - _at);
            if (end >= 0)
            {
                _line.Append(_block, _at, end - _at);
                _at = end + 1;
                return Take();
            }

            _line.Append(_block, _at, _have - _at);
            if (!await More(ct).ConfigureAwait(false))
            {
                return _line.Length > 0 ? Take() : null;
            }
        }
    }

    public async Task<string> ReadToEnd(CancellationToken ct)
    {
        do
        {
            _line.Append(_block, _at, _have - _at);
        }
        while (await More(ct).ConfigureAwait(false));
        return Take();
    }

    private string Take()
    {
        var s = _line.ToString().TrimEnd('\r');
        _line.Clear();
        return s;
    }

    private async Task<bool> More(CancellationToken ct)
    {
        (_at, _have) = (0, await _text.ReadAsync(_block, ct).ConfigureAwait(false));
        _read += _have;
        return _read > most ? throw new SaidException(Phrase.Of("serverTest.tooLong")) : _have > 0;
    }

    public void Dispose() => _text.Dispose();
}
