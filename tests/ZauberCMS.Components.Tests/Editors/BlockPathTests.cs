using System.Text.Json;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// The way down to a block (UI redesign R4.12, R4.14; mock-ups blocklist/bl-27, bl-29): the steps from the page through
/// its block lists to the block, read from the edit's scopes before the database, and the summary's name for a block's
/// field, "Page sections › Before you visit › Getting here › Link". A block no list reaches any more has no way.
/// </summary>
public class BlockPathTests
{
    private static readonly Guid PageType = Guid.NewGuid();
    private static readonly Guid FaqType = Guid.NewGuid();
    private static readonly Guid LinkType = Guid.NewGuid();
    private static readonly Guid Sections = Guid.NewGuid();
    private static readonly Guid Questions = Guid.NewGuid();
    private static readonly Guid Links = Guid.NewGuid();
    private static readonly Guid Title = Guid.NewGuid();
    private static readonly Guid Url = Guid.NewGuid();

    private static Content Item(Guid type, string name, params (Guid Property, string Value)[] values)
    {
        var item = new Content { Name = name, ContentTypeId = type, IsNestedContent = type != PageType };
        foreach (var (property, value) in values)
        {
            item.PropertyData.Add(new ContentPropertyValue { ContentId = item.Id, ContentTypePropertyId = property, Value = value });
        }

        return item;
    }

    private static string Ids(params Content[] blocks) => JsonSerializer.Serialize(blocks.Select(b => b.Id));

    // What each type calls its properties (an element type's, with its compositions')
    private static Task<IReadOnlyList<PropertyType>> TypeOf(Guid type) => Task.FromResult<IReadOnlyList<PropertyType>>(
        type == PageType ? [new PropertyType { Id = Sections, Name = "Page sections" }]
        : type == FaqType ? [new PropertyType { Id = Title, Name = "Title" }, new PropertyType { Id = Questions, Name = "Questions" }]
        : [new PropertyType { Id = Url, Name = "Link" }, new PropertyType { Id = Links, Name = "Related links" }]);

    [Fact]
    public async Task Path_labels_from_scope_chain()
    {
        // The page › Before you visit (FAQ) › its Questions › Is the studio step-free? › its Related links › Getting here
        var gettingHere = Item(LinkType, "Getting here", (Url, ""));
        var accessibility = Item(LinkType, "Accessibility statement", (Url, "/access"));
        var stepFree = Item(LinkType, "", (Links, Ids(accessibility, gettingHere)));
        var visit = Item(FaqType, "Before you visit", (Title, "Before you visit"), (Questions, Ids(stepFree)));
        var other = Item(FaqType, "Opening hours", (Title, "Opening hours"));
        var page = Item(PageType, "Visiting the studio", (Sections, Ids(other, visit)));

        // The edits sit in the scopes of the panels left open: the page's, level 1's and level 2's
        var root = ContentEditScope.CreateRoot();
        root.SetDraft(visit);
        var level1 = root.BeginChild();
        level1.SetDraft(stepFree);
        var level2 = level1.BeginChild();
        level2.SetDraft(gettingHere);
        level2.SetDraft(accessibility);
        var reads = 0;
        Task<IReadOnlyDictionary<Guid, Content>> Load(IReadOnlyCollection<Guid> ids)
        {
            reads++;
            return Task.FromResult<IReadOnlyDictionary<Guid, Content>>(ids
                .Select(id => level2.GetDraft(id) ?? (id == other.Id ? other : null))
                .OfType<Content>().ToDictionary(b => b.Id));
        }

        var steps = await BlockPaths.FindAsync(page, gettingHere.Id, Load);
        Assert.NotNull(steps);
        Assert.Equal(
        [
            new BlockPaths.Step(Sections, visit.Id), new BlockPaths.Step(Questions, stepFree.Id),
            new BlockPaths.Step(Links, gettingHere.Id)
        ], steps);
        // A level read at a time
        Assert.Equal(2, reads);

        // The labels: the page's list's name, then each block's label at its place (a block with no name its place in
        // words), then the field's name; the lists inside the blocks are not named (bl-27)
        var label = await BlockPaths.LabelAsync(page, steps, Url, Load, TypeOf,
            (block, index) => Task.FromResult(block.Name is { Length: > 0 } name ? name : $"Block {index + 1}"),
            (before, after) => $"{before} › {after}");
        Assert.Equal("Page sections › Before you visit › Block 1 › Getting here › Link", label);

        // No field (a problem of the block as a whole): the path ends at the block
        Assert.Equal("Page sections › Opening hours", await BlockPaths.LabelAsync(page, [new BlockPaths.Step(Sections, other.Id)],
            null, Load, TypeOf, (block, _) => Task.FromResult(block.Name!), (before, after) => $"{before} › {after}"));

        // Removed from its list: no way to it, so its problems no longer count
        stepFree.PropertyData.Single().Value = Ids(accessibility);
        Assert.Null(await BlockPaths.FindAsync(page, gettingHere.Id, Load));
    }

