using Microsoft.AspNetCore.Components.Server.Circuits;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Services;

namespace ZauberCMS.Core.Media;

/// <summary>
/// The site's <see cref="IImageUrlGenerator"/> for code that has no services: the crop helpers a view calls without a
/// generator (<c>value.GetCropUrl("banner")</c>) write the address through the one the site registered, so it is
/// signed when the site signs (ZP-081) and served from where a site's own generator says (Roadmap D256), as Umbraco's
/// <c>GetCropUrl</c> uses the registered generator. It is set for each request (a middleware) and each activity of a
/// circuit (<see cref="ImageUrlGeneratorCircuitHandler"/>), in the flow of that work only, as the culture is (D182);
/// outside them (a test, a job) it is <see cref="ImageResizeUrlGenerator.Default"/>.
/// </summary>
internal static class ImageUrlGeneratorScope
{
    private static readonly AsyncLocal<IImageUrlGenerator?> Generator = new();

    /// <summary>The generator of the work this runs in; <see cref="ImageResizeUrlGenerator.Default"/> outside one.</summary>
    public static IImageUrlGenerator Current => Generator.Value ?? ImageResizeUrlGenerator.Default;

    /// <summary>Makes <paramref name="generator"/> the one of the work this runs in and what it starts.</summary>
    public static void Use(IImageUrlGenerator generator) => Generator.Value = generator;
}

/// <summary>Sets the site's image address writer for each activity of a circuit (<see cref="ImageUrlGeneratorScope"/>).</summary>
internal sealed class ImageUrlGeneratorCircuitHandler(IImageUrlGenerator generator) : CircuitHandler
{
    /// <inheritdoc />
    public override Func<CircuitInboundActivityContext, Task> CreateInboundActivityHandler(
        Func<CircuitInboundActivityContext, Task> next) =>
        context =>
        {
            // Set before the activity runs, in this (not async) method, so the activity and what it starts see it
            ImageUrlGeneratorScope.Use(generator);
            return next(context);
        };
}
