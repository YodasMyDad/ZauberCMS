using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;

namespace ZauberCMS.Admin.E2E.Structure;

/// <summary>
/// The P5 review's Structure flow findings the browser shows (lane p5f): Import brings in the type alone, and says
/// the file's pages were left out (ZA-1280, RV-450); a second copy of a type is numbered, so it saves (ZA-1285).
/// </summary>
public partial class TypeFlowsTests
{
    // ZA-1280 (High): the panel imported the file's pages too, published as the file said, and never said so
    [Fact]
    public async Task ZA1280_import_brings_in_the_type_alone_and_says_the_pages_were_left_out()
    {
        var suffix = Suffix();
        var package = new ContentTypePackage
        {
            Type = new ContentTypeExport { Name = $"Flow promo {suffix}", Alias = $"flowPromo{suffix}", Icon = "event", AllowAtRoot = true },
            RootContents =
            [
                new ContentExport
                {
                    Name = $"Promo {suffix}", Url = $"/promo-{suffix}", Published = true,
                    Children = [new ContentExport { Name = $"Promo child {suffix}", Published = true }]
                }
            ]
        };
        Guid? imported = null;
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            await AdminPage.GotoAsync(page, "/admin/structure");
            var panel = await OpenImportAsync(page, "Content types");
            await panel.Locator("input[type=file]").SetInputFilesAsync(new FilePayload
            {
                Name = "promo.json", MimeType = "application/json", Buffer = JsonSerializer.SerializeToUtf8Bytes(package)
            });
            await panel.GetByRole(AriaRole.Button, new() { Name = "Import", Exact = true }).ClickAsync();

            // The type, and the report says what was left out (t36-f's notice)
            var report = panel.Locator(".zauber-alert-warning");
            await Assertions.Expect(report.Locator("li")).ToHaveTextAsync(["The file's 2 pages weren't imported: an import brings in the type alone."]);
            var stored = await TypeByAliasAsync(package.Type.Alias);
            imported = stored.Id;
            var pages = await site.Data.AsAdministratorAsync(async sp => (await sp.GetRequiredService<IContentService>()
                .QueryContentAsync(new QueryContentParameters { ContentTypeId = stored.Id, IncludeUnpublished = true, IncludeDeleted = true })).Items.Count());
            Assert.Equal(0, pages);
            await panel.Locator(".zauber-footer-actions button").ClickAsync();
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            if (imported is { } id)
            {
                await DeleteTypesAsync(id);
            }
        }
    }

    // ZA-1285: a copy's alias was "copyOfArticle" every time, so the second copy of one type was refused on save
    [Fact]
    public async Task ZA1285_a_second_copy_of_a_type_is_numbered_and_saves()
    {
        var suffix = Suffix();
        var original = await SaveTypeAsync(new ContentType { Name = $"Flow twice {suffix}", Alias = $"flowTwice{suffix}", Icon = "article" });
        var copies = new List<Guid>();
        try
        {
            await using var context = await site.NewContextAsync(1440, 900);
            var page = await context.NewPageAsync();
            foreach (var expected in new[] { $"Copy of {original.Name}", $"Copy of {original.Name} (2)" })
            {
                await AdminPage.GotoAsync(page, $"/admin/structure/copycontentype/{original.Id}");
                await page.Locator(NameBox).WaitForAsync();
                await AdminPage.WaitForLoadedAsync(page);
                await Assertions.Expect(page.Locator(NameBox)).ToHaveValueAsync(expected);
                await Assertions.Expect(page.Locator(AliasText)).ToHaveTextAsync(Alias(expected));

                await page.Locator("[data-zauber-save]").ClickAsync();
                await AdminPage.WaitForUrlAsync(page, url => url.Contains("/admin/structure/updatecontentype/", StringComparison.OrdinalIgnoreCase));
                copies.Add(Guid.Parse(page.Url[(page.Url.LastIndexOf('/') + 1)..]));
                Assert.Equal(Alias(expected), (await GetTypeAsync(copies[^1]))!.Alias);
            }

            Assert.Equal($"copyOfFlowTwice{suffix}2", Alias($"Copy of {original.Name} (2)"), ignoreCase: true);
            await AdminPage.AssertNoErrorAsync(page);
        }
        finally
        {
            await DeleteTypesAsync([.. copies, original.Id]);
        }
    }
}
