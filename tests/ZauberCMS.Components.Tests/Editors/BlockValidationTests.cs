using System.Text.Json;
using Bunit;
using Microsoft.AspNetCore.Components;
using ZauberCMS.Components.Admin;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Models;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// The marks of blocks with problems (UI redesign R4.6, R4.18; guide §8.7; mock-ups blocklist/bl-00b, bl-07, bl-27,
/// bl-28): a block's own problems on its row ("N problems"), "Contains problems" on every block they sit in, "N problems
/// in these blocks" under the list, and the first row in error marked for the focus. The marks live in the edit scope, so
/// a cancelled level takes its children's problems with it and a fixed block takes them off its ancestors; a block the
/// page no longer reaches never refuses its save.
/// </summary>
public class BlockValidationTests
{
    private const string Problem = "Title is required";

    private static Content Faq(string question) =>
        BlockListKeyboardTests.Block(BlockListKeyboardTests.FaqTypeId, "Block", question);

    private static IRenderedComponent<CascadingValue<ContentEditScope>> RenderList(AdminTestContext context,
        ContentEditScope scope, Content[] blocks) =>
        context.Render<CascadingValue<ContentEditScope>>(p => p
            .Add(x => x.Value, scope)
            .AddChildContent<DynamicContentProperty>(row => row
                .Add(x => x.ComponentType, typeof(BlockListEditorProperty))
                .Add(x => x.PropertyName, "Page sections")
                .Add(x => x.PropertyAlias, "sections")
                .Add(x => x.Value, JsonSerializer.Serialize(blocks.Select(b => b.Id)))
                .Add(x => x.Settings, "{}")));

    private static string? Badge(AngleSharp.Dom.IElement row) =>
        row.QuerySelector(".block-list-item-error span")?.TextContent.Trim();

    [Fact]
    public void Ancestor_shows_contains_problems()
    {
        using var context = new AdminTestContext();
        var visit = Faq("Before you visit?");
        var services = Faq("Our services?");
        var parking = Faq("Parking?");
        Content[] blocks = [visit, services, parking];
        BlockListKeyboardTests.AddListServices(context.Services, blocks);

        // A block two levels inside "Before you visit" has a problem; "Our services" has two of its own and one inside
        var root = ContentEditScope.CreateRoot();
        root.SetProblems(Guid.NewGuid(), [new BlockProblem(Guid.NewGuid(), Problem)], [visit.Id, Guid.NewGuid()]);
        root.SetProblems(services.Id, [new BlockProblem(Guid.NewGuid(), Problem), new BlockProblem(Guid.Empty, "Too long")],
            []);
        root.SetProblems(Guid.NewGuid(), [new BlockProblem(Guid.NewGuid(), Problem, Checked: true)], [services.Id]);

        var list = RenderList(context, root, blocks);
        list.WaitForAssertion(() => Assert.Equal(3, list.FindAll(".block-list-item").Count));
        var rows = list.FindAll(".block-list-item");

        // The ancestor: a danger edge and "Contains problems", described to its Edit, which is marked for the focus
        Assert.Contains("is-error", rows[0].ClassList);
        Assert.Equal("Contains problems", Badge(rows[0]));
        var edit = rows[0].QuerySelector("button[aria-label='Edit Q: Before you visit?']")!;
        Assert.Equal("true", edit.GetAttribute("data-zauber-problem"));
        Assert.Contains(rows[0].QuerySelector(".block-list-item-error")!.Id!, edit.GetAttribute("aria-describedby")!);

        // Its own problems win over those inside it: one badge, its count
        Assert.Equal("2 problems", Badge(rows[1]));
        Assert.Single(rows[1].QuerySelectorAll(".block-list-item-error"));

        // A block with none is left as it is
        Assert.DoesNotContain("is-error", rows[2].ClassList);
        Assert.Null(Badge(rows[2]));
        Assert.Null(rows[2].QuerySelector("button[aria-label='Edit Q: Parking?']")!.GetAttribute("data-zauber-problem"));

        // The list counts every problem in its blocks, at any depth
        Assert.Equal("4 problems in these blocks", list.Find(".block-list-problems span").TextContent.Trim());
    }

    [Fact]
    public void Cancel_parent_drops_child_errors()
    {
        using var context = new AdminTestContext();
        var visit = Faq("Before you visit?");
        BlockListKeyboardTests.AddListServices(context.Services, [visit]);

        // Level 1 (the block) and level 2 (a block inside it), each panel's scope knowing its block
        var root = ContentEditScope.CreateRoot();
        var level1 = root.BeginChild();
        level1.BlockId = visit.Id;
        var inside = Guid.NewGuid();
        var level2 = level1.BeginChild();
        level2.BlockId = inside;

        // Level 2 left with its problem (Back): level 1 has it, sitting in the block
        level2.SetProblems(inside, [new BlockProblem(Guid.NewGuid(), Problem)]);
        level2.Commit();
        Assert.Equal([visit.Id], level1.AncestorsOf(inside));
        Assert.True(level1.ContainsProblems(visit.Id));

        // Level 1 cancelled: the problem goes with it, and the page's list marks nothing
        level1.Rollback();
        Assert.Empty(root.Problems);
        Assert.False(root.ContainsProblems(visit.Id));
        var list = RenderList(context, root, [visit]);
        list.WaitForAssertion(() => Assert.Single(list.FindAll(".block-list-item")));
        Assert.DoesNotContain("is-error", list.Find(".block-list-item").ClassList);
        Assert.Empty(list.FindAll(".block-list-problems"));

        // Kept instead, it is the page's to mark
        var again = root.BeginChild();
        again.BlockId = visit.Id;
        var child = again.BeginChild();
        child.BlockId = inside;
        child.SetProblems(inside, [new BlockProblem(Guid.NewGuid(), Problem)]);
        child.Commit();
        again.Commit();
        Assert.True(root.ContainsProblems(visit.Id));
    }

