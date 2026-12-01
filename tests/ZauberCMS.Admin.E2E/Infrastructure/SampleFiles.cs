using System.Text;
using Microsoft.AspNetCore.Components.Forms;
using SkiaSharp;

namespace ZauberCMS.Admin.E2E.Infrastructure;

/// <summary>
/// The sample site's media files, made in code so they are the same on every run and nothing binary is committed:
/// images drawn with SkiaSharp (the image library ZauberCMS already uses), a small valid PDF and a text file. Each is
/// handed to <c>IMediaService</c> as an upload (<see cref="IBrowserFile"/>), so it goes through the real upload checks.
/// </summary>
internal static class SampleFiles
{
    public static IBrowserFile Image(string name, int width, int height, SKColor from, SKColor to)
    {
        using var surface = SKSurface.Create(new SKImageInfo(width, height));
        var canvas = surface.Canvas;
        using (var paint = new SKPaint())
        {
            paint.Shader = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(width, height), [from, to],
                SKShaderTileMode.Clamp);
            canvas.DrawRect(0, 0, width, height, paint);
        }

        using (var paint = new SKPaint())
        {
            paint.Color = SKColors.White.WithAlpha(90);
            paint.IsAntialias = true;
            canvas.DrawCircle(width * 0.7f, height * 0.4f, Math.Min(width, height) * 0.25f, paint);
        }

        using var image = surface.Snapshot();
        var jpeg = name.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase);
        using var data = image.Encode(jpeg ? SKEncodedImageFormat.Jpeg : SKEncodedImageFormat.Png, 90);
        return new MemoryBrowserFile(name, jpeg ? "image/jpeg" : "image/png", data.ToArray());
    }

    /// <summary>A one-page PDF with a line of text (the upload check reads its <c>%PDF</c> header).</summary>
    public static IBrowserFile Pdf(string name, string text)
    {
        var content = $"BT /F1 24 Tf 72 720 Td ({text}) Tj ET";
        var objects = new[]
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>",
            $"<< /Length {content.Length} >>\nstream\n{content}\nendstream",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"
        };
        var pdf = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int>();
        for (var i = 0; i < objects.Length; i++)
        {
            offsets.Add(pdf.Length);
            pdf.Append(System.Globalization.CultureInfo.InvariantCulture, $"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
        }

        var xref = pdf.Length;
        pdf.Append(System.Globalization.CultureInfo.InvariantCulture, $"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets)
        {
            pdf.Append(System.Globalization.CultureInfo.InvariantCulture, $"{offset:D10} 00000 n \n");
        }

        pdf.Append(System.Globalization.CultureInfo.InvariantCulture,
            $"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return new MemoryBrowserFile(name, "application/pdf", Encoding.ASCII.GetBytes(pdf.ToString()));
    }

    public static IBrowserFile Text(string name, string text) =>
        new MemoryBrowserFile(name, "text/plain", Encoding.UTF8.GetBytes(text));

    private sealed class MemoryBrowserFile(string name, string contentType, byte[] content) : IBrowserFile
    {
        public string Name => name;
        public DateTimeOffset LastModified { get; } = new(2026, 11, 1, 9, 0, 0, TimeSpan.Zero);
        public long Size => content.Length;
        public string ContentType => contentType;

        public Stream OpenReadStream(long maxAllowedSize = 512000, CancellationToken cancellationToken = default) =>
            new MemoryStream(content, writable: false);
    }
}
