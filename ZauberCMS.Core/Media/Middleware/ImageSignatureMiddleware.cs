using ImageResize.Core.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ZauberCMS.Core.Settings;

namespace ZauberCMS.Core.Media.Middleware;

/// <summary>
/// Refuses an image address that asks the server to cut or size an image without the signature its writer added
/// (ZP-081, Roadmap D255), when <c>Zauber:ImageResize:HmacSecretKey</c> is set: 400, as Umbraco's ImageSharp
/// middleware answers an address without a valid <c>hmac</c>. An address with no command (<c>/media/…/photo.jpg</c>)
/// is the original and needs none. It sits after the restricted-media check (a restricted image is refused for
/// its sign-in first) and in front of the crop step and ImageResize, and follows ImageResize's content roots and
/// extensions, so it guards exactly what those two serve, whatever the request's method (ImageResize does not look at
/// it, ZA-402).
/// </summary>
internal sealed partial class ImageSignatureMiddleware(RequestDelegate next, IOptions<ImageResizeOptions> options,
    IOptions<ZauberSettings> settings, ILogger<ImageSignatureMiddleware> logger)
{
    private readonly byte[]? _key = ImageUrlSignature.KeyFrom(settings.Value.ImageResize.HmacSecretKey);

    public Task InvokeAsync(HttpContext context)
    {
        if (_key == null || !NeedsSignature(context) ||
            ImageUrlSignature.IsValid(_key, context.Request.PathBase, context.Request.Path, context.Request.Query))
        {
            return next(context);
        }

        // Debug only: anyone can send these, and the log must not be theirs to fill
        LogRefused(context.Request.Path.Value ?? string.Empty);
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        context.Response.ContentType = "text/plain";
        return context.Response.WriteAsync("The image address is not signed, or its signature does not match.",
            context.RequestAborted);
    }

    private bool NeedsSignature(HttpContext context)
    {
        // Any method: ImageResize makes a copy for a POST or an OPTIONS as for a GET (ZA-402)
        var resizeOptions = options.Value;
        if (!resizeOptions.EnableMiddleware || !ImageUrlSignature.HasCommand(context.Request.Query))
        {
            return false;
        }

        var relativePath = context.Request.Path.Value?.TrimStart('/') ?? string.Empty;
        return relativePath.Length > 0 && ImageCropMiddleware.Serves(resizeOptions, relativePath);
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Debug, Message = "Refused an unsigned or wrongly signed image address {Path}")]
    partial void LogRefused(string path);
}
