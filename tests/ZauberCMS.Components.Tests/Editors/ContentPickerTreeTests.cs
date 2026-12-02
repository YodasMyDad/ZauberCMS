using Bunit;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Components.Trees;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// R3.19 (mock-ups editors/e04-c, e04-d): in the content picker's panel the tree ticks a chosen page and greys out one
/// the property can't take, said as ", chosen" and ", can't be chosen". Only the top level had them: an opened level
/// was drawn with the section tree's template (ContentTree.OnExpandHandler), so the pages under Home were neither
/// ticked nor greyed out, and a page that couldn't be chosen looked as if it could.
/// </summary>
public class ContentPickerTreeTests
{
    private static readonly ContentType Project = new() { Name = "Project", Alias = "project", Icon = "home_work" };
    private static readonly ContentType Article = new() { Name = "Article", Alias = "article", Icon = "article" };

    [Fact]
    public void Pages_in_an_opened_level_are_ticked_when_chosen_and_greyed_out_when_they_cannot_be_chosen()
    {
        var home = new Content
        {
            Name = "Home", IsRootContent = true, Published = true, ContentType = Project, ContentTypeId = Project.Id
        };
        var chosen = new Content
        {
            Name = "Navarino Road", ParentId = home.Id, Published = true, ContentType = Project, ContentTypeId = Project.Id
        };
        var other = new Content
        {
            Name = "Stirling notes", ParentId = home.Id, Published = true, ContentType = Article, ContentTypeId = Article.Id
        };

        using var context = new AdminTestContext();
        AdminRenderer.AddActionsMenuServices(context.Services);
        // Home is open, as the panel opens on the page being edited
        var treeState = new TreeState();
        treeState.NodeExpanded(home.Id);
        context.Services.AddSingleton(treeState);
        context.Services.AddSingleton(Fake<IContentService>.Create((method, args) => method.Name switch
        {
            nameof(IContentService.GetContentTreeLevelAsync) => Task.FromResult(((ContentTreeLevelParameters)args![0]!).ParentId == null
                ? new TreeLevel<Content> { Items = [home], TotalItems = 1, IdsWithChildren = [home.Id] }
                : new TreeLevel<Content> { Items = [chosen, other], TotalItems = 2 }),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        var cut = context.Render<ContentTree>(p => p
            .Add(c => c.DisableContextMenu, true)
            .Add(c => c.Chosen, page => page.Id == chosen.Id)
            .Add(c => c.Selectable, page => page.ContentTypeId == Project.Id));

        cut.WaitForAssertion(() => Assert.Equal(3, cut.FindAll($"[{TreeExtensions.TreeItemAttribute}]").Count));
        var otherName = cut.Find($"[{TreeExtensions.TreeItemAttribute}='{other.Id:D}']");
        // Greyed out by the mark the tree's script turns into aria-disabled on its row (ContentTree.Selectable)
        Assert.Equal("true", otherName.GetAttribute(TreeExtensions.TreeItemOffAttribute));
        Assert.Equal(", can't be chosen", otherName.QuerySelector(".rz-sr-only")?.TextContent);

        var chosenName = cut.Find($"[{TreeExtensions.TreeItemAttribute}='{chosen.Id:D}']");
        Assert.False(chosenName.HasAttribute(TreeExtensions.TreeItemOffAttribute));
        var chosenRow = chosenName.Closest(".rz-treenode-content")!;
        Assert.Equal(", chosen", chosenRow.QuerySelector(".zauber-tree-chosen .rz-sr-only")?.TextContent);
        Assert.Null(otherName.Closest(".rz-treenode-content")!.QuerySelector(".zauber-tree-chosen"));
    }
}
