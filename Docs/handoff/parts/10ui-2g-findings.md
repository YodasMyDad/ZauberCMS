### ZA-600 [Low/High] A sitemap file in the project's wwwroot at build time is served empty after the generator removes it
- Where: `ZauberCMS.Core/ZauberSetup.cs` (`app.MapStaticAssets()` after `UseStaticFiles`), the static web assets build of a site whose `wwwroot` holds a generated `{name}.xml` · Category: C · Unit: U1 · Since: 2026-11-29 (Phase 10ui-2g, seen on the dev site) · Roadmap: Phase 12
- Issue / Trigger: run the site locally (the generator writes `blog.xml` into the project's `wwwroot`), then build or
  publish: the file becomes a static web asset with an endpoint. Once the sitemap is deleted or renamed, the generator
  removes the file (D451) and `/blog.xml` answers 200 with an empty body instead of 404 (seen: it was 404 after a
  rebuild without the file). A published copy also ships the stale file.
- Fix: keep generated sitemap files out of the static web assets (a `ZauberCMS.targets` exclusion of the web root's
  top-level `*.xml` that no project file names, or the generator writing to a folder of its own served by a file
  provider), and `.gitignore` them in the template and `ZauberCMS.Web`. Test: a template smoke step.

### ZA-601 [Low/High] Global Settings saves the whole copy it loaded, undoing a change made since
- Where: `ZauberCMS.Components/Admin/SettingsSection/GlobalSettings.razor` (`SaveGlobalSettings(GlobalSettingsModel)`), `LanguageService.FollowCodeChangeAsync` (D433) · Category: C · Unit: U-admin Settings · Since: 2026-11-29 (Phase 10ui-2g audit, older) · Roadmap: Phase 12
- Issue / Trigger: Global Settings open while a language's culture is changed (D433 moves the default language to the
  new code), or while another admin saves the settings: the next save writes the page's old copy back, so the default
  language names a code no language has and pages without one lose their culture.
- Fix: save only the fields the page changed onto the stored settings (as D452 does for the sitemaps), or refuse a
  stale copy by its `DateUpdated` with "changed by someone else". Test: two saves from one loaded copy.

### ZA-602 [Low/High] Pages restricted to members are listed in the public sitemap
- Where: `ZauberCMS.Components/Seo/Startup/SitemapGeneratorService.cs` (`AddPageToSitemap`: no check of the page's `ContentRoles`) · Category: D · Unit: U9 · Since: 2026-11-29 (Phase 10ui-2g audit, older) · Roadmap: Phase 12
- Issue / Trigger: a page under Public access (members only) has its address in `/{sitemap}.xml`, so search engines
  are told about it and get the login page.
- Fix: leave out a page that has roles of its own or under an ancestor (as the front end decides access), with a test.

### ZA-603 [Low/Medium] A version whose block is of an element type deleted since cannot be restored
- Where: `ZauberCMS.Core/Content/Services/ContentVersioningService.cs` (`RestoreBlockListContentAsync`: a block made again from its snapshot keeps `ContentTypeId`) · Category: C · Unit: U4 · Since: 2026-11-29 (Phase 10ui-2g audit, older) · Roadmap: Phase 12
- Issue / Trigger: a block removed from its page (deleted with it), its element type deleted, then a version from
  before restored: the block is inserted with a type that is not there and the restore fails on the foreign key with
  the database's message (as ZA-585 did for its language).
- Fix: leave out (with a warning in the result) a snapshot whose type is gone, and its value from the property that
  pointed at it. Test: the restore after the type's delete.
