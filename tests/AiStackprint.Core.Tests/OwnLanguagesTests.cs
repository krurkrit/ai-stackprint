// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class OwnLanguagesTests : IDisposable
{
    private readonly string _tmp = Directory.CreateTempSubdirectory("own-languages").FullName;

    private OwnLanguages Mine => new(Path.Combine(_tmp, "yours"), Path.Combine(_tmp, "backups"));

    public void Dispose() => Directory.Delete(_tmp, true);

    private static LanguageFile Thai(params (string Id, string Text)[] texts) => new("th", "ภาษาไทย", "Thai", ["some-one"], texts.ToDictionary(t => t.Id, t => new LanguageText(t.Text)));

    [Fact]
    public void A_copy_has_every_text_and_knows_what_changed_after_it_is_read_again()
    {
        var own = Mine.Copy(EnglishTexts.File, "My Eng");
        Assert.Equal(("my-eng", "My Eng", "en", 0, 0), (own.Id, own.Name, own.Locale, own.ChangedCount, own.MissingCount));

        own.Set("projects.title", "other", "My projects");
        OwnLanguages.Save(own);
        var back = Mine.Find("my-eng")!;
        Assert.Equal("My projects", new Texts(back.File).Get("projects.title"));
        Assert.True(back.Changed("projects.title"));
        Assert.Equal((1, "English"), (back.ChangedCount, back.Source.Name));

        back.Reset("projects.title");
        Assert.Equal(("Projects", 0), (back.Text("projects.title")!.Form("other"), back.ChangedCount));
        back.Set("projects.title", "other", " ");
        Assert.True(back.Missing("projects.title"));   // empty: English shows
    }

    [Fact]
    public void What_is_pasted_never_makes_a_file_that_cannot_be_read()
    {
        var own = Mine.Copy(EnglishTexts.File, "ของฉัน / mine\r\n");
        own.Set("projects.title", "other", "a\r\n\tb\u200E\u0007ก\u200Bข");
        OwnLanguages.Save(own);
        var file = Assert.Single(Mine.List());
        Assert.Null(file.Error);
        Assert.Equal(("mine", "ของฉัน / mine"), (file.Id, file.Language!.Name));
        Assert.Equal("a\n b" + "ก\u200Bข", file.Language.Text("projects.title")!.Form("other"));
    }

    [Fact]
    public void Names_and_files_do_not_collide()
    {
        Assert.Equal(("my-eng", "My Eng"), Named(Mine.Copy(EnglishTexts.File, "My Eng")));
        Assert.Equal(("my-eng-2", "My Eng 2"), Named(Mine.Copy(EnglishTexts.File, "My Eng")));
        Assert.Equal(("language", "ไทย"), Named(Mine.Copy(EnglishTexts.File, "ไทย")));
        Assert.Equal(("language-2", "จีน"), Named(Mine.Copy(EnglishTexts.File, "จีน")));
        Assert.Equal(LanguageFile.MaxName - 4, Mine.Copy(EnglishTexts.File, new string('x', 200)).Name.Length);
        static (string, string) Named(OwnLanguage o) => (o.Id, o.Name);
    }

    [Fact]
    public void A_text_with_plural_forms_has_a_form_for_each_the_language_needs()
    {
        var (en, th) = (Mine.Copy(EnglishTexts.File, "a"), Mine.Copy(Thai(), "b"));
        Assert.Equal(["one", "other"], en.Forms("common.days"));
        Assert.Equal(["other"], th.Forms("common.days"));
        Assert.Equal(EnglishTexts.All.Count, th.MissingCount);
        en.Set("common.days", "one", "a day");
        Assert.Equal("{count} days", en.Text("common.days")!.Form("other"));   // the other form stays
        th.Set("common.days", "other", "วัน");
        Assert.Equal("{count} is missing.", th.Problem("common.days")!.English);
        Assert.Equal("3 days", new Texts(th.File).Get("common.days", ("count", 3)));
    }

    [Fact]
    public void A_file_another_program_changed_is_not_written_over()
    {
        var own = Mine.Copy(EnglishTexts.File, "My Eng");
        File.AppendAllText(own.Path, " ");
        own.Set("projects.title", "other", "x");
        Assert.Throws<FileChangedException>(() => OwnLanguages.Save(own));
        Assert.EndsWith(" ", File.ReadAllText(own.Path), StringComparison.Ordinal);
    }

    [Fact]
    public void An_added_file_leaves_out_unknown_texts_and_says_what_it_has()
    {
        var safety = EnglishTexts.All.First(t => t.Value.Safety && !t.Value.Text.Plural && LanguageText.Placeholders(t.Value.Text.Form("other")).Count == 0).Key;
        var file = Thai(("projects.title", "โปรเจกต์"), ("no.such.text", "x"), ("common.days", "วัน"), (safety, "ลบ"));
        var r = LanguageReview.Of(file);
        Assert.Equal((2, 1, "common.days", safety), (r.Usable, r.Unknown, Assert.Single(r.Problems).Id, Assert.Single(r.Safety)));

        var own = Mine.Add(file);
        Assert.Null(own.Text("no.such.text"));
        Assert.Equal(("ภาษาไทย", 0), (own.Name, own.ChangedCount));
    }

    [Fact]
    public void A_setting_finds_a_language_only_among_the_files_there()
    {
        var own = Mine.Copy(EnglishTexts.File, "My Eng");
        File.Copy(own.Path, Path.Combine(_tmp, "outside.json"));
        Assert.Equal("My Eng", Mine.Chosen("yours/my-eng")!.Name);
        Assert.All(["system", "en", "", "my-eng", "yours/", "yours/gone", "yours/../outside"], s => Assert.Null(Mine.Chosen(s)));
        File.WriteAllText(own.Path, "{");
        Assert.Null(Mine.Chosen("yours/my-eng"));   // broken: English, and the list says why
        Assert.StartsWith("The file is not valid JSON", Assert.Single(Mine.List()).Error!.English, StringComparison.Ordinal);
    }

    [Fact]
    public void An_export_is_the_language_alone_and_a_removed_one_is_kept_in_the_backups()
    {
        var own = Mine.Add(Thai(("projects.title", "โปรเจกต์")));
        var to = Path.Combine(_tmp, "th.json");
        OwnLanguages.Export(own, to);
        Assert.Contains("\"projects.title\": \"โปรเจกต์\"", File.ReadAllText(to), StringComparison.Ordinal);
        Assert.Equal(["some-one"], OwnLanguages.ReadFile(to).File!.Authors);

        var backup = Mine.Remove(own.Id, DateTime.Now);
        Assert.Empty(Mine.List());
        Assert.Empty(Directory.GetFiles(Path.Combine(_tmp, "yours")));
        Assert.Equal("ภาษาไทย", OwnLanguages.ReadFile(backup).File!.Name);
    }

    [Fact]
    public void A_translation_starts_empty_with_the_forms_of_its_language()
    {
        var russian = LanguageLocale.All.First(l => l.Locale == "ru");
        var own = Mine.Start(russian, "Русский");
        Assert.True(Mine.Find(own.Id)!.Started);
        Assert.Equal(("ru", 0, EnglishTexts.All.Count, 0), (own.Locale, own.ChangedCount, own.MissingCount, own.UsableCount));
        Assert.Equal(["one", "few", "many", "other"], own.Forms("common.days"));
        Assert.False(Mine.Copy(EnglishTexts.File, "a").Started);
    }

    [Fact]
    public void An_exported_file_has_the_order_of_the_english_and_no_empty_text()
    {
        var own = Mine.Start(LanguageLocale.All.First(l => l.Locale == "th"), "ไทย");
        own.Set("projects.title", "other", "โปรเจกต์");
        own.Set("common.cancel", "other", "ยกเลิก");
        var path = Path.Combine(_tmp, OwnLanguages.ExportName(own));
        OwnLanguages.Export(own, path);
        Assert.Equal("th.json", Path.GetFileName(path));
        Assert.DoesNotContain('\r', File.ReadAllText(path));
        Assert.Equal(["common.cancel", "projects.title"], OwnLanguages.ReadFile(path).File!.Strings.Keys);

        var en = Mine.Copy(EnglishTexts.File, "My Eng");
        en.Set("common.days", "one", "");   // one form left empty
        OwnLanguages.Export(en, Path.Combine(_tmp, OwnLanguages.ExportName(en)));
        var file = OwnLanguages.ReadFile(Path.Combine(_tmp, "my-eng.json")).File!;
        Assert.False(file.Strings.ContainsKey("common.days"));
        Assert.Empty(LanguageChecks.Run(file, EnglishTexts.All));
    }

    [Fact]
    public void Every_language_with_a_plural_rule_can_be_started()
    {
        Assert.All(LanguageLocale.All, l => Assert.Null(LanguageFile.Read(new LanguageFile(l.Locale, l.Name, l.EnglishName, [], new Dictionary<string, LanguageText>()).ToJson()).Error));
        Assert.Equal(LanguageLocale.All.Count, LanguageLocale.All.Select(l => l.EnglishName).Distinct().Count());
        Assert.All(PluralRules.Known.Where(k => k != "en"), k => Assert.Contains(LanguageLocale.All, l => l.Locale == k || l.Locale.StartsWith(k + "-", StringComparison.Ordinal)));
    }
}
