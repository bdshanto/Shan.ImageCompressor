# Changelog

All notable changes are documented here. Format follows [Keep a Changelog](https://keepachangelog.com/), versioning follows SemVer.

## [2.1.0] - 2026-12-03

### Added

- Paint-style resizing, in both of Paint's modes: by pixels (`ResizeWidthPixels`, `ResizeHeightPixels`) or by percent (`ResizeWidthPercent`, `ResizeHeightPercent`), with `MaintainAspectRatio` (default true) for both. Give one side and the other follows, give both to fit inside them, or turn `MaintainAspectRatio` off to give each side its own value. Pixels and percent cannot be mixed. Unlike `MaxWidth`/`MaxHeight` it can enlarge. Applied after crop/rotate/flip and before the `MaxWidth`/`MaxHeight` box, to stills and to every frame of an animated GIF.
- `TargetSizeKilobytes`: the target size in kilobytes (1 KB = 1024 bytes, decimals allowed), so `TargetSizeKilobytes = 500` replaces `TargetSizeBytes = 500 * 1024`. It is the same setting as `TargetSizeBytes`, which stays for compatibility; the README now uses kilobytes throughout.
- `ResizeFilter` now also applies when enlarging: `Box` keeps hard pixel edges, the others smooth them.

### Changed

- When an explicit resize is asked for, the size-driven passes only step quality (or the GIF palette) down and never shrink the image below the requested size. Without one, behaviour is unchanged.

## [2.0.6] - 2026-12-02

### Fixed

- A corrupt TIFF whose `RowsPerStrip` tag is 0 no longer escapes as `DivideByZeroException`; it now surfaces as `InvalidDataException`, like every other corrupt input. Found by the randomized corruption test in CI.

## [2.0.5] - 2026-12-02

### Fixed

- The logo now shows in the README on nuget.org. 2.0.4 used an HTML `<img>` tag, which NuGet does not render (it showed the tag as text); the README now uses Markdown image syntax with the absolute URL.
- Includes the same `RowsPerStrip` TIFF fix as 2.0.6 (below). The first 2.0.5 build failed CI on that bug, so 2.0.6 was published first and 2.0.5 followed once the fix was added to it. The two packages have identical code; prefer 2.0.6 or later.

## [2.0.4] - 2026-12-01

### Fixed

- The logo now shows in the README on nuget.org: it is loaded from an absolute `raw.githubusercontent.com` URL, because NuGet does not resolve relative image paths in HTML.

### Changed

- The logo is simpler: a plain photo icon in two colours. The README comparison table now says the target size is yours to choose (`TargetSizeBytes`). No code changes.

## [2.0.3] - 2026-12-01

### Changed

- Package metadata and README only, no code changes: a keyword-rich description and tags (image compression, resize, thumbnail, ASP.NET Core, .NET 5 to 11, cross-platform, zero dependency), a package title, and a README with badges, install line, an ASP.NET Core upload example and an FAQ, so the package is easier to find in NuGet and web search.
- Added a logo (`docs/images/logo.svg` and `logo.png`), shown in the README and used as the NuGet package icon, and a `CREDITS.md` listing the specifications and reference tools the library was built and checked against.

## [2.0.2] - 2026-11-26

### Changed

- The package now also targets `net10.0` and `net11.0`, so .NET 10 and 11 apps get a build made for them instead of falling back to the `net9.0` one. All 450 tests pass on .NET 10 and 11.
- The publish workflow installs the .NET 11 SDK, which is needed to build the `net11.0` target.
- Faster compression with byte-identical output: passes that only lower JPEG quality reuse the resized image and its colour planes, the transparency scan runs once per resize, the PNG filters, CRC-32 (8 bytes per step) and JPEG bit writer are quicker, and the input is no longer copied twice.

## [2.0.1] - 2026-11-25

### Changed

- The package now targets `net5.0`, `net6.0`, `net7.0`, `net8.0` and `net9.0` (2.0.0 targeted `net8.0` and `net10.0`). A .NET 10 app uses the `net9.0` build.
- On .NET 5 and 6 the library uses small built-in stand-ins for APIs those runtimes lack: a zlib stream (.NET 5), `Stream.ReadExactly` (before .NET 7), and a scalar JPEG inverse DCT in place of the vectorised one (before .NET 7). Output is the same on every target, except that .NET 5 compresses PNG data at the framework's regular `Optimal` level rather than `SmallestSize`, so its PNG files can be a little larger.
- Tests were run on .NET 5, 6, 7, 8, 9 and 10: all 450 pass on each.
- The NuGet publish workflow no longer requires the tag to be on `main`.

## [2.0.0] - 2026-11-24

### Breaking

- `ImageCompressor` now throws `InvalidImageException` (corrupt, truncated, over `MaxPixels`, not an image) and `UnsupportedImageException` (recognised but not decodable), both deriving from the new `ImageCompressionException` and carrying the detected `Format`. They replace `InvalidDataException` and `NotSupportedException`, which `InvalidDataException` being sealed made impossible to subclass. Catch `ImageCompressionException` (or the two new types) instead.

### Fixed

- `MinWidth` is now a true floor: the last shrink step lands exactly on it instead of stepping past it (1600 → 1280 → 1024 → 819 with `MinWidth = 1000`).

### Added

- Input formats: **TIFF** (classic, first image: 1–16-bit gray/palette/RGB(A)/CMYK; uncompressed, PackBits, LZW, Deflate; predictor; both byte orders; orientation; ICC), **TGA**, **PNM** (PBM/PGM/PPM, ASCII and binary), **QOI**, and **CMYK/YCCK JPEG**.
- `ImageCompressionOptions.Output` (`Auto`/`Jpeg`/`Png`) to choose the output format; forcing JPEG flattens transparency onto white.
- `ImageCompressionOptions.KeepMetadata` (default false) carries EXIF — orientation reset, since the pixels are rotated upright — and the ICC profile to JPEG and PNG output.
- `ImageCompressionOptions.ConvertToSrgb` (default true): pixels from an embedded RGB matrix/TRC ICC profile are converted to sRGB before the profile is dropped, so Adobe RGB / Display P3 photos no longer look dull. Verified against LittleCMS.
- `ImageCompressionOptions.MaxDegreeOfParallelism` (default 0 = all cores): resizing, colour conversion, JPEG colour conversion and DCT/quantisation now run across cores, about 1.8× faster on a 12-megapixel photo. The output is byte-identical whatever the setting; use 1 on a busy server.
- **Animated GIF** compression. An animated GIF is decoded frame by frame (disposal methods 0–3, per-frame delays, transparency, the NETSCAPE loop count) and re-encoded as an animated GIF with one shared palette and changed-region frames. The palette steps down from 256 colours before pixels are dropped. Previously it was rejected as unsupported. Asking for `Output = Jpeg` or `Png` takes the first frame instead.
- **WebP** input: lossy (VP8 key frames, with the alpha plane) and lossless (VP8L, all four transforms), plus ICC profile and EXIF from the extended header. Verified bit-exact against libwebp on 20 reference files. Animated WebP is rejected with `UnsupportedImageException`; there is no WebP output.
- Editing options: `MaxWidth`/`MaxHeight` (fit inside a box, never enlarge), `Crop` (`CropRegion`), `Rotate` (`Rotation`), `FlipHorizontal`/`FlipVertical`, and `Filter` (`ResizeFilter.Box`, `Triangle`, `CatmullRom`, `Lanczos3`). They apply even to a file already under `TargetSizeBytes`, and a file the edits turn out not to change is still returned untouched. They apply to every frame of an animation.
- JPEG decoding is faster: dequantisation and the inverse DCT run across cores with a vectorised IDCT, and chroma upsampling and colour conversion run across cores. About 20–30% less time on a 12-megapixel JPEG, with byte-identical output.
- A runnable examples project section for each of the above.

### Changed

- `MaxPixels` bounds the pixels across all frames of an animated GIF, not just one frame, so a long animation cannot expand into gigabytes.
- The default resize filter is unchanged (`Box`), so existing output is byte-identical.

## [1.1.0] - 2026-11-24

### Added

- Progressive JPEG decoding (spectral selection and successive approximation, restart intervals), checked against libjpeg.
- GIF input: the first frame with interlacing and the transparent colour index. Animated GIFs are rejected with `NotSupportedException` instead of being flattened to a still.
- BMP input: 1/4/8-bit palette, 16/24/32-bit, `BI_BITFIELDS` (including alpha masks and V4/V5 headers), RLE4/RLE8, top-down and bottom-up.
- Synchronous `ImageCompressor.Compress(Stream, ...)` and `Compress(byte[], ...)`.
- Option validation: unusable values throw `ArgumentOutOfRangeException` naming the property; a null input throws `ArgumentNullException`.
- A transparent GIF or BMP stays PNG, like a transparent PNG.
- Tests: reference fixtures for every new format, a corruption/truncation test over every fixture, and sync/async equivalence.

### Fixed

- A PNG whose compressed data is damaged threw a raw `ZLibException`; it now throws `InvalidDataException` like every other corrupt input.

## [1.0.1] - 2026-11-24

### Changed

- Package metadata: added release notes, repository URL, project URL and copyright.
- Releases are now published from GitHub Actions through nuget.org Trusted Publishing (no stored API key).
- No code or behaviour changes from 1.0.0.

## [1.0.0] - 2026-11-24

### Added

- `ImageCompressor.CompressAsync`, `DetectFormatAsync` and `DetectFormat`.
- `ImageCompressionOptions` (target size, quality, min width, shrink factor, max passes, `MaxPixels`).
- Self-contained PNG codec (all colour types and depths, Adam7, tRNS) and baseline JPEG codec (any subsampling, restart intervals, EXIF orientation, interpolated chroma upsampling). No package dependencies.
- Alpha-aware output: opaque images become JPEG, transparent images stay PNG.
