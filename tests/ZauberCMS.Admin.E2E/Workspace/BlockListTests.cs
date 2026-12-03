using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Admin.E2E.RecycleBin;
using ZauberCMS.Admin.E2E.Trees;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Mapping;
using ZauberCMS.Core.Content.Parameters;
using ContentItem = ZauberCMS.Core.Content.Models.Content;
using ContentPropertyValue = ZauberCMS.Core.Content.Models.ContentPropertyValue;

namespace ZauberCMS.Admin.E2E.Workspace;

/// <summary>
/// The block list's rows in the browser (UI redesign R4.1, R4.2, R4.5, R4.15; guide §8; mock-ups blocklist/bl-00b,
/// bl-01, bl-08): the compact rows with their handle, toggle, Edit and ⋮ menu; the insert points before each row; the
/// dashed slot while a block is dragged; Expand all / Collapse all for the session only; the row menu's moves and
/// Delete with our confirm. Each test makes its own page with a block list of Text blocks under Legal
/// (<see cref="EditorTestPage"/>), so it runs with the tests that add pages, and every change is saved and read back.
/// </summary>
[Collection(TreeDataChangesCollection.Name)]
public class BlockListTests(AdminSite site)
{
    private const string Panels = "[data-zauber-panel]";

    [Fact]
    public async Task Add_edit_move_delete_block_and_save_page()
    {
        await WithBlockPageAsync("R4.1 rows", ["Alpha", "Bravo"], async (page, made, blocks) =>
        {
            var list = page.Locator(".block-list-editor");
            await Assertions.Expect(Rows(list)).ToHaveCountAsync(2);
            // The compact row: icon, label, the type's name as the meta line, closed (no preview)
            var alpha = Row(list, "Alpha");
            await Assertions.Expect(alpha.Locator(".block-list-item-meta")).ToHaveTextAsync("Text block");
            await Assertions.Expect(alpha.Locator(".block-list-item-body")).ToHaveCountAsync(0);
            await Assertions.Expect(alpha.GetByRole(AriaRole.Button, new() { Name = "Move Alpha. Press Space to lift" }))
                .ToHaveAttributeAsync("aria-describedby", new System.Text.RegularExpressions.Regex("^blockGrabHelp"));

            // Add block (secondary, at the end): the panel, a value, Save; it is named by its place. The list allows one
            // type, so Add names it (R4.10c's CreateLabel rule, joined in the P4 merge)
            await list.GetByRole(AriaRole.Button, new() { Name = "Add Text block", Exact = true }).ClickAsync();
            await SavePanelAsync(page, "Third text");
            await Assertions.Expect(Labels(list)).ToHaveTextAsync(["Alpha", "Bravo", "Block three"]);

            // Edit Bravo
            await Row(list, "Bravo").GetByRole(AriaRole.Button, new() { Name = "Edit Bravo" }).ClickAsync();
            await SavePanelAsync(page, "Bravo, edited");

            // Move the new block up from its ⋮ menu
            await ChooseAsync(page, list, "Block three", "Move up", ["Edit", "Copy to clipboard", "Move up", "Delete…"]);
            await Assertions.Expect(Labels(list)).ToHaveTextAsync(["Alpha", "Block three", "Bravo"]);

            // Delete Alpha: our confirm, Cancel first and focused, a red Delete
            var confirm = await DeleteAsync(page, list, "Alpha");
            Assert.Equal("Nothing is deleted until you save the page.", (await confirm.Locator(".zauber-dlg-text").InnerTextAsync()).Trim());
            await confirm.Locator(".zauber-dlg-btns button").Nth(1).ClickAsync();
            await confirm.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
            await Assertions.Expect(Labels(list)).ToHaveTextAsync(["Block three", "Bravo"]);
            // The focus went to the block that took its place
            await Assertions.Expect(Row(list, "Block three").GetByRole(AriaRole.Button, new() { Name = "Edit Block three" })).ToBeFocusedAsync();

            // Saved and read back: the order, the edit and the new block's value
            await SavePageAsync(page);
            var stored = Ids(await made.ValueAsync("sections"));
            Assert.Equal(2, stored.Count);
            Assert.Equal(blocks[1].Id, stored[1]);
            Assert.Equal("Bravo, edited", await TextOfAsync(stored[1]));
            Assert.Equal("Third text", await TextOfAsync(stored[0]));
            await page.ReloadAsync();
            await Assertions.Expect(Labels(page.Locator(".block-list-editor"))).ToHaveTextAsync(["Block three", "Bravo"]);
        });
    }

