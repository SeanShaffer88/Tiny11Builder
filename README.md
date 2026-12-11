# Tiny11Builder

Development fork of tiny11builder with an experimental Windows interface. This fork ships Windows releases on GitHub.

**On this page:** [Start here](#start-here) · [Screenshots](#screenshots) · [Guide](#help-and-reference)

## Start here

This fork ships an installer and a portable ZIP on the GitHub Releases page. The source stays open for review. See the distribution note and the original tiny11builder project below.

[Distribution status](NOTICE.md) · [Original tiny11builder project](https://github.com/ntdevlabs/tiny11builder)

## Screenshots

![Experimental Tiny11Builder welcome screen](docs/images/ui-welcome.png)

Development interface. Get the installer or the portable ZIP from the Releases page.

<details>
<summary>More screenshots</summary>

![Tiny11Builder: ui build settings](docs/images/ui-build-settings.png)

![Tiny11Builder: ui components](docs/images/ui-components.png)

![Tiny11Builder: ui presets](docs/images/ui-presets.png)

![Tiny11Builder: ui review](docs/images/ui-review.png)

</details>

## Help and reference

<details>
<summary>Usage and troubleshooting</summary>

**Build a smaller Windows 11 installer. Choose what stays.**

Start with an official Microsoft image or your own ISO, choose the apps and
features you want, and create your installer in a native Windows app.
Your original source media is left unchanged.

[Original tiny11builder releases](https://github.com/ntdevlabs/tiny11builder/releases) ·
[What's new in 0.2.0](docs/release-notes-0.2.0.md) ·
[Watch the 0.2.0 demo](https://youtu.be/Ijp3J8SYqLc) ·
[Get help or report a problem](https://github.com/ntdevlabs/tiny11builder/issues)

![Tiny11 Builder: choose Tiny11, Tiny11 Core or Custom from the welcome screen](docs/images/ui-welcome.png)

## How the experimental interface is designed to work

These steps describe the experimental Windows interface. Use the installer or the portable ZIP from the Releases page, or build the app from source.

1. **Get the app.** Download the installer or the portable ZIP from the
   Releases page. Or clone this repository and build the app from source.
2. **Build the app from source** with the .NET 8 SDK:

   ```powershell
   dotnet publish .\src\Tiny11Builder.App\Tiny11Builder.App.csproj -c Release -r win-x64 -p:Platform=x64 -o .\artifacts\Tiny11Builder-x64
   ```

   Use `-r win-arm64 -p:Platform=ARM64` on Windows on ARM.
3. **Open `Tiny11Builder.exe`.** Run the installer, or extract the portable ZIP and open the file in it. Approve the administrator prompt.
4. **Choose your Windows image and what to keep.** Download an official image
   in the app or select your own, review your choices, then build your ISO.

The built app includes its .NET runtime. For image-tool requirements and a full
walkthrough, see the [usage guide](docs/usage.md).

## Pick a starting point

| Choose | When it fits |
| --- | --- |
| **Tiny11** | A leaner image that keeps Windows Update, Defender and recovery. |
| **Custom** | Choose removals yourself, or load a recipe and adjust it to your needs. |
| **Tiny11 Core** | Disposable test VMs. Removes update and recovery support and disables Defender. |

> **Try your image in a virtual machine first.** Core cannot be updated or
> serviced. Advanced Custom removals can break Windows, apps or devices.

## More control in 0.2.0

- **Reuse a setup you like.** Load a recipe, review its selected removals,
  and adapt it to another Windows image.
- **Know what will change.** Browse the Tiny11 and Core removal plans, or
  export a complete list of components for a closer look.
- **Bring updates along.** Add local Windows update packages before building,
  in the order your image needs.
- **Use your language.** English and Simplified Chinese are included.
  Additional languages can use [translation files](docs/translation.md).
- **Go further with Custom.** Fine-tune individual removals and create a
  smaller installer from your own Windows image.

Turbo mode speeds up processing. Interrupted builds can resume once a saved
image checkpoint is available.

[Read the full 0.2.0 release notes](docs/release-notes-0.2.0.md)

## Watch what's new

[![Watch the Tiny11 Builder 0.2.0 showcase on YouTube](docs/images/video-0.2.0.jpg)](https://youtu.be/Ijp3J8SYqLc)

## A look inside

| See what a preset removes | Check your build before starting |
| --- | --- |
| ![Tiny11 preset details and its removal plan](docs/images/ui-presets.png) | ![Review of the selected Windows image, output and build options](docs/images/ui-review.png) |

## Compatibility and advanced use

Windows 11 images from **22H2 onward** are supported. Insider and Canary builds
need compatible Microsoft image tools; Windows Server is not supported.
See [requirements and compatibility](docs/usage.md) before choosing a source.

<details>
<summary>Looking for deeper customization or a very small image?</summary>

Custom includes individual app, component, service, file, driver and font
removals, plus optional installer cleanup.

The bundled [extreme recipe](recipes/cd700-custom.json) is a starting point
for experimenting with much smaller images, not another build mode.
CD size is an optional target, not a guarantee for every Windows image.
Test the result in an isolated virtual machine.

See the [usage guide](docs/usage.md) for the controls and their tradeoffs.

</details>

## Help keep the next update coming

Tiny11 Builder grows through testing and feedback from people using it.
If it saves you time, a contribution helps fund development, testing across
Windows releases, and fixes for real-world problems.

**[Sponsor monthly](https://github.com/sponsors/ntdevlabs)** ·
**[Send a one-time thanks](https://ko-fi.com/ntdev)**

You can also use [Patreon](https://www.patreon.com/ntdev) or
[PayPal](https://paypal.me/ntdev2).

**Every feature is free, whether you donate or not.** Clear bug reports,
testing in a VM, and sharing the [demo](https://youtu.be/Ijp3J8SYqLc) help too.

---

[Usage and build instructions](docs/usage.md) ·
[Translation guide](docs/translation.md) ·
[Attribution and distribution notices](NOTICE.md)

The original PowerShell builders remain in this repository.

</details>

<details>
<summary>Build, tests and automation</summary>

## Command line

Build the console tool from source with the .NET 8 SDK.

```powershell
dotnet run --project src/Tiny11Builder.Cli -- recipe-info path\to\recipe.json
dotnet run --project src/Tiny11Builder.Cli -- inspect path\to\recipe.json
dotnet run --project src/Tiny11Builder.Cli -- plan path\to\recipe.json
dotnet run --project src/Tiny11Builder.Cli -- build path\to\recipe.json
```

`recipe-info`, `inspect` and `plan` do not need administrator rights.
They do not elevate, download, mount, write, or modify your PC, and they do
not expose local file paths. `recipe-info` prints the original JSON summary.
`inspect` also reports whether the source and each update package exist.
`plan` prints the same removed and kept groups the app review screen shows,
in the order the updates will be applied. `build` runs a local build with
the same engine and report as the app; it needs administrator rights.
Exit code 1 means the recipe or build failed; 2 means the command was invalid.

## Tested platforms and limits

- The Core library and the console tool build and run on any platform with
  the .NET 8 SDK. Their plan and inspection commands are tested headlessly.
- The app and real image builds need Windows 10 2004 or newer, DISM, and
  oscdimg. Image builds run on Windows only.
- A build from official Microsoft media, a VM boot, an install, and checks of
  the kept features need a Windows test machine. A compile is not that proof.
  It does not qualify another Windows build or another architecture.
- Tiny11 keeps Windows Update, Defender, recovery, and normal activation.
  Tiny11 Core removes or disables them. Use Core for test VMs only.

</details>

## Fork hardening

This fork publishes an installer and a portable ZIP on GitHub Releases.
CI archives stay verification artifacts. The native rewrite is MIT licensed under [LICENSE](LICENSE);
[NOTICE.md](NOTICE.md) and the original PowerShell scripts remain unchanged.

Before component cleanup, DISM package/feature states and pending markers are
checked. Pending or unverifiable servicing refuses irreversible Core builds;
serviceable builds skip superseded-component cleanup with a warning. Pending
files are never deleted or reverted. Custom direct payload deletion requires
both advanced-risk and Core acknowledgements.

Insider, Canary, Preview and unknown image builds require a DISM engine with
matching major, minor and build numbers. EFI and boot binaries are retained;
the shared review/JSON plan warns about payload actions that may contain them.
This does not certify Secure Boot compatibility. All 0.1.x Core ISOs must be
rebuilt from original media. Legacy Setup uses interactive product-key UI and
never inserts a key; Windows licensing and activation remain unchanged.
