using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Membership.Parameters;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// R8.2 &amp; R8.3 Core query tests: <see cref="DataGridContentParameters.IncludeParent"/> and
/// <see cref="DataGridContentParameters.OnlyUnpublished"/> load parent/unpublished rows without loading
/// <see cref="Models.Content.PropertyData"/>; <see cref="QueryContentTypesParameters.IncludeLastUpdatedBy"/> and
/// <see cref="GetContentTypesOrderBy.NameDescending"/> power the Structure dashboard;
/// <see cref="GetRolesOrderBy.DateUpdated"/> / <see cref="GetRolesOrderBy.DateUpdatedDescending"/> power the Users
/// roles dashboard (ZA-1465, ZA-1469, ZA-1472).
/// </summary>
public class DashboardQueryTests : IAsyncLifetime
{
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private TestSite _site = null!;

    public async ValueTask InitializeAsync() =>
        _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetDataGridContent_IncludeParent_and_OnlyUnpublished_omit_PropertyData()
    {
        // ZA-1472: save a real property value, a published page with unpublished changes, and a soft-deleted draft
        // so the test genuinely proves PropertyData omission, both unpublished variants, and soft-delete exclusion.
        var bodyPropertyId = Guid.NewGuid();
        var tabId = Guid.NewGuid();
        ContentType type;
        using (var setupScope = _site.CreateScope())
        {
            var setupContent = setupScope.ServiceProvider.GetRequiredService<IContentService>();
            var typeSave = await setupContent.SaveContentTypeAsync(new SaveContentTypeParameters
            {
                ContentType = new ContentType
                {
                    Name = "Article",
                    Alias = "article",
                    AllowAtRoot = true,
                    Tabs = [new Tab { Id = tabId, Name = "Content", SortOrder = 0 }],
                    ContentProperties =
                    [
                        new PropertyType
                        {
                            Id = bodyPropertyId,
                            Name = "Body",
                            Alias = "body",
                            Component = "ZauberCMS.Textbox",
                            TabId = tabId
                        }
                    ]
                }
            }, Ct);
            Assert.True(typeSave.Success);
            type = typeSave.Entity!;
        }

        var parent = await _site.CreateContentAsync(type, "News");
        var publishedChild = await _site.CreateContentAsync(type, "Live story", parentId: parent.Id);

        using var scope = _site.CreateScope();
        var contentService = scope.ServiceProvider.GetRequiredService<IContentService>();

        // 1. Unpublished draft with a persisted ContentPropertyValue row
        var draftSave = await contentService.SaveContentAsync(new SaveContentParameters
        {
            Content = new Core.Content.Models.Content
            {
                Name = "Draft story",
                ContentTypeId = type.Id,
                ParentId = parent.Id,
                Published = false,
                PropertyData =
                [
                    new ContentPropertyValue
                    {
                        ContentTypePropertyId = bodyPropertyId,
                        Alias = "body",
                        Value = "Persisted body text"
                    }
                ]
            }
        }, Ct);
        Assert.True(draftSave.Success);
        var draftChild = draftSave.Entity!;

        // Prove the property value row really exists in the database
        var storedPropCount = await _site.QueryDatabaseAsync(db =>
            db.ContentPropertyValues.CountAsync(p => p.ContentId == draftChild.Id, Ct));
        Assert.Equal(1, storedPropCount);

        // 2. Published page with saved unpublished changes (UnpublishedContentId != null)
        var publishedWithChanges = await _site.CreateContentAsync(type, "Live with edits", parentId: parent.Id);
        var loadedForDraft = await contentService.GetContentAsync(new GetContentParameters
        {
            Id = publishedWithChanges.Id,
            IncludeUnpublished = true,
            Cached = false
        }, Ct);
        Assert.NotNull(loadedForDraft);
        loadedForDraft.Name = "Live with edits (pending)";
        var pendingSave = await contentService.SaveContentAsync(new SaveContentParameters
        {
            Content = loadedForDraft,
            SaveUnpublishedOnly = true
        }, Ct);
        Assert.True(pendingSave.Success, TestSite.Describe(pendingSave.Messages));
        var storedDraftId = await _site.QueryDatabaseAsync(db =>
            db.Contents.Where(c => c.Id == publishedWithChanges.Id).Select(c => c.UnpublishedContentId).SingleAsync(Ct));
        Assert.NotNull(storedDraftId);

        // 3. Soft-deleted draft (must be excluded)
        var recycledDraftSave = await contentService.SaveContentAsync(new SaveContentParameters
        {
            Content = new Core.Content.Models.Content
            {
                Name = "Recycled draft",
                ContentTypeId = type.Id,
                ParentId = parent.Id,
                Published = false
            }
        }, Ct);
        Assert.True(recycledDraftSave.Success);
        var recycledDraftId = recycledDraftSave.Entity!.Id;
        var deleteResult = await contentService.DeleteContentAsync(new DeleteContentParameters
        {
            ContentId = recycledDraftId,
            MoveToRecycleBin = true
        }, Ct);
        Assert.True(deleteResult.Success);

        var result = await contentService.GetDataGridContentAsync(new DataGridContentParameters
        {
            IncludeParent = true,
            OnlyUnpublished = true,
            Take = 50
        }, Ct);

        var row = Assert.Single(result.Items, x => x.Id == draftChild.Id);
        Assert.Contains(result.Items, x => x.Id == publishedWithChanges.Id);
        Assert.DoesNotContain(result.Items, x => x.Id == publishedChild.Id);
        Assert.DoesNotContain(result.Items, x => x.Id == recycledDraftId);
        Assert.NotNull(row.Parent);
        Assert.Equal("News", row.Parent.Name);
        Assert.Empty(row.PropertyData);
    }

