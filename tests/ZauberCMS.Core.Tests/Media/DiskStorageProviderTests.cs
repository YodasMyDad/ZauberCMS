using System.Text;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Providers;
using ZauberCMS.Core.Tests.Infrastructure;

namespace ZauberCMS.Core.Tests.Media;

/// <summary>
/// The disk provider's refusals (UI redesign R6.2, mock-up screens-05-12/s07-d; Docs/ui-ux/ROADMAP.md): the upload
/// lists each refused file as "name – reason", from <c>CanUseFile</c>'s reasons ("This type of file isn't allowed.",
/// "Larger than the 20 MB limit."); <c>SaveFile</c>, which every other caller reaches through the media service (the
/// item page, a plugin, a starter kit's import), names the file in its refusal, which said only "File not allowed".
/// </summary>
public class DiskStorageProviderTests
{
    [Fact]
    public async Task Refusal_names_the_file()
    {
        await using var site = await TestSite.CreateAsync();
        using var scope = site.CreateScope();
        var provider = ActivatorUtilities.CreateInstance<DiskStorageProvider>(scope.ServiceProvider);

        var result = await provider.SaveFile(new FakeBrowserFile("scan-0031.heic", [0x00, 0x01, 0x02]));

        Assert.False(result.Success);
        Assert.Equal("scan-0031.heic – This type of file isn't allowed.", Assert.Single(result.Messages).Message);
    }

    [Fact]
    public async Task A_reason_says_the_size_limit_and_names_no_file()
    {
        await using var site = await TestSite.CreateAsync();
        using var scope = site.CreateScope();
        var data = scope.ServiceProvider.GetRequiredService<IDataService>();
        var settings = await data.GetGlobalSettings();
        var limit = settings.MaxUploadFileSizeInBytes;
        var provider = ActivatorUtilities.CreateInstance<DiskStorageProvider>(scope.ServiceProvider);

        var tooLarge = await provider.CanUseFile(new FakeBrowserFile("site-survey.png", [0x89, 0x50, 0x4E, 0x47], limit + 1));
        var notAllowed = await provider.CanUseFile(new FakeBrowserFile("page.html", Encoding.UTF8.GetBytes("<html></html>")));

        var megabytes = (limit / (1024d * 1024d)).ToString("0.##", System.Globalization.CultureInfo.CurrentCulture);
        Assert.Equal($"Larger than the {megabytes} MB limit.", Assert.Single(tooLarge.Messages).Message);
        Assert.Equal("This type of file isn't allowed.", Assert.Single(notAllowed.Messages).Message);
        Assert.False(tooLarge.Success);
        Assert.False(notAllowed.Success);
    }

    private sealed class FakeBrowserFile(string name, byte[] content, long? size = null) : IBrowserFile
    {
        public string Name => name;
        public DateTimeOffset LastModified => DateTimeOffset.UtcNow;
        public long Size => size ?? content.Length;
        public string ContentType => "application/octet-stream";

        public Stream OpenReadStream(long maxAllowedSize = 512000, CancellationToken cancellationToken = default) =>
            new MemoryStream(content);
    }
}
