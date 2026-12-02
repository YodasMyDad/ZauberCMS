using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Admin.E2E.PropertySettings;

/// <summary>
/// A test's own content type for the type editor's panels (UI redesign R5.4, R5.5): one "Content" tab and the
/// properties given, made through the content service and deleted when the test is done. It has no pages, so it can
/// be deleted at once.
/// </summary>
internal static class SettingsTypes
{
    public static async Task<ContentType> MakeAsync(AdminSite site, string name, params (string Name, IContentProperty Editor, object? Settings)[] properties)
    {
        var tab = new Tab { Name = "Content", SortOrder = 1 };
        var tabs = new ContentType().Tabs;
        tabs.Insert(0, tab);
        var alias = "p5b" + Guid.NewGuid().ToString("N")[..10];
        var list = properties.Select((p, i) => new PropertyType
        {
            Name = p.Name,
            Alias = alias + i,
            Component = p.Editor.GetType().FullName,
            ComponentAlias = p.Editor.Alias,
            TabId = tab.Id,
            TabAlias = tab.Alias,
            SortOrder = i + 1,
            Settings = p.Settings == null ? string.Empty : JsonSerializer.Serialize(p.Settings, p.Settings.GetType())
        }).ToList();

        return await site.Data.AsAdministratorAsync(async sp =>
        {
            var saved = await sp.GetRequiredService<IContentService>().SaveContentTypeAsync(new SaveContentTypeParameters
            {
                ContentType = new ContentType { Name = name, Alias = alias, Icon = "tune", ContentProperties = list, Tabs = tabs }
            });
            return saved.Success && saved.Entity != null
                ? saved.Entity
                : throw new InvalidOperationException($"Type: {string.Join("; ", saved.Messages.Select(m => m.Message))}");
        });
    }

    /// <summary>The type as it is stored now.</summary>
    public static Task<ContentType?> GetAsync(AdminSite site, Guid id) =>
        site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IContentService>()
            .GetContentTypeAsync(new GetContentTypeParameters { Id = id }));

    public static Task DeleteAsync(AdminSite site, Guid id) =>
        site.Data.AsAdministratorAsync(async sp =>
        {
            await sp.GetRequiredService<IContentService>().DeleteContentTypeAsync(new DeleteContentTypeParameters { ContentTypeId = id });
            return true;
        });
}
