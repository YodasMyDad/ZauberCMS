using ZauberCMS.Components.Admin.ContentSection;
using ZauberCMS.Core.Content.Models;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// ZA-317: the content editor asks "Discard changes?" only when its working copy differs from what it loaded or
/// saved; <see cref="ContentChangeTracker"/> tells.
/// </summary>
public class ContentChangeTrackerTests
{
    private static readonly Guid TitleProperty = Guid.NewGuid();
    private static readonly Guid BodyProperty = Guid.NewGuid();

    private static Content Page() => new()
    {
        Name = "Home",
        ViewComponent = "MySite.Views.Home",
        Url = "home",
        PropertyData =
        [
            new ContentPropertyValue { ContentTypePropertyId = TitleProperty, Alias = "title", Value = "Welcome" },
            new ContentPropertyValue { ContentTypePropertyId = BodyProperty, Alias = "body", Value = string.Empty }
        ]
    };

    [Fact]
    public void ZA317_a_loaded_page_has_no_changes()
    {
        var page = Page();
        var tracker = new ContentChangeTracker();
        tracker.Remember(page);

        Assert.False(tracker.HasChanges(page));
    }

    [Fact]
    public void ZA317_nothing_remembered_is_no_change()
    {
        Assert.False(new ContentChangeTracker().HasChanges(Page()));
    }

    [Theory]
    [InlineData("name")]
    [InlineData("property")]
    [InlineData("url")]
    [InlineData("view")]
    [InlineData("hide")]
    [InlineData("redirect")]
    [InlineData("published")]
    public void ZA317_a_changed_value_is_a_change(string what)
    {
        var page = Page();
        var tracker = new ContentChangeTracker();
        tracker.Remember(page);

        switch (what)
        {
            case "name": page.Name = "Start"; break;
            case "property": page.PropertyData[0].Value = "Hello"; break;
            case "url": page.Url = "start"; break;
            case "view": page.ViewComponent = "MySite.Views.Start"; break;
            case "hide": page.HideFromNavigation = true; break;
            case "redirect": page.InternalRedirectId = Guid.NewGuid(); break;
            case "published": page.Published = true; break;
        }

        Assert.True(tracker.HasChanges(page));
    }

    [Fact]
    public void ZA317_a_value_set_back_is_no_change()
    {
        var page = Page();
        var tracker = new ContentChangeTracker();
        tracker.Remember(page);

        page.PropertyData[0].Value = "Hello";
        page.PropertyData[0].Value = "Welcome";
        page.PropertyData[1].Value = string.Empty;
        page.Url = "home";

        Assert.False(tracker.HasChanges(page));
    }

    [Fact]
    public void ZA317_saving_remembers_the_new_values()
    {
        var page = Page();
        var tracker = new ContentChangeTracker();
        tracker.Remember(page);
        page.Name = "Start";

        tracker.Remember(page);

        Assert.False(tracker.HasChanges(page));
    }

    [Fact]
    public void ZA317_a_property_added_empty_is_no_change_but_one_with_a_value_is()
    {
        var page = Page();
        var tracker = new ContentChangeTracker();
        tracker.Remember(page);

        page.PropertyData.Add(new ContentPropertyValue { ContentTypePropertyId = Guid.NewGuid(), Alias = "intro" });
        Assert.False(tracker.HasChanges(page));

        page.PropertyData[^1].Value = "An intro";
        Assert.True(tracker.HasChanges(page));
    }

    // ZA-372: a tree action (copy, move, sort…) or another person changed the page while it had unsaved edits: the
    // editor shows what is stored now with the edits kept on top, instead of reloading them away
    [Fact]
    public void ZA372_rebasing_keeps_the_edits_on_top_of_what_is_stored_now()
    {
        var loaded = Page();
        var tracker = new ContentChangeTracker();
        tracker.Remember(loaded);
        loaded.Name = "About us";                         // edited here
        loaded.PropertyData[0].Value = "Hello";           // edited here

        var stored = Page();                              // what is stored now: moved, and another field changed
        stored.ParentId = Guid.NewGuid();
        stored.DateUpdated = loaded.DateUpdated.AddMinutes(1);
        stored.PropertyData[1].Value = "Body written elsewhere";

        var changedElsewhere = tracker.Rebase(loaded, stored);

        Assert.True(changedElsewhere);
        Assert.Equal("About us", stored.Name);
        Assert.Equal("Hello", stored.PropertyData[0].Value);
        Assert.Equal("Body written elsewhere", stored.PropertyData[1].Value); // not edited here: what is stored stays
        Assert.NotNull(stored.ParentId);                                       // the move stays
        Assert.True(tracker.HasChanges(stored));                               // still unsaved
    }

    [Fact]
    public void ZA372_nothing_stored_changed_is_said_as_such()
    {
        var loaded = Page();
        var tracker = new ContentChangeTracker();
        tracker.Remember(loaded);
        loaded.Name = "About us";

        // A copy of the page (or a sort that did not move it) raises the change but stores nothing on it
        var stored = Page();
        stored.DateUpdated = loaded.DateUpdated;
        stored.DateCreated = loaded.DateCreated;

        Assert.False(tracker.Rebase(loaded, stored));
        Assert.Equal("About us", stored.Name);
        Assert.True(tracker.HasChanges(stored));
    }
}
