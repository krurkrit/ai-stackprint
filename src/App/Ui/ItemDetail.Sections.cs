// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal partial class ItemDetail
{
    /// <summary>Front matter key as a label: "metadata.version" → "Version", "allowed-tools" → "Allowed tools".</summary>
    private static string Label(string key)
    {
        var k = key[(key.LastIndexOf('.') + 1)..].Replace('-', ' ').Replace('_', ' ');
        return k.Length == 0 ? key : char.ToUpperInvariant(k[0]) + k[1..];
    }

    /// <summary>
    /// What a plugin brings (<see cref="PluginParts"/>: its manifest or its folders), with counts where its folder has them.
    /// Hooks, MCP and LSP servers run programs on this computer, so they are flagged.
    /// </summary>
    private WrapPanel? Contents()
    {
        int Count(string dir, string pattern)
        {
            var p = Path.Combine(Root, dir);
            return Directory.Exists(p) ? Directory.EnumerateFiles(p, pattern, SearchOption.AllDirectories).Count() : 0;
        }
        bool Has(string key) => It.Provides.Contains(key);
        var skills = x.S.Items.Count(i => i.Kind == "Skill" && i.Plugin == It.Name && i.App == It.App);
        var parts = new WrapPanel
        {
            ItemSpacing = Space.S,
            LineSpacing = Space.S
        };
        foreach (var (key, name, counted, n) in new[]
        {
            ("skills", "library.skills.title", "item.part.skills", skills),
            ("commands", "library.commands.title", "item.part.commands", Count("commands", "*.md")),
            ("agents", "library.agents.title", "item.part.agents", Count("agents", "*.md"))
        })
        {
            if (n > 0 || Has(key))
            {
                parts.Children.Add(Chip(n > 0 ? T.Get(counted, ("count", n)) : T.Get(name)));   // named in the manifest at another place: no count
            }
        }

        foreach (var (key, label, tip) in new[]
        {
            ("hooks", T.Get("item.part.hooks"), T.Get("item.part.hooks.tip")),
            ("mcp", T.Get("item.part.mcp"), T.Get("item.part.mcp.tip")),
            ("lsp", T.Get("item.part.lsp"), T.Get("item.part.lsp.tip"))
        })
        {
            if (Has(key))
            {
                parts.Children.Add(Chip(label, WarningMark).With(c => ToolTip.SetTip(c, tip)));
            }
        }

        return parts.Children.Count == 0 ? null : parts;
    }

    private static StackPanel Findings(List<Finding> f)
    {
        var sp = new StackPanel { Spacing = Space.S };
        foreach (var x in f)
        {
            sp.Children.Add(new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("Auto,*"),
                ColumnSpacing = Space.M,
                Children =
            {
                Icon(x.Warning ? "warning" : "info", IconSize.S).Themed(TextElement.ForegroundProperty, x.Warning ? WarningMark : Muted).With(i => i.VerticalAlignment = VerticalAlignment.Top),
                Txt(T.Get(x.Text), TextSize.Description).With(t => Grid.SetColumn(t, 1))
            }
            });
        }

        return sp;
    }

    /// <summary>App name that opens the app page. No logo: where the app is only a detail of a row, its name is enough.</summary>
    public static Control AppLink(Ctx x, string appId, string fallback, bool strong = false)
    {
        var d = x.S.Def(appId);
        // Reads as text until the pointer is on it: then the accent color says it opens something (no underline)
        var name = (strong ? Txt(d?.Name ?? fallback, TextSize.Body, true) : Txt(d?.Name ?? fallback, TextSize.TableCell)).With(t => t.VerticalAlignment = VerticalAlignment.Center);
        var b = new Border
        {
            Background = Avalonia.Media.Brushes.Transparent,
            Cursor = Hand,
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = name
        };
        ToolTip.SetTip(b, T.Get("item.openApp"));
        void Color(string key) => name.Themed(TextElement.ForegroundProperty, key);
        b.PointerEntered += (_, _) => Color(Accent);
        b.PointerExited += (_, _) => Color(W.Text);
        b.PointerReleased += (_, e) =>
        {
            if (e.InitialPressMouseButton == Avalonia.Input.MouseButton.Left)
            {
                e.Handled = true;
                x.Go("App:" + appId);
            }
        };
        return b.Keys(() => x.Go("App:" + appId));
    }
}