    [Fact]
    public async Task A_settings_field_is_named_after_settings()
    {
        // A block whose list gives it a settings row (R4.10d): its settings field's problem sits under the block
        var settingsType = Guid.NewGuid();
        var anchor = Guid.NewGuid();
        var settings = Item(settingsType, "Settings", (anchor, ""));
        var studio = Item(FaqType, "The studio", (Title, "The studio"));
        var page = Item(PageType, "Visiting the studio",
            (Sections, JsonSerializer.Serialize(new[] { new { contentId = studio.Id, settingsId = settings.Id } })));
        Task<IReadOnlyDictionary<Guid, Content>> Load(IReadOnlyCollection<Guid> ids) =>
            Task.FromResult<IReadOnlyDictionary<Guid, Content>>(new[] { studio, settings }.Where(b => ids.Contains(b.Id))
                .ToDictionary(b => b.Id));
        Task<IReadOnlyList<PropertyType>> Types(Guid type) => type == settingsType
            ? Task.FromResult<IReadOnlyList<PropertyType>>([new PropertyType { Id = anchor, Name = "Anchor" }])
            : TypeOf(type);

        var steps = await BlockPaths.FindAsync(page, studio.Id, Load);
        Assert.NotNull(steps);
        var label = await BlockPaths.LabelAsync(page, steps, anchor, Load, Types,
            (block, _) => Task.FromResult(block.Name!), (before, after) => $"{before} › {after}", "Settings");
        Assert.Equal("Page sections › The studio › Settings › Anchor", label);

        // The block's own field is named as before
        Assert.Equal("Page sections › The studio › Title", await BlockPaths.LabelAsync(page, steps, Title, Load, Types,
            (block, _) => Task.FromResult(block.Name!), (before, after) => $"{before} › {after}", "Settings"));
    }

    [Fact]
    public async Task ZA1364_Shared_composition_between_block_and_settings_produces_distinct_labels()
    {
        // Both the block's element type and its settings element type share a composition property (same PropertyType.Id)
        var settingsType = Guid.NewGuid();
        var sharedProp = Guid.NewGuid();
        var settings = Item(settingsType, "Settings", (sharedProp, ""));
        var studio = Item(FaqType, "The studio", (Title, "The studio"), (sharedProp, ""));
        var page = Item(PageType, "Visiting the studio",
            (Sections, JsonSerializer.Serialize(new[] { new { contentId = studio.Id, settingsId = settings.Id } })));
        Task<IReadOnlyDictionary<Guid, Content>> Load(IReadOnlyCollection<Guid> ids) =>
            Task.FromResult<IReadOnlyDictionary<Guid, Content>>(new[] { studio, settings }.Where(b => ids.Contains(b.Id))
                .ToDictionary(b => b.Id));
        Task<IReadOnlyList<PropertyType>> Types(Guid type) =>
            type == PageType ? TypeOf(type)
            : type == settingsType ? Task.FromResult<IReadOnlyList<PropertyType>>([new PropertyType { Id = sharedProp, Name = "Shared" }])
            : Task.FromResult<IReadOnlyList<PropertyType>>([new PropertyType { Id = Title, Name = "Title" }, new PropertyType { Id = sharedProp, Name = "Shared" }]);

        var steps = await BlockPaths.FindAsync(page, studio.Id, Load);
        Assert.NotNull(steps);

        var contentLabel = await BlockPaths.LabelAsync(page, steps, sharedProp, Load, Types,
            (block, _) => Task.FromResult(block.Name!), (before, after) => $"{before} › {after}", "Settings", inSettings: false);
        var settingsLabel = await BlockPaths.LabelAsync(page, steps, sharedProp, Load, Types,
            (block, _) => Task.FromResult(block.Name!), (before, after) => $"{before} › {after}", "Settings", inSettings: true);

        Assert.Equal("Page sections › The studio › Shared", contentLabel);
        Assert.Equal("Page sections › The studio › Settings › Shared", settingsLabel);
    }
}
