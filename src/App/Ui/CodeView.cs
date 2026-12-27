// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Styling;

using AvaloniaEdit;
using AvaloniaEdit.Editing;
using AvaloniaEdit.TextMate;

using TextMateSharp.Grammars;

namespace AiStackprint.Ui;

/// <summary>
/// Text area with syntax highlighting (AvaloniaEdit + TextMate grammars, both MIT).
/// The only file that touches AvaloniaEdit; the rest of the UI uses this class.
/// </summary>
internal sealed partial class CodeView : Border, IDisposable
{
    private static RegistryOptions? _registry;
    private static SharedGrammars? _shared;
    private static RegistryOptions Registry => _registry ??= new RegistryOptions(ThemeName.LightPlus);
    /// <summary>Every view's highlighter reads grammars through this, so each grammar is parsed once, not once per view (Markdown and shell embed dozens of languages: ~15 MB each).</summary>
    private static SharedGrammars Shared => _shared ??= new SharedGrammars(Registry);
    private static int _live;   // installed highlighters; the grammars are dropped when the last one goes
    private bool _disposed;

    /// <summary>
    /// true = keep highlighting while detached until the owner calls <see cref="Dispose"/> (the log viewer's raw view, which is re-attached on every page rebuild).
    /// Default: the highlighter and its grammars are released when the view leaves the screen and set up again if it comes back.
    /// </summary>
    public bool KeepOnDetach { get; init; }

    /// <summary>true = only as tall as its text (and never more than the room given), for a file shown inside a page.</summary>
    public bool FitText { get; init; }

    private readonly TextEditor _editor;
    private readonly string? _scope;
    private TextMate.Installation? _textMate;   // only while on screen: a highlighter holds its own compiled copy of the grammar (~15 MB for Markdown or shell)

    /// <summary>AvaloniaEdit's control templates; add once to Application.Styles.</summary>
    public static IStyle EditorStyles() => new StyleInclude(new Uri("avares://AiStackprint/")) { Source = new Uri("avares://AvaloniaEdit/Themes/Fluent/AvaloniaEdit.xaml") };

    /// <param name="path">File name or extension (".cs") that picks the grammar.</param>
    /// <param name="lineNumbers">Show line numbers (padded from the edge).</param>
    /// <param name="compact">Code block inside other content: no inner scrolling vertically, grows to fit up to MaxHeight.</param>
    public CodeView(string path, bool readOnly = true, bool lineNumbers = true, bool compact = false)
    {
        _editor = new TextEditor
        {
            IsReadOnly = readOnly,
            ShowLineNumbers = lineNumbers,
            WordWrap = false,
            FontFamily = Ui.Theme.Mono,
            FontSize = Ui.Theme.MonoSize,
            FontWeight = Ui.Theme.MonoWeight,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = compact ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto,
            Padding = new Thickness(lineNumbers ? 0 : Space.M, Space.XS, Space.XS, Space.XS)
        }.Themed(TemplatedControl.BackgroundProperty, W.Background).Themed(TemplatedControl.ForegroundProperty, W.Text);
        _editor.TextArea.Themed(TextArea.SelectionBrushProperty, W.SelectionKey);
        _editor.TextArea.SelectionForeground = null;   // keep syntax colors readable inside the selection
        if (lineNumbers)
        {
            foreach (var m in _editor.TextArea.LeftMargins.OfType<LineNumberMargin>())
            {
                m.Margin = new Thickness(Space.L, 0, Space.M, 0);   // space from the edge and from the text
            }
        }

        if (compact)
        {
            MaxHeight = Heights.Viewer;
            _editor.TemplateApplied += (_, e) => RoomForBar(e.NameScope.Find<ScrollViewer>("PART_ScrollViewer"));
        }

        _scope = Language(path) is { } lang ? Registry.GetScopeByLanguageId(lang.Id) : null;
        ActualThemeVariantChanged += (_, _) => ApplyTheme();
        AttachedToVisualTree += (_, _) => Install();
        DetachedFromVisualTree += (_, _) => { if (!KeepOnDetach) { Uninstall(); } };
        Child = _editor;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var size = base.MeasureOverride(availableSize);
        return FitText ? size.WithHeight(Math.Min(size.Height, _editor.TextArea.TextView.DocumentHeight + Space.XXL)) : size;   // XXL: the padding and a sideways bar
    }

