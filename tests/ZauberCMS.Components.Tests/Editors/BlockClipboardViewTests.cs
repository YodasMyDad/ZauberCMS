using Bunit;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Editors.Dialogs;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// The catalogue's Clipboard tab (UI redesign R4.9; mock-ups blocklist/bl-02x, bl-06; RV-467, RV-469): the tabs show only
/// with copies the list can take; each copy has its label, "{type} · from {page}", Paste and a remove ×; the last copy
/// removed takes the tabs with it.
/// </summary>
public class BlockClipboardViewTests
{
    private static readonly ContentType Quote = new()
    {
        Id = Guid.NewGuid(), Name = "Quote", Alias = "quote", IsElementType = true, Icon = "format_quote"
    };

    private static readonly ContentType Faq = new()
    {
        Id = Guid.NewGuid(), Name = "FAQ section", Alias = "faqSection", IsElementType = true, Icon = "quiz"
    };

    private static BlockClipboardEntry Copy(ContentType type, string label, string? source) => new()
    {
        BlockId = Guid.NewGuid(), ContentTypeId = type.Id, Label = label, SourceName = source,
        Blocks = [new BlockClipboardBlock { Id = Guid.NewGuid(), ContentTypeId = type.Id }]
    };

    [Fact]
    public void Lists_each_copy_with_paste_and_remove()
    {
        using var context = new AdminTestContext();
        var quote = Copy(Quote, "Retrofit isn't a compromise", "Retrofit first");
        var faq = Copy(Faq, "Before you visit", null);
        BlockClipboardEntry? pasted = null, removed = null;
        var view = context.Render<BlockClipboardView>(p => p
            .Add(x => x.Entries, [quote, faq])
            .Add(x => x.ContentTypes, new Dictionary<Guid, ContentType> { [Quote.Id] = Quote, [Faq.Id] = Faq })
            .Add(x => x.ListName, "Page sections")
            .Add(x => x.OnPaste, e => pasted = e)
            .Add(x => x.OnRemove, e => removed = e));

        // Each copy: its label, its type and the page it came from (no counts), Paste named by the copy, a ×
        var entries = view.FindAll(".zauber-clipboard-entry");
        Assert.Equal(2, entries.Count);
        Assert.Equal("Retrofit isn't a compromise", entries[0].QuerySelector(".zauber-clipboard-label")!.TextContent);
        Assert.Equal("Quote · from Retrofit first", entries[0].QuerySelector(".zauber-clipboard-meta")!.TextContent);
        Assert.Equal("FAQ section", entries[1].QuerySelector(".zauber-clipboard-meta")!.TextContent);
        Assert.Equal("Copied blocks", view.Find("ul.zauber-clipboard-list").GetAttribute("aria-label"));

        view.Find("button[aria-label='Paste Before you visit']").Click();
        Assert.Same(faq, pasted);
        view.Find("button[aria-label='Remove \\'Retrofit isn\\'t a compromise\\' from the clipboard']").Click();
        Assert.Same(quote, removed);

        // No copy is left out: no line says so; Clear clipboard and where the copies are kept
        Assert.Empty(view.FindAll(".zauber-clipboard-note"));
        Assert.Contains("Kept in this browser, for you only.", view.Find(".zauber-clipboard-foot").TextContent);
    }

    [Fact]
    public void Says_when_copies_are_left_out()
    {
        using var context = new AdminTestContext();
        var view = context.Render<BlockClipboardView>(p => p
            .Add(x => x.Entries, [Copy(Quote, "Quote", "Home")])
            .Add(x => x.ListName, "Page sections")
            .Add(x => x.LeftOut, true));

        Assert.Equal("Copied blocks of a type Page sections doesn’t allow aren’t listed.",
            view.Find(".zauber-clipboard-note").TextContent);
    }

    [Fact]
    public void Catalogue_has_the_clipboard_tab_only_with_copies()
    {
        using var context = new AdminTestContext();
        var removedIds = new List<Guid>();
        context.Services.AddSingleton(Fake<IBlockClipboardStore>.Create((method, args) => method.Name switch
        {
            nameof(IBlockClipboardStore.RemoveAsync) => RemoveRecorded(args, removedIds),
            _ => null
        }));

        // Without copies: the catalogue as R4.3 built it, no tabs
        using var plainContext = new AdminTestContext();
        var plain = Catalogue(plainContext, null, onClipboard: false);
        Assert.Empty(plain.FindAll(".zauber-catalogue-tabs"));
        Assert.Empty(plain.FindAll(".zauber-clipboard"));

        // With a copy that fits, opened from Paste: the Create new and Clipboard tabs, the Clipboard tab shown
        var copy = Copy(Quote, "Retrofit isn't a compromise", "Retrofit first");
        var catalogue = Catalogue(context, [copy], onClipboard: true);
        Assert.Equal(["Create new", "Clipboard"],
            catalogue.FindAll(".zauber-catalogue-tabs [role=tab]").Select(t => t.TextContent.Trim()));
        var panels = catalogue.FindAll(".zauber-catalogue-panel");
        Assert.True(panels[0].HasAttribute("hidden"));
        Assert.False(panels[1].HasAttribute("hidden"));

        // The last copy removed: it goes from the store, and the tabs with it, the cards shown again
        catalogue.Find("button[aria-label='Remove \\'Retrofit isn\\'t a compromise\\' from the clipboard']").Click();
        Assert.Equal([copy.Id], removedIds);
        Assert.Empty(catalogue.FindAll(".zauber-catalogue-tabs"));
        Assert.False(catalogue.Find(".zauber-catalogue-panel").HasAttribute("hidden"));
    }

