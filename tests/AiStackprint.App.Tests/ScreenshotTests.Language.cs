// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using AiStackprint.Services;
using AiStackprint.Ui;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

using Xunit;

namespace AiStackprint.App.Tests;

public sealed partial class ScreenshotTests
{
    /// <summary>Settings › Language, the editor and a few pages in English and in a part of Thai (word breaks as zero-width spaces, <c>docs/history/plan-languages.md</c>).</summary>
    [AvaloniaFact]
    public void Languages_in_light_and_dark()
    {
        Assert.SkipUnless(_out != null, "Set STACKPRINT_SHOTS to a folder to write screenshots.");
        using var home = new FakeHome();
        var http = LanguageUpdate.Http;
        LanguageUpdate.Http = new HttpClient(new FakeNetwork(_ => FakeNetwork.Reply(System.Net.HttpStatusCode.ServiceUnavailable)));
        var mine = OwnLanguages.Mine.Copy(EnglishTexts.File, "My Eng");
        mine.Set("projects.title", "other", "My projects");
        mine.Set("projects.add", "other", "Add folder");
        mine.Set("common.days", "one", "a day");
        mine.Set("common.days", "other", "days");
        mine.Set("language.remove.title", "other", "Really remove {name}?");
        OwnLanguages.Save(mine);
        OwnLanguages.Mine.Add(new LanguageFile("th", "ภาษาไทย", "Thai", [], Thai().ToDictionary(t => t.Key, t => new LanguageText(t.Value))));
        try
        {
            foreach (var theme in _themes)
            {
                var t = theme.ToLowerInvariant();
                home.Write(".ai-stackprint/settings.json", $$"""{ "theme": "{{theme}}" }""");
                var w = new MainWindow { Width = 1280, Height = 820 };
                w.Show();
                WaitLoaded(w);
                Open("Projects", "language-projects");
                Open(LanguageSection.Page, "language-list");
                Ui.Click(Ui.Button(w, "Save a copy…"));
                Ui.WaitUntil(() => w.OwnedWindows.Count == 1);
                w.OwnedWindows[0].GetVisualDescendants().OfType<ComboBox>().First().SelectedIndex = LanguageLocale.All.Select(l => l.Locale).ToList().IndexOf("th") + 1;
                Shot(w.OwnedWindows[0], $"language-copy-{t}");
                w.OwnedWindows[0].Close();
                Open(LanguageSection.Page + ":my-eng", "language-editor");
                Ui.Click(w.GetVisualDescendants().OfType<Button>().First(b => b.Content as string == "Changed 4"));
                Take("language-editor-changed");
                Open(LanguageSection.Page, null);
                w.GetVisualDescendants().OfType<RadioButton>().First(r => Avalonia.Automation.AutomationProperties.GetName(r) == "ภาษาไทย").IsChecked = true;
                Take("language-list-thai");
                Open("Projects", "language-projects-thai");
                Open(LanguageSection.Page + ":language", null);
                Ui.Click(Ui.Button(w, T.Get("language.remove")));
                Ui.WaitUntil(() => w.OwnedWindows.Count == 1);
                Shot(w.OwnedWindows[0], $"language-remove-thai-{t}");
                w.OwnedWindows[0].Close();
                Open(LanguageSection.Page, null);
                w.GetVisualDescendants().OfType<RadioButton>().First(r => Avalonia.Automation.AutomationProperties.GetName(r) == "English").IsChecked = true;
                WaitLoaded(w);
                w.Height = 1500;
                home.Write(".ai-stackprint/languages/de.json", """{ "version": 1, "locale": "de", "name": "Deutsch", "englishName": "German", "authors": ["AI Stackprint contributors", "Somchai", "Anna Müller", "Rossi"], "strings": { "projects.title": "Projekte" } }""");
                home.Write(".ai-stackprint/languages/fr.json", "{");
                Ui.Click(Ui.Button(w, "Check now"));
                Take("language-downloads");
                Open("Dashboard", "language-dashboard");
                Open("Settings:Network", "language-network");
                w.Close();

                void Take(string name)
                {
                    WaitLoaded(w);
                    Shot(w, $"{name}-{t}");
                }

                void Open(string view, string? name)
                {
                    W.GoAction!(view);
                    WaitLoaded(w);
                    if (name != null)
                    {
                        Take(name);
                    }
                }
            }
        }
        finally
        {
            LanguageUpdate.Http = http;
            T.Use(null);
            Toast.Host = null;
        }
    }

