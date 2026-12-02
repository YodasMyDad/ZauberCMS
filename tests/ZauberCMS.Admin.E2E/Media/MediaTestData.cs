using Microsoft.AspNetCore.Components.Forms;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using SkiaSharp;
using ZauberCMS.Admin.E2E.Infrastructure;
using ZauberCMS.Core.Data;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Models;
using ZauberCMS.Core.Media.Parameters;
using MediaItem = ZauberCMS.Core.Media.Models.Media;

namespace ZauberCMS.Admin.E2E.Media;

/// <summary>
/// The media a Media test makes for itself (UI redesign P6): a folder at the top level with a name of its own, its items
/// made through the media service, and all of it deleted for good when the test is done, so no other test sees it.
/// </summary>
internal sealed class MediaTestData(AdminSite site) : IAsyncDisposable
{
    private readonly List<Guid> _tops = [];

    /// <summary>A short mark of this test's own, for names no other test has.</summary>
    public string Tag { get; } = Guid.NewGuid().ToString("N")[..6];

    public Task<MediaItem> FolderAsync(string name, Guid? parentId = null) => SaveAsync(new SaveMediaParameters
    {
        MediaToSave = new MediaItem { Name = name, MediaType = MediaType.Folder, ParentId = parentId },
        ParentFolderId = parentId
    }, parentId == null);

    public Task<MediaItem> ImageAsync(string name, Guid folderId, int width = 400, int height = 300) =>
        SaveAsync(new SaveMediaParameters { FileToSave = Png(name, width, height), ParentFolderId = folderId }, false);

    public Task<MediaItem> PdfAsync(string name, Guid folderId) =>
        SaveAsync(new SaveMediaParameters { FileToSave = SampleFiles.Pdf(name, name), ParentFolderId = folderId }, false);

    /// <summary>Sets when each item was last updated (and created), so an order by date is known.</summary>
    public Task DatedAsync(Guid mediaId, DateTime at) => site.Data.AsAdministratorAsync(async sp =>
    {
        await sp.GetRequiredService<IZauberDbContext>().Medias.Where(m => m.Id == mediaId)
            .ExecuteUpdateAsync(m => m.SetProperty(x => x.DateUpdated, at).SetProperty(x => x.DateCreated, at));
        return true;
    });

    public Task<MediaItem?> StoredAsync(Guid id) => site.Data.AsAdministratorAsync(sp =>
        sp.GetRequiredService<IMediaService>().GetMediaAsync(new GetMediaParameters { Id = id, IncludeDeleted = true }));

    public Task<List<MediaItem>> ChildrenAsync(Guid folderId) => site.Data.AsAdministratorAsync(async sp =>
        (await sp.GetRequiredService<IMediaService>().QueryMediaAsync(new QueryMediaParameters
        {
            WhereClause = m => m.ParentId == folderId, AmountPerPage = 500, OrderBy = GetMediaOrderBy.Name
        })).Items.ToList());

    /// <summary>A top-level item the test made in the page (a folder moved to the top level): deleted with the rest.</summary>
    public void Owns(Guid topLevelId) => _tops.Add(topLevelId);

    /// <summary>A small PNG, made in code (nothing binary is committed).</summary>
    public static IBrowserFile Png(string name, int width = 400, int height = 300) =>
        SampleFiles.Image(name, width, height, new SKColor(0x1F, 0x3A, 0x8A), new SKColor(0x0E, 0x9F, 0x8E));

    /// <summary>The same PNG's bytes, for a file a test drops or chooses in the browser.</summary>
    public static byte[] PngBytes(int width = 40, int height = 30)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(new SKColor(0x1F, 0x3A, 0x8A));
        using var png = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        return png.ToArray();
    }

    /// <summary>
    /// Drops <paramref name="files"/> on <paramref name="target"/> as a browser does (dragenter, dragover, drop with a
    /// DataTransfer of File objects): Playwright has no file drag of its own.
    /// </summary>
    public static async Task DropFilesAsync(IPage page, ILocator target, params (string Name, string Type, byte[] Bytes)[] files)
    {
        var transfer = await page.EvaluateHandleAsync("""
            files => {
                const dt = new DataTransfer();
                for (const f of files) {
                    const bytes = Uint8Array.from(atob(f.data), c => c.charCodeAt(0));
                    dt.items.add(new File([bytes], f.name, { type: f.type }));
                }
                return dt;
            }
            """, files.Select(f => new { name = f.Name, type = f.Type, data = Convert.ToBase64String(f.Bytes) }).ToArray());
        await target.DispatchEventAsync("dragenter", new Dictionary<string, object> { ["dataTransfer"] = transfer });
        await target.DispatchEventAsync("dragover", new Dictionary<string, object> { ["dataTransfer"] = transfer });
        await target.DispatchEventAsync("drop", new Dictionary<string, object> { ["dataTransfer"] = transfer });
    }

    private async Task<MediaItem> SaveAsync(SaveMediaParameters parameters, bool topLevel)
    {
        var result = await site.Data.AsAdministratorAsync(sp => sp.GetRequiredService<IMediaService>().SaveMediaAsync(parameters));
        var item = result.Entity ?? throw new InvalidOperationException(string.Join("; ", result.Messages.Select(m => m.Message)));
        if (topLevel)
        {
            _tops.Add(item.Id);
        }

        return item;
    }

    // To the recycle bin with everything below it, then deleted for good with the files
    public async ValueTask DisposeAsync()
    {
        foreach (var id in _tops)
        {
            await site.Data.AsAdministratorAsync(async sp =>
            {
                var media = sp.GetRequiredService<IMediaService>();
                await media.DeleteMediaAsync(new DeleteMediaParameters { MediaId = id, MoveToRecycleBin = true });
                return await media.DeleteMediaAsync(new DeleteMediaParameters { MediaId = id, MoveToRecycleBin = false, DeleteFile = true });
            });
        }
    }
}
