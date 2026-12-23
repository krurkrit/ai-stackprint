// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

internal static partial class Dialogs
{
    /// <summary>What the picker of the Value chart was closed with on Apply; <paramref name="Names"/> null: the best run of each model.</summary>
    internal sealed record RunPick(HashSet<string>? Names);

    /// <summary>Asks which runs the Value chart shows; null when cancelled.</summary>
    public static Task<RunPick?> ValueRuns(Window owner, ValueMap map, IEnumerable<string> picked) => RunPicker(map, picked).ShowDialog<RunPick?>(owner);

    /// <summary>
    /// A search box, then a table of the models, each with a check box for all its runs (checked, partly checked or not). A row with effort levels opens and closes
    /// on a click and shows one box per level on one line; a row of a model with one run checks or unchecks it.
    /// </summary>
    internal static Window RunPicker(ValueMap map, IEnumerable<string> picked)
    {
        var names = map.Points.Select(p => p.Name).Where(picked.ToHashSet().Contains).ToHashSet();   // a run a later download dropped is left out
        var open = new HashSet<string>();   // the models whose effort levels show
        var list = new ContentControl();
        var search = SearchBox("Search models");
        var count = Txt("", TextSize.Description, false, Muted);
        Col[] cols = [new("Model", "3*"), new("Provider", "2*"), new("Selected", "*", true)];

        void Pick(IEnumerable<string> next)
        {
            var copy = next.ToList();
            names.Clear();
            names.UnionWith(copy);
            Fill();
        }

        IEnumerable<TableRow> Rows(IGrouping<string, ValuePoint> model)
        {
            var runs = model.OrderBy(p => p.Cost).ToList();
            var all = runs.Select(p => p.Name).ToList();
            var on = all.Count(names.Contains);
            var many = runs.Count > 1;
            var shown = open.Contains(model.Key);
            void Check() => Pick(on < all.Count ? names.Union(all) : names.Except(all));
            void Toggle()
            {
                if (!open.Remove(model.Key))
                {
                    open.Add(model.Key);
                }

                Fill();
            }

            var arrow = Icon(shown ? "chevron_down" : "chevron_right", IconSize.XS).With(i => i.Opacity = many ? 1 : 0);
            yield return new TableRow(
                [
                    Row(arrow, RunBox(model.Key, on == 0 ? false : on == all.Count ? true : null, 0, Check)),
                    Txt(Providers.Name(runs[0].Provider), TextSize.TableCell),
                    Txt($"{on} of {all.Count}", TextSize.TableCell)
                ],
                many ? Toggle : Check);
            if (!many || !shown)
            {
                yield break;
            }

            var efforts = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(Space.XXXL, 0, 0, 0) };
            foreach (var run in runs)
            {
                var ticked = names.Contains(run.Name);
                efforts.Children.Add(RunBox(run.Effort == "" ? "default" : run.Effort.ToLowerInvariant(), ticked, Space.XL,
                    () => Pick(ticked ? names.Except([run.Name]) : names.Union([run.Name]))));
            }

            Grid.SetColumnSpan(efforts, cols.Length);
            yield return new TableRow([efforts]);
        }

        void Fill()
        {
            count.Text = $"{names.Count} of {map.Points.Count} runs";
            var find = search.Text?.Trim() ?? "";
            var models = map.Points.GroupBy(p => p.Model).Where(g => g.Key.Contains(find, StringComparison.OrdinalIgnoreCase)).OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase);
            list.Content = Table.Build(cols, models.SelectMany(Rows), "No model matches.");
        }

        search.TextChanged += (_, _) => Fill();
        var body = new StackPanel
        {
            Spacing = Space.M,
            Children =
            {
                search,
                Row(Btn("All", () => Pick(map.Points.Select(p => p.Name))), Btn("Best of each", () => Pick(map.BestRuns())), Btn("None", () => Pick([])), count),
                new ScrollViewer { Content = list, Height = Heights.Viewer }
            }
        };
        // The best run of each model is the default, not a list of names: saved as such, so new models show
        Window? w = null;
        w = Shell("Models on the chart", body, Btn("Cancel", () => w!.Close(null)).With(b => b.IsCancel = true),
            Btn("Apply", () => w!.Close(new RunPick(names.SetEquals(map.BestRuns()) ? null : [.. names])), true));
        Fill();
        return w;
    }

    private static CheckBox RunBox(string text, bool? on, double gap, Action click)
    {
        var box = new CheckBox
        {
            Content = Txt(text, TextSize.Body),
            IsChecked = on,
            Margin = new Thickness(0, 0, gap, 0)
        };
        box.Click += (_, _) => click();
        return box;
    }
}
