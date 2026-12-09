using SkiaSharp;

namespace Novolis.Documents.Skia;

internal static class SkiaFontLoader
{
    const string RegularFontResource = "Novolis.Documents.Skia.Fonts.GaramondLibre-Regular.otf";
    const string BoldFontResource = "Novolis.Documents.Skia.Fonts.GaramondLibre-Bold.otf";

    /// <summary>
    /// Print fonts keep fractional advances. Hinting snaps each letter onto a 1pt grid,
    /// which is what makes body text look unevenly tracked.
    /// </summary>
    internal static SKFont CreatePrintFont(SKTypeface typeface, float size) =>
        new(typeface, size)
        {
            LinearMetrics = true,
            Hinting = SKFontHinting.None,
            Subpixel = true,
        };

    internal static SKTypeface LoadTypeface(string? path, bool bold)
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

    internal static SKTypeface LoadMonoTypeface(string? family)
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
        var asm = typeof(SkiaFontLoader).Assembly;
        using var stream = asm.GetManifestResourceStream(resourceName);
        if (stream is null)
            return null;

        using var reader = new MemoryStream();
        stream.CopyTo(reader);
        return SKTypeface.FromData(SKData.CreateCopy(reader.ToArray()));
    }
}