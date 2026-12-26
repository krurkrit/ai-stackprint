// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Project page: Claude Code's permission rules and settings from every level that sets them, with the level that wins. Shown only when a settings file exists.</summary>
internal class ClaudeSettingsSection(Ctx x)
{
    private string? _project;
    private object? _scan;
    private ClaudeSettingsInfo? _info;

    private static string EffectName(string effect) => effect switch
    {
        "allow" => T.Get("claudeSettings.effect.allow"),
        "ask" => T.Get("claudeSettings.effect.ask"),
        "deny" => T.Get("claudeSettings.effect.deny"),
        _ => effect
    };

    public Control Build(string project)
    {
        if (_project != project || !ReferenceEquals(_scan, x.S.Items))
        {
            _project = project;
            _scan = x.S.Items;
            _info = ClaudeSettings.Read(x.S.Defs, project, PathUtil.Home);
        }

        if (!_info!.Any)
        {
            return new Panel();
        }

        var rules = _info.Rules.Select(r => new TableRow(
        [
            Mono(r.Rule), Txt(Levels.Name(r.Level), TextSize.TableCell), Chip(EffectName(r.Effect), r.Effect == "deny" ? ErrorMark : r.Effect == "ask" ? WarningMark : Accent),
            Txt(r.Note ?? "", TextSize.TableCell, false, r.Note?.StartsWith("Never", StringComparison.Ordinal) == true ? WarningKey : Muted), IconBtn("open", T.Get("common.openFile"), () => PathUtil.OpenFile(r.File))
        ]));
        var settings = _info.Settings.Select(s => new TableRow(
        [
            Txt(s.Key, TextSize.Body, true), Txt(Levels.Name(s.Level), TextSize.TableCell), Mono(s.Value), Txt(s.Overrides == null ? "" : T.Get("claudeSettings.overrides", ("level", string.Join(", ", s.Overrides.Split(", ").Select(Levels.Name)))), TextSize.TableCell, false, Muted),
            IconBtn("open", T.Get("common.openFile"), () => PathUtil.OpenFile(s.File))
        ]));
        var body = new StackPanel
        {
            Spacing = Space.L,
            Children =
            {
                Txt(T.Get("claudeSettings.levels"), TextSize.Description, false, Muted),
                Title(T.Get("claudeSettings.rules", ("number", _info.Rules.Count)), TextSize.Subtitle),
                Table.Build([Cols.Name(T.Get("permissions.column.rule"), "3*"), Cols.Level(), Cols.Type(T.Get("claudeSettings.effect")), new Col(T.Get("column.note"), "2*"), Cols.Action()], rules, T.Get("claudeSettings.rules.none")),
                Title(T.Get("claudeSettings.settings", ("number", _info.Settings.Count)), TextSize.Subtitle),
                Table.Build([Cols.Name(T.Get("claudeSettings.setting"), "1.4*"), Cols.Level(), new Col(T.Get("claudeSettings.value"), "3*"), new Col(T.Get("column.note"), "2*"), Cols.Action()], settings, T.Get("claudeSettings.settings.none"))
            }
        };
        return Section("settings", T.Get("claudeSettings.title"), body);
    }
}
