# Developer Notes — WinUI qualification batch

Technical notes for the `fix/winui-qualification` change set. The public
changelog is `CHANGELOG.md`; it is written in ASD-STE100 and stays separate
from these notes.

## Shared plan

- New `BuildPlan` record in `Tiny11Builder.Core` (`BuildPlan.cs`). It is the
  single recipe-validation and plan-generation path: `Create` calls
  `BuildRecipe.ValidateOptions()`, partitions `CleanupCatalog.Options` into
  removed/kept by the recipe's selected option IDs, resolves the effective
  mode through `CleanupCatalog.ModeForRecipe`, and carries the expert actions
  and the ordered update package file names.
- The GUI review screen (`MainWindow.CreateReview`) now renders
  `BuildPlan.Create(recipe)` instead of reading the window's option check
  boxes, and lists kept groups by name under a new `Review.Kept` string
  (en + zh-Hans). The CLI `plan` command prints the same plan as JSON.
- `BuildExecutionPlan` is unchanged: it remains the host execution-tuning
  record (mount/copy/log switches), not the user-facing plan.

## Standard-preset guarantees, with code evidence

- Windows Update / Defender: disabled only in `OfflineRegistry.Apply`,
  inside the `recipe.Flavor == BuildFlavor.Core` branch (services
  `wuauserv`, `UsoSvc`, `WaaSMedicSvc`, `WinDefend`, `WdNisSvc`, `WdNisDrv`,
  `WdFilter`, `Sense` set to Start=4, plus `NoAutoUpdate`,
  `DisableWindowsUpdateAccess`, `DisableAntiSpyware`,
  `DisableRealtimeMonitoring`). `BuildPlanTests` asserts no catalog policy
  (`PolicyCatalog.ForOption` for every option) writes any of those values.
- Recovery image: `winre.wim` is deleted only by
  `ImageOperations.TrimCore`, which the engine stages only for Core.
- Activation: no code path writes a product key or activation policy.
  `UnattendBuilder` emits a `ProductKey` element only for the legacy
  installer path and only with `WillShowUI=Always` (no key value). A test
  asserts the standard answer file contains no `ProductKey` element.
- `BuildPlan.KeepsActivation` is therefore true for every mode; the other
  three guarantees are `Flavor != Core`. Expert actions are reported
  separately (`HasExpertActions`) because they can override a guarantee.

## CLI

- `recipe-info` output is byte-compatible with the previous command and
  stays read-only with no local paths.
- `inspect` adds read-only existence checks (source path, each update
  package, in recipe order). No elevation, download, mount, or write.
- `plan` prints the shared plan as JSON, file names only for updates.
- `build` constructs the engine exactly as the app does
  (`ProcessRunner`, `MediaSourceFactory`, `OfflineRegistry`,
  `ImageOperations`, `BuildHost`), streams progress to stderr, and prints
  the result JSON (ISO path, SHA-256, report path, warnings) to stdout.
  On a non-Windows host it exits 1 with a clear message before any work.
  Ctrl+C is wired to the build cancellation token.

## Docs audit (usage.md vs. code)

- Fixed: the GitHub section said `origin` points to the upstream project;
  in this fork `origin` is the fork. Attribution links live in README/NOTICE.
- Fixed: the guide said the app always needs admin rights without noting
  the CLI split; the headless commands need none.
- Verified, no change: the Tiny11 mode row (keeps Update, Defender, WinRE,
  Store, shared runtimes; removes Edge/WebView2 and OneDrive binaries and
  the hardware/reserved-storage/device-encryption settings) matches
  `CleanupCatalog.ForMode(Tiny11)` = `ForPreset(Original)` and the engine.
- Verified, no change: the GitHub Actions description matches
  `.github/workflows/build.yml` (tests on Windows, package archives as
  workflow artifacts only, no GitHub Release).
- Verified, no change: app version 0.2.0 matches the App project file.

## Test route on this VM

- The test project targets `net8.0-windows`. It builds on Linux with
  `-p:EnableWindowsTargeting=true` under the .NET 8 SDK (8.0.416, installed
  side by side because `global.json` pins the 8.0.4xx band).
- The suite runs with the xUnit console runner copied into the test bin
  folder (the proven route on this VM; `dotnet test`/vstest times out
  against its testhost here). On this Linux VM the full suite does not
  complete: many fixtures build Windows paths with backslash separators
  and fail in `InstallationMedia.ImageFile`, and one Windows-only test
  stalls the run. Those are pre-existing platform limits in code paths
  this batch does not change. The platform-independent classes run green
  here: `CompatibilityTests` and the new `BuildPlanTests`. The full suite
  remains a Windows CI gate (`.github/workflows/build.yml`).
- The disposable-Windows-VM proof (official media build, ISO boot,
  install, retained-feature checks, interruption/resume/cleanup on
  Windows) is still owed. Exact target still to qualify: Windows 11
  24H2 or newer, x64, from official Microsoft media. No ARM64 or other
  Windows build is qualified by this batch.

## Release v0.3.0

- Release base: winui-preview at its live head when this branch was cut (merge e567535, which follows the qualification merge db9dbdd).
- Version source: src/Tiny11Builder.App/Tiny11Builder.App.csproj, set to 0.3.0. No remote tags existed; the app version was 0.2.0, so 0.3.0 is the next minor.
- Release mechanics: source-only. The release is a tag plus release notes. No binaries, no Microsoft media, and no ADK tools are attached, per NOTICE.md.
- Still Unverified: the disposable Windows VM proof (official-media build, ISO boot, install, retained-feature checks) for Windows 11 24H2 or newer, x64. No other build or architecture is qualified.
