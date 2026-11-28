using System.Globalization;
using ImageResize.Core.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ZauberCMS.Core.Media.Middleware;

/// <summary>
/// Serves cropped images (Roadmap D242): an image under ImageResize's content roots asked for with <c>rmode=crop</c>
/// (or <c>cc</c> / <c>rxy</c> without <c>rmode</c>), as ZauberCMS's crop helpers write it. ImageResize only fits an
/// image inside a size, so this step sits just in front of it, after the restricted-media check (which also refuses
/// recycled media) and the media security headers, and hands every other request on unchanged. It follows ImageResize's
/// options: <c>EnableMiddleware</c>, the content roots and extensions, the bounds of a size and quality, the web root,
/// <c>AllowUpscale</c>, <c>MaxSourceBytes</c>, the response cache headers and the resized-image cache.
/// </summary>
internal sealed partial class ImageCropMiddleware(RequestDelegate next, IOptions<ImageResizeOptions> options,
    ImageCropProcessor processor, ILogger<ImageCropMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var resizeOptions = options.Value;
        var relativePath = context.Request.Path.Value?.TrimStart('/') ?? string.Empty;
        if (!resizeOptions.EnableMiddleware ||
            !(HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method)) ||
            relativePath.Length == 0 ||
            !ImageCropRequest.IsCropRequest(context.Request.Query) ||
            !Serves(resizeOptions, relativePath))
        {
            await next(context);
            return;
        }

        if (!ImageCropRequest.TryParse(context.Request.Query, resizeOptions, out var request, out var problem))
        {
            LogInvalidCrop(relativePath, problem!);
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            context.Response.ContentType = "text/plain";
            await context.Response.WriteAsync(problem!, context.RequestAborted);
            return;
        }

        if (request is { Width: null, Height: null, Coordinates: null })
        {
            // Nothing to cut or size: the original, as ImageResize serves one
            await next(context);
            return;
        }

        try
        {
            var (cachedPath, contentType) =
                await processor.EnsureCroppedAsync(relativePath, request!, context.RequestAborted);

            var etag = ImageCropProcessor.ETagOf(cachedPath);
            if (context.Request.Headers.IfNoneMatch.ToString().Contains(etag, StringComparison.Ordinal))
            {
                context.Response.StatusCode = StatusCodes.Status304NotModified;
                return;
            }

            context.Response.ContentType = contentType;
            if (resizeOptions.ResponseCache.SendETag)
            {
                context.Response.Headers.ETag = etag;
            }

            if (resizeOptions.ResponseCache.SendLastModified)
            {
                context.Response.Headers.LastModified =
                    File.GetLastWriteTimeUtc(cachedPath).ToString("R", CultureInfo.InvariantCulture);
            }

            // Restricted media replaces this with "private, no-store" as the response starts
            context.Response.Headers.CacheControl =
                $"public, max-age={resizeOptions.ResponseCache.ClientCacheSeconds.ToString(CultureInfo.InvariantCulture)}";

            await using var file = File.OpenRead(cachedPath);
            context.Response.ContentLength = file.Length;
            await file.CopyToAsync(context.Response.Body, context.RequestAborted);
        }
        catch (FileNotFoundException)
        {
            SetStatus(context, StatusCodes.Status404NotFound);
        }
        catch (UnauthorizedAccessException ex)
        {
            logger.LogWarning(ex, "Path traversal or permission error cropping {Path}", relativePath);
            SetStatus(context, StatusCodes.Status403Forbidden);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The visitor left; the copy is still made for the next one
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "Bad image input cropping {Path}", relativePath);
            SetStatus(context, StatusCodes.Status400BadRequest);
        }
        catch (IOException ex)
        {
            logger.LogError(ex, "I/O error cropping {Path}", relativePath);
            SetStatus(context, StatusCodes.Status500InternalServerError);
        }
    }

    // A failure part way through the body cannot change the status any more
    private static void SetStatus(HttpContext context, int status)
    {
        if (!context.Response.HasStarted)
        {
            context.Response.StatusCode = status;
        }
    }

    /// <summary>
    /// Whether the image at <paramref name="relativePath"/> (the request path without its leading slash) is one the
    /// crop step and ImageResize serve: under a content root, with an extension ImageResize takes.
    /// </summary>
    internal static bool Serves(ImageResizeOptions resizeOptions, string relativePath) =>
        resizeOptions.AllowedExtensions.Contains(Path.GetExtension(relativePath).ToLowerInvariant()) &&
        resizeOptions.ContentRoots.Any(root =>
        {
            var rootPath = root.Trim('/');
            return rootPath.Length > 0 &&
                   relativePath.StartsWith(rootPath + "/", StringComparison.OrdinalIgnoreCase);
        });

    [LoggerMessage(EventId = 1, Level = LogLevel.Warning, Message = "Invalid crop parameters for {Path}: {Problem}")]
    partial void LogInvalidCrop(string path, string problem);
}
