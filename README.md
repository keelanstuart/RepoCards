# RepoCards

RepoCards turns a handful of screenshots, an icon, and a little JSON into a polished, animated SVG showcase for your software. Give each project its own personality while keeping a consistent look across your GitHub profile, repository READMEs, or website.

The resulting cards are self-contained images: no JavaScript, external image hosting, GitHub tokens, or web services required. Once you've put a card together, regenerating it can become part of your release process.

## Features

- Consistent 480 × 340 scalable card layout with project name, icon, screenshot viewport, tagline, and an **Explore ↗** label.
- Sliding, fading, or static screenshot displays, with adjustable timing.
- Independent background, foreground, and gradient accent colors.
- Bitmap icons or configurable font glyphs; optional vector glyph outlines in the Windows-enabled version.
- Configurable outer border thickness in the border-width-enabled version.
- Embedded screenshot data, so the original assets do not need to accompany the generated SVG.
- Command-line generation of individual cards or multiple cards in one invocation.

## Getting started

Build with Visual Studio or the .NET 8 SDK:

```powershell
dotnet build -c Release
```

The Windows version with glyph-to-path support uses `net8.0-windows` and `UseWindowsForms` in the project file to access GDI+; it is still a console application. Earlier versions target `net8.0` and do not require Windows-specific APIs.

To publish a self-contained Windows executable:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

## Your first RepoCard

A `.RepoCard` file is simply a JSON configuration file with a slightly more interesting extension. Arrange your files however you like. For example:

```text
MyProject/
  MyProject.RepoCard
  media/
    icon.png
    main.png
    settings.png
```

Create `MyProject.RepoCard`:

```json
{
  "name": "MyProject",
  "tagline": "Small tool. Big ideas.",
  "icon": "media/icon.png",
  "screenshots": ["media/main.png", "media/settings.png"],
  "background": "#0D1117",
  "accent": "#58A6FF",
  "accent2": "#3FB950",
  "output": "media/MyProject.svg"
}
```

Generate the card:

```powershell
RepoCards.exe MyProject.RepoCard
```

Or, from the RepoCards source directory:

```powershell
dotnet run --project RepoCards.csproj -- "D:\Projects\MyProject\MyProject.RepoCard"
```

Open the resulting SVG in your browser to see the animation. All asset paths and output paths are resolved relative to the configuration file, not the current working directory. Absolute paths also work.

## Configuration reference

Property names are case-insensitive. JSON comments and trailing commas are accepted by the configuration reader. Colors use six-digit `#RRGGBB` values unless otherwise noted.

### Project and appearance

| Property | Default | Description |
| --- | --- | --- |
| `name` | Required | Project title. |
| `tagline` | Empty | Short description or shameless pun. |
| `background` | `#0D1117` | Card background. |
| `foreground` | `#E6EDF3` | Title and tagline color. |
| `accent` | `#58A6FF` | Primary accent, used for decorations, indicators, Explore text, and frame gradient. |
| `accent2` | Same as `accent` | Second endpoint of the frame and title-underline gradient. Omit for a solid accent. |
| `borderWidth` | `2` | Outer frame stroke width in SVG units; requires the configurable-border revision. Values around 2–6 work well. |
| `output` | Derived from configuration filename | Destination `.svg` file. Specify explicitly for predictable naming. |

Long titles and taglines are reduced in size and clipped if necessary; keep them concise. The footer reserves space for the Explore label. The outer border scales with the card; a 6-unit border displayed at half size is approximately 3 pixels wide.

### Icons and glyphs

Provide either `icon` or `glyph`. A nonblank glyph takes precedence over the image icon.

| Property | Default | Description |
| --- | --- | --- |
| `icon` | None | Path to a PNG, JPEG, WebP, or GIF icon. |
| `glyph` | None | Character or short symbol to display instead of an image. |
| `glyphFontFamily` | `Segoe UI Symbol, Segoe UI Emoji, Segoe UI, Arial, sans-serif` | Font family or fallback list in text mode. Use one installed font family in path mode. |
| `glyphFontSize` | `28` | Font size in SVG units (8–96 accepted by the original glyph revision). Around 28–48 is a useful starting point for the 52 × 52 badge. |
| `glyphWeight` | `"400"` | Font weight string, e.g. `"400"`, `"700"`, or `"bold"`. |
| `glyphColor` | Foreground | `foreground`, `fg`, `accent`, `accent2`, `white`, or a literal `#RRGGBB` color. |
| `glyphAsPath` | `false` | Convert glyph to a monochromatic SVG outline at generation time; requires the Windows glyph-outline revision. |

