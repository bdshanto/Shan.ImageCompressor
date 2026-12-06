# Contributing

Thanks for wanting to help. This is a small library with one maintainer, so a
few notes up front will save us both time. Please also read the
[Code of Conduct](CODE_OF_CONDUCT.md).

## Before you start

For anything bigger than a typo or an obvious bug fix, open an issue first and
say what you'd like to change. It's much nicer to hear "that's not going to
fit" before you've spent a weekend on it than after.

A few things are decided and unlikely to change:

- **No package dependencies.** The library uses only what ships with .NET. The
  codecs (JPEG, PNG, WebP and the rest) are our own code on purpose, so
  consumers never inherit someone else's licence or security advisories. A pull
  request that adds an imaging, hashing, logging or DI package will be declined,
  however good it is.
- **No copying code from licence-restricted libraries.** In particular, don't
  paste in ImageSharp source. If you port an algorithm from somewhere, tell us
  where it came from and what its licence is.
- **Metadata is dropped.** Output carries no EXIF or other metadata, and there
  is deliberately no option to keep it.

## Reporting a bug

Tell us:

- the library version and the .NET version you're running on
- the format of the input image (JPEG, PNG, WebP, ...) and roughly how big it is
- the options you passed to `ImageCompressionOptions`
- what you expected and what happened, including the exception and message if
  there was one

If you can attach an image that reproduces it, that's the fastest route to a
fix. Please don't send photos of other people or private documents. A tiny
image you generated yourself that shows the same problem is better. If you
can't share the file, describe it as well as you can (a "progressive JPEG,
4:2:0, with an EXIF rotation" is already a big help).

If the problem is security-related, such as a crafted file that hangs the
decoder or eats memory, please report it privately through a security advisory
on the repository instead of a public issue.

## Setting up

You need the .NET SDK. The test project targets `net10.0`, so install that one
at least.

```
git clone https://github.com/bdshanto/Shan.ImageCompressor.git
cd Shan.ImageCompressor
dotnet build
dotnet test
```

The library itself multi-targets .NET 5 through .NET 11, so keep your code
compatible with the older targets. There's a `Compat.cs` for the small gaps.
If a newer API would make something nicer, check that it exists on every target
before you use it.

Where things live:

| Path | What's in it |
|---|---|
| `src/Shan.ImageCompressor/` | The library. One folder per format (`Jpeg/`, `Png/`, `WebP/`, `Gif/`, ...), plus `Processing/` for resizing and orientation. |
| `tests/Shan.ImageCompressor.Tests/` | The xUnit tests. |
| `samples/` | A console examples project and a WPF desktop sample. |

Every codec decodes into `RgbaImage` (8-bit RGBA) and encodes from it, and
`ImageCompressor` is the only place that wires them together. If you're adding
a format, follow that shape.

## Making a change

1. Branch from `main`.
2. Make the change, and add or update a test for it. A bug fix should come with
   a test that fails without the fix.
3. Run `dotnet test` and make sure everything passes.
4. Open a pull request and explain what changed and why. Mention anything you
   weren't sure about.

Some habits the codebase relies on:

- **Corrupt input must throw `InvalidDataException`.** Never let an
  `IndexOutOfRangeException`, `OverflowException` or `DivideByZeroException`
  escape from a decoder. Users will feed this library files from the internet.
  There's a randomized corruption test in `RobustnessTests.cs`; it has caught
  real bugs before.
- **Unsupported files throw `NotSupportedException`**, and only when the image
  actually needs compressing.
- **An image already at or under the target size is returned unchanged.**
- **Check sizes before allocating.** `MaxPixels` is checked from the header
  before any pixel memory is created. Keep it that way for new decoders.
- **Public API gets XML docs.** The build produces a documentation file, so
  missing comments show up as warnings.
- **Nullable reference types are on.**
- **Tests build their images in memory.** The only fixtures are the small base64
  strings in `Fixtures.cs` and `WebPFixtures.cs`. Please don't commit binary
  image files.

## Changing a codec

Round-tripping through our own encoder isn't enough, because a bug in the
encoder and a matching bug in the decoder cancel out and the test passes. So
check against something independent, such as Pillow or libjpeg:

- PNG decoding should match Pillow's pixels exactly.
- JPEG decoding should stay within ±4 per channel of Pillow, with a mean well
  under 0.5.
- Our PNG and JPEG output should open in Pillow, PNG should be lossless, and
  JPEG file sizes should stay within a few percent of Pillow at the same
  quality.

If you need a new test image, generate it with a short Pillow script, keep it
tiny, and paste it in as base64. Please don't hand-edit the fixture files.

## Changes that affect behaviour

If a change alters what the library does for existing callers, such as a
different default, a different output format choice or a different exception,
say so clearly in the pull request. These need a test, a `CHANGELOG.md` entry
and a version bump. The maintainer will handle the release itself:

- Versions follow [SemVer](https://semver.org). A breaking public API change is
  a major version.
- Add your entry to `CHANGELOG.md` under the upcoming version.
- Please don't bump the version in the `.csproj` yourself unless asked. Released
  versions can't be overwritten on nuget.org, so the maintainer picks the
  number.

## Docs

If you change or add a public option, update the README example that shows it.
The README is also the package page on nuget.org, so keep its image links
absolute and its Markdown simple.

## Questions

If you're not sure whether something is a bug or whether an idea fits, just open
an issue and ask. Nobody minds.
