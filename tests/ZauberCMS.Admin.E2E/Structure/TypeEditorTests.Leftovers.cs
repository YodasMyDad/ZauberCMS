using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.RecycleBin;
using ZauberCMS.Components.Editors;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Admin.E2E.Structure;

/// <summary>
/// The type page's leftovers from lane p5a (lane p5d): Enter in the unlocked alias box (ZA-1195), a removal whose dry run
/// the service refuses (ZA-1196), and the empty tab's delete confirm (R5.16, mock-ups types/t33-a, t04-d).
/// </summary>
public partial class TypeEditorTests
{
    // ZA-1195: Enter in the unlocked alias box saves, as Ctrl S and Save do, locking it first
    [Fact]
    public async Task ZA1195_enter_in_the_unlocked_alias_box_saves()
    {
        var type = await CreateTypeAsync("Enter alias", "enterAlias");
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);

            var box = page.Locator($"{Alias} input.zauber-alias-input");
            var lockButton = page.Locator($"{Alias} button.zauber-alias-lock");

            // A keyboard user's Unlock with keys straight after it: they reached the lock button before the box had
            // the focus, and its Enter locked the box again, so nothing saved. Now that press leaves the box open (or,
            // when the box already had the focus, Enter saved): never locked again unsaved
            await lockButton.FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            await page.Keyboard.TypeAsync("fast");
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator($"{Alias} input.zauber-alias-input:focus, .zauber-toasts > .zauber-toast")).ToHaveCountAsync(1);
            // Under load the box can still have the focus while that Enter's save runs (its render not back yet): wait for
            // the save to finish before the next step, or it lands over the next edit (lane p5f, the ZA-1195 race)
            await page.WaitForTimeoutAsync(500);
            await Assertions.Expect(page.Locator("[data-zauber-save][aria-busy=true]")).ToHaveCountAsync(0);

            // Unlocked, typed and Enter: saved with the alias, the box locked
            if (await box.CountAsync() == 0)
            {
                await lockButton.ClickAsync();
            }

            await Assertions.Expect(box).ToBeFocusedAsync();
            await box.FillAsync("enterAliasSaved");
            await box.PressAsync("Enter");
            await WaitForStoredAsync(type.Id, t => t.Alias == "enterAliasSaved");
            await Assertions.Expect(box).ToHaveCountAsync(0);
            await Assertions.Expect(page.Locator($"{Alias} .zauber-alias-text")).ToHaveTextAsync("enterAliasSaved");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteTypeAsync(type.Id);
        }
    }

    // ZA-1196: a removal whose dry run the service refuses (the stored type can't be saved as it is) said "No page has a
    // value for it yet", though the property has values; it says the refusal now
    [Fact]
    public async Task ZA1196_a_removal_the_service_refuses_to_count_says_why()
    {
        var type = await CreateTypeAsync("Refused count", "refusedCount", t =>
        {
            AddProperty(t, "Title", "title", new TextProperty());
            AddProperty(t, "Summary", "summary", new TextProperty());
        });
        Guid? pageId = null;
        try
        {
            pageId = await PageWithValueAsync(type, "Refused count page", "summary", "A value");
            // A second "title" written past the service (as a type could be stored before ZA-028): every save of the
            // stored type is refused now
            await site.Data.AsAdministratorAsync(async sp =>
            {
                var db = sp.GetRequiredService<IZauberDbContext>();
                var stored = await db.ContentTypes.FirstAsync(x => x.Id == type.Id, TestContext.Current.CancellationToken);
                var title = stored.ContentProperties.First(p => p.Alias == "title");
                stored.ContentProperties =
                [
                    .. stored.ContentProperties,
                    new PropertyType
                    {
                        Name = "Title again", Alias = "title", Component = title.Component, ComponentAlias = title.ComponentAlias,
                        TabId = title.TabId, TabAlias = title.TabAlias, SortOrder = 3
                    }
                ];
                db.Entry(stored).Property(nameof(ContentType.ContentProperties)).IsModified = true;
                return await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            });

            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);
            await page.Locator(Shown).GetByRole(AriaRole.Button, new() { Name = "Delete Summary", Exact = true }).ClickAsync();
            var confirm = page.Locator(Confirm);
            await Assertions.Expect(confirm.Locator(".zauber-dlg-head")).ToContainTextAsync("Delete Summary?");
            await Assertions.Expect(confirm).ToContainTextAsync(
                "What saving Refused count would delete can't be counted: Refused count as it is stored can't be saved now. The reason:");
            await Assertions.Expect(confirm.Locator(".zauber-type-refused")).ToHaveTextAsync(
                "Two properties on 'Refused count' use the alias 'title'. Give each property its own alias.");
            await Assertions.Expect(confirm).Not.ToContainTextAsync("No page has a value for it yet");
            await Assertions.Expect(confirm.GetByRole(AriaRole.Button, new() { Name = "Cancel" })).ToBeFocusedAsync();
            await confirm.GetByRole(AriaRole.Button, new() { Name = "Cancel" }).ClickAsync();
            await Assertions.Expect(confirm).ToHaveCountAsync(0);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            if (pageId is { } id)
            {
                await site.Data.DeletePageAsync(id);
            }

            await DeleteTypeAsync(type.Id);
        }
    }

    // R5.16 (TY-11; t33-a, t04-d): an empty tab is deleted after its confirm, from the empty tab's "Delete this tab" and
    // from the Edit tab panel's Delete tab; Cancel keeps it
    [Fact]
    public async Task Delete_empty_tab_asks_first()
    {
        var type = await CreateTypeAsync("Empty tab delete", "emptyTabDelete", t =>
        {
            AddProperty(t, "Title", "title", new TextProperty());
            t.Tabs.Add(new Tab { Name = "Downloads", SortOrder = 5 });
            t.Tabs.Add(new Tab { Name = "Extras", SortOrder = 6 });
        });
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await OpenAsync(page, type.Id);
            var tabs = page.Locator($"{Head} [role=tab]");
            await Assertions.Expect(tabs).ToHaveTextAsync(["Content", "Downloads", "Extras"]);

            // The empty tab's state: "Delete this tab" asks first (t33-a); Cancel keeps the tab
            await tabs.Filter(new() { HasText = "Downloads" }).ClickAsync();
            await page.Locator($"{Shown} .zauber-empty").GetByRole(AriaRole.Button, new() { Name = "Delete this tab" }).ClickAsync();
            var confirm = page.Locator(Confirm);
            await Assertions.Expect(confirm.Locator(".zauber-dlg-head")).ToContainTextAsync("Delete the Downloads tab?");
            await Assertions.Expect(confirm.Locator(".zauber-dlg-text")).ToHaveTextAsync("It has no properties. It goes from Empty tab delete when you save.");
            var buttons = confirm.Locator(".zauber-dlg-btns button");
            await Assertions.Expect(buttons).ToHaveTextAsync(["Cancel", "Delete"]);
            await Assertions.Expect(buttons.First).ToBeFocusedAsync();
            Assert.Contains("rz-danger", await buttons.Last.GetAttributeAsync("class") ?? "");
            await buttons.First.ClickAsync();
            // Closed before the next one opens: a closing confirm and an opening one would be two dialogs
            await Assertions.Expect(confirm).ToHaveCountAsync(0);
            await Assertions.Expect(tabs).ToHaveCountAsync(3);

            // Delete: the tab goes
            await page.Locator($"{Shown} .zauber-empty").GetByRole(AriaRole.Button, new() { Name = "Delete this tab" }).ClickAsync();
            await confirm.GetByRole(AriaRole.Button, new() { Name = "Delete", Exact = true }).ClickAsync();
            await Assertions.Expect(confirm).ToHaveCountAsync(0);
            await Assertions.Expect(tabs).ToHaveTextAsync(["Content", "Extras"]);

            // The Edit tab panel's Delete tab on the other empty tab (t04-d) opens the same confirm
            await tabs.Filter(new() { HasText = "Extras" }).ClickAsync();
            await page.Locator($"{Head} .zauber-ws-tools").GetByRole(AriaRole.Button, new() { Name = "Edit tab", Exact = true }).ClickAsync();
            var panel = page.Locator(Panel);
            await panel.Locator(".zauber-footer-actions-start").GetByRole(AriaRole.Button, new() { Name = "Delete tab" }).ClickAsync();
            await Assertions.Expect(confirm.Locator(".zauber-dlg-head")).ToContainTextAsync("Delete the Extras tab?");
            await Assertions.Expect(confirm.Locator(".zauber-dlg-text")).ToHaveTextAsync("It has no properties. It goes from Empty tab delete when you save.");
            await RecycleBinPageTests.AssertNoAxeViolationsAsync(page);
            await confirm.GetByRole(AriaRole.Button, new() { Name = "Delete", Exact = true }).ClickAsync();
            await Assertions.Expect(panel).ToHaveCountAsync(0);
            await Assertions.Expect(tabs).ToHaveTextAsync(["Content"]);

            // Saved: both are gone from the type
            await page.Locator("[data-zauber-save]").ClickAsync();
            await WaitForStoredAsync(type.Id, t => t.Tabs.Count(x => !x.IsSystemTab) == 1);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteTypeAsync(type.Id);
        }
    }
}