    [Fact]
    public async Task Drag_block_to_new_position_and_insert_between()
    {
        await WithBlockPageAsync("R4.2 drag", ["Alpha", "Bravo", "Charlie"], async (page, made, blocks) =>
        {
            var list = page.Locator(".block-list-editor");
            await Assertions.Expect(Rows(list)).ToHaveCountAsync(3);

            // Drag Alpha by its handle over Charlie: the dashed slot shows after Charlie, Alpha's place fades
            var handle = Row(list, "Alpha").Locator(".block-list-item-handle");
            var target = Row(list, "Charlie");
            await handle.HoverAsync();
            await page.Mouse.DownAsync();
            // The drag starts with a first move; the list knows it once Alpha's place fades
            var start = (await handle.BoundingBoxAsync())!;
            await page.Mouse.MoveAsync(start.X + start.Width / 2, start.Y + start.Height / 2 + 12, new() { Steps = 3 });
            await Assertions.Expect(Row(list, "Alpha")).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("is-dragsource"));
            // Passing Bravo opens the slot after it, which moves Charlie down: follow Charlie until the slot is after it
            var slot = list.Locator(".block-drop-slot");
            for (var i = 0; i < 4 && (await slot.AllTextContentsAsync()).SingleOrDefault() != "Drop here, position 3 of 3"; i++)
            {
                var box = (await target.BoundingBoxAsync())!;
                await page.Mouse.MoveAsync(box.X + box.Width / 2, box.Y + box.Height / 2, new() { Steps = 6 });
                await Assertions.Expect(slot).ToHaveCountAsync(1);
            }

            await Assertions.Expect(slot).ToHaveTextAsync("Drop here, position 3 of 3");
            // No insert point while dragging
            await Assertions.Expect(list.Locator("button.block-drop-zone")).ToHaveCountAsync(0);
            var slotBox = (await slot.BoundingBoxAsync())!;
            Assert.InRange(slotBox.Height, 55, 57);
            await page.Mouse.MoveAsync(slotBox.X + slotBox.Width / 2, slotBox.Y + slotBox.Height / 2, new() { Steps = 4 });
            await page.Mouse.UpAsync();
            await Assertions.Expect(Labels(list)).ToHaveTextAsync(["Bravo", "Charlie", "Alpha"]);
            await Assertions.Expect(list.Locator(".block-drop-slot")).ToHaveCountAsync(0);
            await Assertions.Expect(list.Locator(".block-list-item.is-dragsource")).ToHaveCountAsync(0);
            await Assertions.Expect(list.Locator("[role=status][aria-live=polite]")).ToHaveTextAsync("Alpha moved to position 3 of 3");

            // Insert between Bravo and Charlie: "Add here" shows on hover, named for the block it comes before
            var insert = list.GetByRole(AriaRole.Button, new() { Name = "Add a block before Charlie" });
            await insert.HoverAsync();
            await Assertions.Expect(insert.Locator(".block-drop-zone-pill")).ToHaveCSSAsync("opacity", "1");
            await Assertions.Expect(insert.Locator(".block-drop-zone-pill")).ToHaveTextAsync(new System.Text.RegularExpressions.Regex("Add here$"));
            await insert.ClickAsync();
            await SavePanelAsync(page, "In between");
            // Named by the place it went to (it counted the list plus one)
            await Assertions.Expect(Labels(list)).ToHaveTextAsync(["Bravo", "Block two", "Charlie", "Alpha"]);

            await SavePageAsync(page);
            var stored = Ids(await made.ValueAsync("sections"));
            Assert.Equal([blocks[1].Id, stored[1], blocks[2].Id, blocks[0].Id], stored);
            Assert.Equal("In between", await TextOfAsync(stored[1]));
        });
    }

    [Fact]
    public async Task Collapse_all_then_expand_one_keeps_order()
    {
        await WithBlockPageAsync("R4.5 collapse", ["Alpha", "Bravo", "Charlie"], async (page, made, _) =>
        {
            var list = page.Locator(".block-list-editor");
            var bulk = list.Locator(".block-list-bulk");
            var bodies = list.Locator(".block-list-item-body");
            await Assertions.Expect(Rows(list)).ToHaveCountAsync(3);
            var before = await made.ValueAsync("sections");

            // Every row starts closed; the one toggle says Expand all
            await Assertions.Expect(bodies).ToHaveCountAsync(0);
            await Assertions.Expect(bulk).ToHaveTextAsync(new System.Text.RegularExpressions.Regex("Expand all$"));
            await bulk.ClickAsync();
            await Assertions.Expect(bodies).ToHaveCountAsync(3);
            await Assertions.Expect(list.Locator(".block-list-item-preview .block-preview")).ToHaveCountAsync(3);
            await Assertions.Expect(bulk).ToHaveTextAsync(new System.Text.RegularExpressions.Regex("Collapse all$"));

            await bulk.ClickAsync();
            await Assertions.Expect(bodies).ToHaveCountAsync(0);

            // Open the second one only: its preview under it, the order as it was, the toggle now Collapse all
            var toggle = Row(list, "Bravo").GetByRole(AriaRole.Button, new() { Name = "Expand Bravo" });
            await toggle.ClickAsync();
            await Assertions.Expect(bodies).ToHaveCountAsync(1);
            await Assertions.Expect(Row(list, "Bravo").Locator(".block-list-item-body")).ToHaveCountAsync(1);
            await Assertions.Expect(Row(list, "Bravo").GetByRole(AriaRole.Button, new() { Name = "Collapse Bravo" }))
                .ToHaveAttributeAsync("aria-expanded", "true");
            await Assertions.Expect(Labels(list)).ToHaveTextAsync(["Alpha", "Bravo", "Charlie"]);
            await Assertions.Expect(bulk).ToHaveTextAsync(new System.Text.RegularExpressions.Regex("Collapse all$"));

            // Opening and closing changed nothing: no unsaved changes, and nothing is kept for the next visit
            await Assertions.Expect(page.Locator(".zauber-ws-head").GetByText("Unsaved changes")).ToHaveCountAsync(0);
            await RecycleBinPageTests.AssertNoAxeViolationsAsync(page);
            await page.ReloadAsync();
            list = page.Locator(".block-list-editor");
            await Assertions.Expect(Rows(list)).ToHaveCountAsync(3);
            await Assertions.Expect(list.Locator(".block-list-item-body")).ToHaveCountAsync(0);
            Assert.Equal(before, await made.ValueAsync("sections"));
        });
    }

    [Fact]
    public async Task Row_menu_move_and_delete()
    {
        await WithBlockPageAsync("R4.15 menu", ["Alpha", "Bravo", "Charlie"], async (page, made, blocks) =>
        {
            var list = page.Locator(".block-list-editor");
            await Assertions.Expect(Rows(list)).ToHaveCountAsync(3);

            // From the keyboard: Tab to Alpha's ⋮, Enter opens its menu (no Move up on the first), ↓ Enter moves it down
            var more = Row(list, "Alpha").GetByRole(AriaRole.Button, new() { Name = "Actions for Alpha" });
            await more.FocusAsync();
            await page.Keyboard.PressAsync("Enter");
            await Assertions.Expect(more).ToHaveAttributeAsync("aria-expanded", "true");
            var menu = page.Locator(".rz-context-menu .zauber-action-menu");
            await Assertions.Expect(menu.Locator(".rz-navigation-item-text")).ToHaveTextAsync(["Edit", "Copy to clipboard", "Move down", "Delete…"]);
            await Assertions.Expect(menu.Locator("[role=separator]")).ToHaveCountAsync(2);
            Assert.Contains("zauber-menu-item--danger",
                await menu.Locator(".rz-navigation-item", new() { HasText = "Delete…" }).GetAttributeAsync("class") ?? "");
            // Once Radzen's popup has finished showing (it fades in), as the recycle bin's tests wait
            await page.WaitForFunctionAsync(
                "() => !document.querySelector('.rz-context-menu')?.closest('.rz-tooltip, [id]')?.getAnimations({ subtree: true }).some(a => a.playState === 'running')");
            await page.WaitForTimeoutAsync(300);
            await RecycleBinPageTests.AssertNoAxeViolationsAsync(page);
            await menu.Locator(".rz-navigation-item", new() { HasText = "Move down" }).ClickAsync();
            await Assertions.Expect(Labels(list)).ToHaveTextAsync(["Bravo", "Alpha", "Charlie"]);
            // The focus is back on the moved block's ⋮, in its new place
            await Assertions.Expect(Row(list, "Alpha").GetByRole(AriaRole.Button, new() { Name = "Actions for Alpha" })).ToBeFocusedAsync();

            // Alt+↓ moves it again from there; the last one has no Move down
            await page.Keyboard.PressAsync("Alt+ArrowDown");
            await Assertions.Expect(Labels(list)).ToHaveTextAsync(["Bravo", "Charlie", "Alpha"]);
            await Assertions.Expect(Row(list, "Alpha").GetByRole(AriaRole.Button, new() { Name = "Actions for Alpha" })).ToBeFocusedAsync();

            // Delete… from the menu: the confirm, then the block is gone and the focus on the one before it
            var confirm = await DeleteAsync(page, list, "Alpha");
            await confirm.Locator(".zauber-dlg-btns button").Nth(1).ClickAsync();
            await confirm.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
            await Assertions.Expect(Labels(list)).ToHaveTextAsync(["Bravo", "Charlie"]);
            await Assertions.Expect(Row(list, "Charlie").GetByRole(AriaRole.Button, new() { Name = "Edit Charlie" })).ToBeFocusedAsync();

            // The handle in the browser: Space lifts, ↓ moves (the page does not scroll), Space drops and does not lift
            // again, the focus stays on the handle
            var handle = Row(list, "Bravo").Locator(".block-list-item-handle");
            await handle.FocusAsync();
            await page.Keyboard.PressAsync("Space");
            await Assertions.Expect(handle).ToHaveAttributeAsync("aria-pressed", "true");
            var scrolled = await page.EvaluateAsync<double>("() => document.getElementById('main')?.scrollTop ?? 0");
            await page.Keyboard.PressAsync("ArrowDown");
            await Assertions.Expect(Labels(list)).ToHaveTextAsync(["Charlie", "Bravo"]);
            Assert.Equal(scrolled, await page.EvaluateAsync<double>("() => document.getElementById('main')?.scrollTop ?? 0"));
            await page.Keyboard.PressAsync("Space");
            await Assertions.Expect(Row(list, "Bravo").Locator(".block-list-item-handle")).ToHaveAttributeAsync("aria-pressed", "false");
            await Assertions.Expect(Row(list, "Bravo").Locator(".block-list-item-handle")).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Space");
            await Assertions.Expect(Row(list, "Bravo").Locator(".block-list-item-handle")).ToHaveAttributeAsync("aria-pressed", "true");
            await page.Keyboard.PressAsync("ArrowUp");
            await Assertions.Expect(Labels(list)).ToHaveTextAsync(["Bravo", "Charlie"]);
            await page.Keyboard.PressAsync("Escape");
            await Assertions.Expect(Labels(list)).ToHaveTextAsync(["Charlie", "Bravo"]);
            await Assertions.Expect(Row(list, "Bravo").Locator(".block-list-item-handle")).ToHaveAttributeAsync("aria-pressed", "false");
            await page.Keyboard.PressAsync("Alt+ArrowUp");
            await Assertions.Expect(Labels(list)).ToHaveTextAsync(["Bravo", "Charlie"]);

            // The Delete key on a row's button asks too; Cancel keeps it
            await Row(list, "Bravo").GetByRole(AriaRole.Button, new() { Name = "Edit Bravo" }).FocusAsync();
            await page.Keyboard.PressAsync("Delete");
            confirm = page.Locator(".rz-dialog.zauber-dlg");
            await Assertions.Expect(confirm.Locator("h2")).ToHaveTextAsync("Delete 'Bravo'?");
            await page.Keyboard.PressAsync("Escape");
            await confirm.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
            await Assertions.Expect(Labels(list)).ToHaveTextAsync(["Bravo", "Charlie"]);

            await SavePageAsync(page);
            Assert.Equal([blocks[1].Id, blocks[2].Id], Ids(await made.ValueAsync("sections")));
        });
    }

    // ZA-1571: Custom Stylesheets render inside an open shadow root without leaking into the admin UI, editing an
    // expanded block updates the shadow root in place without unmounting the host or re-fetching its <link>, and
    // ExpandPreviewsByDefault opens existing and newly added blocks automatically.
    [Fact]
    public async Task Custom_stylesheets_render_in_shadow_dom_and_live_edits_preserve_shadow_root()
    {
        var cssDir = Path.Combine(site.Root, "wwwroot", "css");
        Directory.CreateDirectory(cssDir);
        var cssFile = Path.Combine(cssDir, "e2e-block-preview.css");
        await File.WriteAllTextAsync(cssFile,
            ".e2e-styled-card { border-left: 6px solid rgb(59, 85, 230); padding: 8px; }\n" +
            "body, .zauber-ws-head { border-left: 19px solid rgb(200, 0, 0); }\n",
            TestContext.Current.CancellationToken);

        var elementType = await site.Data.AsAdministratorAsync(async sp =>
        {
            var content = sp.GetRequiredService<IContentService>();
            var tab = new ZauberCMS.Core.Shared.Models.Tab { Name = "Content", SortOrder = 1 };
            var tabs = new ZauberCMS.Core.Content.Models.ContentType().Tabs;
            tabs.Insert(0, tab);
            var editor = new TextAreaProperty();
            var type = new ZauberCMS.Core.Content.Models.ContentType
            {
                Name = "Styled text block",
                Alias = TestShadowTextBlockPreview.Alias,
                Icon = "notes",
                IsElementType = true,
                Tabs = tabs,
                ContentProperties =
                [
                    new ZauberCMS.Core.Shared.Models.PropertyType
                    {
                        Name = "Text",
                        Alias = "text",
                        TabId = tab.Id,
                        TabAlias = tab.Alias,
                        SortOrder = 1,
                        Component = editor.GetType().FullName!,
                        ComponentAlias = editor.Alias
                    }
                ]
            };
            var saved = await content.SaveContentTypeAsync(new SaveContentTypeParameters { ContentType = type });
            if (!saved.Success || saved.Entity == null)
            {
                throw new InvalidOperationException(string.Join("; ", saved.Messages.Select(m => m.Message)));
            }

            return saved.Entity;
        });

        try
        {
            await WithBlockPageAsync("ZA-1571 shadow preview", ["Alpha", "Bravo"], async (page, _, _) =>
            {
                var list = page.Locator(".block-list-editor");
                var bulk = list.Locator(".block-list-bulk");

                // 1. ExpandPreviewsByDefault opens every row immediately without marking the page dirty
                await Assertions.Expect(list.Locator(".block-list-item-body")).ToHaveCountAsync(2);
                await Assertions.Expect(bulk).ToHaveTextAsync(new System.Text.RegularExpressions.Regex("Collapse all$"));
                await Assertions.Expect(page.Locator(".zauber-ws-head").GetByText("Unsaved changes")).ToHaveCountAsync(0);

                // 2. Shadow root renders the custom IContentBlockPreview HTML with custom CSS applied and zero leak outside
                await page.WaitForFunctionAsync("""
                    () => {
                        const host = document.querySelector(".block-list-item[aria-label='Alpha'] .block-preview");
                        const card = host?.shadowRoot?.querySelector(".e2e-styled-card");
                        if (!card) return false;
                        const style = getComputedStyle(card);
                        return card.textContent.includes("Alpha text") &&
                            style.borderLeftWidth === "6px" &&
                            style.borderLeftColor === "rgb(59, 85, 230)";
                    }
                    """);
                var leaked = await page.EvaluateAsync<string>(
                    "() => getComputedStyle(document.querySelector('.zauber-ws-head')).borderLeftWidth");
                Assert.NotEqual("19px", leaked);

                // 3. Stamp DOM identity markers on the host, its shadowRoot, and its <link> before editing Alpha
                var stamped = await page.EvaluateAsync<bool>("""
                    () => {
                        const host = document.querySelector(".block-list-item[aria-label='Alpha'] .block-preview");
                        const link = host?.shadowRoot?.querySelector("link[rel='stylesheet']");
                        if (!host || !host.shadowRoot || !link) return false;
                        host.__zauberHostMarker = "keep-host";
                        host.shadowRoot.__zauberRootMarker = "keep-root";
                        link.__zauberLinkMarker = "keep-link";
                        return link.getAttribute("href") === "/css/e2e-block-preview.css";
                    }
                    """);
                Assert.True(stamped, "Expected Alpha's shadowRoot and stylesheet <link> to exist before edit.");

                // Edit Alpha and click Done: shadowRoot text updates in place with the exact same host, shadowRoot, and <link>
                await Row(list, "Alpha").GetByRole(AriaRole.Button, new() { Name = "Edit Alpha" }).ClickAsync();
                await SavePanelAsync(page, "Alpha live shadow edit");

                await page.WaitForFunctionAsync("""
                    () => {
                        const host = document.querySelector(".block-list-item[aria-label='Alpha'] .block-preview");
                        const card = host?.shadowRoot?.querySelector(".e2e-styled-card");
                        return !!card && card.textContent.includes("Alpha live shadow edit");
                    }
                    """);
                var preserved = await page.EvaluateAsync<bool>("""
                    () => {
                        const host = document.querySelector(".block-list-item[aria-label='Alpha'] .block-preview");
                        const link = host?.shadowRoot?.querySelector("link[rel='stylesheet']");
                        return host?.__zauberHostMarker === "keep-host" &&
                            host?.shadowRoot?.__zauberRootMarker === "keep-root" &&
                            link?.__zauberLinkMarker === "keep-link";
                    }
                    """);
                Assert.True(preserved, "Editing an expanded block unmounted BlockPreview or recreated its shadowRoot/<link>.");

                // 4. Collapse Bravo, then add a new block: Bravo stays collapsed while the newly added block opens expanded with CSS
                await Row(list, "Bravo").GetByRole(AriaRole.Button, new() { Name = "Collapse Bravo" }).ClickAsync();
                await Assertions.Expect(list.Locator(".block-list-item-body")).ToHaveCountAsync(1);
                await Assertions.Expect(Row(list, "Bravo").Locator(".block-list-item-body")).ToHaveCountAsync(0);

                await list.GetByRole(AriaRole.Button, new() { Name = "Add Styled text block", Exact = true }).ClickAsync();
                await SavePanelAsync(page, "Gamma shadow text");
                await Assertions.Expect(list.Locator(".block-list-item-body")).ToHaveCountAsync(2);
                await Assertions.Expect(Row(list, "Bravo").Locator(".block-list-item-body")).ToHaveCountAsync(0);
                await page.WaitForFunctionAsync("""
                    () => {
                        const host = document.querySelector(".block-list-item[aria-label='Block three'] .block-preview");
                        const card = host?.shadowRoot?.querySelector(".e2e-styled-card");
                        return !!card && card.textContent.includes("Gamma shadow text") &&
                            getComputedStyle(card).borderLeftWidth === "6px";
                    }
                    """);

                // 5. Save and reload: all 3 blocks open expanded again with saved content in their shadow roots
                await SavePageAsync(page);
                await Assertions.Expect(list.Locator(".block-list-item-body")).ToHaveCountAsync(3);

                // Axe WCAG 2.2 AA check with shadow-root previews expanded
                await RecycleBinPageTests.AssertNoAxeViolationsAsync(page);

                await page.ReloadAsync();
                await page.Locator(".block-list-editor").WaitForAsync();
                await Assertions.Expect(page.Locator(".block-list-editor .block-list-item-body")).ToHaveCountAsync(3);
                await page.WaitForFunctionAsync("""
                    () => {
                        const alpha = document.querySelector(".block-list-item[aria-label='Alpha'] .block-preview")
                            ?.shadowRoot?.querySelector(".e2e-styled-card")?.textContent ?? "";
                        const gamma = document.querySelector(".block-list-item[aria-label='Block three'] .block-preview")
                            ?.shadowRoot?.querySelector(".e2e-styled-card")?.textContent ?? "";
                        return alpha.includes("Alpha live shadow edit") && gamma.includes("Gamma shadow text");
                    }
                    """);
            },
            configure: s =>
            {
                s.Stylesheets = ["/css/e2e-block-preview.css"];
                s.ExpandPreviewsByDefault = true;
            },
            elementTypeAlias: TestShadowTextBlockPreview.Alias);
        }
        finally
        {
            await site.Data.AsAdministratorAsync(async sp =>
                await sp.GetRequiredService<IContentService>().DeleteContentTypeAsync(
                    new DeleteContentTypeParameters { ContentTypeId = elementType.Id }));
            if (File.Exists(cssFile))
            {
                File.Delete(cssFile);
            }
        }
    }

    // ---- helpers ----

    private static ILocator Rows(ILocator list) => list.Locator(".block-list-item");

    private static ILocator Labels(ILocator list) => list.Locator(".block-list-item-name");

    private static ILocator Row(ILocator list, string label) => list.Locator($".block-list-item[aria-label='{label}']");

    /// <summary>Opens the row's ⋮ menu, checks its items and chooses one.</summary>
    private static async Task ChooseAsync(IPage page, ILocator list, string label, string item, string[] items)
    {
        var row = Row(list, label);
        await row.HoverAsync();
        await row.GetByRole(AriaRole.Button, new() { Name = $"Actions for {label}" }).ClickAsync();
        var menu = page.Locator(".rz-context-menu .zauber-action-menu");
        await Assertions.Expect(menu.Locator(".rz-navigation-item-text")).ToHaveTextAsync(items);
        await menu.Locator(".rz-navigation-item", new() { HasText = item }).ClickAsync();
        await menu.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Hidden });
    }

    /// <summary>Chooses Delete… from the row's menu and returns the confirm, checked: its title and buttons.</summary>
    private static async Task<ILocator> DeleteAsync(IPage page, ILocator list, string label)
    {
        var row = Row(list, label);
        await row.HoverAsync();
        await row.GetByRole(AriaRole.Button, new() { Name = $"Actions for {label}" }).ClickAsync();
        await page.Locator(".rz-context-menu .zauber-action-menu .rz-navigation-item", new() { HasText = "Delete…" }).ClickAsync();
        var confirm = page.Locator(".rz-dialog.zauber-dlg");
        await confirm.WaitForAsync();
        Assert.Equal($"Delete '{label}'?", (await confirm.Locator("h2").InnerTextAsync()).Trim());
        var buttons = confirm.Locator(".zauber-dlg-btns button");
        Assert.Equal(["Cancel", "Delete"], (await buttons.AllInnerTextsAsync()).Select(t => t.Trim()).ToList());
        Assert.Contains("rz-danger", await buttons.Nth(1).GetAttributeAsync("class") ?? "");
        await Assertions.Expect(buttons.Nth(0)).ToBeFocusedAsync();
        return confirm;
    }

    /// <summary>The block panel open on top: types the Text block's value and saves the panel into the page.</summary>
    private static async Task SavePanelAsync(IPage page, string text)
    {
        var panel = page.Locator(Panels).Last;
        await panel.Locator("textarea").First.WaitForAsync();
        await AdminPage.WaitForLoadedAsync(page);
        await panel.Locator("textarea").First.FillAsync(text);
        await panel.Locator(".zauber-footer-actions").GetByRole(AriaRole.Button, new() { Name = "Done", Exact = true }).ClickAsync();
        await Assertions.Expect(page.Locator(Panels)).ToHaveCountAsync(0);
    }

    private static async Task SavePageAsync(IPage page)
    {
        var footer = page.Locator(".zauber-footer-actions").Last;
        await footer.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
        await Assertions.Expect(page.Locator(".zauber-toasts > .zauber-toast.ok")).ToHaveCountAsync(1);
        await AdminPage.AssertNoErrorAsync(page);
    }

    private static List<Guid> Ids(string? value) => JsonSerializer.Deserialize<List<Guid>>(value ?? "[]") ?? [];

    // A block's text as the editor shows it: its draft's when the page's Save gave it one (the page is published)
    private Task<string?> TextOfAsync(Guid blockId) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            var block = await sp.GetRequiredService<IContentService>().GetContentAsync(new GetContentParameters
            {
                Id = blockId, IncludeUnpublished = true, IncludeUnpublishedContent = true, Cached = false
            });
            if (block?.UnpublishedContent != null)
            {
                block = block.UnpublishedContent.JsonContent.MapBlockDraftTo(block);
            }

            return block?.PropertyData.FirstOrDefault(p => p.Alias == "text")?.Value;
        });

    /// <summary>
    /// Makes the test's page: one block list of the sample's Text blocks, holding a published block for each name, and
    /// opens its editor at 1440 x 900; removes the page and its type when done.
    /// </summary>
    private async Task WithBlockPageAsync(string name, string[] blockNames,
        Func<IPage, EditorTestPage, List<ContentItem>, Task> test,
        Action<BlockListEditorSettingsModel>? configure = null,
        string elementTypeAlias = "textBlock")
    {
        var textBlock = await site.Data.AsAdministratorAsync(async sp =>
            (await sp.GetRequiredService<IContentService>().QueryContentTypesAsync(new QueryContentTypesParameters
            {
                OnlyElementTypes = true, AmountPerPage = 300
            })).Items.Single(t => t.Alias == elementTypeAlias));
        var settingsModel = new BlockListEditorSettingsModel { AllowedElementTypeIds = [textBlock.Id] };
        configure?.Invoke(settingsModel);
        var settings = JsonSerializer.Serialize(settingsModel);
        var made = await EditorTestPage.CreateAsync(site, name,
            new EditorTestProperty("Sections", "sections", new BlockListEditorProperty(), Settings: settings));
        IBrowserContext? context = null;
        var passed = false;
        try
        {
            var blocks = await site.Data.AsAdministratorAsync(async sp =>
            {
                var content = sp.GetRequiredService<IContentService>();
                var pageItem = await content.GetContentAsync(new GetContentParameters
                {
                    Id = made.PageId, IncludeUnpublished = true, Cached = false
                }) ?? throw new InvalidOperationException("The test's page is gone.");
                var textProperty = textBlock.ContentProperties.Single(p => p.Alias == "text");
                var newBlocks = blockNames.Select(n =>
                {
                    var block = new ContentItem
                    {
                        Name = n, ContentTypeId = textBlock.Id, ContentTypeAlias = textBlock.Alias, IsNestedContent = true,
                        Published = true
                    };
                    block.PropertyData.Add(new ContentPropertyValue
                    {
                        ContentId = block.Id, Alias = "text", ContentTypePropertyId = textProperty.Id, Value = n + " text"
                    });
                    return block;
                }).ToList();
                var pageType = await content.GetContentTypeAsync(new GetContentTypeParameters { Id = made.TypeId })
                               ?? throw new InvalidOperationException("The test's type is gone.");
                var sectionsProperty = pageType.ContentProperties.Single(p => p.Alias == "sections");
                pageItem.PropertyData.RemoveAll(p => p.Alias == "sections");
                pageItem.PropertyData.Add(new ContentPropertyValue
                {
                    ContentId = pageItem.Id, Alias = "sections", ContentTypePropertyId = sectionsProperty.Id,
                    Value = JsonSerializer.Serialize(newBlocks.Select(b => b.Id))
                });
                pageItem.InvalidateContentValuesCache();
                var saved = await content.SaveContentAsync(new SaveContentParameters { Content = pageItem, Blocks = newBlocks });
                if (!saved.Success)
                {
                    throw new InvalidOperationException(string.Join("; ", saved.Messages.Select(m => m.Message)));
                }

                return newBlocks;
            });

            context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            // A page left with unsaved changes asks before it unloads: leave
            page.Dialog += (_, dialog) => _ = dialog.AcceptAsync();
            await AdminPage.GotoAsync(page, made.EditorUrl);
            await page.Locator("input.zauber-name-field").WaitForAsync();
            await page.Locator(".block-list-editor").WaitForAsync();
            await AdminPage.WaitForLoadedAsync(page);
            await test(page, made, blocks);
            await AdminPage.AssertNoErrorAsync(page);
            passed = true;
        }
        finally
        {
            var left = await made.RemoveAsync();
            if (context != null)
            {
                await context.DisposeAsync();
            }

            Assert.True(!passed || left.Count == 0, "The test's data was not all removed: " + string.Join("; ", left));
        }
    }
}

/// <summary>
/// A custom <see cref="ZauberCMS.Core.Content.Interfaces.IContentBlockPreview"/> discovered from the test site's
/// assembly for <see cref="BlockListTests.Custom_stylesheets_render_in_shadow_dom_and_live_edits_preserve_shadow_root"/>.
/// Uses a dedicated element-type alias so no other test is affected.
/// </summary>
public sealed class TestShadowTextBlockPreview : Microsoft.AspNetCore.Components.ComponentBase,
    ZauberCMS.Core.Content.Interfaces.IContentBlockPreview
{
    public const string Alias = "e2eShadowTextBlock";

    public string ContentTypeAlias => Alias;

    [Microsoft.AspNetCore.Components.Parameter] public ContentItem? Content { get; set; }
    [Microsoft.AspNetCore.Components.Parameter] public ZauberCMS.Core.Content.Models.ContentType? ContentType { get; set; }

    protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "e2e-styled-card");
        builder.AddContent(2, Content?.PropertyData.FirstOrDefault(p => p.Alias == "text")?.Value ?? Content?.Name);
        builder.CloseElement();
    }
}
