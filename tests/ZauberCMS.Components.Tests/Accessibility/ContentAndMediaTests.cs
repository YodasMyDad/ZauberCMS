using System.Text.RegularExpressions;
using Blazored.Modal.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Radzen;
using ZauberCMS.Components.Admin.ContentSection;
using ZauberCMS.Components.Admin.Dashboards;
using ZauberCMS.Components.Admin.MediaSection.Buttons;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Accessibility;

/// <summary>
/// The Content and Media sections and the dashboards say what their controls are and do (Roadmap D150–D153), and a
/// list view row asks before its page goes to the recycle bin, as the tree does (ZA-262).
/// </summary>
public class ContentAndMediaTests
{
    // ZauberCMS's English text, as the components' L gives it (Roadmap D90)
    private static readonly ServiceProvider TextServices = CreateTextServices();
    private static IStringLocalizer<ZauberText> Text => TextServices.GetRequiredService<IStringLocalizer<ZauberText>>();

    [Fact]
    public void ZA262_the_list_view_asks_before_a_page_goes_to_the_recycle_bin()
    {
        // The tree's question (RV-115, s12-b): one text whether or not the page has pages below it, the verb not red
        var question = ContentListView.RecycleBinQuestion(Text, "Home");

        Assert.Equal("Move 'Home' to the recycle bin?", question.Title);
        Assert.Equal("You can restore it from the recycle bin.", question.Text);
        Assert.Equal("Move to recycle bin", question.ConfirmText);
        Assert.False(question.Danger);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(null, false)]
    [InlineData(true, true)]
    public async Task ZA262_a_list_view_row_moves_its_page_to_the_recycle_bin_only_when_the_editor_says_yes(bool? answer,
        bool moved)
    {
        var page = new Content { Id = Guid.NewGuid(), Name = "Home" };
        var deletes = new List<ZauberCMS.Core.Content.Parameters.DeleteContentParameters>();
        var content = Fake<IContentService>.Create((method, args) => method.Name switch
        {
            nameof(IContentService.DeleteContentAsync) => Record(deletes, args![0]!),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        });
        string? asked = null;

        var result = await ContentListView.MoveToRecycleBinAsync(content, Text, page, question =>
        {
            asked = question.Title;
            return Task.FromResult(answer == true);
        });

        Assert.Equal("Move 'Home' to the recycle bin?", asked);
        Assert.Equal(moved, result != null);
        if (moved)
        {
            var delete = Assert.Single(deletes);
            Assert.Equal(page.Id, delete.ContentId);
            Assert.True(delete.MoveToRecycleBin);
        }
        else
        {
            Assert.Empty(deletes);
        }
    }

    private static Task<HandlerResult<Content>> Record(List<ZauberCMS.Core.Content.Parameters.DeleteContentParameters> deletes,
        object parameters)
    {
        deletes.Add((ZauberCMS.Core.Content.Parameters.DeleteContentParameters)parameters);
        return Task.FromResult(new HandlerResult<Content> { Success = true });
    }

    [Fact]
    public async Task ZA262_a_list_view_row_says_it_moves_its_page_to_the_recycle_bin()
    {
        var page = new Content
        {
            Name = "Home",
            LastUpdatedBy = new User { Name = "Editor", Email = "editor@example.com" }
        };

        var html = await AdminRenderer.RenderAsync<ContentListView>(services =>
        {
            services.AddRadzenComponents();
            // The page's Actions menu in its header (Roadmap D220)
            AdminRenderer.AddActionsMenuServices(services);
            services.AddSingleton(Fake<IModalService>.Create((method, _) =>
                throw new InvalidOperationException($"{method.Name} was not expected")));
            services.AddSingleton(Fake<IContentService>.Create((method, _) => method.Name switch
            {
                nameof(IContentService.GetDataGridContentAsync) =>
                    Task.FromResult(new DataGridResult<Content> { Items = [page], Count = 1 }),
                // The types a page can be created as under it (its "Create <type>", R3.16)
                nameof(IContentService.QueryContentTypesAsync) => Task.FromResult(new PaginatedList<ContentType>()),
                nameof(IContentService.GetContentAsync) => Task.FromResult<Content?>(null),
                // Nothing is moved while the page renders: only once the editor answers the question
                _ => throw new InvalidOperationException($"{method.Name} was not expected")
            }));
        }, new Dictionary<string, object?>
        {
            [nameof(ContentListView.ContentId)] = Guid.NewGuid(),
            [nameof(ContentListView.Content)] = new Content { Name = "Products" }
        });

        // Move to recycle bin is in the row's "…" (RV-46, s09-a), named for its row as Umbraco's entity actions column is
        Assert.Contains("aria-label=\"Actions for Home\"", html);
        Assert.Contains("aria-haspopup=\"menu\"", html);
        Assert.DoesNotContain(">Delete<", html);
        // Updated by: the person's initials, then their name (s09-a)
        Assert.Contains(">E</span>", html);
        Assert.Contains("Editor", html);
    }

