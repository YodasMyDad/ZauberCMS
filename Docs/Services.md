# Services

How Core services are built. Paths relative to `ZauberCMS.Core/`. Standards: [Standards.md](Standards.md).

## Shape

```text
<Feature>/Interfaces/IXService.cs
<Feature>/Services/XService.cs
<Feature>/Parameters/{Get|Query|Save|Delete}XParameters.cs
<Feature>/Mapping/XMappingExtensions.cs   // MapTo(), hand-written
<Feature>/Mapping/XDbMapping.cs           // EF IEntityTypeConfiguration
```

- Register `AddScoped<IXService, XService>()` in `ZauberSetup.cs` next to the others.
- Copy from `Data/Services/DataService.cs` (small) or `Seo/Services/SeoService.cs`. `Content/Services/ContentService*.cs`
  (one partial class, a file per concern: queries, save, delete, copy, routing, content types, domains,
  import/export, blocks) is the full reference (queries, versioning, block lists, transactions).
- Primary-constructor DI: `IServiceScopeFactory`, `ICacheService`, `ExtensionManager`, `ILogger<T>`, and as needed
  `AppState`, `IOptions<ZauberSettings>`, `ICurrentUserAccessor` (when it records who made a change), sibling
  services.
- `Components/_Imports.razor` globally injects the main services into every component (`ContentService`,
  `MediaService`, `MembershipService`, `LanguageService`, `TagService`, `SeoService`, `EmailService`, `DataService`).

## Method contract

- One parameter object + `CancellationToken cancellationToken = default`. No loose arguments on new methods.
- Returns: Get → `T?`; Query → `PaginatedList<T>` (`Shared/Models/PaginatedList.cs`); Save/Delete →
  `HandlerResult<T>` (`Entity`, `Success`, `Messages`, `RefreshSignIn` + `RefreshSignInTicket`). Add messages with
  `handlerResult.AddMessage(text, ResultMessageType.Error|Warning|Info|Success)`.
- Parameter conventions: `Cached`, `AsNoTracking = true`, collections `= []`, nullable filters, `OrderBy` enum,
  `PageIndex` (1-based) / `AmountPerPage`; the full list, `Cached` defaults included, is
  [Standards.md](Standards.md) §11. Soft delete (ZA-124): `IncludeDeleted` (also recycled items) on the Get and
  Query parameters of Content, Media and User and on `DataGridParameters`, plus `OnlyDeleted` (only recycled items)
  on `QueryContentParameters`; both default to `false`. The v4 `QueryContentParameters.IsDeleted` (`true` = only,
  `null` = both) is an `[Obsolete]` alias of them. Included `Children` never contain recycled items, whatever the filter.
  - `WhereClause` (expression) is always applied on top of standard filters.
  - `Query` (`Func<IQueryable<T>>`) **replaces** the whole query — including the soft-delete filter. Callers own it.

**Block copy and paste** (UI redesign R4.9): `IBlockClipboardService` (scoped, replaceable; default internal
`BlockClipboardService`) gives `CopyBlockAsync(CopyBlockParameters)` → `HandlerResult<BlockClipboardEntry>` and
`PasteBlockAsync(PasteBlockParameters)` → `HandlerResult<PastedBlock>`. Neither writes: a paste gives unsaved blocks that
the page's save stores. The entries are kept by `IBlockClipboardStore` (default in the browser, per user). Rules and
refusals: [BlockListEditor.md](BlockListEditor.md) §13.

## Callers and access (Roadmap D27)

- **Services trust their caller.** They don't decide who may do what; whatever calls them does. Admin pages are
  gated per section and role (`[AuthorizeSection]`, `IBackOfficeAccessService`, Roadmap D38; [AdminUI.md](AdminUI.md)
  "Access"), and the user and role pages ask that service before a change that could give someone more access
  (D68); the account pages have their own checks
  (registration switch, emailed tokens, passwords, rate limits). A front-end component, controller, minimal API or
  plugin that calls a write method checks access itself first: `[Authorize]` on the endpoint, or comparing the
  signed-in user with the item an id from the address points at. Front-end code that writes on purpose (a sign-up
  form that creates content) needs nothing more. This is how Umbraco and WordPress do it too; a check inside every
  service was considered (D10, ZA-140) and dropped.
- **Who made a change.** Services read the caller through `ICurrentUserAccessor` (`Membership/Interfaces/`): for the
  audit trail, `LastUpdatedById`, an item's `CreatedById` when it is created (R3.11), a version's `CreatedById`, and
  refreshing the sign-in of a user who edits their own account. It answers, in order: a principal set by `RunAs`, the Blazor authentication state (a circuit or a static
  page), the request's user (a controller, a minimal API), nobody. Don't inject `AuthenticationStateProvider` into a
  service: it has a state only inside a Blazor render, and a save from anywhere else threw (ZA-093).
- **Nobody signed in** (a hosted service, a job, an import): the write is saved and records no user (null ids, no
  audit line). To record someone, run the calls as them:

```csharp
var principal = await signInManager.CreateUserPrincipalAsync(importUser);
using (currentUserAccessor.RunAs(principal))
{
    await contentService.SaveContentAsync(parameters, cancellationToken);
}
```

