using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using SkiaSharp;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Media;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Middleware;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Services;
using ZauberCMS.Core.Settings;
using ZauberCMS.Core.Tests.Infrastructure;
using MediaItem = ZauberCMS.Core.Media.Models.Media;

namespace ZauberCMS.Core.Tests.Media;

/// <summary>
/// ZP-081 (Roadmap D255, D256): with <c>Zauber:ImageResize:HmacSecretKey</c> set, the image addresses ZauberCMS writes
/// carry a signature, and a resize or crop without it, or with one that does not match, is refused (400), as Umbraco's
/// <c>HMACSecretKey</c> does; the original needs none; the crop helpers sign through the site's generator without
/// being given it; with no secret nothing changes.
/// </summary>
public class SignedImageTests : IAsyncLifetime
{
    private const string Secret = "a-test-secret-that-is-long-enough-to-sign-with-0123456789";

    private TestSite _site = null!;

    public async ValueTask InitializeAsync() =>
        _site = await TestSite.CreateAsync(new Dictionary<string, string?> { ["Zauber:ImageResize:HmacSecretKey"] = Secret });

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private IImageUrlGenerator Generator => _site.Services.GetRequiredService<IImageUrlGenerator>();

    [Fact]
    public async Task ZP081_an_address_the_site_wrote_is_served_and_one_changed_or_unsigned_is_refused()
    {
        var url = await AddImageAsync("photo.png");
        var signed = Generator.GetImageUrl(new ImageUrlOptions { ImageUrl = url, Width = 20 })!;
        Assert.Contains("&hmac=", signed, StringComparison.Ordinal);

        Assert.True((await RequestAsync(signed)).PassedOn);
        // Another size with the same signature, no signature, and a signature of the wrong length: refused
        var changed = await RequestAsync(signed.Replace("width=20", "width=21", StringComparison.Ordinal));
        Assert.Equal((StatusCodes.Status400BadRequest, false), (changed.Status, changed.PassedOn));
        Assert.Equal(StatusCodes.Status400BadRequest, (await RequestAsync($"{url}?width=20")).Status);
        Assert.Equal(StatusCodes.Status400BadRequest, (await RequestAsync($"{url}?width=20&hmac=abc")).Status);
        // A command added to a signed address is not signed
        Assert.Equal(StatusCodes.Status400BadRequest, (await RequestAsync(signed + "&quality=5")).Status);
    }

    // ZA-402: ImageResize makes a copy whatever the method, so the signature is asked for whatever the method
    [Theory]
    [InlineData("POST")]
    [InlineData("OPTIONS")]
    [InlineData("PUT")]
    [InlineData("HEAD")]
    public async Task ZA402_an_unsigned_resize_is_refused_whatever_the_method(string method)
    {
        var url = await AddImageAsync("photo.png");

        var unsigned = await RequestAsync($"{url}?width=20", method: method);
        var signed = await RequestAsync(Generator.GetImageUrl(new ImageUrlOptions { ImageUrl = url, Width = 20 })!,
            method: method);

        Assert.Equal((StatusCodes.Status400BadRequest, false), (unsigned.Status, unsigned.PassedOn));
        Assert.True(signed.PassedOn);
    }

