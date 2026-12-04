using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.BlockLists;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.RecycleBin;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Components.Editors;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Admin.E2E.Keyboard;

/// <summary>
/// Full P4 keyboard-only journeys (guide §14.2; lane p4x): empty list Add → catalogue search → pick → new block first
/// field focused → fill → Done; Space grab mode lift/move/drop/Esc cancel; Alt+↑/↓ from Edit and Settings; row ⋮ menu →
/// Copy to clipboard → Paste via Clipboard tab → × remove copy; Content | Settings single-Tab exit → multi-tab → 3-deep
/// stack → Back keeping changes → Close all Tab wrap + Stay / Keep / Discard; validation summary link to nested field
/// and under-min Add (`bl-29`); Block list settings (`f10-b`) picker, Min/Max and Remove confirm; read-only binned page
/// Space (no scroll) and Enter → Content | Settings → Escape/Close. Every Tab asserts the focus moves (no focus traps)
/// and key stops assert a visible focus indicator.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class BlockListKeyboardJourneyTests(AdminSite site)
{
    private const string Panels = "[data-zauber-panel]";
    private const string KeepBack = "Back to the level above, keeping changes";

    private static async Task TabUntilAsync(IPage page, string predicate, int presses = 20)
    {
        for (var i = 0; i < presses; i++)
        {
            if (await page.EvaluateAsync<bool>(predicate))
            {
                return;
            }

            var before = await page.EvaluateHandleAsync("() => document.activeElement");
            await page.Keyboard.PressAsync("Tab");
            Assert.False(await page.EvaluateAsync<bool>("b => document.activeElement === b", before),
                "A Tab left the focus where it was (keyboard trap): " +
                await page.EvaluateAsync<string>("() => document.activeElement?.outerHTML?.slice(0, 120) ?? 'none'"));
        }

        Assert.True(await page.EvaluateAsync<bool>(predicate), "Not reached by Tab: " + predicate);
    }

    private static async Task AssertFocusVisibleAsync(IPage page, string what)
    {
        var hasRing = await page.EvaluateAsync<bool>(
            """
            () => {
                const el = document.activeElement;
                if (!el) return false;
                const check = e => {
                    if (!e) return false;
                    const s = getComputedStyle(e);
                    const hasOutline = s.outlineStyle !== 'none' && parseFloat(s.outlineWidth) > 0;
                    const hasShadow = !!s.boxShadow && s.boxShadow !== 'none';
                    return hasOutline || hasShadow;
                };
                return check(el) || check(el.parentElement);
            }
            """);
        Assert.True(hasRing, $"Expected visible focus indicator on {what}");
    }

    [Fact]
    public async Task Empty_list_add_grab_reorder_copy_paste_remove_by_keyboard()
    {
        var samples = new BlockListSamples(site);
        try
        {
            var look = await samples.SettingsTypeAsync("Look");
            var hero = await samples.ElementTypeInAsync(null, "Hero", "panorama", "Banner block");
            var text = await samples.ElementTypeInAsync(null, "Text", "notes", "Body text");
            var pageType = await samples.PageTypeAsync("Keyboard list page", new
            {
                Blocks = new object[]
                {
                    new { ElementTypeId = hero.Id, SettingsElementTypeId = look.Id },
                    new { ElementTypeId = text.Id }
                }
            });
            var stored = await samples.PageAsync(pageType, "Keyboard list", []);

            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            page.Dialog += (_, d) => _ = d.AcceptAsync();
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{stored.Id}");
            await AdminPage.WaitForLoadedAsync(page);
            var list = page.Locator(".block-list-editor").First;

            // 1. Empty list Add -> catalogue search -> ArrowDown -> Enter -> first field focused -> type -> Tab to Done -> Enter
            var addBtn = list.Locator(".block-list-empty .block-list-add .rz-button").First;
            await addBtn.FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            var catalogue = page.Locator(Panels).Last;
            var search = catalogue.GetByRole(AriaRole.Searchbox, new() { Name = "Search block types", Exact = true });
            await Assertions.Expect(search).ToBeFocusedAsync();
            await AssertFocusVisibleAsync(page, "catalogue search");
            await page.Keyboard.TypeAsync("Hero");
            await Assertions.Expect(catalogue.Locator(".zauber-catalogue-card")).ToHaveCountAsync(1);
            await page.Keyboard.PressAsync("ArrowDown");
            await Assertions.Expect(catalogue.Locator(".zauber-catalogue-card").First).ToBeFocusedAsync();
            await AssertFocusVisibleAsync(page, "catalogue card");
            await page.Keyboard.PressAsync("Enter");

            var panel = page.Locator(Panels).Last;
            var title = panel.GetByRole(AriaRole.Textbox, new() { Name = "Title", Exact = true });
            await Assertions.Expect(title).ToBeFocusedAsync();
            await AssertFocusVisibleAsync(page, "new block first field");
            await page.Keyboard.TypeAsync("Alpha hero");
            await TabUntilAsync(page, "() => (document.activeElement?.innerText || '').trim() === 'Done'");
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);
            await Assertions.Expect(list.Locator(".block-list-item")).ToHaveCountAsync(1);

            // Add a second block (Text) so we can reorder
            await list.Locator(".block-list-add .rz-button").First.FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            catalogue = page.Locator(Panels).Last;
            await Assertions.Expect(catalogue.GetByRole(AriaRole.Searchbox)).ToBeFocusedAsync();
            await page.Keyboard.TypeAsync("Text");
            await Assertions.Expect(catalogue.Locator(".zauber-catalogue-card")).ToHaveCountAsync(1);
            await page.Keyboard.PressAsync("ArrowDown");
            await page.Keyboard.PressAsync("Enter");
            panel = page.Locator(Panels).Last;
            await Assertions.Expect(panel.GetByRole(AriaRole.Textbox, new() { Name = "Title", Exact = true })).ToBeFocusedAsync();
            await page.Keyboard.TypeAsync("Beta text");
            await TabUntilAsync(page, "() => (document.activeElement?.innerText || '').trim() === 'Done'");
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);
            await Assertions.Expect(list.Locator(".block-list-item-name")).ToHaveTextAsync(["Block one", "Block two"]);

            // 2. Space grab mode lift -> ArrowDown move -> Space drop -> Space lift -> ArrowUp -> Esc cancel
            var handle = list.Locator(".block-list-item-handle").First;
            await handle.FocusAsync();
            await page.Keyboard.PressAsync("Space");
            await Assertions.Expect(handle).ToHaveAttributeAsync("aria-pressed", "true");
            await page.Keyboard.PressAsync("ArrowDown");
            await Assertions.Expect(list.Locator(".block-list-item-name")).ToHaveTextAsync(["Block two", "Block one"]);
            await page.Keyboard.PressAsync("Space");
            await Assertions.Expect(list.Locator(".block-list-item").Nth(1).Locator(".block-list-item-handle")).ToHaveAttributeAsync("aria-pressed", "false");
            await page.Keyboard.PressAsync("Space");
            await page.Keyboard.PressAsync("ArrowUp");
            await Assertions.Expect(list.Locator(".block-list-item-name")).ToHaveTextAsync(["Block one", "Block two"]);
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(list.Locator(".block-list-item-name")).ToHaveTextAsync(["Block two", "Block one"]);

            // 3. Alt+ArrowDown from Edit on first row (Block two), then Alt+ArrowUp from Settings on Hero (Block one)
            var editTwo = list.GetByRole(AriaRole.Button, new() { Name = "Edit Block two", Exact = true });
            await editTwo.FocusAsync();
            await page.Keyboard.PressAsync("Alt+ArrowDown");
            await Assertions.Expect(list.Locator(".block-list-item-name")).ToHaveTextAsync(["Block one", "Block two"]);
            await Assertions.Expect(editTwo).ToBeFocusedAsync();

            var settingsOne = list.GetByRole(AriaRole.Button, new() { Name = "Settings for Block one", Exact = true });
            await settingsOne.FocusAsync();
            await page.Keyboard.PressAsync("Alt+ArrowDown");
            await Assertions.Expect(list.Locator(".block-list-item-name")).ToHaveTextAsync(["Block two", "Block one"]);
            await Assertions.Expect(settingsOne).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Alt+ArrowUp");
            await Assertions.Expect(list.Locator(".block-list-item-name")).ToHaveTextAsync(["Block one", "Block two"]);
            await Assertions.Expect(settingsOne).ToBeFocusedAsync();

            // 4. Row ⋮ menu -> Copy to clipboard -> Paste via Paste button -> Clipboard tab -> Paste -> × remove copy
            var more = list.GetByRole(AriaRole.Button, new() { Name = "Actions for Block one", Exact = true });
            await more.FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            await page.Locator(".rz-context-menu .zauber-action-menu").WaitForAsync();
            const string activeItem = "document.querySelector('.rz-context-menu .rz-menu')?.getAttribute('aria-activedescendant')";
            await page.WaitForFunctionAsync($"() => ({activeItem}) != null");
            for (var i = 0; i < 6 && !await page.EvaluateAsync<bool>(
                     $"() => {{ const id = {activeItem}; const el = id ? document.getElementById(id) : null; return (el?.querySelector('.rz-navigation-item-text')?.textContent || '').trim() === 'Copy to clipboard'; }}"); i++)
            {
                var before = await page.EvaluateAsync<string?>($"() => ({activeItem})");
                await page.Keyboard.PressAsync("ArrowDown");
                await page.WaitForFunctionAsync($"b => ({activeItem}) !== b", before);
            }

            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast.ok")).ToContainTextAsync("'Block one' copied");
            await Assertions.Expect(more).ToBeFocusedAsync();

            var pasteBtn = list.Locator(".block-list-add").GetByRole(AriaRole.Button, new() { Name = "Paste", Exact = true });
            await pasteBtn.FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            var clipPanel = page.Locator(Panels).Last;
            var pasteEntry = clipPanel.GetByRole(AriaRole.Button, new() { Name = "Paste Block one", Exact = true });
            await Assertions.Expect(pasteEntry).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);
            await Assertions.Expect(list.Locator(".block-list-item")).ToHaveCountAsync(3);

            // Reopen Clipboard tab via Paste button and remove the copy with × via keyboard
            await pasteBtn.FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            clipPanel = page.Locator(Panels).Last;
            await Assertions.Expect(clipPanel.GetByRole(AriaRole.Button, new() { Name = "Paste Block one", Exact = true })).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Tab");
            var removeCopy = clipPanel.GetByRole(AriaRole.Button, new() { Name = "Remove 'Block one' from the clipboard", Exact = true });
            await Assertions.Expect(removeCopy).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Enter");
            // Last copy removed: tabs disappear and focus moves to catalogue search; Tab to Close and Enter closes it (ZA-317 keeps Escape for inputs)
            await Assertions.Expect(clipPanel.GetByRole(AriaRole.Searchbox)).ToBeFocusedAsync();
            await TabUntilAsync(page, "() => (document.activeElement?.innerText || '').trim() === 'Close'");
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    [Fact]
    public async Task Settings_view_multi_tab_nested_stack_back_close_all_and_validation_by_keyboard()
    {
        var samples = new BlockListSamples(site);
        Guid? multiTabId = null;
        try
        {
            var look = await samples.SettingsTypeAsync("Layout settings");
            var link = await samples.RequiredTitleTypeAsync("Link");
            var faq = await samples.ElementTypeAsync("Faq", ("links", new { Blocks = new[] { new { ElementTypeId = link.Id } } }));
            var multiSection = await CreateMultiTabSectionAsync(samples.Suffix, faq.Id);
            multiTabId = multiSection.Id;
            var tab = await samples.ElementTypeAsync("Tab");
            var tabs = await samples.ElementTypeAsync("Tabs",
                ("tabs", new { Blocks = new[] { new { ElementTypeId = tab.Id } }, MinBlocks = 2 }));

            var pageType = await samples.PageTypeAsync("Keyboard stack page", new
            {
                Blocks = new object[]
                {
                    new { ElementTypeId = multiSection.Id, SettingsElementTypeId = look.Id },
                    new { ElementTypeId = tabs.Id }
                }
            });

            var linkBlock = BlockListSamples.Block(link, "Getting here");
            var faqBlock = BlockListSamples.Block(faq, "Is it step-free?", ("links", [linkBlock]));
            var sectionBlock = new ContentItem
            {
                Name = "Before you visit", ContentTypeId = multiSection.Id, ContentTypeAlias = multiSection.Alias,
                IsNestedContent = true, Published = true
            };
            sectionBlock.PropertyData.Add(new ContentPropertyValue
            {
                ContentId = sectionBlock.Id, Alias = "title", Value = "Before you visit",
                ContentTypePropertyId = multiSection.ContentProperties.Single(p => p.Alias == "title").Id
            });
            sectionBlock.PropertyData.Add(new ContentPropertyValue
            {
                ContentId = sectionBlock.Id, Alias = "questions", Value = $"[\"{faqBlock.Id:D}\"]",
                ContentTypePropertyId = multiSection.ContentProperties.Single(p => p.Alias == "questions").Id
            });
            var t1 = BlockListSamples.Block(tab, "Retrofit");
            var t2 = BlockListSamples.Block(tab, "Planning");
            var tabsBlock = BlockListSamples.Block(tabs, "Our services", ("tabs", [t1, t2]));
            var stored = await samples.PageAsync(pageType, "Keyboard stack", [sectionBlock, tabsBlock],
                sectionBlock, faqBlock, linkBlock, tabsBlock, t1, t2);

            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            page.Dialog += (_, d) => _ = d.AcceptAsync();
            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{stored.Id}");
            await AdminPage.WaitForLoadedAsync(page);
            var ws = page.Locator(".zauber-ws");

            // 1. Open Level 1 (multi-tab + Settings): Content | Settings single-Tab exit + multi-tab ArrowRight
            await ws.GetByRole(AriaRole.Button, new() { Name = "Edit Before you visit", Exact = true }).FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            var l1 = page.Locator(Panels).Last;
            await l1.Locator("[data-zauber-property]").First.WaitForAsync();
            var views = l1.GetByRole(AriaRole.Radiogroup, new() { Name = "Block view", Exact = true });
            await views.FocusAsync();
            await page.Keyboard.PressAsync("ArrowRight");
            await page.Keyboard.PressAsync("Space");
            await Assertions.Expect(BlockSettingsTests.Radio(views, "Settings")).ToHaveAttributeAsync("aria-checked", "true");
            // Single-Tab exit from RadzenSelectBar (ZA-1165 / ZA-1371)
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(l1.Locator(".bm-close")).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Shift+Tab");
            await Assertions.Expect(views).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("ArrowLeft");
            await page.Keyboard.PressAsync("Space");
            await Assertions.Expect(BlockSettingsTests.Radio(views, "Content")).ToHaveAttributeAsync("aria-checked", "true");

            // Multi-tab strip under Content view (RadzenTabs: ArrowRight moves active tab, Enter activates it)
            await page.Keyboard.PressAsync("Tab"); // .bm-close
            await page.Keyboard.PressAsync("Tab"); // tablist
            await Assertions.Expect(l1.Locator(".zauber-block-tabs [role='tablist']")).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("ArrowRight");
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(l1.GetByRole(AriaRole.Tab, new() { Name = "Details", Exact = true }))
                .ToHaveAttributeAsync("aria-selected", "true");
            await page.Keyboard.PressAsync("ArrowLeft");
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(l1.GetByRole(AriaRole.Tab, new() { Name = "Content", Exact = true }))
                .ToHaveAttributeAsync("aria-selected", "true");

            // 2. Nest 3 deep by keyboard -> empty required Title -> Back keeping changes -> child row marked & focused
            await l1.GetByRole(AriaRole.Button, new() { Name = "Edit Is it step-free?", Exact = true }).FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(2);
            var l2 = page.Locator(Panels).Nth(1);
            await l2.Locator("[data-zauber-property]").First.WaitForAsync();
            await l2.GetByRole(AriaRole.Button, new() { Name = "Edit Getting here", Exact = true }).FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(3);
            var l3 = page.Locator(Panels).Nth(2);
            var l3Title = l3.GetByRole(AriaRole.Textbox, new() { Name = "Title", Exact = true });
            await l3Title.WaitForAsync();
            await l3Title.FillAsync("");
            await l3.GetByRole(AriaRole.Button, new() { Name = KeepBack, Exact = true }).FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(2);
            await Assertions.Expect(l2.GetByRole(AriaRole.Button, new() { Name = "Edit Getting here", Exact = true })).ToBeFocusedAsync();

            // 3. Close all: Tab wrap (Stay -> Discard -> Keep -> Stay), Escape returns to close, then Keep changes
            var closeAll = l2.Locator(".bm-close");
            await closeAll.FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            var dialog = page.Locator(".rz-dialog");
            var btns = dialog.Locator(".zauber-dlg-btns .rz-button");
            await Assertions.Expect(btns.Nth(0)).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(btns.Nth(1)).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(btns.Nth(2)).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(btns.Nth(0)).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(dialog).ToHaveCountAsync(0);
            await Assertions.Expect(closeAll).ToBeFocusedAsync();

            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(btns.Nth(0)).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Tab");
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(btns.Nth(2)).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);

            // Also make Our services under min (bl-29) and keep via Close all -> Keep changes
            await ws.GetByRole(AriaRole.Button, new() { Name = "Edit Our services", Exact = true }).FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            var tabsPanel = page.Locator(Panels).Last;
            await tabsPanel.GetByRole(AriaRole.Button, new() { Name = "Edit Planning", Exact = true }).FocusAsync();
            await page.Keyboard.PressAsync("Delete");
            var delConfirm = page.Locator(".rz-dialog");
            await delConfirm.WaitForAsync();
            var delBtns = delConfirm.Locator(".zauber-dlg-btns .rz-button");
            await Assertions.Expect(delBtns.Nth(0)).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(delBtns.Nth(1)).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(tabsPanel.Locator(".block-list-item")).ToHaveCountAsync(1);
            await tabsPanel.Locator(".bm-close").FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            var closeConfirm = page.Locator(".rz-dialog");
            await closeConfirm.WaitForAsync();
            var closeBtns = closeConfirm.Locator(".zauber-dlg-btns .rz-button");
            await Assertions.Expect(closeBtns.Nth(0)).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Tab");
            await page.Keyboard.PressAsync("Tab");
            await Assertions.Expect(closeBtns.Nth(2)).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);

            // 4. Save refused -> summary link opens stack by path & focuses required field; second link focuses Add (bl-29)
            await ws.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            var summary = page.Locator(".zauber-form-errors");
            await Assertions.Expect(summary.GetByRole(AriaRole.Link)).ToHaveCountAsync(2);

            await summary.GetByRole(AriaRole.Link, new() { NameRegex = new("Getting here › Title$") }).FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(3);
            await Assertions.Expect(page.Locator(Panels).Nth(2).GetByRole(AriaRole.Textbox, new() { Name = "Title", Exact = true })).ToBeFocusedAsync();
            await page.Locator(Panels).Nth(2).Locator(".bm-close").FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);

            await summary.GetByRole(AriaRole.Link, new() { NameRegex = new("Our services › Tabs$") }).FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(1);
            await Assertions.Expect(page.Locator(Panels).Last.Locator(".block-list-add button")).ToBeFocusedAsync();
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await samples.DeleteAsync();
            if (multiTabId is { } id)
            {
                await site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IContentService>()
                    .DeleteContentTypeAsync(new DeleteContentTypeParameters { ContentTypeId = id }));
            }
        }
    }

    [Fact]
    public async Task Block_list_settings_and_binned_read_only_blocks_by_keyboard()
    {
        var samples = new BlockListSamples(site);
        try
        {
            var look = await samples.SettingsTypeAsync("Settings look");
            var promo = await samples.ElementTypeInAsync(null, "Promo", "campaign", "Promo block");
            var card = await samples.ElementTypeInAsync(null, "Card", "widgets", "Card block");
            var section = await samples.ElementTypeInAsync(null, "Section", "view_agenda", "Container",
                ("items", new { Blocks = new[] { new { ElementTypeId = card.Id } } }));
            var pageType = await samples.PageTypeAsync("Settings and bin page", new
            {
                Blocks = new object[]
                {
                    new { ElementTypeId = section.Id, SettingsElementTypeId = look.Id }
                }
            });

            // 1. Block list settings (f10-b) by keyboard: Add block type picker search & pick -> Min/Max refusal -> Remove confirm Esc
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            page.Dialog += (_, d) => _ = d.AcceptAsync();
            await AdminPage.GotoAsync(page, $"/admin/structure/updatecontentype/{pageType.Id}");
            await AdminPage.WaitForLoadedAsync(page);

            await page.GetByRole(AriaRole.Button, new() { Name = "Edit the settings of Blocks", Exact = true }).FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            var settings = page.Locator(Panels).Last;
            await settings.Locator(".zauber-block-type-row").First.WaitForAsync();

            await settings.GetByRole(AriaRole.Button, new() { Name = "Add block type", Exact = true }).FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            var picker = page.GetByRole(AriaRole.Dialog, new() { Name = "Choose an element type" });
            var pickerSearch = picker.GetByLabel("Search element types");
            await Assertions.Expect(pickerSearch).ToBeFocusedAsync();
            await page.Keyboard.TypeAsync(promo.Name!);
            await picker.Locator(".zauber-picker-result", new() { HasText = promo.Name }).WaitForAsync();
            await TabUntilAsync(page, "() => document.activeElement?.classList?.contains('zauber-picker-result')");
            await page.Keyboard.PressAsync("Enter");
            await TabUntilAsync(page, "() => (document.activeElement?.innerText || '').trim() === 'Choose'");
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(picker).ToHaveCountAsync(0);
            await Assertions.Expect(settings.Locator(".zauber-block-type-name")).ToHaveTextAsync([section.Name!, promo.Name!]);

            // Min > Max refused by keyboard
            var minBox = settings.GetByLabel("Minimum", new() { Exact = true });
            await minBox.FocusAsync();
            await page.Keyboard.TypeAsync("4");
            await TabUntilAsync(page, "() => document.activeElement?.id === 'blockListSettingsMax'");
            await page.Keyboard.TypeAsync("2");
            await TabUntilAsync(page, "() => (document.activeElement?.innerText || '').trim() === 'Save'");
            await page.Keyboard.PressAsync("Enter");
            await settings.Locator(".zauber-form-errors").WaitForAsync();
            await Assertions.Expect(minBox).ToBeFocusedAsync();

            // Remove confirm opens on Cancel and Escape cancels cleanly
            await settings.GetByRole(AriaRole.Button, new() { Name = $"Remove {promo.Name}", Exact = true }).FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            var confirm = page.Locator(".rz-dialog");
            await Assertions.Expect(confirm.GetByRole(AriaRole.Button, new() { Name = "Cancel", Exact = true })).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(confirm).ToHaveCountAsync(0);
            await Assertions.Expect(settings.Locator(".zauber-block-type-name")).ToHaveTextAsync([section.Name!, promo.Name!]);

            // 2. Binned read-only page: Space (no scroll) & Enter on Open and nested child -> Content | Settings -> Escape/Close
            var childBlock = BlockListSamples.Block(card, "Nested card");
            var secBlock = BlockListSamples.Block(section, "Top section", ("items", [childBlock]));
            var secSettings = BlockListSamples.SettingsRow(look, "top-section");
            var binned = await samples.PageWithSettingsAsync(pageType, "Binned keyboard", [(secBlock, secSettings)],
                secBlock, secSettings, childBlock);
            await BinPage.BinAsync(site, binned.Id);

            await AdminPage.GotoAsync(page, $"/admin/content/updatecontent/{binned.Id}");
            await AdminPage.WaitForLoadedAsync(page);
            var binList = page.Locator(".block-list-editor").First;
            var openBtn = binList.GetByRole(AriaRole.Button, new() { Name = "Open Top section", Exact = true });
            await openBtn.FocusAsync();
            var scrollBefore = await page.EvaluateAsync<double>("() => document.getElementById('main')?.scrollTop ?? 0");
            await page.Keyboard.PressAsync("Space");
            var roPanel = page.Locator(Panels).Last;
            await roPanel.Locator("[data-zauber-property]").First.WaitForAsync();
            Assert.Equal(scrollBefore, await page.EvaluateAsync<double>("() => document.getElementById('main')?.scrollTop ?? 0"));

            // Switch Content | Settings by keyboard, then Escape closes read-only panel
            var roViews = roPanel.GetByRole(AriaRole.Radiogroup, new() { Name = "Block view", Exact = true });
            await roViews.FocusAsync();
            await page.Keyboard.PressAsync("ArrowRight");
            await page.Keyboard.PressAsync("Space");
            await Assertions.Expect(BlockSettingsTests.Radio(roViews, "Settings")).ToHaveAttributeAsync("aria-checked", "true");
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);

            // Space on nested child link opens 2-level read-only stack without scrolling, Close by keyboard
            var childLink = binList.Locator(".block-list-child").Filter(new() { HasText = "Nested card" });
            await childLink.FocusAsync();
            await page.Keyboard.PressAsync("Space");
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(2);
            await page.Locator(Panels).Last.Locator("[data-zauber-property]").First.WaitForAsync();
            await page.WaitForFunctionAsync("() => !!document.activeElement?.closest('[data-zauber-panel]')");
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(1);
            await page.Locator(Panels).Last.Locator("[data-zauber-property]").First.WaitForAsync();
            await TabUntilAsync(page, "() => (document.activeElement?.innerText || '').trim() === 'Close'");
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);

            // Enter on Open also opens cleanly
            await openBtn.FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(1);
            await page.Locator(Panels).Last.Locator("[data-zauber-property]").First.WaitForAsync();
            await page.WaitForFunctionAsync("() => !!document.activeElement?.closest('[data-zauber-panel]')");
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await samples.DeleteAsync();
        }
    }

    private async Task<ContentType> CreateMultiTabSectionAsync(string suffix, Guid faqId)
    {
        var text = new TextProperty();
        var list = new BlockListEditorProperty();
        var contentTab = new Tab { Name = "Content", SortOrder = 1 };
        var detailsTab = new Tab { Name = "Details", SortOrder = 2 };
        var type = new ContentType
        {
            Name = "FAQ section " + suffix, Alias = "faqSec" + suffix, Icon = "quiz", IsElementType = true
        };
        type.Tabs.Insert(0, contentTab);
        type.Tabs.Insert(1, detailsTab);
        type.ContentProperties.Add(new PropertyType
        {
            Name = "Title", Alias = "title", TabId = contentTab.Id, TabAlias = contentTab.Alias, SortOrder = 0,
            Component = text.GetType().FullName, ComponentAlias = text.Alias
        });
        type.ContentProperties.Add(new PropertyType
        {
            Name = "Questions", Alias = "questions", TabId = contentTab.Id, TabAlias = contentTab.Alias, SortOrder = 1,
            Component = list.GetType().FullName, ComponentAlias = list.Alias,
            Settings = System.Text.Json.JsonSerializer.Serialize(new { Blocks = new[] { new { ElementTypeId = faqId } } })
        });
        type.ContentProperties.Add(new PropertyType
        {
            Name = "Note", Alias = "note", TabId = detailsTab.Id, TabAlias = detailsTab.Alias, SortOrder = 2,
            Component = text.GetType().FullName, ComponentAlias = text.Alias
        });
        return await site.Data.AsAdministratorAsync(async sp =>
        {
            var saved = await sp.GetRequiredService<IContentService>()
                .SaveContentTypeAsync(new SaveContentTypeParameters { ContentType = type });
            return saved.Entity ?? throw new InvalidOperationException(string.Join("; ", saved.Messages.Select(m => m.Message)));
        });
    }
}