    [Fact]
    public void Missing_content_type_does_not_show_leading_dot_in_meta()
    {
        using var context = new AdminTestContext();
        var orphanWithSource = Copy(Quote, "Orphan quote", "Visiting the studio");
        var orphanNoSource = Copy(Faq, "Orphan faq", null);
        var view = context.Render<BlockClipboardView>(p => p
            .Add(x => x.Entries, [orphanWithSource, orphanNoSource])
            .Add(x => x.ContentTypes, new Dictionary<Guid, ContentType>())
            .Add(x => x.ListName, "Page sections"));

        var metas = view.FindAll(".zauber-clipboard-meta").Select(m => m.TextContent).ToList();
        Assert.Equal(2, metas.Count);
        Assert.False(metas[0].TrimStart().StartsWith('·'), $"Meta must not start with a middle dot: '{metas[0]}'");
        Assert.Equal("from Visiting the studio", metas[0]);
        Assert.Equal(string.Empty, metas[1]);
    }

    [Fact]
    public void Removing_last_copy_and_identical_labels_announce_in_mounted_live_region()
    {
        using var context = new AdminTestContext();
        context.Services.AddSingleton(Fake<IBlockClipboardStore>.Create((method, _) => method.Name switch
        {
            nameof(IBlockClipboardStore.RemoveAsync) => Task.CompletedTask,
            _ => null
        }));

        var first = Copy(Quote, "Block one", "Page A");
        var second = Copy(Quote, "Block one", "Page B");
        var catalogue = Catalogue(context, [first, second], onClipboard: true);

        // Remove first copy with label "Block one"
        catalogue.FindAll("button[aria-label='Remove \\'Block one\\' from the clipboard']")[0].Click();
        var live = catalogue.Find("[role=status][aria-live=polite]");
        var firstAnnouncement = live.TextContent;
        Assert.Equal("Block one removed from the clipboard", firstAnnouncement.Trim());

        // Remove second (last) copy with the identical label: the Clipboard tab unmounts, yet the live region stays
        // mounted and changes text (trailing NBSP toggle) so screen readers announce it again
        catalogue.Find("button[aria-label='Remove \\'Block one\\' from the clipboard']").Click();
        Assert.Empty(catalogue.FindAll(".zauber-catalogue-tabs"));
        var liveAfterLast = catalogue.Find("[role=status][aria-live=polite]");
        Assert.Equal("Block one removed from the clipboard", liveAfterLast.TextContent.Trim());
        Assert.NotEqual(firstAnnouncement, liveAfterLast.TextContent);
    }

    private static Task RemoveRecorded(object?[]? args, List<Guid> removed)
    {
        removed.AddRange((IReadOnlyCollection<Guid>)args![0]!);
        return Task.CompletedTask;
    }

    private static IRenderedComponent<ListContentTypes> Catalogue(AdminTestContext context,
        IReadOnlyList<BlockClipboardEntry>? copies, bool onClipboard)
    {
        context.Services.AddSingleton(Fake<IContentService>.Create((method, args) => method.Name switch
        {
            nameof(IContentService.QueryContentTypesAsync) => Task.FromResult(new PaginatedList<ContentType>
            {
                Items = ((QueryContentTypesParameters)args![0]!).OnlyFolders ? [] : [Faq, Quote]
            }),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        context.Services.AddSingleton(Fake<IMediaService>.Create((method, _) =>
            throw new InvalidOperationException($"{method.Name} was not expected")));

        var catalogue = context.Render<ListContentTypes>(p =>
        {
            p.Add(x => x.ElementTypesOnly, true).Add(x => x.ListName, "Page sections");
            if (copies != null)
            {
                p.Add(x => x.ClipboardEntries, copies).Add(x => x.StartOnClipboard, onClipboard);
            }
        });
        catalogue.WaitForAssertion(() => Assert.NotEmpty(catalogue.FindAll(".zauber-catalogue-card")));
        return catalogue;
    }
}
