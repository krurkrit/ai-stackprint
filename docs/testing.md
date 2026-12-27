# Testing and code coverage

Run everything: `dotnet test -v q --nologo`. Services: `dotnet test tests/AiStackprint.Core.Tests`. One class or test: add `--filter FullyQualifiedName~Part`.

## Writing UI tests

- UI tests run headless (Avalonia.Headless.XUnit, xUnit v3, Skia). Mark them `[AvaloniaFact]`/`[AvaloniaTheory]`, also a test that only touches Avalonia types such as `Theme`: a plain `[Fact]` runs on another thread and breaks the next UI test.
- One app serves every UI test (`AvaloniaTestIsolation(PerAssembly)` in `TestApp.cs`; a fresh app per test let a worker thread of the last test create the UI dispatcher on itself, and the next test failed on Linux CI). So a test puts back what it changes (theme, settings, seams) in `Dispose`. Windows it leaves open are closed after it (`CloseWindowsAttribute`): a change of theme restyles every open window, and with those of all earlier tests the whole run took 20 minutes instead of 4.
- `TestApp` starts the real app styles without a window or scan. Helpers in `Ui`: show a control, find texts and buttons, click, wait for background work (`Ui.WaitUntil`). Save a picture with `Ui.SaveFrame` (or a `using var frame`): a frame nothing holds can be freed while it is encoded, which crashes the test process.
- Click with `Ui.ClickText` or `Ui.ClickOn`: they wait until the scroll into view is drawn. A click is tested against the last drawn frame, and a single `ForceRenderTimerTick` is not always enough on a slow machine.
- A test that depends on which file is newer sets the times itself (`File.SetLastWriteTimeUtc`): files written in a row can get the same time on Linux.
- Pass `TestContext.Current.CancellationToken` where a method takes a token.
- Dates in fake data are relative to now (`DateTime.UtcNow.AddHours(-1)`): a fixed date ages out of "last 7 days" views and the test starts failing on its own.

## Coverage

`pwsh build/coverage.ps1 [-Threshold 95]` runs every test with coverlet (`build/coverage.runsettings`: tests and generated code are left out), merges the reports with reportgenerator (`dotnet tool install -g dotnet-reportgenerator-globaltool`), prints the line and branch coverage and the classes with the most uncovered lines, writes `artifacts/coverage/index.html`, and exits 1 under the threshold.

| Date | Lines | Core | App (UI) |
|---|---|---|---|
| 2026-11-20 start | 75.4% | 89% | 61% |
| 2026-11-20 now | 87.4% | 93% | 81.5% |

The goal is 95%. What is left is mostly UI that needs a scenario: the log viewer's raw and update paths, the config editor, the limits cards (they need a fake provider), the model compare tab and the dialogs the window opens. Add a test for the class at the top of the script's list, then run it again.

## Seams: how a test replaces what it must not touch

Nothing in a test may read this machine's home folder, open a program or reach the network. The code reaches those through small, replaceable seams (no framework; each is `internal` and visible to the test projects):

| Depends on | Seam | A test does |
|---|---|---|
| The home folder (`~/.claude`, `~/.ai-stackprint`) and the OS app data folders | `PathUtil.UseHome(folder)`; `DataFolder.Root` follows it, and `PathUtil.SystemFolder` (app data, local app data) is a folder inside it | `new FakeHome()` (`tests/AiStackprint.App.Tests/FakeHome.cs`): a made-up home with skills, commands, settings, MCP servers, a project and two sessions. Both test projects start on an empty made-up home (`TestHome`, a module initializer), and `FakeHome` goes back to it, never to the real one: a timer or callback that outlives its test cannot write `~/.ai-stackprint` |
| The network (update check, model data, benchmark scores from Artificial Analysis, live limits) | `UpdateCheck.Http`, `ModelDataUpdate.Http`, `UpdateChecker.Http` (a source gets it in its `UpdateContext`; tests also pass a fake `IUpdateSource`), `BenchmarkUpdate.Http`, `LimitsService.Http`; every provider's `Fetch(HttpClient, …)` takes the client | give it `new HttpClient(handler)` with a handler that answers from a function (`StubHandler` in Core.Tests, `FakeNetwork` in App.Tests) |
| Opening a file or folder, the operating system | `PathUtil.Launcher`, `PathUtil.OsOverride` | record the `ProcessStartInfo` instead of starting it; run the macOS and Linux branches on Windows |
| Cursor's database | `CursorLimits.DbOverride` | point it at a temp SQLite file |
| Running a plugin's CLI | `PluginManager.Run` runs a program from PATH | run `dotnet --version` |
| The whole window | `new MainWindow()` on a `FakeHome` | drive it: side menu buttons, Ctrl+K, F5, `Ui.ClickText` for a row |
| Updating this app (Velopack) | `SelfUpdate.Updater` (an `IAppUpdater`; set `SelfUpdate.Downloaded = null` too) | a fake that can install, finds a version and records Download, Restart and ApplyOnExit (`AppUpdateTests`) |
| The tray, widget and alerts | `new AppHost(IAppLifetime, args)` (a fake lifetime records Shutdown), `LoginItem.Current` (Run key, LaunchAgents, autostart), `Notifier.Current` (toasts and their HKCU entries), `LimitsService.Seed` (a reading as if a refresh returned it) | see `TrayWidgetTests`: the menu's commands run as clicks; `SingleInstance` on a pipe of its own name |

Restore a replaced seam in `Dispose` (UI tests run one at a time).

## Trying Update now for real (by hand, not a test)
`SelfUpdate` reads a local folder instead of GitHub when the environment variable `AISTACKPRINT_UPDATE_SOURCE` names a folder of Velopack packages; the notice then appears for any package there, without the GitHub check.
1. `dotnet publish src/App -c Release -r win-x64 --self-contained -o <pub>`, then `vpk pack -u AiStackprintTest -v 0.90.0 -p <pub> -o <a> -e AiStackprint.exe -i src/App/Assets/app-icon.ico -r win-x64` and again with `-v 0.90.1 -o <b>`. A different pack id (`AiStackprintTest`) keeps your real install untouched.
2. Run `<a>\AiStackprintTest-win-Setup.exe --silent`, quit what it starts, then start `%LOCALAPPDATA%\AiStackprintTest\current\AiStackprint.exe` with `AISTACKPRINT_UPDATE_SOURCE=<b>` set. Click Update now, then Restart; `current\sq.version` then says 0.90.1. For install on quit: turn on Update automatically, start it again with the variable set, wait for "Ready, restart to finish", quit from the tray; the next start is 0.90.1.
3. Hide `<b>\*-0.90.1-full.nupkg` before the click to see the "Could not update" card.
4. Remove it again: delete `%LOCALAPPDATA%\AiStackprintTest` and the `AiStackprintTest` key under `HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall`.

## Screenshots

`pwsh build/test-and-capture.ps1 -Open` runs all tests and writes PNGs of every page and the main features, light and dark, with an `index.html` gallery (`ScreenshotTests`; they write only when `STACKPRINT_SHOTS` is set). To see the pages in another language, also set `STACKPRINT_SHOTS_LANGUAGE` to the full path of a language file.
