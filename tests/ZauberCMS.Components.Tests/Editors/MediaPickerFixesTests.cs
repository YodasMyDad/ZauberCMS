using Bunit;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Components.Trees;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Media.Services;
using ZauberCMS.Core.Shared.Models;
using MediaItem = ZauberCMS.Core.Media.Models.Media;
using MediaType = ZauberCMS.Core.Media.Models.MediaType;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// The media picker's fixes from the P6 review (lane p6f): Show more is not run while a folder or a search loads
/// (ZA-1263), and the last Show more hands the focus to the first card it added (ZA-1262). The keyboard's focus after
/// a folder is opened is checked in the browser (<c>MediaAccessibilityTests</c>).
/// </summary>
public class MediaPickerFixesTests
{
    private const string Script = "./_content/ZauberCMS.Components/Trees/MediaTreeWithUpload.razor.js";

    // A top level of 150 items shown a hundred at a time, and a folder whose first page is held until the test lets it go
    private sealed class Library
    {
        public readonly MediaItem FolderB = new() { Name = "B", MediaType = MediaType.Folder };
        public readonly MediaItem InB = new() { Name = "in-b.png", MediaType = MediaType.Image, Url = "/media/b/in-b.png" };
        public readonly List<MediaItem> Top = [];
        public readonly TaskCompletionSource HoldB = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public readonly List<int> TopPagesAsked = [];

        public Library()
        {
            InB.ParentId = FolderB.Id;
            Top.Add(FolderB);
            for (var i = 1; i < 150; i++)
            {
                Top.Add(new MediaItem { Name = $"top-{i:000}.png", MediaType = MediaType.Image, Url = $"/media/t/{i}.png" });
            }
        }

        public async Task<PaginatedList<MediaItem>> QueryAsync(QueryMediaParameters parameters)
        {
            if (parameters.WhereClause?.Compile()(InB) == true)
            {
                await HoldB.Task;
                return new PaginatedList<MediaItem> { Items = [InB], TotalItems = 1, PageIndex = 1, TotalPages = 1 };
            }

            TopPagesAsked.Add(parameters.PageIndex);
            var page = Top.Skip((parameters.PageIndex - 1) * parameters.AmountPerPage).Take(parameters.AmountPerPage).ToList();
            return new PaginatedList<MediaItem> { Items = page, TotalItems = Top.Count, PageIndex = parameters.PageIndex, TotalPages = 2 };
        }
    }

    private static (AdminTestContext Context, Library Library) Context()
    {
        var library = new Library();
        var context = new AdminTestContext();
        AdminRenderer.AddActionsMenuServices(context.Services);
        context.Services.AddSingleton<IImageUrlGenerator, ImageResizeUrlGenerator>();
        context.Services.AddSingleton(Fake<IMediaService>.Create((method, args) => method.Name switch
        {
            nameof(IMediaService.QueryMediaAsync) => library.QueryAsync((QueryMediaParameters)args![0]!),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        return (context, library);
    }

    // ZA-1263: Show more pressed while another folder's first page loads (the old cards and their Show more still drawn
    // for the region's first 300 ms) asked for the old list's next page, which dropped the folder's own first page and
    // added the old folder's files under the new folder's path
    [Fact]
    public async Task ZA1263_show_more_waits_while_a_folder_loads()
    {
        var (context, library) = Context();
        using var _ = context;
        context.JSInterop.SetupModule(Script);
        var cut = context.Render<MediaTreeWithUpload>(p => p.Add(c => c.MaxAllowed, 6));
        cut.WaitForAssertion(() => Assert.Equal(100, cut.FindAll(".zauber-media-grid [data-zauber-media-item]").Count));

        // Folder B opens; its page is held, so the top level's cards and Show more are still there
        await cut.InvokeAsync(() => cut.Find($"[data-zauber-media-item='{library.FolderB.Id:D}']").Click());
        await cut.InvokeAsync(() => cut.Find(".zauber-media-more button").Click());
        Assert.Equal([1], library.TopPagesAsked);

        library.HoldB.SetResult();
        cut.WaitForAssertion(() => Assert.Equal([library.InB.Id.ToString("D")],
            cut.FindAll(".zauber-media-grid [data-zauber-media-item]").Select(card => card.GetAttribute("data-zauber-media-item"))));
        Assert.Equal("B", cut.Find(".zauber-media-path [aria-current]").TextContent.Trim());
    }

    // ZA-1262: the last Show more takes its own button away; the focus goes to the first card it added, as the folder
    // view's does
    [Fact]
    public async Task ZA1262_show_more_hands_the_focus_to_the_first_card_it_added()
    {
        var (context, library) = Context();
        using var _ = context;
        var focus = context.JSInterop.SetupModule(Script);
        var cut = context.Render<MediaTreeWithUpload>(p => p.Add(c => c.MaxAllowed, 6));
        cut.WaitForAssertion(() => Assert.Equal(100, cut.FindAll(".zauber-media-grid [data-zauber-media-item]").Count));

        await cut.InvokeAsync(() => cut.Find(".zauber-media-more button").Click());

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(".zauber-media-more")));
        var first = library.Top[100];
        cut.WaitForAssertion(() => focus.VerifyInvoke("focusFirst"));
        var call = focus.VerifyInvoke("focusFirst");
        var selectors = Assert.IsType<string[]>(call.Arguments[0]);
        Assert.Contains($"[data-zauber-media-item=\"{first.Id:D}\"]", selectors[0], StringComparison.Ordinal);
    }
}
