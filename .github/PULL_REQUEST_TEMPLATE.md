<!--
Thanks for the pull request. Fill in what applies and delete what doesn't.
For anything big, it's best if there was an issue first. See CONTRIBUTING.md.
-->

## What does this change, and why?

<!-- A few sentences is plenty. Link the issue if there is one: "Fixes #123". -->

## How did you test it?

<!--
What did you run? A bug fix should come with a test that fails without the fix.
If you changed a codec, say whether you checked it against Pillow or libjpeg,
or only round-tripped it through our own encoder. Both are fine to admit.
-->

## Checklist

- [ ] `dotnet test` passes
- [ ] I added or updated a test for this change
- [ ] No new package dependencies (the library uses only what ships with .NET)
- [ ] Corrupt input still throws `InvalidDataException`, never `IndexOutOfRange`, `Overflow` or `DivideByZero`
- [ ] New or changed public API has XML docs
- [ ] No binary image files committed (tests build images in memory or use base64 fixtures)
- [ ] I didn't copy code from a licence-restricted library such as ImageSharp

## Does it change behaviour for existing users?

<!--
A different default, output format, exception type or size outcome counts.
If yes, describe it here and add a CHANGELOG.md entry. The version number
is picked by the maintainer, so please don't bump it yourself.
-->

- [ ] No, existing behaviour is unchanged
- [ ] Yes, described above, with a `CHANGELOG.md` entry

## Anything you're unsure about?

<!-- Questions for the reviewer, trade-offs you weren't sure of, parts you'd like a second look at. -->
