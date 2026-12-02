using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;

namespace ZauberCMS.Admin.E2E.Workspace;

/// <summary>
/// ZA-1341: the workspace footer's breadcrumb (guide §6.13, §6.14) marks its last crumb, the item open, as the current
/// page, once, on its label (<c>.rz-label[aria-current="page"]</c>, as the mock-ups draw it), which the theme draws in the
/// title colour at 500, on every workspace: a page, a content type, a media item, Global settings, a role and a user.
/// Before, the last crumb's own label was drawn without it (Radzen marked its <c>li</c>), at 400 in the secondary
/// colour; the type page's tree caption ("Content types") was marked too; the media item's crumb twice.
/// </summary>
public class FooterBreadcrumbTests(AdminSite site)
{
    [Fact]
    public async Task ZA1341_every_workspace_footer_marks_its_last_crumb_the_current_page()
    {
        string[] workspaces =
        [
            $"/admin/content/updatecontent/{site.Data.AboutId}",
            $"/admin/structure/updatecontentype/{site.Data.ContentPageTypeId}",
            $"/admin/media/updatemedia/{site.Data.HeroImageId}",
            "/admin/settings/globalsettings",
            $"/admin/users/editrole/{site.Data.EditorRoleId}",
            $"/admin/users/edit/{site.Data.EditorUserId}"
        ];
        var wrong = new List<string>();
        await using var context = await site.NewContextAsync(1440, 900);
        var page = await context.NewPageAsync();
        foreach (var path in workspaces)
        {
            await AdminPage.GotoAsync(page, path);
            await AdminPage.WaitForLoadedAsync(page);
            var crumbs = page.Locator(".zauber-footer-actions .rz-breadcrumb");
            await crumbs.WaitForAsync();
            var current = crumbs.Locator("[aria-current]");
            var label = crumbs.Locator(".rz-breadcrumb-item:last-child > .rz-label[aria-current=page]");
            var marked = await current.EvaluateAllAsync<string[]>("es => es.map(e => e.tagName + ' ' + e.textContent.trim())");
            if (marked.Length != 1 || await label.CountAsync() != 1)
            {
                wrong.Add($"{path}: marked {string.Join(", ", marked)}; {await label.CountAsync()} on the last crumb's label");
                continue;
            }

            var look = await label.EvaluateAsync<string[]>("e => [getComputedStyle(e).fontWeight, getComputedStyle(e).color]");
            var title = await page.EvaluateAsync<string>(
                "() => { const p = document.createElement('i'); p.style.color = 'var(--zauber-color-text-title)'; document.body.append(p); " +
                "const c = getComputedStyle(p).color; p.remove(); return c; }");
            if (look[0] != "500" || look[1] != title)
            {
                wrong.Add($"{path}: the current crumb drawn {look[0]} {look[1]} (500 {title})");
            }
        }

        Assert.True(wrong.Count == 0, "The last crumb is not the one current page:\n" + string.Join("\n", wrong));
    }
}