    [Fact]
    public async Task Both_parts_of_the_create_media_split_button_have_a_name()
    {
        // In a folder, where the split part offers "Create File" (at the root it is a plain button, ZA-319)
        var folder = new Media { Id = Guid.NewGuid(), Name = "Pictures", MediaType = MediaType.Folder };
        var html = await AdminRenderer.RenderAsync<CreateMediaButtons>(services =>
        {
            services.AddRadzenComponents();
            services.AddSingleton(Fake<IMediaService>.Create((method, _) => method.Name switch
            {
                nameof(IMediaService.GetMediaAsync) => Task.FromResult<Media?>(folder),
                _ => throw new InvalidOperationException($"{method.Name} was not expected")
            }));
        }, new Dictionary<string, object?> { [nameof(CreateMediaButtons.ParentId)] = (Guid?)folder.Id });

        Assert.Contains("aria-label=\"Create folder\"", html);
        Assert.Contains("aria-label=\"More create options\"", html);
        // Radzen's own names, which say nothing about the button
        Assert.DoesNotContain("aria-label=\"Button\"", html);
        Assert.DoesNotContain("aria-label=\"Open\"", html);
    }

    [Fact]
    public async Task The_content_dashboards_unpublished_count_is_a_button_described_by_its_help()
    {
        var html = await AdminRenderer.RenderAsync<MainContentDashboard>(services =>
        {
            services.AddRadzenComponents();
            services.AddSingleton(Fake<IModalService>.Create((method, _) =>
                throw new InvalidOperationException($"{method.Name} was not expected")));
            services.AddSingleton(Fake<IMembershipService>.Create((method, _) => method.Name switch
            {
                nameof(IMembershipService.GetCurrentUserAsync) => Task.FromResult<User?>(null),
                _ => throw new InvalidOperationException($"{method.Name} was not expected")
            }));
            services.AddSingleton(Fake<IContentService>.Create((method, args) => method.Name switch
            {
                nameof(IContentService.GetDataGridContentAsync) when args?[0] is DataGridContentParameters { OnlyUnpublished: true, Take: 0 } =>
                    Task.FromResult(new DataGridResult<Content> { Count = 1, Items = [] }),
                nameof(IContentService.GetDataGridContentAsync) => Task.FromResult(new DataGridResult<Content>()),
                nameof(IContentService.QueryContentTypesAsync) =>
                    Task.FromResult(new PaginatedList<ContentType>()),
                _ => throw new InvalidOperationException($"{method.Name} was not expected")
            }));
        });

        // R8.2 (s08-a): outlined "Show the list" button opening C13, described by the plural count sentence
        var help = Regex.Match(html, "<p class=\"zauber-help\" id=\"(?<id>unpublishedCount[0-9a-f]+)\"[^>]*>1 page has unpublished changes waiting to go live\\.</p>");
        Assert.True(help.Success, "The unpublished count sentence was not rendered");
        var id = help.Groups["id"].Value;
        Assert.Contains($"aria-describedby=\"{id}\"", html, StringComparison.Ordinal);
        Assert.Contains("aria-haspopup=\"dialog\"", html, StringComparison.Ordinal);
        Assert.Contains("Show the list", html, StringComparison.Ordinal);
    }

    private static ServiceProvider CreateTextServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        AdminRenderer.AddImportedServices(services);
        return services.BuildServiceProvider();
    }
}