    [Fact]
    public void Fixed_block_clears_ancestor_marks()
    {
        using var context = new AdminTestContext();
        var visit = Faq("Before you visit?");
        BlockListKeyboardTests.AddListServices(context.Services, [visit]);
        var inside = Guid.NewGuid();
        var root = ContentEditScope.CreateRoot();

        // The page's save found a problem two levels in (R4.18): kept in the page's scope with where it sits
        root.SetProblems(inside, [new BlockProblem(Guid.NewGuid(), Problem, Checked: true)], [visit.Id]);
        var list = RenderList(context, root, [visit]);
        list.WaitForAssertion(() => Assert.Equal("Contains problems", Badge(list.Find(".block-list-item"))));
        Assert.Equal("1 problem in these blocks", list.Find(".block-list-problems span").TextContent.Trim());

        // Opened by its path and fixed (Done): its panel's empty problems go down to the page with the commit
        var level1 = root.BeginChild();
        level1.BlockId = visit.Id;
        var level2 = level1.BeginChild();
        level2.BlockId = inside;
        level2.SetProblems(inside, []);
        level2.Commit();
        level1.Commit();
        Assert.False(root.ContainsProblems(visit.Id));

        var fixedList = RenderList(context, root, [visit]);
        fixedList.WaitForAssertion(() => Assert.Single(fixedList.FindAll(".block-list-item")));
        Assert.DoesNotContain("is-error", fixedList.Find(".block-list-item").ClassList);
        Assert.Null(Badge(fixedList.Find(".block-list-item")));
        Assert.Empty(fixedList.FindAll(".block-list-problems"));

        // The page's next save drops what the server's check found, and asks again; a panel's own problems stay
        root.SetProblems(inside, [new BlockProblem(Guid.NewGuid(), Problem, Checked: true)], [visit.Id]);
        root.SetProblems(visit.Id, [new BlockProblem(Guid.NewGuid(), Problem)], []);
        root.ClearChecked();
        Assert.Equal([visit.Id], root.Problems.Keys);
    }

    [Fact]
    public async Task Removed_invalid_block_does_not_block_save()
    {
        // A page whose list holds one block, with a block inside it; a second block was removed from the list
        var link = Faq("Getting here?");
        var visit = Faq("Before you visit?");
        visit.PropertyData.Add(new ContentPropertyValue
        {
            ContentId = visit.Id, ContentTypePropertyId = Guid.NewGuid(), Alias = "links",
            Value = JsonSerializer.Serialize(new[] { link.Id })
        });
        var removed = Faq("Removed?");
        var page = new Content { Name = "Visiting" };
        var sections = Guid.NewGuid();
        page.PropertyData.Add(new ContentPropertyValue
        {
            ContentId = page.Id, ContentTypePropertyId = sections, Alias = "sections",
            Value = JsonSerializer.Serialize(new[] { visit.Id })
        });

        var root = ContentEditScope.CreateRoot();
        root.SetDraft(visit);
        root.SetDraft(link);
        root.SetProblems(removed.Id, [new BlockProblem(Guid.NewGuid(), Problem)], []);
        Task<IReadOnlyDictionary<Guid, Content>> Load(IReadOnlyCollection<Guid> ids) =>
            Task.FromResult<IReadOnlyDictionary<Guid, Content>>(ids.Select(root.GetDraft).OfType<Content>()
                .ToDictionary(c => c.Id));

        // Only the removed block has problems: nothing the page reaches, so the save is not refused
        Assert.Empty(await BlockPaths.ReachedAsync(page, root.Problems, Load));

        // A block it still reaches, two levels down, does refuse it, with the way to it
        root.SetProblems(link.Id, [new BlockProblem(Guid.NewGuid(), Problem)], [visit.Id]);
        var reached = Assert.Single(await BlockPaths.ReachedAsync(page, root.Problems, Load));
        Assert.Equal(link.Id, reached.RowId);
        Assert.Equal([visit.Id, link.Id], reached.Steps.Select(s => s.BlockId));
        Assert.Equal(sections, reached.Steps[0].PropertyId);
    }

    [Fact]
    public void ZA1364_Scope_preserves_distinct_content_and_settings_problems_for_shared_property()
    {
        var blockId = Guid.NewGuid();
        var sharedPropId = Guid.NewGuid();
        var root = ContentEditScope.CreateRoot();
        var child = root.BeginChild();
        child.BlockId = blockId;

        child.SetProblems(blockId, [
            new BlockProblem(sharedPropId, "Shared is required", InSettings: false),
            new BlockProblem(sharedPropId, "Shared is required", InSettings: true)
        ]);
        child.Commit();

        var problems = root.ProblemsOf(blockId);
        Assert.Equal(2, problems.Count);
        Assert.Single(problems, p => p.PropertyId == sharedPropId && !p.InSettings);
        Assert.Single(problems, p => p.PropertyId == sharedPropId && p.InSettings);
    }
}
