# Credits

Shan.ImageCompressor is MIT licensed (see [LICENSE](LICENSE)) and has no package dependencies. This file credits the work it was built and checked against.

## Images

| File | Author | Licence |
|---|---|---|
| [`docs/images/logo.svg`](docs/images/logo.svg), [`docs/images/logo.png`](docs/images/logo.png) | Hasibul Islam Shanto, drawn for this project | MIT, like the rest of the repository |

The logo is original artwork (a photo frame with two arrows squeezing it), not taken from any third-party image or icon set. The package icon in the NuGet listing is `logo.png`.

## Specifications the codecs implement

The codecs are written from scratch against these public specifications and reference material:

- **PNG** — [PNG Specification, Second Edition](https://www.w3.org/TR/png/) (W3C); zlib streams come from `System.IO.Compression` in the .NET base class library.
- **JPEG** — ITU-T T.81 / ISO 10918-1, including the standard Huffman and quantisation tables of Annex K; the Adobe APP14 marker convention for CMYK/YCCK; EXIF orientation from the CIPA DC-008 (Exif) specification.
- **GIF** — GIF89a specification (CompuServe), including the Netscape looping extension.
- **WebP** — the [WebP container, lossy (VP8) and lossless (VP8L) bitstream specifications](https://developers.google.com/speed/webp/docs/riff_container), and RFC 6386 (VP8). The pixel output is checked against **libwebp** (BSD-3-Clause, The WebM Project Authors).
- **BMP, TGA, TIFF, PNM, QOI** — the format descriptions by Microsoft, Truevision, Adobe/Aldus (TIFF 6.0), Netpbm and the [QOI specification](https://qoiformat.org/) by Dominic Szablewski.
- **ICC colour** — the ICC.1 profile format specification (International Color Consortium) for matrix/TRC RGB profiles.

No source code from these projects is included in this package.

## Tools used for validation

These are used only on a developer machine to check the codecs, and are not shipped or required:

- [**Pillow**](https://python-pillow.org/) (MIT-CMU/HPND licence), which generated the small test fixtures and was the reference for decoded PNG and JPEG pixels.
- **libjpeg / libjpeg-turbo**, as the reference for JPEG file sizes at a given quality.
- **libwebp**, as the reference for WebP decoding.

## Badges

README badges are served by [Shields.io](https://shields.io/) (CC0).

## Why this file exists

An earlier version of this library wrapped SixLabors.ImageSharp. It was replaced by the codecs above so that users of the package inherit no third-party licence terms. If you spot a missing credit, please open an issue or pull request.
