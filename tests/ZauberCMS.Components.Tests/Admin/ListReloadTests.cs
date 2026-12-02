using AngleSharp.Dom;
using Blazored.Modal;
using Blazored.Modal.Services;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Radzen.Blazor;
using ZauberCMS.Components.Admin.SettingsSection;
using ZauberCMS.Components.Seo;
using ZauberCMS.Components.Shared;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Languages.Interfaces;
using ZauberCMS.Core.Languages.Models;
using ZauberCMS.Core.Languages.Parameters;
using ZauberCMS.Core.Seo.Interfaces;
using ZauberCMS.Core.Seo.Models;
using ZauberCMS.Core.Seo.Parameters;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// ZA-1217 (the P7 review): after "Show N more" an edit or a delete loaded one page again from the first row shown, so
/// the rows Show more added went, and the focus went to the wrong row (the redirects' next "…" was looked for in the
/// shorter list) or fell to Create (the dictionary's next "…" was not drawn). A reload reads the whole pages shown.
/// </summary>
public class ListReloadTests
{
    [Fact]
    public async Task ZA1217_a_redirect_deleted_after_show_more_keeps_the_rows_and_the_focus_goes_to_the_next_row()
    {
        using var context = new AdminTestContext();
        AdminRenderer.AddActionsMenuServices(context.Services);
        // 45 redirects, newest first (a page is 20)
        var redirects = Enumerable.Range(1, 45).Select(i => new SeoRedirect
        {
            FromUrl = $"/old-{i:00}", ToUrl = "/new", DateUpdated = DateTime.UtcNow.AddMinutes(-i)
        }).ToList();
        context.Services.AddSingleton(Fake<IContentService>.Create((method, _) => method.Name switch
        {
            nameof(IContentService.QueryDomainAsync) => Task.FromResult(new PaginatedList<Domain>()),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        context.Services.AddSingleton(Fake<ISeoService>.Create((method, args) => method.Name switch
        {
            nameof(ISeoService.QueryRedirectsAsync) => Task.FromResult(redirects.ToList()),
            nameof(ISeoService.DeleteRedirectAsync) => Delete(((DeleteRedirectParameters)args![0]!).Id!.Value),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        var focus = context.JSInterop.SetupModule("./_content/ZauberCMS.Components/Seo/SeoRedirects.razor.js");
        focus.SetupVoid("keepFocus", _ => true);

        var page = context.Render<Host>(p => p.Add(h => h.Page, typeof(SeoRedirects)));
        page.WaitForAssertion(() => Assert.Equal(SeoRedirects.PageSize, StackRows(page).Count));
        await page.Find(".zauber-list-more button").ClickAsync(new MouseEventArgs());
        page.WaitForAssertion(() => Assert.Equal(40, StackRows(page).Count));

        // Row 30's "…" → Delete → the confirm's red Delete
        var deleted = redirects[29];
        var next = redirects[30];
        await page.Find($"[data-zauber-redirect-more='{deleted.Id}']").ClickAsync(new MouseEventArgs());
        await DeleteItem(page).ClickAsync(new MouseEventArgs());
        var dialog = page.WaitForElement(".rz-dialog.zauber-dlg");
        await dialog.QuerySelectorAll(".zauber-dlg-btns button")[1].ClickAsync(new MouseEventArgs());

        // The rows Show more added stay (the next page's first fills the place), and the focus goes to the "…" of the
        // row now in the deleted one's place
        page.WaitForAssertion(() => Assert.Empty(page.FindAll($"[data-zauber-redirect-more='{deleted.Id}']")));
        Assert.Equal(40, StackRows(page).Count);
        page.WaitForAssertion(() => focus.VerifyInvoke("keepFocus"));
        var keep = focus.Invocations["keepFocus"][^1];
        Assert.Equal([$"redirectMore-{next.Id}", $"redirectMoreNarrow-{next.Id}"], (string[])keep.Arguments[0]!);
        return;

        Task<HandlerResult<SeoRedirect?>> Delete(Guid id)
        {
            redirects.RemoveAll(r => r.Id == id);
            return Task.FromResult(new HandlerResult<SeoRedirect?> { Success = true });
        }
    }

    [Fact]
    public async Task ZA1217_a_dictionary_item_deleted_or_edited_after_show_more_keeps_the_rows()
    {
        using var context = new AdminTestContext();
        AdminRenderer.AddActionsMenuServices(context.Services);
        // 120 items by key (a page is 50)
        var items = Enumerable.Range(1, 120).Select(i => new LanguageDictionary { Key = $"Item.{i:000}" }).ToList();
        var takes = new List<int>();
        context.Services.AddSingleton(Fake<ILanguageService>.Create((method, args) => method.Name switch
        {
            nameof(ILanguageService.QueryLanguageAsync) => Task.FromResult(new PaginatedList<Language>
            {
                Items = [new Language { LanguageCultureName = "English (United Kingdom)", LanguageIsoCode = "en-GB" }]
            }),
            nameof(ILanguageService.GetDataGridLanguageDictionaryAsync) => Page((DataGridLanguageDictionaryParameters)args![0]!),
            nameof(ILanguageService.DeleteLanguageDictionaryAsync) => Delete(((DeleteLanguageDictionaryParameters)args![0]!).Id!.Value),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        // A row's panel, closed with its edits discarded
        context.Services.AddSingleton(Fake<IModalService>.Create((method, _) => method.Name == nameof(IModalService.Show)
            ? Fake<IModalReference>.Create((reference, _) => reference.Name == "get_Result" ? Task.FromResult(ModalResult.Cancel()) : null)
            : throw new InvalidOperationException($"{method.Name} was not expected")));

        var page = context.Render<Host>(p => p.Add(h => h.Page, typeof(LanguageDictionaries)));
        page.WaitForAssertion(() => Assert.Equal(50, StackRows(page).Count));
        await page.Find(".zauber-list-more button").ClickAsync(new MouseEventArgs());
        page.WaitForAssertion(() => Assert.Equal(100, StackRows(page).Count));

        // Item 60's panel opened and closed: the list shows what is stored, every row still there
        await page.FindAll("ul.zauber-list-stack button.zauber-plain-button").Single(b => b.TextContent == "Item.060")
            .ClickAsync(new MouseEventArgs());
        page.WaitForAssertion(() => Assert.Equal(100, takes[^1]));
        Assert.Equal(100, StackRows(page).Count);

        // Item 60 deleted: the rows stay, so the next row's "…" (remembered as the menu opened) is there for the focus
        var deleted = items[59];
        await page.FindAll("button[aria-label='Actions for Item.060']")[1].ClickAsync(new MouseEventArgs());
        await DeleteItem(page).ClickAsync(new MouseEventArgs());
        var dialog = page.WaitForElement(".rz-dialog.zauber-dlg");
        await dialog.QuerySelectorAll(".zauber-dlg-btns button")[1].ClickAsync(new MouseEventArgs());
        page.WaitForAssertion(() => Assert.DoesNotContain(page.FindAll("ul.zauber-list-stack button.zauber-plain-button"), b => b.TextContent == deleted.Key));
        Assert.Equal(100, StackRows(page).Count);
        Assert.Equal(2, page.FindAll("button[aria-label='Actions for Item.061']").Count);
        return;

        Task<DataGridResult<LanguageDictionary>> Page(DataGridLanguageDictionaryParameters parameters)
        {
            takes.Add(parameters.Take);
            return Task.FromResult(new DataGridResult<LanguageDictionary>
            {
                Items = items.Skip(parameters.Skip).Take(parameters.Take).ToList(), Count = items.Count
            });
        }

        Task<HandlerResult<LanguageDictionary?>> Delete(Guid id)
        {
            items.RemoveAll(item => item.Id == id);
            return Task.FromResult(new HandlerResult<LanguageDictionary?> { Success = true });
        }
    }

    private static IReadOnlyList<IElement> StackRows(IRenderedComponent<Host> page) => page.FindAll("ul.zauber-list-stack > li");

    private static IElement DeleteItem(IRenderedComponent<Host> page) =>
        page.WaitForElements(".zauber-action-menu .rz-navigation-item")
            .Single(li => li.QuerySelector(".rz-navigation-item-text")!.TextContent.Trim() == "Delete")
            .QuerySelector(".rz-navigation-item-wrapper")!;

    /// <summary>A list page with Radzen's dialog and the layout's context menu.</summary>
    internal sealed class Host : ComponentBase
    {
        [Parameter] public Type Page { get; set; } = null!;

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<RadzenDialog>(0);
            builder.CloseComponent();
            builder.OpenComponent<AdminContextMenu>(1);
            builder.CloseComponent();
            builder.OpenComponent(2, Page);
            builder.CloseComponent();
        }
    }
}
