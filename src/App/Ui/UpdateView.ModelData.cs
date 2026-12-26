// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Avalonia.Controls;

using static AiStackprint.Ui.W;

namespace AiStackprint.Ui;

/// <summary>Settings › Updates › Model data: the data in use, the last check and Check now. The download is <see cref="ModelDataUpdate"/> in Core.</summary>
internal static partial class UpdateView
{
    private static Control ModelData(Ctx x)
    {
        var status = new ContentControl { Content = ModelDataStatus(x) };
        var result = new ContentControl();
        return new StackPanel
        {
            Spacing = Space.M,
            Children =
            {
                Title(T.Get("models.data"), TextSize.Body),
                status,
                Row(Btn(T.Get("modelData.check"), async () =>
                {
                    result.Content = Busy.Loading(T.Get("common.checking"), 14);
                    var r = await FetchModelData(x);
                    status.Content = ModelDataStatus(x);
                    result.Content = r.Ok
                        ? Txt(T.Get(r.Message), TextSize.Description, false, Muted)
                        : Row(Icon("warning", IconSize.S).Themed(Avalonia.Controls.Documents.TextElement.ForegroundProperty, WarningMark), Txt(T.Get(r.Message), TextSize.Description, false, Muted));
                }, false, "arrow_sync"), result)
            }
        };
    }

    private static TextBlock ModelDataStatus(Ctx x)
    {
        var t = ModelCatalog.Load();
        var from = t.Updated ?? T.Get("modelData.unknownDate");
        var data = t.Downloaded ? T.Get("modelData.downloaded", ("date", from), ("count", t.Models.Count)) : T.Get("modelData.builtIn", ("date", from), ("count", t.Models.Count));
        var last = x.S.State.ModelDataCheckedUtc is { } at ? T.Get("modelData.last", ("time", T.Date(at.ToLocalTime(), "date.sortable")), ("result", T.Said(x.S.State.ModelDataResult))) : T.Get("modelData.notYet");
        return Txt(data + " " + last, TextSize.Description, false, Muted);
    }

    /// <summary>One check; remembers when, what it found and the ETag of a saved copy. A failure keeps the copy in use.</summary>
    private static async Task<ModelDataResult> FetchModelData(Ctx x)
    {
        var st = x.S.State;
        var r = await ModelDataUpdate.RunAsync(st.ModelDataEtag);
        st.ModelDataCheckedUtc = DateTime.UtcNow;
        st.ModelDataResult = r.Message;
        if (r.Saved)
        {
            st.ModelDataEtag = r.Etag;
        }

        StateStore.Save(st);
        return r;
    }
}