    /// <summary>
    /// The sideways scroll bar is drawn over the text: a block with a line too wide gets room under its last line. The editor knows only the width of the lines
    /// it shows, and the room can push the wide one out of a cut-off block: the room then stays (until the block's width changes), or it would come and go in
    /// every layout pass, which ends the app ("Infinite layout loop detected").
    /// </summary>
    private void RoomForBar(ScrollViewer? scroll)
    {
        if (scroll == null)
        {
            return;
        }

        var wideAt = double.NaN;   // the block's width when a line was last too wide for it
        scroll.ScrollChanged += (_, _) =>
        {
            var width = scroll.Viewport.Width;
            if (scroll.Extent.Width > width + 1)
            {
                wideAt = width;
            }

            var bottom = Math.Abs(width - wideAt) < 0.5 ? Space.XL : Space.XS;
            if (Math.Abs(_editor.Padding.Bottom - bottom) > 0.5)
            {
                _editor.Padding = new Thickness(_editor.Padding.Left, _editor.Padding.Top, _editor.Padding.Right, bottom);
            }
        };
    }

    /// <summary>Grammar for a file. TOML has no bundled grammar, so it uses INI; JSON lines use JSON; .txt logs use the log grammar.</summary>
    private static Language? Language(string path)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant() switch { ".toml" => ".ini", ".jsonl" => ".json", ".txt" => ".log", "" => ".md", var e => e };
        return Registry.GetLanguageByExtension(ext);
    }

    private void ApplyTheme() => _textMate?.SetTheme(Registry.LoadTheme(CodeThemes.Current(ActualThemeVariant == ThemeVariant.Dark)));   // the set Appearance › Colors picked for this theme

    private void Install()
    {
        if (_disposed || _textMate != null)
        {
            return;
        }

        _textMate = _editor.InstallTextMate(Shared);
        if (_scope != null)
        {
            _textMate.SetGrammar(_scope);
        }

#pragma warning disable S2696 // the grammar cache and its user count are shared by all code views on purpose
        _live++;
#pragma warning restore S2696
        ApplyTheme();
    }

    private void Uninstall()
    {
        if (_textMate == null)
        {
            return;
        }

        _textMate.Dispose();
        _textMate = null;
#pragma warning disable S2696 // see Install
        if (--_live <= 0)
        {
            _live = 0;
            _registry = null;
            _shared = null;
            MemoryTrim.Request();
        }
#pragma warning restore S2696   // the grammars are the largest thing the app loads
    }

    /// <summary>Releases the highlighter for good and, with the last view, the loaded grammars. Safe to call twice.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _flashTimer?.Stop();
        Uninstall();
    }

    /// <summary>Grammar source shared by all views: parsed grammars are kept and handed to each highlighter (TextMate copies before compiling, so sharing is safe).</summary>
    private sealed class SharedGrammars(RegistryOptions inner) : TextMateSharp.Registry.IRegistryOptions
    {
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, TextMateSharp.Internal.Types.IRawGrammar> _grammars = new();
        public TextMateSharp.Internal.Types.IRawGrammar GetGrammar(string scopeName) => _grammars.GetOrAdd(scopeName, inner.GetGrammar);
        public TextMateSharp.Themes.IRawTheme GetTheme(string scopeName) => inner.GetTheme(scopeName);
        public ICollection<string> GetInjections(string scopeName) => inner.GetInjections(scopeName);
        public TextMateSharp.Themes.IRawTheme GetDefaultTheme() => inner.GetDefaultTheme();
    }

}
