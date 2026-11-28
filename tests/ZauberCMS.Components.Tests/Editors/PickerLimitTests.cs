using ZauberCMS.Components.Editors.Models;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// ZP-026: a content or media picker of one item replaces it when another is picked; one of more items disables
/// its add button once full (Umbraco's pickers), instead of opening the picker and refusing the choice.
/// </summary>
public class PickerLimitTests
{
    [Theory]
    [InlineData(1, true)]
    [InlineData(2, false)]
    [InlineData(null, false)]
    public void ZP026_only_a_picker_of_one_item_replaces(int? maxAllowed, bool replaces)
    {
        Assert.Equal(replaces, PickerLimit.Replaces(maxAllowed));
    }

    [Theory]
    [InlineData(1, 1, false)] // replaces instead
    [InlineData(3, 2, false)]
    [InlineData(3, 3, true)]
    [InlineData(null, 50, false)]
    [InlineData(0, 50, false)] // 0 is no limit, as in Umbraco
    [InlineData(-1, 0, false)]
    public void ZP026_a_picker_of_more_items_is_full_at_its_maximum(int? maxAllowed, int count, bool full)
    {
        Assert.Equal(full, PickerLimit.IsFull(maxAllowed, count));
    }

    [Fact]
    public void ZP026_a_single_picker_takes_another_item_and_a_full_one_does_not()
    {
        Assert.True(PickerLimit.CanAdd(1, 1));
        Assert.False(PickerLimit.CanAdd(2, 2));
        Assert.True(PickerLimit.CanAdd(2, 1));
    }
}