    private static Dictionary<string, string> Thai() => new()
    {
        ["projects.title"] = "โปรเจกต์",
        ["projects.description"] = "ทุก\u200bโปรเจกต์\u200bใน\u200bรายการ เรียง\u200bตาม\u200bค่าใช้จ่าย\u200bโดย\u200bประมาณ คลิก\u200bเพื่อ\u200bเปิด\u200bหน้า\u200bของ\u200bโปรเจกต์",
        ["projects.add"] = "เพิ่ม\u200bโฟลเดอร์\u200bโปรเจกต์",
        ["projects.find"] = "ค้นหา\u200bโปรเจกต์",
        ["dashboard.title"] = "แดชบอร์ด",
        ["apps.title"] = "แอป",
        ["kind.plugins"] = "ปลั๊กอิน",
        ["kind.skills"] = "สกิล",
        ["kind.commands"] = "คำสั่ง",
        ["kind.agents"] = "เอเจนต์",
        ["servers.title"] = "เซิร์ฟเวอร์",
        ["hooks.title"] = "ฮุก",
        ["sync.title"] = "ซิงก์\u200bเอเจนต์",
        ["permissions.title"] = "สิทธิ์",
        ["usage.title"] = "การ\u200bใช้งาน",
        ["models.title"] = "โมเดล",
        ["logs.title"] = "ล็อก",
        ["health.title"] = "สุขภาพ",
        ["settings.title"] = "การ\u200bตั้งค่า",
        ["window.search"] = "ค้นหา · Ctrl+K",
        ["tray.open"] = "เปิด AI Stackprint",
        ["tray.quit"] = "ออก",
        ["tray.showWidget"] = "แสดง\u200bวิดเจ็ต",
        ["tray.hideWidget"] = "ซ่อน\u200bวิดเจ็ต",
        ["tray.pause"] = "หยุด\u200bแจ้ง\u200bเตือน 1 ชั่วโมง",
        ["menu.settings"] = "การ\u200bตั้งค่า",
        ["menu.backToApp"] = "กลับ\u200bไป\u200bที่\u200bแอป",
        ["settings.page.language"] = "ภาษา",
        ["language.about"] = "ข้อความ\u200bที่\u200bยัง\u200bไม่\u200bมี\u200bคำ\u200bแปล\u200bจะ\u200bแสดง\u200bเป็น\u200bภาษา\u200bอังกฤษ ชื่อ\u200bแอป คำสั่ง ที่\u200bอยู่\u200bไฟล์ และ\u200bเนื้อหา\u200bใน\u200bล็อก\u200bจะ\u200bไม่\u200bถูก\u200bแปล",
        ["language.remove.title"] = "นำ {name} ออก\u200bหรือ\u200bไม่?",
        ["language.remove.text"] = "ไฟล์\u200bภาษา\u200bจะ\u200bถูก\u200bย้าย\u200bไป\u200bที่\u200bโฟลเดอร์\u200bสำรอง ถ้า\u200bเป็น\u200bภาษา\u200bที่\u200bแสดง\u200bอยู่ จะ\u200bแสดง\u200bเป็น\u200bภาษา\u200bอังกฤษ\u200bแทน",
        ["language.remove"] = "นำ\u200bออก",
        ["language.edit"] = "แก้ไข",
        ["language.export"] = "ส่ง\u200bออก…",
        ["language.add"] = "เพิ่ม\u200bจาก\u200bไฟล์…",
        ["common.cancel"] = "ยกเลิก",
        ["common.close"] = "ปิด"
    };
}
