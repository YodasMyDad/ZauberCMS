using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Core.Media.Models;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// ZA-650: a content or media picker whose allowed types were ticked and then all unticked stored an empty list,
/// and the picker refused every pick; no types ticked means any type, as the setting's help says.
/// </summary>
public class PickerTypeFilterTests
{
    [Fact]
    public void ZA650_an_emptied_allowed_types_list_allows_any_type()
    {
        Assert.True(PickerTypeFilter.Allows(Array.Empty<Guid>(), Guid.NewGuid()));
        Assert.True(PickerTypeFilter.Allows(new List<MediaType>(), MediaType.Image));
    }

    [Fact]
    public void Allowed_types_never_set_allow_any_type() =>
        Assert.True(PickerTypeFilter.Allows<Guid>(null, Guid.NewGuid()));

    [Fact]
    public void Ticked_types_allow_only_those_types()
    {
        var allowed = Guid.NewGuid();
        var list = new[] { allowed };

        Assert.True(PickerTypeFilter.Allows(list, allowed));
        Assert.False(PickerTypeFilter.Allows(list, Guid.NewGuid()));
        Assert.False(PickerTypeFilter.Allows(new[] { MediaType.Image }, MediaType.Document));
    }
}