    // ZA-406: two queries that differ never sign the same; an address signed again keeps one signature
    [Fact]
    public void ZA406_what_is_signed_tells_every_query_apart_and_a_signed_address_is_signed_once()
    {
        StringValues Of(Dictionary<string, StringValues> query, string name) =>
            query.TryGetValue(name, out var value) ? value : default;
        var twice = new Dictionary<string, StringValues> { ["width"] = new(["1", "2"]) };
        var joined = new Dictionary<string, StringValues> { ["width"] = "1,2" };
        var smuggled = new Dictionary<string, StringValues> { ["height"] = "200&width=300" };
        var plain = new Dictionary<string, StringValues> { ["height"] = "200", ["width"] = "300" };

        Assert.NotEqual(ImageUrlSignature.Canonical("media/a/b.png", n => Of(twice, n)),
            ImageUrlSignature.Canonical("media/a/b.png", n => Of(joined, n)));
        Assert.NotEqual(ImageUrlSignature.Canonical("media/a/b.png", n => Of(smuggled, n)),
            ImageUrlSignature.Canonical("media/a/b.png", n => Of(plain, n)));

        var signed = Generator.GetImageUrl(new ImageUrlOptions { ImageUrl = "media/a/b.png", Width = 20 })!;
        var again = Generator.GetImageUrl(new ImageUrlOptions { ImageUrl = signed, Height = 30 })!;
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(again, "hmac="));
        Assert.True(((ImageResizeUrlGenerator)Generator).Signs);
    }

    [Theory]
    [InlineData("")]
    [InlineData("?v=2")]
    public async Task ZP081_the_original_needs_no_signature(string query)
    {
        var url = await AddImageAsync("photo.png");

        Assert.True((await RequestAsync(url + query)).PassedOn);
    }

    [Fact]
    public async Task ZP081_every_command_is_signed_and_values_that_change_nothing_are_not()
    {
        var url = await AddImageAsync("photo.png");
        var crop = Generator.GetImageUrl(new ImageUrlOptions
        {
            ImageUrl = url + "?v=3", Width = 40, Height = 20, Quality = 80, Mode = ImageCropMode.Crop,
            FocalPoint = new ImageCropperFocalPoint { Left = 0.25m, Top = 0.75m }
        })!;

        Assert.True((await RequestAsync(crop)).PassedOn);
        Assert.True((await RequestAsync(crop.Replace("v=3", "v=4", StringComparison.Ordinal))).PassedOn);
        foreach (var (from, to) in new[] { ("rxy=0.25,0.75", "rxy=0.5,0.75"), ("quality=80", "quality=81"),
                     ("height=20", "height=21"), ("rmode=crop", "rmode=max") })
        {
            Assert.Equal(StatusCodes.Status400BadRequest,
                (await RequestAsync(crop.Replace(from, to, StringComparison.Ordinal))).Status);
        }
    }

    [Fact]
    public async Task ZP081_a_signed_address_is_served_below_a_path_base_written_with_or_without_it()
    {
        var url = await AddImageAsync("photo.png");
        var relative = Generator.GetImageUrl(new ImageUrlOptions { ImageUrl = url, Width = 20 })!;
        var withBase = Generator.GetImageUrl(new ImageUrlOptions { ImageUrl = $"https://example.com/site/{url}", Width = 20 })!;

        Assert.True((await RequestAsync(relative, pathBase: "/site")).PassedOn);
        Assert.True((await RequestAsync(withBase[withBase.IndexOf("/site/", StringComparison.Ordinal)..]["/site".Length..],
            pathBase: "/site")).PassedOn);
        // The same path, case and slashes written another way, is the same image
        Assert.True((await RequestAsync("/" + relative.Replace("media/", "MEDIA//", StringComparison.Ordinal))).PassedOn);
    }

    [Fact]
    public async Task ZP081_an_address_outside_the_resizers_folders_is_not_checked()
    {
        Assert.True((await RequestAsync("/css/site.css?width=20")).PassedOn);
        Assert.True((await RequestAsync("/media/a/readme.txt?width=20")).PassedOn);
    }

    [Fact]
    public async Task ZP081_a_signed_crop_goes_through_to_the_crop_step_and_is_made()
    {
        var url = await AddImageAsync("photo.png");
        var signed = Generator.GetImageUrl(new ImageUrlOptions
            { ImageUrl = url, Width = 20, Height = 20, Mode = ImageCropMode.Crop })!;
        var crop = ActivatorUtilities.CreateInstance<ImageCropMiddleware>(_site.Services,
            (RequestDelegate)(_ => Task.CompletedTask));
        var signature = ActivatorUtilities.CreateInstance<ImageSignatureMiddleware>(_site.Services,
            (RequestDelegate)crop.InvokeAsync);

        var context = Context(signed);
        await signature.InvokeAsync(context);

        Assert.True(context.Response.StatusCode == StatusCodes.Status200OK,
            signed + " " + System.Text.Encoding.UTF8.GetString(((MemoryStream)context.Response.Body).ToArray()));
        using var image = SKBitmap.Decode(((MemoryStream)context.Response.Body).ToArray());
        Assert.Equal((20, 20), (image.Width, image.Height));
    }

    [Fact]
    public async Task D256_the_crop_helpers_sign_through_the_sites_generator_in_a_request_or_circuit()
    {
        var url = await AddImageAsync("photo.png");
        var value = new ImageCropperValue
        {
            Src = url, Crops = [new ImageCropperCrop { Alias = "square", Width = 10, Height = 10 }]
        };
        var media = new MediaItem { Url = url };

        // Outside a request or circuit: ZauberCMS's resizer, which signs nothing
        Assert.DoesNotContain("hmac=", await Task.Run(() => value.GetCropUrl("square")!, Ct), StringComparison.Ordinal);

        // In a request: the middleware sets the site's generator for what the request runs
        var inRequest = await Task.Run(() =>
        {
            ImageUrlGeneratorScope.Use(Generator);
            return (value.GetCropUrl("square")!, value.GetCropUrl(5, 5)!, media.GetCropUrl(5, 5)!, media.GetResizeUrl(5)!);
        }, Ct);
        Assert.All(new[] { inRequest.Item1, inRequest.Item2, inRequest.Item3, inRequest.Item4 },
            u => Assert.Contains("&hmac=", u, StringComparison.Ordinal));
        Assert.True((await RequestAsync(inRequest.Item1)).PassedOn);

        // In a circuit: each activity gets it
        var handler = new ImageUrlGeneratorCircuitHandler(Generator);
        string? inCircuit = null;
        await Task.Run(() => handler.CreateInboundActivityHandler(_ =>
        {
            inCircuit = value.GetCropUrl("square");
            return Task.CompletedTask;
        })(null!), Ct);
        Assert.Contains("&hmac=", inCircuit, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ZP081_with_no_secret_nothing_is_signed_or_refused()
    {
        await using var site = await TestSite.CreateAsync();
        var generator = site.Services.GetRequiredService<IImageUrlGenerator>();

        Assert.Equal("media/a/b.png?width=20",
            generator.GetImageUrl(new ImageUrlOptions { ImageUrl = "media/a/b.png", Width = 20 }));
        var middleware = ActivatorUtilities.CreateInstance<ImageSignatureMiddleware>(site.Services,
            (RequestDelegate)(_ => Task.CompletedTask));
        var context = Context("media/a/b.png?width=20", site.Services);
        await middleware.InvokeAsync(context);
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Equal("media/a/b.png?width=20",
            ImageResizeUrlGenerator.Default.GetImageUrl(new ImageUrlOptions { ImageUrl = "media/a/b.png", Width = 20 }));
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("   ", true)]
    [InlineData("0123456789012345678901234567890", false)]
    [InlineData("  0123456789012345678901234567890  ", false)]
    [InlineData("01234567890123456789012345678901", true)]
    public void ZP081_a_secret_shorter_than_32_characters_stops_the_start_without_being_written_out(string secret,
        bool passes)
    {
        var failure = ZauberSettingsValidator.HmacSecretKeyFailure(secret);

        Assert.Equal(passes, failure == null);
        if (failure != null)
        {
            Assert.StartsWith("Zauber:ImageResize:HmacSecretKey has 31 characters", failure, StringComparison.Ordinal);
            Assert.DoesNotContain(secret.Trim(), failure, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void ZP081_a_short_secret_in_the_configuration_is_refused_when_the_settings_are_read()
    {
        using var app = TestSite.BuildApp("", "", TestSite.CreateContentRoot(), validateContainer: false,
            new Dictionary<string, string?> { ["Zauber:ImageResize:HmacSecretKey"] = "short" });

        var error = Assert.Throws<OptionsValidationException>(() =>
            app.Services.GetRequiredService<IOptions<ZauberSettings>>().Value);
        Assert.Contains(error.Failures, f => f.StartsWith("Zauber:ImageResize:HmacSecretKey has 5 characters", StringComparison.Ordinal));
    }

    private async Task<(int Status, bool PassedOn)> RequestAsync(string url, string? pathBase = null,
        string method = "GET")
    {
        var passedOn = false;
        var middleware = ActivatorUtilities.CreateInstance<ImageSignatureMiddleware>(_site.Services, (RequestDelegate)(_ =>
        {
            passedOn = true;
            return Task.CompletedTask;
        }));

        var context = Context(url);
        context.Request.Method = method;
        if (pathBase != null)
        {
            context.Request.PathBase = pathBase;
        }

        await middleware.InvokeAsync(context);
        return (context.Response.StatusCode, passedOn);
    }

    private DefaultHttpContext Context(string url, IServiceProvider? services = null)
    {
        var query = url.IndexOf('?', StringComparison.Ordinal);
        var path = query < 0 ? url : url[..query];
        var context = new DefaultHttpContext { RequestServices = services ?? _site.Services };
        context.Request.Method = HttpMethods.Get;
        context.Request.Path = "/" + path.TrimStart('/');
        context.Request.QueryString = new QueryString(query < 0 ? null : url[query..]);
        context.Response.Body = new MemoryStream();
        return context;
    }

    private async Task<string> AddImageAsync(string fileName)
    {
        var url = $"media/{Guid.NewGuid()}/{fileName}";
        var path = Path.Combine(_site.App.Environment.WebRootPath, url.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var bitmap = new SKBitmap(40, 20);
        bitmap.Erase(SKColors.CornflowerBlue);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        await File.WriteAllBytesAsync(path, data.ToArray(), Ct);
        return url;
    }
}