`RunAs` holds for the async flow that called it, not the DI scope (a circuit is one scope for all its events), so
call it in the method that awaits the work and dispose it there (`using`). It applies to the services of the scope
it was called in and to scopes with no Blazor render of their own (a job's); a circuit reached through an AppState
event keeps its own user. It is for jobs, imports and the installer, not components: work a render starts inside
the block keeps the value, and so do timers or loops first started there. The installer runs the starter kit as
the new administrator this way. Inside a circuit, use the services the component was given: a write service from a
fresh scope there falls back to the user the circuit connected with.
A site can register its own `ICurrentUserAccessor` after `AddZauberCms` to take the caller from somewhere else (an
API key's account, for example).

## DbContext per operation

```csharp
using var scope = serviceScopeFactory.CreateScope();
var dbContext = scope.ServiceProvider.GetRequiredService<IZauberDbContext>();
```

Don't hold a context beyond the method. A scope, not `IDbContextFactory<T>` (Roadmap D59): the scope's
`IZauberDbContext` is the context of the provider the site uses now, chosen when the scope first asks (so the
database the installer has just set up is used without a restart, and a site with no database starts at all), which
a factory typed to one context class cannot do. Within one scope, `IZauberDbContext` and Identity's stores
(`UserManager`/`RoleManager` resolved from that scope) share one context (Phase 10, ZA-011), so a transaction
covers both. Resolve `UserManager` from the operation's scope, not by constructor injection into a service: a
circuit's one lives as long as the circuit and returns users as first loaded (ZA-086).

## Read path

```text
BuildQuery(parameters, dbContext)          // AsNoTracking, !Deleted / IncludeDeleted, filters, includes
  → if (parameters.Cached)                 // the key renders the SQL: build it only when caching
      key = query.GenerateCacheKey<T>()    // "TypeName-" + SHA256(SQL + Include calls); append page for paged queries
      cacheService.GetSetCachedItemAsync(key, factory)
    else factory()
```

Reference: `ContentService.BuildQuery` / `QueryContentAsync`. Default cache TTL 240 min (`Extensions/CacheExtensions.cs`).
Cached results must be no-tracking and must not depend on user/culture unless that is part of the key. Don't run a
query inside `BuildQuery` (filter by a joined column instead, as `ContentTypeAlias` does): it would run before the
cache check on every call. Page with `await query.ToPaginatedListAsync(pageIndex, size, cancellationToken)` (it skips the
`COUNT` when the first page isn't full); the sync `ToPaginatedList`, `PaginatedList(IQueryable…)` and `BuildPath` are
obsolete. No sync EF call (`FirstOrDefault`, `ToList`, `Any`…) inside an async method.

## Cache (Roadmap D13)

- `ICacheService` → `DefaultCacheService` (scoped) over `ServerCache` (singleton): values stay in this server's
  `IMemoryCache` as the objects that were loaded — never serialised — so navigations and role lists stay as loaded.
- Query keys hash the SQL **and** the query's `Include`/`ThenInclude`/`AsSplitQuery` calls (`ToQueryString` shows
  only the first statement of a split query). Build keys with `GenerateCacheKey`, not by hand.
- Prefix clears use an index of the keys this server cached (removed again on eviction). A value loaded while any
  clear ran is returned but not kept, so a save during a slow read can't leave the old value cached.
- Requests that miss the same key at the same moment share one load (`GetSetCachedItemAsync`; ZA-115), unless a
  clear ran since that load started: a request made after a save never gets a value read before it. A load whose
  request was cancelled is run again by the requests waiting for it. Don't ask for a key from inside its own load.
- Several servers: set `Zauber:RedisConnectionString`. Redis carries **only invalidations**
  (`ICacheInvalidationBus` → `RedisCacheInvalidationBus`): each clear increments
  `zauber:<ApplicationName>:cache:counter` and publishes on `zauber:<ApplicationName>:cache` in one script. A server
  that sees a gap in the counter, is behind it on two checks 30 s apart, sees it go backwards (Redis lost it), or
  (re)connects to Redis drops everything it cached; clears that could not be sent go out as one "clear all" once
  Redis is reachable. Nothing cached is
  stored in Redis. Sites that share one Redis should have different application names (otherwise they clear each
  other's caches: harmless, just wasted work).
- Another backplane: register your own `ICacheInvalidationBus` singleton after `AddZauberCms` (the last registration
  wins). Apply the clears it receives with `ServerCache.Remove` / `RemoveWithPrefix` / `RemoveAll`, which don't
  publish — going through `ICacheService` would send them round again. The two defaults, `NoCacheInvalidationBus`
  (one server) and `RedisCacheInvalidationBus`, are public (sealed), so yours can wrap one.
- Writes inside a transaction: `SaveChangesAndLog` clears before the commit, so clear the prefix again after
  `CommitAsync` (a read in between may have cached the old rows) — see `ContentService` save, recycle and purge.
- `IDistributedCache` is still Redis when configured, for site code; ZauberCMS itself does not use it.
- Front-end hot path (Phase 10): the URL → page lookup (`GetContentFromRequestAsync`) is cached on what decides the
  answer: the domain the address is on (from the cached domain list), the normalised slug and the flags — not the
  host, port, query string or spelling of the path (ZA-187, D64), so every host on no domain shares one entry and a
  visitor cannot grow the cache by making addresses up. Under the Content prefix, at most 5 minutes (the key carries
  a 5-minute time window); a lookup that finds no page is not cached (`GetSetCachedItemAsync` with `shouldCache`). Domain, content
  type, role and language saves clear the Content prefix too: the cached page holds its type, roles and language. The
  live path check (a page is served only when every page above it is published and not in the recycle bin, ZA-960,
  RV-265) is part of the entry, one query over the path's ids when it is made; every content save, publish, unpublish,
  move and recycle clears the prefix, so it never outlives a change above the page. A
  language whose culture changes also clears the Domain and LanguageDictionary prefixes and takes Global Settings'
  default language with it when it was that language (D433). Its language keys and the default-language fallback are applied outside that cache, so dictionary
  and settings changes show at once. `GetBlocks` and `GetBlockItems` (without pending changes), `GetMedia`/`GetMediaItems` and
  `AnyContentAsync` (the 404 check; recycled content doesn't count) are cached as well; the items are shared, so
  don't change them. View, block-view and editor types are discovered once per app (`GetImplementations`, a static
  alias map in `RenderBlock`), not instantiated per request.

## Write path

1. Load the tracked entity (or create one: `Id = Guid.NewGuid().NewSequentialGuid()`).
2. `parameters.X.MapTo(entity)` — new properties must be added to `MapTo`.
3. Set `LastUpdatedById`, `DateUpdated = DateTime.UtcNow`. Content also gets `CreatedById` when it is created (a save,
   an import, a copy: whoever copies it, as Umbraco's `ContentService.Copy`), and an update keeps the stored one
   whatever the caller's copy says (R3.11).
4. `await dbContext.SaveChangesAndLog(entity, handlerResult, cacheService, extensionManager, cancellationToken)`
   saves every pending change on the context once, with the save hooks (Roadmap D28): `IBeforeEntitySave<T>` for
   every row the save writes, of every entity type (from the change tracker), each with its own state (added,
   modified, deleted) → one `SaveChanges` → the cache prefix of `T` and of every type written cleared →
   `IAfterEntitySave<T>` for the same rows (any `true` saves once more, without hooks) → `IAfterEntityCommit<T>` for
   the same rows once the change is committed (D62, step 8). The named entity's hooks run first, even when it has no
   changes. **One `false` from a before-save hook and nothing is written**: a move,
   recycle, restore, delete or emptied bin is one change. A concurrency conflict comes back as a user-readable
   error; other exceptions as `Success = false`. **A value longer than its column is refused before the save** (after
   the before-save hooks, which may change it), on every provider, with `shared_valueTooLong` naming the field as the
   model does (`ContentType.Description is 1,501 characters long; it can be at most 1,500.`), keyed to the property
   when the row is one the save names, so a form shows it there (D230), and naming the row's item otherwise (a page's
   block: `shared_valueTooLongOf`): any column of an added row, the changed columns of a modified one
   (`Data/ColumnLengths.cs`, ZA-361, D281). Identity's own stores (users, roles) save without it. The lengths are the model's (`HasMaxLength`,
   a JSON column measured as its JSON); a column with an index of its own holds at most 850 on SQL Server (a
   1,700-byte key) and 2,688 bytes of UTF-8 on PostgreSQL (a B-tree entry). SQLite does not enforce a length, so it
   is held to the same rule.
5. Stage everything first, save once. Don't call `SaveChangesAsync` before it (an audit row saved early wrote the
   change too, so the hooks saw `Unchanged` and a veto could not stop it — ZA-012): add the audit row to the context
   and let the change's save write it. Clear related prefixes yourself
   (`cacheService.ClearCachedItemsWithPrefix(nameof(Related))`). Prefix match is `StartsWith`: `"Content"` also
   clears `ContentType-…`, `ContentVersion-…`.
6. Multi-entity writes: `await using var tx = await dbContext.Database.BeginTransactionAsync(cancellationToken)`, so
   a second save an after-save hook asks for, or two saves that must be in order (a version's old flag, then the new
   one), commit together. The `SaveChangesAndLog(entities, resultEntity, …)` overload names several entities.
7. Content saves set the original `DateUpdated` (optimistic concurrency). Exception: a user's sign-in fields (user
   name, email, password, security stamp, lockout) are written through Identity's `UserManager`, which saves by
   itself, so the save hooks do not run for them (`SaveUserAsync`, the D72 account changes and the admin language,
   D180, confirmation and resets); a user's profile values and the delete (D35) go through `SaveChangesAndLog`.
   `SaveUserAsync` replaces the security stamp (ending the user's sessions) only when their roles change; a new name
   or address replaces it through `UserManager` (ZA-330). It keeps the account's pending email change as stored,
   whatever the caller's copy holds (ZA-331).
8. Two after-hooks, as Umbraco has its "-ed" notifications after the scope completes (Roadmap D62):
   `IAfterEntitySave<T>` runs inside the caller's transaction, before the commit, and may ask for the second save;
   the change can still roll back after it (a media file that can't be removed, a later step that fails).
   `IAfterEntityCommit<T>` (`AfterCommitAsync`, async) runs only once the change is stored: right after the save
   when no transaction is open (after the second save too, and even if that one fails, since the first is stored),
   or when the caller's transaction (`Database.BeginTransaction`) commits; a rollback, a failed commit or a
   transaction disposed without a commit drops its calls. Use it for work outside the database (mirroring files,
   another system, an index, mail). It gets every row the change wrote, in the order saved, each with the state it
   was saved in; it cannot veto, and an exception it throws is logged (`Log.Error`, the hook's type) while the other
   hooks still run and the caller's result stays a success. The commit is seen by an EF Core transaction
   interceptor (`AfterCommitHooks`) that the three ZauberCMS DbContexts add in `OnConfiguring`; a site's own
   `IZauberDbContext` without it runs the hooks at the save instead, with one warning. An ambient
   `TransactionScope` is not seen: inside one the hooks run at the save. Bulk maintenance that runs straight
   against the database has no hooks: audit and version retention, orphan clean-up.

## Deletes

- Content/Media: `MoveToRecycleBin = true` (the Media default) → `Deleted = true`; otherwise hard delete
  (recycle-bin purge). Content hard delete also removes the blocks of every deleted item (those its draft reaches
  too) in the same transaction, and notifies with the deleted item. Blocks are found through
  `INestedContentReferenceProvider` (→ [BlockListEditor.md](BlockListEditor.md) §2).
- `SaveContentAsync` saves an item's values together with its blocks (`SaveContentParameters.Blocks` = the blocks
  added or edited; the admin editor passes its edits, other code usually none): one transaction, blocks no longer
  reached deleted with everything below them, the blocks' pending drafts published, one audit row and one version
  after the blocks are written; with `SaveUnpublishedOnly` the item and its edited blocks get drafts and the live
  site stays as it is. It raises no events. A copy opened before someone else's "Save only" is refused. A save with
  `ExcludePropertyData` (sort, move, restore, restrict, culture) leaves values and blocks alone.
- Content and its tree (Phase 5): recycling a page recycles every page below it, all stamped with one `DateUpdated`;
  a save that sets `Deleted = false` (the bin's Restore) restores the pages with that stamp — a page binned on its
  own earlier stays in the bin — and gives a page whose URL was taken meanwhile a `-1` suffix (warning message).
  Restoring a page whose parent is still in the bin is refused.
  Permanent delete takes the recycled pages below with it and is refused while any page below is live. Descendants
  are found by walking `ParentId` (`GetDescendantsAsync`), not by the stored `Path`. A save that changes the parent
  rewrites the `Path` of everything below and refuses a move under the page's own descendant. A restore to another
  place (Roadmap D470, Umbraco's Restore when the parent is binned or gone) is the same save with `Deleted = false` and
  the new `ParentId` (`IsRootContent` for the root): the pages with the stamp come back and every one gets its path.
- Where a page may go (ZA-842, ZA-915, ZA-921, RV-240, RV-246, RV-250): a save that creates a page (`SaveContentAsync`
  with a new item that is not a block), a save that moves a page (a new `ParentId`, or the top level; the restore to
  another place too) and `CopyContentAsync` (to `CopyTo`, the top level, or in place under the original's parent) are
  refused under a page in the recycle bin (the page would be live under one that is not, in neither tree), and when
  the place doesn't take the page's type: under a page whose type names allowed child types without the page's
  (`ContentType.AllowsChildContentType`: a type that names none takes every type), or at the top level (no
  `ParentId`) for a type not `AllowAtRoot`. The message names the page and the place
  (`content_placeRefusedParentInBin`, asked first, then `content_placeRefusedUnderPage`, `content_placeRefusedTopLevel`)
  and nothing is saved (no page, version or audit row), as Umbraco's
  `ContentEditingServiceBase.TryGetAndValidateParentIdAsync` refuses a create, move or copy (`InTrash`, then
  `NotAllowed`). A restore in place under a parent still in the bin is not a move: it keeps the restore's own refusal
  (`content_restoreParentFirst`, above). The admin's Create panel offers only the types allowed there, and its Copy,
  Move and Restore to another place pickers list live pages and grey out the places that refuse the page
  (`ContentPlaces`, one rule), so an editor meets the refusal only when a type changed, or the place went to the bin,
  while a panel or a new page's editor was open. A site's or plugin's code that
  creates pages makes them where their types are allowed (a starter kit: its root type `AllowAtRoot`, each other type
  among its parent type's allowed child types, or a parent type that names none). A copy's descendants go under copies
  of their own parents and are not checked; a save that leaves a page where it is (a page whose type the rules no
  longer allow there stays editable) and a block are not checked, nor is an outdated copy, which still has the parent
  it was opened with: it is refused as changed by someone else. A type import's pages are written by the import, not
  this save, and are not checked.
- Media and its tree (Phase 8, D3) work the same way, with their own methods instead of a save:
  `DeleteMediaAsync` bins an item with everything below it (one `DateUpdated` stamp); `RestoreMediaAsync` brings back
  that group and is refused while the parent folder is in the bin, unless it is given another place
  (`RestoreMediaParameters.ChangeParent` with `ParentId`, null for the top level; D470): a live folder, not the item
  or a folder below it, and everything restored gets its path. `SaveMediaAsync` never changes `Deleted`, refuses
  to change an item that is in the bin (that would move its stamp off the group) and refuses to put anything into a
  binned folder; a move refuses a folder below the item (or the item itself) and rewrites the `Path` of everything
  below it (ZA-620); a new item in a folder someone has sorted (a sort order above 0) goes after the others (its
  highest + 1), in one never sorted it keeps 0 (D471); included `Children` never contain binned items. A save with a
  new file in place of the item's (`FileToSave` on an update) removes the old file and its resized copies
  (`IStorageProvider.DeleteFile`) with the change, after the row is written and before the commit, as a permanent
  delete's files go: a file left on disk would still be served at its old address, outside the restricted list, which
  knows a file only through its row. One that can't be removed rolls the save back (`media_replacedFileNotRemoved`);
  one another item points at, or one written over at the same address, stays. A save that fails after the provider
  wrote the file removes that file and gives the item handed in its file fields back, unless a row points at it (the item's own address, or its row stored before a later step failed) (ZA-1260). `DeleteMediaAsync` with `MoveToRecycleBin = false`
  deletes the rows (refused while anything below is live) and the files (`DeleteFile`, default true) together: the
  files go before the commit, and one that can't be removed rolls the rows back, because a file left without its row
  is served to anyone. A file another media row still points at is kept. `EmptyMediaRecycleBinAsync` does the same
  for the whole bin and keeps a binned folder that still holds live media. `IBeforeEntitySave<Media>` /
  `IAfterEntitySave<Media>` run for every item binned, restored or deleted, the items below the named one and an
  emptied bin's included; a veto on any of them stops the whole call (D28). `IAfterEntityCommit<Media>` hears of a
  permanent delete only when its files are gone and the rows are committed (D62). `GetMediaUsageAsync` finds the content and members whose property values contain the media's id
  (pickers, and the `media/{id}/` folder of a disk file) or URL: a scan of every property value, for a delete
  confirmation, never for a hot path; drafts are not searched. A use inside a block is reported as the page that holds
  it (its `ItemId` and name are the page's, once however many of its blocks use the item, with the page's bin state);
  a block whose chain reaches no page is reported as itself (RV-381, ZA-1166).
  Recycled media is not served: `RestrictedMediaMiddleware` answers 404 to anyone who may not open the Media section
  (administrators and roles given Media, Roadmap D67), unless a live
  public item has the same file, and marks every restricted or binned file it lets through `Cache-Control: private,
  no-store`. That covers files served by the site (`media/…`); a storage provider that serves files from its own
  address (a CDN, a bucket) has to keep binned files private itself, and a CDN in front of the site keeps the copies
  it took while the file was public until it is purged. The default `DiskStorageProvider` also removes the empty
  `media/{id}/` folder, and the image's resized copies (D63): ZauberCMS gives ImageResize's resizer a cache
  (`ResizedImageCache`) that keeps each image's copies in a folder named by a hash of its path
  (`{CacheRoot}/{shards}/{hash}/…`), so `DeleteFile` removes that folder; writing a file over one of the same name
  removes the old copies too; the crops ZauberCMS's crop step makes (`rmode=crop`, D242) are kept in the same folder.
  The resizer's codec turns a photo by its EXIF orientation (`OrientingImageCodec`, ZA-390, D250: only ImageResize's
  own `SkiaCodec` is wrapped; a codec a site registers is used as it is), and the copies made before it got new names
  (so a copy of a turned photo made on its side is never served again; the old files stay in the image's folder until
  the image goes or `MaxCacheBytes` removes them). With `Zauber:ImageResize:HmacSecretKey` set, a resize or crop
  address without the signature its writer added is refused (400) before a copy is made (`ImageSignatureMiddleware`,
  ZP-081, D255; FrontEnd.md "Images and crops").
  Binning keeps them (a restore brings the image back; a binned file is not served). Only
  the copies on the server that deletes are removed: a web farm with a cache per server keeps the others' (they are
  never served again through a resize URL, since the original is gone), as does a site that replaced
  `IImageResizerService`. A storage provider of a site's own removes whatever it derived from a file in its
  `DeleteFile`.
- Content URLs: one per page (not blocks; blocks have none). A typed URL another live page has is refused; a
  generated, copied or restored one gets a suffix. Stored form and request slugs go through `ContentUrl.Normalize`
  (lower case, no slashes around); links on the site use `ContentUrl.SiteRelative` (`/blog`), and in a component
  `NavigationManager.ToSiteUrl(content)`, which keeps a path base (D140).
- Publishing (R3.6, RV-140): a save that publishes (`Published = true` with property data, or one that makes a page
  published) is refused while a page above it is not published or is in the recycle bin, as Umbraco's
  `StrategyCanPublish` refuses a document whose parent's path is not published: the message names the parent
  (`content_publishRefusedParentNotPublished`), or the highest page above that is not published
  (`content_publishRefusedAncestorNotPublished`), and nothing is saved. Every publish takes this path (the editor's
  Save and publish, the tree's Publish, publish with descendants); a root page is never refused; "Save only", sort,
  move, restore and culture saves of a page that is already published publish nothing and are not checked. Import
  writes its rows as exported. `IContentPublishingService.PublishContentWithDescendantsAsync` (R3.13, RV-143–RV-145)
  publishes the saved versions of a page and the pages under it, top-down in tree order, each through
  `SaveContentAsync` (one audit row and one version per page published): the top page always, a published page with
  a saved draft, a published page without one counts as already published (not saved again), an unpublished page
  only with `IncludeUnpublished` (else it and every page under it are skipped, as they are); a page in the recycle
  bin is not part of the run. When the top page can't be published (a page above it, the recycle bin, validation, a
  save hook) nothing is and the result fails with the reason; a page under it that fails (the discovered
  `IValidate<Content>`, a block its values reach that fails them, UI redesign R4.18: "Blocks on this page have problems.
  Open the page to fix them.", a save hook) is not published and neither is any page under it, each with its reason. It
  reports progress before each page (`Progress`, page N of M) and returns `PublishWithDescendantsResult` (`Total`,
  `Published`, `AlreadyPublished`, `NotPublished` with `Reason`, `Skipped`). The caller checks the Content section
  first (D27).
- Unpublishing (ZA-902, RV-235): `IContentPublishingService.UnpublishContentAsync(UnpublishContentParameters)` takes
  the stored page off the site, as Umbraco's `ContentService.Unpublish`: only the row's `Published` (with
  `DateUpdated` and `LastUpdatedById`) changes, in one `SaveChangesAndLog` with its audit row ("… Unpublished …"), so
  an `IBeforeEntitySave<Content>` veto stops it and leaves no row. No field validation runs (a page with an empty
  required field can be taken off) and nothing a caller has open is saved; the values, blocks and tag links stay as
  stored, a saved draft stays a draft over the page (Umbraco keeps the edited version current), and no version is
  made. The pages under it keep their own published state, as Umbraco leaves them, and are not served while it is
  unpublished (the live path rule, ZA-960); publishing it again brings them back. A page not found, a block or a page
  in the recycle bin fails
  (`content_notFound`); one already unpublished succeeds with nothing written. The tree's Unpublish and the editor's
  ▾ Unpublish both call it (`ContentPublishing.UnpublishAsync`) after the Content section check (D27).
- Drafts (`UnpublishedContent`): `SaveUnpublishedOnly` stores one; a save with property data publishes over it and
  removes it; a save with `ExcludePropertyData` (sort, move, restrict, culture, restore) keeps it and the stored
  `UnpublishedContentId`, whatever the caller's copy says. The editor shows a
  draft with `MapDraftTo`, so tree position, language and dates always come from the live row (a block's draft also
  carries its publish switch: `MapBlockDraftTo`). `ClearUnpublishedContentAsync` also drops the drafts of the page's
  blocks and deletes blocks only its draft used. A "Save only" runs the `UnpublishedContent` save hooks for the
  drafts it writes; the `Content` hooks see only the live rows it changes (the link to the draft, a new block's row)
  (D29). A restore that gives a page a new URL gives its draft that URL too.
- Tags: an item's tag links (`TagItem`, read by `QueryContentParameters.TagSlugs`) are written by the save that
  publishes its values (save, an unpublished page's version restore, copy, import), in the same transaction, from the values of the
  properties whose editor has an `ITagReferenceProvider` (discovered; the built-in one reads `ZauberCMS.Tags`). A draft
  leaves them; a permanent delete removes them; a tag id that no longer exists is skipped. An item whose type has no
  tag property keeps links set through `ITagService.SaveTagItemAsync`. Property editors don't write to the database.
- Content type import brings in the type alone unless `ImportContentTypeParameters.IncludeContent` is set (the
  `string` overload follows the default): a package's pages are imported only by a caller that asks, and one that does
  not is told how many were left out (`content_importPagesLeftOut`; the admin never asks, ZA-1280, RV-450). It refuses a
  package whose alias a type on the site has (`content_importAliasExists`, naming the type and its group; R5.18, RV-370),
  and a file that isn't a package (`ContentTypePackage.Read` returns null: not JSON, another shape, a type with neither
  name nor alias, a tab with no name, a property with neither alias nor name; a list given as `null` is read as empty;
  `content_importInvalidJson`, ZA-1150, ZA-1282). Its parent is a folder of the type's own kind only (a content type's
  in Content types, an element type's in Element types, a composition's in Compositions), else the top level with the
  warning, and its allowed children page types only (ZA-1283). A type save that turns a type into a folder or a folder
  into a type is refused (`content_folderKindCannotChange`, ZA-1287, RV-453). Its warnings
  (a composition, child type or folder the site lacks) name the imported type.
- With `ImportContentTypeParameters.UpdateExisting`, an import over an existing alias keeps the ids of the tabs and properties it already has (matched by
  alias), so stored values stay attached; a property the type has and the package does not is taken off, and its
  values go (RB.5, "Content types and compositions" below): such an import is refused, saying what it would delete
  (pages and blocks, values, blocks; the save refuses it from what it staged, before storing anything), unless
  `ImportContentTypeParameters.AllowRemovals` is set
  (ZA-673). Properties are matched by alias, so one renamed on the site since the export counts as taken off; the
  save's outdated-copy check never stops an import, which reads the type fresh. The package's pages are built before
  anything is written, as a save builds them: a root page is at the site's root (`IsRootContent`) after the site's own root pages (so it never becomes the
  page "/" shows, ZA-433), each one's `Path` is its ancestors' and its own id, and its URL is normalised
  (`ContentUrl.Normalize`) and made unique against the site and the package (`-1`, `-2`…; ZA-431, D286). An export
  with content holds the type's live pages and, below them, the live pages of the same type, with their language
  (not blocks, pages in the recycle bin or children of another type, ZA-434); a package of an element type that
  carries content (made before) imports the type and skips the blocks with a warning. A value of the type or of a page longer than its column refuses the whole package before the type is
  saved, naming the field and the item (`content_importValueTooLong`, ZA-361, D281). The type and the package's
  content are then two saves: when the content save fails (a save hook's veto, a database error) the type stays
  imported without it, and the result is a failure.
- Versions: a draft version records the stored draft, and its blocks' drafts. Restoring a version
  (`PublishVersionAsync`) brings back name, navigation settings, property values and blocks only — not tree position,
  language or publish state — and **saves, never publishes** (R3.10, RV-26, RV-141), as Umbraco's `Rollback` saves:
  a published page gets the version as its draft through `SaveContentAsync` with `SaveUnpublishedOnly` (its blocks'
  drafts too, a block gone since made again as a row only the draft reaches), replacing a pending draft, with the
  audit row in the same save and a draft version commented "Restored from version N"; the live page, its blocks, tag
  links and published version stay until the draft is published ("Published, with changes",
  `UnpublishedContentId`). An unpublished page gets the version on its row, discards the pending drafts of the page
  and its blocks, deletes blocks the version does not have (a block gone since is made again, created by the user who
  restores, as on the published page's path; ZA-961), and writes an audit row through `SaveChangesAndLog`; once
  that is committed it writes a draft version commented "Restored from version N" too, as every save writes a version,
  so the newest version (the history's Current) is what the page holds (ZA-920, RV-248). Retention (D25): the daily job keeps the newest
  `Zauber:ContentVersionsToKeep` versions of each page (default 50; 0 keeps all) plus its published version and
  latest draft (`PruneVersionsAsync`). `GetContentVersionsAsync` is not tracked and gives `CreatedBy` only id, name and
  email; `IncludeSnapshots = false` leaves the snapshots out (the admin list does).
- Public access: `SetContentRolesAsync` sets a page's roles on it and every page below it in one transaction (one
  audit row, the `ContentRole` save hooks, no versions) and is refused under an ancestor that already restricts
  access. Role queries (`GetRoleAsync`, `QueryRolesAsync`) load the role's members only with `IncludeUsers`.
- User (D35): `DeleteUserAsync` keeps the row, marked deleted, and erases the person in one `SaveChangesAndLog`:
  user name `deleted-<id>`, email, phone and password cleared, profile values, logins, tokens, claims and roles
  removed, a new security stamp (sessions end). The address and the old name can register again; there is no
  restore. Audit rows keep the text they were written with (the audit row of the delete, under the erased name, is
  written by the same save).
  Refused: deleting your own account, and the last administrator. Deleting is not a ban: the person can register or
  sign in through a provider again; to keep someone out, lock the account.
- Redirects (D34): `SaveRedirectAsync` refuses a From URL that is empty, an exact one that does not start with `/`,
  a regex that does not parse, and a redirect that sends an address to itself or closes a circle with the saved ones
  (`RedirectRules.FindLoop`). `SeoRedirect.IsRegex` null (rows from before the flag) keeps the old guess
  (`RedirectRules.LooksLikeRegex`). `RedirectMiddleware` keeps its compiled list in `ICacheService` under the
  `SeoRedirect` prefix, so a save clears it on every server. The list holds every saved redirect, however many
  (ZA-189, D65; `QueryRedirectsParameters.Amount` defaults to 5000 for other callers); exact matches ignore letter case, and no rule sends an
  address to that same address. A redirect with a domain (`SeoRedirect.DomainId`, D42) applies only to requests on
  that domain, by the rule content routing uses (`DomainMatching`: same host, the domain's path on whole segments;
  scheme, trailing dot and slashes ignored; a domain with a port matches only that port). A request is on one domain
  at most, the longest that matches, as for content (ZA-169), so a redirect for `example.com` does not fire under
  `example.com/fr` when that is a domain. One without a domain applies on every host; for the same From URL the one
  for the request's domain wins, and exact rules are still tried before regular expressions. The From URL is the
  whole path, also for a domain with a path (`example.com/fr` → From URL `/fr/old`). The loop check follows the chain
  per host as requests would, working out the domain at each step (`RedirectRules.FindLoop` with the site's domains).
  Deleting a domain deletes its redirects in the same change, as tracked deletes with an audit row each, so the
  save hooks see them, one veto keeps the domain and all of them, and the `SeoRedirect` cache is cleared (ZA-193;
  the database cascade is only a backstop).
- Redirects to a page (R3.10, RV-142): `QueryRedirectsParameters.ContentId` gives the redirects whose To URL is that
  page's address, for the Info view's Links: a path on this site, or a full address on one of the site's domains or
  its `Zauber:SiteUrl` (whose path, the path base, is taken off); letter case, slashes around the path, the query
  string and a fragment are ignored, as the front end looks a page up; `/` is the page the site's root shows (the
  redirect's or the address's domain's page, else the first root page). A regular expression's To URL with `$` in it
  is never matched. It reads every redirect fresh (not cached) and matches them in memory, in `OrderBy` (the Info
  view passes `DateCreatedDescending`, Umbraco's newest first); `Amount` applies to the matches.
- A language (Roadmap D430, ZA-548): `DeleteLanguageAsync` refuses the site's default language (Global Settings'
  `DefaultLanguage`, else `Zauber:AdminDefaultLanguage`) and a language a page or block has as its own
  (`Content.LanguageId`, the recycle bin's too) or a domain has, with one message that names them (the first five,
  then "and N more"); nothing is deleted. A page here is never a variant of another, so deleting the language would
  delete the page itself, which Umbraco never does. Otherwise the language goes with its dictionary texts as
  tracked deletes in one change with its audit row (the save hooks see them, one veto keeps all of it) and the
  `Content` and `LanguageDictionary` caches are cleared. `CanDeleteLanguageAsync` answers the same question first,
  with what uses the language (`LanguageUsage`: the page and domain counts and first names, how many dictionary texts
  go), so a screen can refuse without asking or say what goes in its question. A page or domain given the language between the
  check and the save is named the same way; any other failure of the save says so in words (`languages_deleteFailed`,
  the reason in the log): never the database's message. A language that is not there is "Language not found".
  A list reads what uses each of its languages with `GetLanguageUsagesAsync` (D450: the default flag and the page,
  domain and dictionary text counts, by language id, in one grouped query per kind, the names left out); the
  Languages page shows them as its Default and Used by columns. The other side of the same race: a page saved with a
  language deleted since (Culture & Domains open meanwhile) is refused, "Language not found" keyed `LanguageId`, and a
  version restore keeps a block's own language when its snapshot's is gone (D453, ZA-585).
- Everything else (ContentType, Domain, Role, Language, Tag, Redirect, ContentVersion, Audit): hard delete.
- Recycle-bin code paths must pass `IncludeDeleted = true` (Get, queries) or `OnlyDeleted = true` (`QueryContentParameters`, bin only).
  That includes the admin pages that open an item from the bin (`EditContent` and `ContentEditor`, and the media
  item's `UpdateMediaForm`, which show it read-only with Restore; the folder page, which sends a binned folder to its
  item page; Roadmap D421).
- Grid methods (`GetDataGridAsync<T>`, `GetDataGridContentAsync`, `GetDataGridLanguageDictionaryAsync`) take the
  grid's filter and sort strings. `GridQueryGuard` parses and checks them: entity properties and simple value
  methods only, never a secret column; anything else throws `ArgumentException`.
- When `RefreshSignIn` is true the signed-in user changed their own account: navigate (full page load) to
  `Urls.ApiRefreshSignIn?redirectUrl=<local path>&ticket=<RefreshSignInTicket>`. Without the ticket the endpoint
  only renews a cookie whose security stamp is still valid.
- `IDataService.GetDataGridAsync<T>` (dashboard grids) leaves out deleted Content/Media/User rows unless
  `DataGridParameters.IncludeDeleted` is set.
- Content saves are checked against `DateUpdated`: a loaded copy can be saved **once**; a second save of the same
  object is refused as an edit of an outdated copy. A dialog that saves must be the only one that saves — the code
  that opened it uses the saved entity from the dialog result and does not save again.

## Content types and compositions (Roadmap PB)

- **One rule for a type's properties** (`ContentTypeCompositions`, public, Umbraco's `CompositionPropertyTypes`;
  COMP-8): a page or block of a type has the type's own properties and those of the compositions it lists
  (`CompositionIds`) that are compositions (`IsComposition`), each once, not the type itself, in the type's order; a
  composition takes none from others. A property belongs to the composition that has it: a copy of it in the type's
  own list (left by an older save) gives way to the composition's. The page and type editors, validation, block walks
  (`NestedContentTree`), tag links, block labels, version restore, export and import, and the sitemap all use it.
  Code of a site's own: `ContentTypeCompositions.PropertiesOf(type, compositions)` with the compositions from
  `QueryContentTypesAsync` (`Ids = CompositionIdsOf(type)`, `OnlyCompositions = true`).
- **The type save's composition rules** (RB.3, as Umbraco's `ContentTypeEditingServiceBase` allows compositions): a
  composition id the save adds must be another type that is a composition (refused: missing, a page or element type,
  the type itself), and a composition lists none; refused under `CompositionIds`. Ids the type already had that no
  longer are compositions (gone from the site; a composition can't stop being one while it is used) gave it no
  properties and are dropped. Kind changes that would drop data are refused (ZA-661, ZA-671): a composition that types use
  cannot stop being one, and a type with compositions, pages or blocks cannot become one (it would drop its
  compositions and RB.5 would delete their values). Two properties with one alias are refused on the type itself,
  between the type and a composition, between two of its compositions (COMP-5, under `CompositionIds`) and, for a
  composition, on every type that uses it. The server sets `PropertyType.IsFromComposition`: every property of a
  composition has it, a type's own never do, and a copy of the property of a composition it had or has, sent in a type's own list, is
  left out (COMP-10; ownership is by membership, whatever flag was stored with it, ZA-675); a property sharing an
  id with a composition the type never had is its own. The type page marks the
  flag the same way when it loads, so a composition saved before PB without it behaves.
- **Versions, export and import see compositions** (RB.4): a version restore writes back a block's compositions' values
  too (they were dropped as schema drift, COMP-6); an export with content writes each page's compositions' values
  under their aliases, and an import maps them back to the compositions' properties by alias (COMP-7). An import
  takes a composition alias of the package only when the site's type of that alias is a composition; otherwise it
  warns (`content_importCompositionNotFound`).
- **A renamed property keeps its values** (RB.2, COMP-4, GitHub #50). A value points at its property by id
  (`ContentPropertyValue.ContentTypePropertyId`) and carries its alias, which pages read it by. A type save that
  changes a property's alias gives the values of that property the new one, on the pages and blocks of the type (for a
  composition's property, of every type using it; recycled pages too; another type's stored copy of a property with
  that id keeps its own alias) and rewrites the stored drafts of those types, in the type save's transaction
  (the save hooks see the values and drafts). A page saved from a copy opened before the rename, and a version
  restore, store each value under its property's alias now; a restore leaves out a snapshot's value of a property the
  type no longer has, as it does for a block's.
- **A type's alias change reaches its pages and blocks** (RB.8). Every item stores its type's alias
  (`Content.ContentTypeAlias`), which block views (`IContentBlockView`, `IContentBlockPreview`) are matched on and site
  code reads. A type save that changes the alias writes the new one to the type's pages and blocks (recycled ones too),
  their stored drafts and the version snapshots (an item's own, and a block's in its page's versions, found by the
  type's id in their JSON), in the type save's transaction: the save hooks see those rows, and their `DateUpdated`
  stays. The versions that name the type are read a batch at a time as their id and the snapshot column a pass
  rewrites (never their property snapshots), and only that column is written back (ZA-962); a version's save hooks
  see that row: its id, page, number and the rewritten snapshot. A save takes the type's
  alias now (a copy opened before the change sends the old one), and a version restore gives a block its type's alias
  now. A changed alias another type has is refused (ZA-790), as a new type's is. A site's own block view keeps the
  alias it declares: change it with the type.
- **A type delete cleans the references to it** (RB.6, COMP-9), in its transaction: other types' allowed children
  (`AllowedChildContentTypes`) and the type id lists in their properties' editor settings named `AllowedElementTypeIds`
  (the Block List editor) or `AllowedContentTypes` (the content picker; a site's own editor with a setting of one of
  those names too). A list the type was the only one of is left empty, as Umbraco's delete removes its allowed-child
  rows. A composition is refused while a type uses it, so no type is left listing a deleted one.
- **An element type delete decides by reachability** (RB.1, COMP-1, COMP-2, COMP-11; GitHub #86), as a permanent
  delete decides which blocks go with a page: each block's page is found up its `RelatedContentId` chain (and, for a
  block that chain does not show reached, through the stored values that name it, for data an older editor saved),
  and that page is walked with `NestedContentTree`, live and through drafts. A block a page reaches refuses the
  delete, which names the pages with their state: live, draft (only a pending "Save only" holds it) or recycle bin
  (`content_elementTypeInUseOn`, the first five, then how many more). Blocks no page reaches (a value of a property or
  composition taken off the page's type held them, or a block inside such a block) are deleted with the type, with
  everything below them, their drafts and tag links, in its transaction. The climb from a block to its page goes as
  deep as the stored chain does (a chain that loops ends by a cycle check per start, ZA-689), and a page whose stored tree is over the walk's limits (data saved before they were
  enforced) counts every block below it that the walk did not reach as reached, at any depth (ZA-664, ZA-672). Pages are
  walked a hundred at a time, a level of all of them in one load, and the values naming unreached blocks are found
  fifty blocks per query (each id as written lower and upper case, no LOWER(), matched ignoring case: ZA-681, ZA-691).
- **What uses a type** (RB.7, Umbraco's `GetComposedOf` and content counts), through `QueryContentTypesAsync`, not a
  new `IContentService` member: `QueryContentTypesParameters.UsingCompositionId` lists the types that use a
  composition (page and element types alike, by name), and `IncludeUsage` fills each type's `ContentType.Usage`
  (`ContentTypeUsage`, not stored or serialised): its pages (drafts and the recycle bin included, the recycled
  counted apart) and, for an element type, its blocks as live, draft only, recycled and unreached, by the walk above
  (for a screen that says what uses a type, not a hot path). The composition delete's in-use check is an existence
  query.
- **Taking off a property, a tab or a composition deletes its data** (RB.5, COMP-3, the Umbraco way:
  `ContentTypeRepositoryBase.DeletePropertyType` deletes a removed property's data). The type save compares the
  type's properties before and after (`ContentTypeCompositions`), and for a composition those of every type using it,
  and in the same transaction deletes, on every page and block of those types (the recycle bin included): the values
  of the properties they no longer have, the same values in their pending drafts, the blocks those values held (walked
  with the old definition) with everything below them, except blocks the item's other values still reach (walked
  with the new one, ZA-677), and the tag links the removed values gave. The save hooks see every row;
  what it removes is read inside the save's transaction (ZA-690).
  `SaveContentTypeParameters.ImpactOnly` is a dry run: the save checks the type and sets
  `SaveContentTypeParameters.RemovalImpact` (`ContentTypeRemovalImpact`: pages, changed blocks, values, deleted
  blocks) without storing anything or changing the type it is given (it works on a copy), for a warning that asks
  first; a real save sets it too. Before this, the values stayed (the site still served them) until each page's next save dropped them
  without a word, and their blocks were never deleted. A version restore leaves out a removed property's value (RB.2),
  and so does a page saved from a copy opened before the removal. A value with no property id (set by code by its
  alias) gets the id of the property with that alias when the page is saved, so a rename or removal reaches it
  (ZA-676); values stored before with none get theirs from the daily clean-up, once per site (`PropertyValueIdCheck`,
  ZA-683). A save from a copy of the type older than the stored one (its `DateUpdated`) is refused when it
  would delete anything (ZA-662); a save gives the caller's copy the stored stamp, and a save that changes only the
  type's parent (the tree's Move) keeps it, so a type page open through a Move is not an outdated copy.

## Audit

`SaveChangesAndLog` does **not** write audit rows ("Log" = error logging). A change stages its audit row on its own
context (`dbContext.Audits.Add`) before the one `SaveChangesAndLog` that writes the change, so the save writes both
or neither: a change a save hook refuses, or one that fails, leaves no row, and a hook that refuses the row stops the
change (rule 5 above; ZA-012, ZA-800, ZA-801):

- `user.StageAudit(entity, name, AuditAction.X, dbContext)` (internal, `Extensions/AuditExtensions.cs`) — the
  Language, Media and Tag services, `MembershipService.DeleteUserAsync` and
  `ContentPublishingService.UnpublishContentAsync` ("… Unpublished …"); in a media transaction, or the unpublish's,
  the row is rolled back with the change.
- staged inline, with the same wording — `ContentService`, `SeoService`, `LanguageService.DeleteLanguageAsync`,
  `TagService.SaveTagItemAsync`; and `ContentVersioningService.PublishVersionAsync` (a restore, "… Restored … to
  version N"), on an unpublished page's own save, or on a published page's draft as
  `SaveContentParameters.DraftAuditDescription`.
- after the change, through `IAuditService` in a save of its own — only the account changes in
  `MembershipService.Profile.cs`, which Identity's `UserManager` saves, not `SaveChangesAndLog`. The public
  `user.AddAudit(entity, name, AuditAction.X, auditService, cancellationToken)` writes a row this way, for a site's
  own code; code that saves through `SaveChangesAndLog` stages its row instead.

All name the caller from `ICurrentUserAccessor`; with nobody signed in no audit row is written. The exception is the
version restore: it names the user in `PublishContentVersionParameters.PublishedByUserId` (the admin passes the
signed-in user), and with none it still writes its row, as "Unknown Restored …".

Audit rows older than 90 days are removed by the daily job (`CleanupOldAuditsAsync`, one `DELETE` in the database).

## Background jobs (Roadmap D61)

ZauberCMS runs two hosted jobs, each with a switch under `Zauber:Jobs` (on by default; read when the site starts,
`IOptions<ZauberSettings>`, so `Configure<ZauberSettings>` in code works too). A job that is off logs one line at
start-up and does nothing else.

| Key | Job | What it does |
| --- | --- | --- |
| `Zauber:Jobs:DailyCleanup` | `DailyJob` (Core) | First run five minutes after start-up, then daily: audit rows older than 90 days, orphaned related-content links, page versions beyond `ContentVersionsToKeep`; then the one-off steps after an update (below). Writes to the shared database. |
| `Zauber:Jobs:SitemapGenerator` | `SitemapGeneratorService` (Components) | At start-up, every six hours, at once on the server where the Sitemaps page changed a sitemap, and within two minutes of a change saved on another server (the stored list's `DateUpdated`, D484): writes each sitemap set up in the admin to an XML file at the top of this server's web root, leaves out a page restricted to members (on the page or under an ancestor, D482) and a page under one that is not published or is in the recycle bin (ZA-960), and removes the files it wrote that no sitemap names any more (deleted or renamed; D451). Those files are not static web assets (D480). |

Several servers on one database: keep `DailyCleanup` on one server and turn it off on the others (like Umbraco's
scheduled jobs, which run on its "scheduling publisher" server only). Keep `SitemapGenerator` on wherever the
sitemap file is served from: on each server, or on one when the web root is shared. The sitemap generator records
the files it wrote per server and web root (a `GlobalData` row `SeoSitemapFiles:{machine}:{hash of the web root}`,
D451, saved before a file's first write), so each server removes its own copies. The others notice the stored list's
`DateUpdated` within two minutes and run then, as well as at the six-hourly run (D484). A page that has roles of its
own, or sits under a page that has, is left out of the file (D482), and so is one under a page that is unpublished or
in the recycle bin, which the front end doesn't serve (ZA-960). The files are not part of the site's static web
assets: `ZauberCMS.targets` keeps a top-level `wwwroot/*.xml` the project did not name out of the build, so removing
one answers 404 and a published site does not ship a stale copy (D480). It
never writes over or removes a file it did not write: a site's own file of a sitemap's name is left and that sitemap
not written (logged); a sitemaps.org file from before it kept the record is taken on when a sitemap still names it,
and one of a sitemap deleted before is removed by hand once. A stored list it cannot read writes and removes nothing.
The Redis cache-clear listener
(`ICacheInvalidationBus`) is not a job and runs on every server. Both jobs do nothing while the site has no database.

**One-off steps after an update (D290).** A data fix that has to read files, or may take long, is not done in the
start (the migrations and `ISeedData` run there, before the site serves): the daily clean-up runs it, in the
background, on the server that runs the clean-up. Each records its progress in a `GlobalData` row and is done once
per site; a run stopped by a shutdown carries on at the next one. Today there are two:

- **Property ids of stored values (`PropertyValueIdCheck`, ZA-683).** A value code stored by its alias only (no
  `ContentTypePropertyId`) gets the id of the property with that alias on its item's type, so a rename or removal of
  the property reaches it (Roadmap PB). In batches of 500 values by id (ZA-687), each saved through `SaveChangesAndLog`
  with the progress (the last id done, what it filled and left) in the `GlobalData` row `ZauberPropertyValueIdsFilled`,
  so no save is long and a run stopped part-way carries on at the next one; the row says when it is done, once per
  site. Then the pending drafts' values (`UnpublishedContent`, JSON), 500 drafts at a time, the same way by alias on the
  draft's type (ZA-688). A draft is written whole, so each drafts batch reads and writes inside one repeatable-read
  transaction: an editor's save of one of them meanwhile waits for it (SQL Server, SQLite) or fails the batch
  (PostgreSQL, carried on at the next run), and is never overwritten by the batch's older copy (ZA-699). A value whose
  alias its type does not have is left.

- **Image sizes (`MediaSizeCheck`, ZA-405).** Images uploaded before D250 recorded the size they are stored at, so a
  photo stored on its side (EXIF orientation 5 to 8) has its width and height the wrong way round. Each JPEG, PNG and
  WebP item, recycled ones included, is opened through the storage provider (`IStorageProvider.OpenFileAsync`) and
  probed with the resizer's codec (`OrientingImageCodec`, the size as shown); an item whose size differs is saved
  with the probed one, 100 at a time through `SaveChangesAndLog` (the media save hooks run; a refused batch is saved
  row by row, so a row a hook refuses costs only itself; an item given a new file in the meantime keeps the new
  file's size). A missing or unreadable file, or one slower than two minutes, is logged at Warning and left. The row
  `ZauberMediaSizesChecked` holds the progress and counts (checked, corrected, not read, not saved) and, once done,
  `CompletedOn`; delete it to run the check again. With no storage provider, or one that cannot read its files back
  (it keeps `OpenFileAsync`'s default, which throws `NotSupportedException`), the check waits: one warning, the
  reason in the row, the items left, and it tries again each day.
  Rich text written before keeps the `width` and `height` it was given: insert the image again to change them.

## AppState events

- Services raise: content deletes, media saves/deletes/restores (after the save succeeded, once — ZA-013).
- Admin components raise after a successful service call: content saves, content-type and user events
  (`ContentEditor`, `ContentTypeEditor`, `UserEditor`, context menus). A role's save and delete raise
  `NotifyUserChanged(null, …)` (Users has one event; the Users tree and an open role page listen to it, D473); the
  Structure trees' Delete raises `NotifyContentTypeDeleted` with the type, which an open page of it leaves on.
- Don't raise the same event in both places. When adding a service-side notify, remove the component-side one.

## Validation

`ValidateService<T>` runs the discovered `IValidate<T>`s; it is **UI-side** (Radzen notifications and the admin's
forms, so it is in ZauberCMS.Components with its Core namespace, Roadmap D51) and called by editors before saving.
`CanSave(item, validation, notify: false)` shows what they found on the form, each message under its field and the
others in its summary (Docs/AdminUI.md "Validation next to the field"), and no toast (UI guide §6.7, RV-122);
`CanSave(item, validation)` adds D273's one "Not saved" notification (the user page's roles save, whose roles a
refusal drops; AdminUI.md "Validation next to the field");
`CanSave(item)`, with no form, shows them in the "Not saved" toast; `ValidateAsync(item)` gives the combined `ValidateResult` and shows nothing. FluentValidation's `IValidator<T>` runs where a form asks for it (an
`EditForm` with `<FluentValidationValidator/>`, or `FormValidation.Add(validator.Validate(model))`), not in
`ValidateService` (D233). Services do not call it — put invariants that must hold for every caller in the service
itself. For example `SaveLanguageDictionaryAsync` refuses a key another dictionary item has, in any case
(`languages_dictionaryKeyExists`, keyed to `Key`; ZA-319, Roadmap D203), whoever calls it.

**A message about one field (D230).** An `IValidate<T>` writes `result.AddFieldError(field, text["…"])` for a
field and `result.AddError(text["…"])` (or `ErrorMessages.Add`, as validators always have) for the item as a whole;
`IsValid` and `AllMessages` read both. A service writes `handlerResult.AddMessage(text["…"], ResultMessageType.Error,
field)` (`ResultMessage.Field`). The field's key is the property's name (`nameof(Content.Url)`), a FluentValidation
path (`User.UserName`), or a `ValidationFields` key for what has no property of its own: a page's, media item's or
user's property value (`PropertyValue(propertyTypeId)`), a property's name on a content type or role
(`PropertyName(id)`) or validation (`PropertyValidation(id)`), a dictionary item's text in a language
(`DictionaryText(languageId)`). ASP.NET Identity's errors become messages keyed by their code with
`errors.ToResultMessages(passwordField, currentPasswordField)`. A message without a field reaches the person as before.

**A property's validation (D270).** A `PropertyType` (a content type's or role's property) may be required, with a
message of its own (`RequiredMessage`), and may have a pattern (`ValidationPattern`, a .NET regular expression) with
a message of its own (`ValidationPatternMessage`), as Umbraco's property "Validation" has them; they are stored in
the property's JSON (no migration). `ValidateContent` (pages and blocks, the compositions' properties too) and
`ValidateUser` (the roles' properties) refuse a required value that is empty and a value that does not match,
keyed `PropertyValue(id)`, with the property's message as written or ZauberCMS's. A page's property with no stored
value (one added to the type after the page was saved) is empty to `ValidateContent`, as the editor's row for it is,
so the tree's Publish refuses it when it is required (ZA-720). `PropertyPatterns`
(`ZauberCMS.Core.Shared.Validation`) holds the rules for a site's own validator: `Match` is `Regex.IsMatch` (anywhere
in the value unless the pattern has `^…$`), with `MatchTimeout` (2 seconds) and `RegexOptions.CultureInvariant`; an
empty value is not checked (that is "required"'s); a pattern that times out or cannot be read refuses the value and
says so; `EmailAddress`, `Number` and `Url` are Umbraco's presets, matching the whole value. `ValidateContentType` and
`ValidateRole` refuse a pattern .NET cannot read (`PropertyValidation(id)`), so it never reaches a page. Not checked
by the services (as Umbraco's `ContentService` does not): an import or a site's code that saves a page directly.

**A page's blocks (UI redesign R4.18, Lee's B5).** `SaveContentParameters.ValidateBlocks` asks `SaveContentAsync` to
check every block and settings row the item's new values reach, opened in the editor or not, with the discovered
`IValidate<Content>` (a property's Required and pattern through `ValidateContent`, and a site's own validators), as the
admin checks a block in its panel. One with a problem refuses the save: nothing is stored, and each problem is an error
keyed `ValidationFields.BlockPropertyValue(blockId, propertyId)` (`Guid.Empty` for one about the block as a whole; a
settings row's under its block, with the settings field's property), with the Block Lists' own refusals (BlockListEditor.md §12). A block the values no longer reach is not
checked, and a block's name is not (a block has no name box). The check reads nothing per block: the save's walk has
every row's values, one query a level, and each type's properties are read once for the run
(`ValidateContent.PropertiesOfType`, internal); a tree over the 5,000-block cap is refused before. It is off by
default, so an import, a starter kit, the installer, a version restore and a site's own code save as they did (updates
are safe, D270 above); the admin's editor (Save, Save and publish, Save and preview), the tree's Publish and publish
with descendants set it. `SaveContentParameters.CheckBlocksOnly` runs the same checks of the blocks (the tree's limits
and owners, the lists' rules and, with `ValidateBlocks`, the values) and stores nothing, no version and no audit row:
the editor asks it when the page is refused in the browser, so one summary lists every problem (Umbraco's backoffice
validates the whole value, blocks included, without saving the same way). The page's own fields, place, URL and
publish rules are not part of it.

**Domains (D274).** `SaveDomainAsync` refuses an empty domain, one no request could match (`DomainMatching.IsValid`:
a host name or IP address, a port 1–65535 and a path if given, no spaces), one longer than its column (350), one
another domain row has (matched as requests are: scheme, case and slashes ignored), keyed `Url`, and a missing or
unknown language, keyed `LanguageId`. The SEO service's redirect refusals are keyed too: `ToUrl` (not a valid target,
or one that would loop) and `FromUrl`.
