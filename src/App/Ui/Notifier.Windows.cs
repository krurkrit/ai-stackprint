// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Runtime.Versioning;
using System.Security;

using AiStackprint.Services;

namespace AiStackprint.Ui;

internal static partial class Notifier
{
    /// <summary>
    /// A Windows toast through WinRT's <c>ToastNotificationManager</c>, called with COM function pointers (no Windows SDK projection, the app stays <c>net10.0</c>).
    /// An unpackaged app needs its app id under <c>HKCU\Software\Classes\AppUserModelId</c> (name and icon the toast shows) and the <c>aistackprint:</c>
    /// link under <c>HKCU\Software\Classes</c> for its buttons; both are written only while alerts can be sent and removed when they are turned off or the app is uninstalled.
    /// </summary>
    internal sealed partial class WindowsToast(INotifier fallback) : INotifier
    {
        /// <summary>The app id the toasts are sent as. Windows keeps the name it first saw for an id, so a changed name needs a new id; the old ones are removed.</summary>
        public const string AppId = "AiStackprint";
        private static readonly string[] _oldAppIds = ["AiStackprint.App"];   // Windows showed this id raw instead of "AI Stackprint"
        private const string Classes = @"Software\Classes\";
        private bool _broken;

        /// <summary>The app logo as a PNG: the icon Windows shows for the app id, and the logo on each toast.</summary>
        public static string IconFile => Path.Combine(DataFolder.Cache, "app-icon.png");

        public void Register(bool on)
        {
            if (!OperatingSystem.IsWindows())
            {
                return;
            }

            try
            {
                if (on)
                {
                    Write(Environment.ProcessPath ?? "");
                }
                else
                {
                    Remove();
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or SecurityException) { _broken = true; }   // pop-ups instead
        }

        [SupportedOSPlatform("windows")]
        private static void Write(string exe)
        {
            var icon = IconFile;
            if (!File.Exists(icon))
            {
                Directory.CreateDirectory(DataFolder.Cache);
                using var app = new Avalonia.Media.Imaging.Bitmap(typeof(Notifier).Assembly.GetManifestResourceStream("app-icon.ico")!);
                app.Save(icon, new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
            }

            RemoveOld();
            using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Classes + @"AppUserModelId\" + AppId))
            {
                k.SetValue("DisplayName", "AI Stackprint");
                k.SetValue("IconUri", icon);
            }

            using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(Classes + SingleInstance.Protocol))
            {
                k.SetValue("", "URL:AI Stackprint");
                k.SetValue("URL Protocol", "");
                using var cmd = k.CreateSubKey(@"shell\open\command");
                cmd.SetValue("", $"\"{exe}\" \"%1\"");
            }
        }

        /// <summary>Removes the app id and the link (switch off, and the uninstall hook in Program).</summary>
        public static void Remove()
        {
            if (!OperatingSystem.IsWindows())
            {
                return;
            }

            RemoveOld();
            Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(Classes + @"AppUserModelId\" + AppId, false);
            Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(Classes + SingleInstance.Protocol, false);
        }

        [SupportedOSPlatform("windows")]
        private static void RemoveOld()
        {
            foreach (var id in _oldAppIds)
            {
                Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(Classes + @"AppUserModelId\" + id, false);
            }
        }

        public void Show(Alert a)
        {
            if (_broken || !OperatingSystem.IsWindows() || !Toast(Xml(a)))
            {
                _broken = true;
                fallback.Show(a);
            }
        }

        /// <summary>
        /// The toast: only the alert (title, text) and Pause as an <c>aistackprint:</c> link; the icon and "AI Stackprint" are in the header Windows draws from the app id,
        /// so the body does not repeat them. Clicking the toast itself opens the app's page. "long": about 25 seconds, not the system's short default.
        /// </summary>
        public static string Xml(Alert a)
        {
            static string E(string s) => SecurityElement.Escape(s);
            var open = E(OpenLink(a));
            var actions = (T.Said(a.Open) is { Length: > 0 } label ? $"<action content=\"{E(label)}\" activationType=\"protocol\" arguments=\"{open}\"/>" : "")
                + (a.Pause ? $"<action content=\"{E(T.Get("tray.pause"))}\" activationType=\"protocol\" arguments=\"{E(PauseLink)}\"/>" : "");
            return $"<toast duration=\"long\" activationType=\"protocol\" launch=\"{open}\"><visual><binding template=\"ToastGeneric\"><text>{E(T.Get(a.Title))}</text><text>{E(T.Get(a.Text))}</text>{(a.Note is { } n ? $"<text>{E(n)}</text>" : "")}</binding></visual>"
                + (a.Silent ? "<audio silent=\"true\"/>" : "")
                + (actions.Length > 0 ? $"<actions>{actions}</actions>" : "") + "</toast>";
        }
    }
}
