using Novolis.Documents;
using Novolis.Documents.Layout;
using Novolis.Math.Measure;
using SkiaSharp;

namespace Novolis.Documents.Skia;

/// <summary>Writes semantic documents and compatibility paged documents to PDF via SkiaSharp.</summary>
public static class DocumentPdf
{
    const string RegularFontResource = "Novolis.Documents.Skia.Fonts.GaramondLibre-Regular.otf";
    const string BoldFontResource = "Novolis.Documents.Skia.Fonts.GaramondLibre-Bold.otf";

    /// <summary>Writes a semantic document to a PDF file.</summary>
    public static void Write(Document document, string path, DocumentPdfOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var bytes = SemanticDocumentPdfRenderer.ToBytes(document, options);
        var dir = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
        File.WriteAllBytes(path, bytes);
    }

    /// <summary>Generates PDF bytes from a semantic document.</summary>
    public static byte[] ToBytes(Document document, DocumentPdfOptions? options = null) =>
        SemanticDocumentPdfRenderer.ToBytes(document, options);

    /// <summary>Renders each page to PNG bytes with the PDF painter.</summary>
    public static IReadOnlyList<byte[]> RenderPagePngs(Document document, DocumentPdfOptions? options = null) =>
        SemanticDocumentPdfRenderer.ToPagePngs(document, options);

    /// <summary>Paginates a semantic document with the renderer's real font metrics.</summary>
    public static PagePlan Layout(Document document, DocumentPdfOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        options ??= new DocumentPdfOptions();
        using var typeface = LoadTypeface(options.BodyFontPath, bold: false);
        using var boldTypeface = LoadTypeface(options.BoldFontPath ?? options.BodyFontPath, bold: true);
        using var monoTypeface = LoadMonoTypeface(document.Typography.CodeFontFamily);
        return SectionPaginator.Paginate(
            document,
            new SkiaTextMeasurer(
                typeface,
                boldTypeface,
                monoTypeface,
                document.Typography.CodeFontFamily));
    }

    /// <summary>Writes a PDF file.</summary>
    public static void Write(PagedDocument document, string path, DocumentPdfOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var bytes = ToBytes(document, options);
        var dir = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
        File.WriteAllBytes(path, bytes);
    }

    /// <summary>Generates PDF bytes.</summary>
    public static byte[] ToBytes(PagedDocument document, DocumentPdfOptions? options = null) =>
        SkiaPagedPdfEmitter.ToBytes(document, options);

    /// <summary>Paginates with the same measurer used for PDF output.</summary>
    public static PagePlan Layout(PagedDocument document, DocumentPdfOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        options ??= new DocumentPdfOptions();
        using var typeface = LoadTypeface(options.BodyFontPath, bold: false);
        using var boldTypeface = LoadTypeface(options.BoldFontPath ?? options.BodyFontPath, bold: true);
        using var monoTypeface = LoadMonoTypeface(document.Typography.CodeFontFamily);
        return DocumentPaginator.Paginate(
            document,
            new SkiaTextMeasurer(typeface, boldTypeface, monoTypeface, document.Typography.CodeFontFamily));
    }