    [Fact]
    public async Task ZA1469_GetDataGridContent_TakeZero_OnlyUnpublished_returns_exact_count_with_empty_items()
    {
        var type = await _site.CreateContentTypeAsync("count-article");
        var parent = await _site.CreateContentAsync(type, "Root");
        var publishedChild = await _site.CreateContentAsync(type, "Live", parentId: parent.Id);

        using var scope = _site.CreateScope();
        var contentService = scope.ServiceProvider.GetRequiredService<IContentService>();

        // 1. Unpublished draft (Published == false)
        var draft = await contentService.SaveContentAsync(new SaveContentParameters
        {
            Content = new Core.Content.Models.Content
            {
                Name = "Draft 1",
                ContentTypeId = type.Id,
                ParentId = parent.Id,
                Published = false
            }
        }, Ct);
        Assert.True(draft.Success);

        // 2. Published with saved unpublished changes (UnpublishedContentId != null)
        var withEdits = await _site.CreateContentAsync(type, "Edited", parentId: parent.Id);
        var loadedWithEdits = await contentService.GetContentAsync(new GetContentParameters
        {
            Id = withEdits.Id,
            IncludeUnpublished = true,
            Cached = false
        }, Ct);
        Assert.NotNull(loadedWithEdits);
        loadedWithEdits.Name = "Edited draft";
        var savedEdits = await contentService.SaveContentAsync(new SaveContentParameters
        {
            Content = loadedWithEdits,
            SaveUnpublishedOnly = true
        }, Ct);
        Assert.True(savedEdits.Success, TestSite.Describe(savedEdits.Messages));

        // 3. Soft-deleted draft (excluded)
        var deletedDraft = await contentService.SaveContentAsync(new SaveContentParameters
        {
            Content = new Core.Content.Models.Content
            {
                Name = "Deleted draft",
                ContentTypeId = type.Id,
                ParentId = parent.Id,
                Published = false
            }
        }, Ct);
        Assert.True(deletedDraft.Success);
        Assert.True((await contentService.DeleteContentAsync(new DeleteContentParameters
        {
            ContentId = deletedDraft.Entity!.Id,
            MoveToRecycleBin = true
        }, Ct)).Success);

        // 4. Nested content block (excluded)
        var elementType = await _site.CreateContentTypeAsync("block-elem", isElementType: true);
        var nestedBlock = await contentService.SaveContentAsync(new SaveContentParameters
        {
            Content = new Core.Content.Models.Content
            {
                Name = "Nested block",
                ContentTypeId = elementType.Id,
                IsNestedContent = true,
                Published = false
            }
        }, Ct);
        Assert.True(nestedBlock.Success);

        // Take = 0 short-circuits the items query and returns exact count with empty Items
        var countOnly = await contentService.GetDataGridContentAsync(new DataGridContentParameters
        {
            OnlyUnpublished = true,
            Take = 0
        }, Ct);
        Assert.Equal(2, countOnly.Count);
        Assert.Empty(countOnly.Items);
        Assert.NotEqual(Guid.Empty, publishedChild.Id);

        // Take < 0 also returns exact count with empty Items without throwing on SQL Server/PostgreSQL
        var negativeTake = await contentService.GetDataGridContentAsync(new DataGridContentParameters
        {
            OnlyUnpublished = true,
            Take = -1
        }, Ct);
        Assert.Equal(2, negativeTake.Count);
        Assert.Empty(negativeTake.Items);
    }

