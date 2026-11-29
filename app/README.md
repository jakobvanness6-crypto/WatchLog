# The new Watchlog app (C#)

Stage 1 of the plan in `docs/Watchlog - Moving beyond AutoHotkey.md`. Read only: it shows time saved, the shift dashboard and the shift journal from the files the AutoHotkey Watchlog writes. It never types, clicks or changes a file.

| Folder | What it is |
|---|---|
| `src/Watchlog.Core` | Reading Watchlog's files and the numbers (no windows). |
| `src/Watchlog.App` | The windows (WPF). `Pages/` has one file per page; `Ui.cs` the shared look; colours in `App.xaml` and `Theme.cs`. |
| `tests/Watchlog.Core.Tests` | Automatic tests, run on every push by `.github/workflows/new-app.yml`. |

Build: GitHub builds it on Windows on every push and puts the zip under the run's Artifacts. At home: open the folder in Visual Studio 2026 Community (free), or run `dotnet test app/tests/Watchlog.Core.Tests` and `dotnet run --project app/src/Watchlog.App`.