    internal static void DrawPage(
        SKCanvas canvas,
        PagedDocument document,
        PageSlice page,
        int pageCount,
        SKTypeface typeface,
        SKTypeface boldTypeface,
        SKTypeface monoTypeface,
        SkiaTextMeasurer measurer)
    {
        canvas.Clear(SKColors.White);
        var margin = document.Setup.Margin;
        var contentX = margin.Left.Points;
        var contentTop = margin.Top.Points + document.Setup.HeaderBand.Points;
        var contentWidth = document.Setup.Trim.Width.Points - margin.Horizontal.Points;
        var pageWidth = document.Setup.Trim.Width.Points;
        var pageHeight = document.Setup.Trim.Height.Points;

        DrawWatermark(canvas, document, page, pageWidth, pageHeight, boldTypeface);

        foreach (var placed in page.Blocks)
        {
            var y = contentTop + placed.YInContentPt;
            DrawBlock(canvas, document, placed.Block, typeface, boldTypeface, monoTypeface, measurer,
                contentX, y, contentWidth);
        }

        if (page.ShowHeader && document.Header is { } header)
        {
            var text = ResolveHeaderText(header, document, page, pageCount);
            DrawCenteredText(canvas, text, typeface, header.FontSizePt,
                contentX, margin.Top.Points, contentWidth, document.Setup.HeaderBand.Points);
        }

        if (page.ShowFooter && document.Footer is { } footer)
        {
            var text = FormatTemplate(footer.Template, document, page.Number, pageCount, page.ChapterTitle);
            var footerY = pageHeight - margin.Bottom.Points - document.Setup.FooterBand.Points;
            DrawCenteredText(canvas, text, typeface, footer.FontSizePt,
                contentX, footerY, contentWidth, document.Setup.FooterBand.Points);
        }
    }

    static string ResolveHeaderText(
        Header header,
        PagedDocument document,
        PageSlice page,
        int pageCount)
    {
        if (header.UseChapterTitle && !string.IsNullOrWhiteSpace(page.ChapterTitle))
            return page.ChapterTitle;

        return FormatTemplate(header.Template, document, page.Number, pageCount, page.ChapterTitle);
    }

    static void DrawWatermark(
        SKCanvas canvas,
        PagedDocument document,
        PageSlice page,
        float pageWidth,
        float pageHeight,
        SKTypeface boldTypeface)
    {
        if (document.Watermark is not { Text: { Length: > 0 } text } mark)
            return;
        if (!WatermarkApplies(mark.Pages, page.Kind))
            return;

        var opacity = System.Math.Clamp(mark.Opacity, 0f, 1f);
        if (opacity <= 0f)
            return;

        var alpha = (byte)System.Math.Clamp((int)(opacity * 255f), 0, 255);
        var ink = mark.Color;
        using var paint = new SKPaint
        {
            IsAntialias = true,
            Color = new SKColor(ink.R, ink.G, ink.B, alpha),
        };
        using var font = SkiaFontLoader.CreatePrintFont(boldTypeface, System.Math.Max(8f, mark.FontSizePt));

        canvas.Save();
        canvas.Translate(pageWidth / 2f, pageHeight / 2f);
        canvas.RotateDegrees(mark.RotationDegrees);
        canvas.DrawText(text, 0, 0, SKTextAlign.Center, font, paint);
        canvas.Restore();
    }

    static bool WatermarkApplies(WatermarkPages pages, PageKind kind) => kind switch
    {
        PageKind.Cover => (pages & WatermarkPages.First) != 0,
        PageKind.Toc => (pages & WatermarkPages.Toc) != 0,
        PageKind.Last => (pages & WatermarkPages.Last) != 0,
        _ => (pages & WatermarkPages.Body) != 0,
    };

    internal static void DrawBlock(
        SKCanvas canvas,
        PagedDocument document,
        IBlock block,
        SKTypeface typeface,
        SKTypeface boldTypeface,
        SKTypeface monoTypeface,
        SkiaTextMeasurer measurer,
        float x,
        float y,
        float width)
    {
        switch (block)
        {
            case HeadingBlock h:
                var hs = h.Level switch
                {
                    1 => document.Typography.H1SizePt,
                    2 => document.Typography.H2SizePt,
                    3 => document.Typography.H3SizePt,
                    _ => document.Typography.H4SizePt,
                };
                DrawWrappedText(canvas, h.Text, boldTypeface, hs, document.Typography.LineHeight, x, y, width);
                break;
            case ParagraphBlock p:
                DrawWrappedText(canvas, p.Text, typeface, document.Typography.BodyFontSizePt,
                    document.Typography.LineHeight, x, y, width);
                break;
            case TableBlock table:
                SkiaPagedTablePainter.Draw(canvas, document, table, typeface, boldTypeface, x, y, width);
                break;
            case TextBoxBlock textBox:
                SkiaPagedTextBoxPainter.Draw(
                    canvas,
                    textBox,
                    textBox.UseMonospaceFont ? monoTypeface : typeface,
                    x,
                    y,
                    width);
                break;
            case CodeBlock code:
                SkiaPagedCodePainter.Draw(
                    canvas,
                    code,
                    DocumentProse.IsFence(code.Language) ? typeface : monoTypeface,
                    x,
                    y,
                    width);
                break;
            case ImageBlock image:
                DrawImage(canvas, image, x, y);
                break;
            case ColumnsBlock columns:
                SkiaPagedColumnsPainter.Draw(canvas, document, columns, typeface, boldTypeface, monoTypeface, measurer, x, y, width);
                break;
            case SceneBreakBlock s:
                DrawCenteredText(canvas, s.Ornament, typeface, document.Typography.SceneBreakSizePt,
                    x, y, width, document.Typography.SceneBreakSizePt * 1.2f);
                break;
            case LineBreakBlock or PageBreakBlock or BlankPageBlock or CoverBlock or TocBlock:
                break;
        }
    }

