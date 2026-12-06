# Accessibility

Shan.ImageCompressor is a library, so it has no screen, buttons or colours of
its own. That means most of what people usually mean by accessibility doesn't
apply to the package itself. Three things do, and this page is honest about
each of them.

## 1. Images you compress

The library drops all metadata from the images it writes, and that is on
purpose. It matters here because **alt text is not part of the image file**.
Nothing is lost by compressing, but nothing is added either. If your app shows
compressed images to people, giving each one a text description (the `alt`
attribute in HTML, or the equivalent in your UI framework) is still your job,
and it's worth collecting when the image is uploaded.

A few other things that are worth knowing:

- Compression changes the pixels, and sometimes the dimensions. Text inside an
  image (a screenshot, a scanned document, a chart) can become harder to read at
  a low quality or a small size. For images like that, set a higher `MinQuality`
  or a larger `MinWidth`, or use PNG, which stays lossless.
- Images with transparency stay PNG, so the shapes and outlines that people rely
  on aren't turned into a solid background.
- Colour profiles are converted to sRGB, so colours stay as close as possible to
  what the author saw. That matters for people who depend on specific contrast
  between colours.
- Animated GIFs are kept animated. If you show them, think about whether people
  can pause them, since moving images can be a problem for some readers.

## 2. The documentation

The README and the other docs are plain Markdown. We try to:

- use real headings in order, so screen readers and the outline view work
- write link text that makes sense out of context, not "click here"
- give images a text description. The logo in the README has one, and the
  diagrams or screenshots we add in future will too
- avoid meaning that only shows up in colour or in an emoji

If you hit a page that is hard to read with your tools, tell us. That counts as
a bug.

## 3. The desktop sample

The repository includes a Windows sample app
([samples/Shan.ImageCompressor.Desktop](samples/Shan.ImageCompressor.Desktop))
that demonstrates the library. It's a demo, not a product, and **we haven't
tested it with a screen reader or a high-contrast theme, and we haven't set
explicit automation names on its controls**. It uses standard WPF controls, which
get a lot of keyboard and screen reader support for free, but we can't promise
it works well. Please don't copy it into a production app as-is without checking
that yourself.

Improvements here are very welcome. Good first steps would be adding
`AutomationProperties.Name` to the controls, checking the tab order and testing
with Narrator.

## Tell us about a problem

If something gets in your way, whether that's the docs, the sample app, or an
output setting that makes an image hard to read, please
[open an issue](https://github.com/bdshanto/Shan.ImageCompressor/issues/new/choose)
and describe what you were trying to do. You don't need to know the right
technical term. "I can't tell where the focus is" is enough.