#### Bitmap icon example — `GitHubTraffic.RepoCard`

```json
{
  "name": "GitHubTraffic",
  "tagline": "Your repositories. Your history. Your data.",
  "icon": "media/icon.png",
  "screenshots": ["media/main.png", "media/history.png"],
  "background": "#0D1117",
  "accent": "#58A6FF",
  "accent2": "#3FB950",
  "output": "GitHubTraffic.svg"
}
```

A square PNG with transparency (128 or 256 pixels) is a good choice. ICO files must be converted to a supported image format first.

#### Vector glyph example — `sfxPackager.RepoCard`

```json
{
  "name": "sfxPackager",
  "tagline": "Installer Construction Kit.",
  "glyph": "\u2699",
  "glyphFontFamily": "Segoe UI Symbol",
  "glyphFontSize": 40,
  "glyphWeight": "400",
  "glyphColor": "foreground",
  "glyphAsPath": true,
  "screenshots": ["samples/example_packager2.png", "samples/example_license1.png"],
  "background": "#321711",
  "foreground": "#F3E6ED",
  "accent": "#A08080",
  "accent2": "#200810",
  "borderWidth": 6,
  "holdSeconds": 4,
  "transitionSeconds": 0.8,
  "fit": "cover",
  "animation": "fade",
  "output": "sfxPackager.svg"
}
```

In ordinary text mode, the viewer must have a suitable font installed. Webdings and Wingdings may display ordinary letters or missing-character boxes on other platforms. With `glyphAsPath: true`, the installed font's outline is extracted on the generating machine and centered geometrically in the badge. The viewer no longer needs that font for the icon. The title and tagline remain ordinary SVG text.

Use a character actually supported by the chosen font. A Unicode package emoji is not a Webdings character. Color emoji artwork may not have a suitable monochrome outline; use a bitmap icon if you want its original colors. In the GDI+ path implementation, weights of 600 or greater (or `bold`) select bold, otherwise regular is used; arbitrary CSS weights are not reproduced exactly. Ensure your font license permits the intended use of its outlines.

### Screenshots and animation

| Property | Default | Description |
| --- | --- | --- |
| `screenshots` | Required | Ordered array of 1–12 local image paths. |
| `fit` | `contain` | `contain` shows the entire image; `cover` zooms to fill the viewport and crops excess. |
| `animation` | `slide` | `slide`, `fade`, or `none`. |
| `holdSeconds` | `4` | Time each screenshot is held, 0.5–120 seconds. |
| `transitionSeconds` | `0.8` | Transition duration, 0.1–10 seconds. |

Supported screenshot formats: PNG, JPEG (`.jpg` or `.jpeg`), WebP, and GIF. Screenshots can have different dimensions and aspect ratios. The viewport is 448 × 202 SVG units.

- **Contain:** preserves every part of the screenshot, with unused space as necessary. Ideal for application windows and dialogs.
- **Cover:** preserves aspect ratio but fills the entire viewport, cropping centrally. Great for games, rendering engines, and scenic imagery.
- **Slide:** scrolls horizontally between screenshots and loops back to the first.
- **Fade:** transitions between screenshots using opacity.
- **None:** displays only the first screenshot. A single screenshot also produces a static card.

For an animated card, the full loop lasts approximately `screenshots.Length × (holdSeconds + transitionSeconds)` seconds. Three screenshots with the defaults take 14.4 seconds per loop.

For example, a static card may contain:

```json
{
  "name": "RepoCards",
  "tagline": "It made THIS.",
  "glyph": "\u2605",
  "glyphFontFamily": "Segoe UI Symbol",
  "glyphColor": "accent",
  "screenshots": ["media/recursive-card.png"],
  "animation": "none",
  "output": "RepoCards.svg"
}
```

## Command-line usage

```powershell
RepoCards.exe --help
RepoCards.exe Celerity.RepoCard
RepoCards.exe Celerity.RepoCard Wabbus.RepoCard Pool.RepoCard
```

Quote paths containing spaces. A failed card reports an error without preventing other supplied configurations from being processed. The process returns a nonzero exit code if generation fails.