    static void DrawImage(SKCanvas canvas, ImageBlock image, float x, float y)
    {
        var width = System.Math.Max(1f, image.WidthPt);
        var height = System.Math.Max(1f, image.HeightPt);
        byte[]? bytes = image.Data;
        string? path = image.Path;
        if (bytes is null && !string.IsNullOrWhiteSpace(path) && File.Exists(path))
            bytes = File.ReadAllBytes(path);
        if (bytes is null || bytes.Length == 0)
            return;

        var isSvg = LooksLikeSvg(bytes, path);
        if (isSvg)
        {
            DrawSvg(canvas, bytes, x, y, width, height);
            return;
        }

        using var data = SKData.CreateCopy(bytes);
        using var bitmap = SKBitmap.Decode(data);
        if (bitmap is null)
            return;
        var dest = new SKRect(x, y, x + width, y + height);
        canvas.DrawBitmap(bitmap, dest, new SKSamplingOptions(SKFilterMode.Linear));
    }

    static bool LooksLikeSvg(byte[] bytes, string? path)
    {
        if (!string.IsNullOrWhiteSpace(path)
            && path.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
            return true;
        var probe = System.Text.Encoding.UTF8.GetString(bytes, 0, System.Math.Min(bytes.Length, 256));
        return probe.Contains("<svg", StringComparison.OrdinalIgnoreCase);
    }

    static void DrawSvg(SKCanvas canvas, byte[] bytes, float x, float y, float width, float height)
    {
        using var svg = new Svg.Skia.SKSvg();
        using var stream = new MemoryStream(bytes);
        if (svg.Load(stream) is null || svg.Picture is null)
            return;

        var bounds = svg.Picture.CullRect;
        if (bounds.Width <= 0f || bounds.Height <= 0f)
            return;

        var scale = System.Math.Min(width / bounds.Width, height / bounds.Height);
        canvas.Save();
        canvas.Translate(x, y);
        canvas.Scale(scale);
        canvas.DrawPicture(svg.Picture);
        canvas.Restore();
    }

    static void DrawWrappedText(
        SKCanvas canvas,
        string text,
        SKTypeface typeface,
        float fontSize,
        float lineHeight,
        float x,
        float y,
        float width)
    {
        using var paint = new SKPaint
        {
            IsAntialias = true,
            Color = SKColors.Black,
        };
        using var font = SkiaFontLoader.CreatePrintFont(typeface, fontSize);
        var lines = WrapLines(text, font, width);
        var step = fontSize * lineHeight;
        var yy = y + fontSize;
        foreach (var line in lines)
        {
            canvas.DrawText(line, x, yy, SKTextAlign.Left, font, paint);
            yy += step;
        }
    }

    static void DrawCenteredText(
        SKCanvas canvas,
        string text,
        SKTypeface typeface,
        float fontSize,
        float x,
        float y,
        float width,
        float bandHeight)
    {
        using var paint = new SKPaint
        {
            IsAntialias = true,
            Color = SKColors.Black,
        };
        using var font = SkiaFontLoader.CreatePrintFont(typeface, fontSize);
        var baseline = y + bandHeight * 0.7f;
        canvas.DrawText(text, x + width / 2f, baseline, SKTextAlign.Center, font, paint);
    }

    internal static List<string> WrapLines(string text, SKFont font, float maxWidth)
    {
        var result = new List<string>();
        foreach (var paragraph in text.Replace("\r\n", "\n").Split('\n'))
        {
            if (string.IsNullOrEmpty(paragraph))
            {
                result.Add(string.Empty);
                continue;
            }

            var words = paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var current = string.Empty;
            foreach (var word in words)
            {
                var candidate = current.Length == 0 ? word : current + " " + word;
                if (font.MeasureText(candidate) <= maxWidth || current.Length == 0)
                {
                    current = candidate;
                }
                else
                {
                    result.Add(current);
                    current = word;
                }
            }

            if (current.Length > 0)
                result.Add(current);
        }

        if (result.Count == 0)
            result.Add(string.Empty);
        return result;
    }

    static string FormatTemplate(
        string template,
        PagedDocument document,
        int pageNumber,
        int pageCount,
        string? chapterTitle)
    {
        var meta = document.Meta;
        var date = meta.Date?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
        var keywords = meta.Keywords.Count == 0 ? string.Empty : string.Join(", ", meta.Keywords);
        return template
            .Replace("{page}", pageNumber.ToString(), StringComparison.OrdinalIgnoreCase)
            .Replace("{pages}", pageCount.ToString(), StringComparison.OrdinalIgnoreCase)
            .Replace("{chapter}", chapterTitle ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{title}", meta.Title ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{subtitle}", meta.Subtitle ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{author}", meta.Author ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{contributors}", meta.Contributors ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{series}", meta.Series ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{publisher}", meta.Publisher ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{subject}", meta.Subject ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{description}", meta.Description ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{keywords}", keywords, StringComparison.OrdinalIgnoreCase)
            .Replace("{identifier}", meta.Identifier ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{language}", meta.Language ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{version}", meta.Version ?? string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("{date}", date, StringComparison.OrdinalIgnoreCase)
            .Replace("{rights}", meta.Rights ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    static SKTypeface LoadTypeface(string? path, bool bold)
    {
        if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
        {
            var tf = SKTypeface.FromFile(path);
            if (tf is not null)
                return tf;
        }

        var resource = bold ? BoldFontResource : RegularFontResource;
        var embedded = LoadEmbeddedTypeface(resource);
        if (embedded is not null)
            return embedded;

        return SKTypeface.FromFamilyName(
            "Garamond Libre",
            bold ? SKFontStyleWeight.Bold : SKFontStyleWeight.Normal,
            SKFontStyleWidth.Normal,
            SKFontStyleSlant.Upright) ?? SKTypeface.Default;
    }

    static SKTypeface LoadMonoTypeface(string? family)
    {
        foreach (var name in new[]
                 {
                     string.IsNullOrWhiteSpace(family) ? "Consolas" : family.Trim(),
                     "Consolas",
                     "Courier New",
                     "Liberation Mono",
                     "Courier",
                 })
        {
            var tf = SKTypeface.FromFamilyName(
                name,
                SKFontStyleWeight.Normal,
                SKFontStyleWidth.Normal,
                SKFontStyleSlant.Upright);
            if (tf is not null)
                return tf;
        }

        return SKTypeface.Default;
    }

    static SKTypeface? LoadEmbeddedTypeface(string resourceName)
    {
        var asm = typeof(DocumentPdf).Assembly;
        using var stream = asm.GetManifestResourceStream(resourceName);
        if (stream is null)
            return null;

        using var reader = new MemoryStream();
        stream.CopyTo(reader);
        // CreateCopy so the typeface owns font bytes independent of this stream.
        return SKTypeface.FromData(SKData.CreateCopy(reader.ToArray()));
    }
}
