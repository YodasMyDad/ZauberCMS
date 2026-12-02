using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using ZauberCMS.Components.Admin.SettingsSection;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Localization;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// Roadmap R7.1 (mock-ups <c>admin/p06-a</c>, <c>p22-a</c>): what Global settings works out for its rows. The warning
/// under the admin IP list names your own address while the list as edited leaves it out, by the admin's own check
/// (<c>AdminAccess.IsAllowedAddress</c>), and says nothing when the address is not known or the list is empty; the
/// upload size's unit shows the size in larger units.
/// </summary>
public class GlobalSettingsPageTests
{
    private static readonly ServiceProvider TextServices = AdminRenderer.CreateServices(_ => { });
    private static IStringLocalizer<ZauberText> Text => TextServices.GetRequiredService<IStringLocalizer<ZauberText>>();

    [Fact]
    public void Own_address_left_out_only_while_the_list_has_entries_and_misses_it()
    {
        // Left out: named
        Assert.Equal("81.2.69.142", GlobalSettings.OwnAddressLeftOutOf("81.2.69.142", ["81.2.69.143"]));
        // In the list (an entry with spaces round it counts, as the middleware reads it): no warning
        Assert.Null(GlobalSettings.OwnAddressLeftOutOf("81.2.69.142", ["203.0.113.7", " 81.2.69.142 "]));
        // An empty list, or one of blank entries, lets every address in: no warning
        Assert.Null(GlobalSettings.OwnAddressLeftOutOf("81.2.69.142", []));
        Assert.Null(GlobalSettings.OwnAddressLeftOutOf("81.2.69.142", ["", "  "]));
        // The address not known: nothing to warn about
        Assert.Null(GlobalSettings.OwnAddressLeftOutOf(null, ["81.2.69.143"]));
        Assert.Null(GlobalSettings.OwnAddressLeftOutOf("not an address", ["81.2.69.143"]));
        // An IPv4 address over IPv6 is the IPv4 address, in the list and in the warning
        Assert.Null(GlobalSettings.OwnAddressLeftOutOf("::ffff:81.2.69.142", ["81.2.69.142"]));
        Assert.Equal("81.2.69.142", GlobalSettings.OwnAddressLeftOutOf("::ffff:81.2.69.142", ["81.2.69.143"]));
        Assert.Equal("::1", GlobalSettings.OwnAddressLeftOutOf("::1", ["127.0.0.1"]));
    }

    [Fact]
    public void Upload_size_unit_shows_the_size_in_larger_units()
    {
        Assert.Equal("bytes · 20 MB", GlobalSettings.UploadSizeText(Text, 20971520));
        Assert.Equal("bytes · 5 MB", GlobalSettings.UploadSizeText(Text, 5242880));
        Assert.Equal("bytes · 1.5 KB", GlobalSettings.UploadSizeText(Text, 1536));
        Assert.Equal("bytes", GlobalSettings.UploadSizeText(Text, 512));
    }
}