    [Fact]
    public async Task QueryContentTypes_IncludeLastUpdatedBy_and_NameDescending_work()
    {
        // ZA-1472: create types under an explicit persisted user and verify LastUpdatedBy is populated when requested
        // and omitted when IncludeLastUpdatedBy is false.
        var author = await _site.CreateUserAsync("structure-author");
        _site.SignIn(author);
        var alpha = await _site.CreateContentTypeAsync("AlphaType");
        var zeta = await _site.CreateContentTypeAsync("ZetaType");

        using var scope = _site.CreateScope();
        var contentService = scope.ServiceProvider.GetRequiredService<IContentService>();

        var withAuthor = await contentService.QueryContentTypesAsync(new QueryContentTypesParameters
        {
            IncludeElementTypes = true,
            IncludeCompositions = true,
            IncludeLastUpdatedBy = true,
            OrderBy = GetContentTypesOrderBy.NameDescending,
            AmountPerPage = 50
        }, Ct);

        var matched = withAuthor.Items.Where(x => x.Id == alpha.Id || x.Id == zeta.Id).ToList();
        Assert.Equal(["ZetaType", "AlphaType"], matched.Select(x => x.Name).ToList());
        Assert.All(matched, row =>
        {
            Assert.NotNull(row.LastUpdatedBy);
            Assert.Equal(author.Id, row.LastUpdatedBy.Id);
        });

        var withoutAuthor = await contentService.QueryContentTypesAsync(new QueryContentTypesParameters
        {
            IncludeElementTypes = true,
            IncludeCompositions = true,
            IncludeLastUpdatedBy = false,
            OrderBy = GetContentTypesOrderBy.NameDescending,
            AmountPerPage = 50
        }, Ct);

        var matchedWithout = withoutAuthor.Items.Where(x => x.Id == alpha.Id || x.Id == zeta.Id).ToList();
        Assert.Equal(2, matchedWithout.Count);
        Assert.All(matchedWithout, row => Assert.Null(row.LastUpdatedBy));
    }

    [Fact]
    public async Task ZA1465_QueryRoles_orders_by_DateUpdated_and_DateUpdatedDescending()
    {
        Role olderCreatedUpdatedLast;
        Role newerCreatedUpdatedFirst;
        using (var setupScope = _site.CreateScope())
        {
            var roleManager = setupScope.ServiceProvider.GetRequiredService<RoleManager<Role>>();
            var baseTime = new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);
            olderCreatedUpdatedLast = new Role
            {
                Name = "RoleOlderCreated",
                DateCreated = baseTime.AddHours(-2),
                DateUpdated = baseTime.AddHours(2)
            };
            newerCreatedUpdatedFirst = new Role
            {
                Name = "RoleNewerCreated",
                DateCreated = baseTime.AddHours(-1),
                DateUpdated = baseTime.AddHours(1)
            };
            Assert.True((await roleManager.CreateAsync(olderCreatedUpdatedLast)).Succeeded);
            Assert.True((await roleManager.CreateAsync(newerCreatedUpdatedFirst)).Succeeded);
        }

        using var scope = _site.CreateScope();
        var membershipService = scope.ServiceProvider.GetRequiredService<IMembershipService>();

        var desc = await membershipService.QueryRolesAsync(new QueryRolesParameters
        {
            Ids = [olderCreatedUpdatedLast.Id, newerCreatedUpdatedFirst.Id],
            OrderBy = GetRolesOrderBy.DateUpdatedDescending
        }, Ct);
        Assert.Equal([olderCreatedUpdatedLast.Id, newerCreatedUpdatedFirst.Id], desc.Items.Select(r => r.Id).ToList());

        var asc = await membershipService.QueryRolesAsync(new QueryRolesParameters
        {
            Ids = [olderCreatedUpdatedLast.Id, newerCreatedUpdatedFirst.Id],
            OrderBy = GetRolesOrderBy.DateUpdated
        }, Ct);
        Assert.Equal([newerCreatedUpdatedFirst.Id, olderCreatedUpdatedLast.Id], asc.Items.Select(r => r.Id).ToList());
    }
}

public class DashboardQueryTestsOnPostgreSql : DashboardQueryTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

public class DashboardQueryTestsOnSqlServer : DashboardQueryTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
