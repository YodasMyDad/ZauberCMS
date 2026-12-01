using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E.Workspace;

/// <summary>
/// A content type's Reorder view (ZP-140, Roadmap D330): every tab and property in one list, each with its sort order.
/// </summary>
public class ContentTypeReorderTests(AdminSite site)
{
    // ZA-747: Enter in a sort order box sets the number; it must not send the page's form, which saves the whole type.
    // That was the view's script's, which comes an import and a round trip after Reorder draws it: Enter before it came
    // saved the type. The script is held here until after the key
    [Fact]
    public async Task ZA747_Enter_in_a_sort_order_box_before_the_view_s_script_came_does_not_save_the_type()
    {
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        // Leaving with the reordered tabs not saved: the page asks first
        page.Dialog += (_, dialog) => _ = dialog.AcceptAsync();
        var script = await HeldScript.HoldAsync(page, "/StructureSection/ContentTypeReorder.");
        try
        {
            await AdminPage.GotoAsync(page, $"/admin/structure/updatecontentype/{site.Data.ContentPageTypeId}");
            await AdminPage.WaitForLoadedAsync(page);
            await page.GetByRole(AriaRole.Button, new() { Name = "Reorder", Exact = true }).ClickAsync();
            var box = page.Locator(".zauber-reorder input[name^=\"contentTypeReorderTabSortOrder\"]").First;
            await box.WaitForAsync();

            await box.FillAsync("50");
            await box.PressAsync("Enter");
            await page.EvaluateAsync("() => new Promise(r => setTimeout(r, 1000))");

            // Not saved, still reordering, the number set (its tab moved last)
            Assert.Equal(0, await page.Locator(".rz-notification-item").Filter(new() { HasText = "Saved" }).CountAsync());
            await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = "Done reordering", Exact = true }))
                .ToBeVisibleAsync();
            await page.WaitForFunctionAsync(
                "() => [...document.querySelectorAll('.zauber-reorder input')].some(i => i.value === '50')");
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            script.Release();
        }
    }
}
