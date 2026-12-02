using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Admin.E2E.Workspace;

/// <summary>One property of an <see cref="EditorTestPage"/>'s type: its editor, the editor's settings and the page's value.</summary>
public sealed record EditorTestProperty(
    string Name, string Alias, IContentProperty Editor, string? Settings = null, string? Value = null, bool Required = false);

/// <summary>
/// A test's own content type holding the property editors it tries, and a published page of it under Legal (the node
/// the snapshot screens leave closed), so the sample site's types and pages stay as they are. A test that makes one
/// adds a page, so it runs in <see cref="Trees.TreeDataChangesCollection"/>; it removes both when it is done
/// (<see cref="RemoveAsync"/>), while its browser is still open (ZA-782: a deleted page's editor on a closed browser's
/// circuit logs the navigation's error in another test's window).
/// </summary>
public sealed class EditorTestPage
{
    private readonly AdminSite _site;

    private EditorTestPage(AdminSite site) => _site = site;

    /// <summary>The page's id.</summary>
    public Guid PageId { get; private set; }

    /// <summary>The type's id.</summary>
    public Guid TypeId { get; private set; }

    /// <summary>The page's editor address.</summary>
    public string EditorUrl => $"/admin/content/updatecontent/{PageId}";

    /// <summary>
    /// Makes the type (one "Content" tab with <paramref name="properties"/> in order) and its page named
    /// <paramref name="name"/>, published with each property's <see cref="EditorTestProperty.Value"/>.
    /// </summary>
    public static async Task<EditorTestPage> CreateAsync(AdminSite site, string name, params EditorTestProperty[] properties)
    {
        var made = new EditorTestPage(site);
        var tag = Guid.NewGuid().ToString("N")[..8];
        var tab = new Tab { Name = "Content", SortOrder = 1 };
        var tabs = new ContentType().Tabs;
        tabs.Insert(0, tab);
        var types = properties.Select((p, i) => new PropertyType
        {
            Name = p.Name,
            Alias = p.Alias,
            Component = p.Editor.GetType().FullName,
            ComponentAlias = p.Editor.Alias,
            TabId = tab.Id,
            TabAlias = tab.Alias,
            SortOrder = i + 1,
            Settings = p.Settings,
            IsRequired = p.Required,
            // As the type editor adds it (ContentTypeEditor.razor, AddProperty): the editor's own default (SEO's is on)
            FullWidth = p.Editor.FullWidth
        }).ToList();

        var type = await site.Data.AsAdministratorAsync(async sp => Ok(await sp.GetRequiredService<IContentService>()
            .SaveContentTypeAsync(new SaveContentTypeParameters
            {
                ContentType = new ContentType
                {
                    Name = $"{name} {tag}", Alias = $"editorTest{tag}", Icon = "edit_note",
                    ContentProperties = types, Tabs = tabs
                }
            }), "Type"));
        made.TypeId = type.Id;
        // Legal takes the sample's Content pages only, and a save refuses a page its parent's type doesn't allow (ZA-915)
        await site.Data.AllowUnderLegalAsync(type.Id);

        var content = new ContentItem
        {
            Name = name, ContentTypeId = type.Id, ContentTypeAlias = type.Alias, ParentId = site.Data.LegalId,
            Published = true
        };
        for (var i = 0; i < properties.Length; i++)
        {
            if (properties[i].Value is { } value)
            {
                content.PropertyData.Add(new ContentPropertyValue
                {
                    ContentId = content.Id, Alias = properties[i].Alias, ContentTypePropertyId = types[i].Id, Value = value
                });
            }
        }

        try
        {
            var saved = await site.Data.AsAdministratorAsync(async sp => Ok(await sp.GetRequiredService<IContentService>()
                .SaveContentAsync(new SaveContentParameters { Content = content, Blocks = [] }), "Page"));
            made.PageId = saved.Id;
        }
        catch
        {
            await made.RemoveAsync();
            throw;
        }

        return made;
    }

    /// <summary>The stored value of <paramref name="alias"/>: the saved draft's when there is one, else the page's.</summary>
    public async Task<string?> ValueAsync(string alias)
    {
        var page = await _site.Data.GetPageAsync(PageId) ?? throw new InvalidOperationException("The test's page is gone.");
        var values = page.UnpublishedContent?.JsonContent.ContentValues() is { Count: > 0 } draft ? draft : page.ContentValues();
        return values.TryGetValue(alias, out var value) ? value : null;
    }

    /// <summary>How many versions the page has: every save writes one (RV-248), so it counts the saves.</summary>
    public Task<int> VersionCountAsync() =>
        _site.Data.AsAdministratorAsync(async sp => (await sp.GetRequiredService<IContentVersioningService>()
            .GetContentVersionsAsync(new QueryContentVersionsParameters
            {
                ContentId = PageId, AmountPerPage = 1, IncludeSnapshots = false
            })).TotalItems);

    /// <summary>Deletes the page and then the type for good; returns what could not be removed.</summary>
    public Task<List<string>> RemoveAsync() =>
        _site.Data.AsAdministratorAsync(async sp =>
        {
            var left = new List<string>();
            var content = sp.GetRequiredService<IContentService>();
            if (PageId != Guid.Empty && !(await content.DeleteContentAsync(
                    new DeleteContentParameters { ContentId = PageId, MoveToRecycleBin = false })).Success)
            {
                left.Add("the page");
            }

            if (TypeId != Guid.Empty && !(await content.DeleteContentTypeAsync(
                    new DeleteContentTypeParameters { ContentTypeId = TypeId })).Success)
            {
                left.Add("the content type");
            }

            return left;
        });

    private static T Ok<T>(HandlerResult<T> result, string what) =>
        result.Success && result.Entity != null
            ? result.Entity
            : throw new InvalidOperationException($"{what}: {string.Join("; ", result.Messages.Select(m => m.Message))}");
}
