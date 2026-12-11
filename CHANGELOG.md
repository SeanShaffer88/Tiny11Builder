# Changelog

## v0.3.1

- A release workflow now builds the release files.
- The release ships one installer. The installer is an `.exe` file.
- The installer installs the app for the current user.
- The release also ships one portable `.zip` file.
- The portable file holds the same app files as the installer.
- `SHA256SUMS.txt` lists the hash of each release file.
- The release ships x64 files only.
- The publish step creates the release or updates it. It never fails on a release that exists.
- The README now names the installer and the portable file.

## v0.3.0

- The CLI has three new commands.
- The `inspect` command checks a recipe.
- The `inspect` command also checks the source path and the update files.
- The `plan` command shows the full plan.
- The plan lists each removed group.
- The plan lists each kept group.
- The plan states the state of Windows Update.
- The plan states the state of Defender.
- The plan states the state of the recovery image.
- The plan states the state of activation.
- The `build` command runs a local build.
- The `build` command uses the same engine as the app.
- The review screen in the app uses the same plan.
- The review screen now lists the kept groups by name.
- The `recipe-info` command does not change.
- The README now gives build-from-source steps.
- The README no longer gives a binary download path.
- The usage guide now states which commands need admin rights.
- The usage guide now names this fork as the origin remote.
- Tests now cover the plan.
- Tests now prove the standard preset keeps update, defense, recovery, and activation.
