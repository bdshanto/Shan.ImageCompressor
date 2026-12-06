# Security Policy

This library reads image files that usually come from people you don't control,
such as uploads to a web app. So a decoder that can be tricked into hanging,
using huge amounts of memory or crashing in an unexpected way is a real
security problem, and we take those reports seriously.

## Supported versions

Fixes go into the latest release. Older versions aren't patched, so if you're
affected, please update to the newest version on
[nuget.org](https://www.nuget.org/packages/Shan.ImageCompressor).

| Version | Supported |
|---|---|
| 2.1.x (latest) | Yes |
| Older | No, please upgrade |

## What counts as a security issue

Please report it privately if you find a file or input that makes the library:

- run for a very long time or forever (a hang or a decompression bomb)
- allocate far more memory than the image should need, or get around the
  `MaxPixels` limit
- throw something other than `InvalidDataException` or `NotSupportedException`
  for bad input, such as `IndexOutOfRangeException`, `OverflowException` or
  `DivideByZeroException`, or crash the process
- read or write outside the buffers it should be using
- keep metadata it's supposed to drop (EXIF, GPS or similar) in the output

Ordinary bugs, such as wrong colours, a file that's bigger than expected or a
format that isn't supported, are not security issues. Please open a normal
issue for those.

## How to report

Please don't open a public issue or pull request for a security problem, since
that tells everyone before there's a fix.

Instead, use GitHub's private reporting: go to the
[Security tab](https://github.com/bdshanto/Shan.ImageCompressor/security) of the
repository and choose **Report a vulnerability**. If that isn't available, send
a message to the maintainer, [@bdshanto](https://github.com/bdshanto), through
the contact details on their GitHub profile, and say only that you have a
security report. We'll sort out a private channel from there.

It helps a lot if you include:

- the library version and the .NET version
- the input file, or a description of how to build it (a small generated file is
  best, and please don't send images of real people or private documents)
- the options you used
- what happened: the exception, the memory use or how long it hung

## What to expect

This is a one-person project, so I'll be straight about timing rather than
promise something I can't keep:

- I'll try to reply within about a week.
- Once I can reproduce it, I'll work on a fix and tell you roughly how long it
  should take.
- The fix goes out as a new version, with a note in the
  [CHANGELOG](CHANGELOG.md). I'll credit you there if you'd like, and leave your
  name out if you'd rather.
- Please give me a reasonable chance to publish a fix before you share the
  details publicly.

Thank you for taking the time to report it instead of just closing the tab.
