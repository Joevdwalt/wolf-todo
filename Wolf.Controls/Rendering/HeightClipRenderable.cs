using Spectre.Console;
using Spectre.Console.Rendering;

namespace Wolf.Controls.Rendering;

internal sealed class HeightClipRenderable(IRenderable content, int height) : IRenderable
{
    public Measurement Measure(RenderOptions options, int maxWidth) => content.Measure(options, maxWidth);
    public IEnumerable<Segment> Render(RenderOptions options, int maxWidth) =>
        Segment.SplitLines(content.Render(options, maxWidth), maxWidth, null)
            .Take(Math.Max(0, height)).SelectMany((line, i) => i == 0
                ? line
                : new[] { Segment.LineBreak }.Concat(line));
}
