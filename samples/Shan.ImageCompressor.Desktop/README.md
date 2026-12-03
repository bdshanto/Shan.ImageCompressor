# Shan.ImageCompressor — Desktop samples

A Windows (WPF) app that walks through every feature of the library. Each page has live options, a before/after preview, and the C# for exactly those options, ready to copy.

```
dotnet run --project samples/Shan.ImageCompressor.Desktop
```

Needs Windows and the .NET 10 SDK. The app references the library project in this repository, so it always shows the current branch. No image files are needed: it builds its test pictures in memory. You can also open your own file (**Open file…**, Ctrl+O, or drag and drop).

## Pages

| Category | Page | Shows |
|---|---|---|
| Basics | Compress to a target size | `TargetSizeKilobytes`; `Compress(byte[])`, `Compress(Stream)` and `CompressAsync` |
| | Steer how it shrinks | `InitialQuality`, `MinQuality`, `MinWidth`, `ShrinkFactor`, `MaxPasses` |
| Resizing | Resize by pixels (like Paint) | `ResizeWidthPixels`, `ResizeHeightPixels`, `MaintainAspectRatio`, enlarging |
| | Resize by percentage | `ResizeWidthPercent`, `ResizeHeightPercent` |
| | Fit inside a box | `MaxWidth`, `MaxHeight` |
| | Resize filters compared | `Box`, `Triangle`, `CatmullRom`, `Lanczos3`, magnified side by side |
| Editing | Crop, rotate and mirror | `Crop`, `Rotate`, `FlipHorizontal`, `FlipVertical` |
| | EXIF auto-orientation | A phone photo stored sideways (orientation 6) comes out upright |
| Output | Choose the output format | `Output = Auto / Jpeg / Png` with a transparent logo |
| | Metadata and colour profiles | `KeepMetadata`, `ConvertToSrgb`; EXIF, GPS, ICC before and after |
| Formats | Animated GIF | Stays animated (both previews play); palette steps; first frame as a still |
| | WebP input | Lossless and lossy-with-alpha WebP |
| | Every input format | The same picture as JPEG, PNG, GIF, BMP, TIFF, TGA, PNM, QOI and WebP |
| | Detect the real format | `DetectFormat` and `DetectFormatAsync` versus the file extension |
| Advanced | Batch, async and cancellation | A folder through `CompressAsync`, with progress, Cancel and `MaxDegreeOfParallelism` |
| | Errors and keeping the original | Every exception the library throws, and the keep-the-original fallback |
| | Playground | Every option on one page |

Keys: **F5** runs the page, **Esc** cancels, **Ctrl+O** opens a file.

## Sample pictures

The app draws the landscape, phone-photo, logo, BMP, TIFF, PNG, JPEG and GIF samples itself, and writes TGA, PNM and QOI with the small encoders in `Infrastructure/RawEncoders.cs` (Windows has no encoder for those formats). The animated GIF and the WebP files in `Assets/` come from `tools/make_samples.py`, because WPF cannot write them. To rebuild them, install Pillow and run:

```
python samples/Shan.ImageCompressor.Desktop/tools/make_samples.py
```

## Smoke test

```
Shan.ImageCompressor.Desktop.exe --selftest <folder>
```

This runs every page with its default options. It writes a screenshot of each page and its result, plus `report.txt` with the generated code, to the folder. It exits with code 1 if any page failed, so you can run it after a library change to exercise everything the app shows.