The original batch implementation recursively searches for a hardcoded filename pattern. If your build has been updated to search for `*.RepoCard`, use:

```powershell
RepoCards.exe --batch "D:\Projects"
```

For compatibility with builds that still use the original pattern, PowerShell can pass the `.RepoCard` filenames explicitly:

```powershell
$cards = @(Get-ChildItem 'D:\Projects' -Filter '*.RepoCard' -Recurse -File |
    ForEach-Object { $_.FullName })
if ($cards.Count -gt 0) { & 'D:\Tools\RepoCards.exe' @cards }
```

## Show off your projects on GitHub

Commit your generated SVG to the repository containing your README. For a GitHub profile README, this is typically the public repository named after your username.

```html
<p align="center">
  <a href="https://github.com/keelanstuart/Celerity"><img src="assets/cards/celerity.svg" width="32%" alt="Celerity — Gaming, Graphics, and Simulation!"></a>
  <a href="https://github.com/keelanstuart/sfxPackager"><img src="assets/cards/sfxPackager.svg" width="32%" alt="sfxPackager — Installer Construction Kit."></a>
  <a href="https://github.com/keelanstuart/Possum"><img src="assets/cards/possum.svg" width="32%" alt="PossumAudio"></a>
</p>
```

Each card is an independent image wrapped in a link. The **Explore ↗** label is decorative; the enclosing link makes the whole card clickable. GitHub does not allow arbitrary JavaScript or interactive controls inside an embedded SVG image.

Use `width="32%"` for approximately three cards per row, `width="48%"` for two, or a fixed width such as `width="320"`. Actual wrapping depends on the page width and renderer. The SVG's viewBox handles scaling automatically; you don't need to regenerate cards for different display sizes. Raster screenshots cannot gain detail by being enlarged.

## Make it part of your release process

Keep the `.RepoCard` configuration and its source screenshots alongside your project. When the UI changes, replace the screenshots and run RepoCards again. You can also invoke the utility from a post-build or release script:

```powershell
& 'D:\Tools\RepoCards.exe' "$PSScriptRoot\MyProject.RepoCard"
if ($LASTEXITCODE -ne 0) { throw 'RepoCard generation failed.' }
```

Commit the updated SVG along with the release. If you maintain a separate profile repository, copy the updated card there too.

## Tips and troubleshooting

- **Huge SVG?** Images are embedded as Base64, adding roughly 33% to the source image data. Resize large screenshots to around 800–1200 pixels wide before generation, or use compressed JPEG/WebP for photographic content. PNG is often best for crisp UI text. Scaling in SVG does not reduce file size.
- **Unexpected blank space?** Switch from `contain` to `cover` if cropping is acceptable.
- **Wrong glyph or colored emoji?** Choose a supported character and font; use `glyphAsPath` for a portable monochrome outline. Inspect the generated SVG: the badge should contain a `<path>` instead of the font-dependent glyph `<text>` when path mode is active. If it doesn't, check that you're running the updated executable.
- **Border width ignored?** Verify that the executable includes the configurable-border patch. Older builds hardcode the width at 2.
- **Animation not playing?** Open the SVG directly in a modern browser. Some viewers and thumbnail generators show only a static frame. GitHub/browser rendering behavior can vary. Use multiple screenshots and verify that animation is not set to `none`.
- **Tagline cut off?** Shorten it. The card has a fixed design, with space reserved for Explore.
- **Quotes in JSON?** Escape ASCII double quotes with a backslash: `"tagline": "It made \"THIS\"."`. Typographic quotes do not require escaping. Escape Windows backslashes too, or use forward slashes in paths.
- **Nothing generated in batch mode?** Check the search pattern used by your build, or supply the files explicitly as shown above.
- **Publishing screenshots?** Check them for credentials, personal information, internal URLs, or other data you don't want public. Embedded images can be extracted from the SVG.

## How it works

RepoCards builds an SVG document with `System.Xml.Linq`. Raster assets are embedded as data URIs. SVG clipping and aspect-ratio rules handle the viewport; SMIL animations control screenshot transitions and position indicators. No browser automation or network access is needed to generate a card.

The optional Windows outline mode uses GDI+ to obtain glyph geometry and serializes lines and cubic Bézier curves into SVG path commands. Generated cards can be viewed without .NET or Windows installed.

Now go give your repositories a little personality. Dive in!
