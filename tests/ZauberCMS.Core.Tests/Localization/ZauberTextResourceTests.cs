using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.Extensions.Logging.Abstractions;
using ZauberCMS.Components.Editors;
using ZauberCMS.Core.Localization;

namespace ZauberCMS.Core.Tests.Localization;

/// <summary>
/// The guard of Roadmap Phase 10h (D37, D94): ZauberCMS's text resources and the code that asks for them stay in
/// step. Each key is named after its file (<c>General.resx</c> holds <c>general_*</c>) and is in one file only;
/// every key the code asks for (a literal <c>L["area_name"]</c> / <c>text["area_name"]</c>, or a sentence with a
/// count, <c>L.Plural("area_name", count)</c>, whose forms are <c>area_name_one</c>, <c>area_name_other</c>, …,
/// D170) is in the English files (Core's keys in Core's own); every English text is in the built assemblies; and the
/// folders already converted keep no hard-coded text. The files are read from the repository (Docs/AdminUI.md
/// "Localisation").
/// </summary>
public partial class ZauberTextResourceTests
{
    private const string CoreProject = "ZauberCMS.Core";
    private const string ComponentsProject = "ZauberCMS.Components";
    private static readonly string[] Projects = [CoreProject, ComponentsProject];

    // The projects whose code asks for keys: the umbrella's Routes.razor too, which has no files of its own (ZA-303)
    private static readonly string[] CodeProjects = [CoreProject, ComponentsProject, "ZauberCMS"];

    // A key with placeholders read without arguments, its placeholders filled by the code after it (ZA-303); the
    // wrappers EmailHtml.Paragraph and InstallerMarkup.WithCode are counted with their own arguments instead
    private static readonly HashSet<string> FormattedByCaller =
    [
        "ZauberCMS.Components/Admin/Layout/CurrentUserPanel.razor: layout_signInWith", // split at {0} round a link
        "ZauberCMS.Components/Admin/Layout/CurrentUserPanel.razor: layout_emailLinkSent", // split at {0} round the address
        "ZauberCMS.Components/Admin/AdminNoAccess.razor: layout_noSectionAccessDetail", // split at {0} round the section name in bold (j06-b)
        "ZauberCMS.Components/Admin/Layout/AdminReconnectModal.razor: layout_reconnectingCountdown", // split at {0} round Blazor's live countdown span
        "ZauberCMS.Components/Editors/MultipleMediaUpload.razor: media_fileRefusedRow", // {0} in bold, {1} put in by the caller (R6.2)
        "ZauberCMS.Components/Editors/Settings/RichTextEditorSettings.razor: editors_rteSettingsInfo", // the settings line's own sentence: PropertySettingsInfo puts {0} and {1} in bold (f10-n)
    ];

    // The folders whose text is converted: their files may not keep hard-coded text. Not recursive: each folder is
    // listed. Each part of Phase 10h adds its folders in its own block, so the parts merge without touching each
    // other's lines.
    private static readonly string[] ConvertedFolders =
    [
        // 10h-1
        "ZauberCMS.Components/Admin/Dashboards",
        "ZauberCMS.Components/Admin/Shared",
        "ZauberCMS.Components/Admin/Shared/Dialogs",
        "ZauberCMS.Components/ContentComponents",
        "ZauberCMS.Components/ContextMenus",
        "ZauberCMS.Components/ContextMenus/ContentMenus",
        "ZauberCMS.Components/ContextMenus/MediaMenus",
        "ZauberCMS.Components/ContextMenus/MediaRecycleBinMenus",
        "ZauberCMS.Components/ContextMenus/RecycleBinMenus",
        "ZauberCMS.Components/ContextMenus/SectionNavGroups",
        "ZauberCMS.Components/ContextMenus/SettingsMenus",
        "ZauberCMS.Components/ContextMenus/Structure",
        "ZauberCMS.Components/Core/Content/Interfaces",
        "ZauberCMS.Components/Core/Extensions",
        "ZauberCMS.Components/Core/Media/Services",
        "ZauberCMS.Components/Core/Sections/Interfaces",
        "ZauberCMS.Components/Core/Shared/Services",
        "ZauberCMS.Components/DataSources",
        "ZauberCMS.Components/Modal",
        "ZauberCMS.Components/Modal/Configuration",
        "ZauberCMS.Components/Modal/Services",
        "ZauberCMS.Components/Shared",
        "ZauberCMS.Components/Startup",
        "ZauberCMS.Components/Trees",

        // 10h-2
        "ZauberCMS.Components/Admin/ContentSection",
        "ZauberCMS.Components/Admin/ContentSection/Dialogs",
        "ZauberCMS.Components/Admin/ContentSection/Navigation",
        "ZauberCMS.Components/Admin/MediaSection",
        "ZauberCMS.Components/Admin/MediaSection/Buttons",
        "ZauberCMS.Components/Admin/MediaSection/Dialogs",
        "ZauberCMS.Components/Admin/MediaSection/Navigation",
        "ZauberCMS.Components/Editors/Dialogs",
        "ZauberCMS.Components/Editors/Dialogs/Models",
        "ZauberCMS.Components/Editors/Dialogs/RichTextEditor",
        "ZauberCMS.Components/Seo",
        "ZauberCMS.Components/Seo/Dialogs",
        "ZauberCMS.Components/Seo/Models",
        "ZauberCMS.Components/Seo/Navigation",
        "ZauberCMS.Components/Seo/Startup",
        "ZauberCMS.Core/Content",
        "ZauberCMS.Core/Content/Interfaces",
        "ZauberCMS.Core/Content/Mapping",
        "ZauberCMS.Core/Content/Models",
        "ZauberCMS.Core/Content/Parameters",
        "ZauberCMS.Core/Content/Services",
        "ZauberCMS.Core/Content/Validation",
        "ZauberCMS.Core/Media",
        "ZauberCMS.Core/Media/Interfaces",
        "ZauberCMS.Core/Media/Mapping",
        "ZauberCMS.Core/Media/Middleware",
        "ZauberCMS.Core/Media/Models",
        "ZauberCMS.Core/Media/Parameters",
        "ZauberCMS.Core/Media/Services",
        "ZauberCMS.Core/Media/Validation",
        "ZauberCMS.Core/Providers",
        "ZauberCMS.Core/Seo",
        "ZauberCMS.Core/Seo/Checks",
        "ZauberCMS.Core/Seo/Interfaces",
        "ZauberCMS.Core/Seo/Mapping",
        "ZauberCMS.Core/Seo/Models",
        "ZauberCMS.Core/Seo/Parameters",
        "ZauberCMS.Core/Seo/Services",

        // 10h-3
        "ZauberCMS.Components/Editors",
        "ZauberCMS.Components/Editors/Components",
        "ZauberCMS.Components/Editors/Interfaces",
        "ZauberCMS.Components/Editors/Models",
        "ZauberCMS.Components/Editors/Settings",
        "ZauberCMS.Components/Editors/ToolbarItems",
        "ZauberCMS.Core/Data",
        "ZauberCMS.Core/Data/Interfaces",
        "ZauberCMS.Core/Data/Mapping",
        "ZauberCMS.Core/Data/Models",
        "ZauberCMS.Core/Data/Parameters",
        "ZauberCMS.Core/Data/Services",
        "ZauberCMS.Core/Extensions",
        "ZauberCMS.Core/Installer",
        "ZauberCMS.Core/Installer/Components",
        "ZauberCMS.Core/Installer/Interfaces",
        "ZauberCMS.Core/Installer/Middleware",
        "ZauberCMS.Core/Installer/Models",
        "ZauberCMS.Core/Installer/Parameters",
        "ZauberCMS.Core/Installer/Services",
        "ZauberCMS.Core/Shared",
        "ZauberCMS.Core/Shared/Comparers",
        "ZauberCMS.Core/Shared/Interfaces",
        "ZauberCMS.Core/Shared/Mapping",
        "ZauberCMS.Core/Shared/Models",
        "ZauberCMS.Core/Shared/Services",
        "ZauberCMS.Core/Shared/Validation",
        "ZauberCMS.Core/Shared/Validation/Interfaces",
        "ZauberCMS.Core/Shared/Validation/Models",

        // 10h-4
        "ZauberCMS/Components",
        "ZauberCMS.Components/Account/Pages",
        "ZauberCMS.Components/Account/Shared",
        "ZauberCMS.Components/Admin", // AdminIndex, DynamicContentProperty (converted at the 10h merge)
        "ZauberCMS.Components/Admin/Layout",
        "ZauberCMS.Components/Admin/SettingsSection",
        "ZauberCMS.Components/Admin/SettingsSection/Dialogs",
        "ZauberCMS.Components/Admin/SettingsSection/Navigation",
        "ZauberCMS.Components/Admin/StructureSection",
        "ZauberCMS.Components/Admin/StructureSection/Dialogs",
        "ZauberCMS.Components/Admin/StructureSection/Navigation",
        "ZauberCMS.Components/Admin/UsersSection",
        "ZauberCMS.Components/Admin/UsersSection/Dialogs",
        "ZauberCMS.Components/Admin/UsersSection/Navigation",
        "ZauberCMS.Components/Controllers",
        "ZauberCMS.Components/Pages",
        "ZauberCMS.Core/Audit/Services",
        "ZauberCMS.Core/Email",
        "ZauberCMS.Core/Email/Services",
        "ZauberCMS.Core/Languages",
        "ZauberCMS.Core/Languages/Services",
        "ZauberCMS.Core/Languages/Validation",
        "ZauberCMS.Core/Membership",
        "ZauberCMS.Core/Membership/Authentication",
        "ZauberCMS.Core/Membership/Claims",
        "ZauberCMS.Core/Membership/Middleware",
        "ZauberCMS.Core/Membership/Models",
        "ZauberCMS.Core/Membership/Parameters",
        "ZauberCMS.Core/Membership/Services",
        "ZauberCMS.Core/Membership/Stores",
        "ZauberCMS.Core/Membership/Validation",
        "ZauberCMS.Core/Sections/Authorization",
        "ZauberCMS.Core/Sections/Services",
        "ZauberCMS.Core/Security/Services",
        "ZauberCMS.Core/Tags/Services",
    ];

    // Text in a converted folder that is not for a reader to read, "file: text" (the file relative to the repository).
    private static readonly HashSet<string> NotText =
    [
        // ZA-822: the content workspace's markup is in RenderFragments in its @code (P3a, R3.6), where the C# scan reads
        // its Razor attributes: inputs' names and values read from the page, not text
        "ZauberCMS.Components/Admin/ContentSection/ContentEditor.razor: Name",
        "ZauberCMS.Components/Admin/ContentSection/ContentEditor.razor: Url",
        "ZauberCMS.Components/Admin/ContentSection/ContentEditor.razor: HideFromNavigation",
        "ZauberCMS.Components/Admin/ContentSection/ContentEditor.razor: ContentDateCreated",
        "ZauberCMS.Components/Admin/ContentSection/ContentEditor.razor: contentEditorView",
        "ZauberCMS.Components/Admin/ContentSection/ContentEditor.razor: @property.Name",
        "ZauberCMS.Components/Admin/ContentSection/ContentEditor.razor: @property.Description",
        "ZauberCMS.Components/Admin/ContentSection/ContentEditor.razor: @ancestor.Name",
        "ZauberCMS.Components/Admin/ContentSection/ContentEditor.razor: @CrumbName",
        "ZauberCMS.Components/Admin/ContentSection/ContentEditor.razor: @LoadRegionName",
        // R3.8 (P3n): the summary's title is read through L.Plural
        "ZauberCMS.Components/Admin/ContentSection/ContentEditor.razor: @SummaryTitle",
        // R7.7 (p7c): the user page's cards are RenderFragments in its @code, as the content workspace's (ZA-822): an
        // input's name, and a role's property's name and description, which are the site's
        "ZauberCMS.Components/Admin/UsersSection/UserEditor.razor: Email",
        "ZauberCMS.Components/Admin/UsersSection/UserEditor.razor: @property.Name",
        "ZauberCMS.Components/Admin/UsersSection/UserEditor.razor: @property.Description",
        // 10h-1

        // 10h-2
        // an example address
        "ZauberCMS.Components/Editors/Dialogs/ContentLinkDialog.razor: https://example.com",
        // stored: a new content type's default tab name (shown through content_systemTab)
        "ZauberCMS.Core/Content/Models/ContentType.cs: System",
        // stored and shown later as data: audit descriptions and version comments (rule 9)
        "ZauberCMS.Core/Content/Services/ContentService.cs: {user.Name} {action} {name ?? string.Empty}",
        "ZauberCMS.Core/Content/Services/ContentService.Delete.cs: Recycle Binned",
        "ZauberCMS.Core/Content/Services/ContentService.Domains.cs: Domain ({domain.Url})",
        "ZauberCMS.Core/Content/Services/ContentService.Domains.cs: Redirect ({redirect.FromUrl} -> {redirect.ToUrl})",
        "ZauberCMS.Core/Content/Services/ContentVersioningService.cs: {userName ?? ",
        "ZauberCMS.Core/Content/Services/ContentVersioningService.cs: Restored from version {version.VersionNumber}",
        "ZauberCMS.Core/Seo/Services/SeoService.cs: Redirect ({redirect.FromUrl} -> {redirect.ToUrl})",
        "ZauberCMS.Core/Seo/Services/SeoService.cs: {user.Name} {action} {name ?? string.Empty}",
        "ZauberCMS.Core/Content/Services/ContentService.Save.cs: Draft saved - unpublished changes",
        "ZauberCMS.Core/Content/Services/ContentService.Save.cs: Content updated and published",
        "ZauberCMS.Core/Content/Services/ContentService.Save.cs: Content created and published",
        "ZauberCMS.Core/Content/Services/ContentService.Save.cs: Content updated",
        "ZauberCMS.Core/Content/Services/ContentService.Save.cs: Content created",
        "ZauberCMS.Core/Content/Services/ContentService.Tree.cs: Draft saved - unpublished changes",
        "ZauberCMS.Core/Content/Services/ContentService.Tree.cs: Content updated and published",
        "ZauberCMS.Core/Content/Services/ContentService.Tree.cs: Content created and published",
        "ZauberCMS.Core/Content/Services/ContentService.Tree.cs: Content updated",
        "ZauberCMS.Core/Content/Services/ContentService.Tree.cs: Content created",
        // log messages on the line after the logger call
        "ZauberCMS.Core/Content/Services/ContentService.Delete.cs: Permanent delete of content {ContentId} also deleted {DescendantCount} recycled item(s) below it",
        "ZauberCMS.Core/Content/Services/ContentService.Delete.cs: Successfully cleared RelatedContentId for {OrphanedCount} orphaned content items",
        "ZauberCMS.Core/Content/Services/ContentService.Routing.cs: The content finder {ContentFinder} named {ContentId} for {Address}, which is not a live page; ",
        "ZauberCMS.Core/Content/Services/ContentService.Routing.cs: The content finder {ContentFinder} gave the language {LanguageIsoCode}, which is not a culture; ",
        "ZauberCMS.Core/Content/Services/ContentService.Save.cs: Block list property '{PropertyAlias}' on content {ContentId} breaks its rules ({Problem})",
        "ZauberCMS.Core/Content/Services/ContentService.Tree.cs: Block list property '{PropertyAlias}' on content {ContentId} breaks its rules ({Problem}); it is saved as it was",
        "ZauberCMS.Core/Content/Services/NestedContentTree.cs: Two nested content reference providers for the editor {EditorAlias}: {Used} and {Ignored}",
        // exception messages on the line after the throw (ProviderService's constants are also the English of
        // the result messages, media_noStorageProvider and the email one)
        "ZauberCMS.Core/Seo/SeoHttp.cs: To check this site on a private address, set Zauber:SiteUrl.",
        "ZauberCMS.Core/Providers/ProviderService.cs: Media storage is not set up: Zauber:Plugins:StorageProvider is empty, so files cannot be stored or removed. ",
        "ZauberCMS.Core/Providers/ProviderService.cs: Set it to ZauberCMS.Core.Providers.DiskStorageProvider (the default) or to the full type name of an ",
        "ZauberCMS.Core/Providers/ProviderService.cs: Email is not set up: Zauber:Plugins:EmailProvider is empty, so no email can be sent. Set it to ",
        // a plain 401 body, written before the culture is set (D110)
        "ZauberCMS.Core/Media/Middleware/RestrictedMediaMiddleware.cs: Unauthorized access to media",
        // a plain 400 body for an image address, as ImageResize's and the crop step's are (Phase 10r, D255)
        "ZauberCMS.Core/Media/Middleware/ImageSignatureMiddleware.cs: The image address is not signed, or its signature does not match.",
        // the reason stored in the media size check's GlobalData row, read in the database as a log is (Phase 10v, D290)
        "ZauberCMS.Core/Media/MediaSizeCheck.cs: No storage provider is set (Zauber:Plugins:StorageProvider)",

        // 10h-3
        "ZauberCMS.Components/Editors/BlockListEditorProperty.razor: Failed to deserialize BlockListEditor value for property {Alias} on content {ContentId}", // a log message
        "ZauberCMS.Core/Data/AfterCommitHooks.cs: The after-commit hook {Hook} failed; the change it was told about is stored", // a log message
        "ZauberCMS.Core/Extensions/DbContextExtensions.cs: Save of {Type} abandoned by the save hook {Hook}", // a log message
        "ZauberCMS.Core/Extensions/AuditExtensions.cs: Recycle Binned", // an audit description: stored, shown as data (rule 9)
        "ZauberCMS.Core/Extensions/AuditExtensions.cs: Misc action on", // an audit description
        "ZauberCMS.Core/Installer/Components/InstallerPage.razor: ZauberCMS", // the product's name
        "ZauberCMS.Core/Installer/Components/InstallerAssets.cs: Segoe UI", // the stylesheet's font names
        "ZauberCMS.Core/Installer/Components/InstallerAssets.cs: Segoe UI Mono",
        "ZauberCMS.Core/Installer/Components/InstallerAssets.cs: Helvetica Neue",
        "ZauberCMS.Core/Installer/Components/InstallerAssets.cs: Cascadia Mono",
        // The public constant keeps the English; the form shows shared_validatorFailed
        "ZauberCMS.Core/Shared/Validation/EditContextFluentValidationExtensions.cs: Validation could not run. Try again, or contact your administrator.",

        // 10h-4
        "ZauberCMS.Components/Admin/Layout/CurrentUserPanel.razor: @shown.Text", // a localised message, shown
        "ZauberCMS.Components/Admin/Layout/UserProfile.razor: @ThemeSwitchText", // a localised text, shown (R2.10)
        "ZauberCMS.Components/Admin/StructureSection/ContentTypeEditor.razor: 1 && SelectedTabIndex", // a condition
        // Exceptions and logs whose literal goes on below the throw or log line
        "ZauberCMS.Components/Pages/EntryPage.razor: There is no published page at the error page address ({HttpContext.Request.Path}); ",
        "ZauberCMS.Core/Email/Services/EmailService.cs: The email link needs the site's address: set Zauber:SiteUrl (there is no request to take it from).",
        "ZauberCMS.Core/Membership/Services/MembershipService.Account.cs: Forgot your password\\",
        // Commented-out code
        "ZauberCMS.Core/Membership/IdentityComponentsEndpointRouteBuilderExtensions.cs: Unable to load user with ID '{userManager.GetUserId(context.User)}'.",
        "ZauberCMS.Core/Membership/IdentityComponentsEndpointRouteBuilderExtensions.cs: Authenticator Key",
        // Audit descriptions: stored and shown as data, English (Docs/AdminUI.md "Localisation" rule 9)
        "ZauberCMS.Core/Languages/Services/LanguageService.cs: Language ({language.LanguageCultureName})",
        "ZauberCMS.Core/Languages/Services/LanguageService.cs: Language Dictionary ({langDictionary.Key})",
        "ZauberCMS.Core/Languages/Services/LanguageService.cs: Language Dictionary ({langDict.Key})",
        // staged in the delete's own change (Phase 10ui-2e, D430)
        "ZauberCMS.Core/Languages/Services/LanguageService.cs: {user.Name} Deleted Language ({language.LanguageCultureName})",
        "ZauberCMS.Core/Membership/Services/MembershipService.Profile.cs: {caller.Name} {what}",
        "ZauberCMS.Core/Tags/Services/TagService.cs: Tag ({tag.TagName})",
        "ZauberCMS.Core/Tags/Services/TagService.cs: Created Tag Item (TagId: {tagId}) added",
        "ZauberCMS.Core/Tags/Services/TagService.cs: Deleted Tag Item (TagId: {tagItem.TagId}) removed",
        "ZauberCMS.Core/Tags/Services/TagService.cs: {user.Name} {action}",
        "ZauberCMS.Core/Membership/Models/Role.cs: System", // the system tab's name, stored with the role
        // The content workspace's render fragments, now in its @code (R3.4, R3.5): a form field's name, an id, and the
        // property's own name and description (data). Not for a reader
        "ZauberCMS.Components/Admin/ContentSection/ContentEditor.razor: Name",
        "ZauberCMS.Components/Admin/ContentSection/ContentEditor.razor: @property.Name",
        "ZauberCMS.Components/Admin/ContentSection/ContentEditor.razor: @property.Description",
        "ZauberCMS.Components/Admin/ContentSection/ContentEditor.razor: contentEditorView",
        "ZauberCMS.Components/Admin/ContentSection/ContentEditor.razor: Url",
        "ZauberCMS.Components/Admin/ContentSection/ContentEditor.razor: HideFromNavigation",
        "ZauberCMS.Components/Admin/ContentSection/ContentEditor.razor: ContentDateCreated",
        // The SEO pages' render fragments, in their @code (R7.5): the address box's id, and a row menu's title, which
        // is the redirect's From URL or the sitemap's name (data). Not for a reader to read as ZauberCMS's text
        "ZauberCMS.Components/Seo/SeoChecker.razor: @AddressId",
        "ZauberCMS.Components/Seo/SeoRedirects.razor: @(row.FromUrl ?? string.Empty)",
        "ZauberCMS.Components/Seo/SeoSitemaps.razor: @(sitemap.Name ?? string.Empty)",
    ];

    // Keys written ahead of the code that uses them (the part that converts that code takes its line out).
    private static readonly HashSet<string> NotUsedYet =
    [
    ];

    [Fact]
    public void D94_each_key_is_named_after_its_file_and_is_in_one_file_once()
    {
        var problems = new List<string>();
        var owners = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var file in ResourceFiles())
        {
            var prefix = char.ToLowerInvariant(file.Area[0]) + file.Area[1..] + "_";
            foreach (var group in file.Entries.GroupBy(e => e.Key).Where(g => g.Count() > 1))
            {
                problems.Add($"{file.Path}: {group.Key} is in the file {group.Count()} times");
            }

            foreach (var (key, _) in file.Entries)
            {
                if (!key.StartsWith(prefix, StringComparison.Ordinal) || !KeyName().IsMatch(key))
                {
                    problems.Add($"{file.Path}: {key} must be {prefix}camelCaseName");
                }

                if (file.Culture is null && !owners.TryAdd(key, file.Path))
                {
                    problems.Add($"{key} is in {owners[key]} and {file.Path}");
                }
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void D94_texts_are_trimmed_and_numbered_from_zero_and_a_translation_matches_its_English()
    {
        var files = ResourceFiles().ToList();
        var english = files.Where(f => f.Culture is null).SelectMany(f => f.Entries)
            .ToDictionary(e => e.Key, e => e.Value, StringComparer.Ordinal);
        var plurals = PluralGroups(english);
        var problems = new List<string>();
        foreach (var file in files)
        {
            foreach (var (key, value) in file.Entries)
            {
                if (value.Length == 0 || value != value.Trim())
                {
                    problems.Add($"{file.Path}: {key} is empty or starts or ends with white space");
                }

                // ZA-305: the admin wrote "Seo" over "SEO Checker" and "From Url" beside "URL"
                if (file.Culture is null && MixedCaseAcronym().Match(value) is { Success: true } acronym)
                {
                    problems.Add($"{file.Path}: {key} writes {acronym.Value}: SEO and URL are written in capitals");
                }

                // D170: "item(s)" was English's stand-in for plural forms
                if (file.Culture is null && OptionalPlural().IsMatch(value))
                {
                    problems.Add($"{file.Path}: {key} writes (s): write its plural forms and read it with Plural");
                }

                if (PluralFormName().IsMatch(key) || plurals.ContainsKey(key))
                {
                    continue; // PluralProblems
                }

                // ZA-986: "{0} of {1} pages" read with the indexer: the noun never agrees with the total it follows
                // ("1 of 1 pages"). A placeholder before a word in s alone can't be told from a verb ("{0} was", "{0}
                // goes"), so only this shape is refused
                if (file.Culture is null && CountOfTotal().Match(value) is { Success: true } counted)
                {
                    problems.Add($"{file.Path}: {key} writes \"{counted.Value}\" with no plural forms: write {key}_one and " +
                                 $"{key}_other with the total as the count ({{0}}) and read it with Plural");
                }

                var placeholders = Placeholders(value);
                if (placeholders.Count > 0 && placeholders.Max() != placeholders.Count - 1)
                {
                    problems.Add($"{file.Path}: {key}'s placeholders are not {{0}} to {{{placeholders.Count - 1}}}");
                }

                if (file.Culture is null)
                {
                    continue;
                }

                if (!english.TryGetValue(key, out var source))
                {
                    problems.Add($"{file.Path}: {key} is not in the English files");
                }
                else if (!Placeholders(source).SetEquals(placeholders))
                {
                    problems.Add($"{file.Path}: {key} has other placeholders than its English");
                }
            }
        }

        problems.AddRange(PluralProblems(files));
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void D170_the_guard_checks_every_plural_form_against_its_English_forms()
    {
        // The checks PluralProblems makes, on files of their own: each mistake below is reported once
        ResourceFile File(string? culture, params (string Key, string Value)[] entries) =>
            new($"Test{(culture is null ? string.Empty : "." + culture)}.resx", ComponentsProject, "Test", culture, entries);

        var problems = PluralProblems([
            File(null, ("test_items_one", "{1}: one item"), ("test_items_other", "{1}: {0} items"),
                ("test_noOther_one", "One"), // no _other
                ("test_gap_other", "{0} and {2}"), // {1} in no form
                ("test_few_few", "{0}"), ("test_few_other", "{0}"), // English has no few
                ("test_twice", "Bare"), ("test_twice_other", "{0} forms"), // a bare key beside its forms
                ("test_items_zero", "No items"), // English has no zero: "0 items" is other (ZA-320)
                ("test_split_other", "{0} split")),
            // ZA-323: a key's forms in two files (Core's and Components'): Core alone would lose one
            new ResourceFile("Split.resx", CoreProject, "Test", null, [("test_split_one", "One split")]),
            File("pl", ("test_items_few", "{1}: {0} elementy"), ("test_items_many", "{1}: {0} elementów {2}")), // {2}: past {1}
            File("fr", ("test_items_one", "{1} : {0} élément"), ("test_items_few", "{0}"), // French has no few
                ("test_items", "{0} éléments")), // a translation of the key itself, not its forms
            File("ar", ("test_items_zero", "{1}"), ("test_items_two", "{1} {0}"), ("test_unknown_one", "{0}")),
        ]).ToList();

        Assert.True(problems.Count == 10, string.Join(Environment.NewLine, problems));
        Assert.Contains(problems, p => p.Contains("Test.resx: test_items_zero is a form en does not have", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.StartsWith("test_split's English forms are in more than one file", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Contains("test_noOther_one is a plural form of test_noOther, which has no test_noOther_other", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.StartsWith("test_gap's English forms", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Contains("Test.resx: test_few_few is a form en does not have", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Contains("Test.resx: test_twice is a plural key", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Contains("Test.pl.resx: test_items_many has placeholders past {1}", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Contains("Test.fr.resx: test_items_few is a form fr does not have", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Contains("Test.fr.resx: test_items is a plural key", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Contains("Test.ar.resx: test_unknown_one is a plural form of test_unknown", StringComparison.Ordinal));
    }

    // D170: a plural form belongs to a key whose English has a _other, has no placeholder past its English forms'
    // last (a form may leave out the count, {0}, or another placeholder) and is a form its language has; a key's
    // English forms are in one file and together use every placeholder; a key with forms has no text of its own
    private static IEnumerable<string> PluralProblems(IReadOnlyList<ResourceFile> files)
    {
        var english = files.Where(f => f.Culture is null).SelectMany(f => f.Entries)
            .ToDictionary(e => e.Key, e => e.Value, StringComparer.Ordinal);
        var plurals = PluralGroups(english);
        foreach (var file in files)
        {
            foreach (var (key, value) in file.Entries)
            {
                if (plurals.ContainsKey(key))
                {
                    yield return $"{file.Path}: {key} is a plural key in English: write its forms ({key}_one, {key}_other, …)";
                }

                if (PluralFormName().Match(key) is not { Success: true } form)
                {
                    continue;
                }

                var group = form.Groups["base"].Value;
                if (!plurals.TryGetValue(group, out var arguments))
                {
                    yield return $"{file.Path}: {key} is a plural form of {group}, which has no {group}_other in the English files";
                }
                else if (Placeholders(value).Any(p => p >= arguments))
                {
                    yield return $"{file.Path}: {key} has placeholders past {{{arguments - 1}}}, its English forms' last";
                }

                var category = CldrPluralRules.ParseCategory(form.Groups["form"].Value);
                var culture = CultureInfo.GetCultureInfo(file.Culture ?? "en");
                if (!CldrPluralRules.Categories(culture).Contains(category))
                {
                    yield return $"{file.Path}: {key} is a form {culture.Name} does not have (it has " +
                                 $"{string.Join(", ", CldrPluralRules.Categories(culture))})";
                }
            }
        }

        foreach (var (group, arguments) in plurals)
        {
            // A key is in one file (D91): a sentence's forms too, or Core without Components' files loses some (ZA-323)
            var homes = files.Where(f => f.Culture is null && f.Entries.Any(e =>
                    PluralFormName().Match(e.Key) is { Success: true } m && m.Groups["base"].Value == group))
                .Select(f => f.Path).ToList();
            if (homes.Count > 1)
            {
                yield return $"{group}'s English forms are in more than one file: {string.Join(", ", homes)}";
            }

            var used = english.Where(e => PluralFormName().Match(e.Key) is { Success: true } m && m.Groups["base"].Value == group)
                .SelectMany(e => Placeholders(e.Value)).Append(0).ToHashSet();
            if (used.Count != arguments)
            {
                yield return $"{group}'s English forms do not use every placeholder from {{1}} to {{{arguments - 1}}}";
            }
        }
    }

    // Each plural key of the English files (the base of an English key_other) with the arguments it is read with:
    // the count ({0}) and every placeholder of its English forms (D170)
    private static Dictionary<string, int> PluralGroups(IReadOnlyDictionary<string, string> english)
    {
        var groups = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var (key, value) in english)
        {
            if (PluralFormName().Match(key) is { Success: true } form)
            {
                var group = form.Groups["base"].Value;
                groups[group] = Math.Max(Math.Max(groups.GetValueOrDefault(group, 1), ArgumentsFor(value)), 1);
            }
        }

        return groups.Where(g => english.ContainsKey(g.Key + "_other"))
            .ToDictionary(g => g.Key, g => g.Value, StringComparer.Ordinal);
    }

    [Fact]
    public void D94_every_key_the_code_asks_for_is_in_the_English_files_and_every_English_key_is_used()
    {
        var files = ResourceFiles().Where(f => f.Culture is null).ToList();
        var coreKeys = files.Where(f => f.Project == CoreProject).SelectMany(f => f.Entries).Select(e => e.Key).ToHashSet();
        var allKeys = files.SelectMany(f => f.Entries).Select(e => e.Key).ToHashSet();
        var used = new HashSet<string>(StringComparer.Ordinal);
        var usedPlurals = new HashSet<string>(StringComparer.Ordinal);
        var problems = new List<string>();
        foreach (var project in CodeProjects)
        {
            foreach (var (path, file) in SourceFiles(project))
            {
                // Keys in comments are examples
                var source = Blank(Blank(file, RazorComment()), CommentLine());
                // Core runs without Components' files (its tests, a site without the admin)
                var known = project == CoreProject ? coreKeys : allKeys;
                foreach (Match match in KeyUse().Matches(source))
                {
                    var key = match.Groups["key"].Value;
                    used.Add(key);
                    if (PluralFormName().IsMatch(key) || allKeys.Contains(key + "_other"))
                    {
                        // D170: the count chooses the form, in each language by its own rule
                        problems.Add($"{path}:{LineOf(source, match.Index)}: {key} is a plural key or form: read " +
                                     "it with Plural(\"area_name\", count, …)");
                    }
                    else if (!known.Contains(key))
                    {
                        problems.Add($"{path}:{LineOf(source, match.Index)}: {key} is not in the English files" +
                                     (project == CoreProject ? " of ZauberCMS.Core" : string.Empty));
                    }
                }

                // ZA-322: count == 1 ? L["…"] : … is English's rule written in code
                foreach (Match match in CountChoice().Matches(source))
                {
                    problems.Add($"{path}:{LineOf(source, match.Index)}: a text chosen by a count of 1: read the " +
                                 "sentence with Plural(\"area_name\", count, …) and give it plural forms");
                }

                foreach (Match match in PluralUse().Matches(source))
                {
                    var key = match.Groups["key"].Value;
                    usedPlurals.Add(key);
                    if (!known.Contains(key + "_other"))
                    {
                        problems.Add($"{path}:{LineOf(source, match.Index)}: {key} is read with Plural and has no " +
                                     $"{key}_other in the English files" + (project == CoreProject ? " of ZauberCMS.Core" : string.Empty));
                    }
                }
            }
        }

        // A plural key's forms are used where the key is read with Plural
        used.UnionWith(allKeys.Where(k => PluralFormName().Match(k) is { Success: true } form &&
                                          usedPlurals.Contains(form.Groups["base"].Value)));

        // General is the shared vocabulary: its keys are there for the parts that use them
        problems.AddRange(files.Where(f => f.Area != "General")
            .SelectMany(f => f.Entries.Select(e => (f.Path, e.Key)))
            .Where(e => !used.Contains(e.Key) && !NotUsedYet.Contains(e.Key))
            .Select(e => $"{e.Path}: {e.Key} is not used by any code"));
        problems.AddRange(NotUsedYet.Where(used.Contains).Select(k => $"{k} is used now: take it out of NotUsedYet"));

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void ZA303_every_literal_key_is_read_with_one_argument_per_placeholder()
    {
        var files = ResourceFiles().ToList();
        var english = files.Where(f => f.Culture is null).SelectMany(f => f.Entries)
            .ToDictionary(e => e.Key, e => e.Value, StringComparer.Ordinal);
        var plurals = PluralGroups(english);
        var problems = new List<string>();
        var checkedReads = 0;
        foreach (var project in CodeProjects)
        {
            foreach (var (path, file) in SourceFiles(project))
            {
                var source = Blank(Blank(file, RazorComment()), CommentLine());
                foreach (Match match in KeyUse().Matches(source))
                {
                    var key = match.Groups["key"].Value;
                    if (!english.TryGetValue(key, out var value))
                    {
                        continue; // the test above reports it
                    }

                    checkedReads++;
                    var expected = ArgumentsFor(value);
                    // The match ends at the ',' after the key or at the indexer's ']'
                    var end = match.Index + match.Length - 1;
                    var given = source[end] == ']' ? 0 : CountArguments(source, end + 1);
                    if (given == 0 && expected > 0 && WrapperArguments(source, match.Index, end) is { } wrapped)
                    {
                        given = wrapped;
                    }

                    if (given != expected && !(given == 0 && FormattedByCaller.Contains($"{path}: {key}")))
                    {
                        problems.Add($"{path}:{LineOf(source, match.Index)}: {key} has {expected} placeholder(s) " +
                                     $"and is read with {given} argument(s)");
                    }
                }

                // Plural("key", count, a, b): the count is {0}, the arguments after it {1}, {2} (D170)
                foreach (Match match in PluralUse().Matches(source))
                {
                    var key = match.Groups["key"].Value;
                    if (!plurals.TryGetValue(key, out var expected))
                    {
                        continue; // the test above reports it
                    }

                    checkedReads++;
                    var given = CountArguments(source, match.Index + match.Length);
                    if (given != expected)
                    {
                        problems.Add($"{path}:{LineOf(source, match.Index)}: {key}'s forms take the count and " +
                                     $"{expected - 1} argument(s) and it is read with {given - 1}");
                    }
                }
            }
        }

        // A value with placeholders must format with that many arguments, in every language: one with a stray
        // brace ("{0}}") would be shown unformatted
        foreach (var file in files)
        {
            foreach (var (key, value) in file.Entries)
            {
                var count = PluralFormName().Match(key) is { Success: true } form
                    ? plurals.GetValueOrDefault(form.Groups["base"].Value, ArgumentsFor(value))
                    : ArgumentsFor(english.GetValueOrDefault(key, value));
                if (count == 0)
                {
                    continue;
                }

                try
                {
                    _ = string.Format(CultureInfo.InvariantCulture, value, Enumerable.Repeat<object>("x", count).ToArray());
                }
                catch (FormatException)
                {
                    problems.Add($"{file.Path}: {key} does not format with {count} argument(s)");
                }
            }
        }

        Assert.True(checkedReads > 1000, $"Only {checkedReads} key reads found: the scan is broken");
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    // {0} to {n}: n + 1 arguments
    private static int ArgumentsFor(string value) => Placeholders(value) is { Count: > 0 } found ? found.Max() + 1 : 0;

    // EmailHtml.Paragraph(text["k"], open, close), InstallerMarkup.WithCode(L["k"], "a", "b") and
    // EmphasisedText.Format(L["k"], name) (the names in bold, R3.16) and EmphasisedText.Mono (in the code face) fill the key's placeholders themselves: the arguments after the key's ']' up to the wrapper's ')'. Null when not wrapped.
    private static int? WrapperArguments(string source, int indexer, int end)
    {
        var before = source.AsSpan(0, indexer).TrimEnd();
        while (before.Length > 0 && (char.IsLetterOrDigit(before[^1]) || before[^1] == '_'))
        {
            before = before[..^1]; // the localiser's name: L, text, _text
        }

        before = before.TrimEnd();
        if (!before.EndsWith("Paragraph(", StringComparison.Ordinal) && !before.EndsWith("WithCode(", StringComparison.Ordinal) &&
            !before.EndsWith("EmphasisedText.Format(", StringComparison.Ordinal) && !before.EndsWith("EmphasisedText.Mono(", StringComparison.Ordinal) &&
            !before.EndsWith("EmphasisedText.FormatFirst(", StringComparison.Ordinal))
        {
            return null;
        }

        var next = end + 1;
        while (next < source.Length && char.IsWhiteSpace(source[next]))
        {
            next++;
        }

        return next < source.Length && source[next] == ',' ? CountArguments(source, next + 1) : 0;
    }

    // The arguments from just after a ',' to the ']' or ')' that closes the list: its top-level commas, skipping
    // nested brackets, strings (verbatim, interpolated, raw) and characters
    private static int CountArguments(string source, int start)
    {
        var count = 1;
        var depth = 0;
        for (var i = start; i < source.Length; i++)
        {
            var c = source[i];
            if (c is '"' or '$' or '@' && StringAt(source, i))
            {
                i = SkipString(source, i) - 1;
            }
            else if (c == '\'')
            {
                i = source.IndexOf('\'', i + (source[i + 1] == '\\' ? 3 : 2));
            }
            else if (c is '(' or '[' or '{')
            {
                depth++;
            }
            else if (c is ')' or ']' or '}')
            {
                if (depth-- == 0)
                {
                    return count;
                }
            }
            else if (c == ',' && depth == 0)
            {
                count++;
            }
        }

        throw new InvalidOperationException($"No end to the argument list at {start}");
    }

    private static bool StringAt(string source, int i)
    {
        while (i < source.Length && source[i] is '$' or '@')
        {
            i++;
        }

        return i < source.Length && source[i] == '"';
    }

    // The index just after the string literal at i: "…", @"…", $"…{x}…", $@"…", a raw """…"""
    private static int SkipString(string source, int i)
    {
        var interpolated = false;
        var verbatim = false;
        while (source[i] is '$' or '@')
        {
            interpolated |= source[i] == '$';
            verbatim |= source[i] == '@';
            i++;
        }

        const string raw = "\"\"\"";
        if (source.AsSpan(i).StartsWith(raw, StringComparison.Ordinal))
        {
            return source.IndexOf(raw, i + raw.Length, StringComparison.Ordinal) + raw.Length;
        }

        for (i++; i < source.Length; i++)
        {
            var c = source[i];
            if (c == '\\' && !verbatim)
            {
                i++;
            }
            else if (c == '"')
            {
                if (verbatim && i + 1 < source.Length && source[i + 1] == '"')
                {
                    i++;
                    continue;
                }

                return i + 1;
            }
            else if (c == '{' && interpolated)
            {
                if (source[i + 1] == '{')
                {
                    i++;
                    continue;
                }

                // An interpolation hole: code up to its '}'
                var depth = 0;
                for (i++; i < source.Length; i++)
                {
                    if (source[i] is '"' or '$' or '@' && StringAt(source, i))
                    {
                        i = SkipString(source, i) - 1;
                    }
                    else if (source[i] is '(' or '[' or '{')
                    {
                        depth++;
                    }
                    else if (source[i] is ')' or ']' or '}' && depth-- == 0)
                    {
                        break;
                    }
                }
            }
        }

        return source.Length;
    }

    [Fact]
    public void D94_every_English_text_is_in_the_built_assemblies()
    {
        var core = typeof(ZauberText).Assembly;
        var components = typeof(TextProperty).Assembly;
        var catalog = ZauberTextCatalog.FromAssemblies([core, components], [core, components], NullLoggerFactory.Instance);

        var missing = ResourceFiles().Where(f => f.Culture is null).SelectMany(f => f.Entries)
            .Where(e => catalog.Find(e.Key, CultureInfo.InvariantCulture) != e.Value)
            .Select(e => e.Key)
            .ToList();

        Assert.True(missing.Count == 0, "Not in the built assemblies as written in the files: " + string.Join(", ", missing));
    }

    [Fact]
    public void D94_the_converted_folders_keep_no_hard_coded_text()
    {
        var problems = new List<string>();
        foreach (var folder in ConvertedFolders)
        {
            var directory = Path.Combine(RepositoryRoot(), folder);
            Assert.True(Directory.Exists(directory), $"{folder} does not exist");
            foreach (var file in Directory.EnumerateFiles(directory).Where(IsSource).Order(StringComparer.Ordinal))
            {
                var relative = Path.GetRelativePath(RepositoryRoot(), file).Replace('\\', '/');
                var source = File.ReadAllText(file);
                var found = file.EndsWith(".razor", StringComparison.Ordinal) ? RazorText(source) : CodeText(source);
                problems.AddRange(found
                    .Where(t => !NotText.Contains($"{relative}: {t.Text}"))
                    .Select(t => $"{relative}:{t.Line}: {t.Text}"));
            }
        }

        Assert.True(problems.Count == 0,
            "Hard-coded text in a converted folder; use L[\"area_name\"] (Docs/AdminUI.md \"Localisation\"), or add " +
            "it to NotText when it is not for a reader:" + Environment.NewLine + string.Join(Environment.NewLine, problems));
    }

    // Markup text and text attributes, then the @code block as C#
    private static IEnumerable<(int Line, string Text)> RazorText(string source)
    {
        var markup = Blank(source, RazorComment());
        markup = Blank(markup, HtmlComment());
        markup = Blank(markup, ScriptOrStyle());
        var code = markup.IndexOf("@code", StringComparison.Ordinal);
        var codeBlock = string.Empty;
        if (code >= 0)
        {
            // Keep the lines of the markup before it; the C# check reads the rest
            codeBlock = new string(markup.Select((c, i) => i < code && c != '\n' ? ' ' : c).ToArray());
            markup = new string(markup.Select((c, i) => i >= code && c != '\n' ? ' ' : c).ToArray());
        }

        foreach (Match match in TextNode().Matches(markup))
        {
            var text = Entity().Replace(match.Groups["text"].Value, " ").Trim();
            if (text.IndexOfAny(['@', '{', '}', '(', ')', ';', '=']) < 0 && Word().IsMatch(text))
            {
                yield return (LineOf(markup, match.Index), text);
            }
        }

        foreach (Match match in TextAttribute().Matches(markup))
        {
            var text = match.Groups["text"].Value;
            if (!text.Contains('@', StringComparison.Ordinal) && Word().IsMatch(text))
            {
                yield return (LineOf(markup, match.Index), text);
            }
        }

        foreach (var found in CodeText(codeBlock))
        {
            yield return found;
        }
    }

    // A literal given to a UI member or call, or any literal that reads like a sentence, outside logs and exceptions
    private static IEnumerable<(int Line, string Text)> CodeText(string source)
    {
        var lines = source.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (line.StartsWith("//", StringComparison.Ordinal) || line.StartsWith("/*", StringComparison.Ordinal) ||
                line.StartsWith('*') || line.StartsWith('[') || NotForReaders().IsMatch(line))
            {
                continue;
            }

            foreach (Match match in UiLiteral().Matches(line))
            {
                if (Word().IsMatch(match.Groups["text"].Value))
                {
                    yield return (i + 1, match.Groups["text"].Value);
                }
            }

            foreach (Match match in Sentence().Matches(line))
            {
                if (!UiLiteral().IsMatch(line))
                {
                    yield return (i + 1, match.Groups["text"].Value);
                }
            }
        }
    }

    private static string Blank(string source, Regex pattern) =>
        pattern.Replace(source, m => new string(m.Value.Select(c => c == '\n' ? '\n' : ' ').ToArray()));

    private static HashSet<int> Placeholders(string value) =>
        Placeholder().Matches(value.Replace("{{", string.Empty, StringComparison.Ordinal))
            .Select(m => int.Parse(m.Groups["index"].Value, CultureInfo.InvariantCulture)).ToHashSet();

    private static int LineOf(string source, int index) => source.AsSpan(0, index).Count('\n') + 1;

    private static bool IsSource(string path) =>
        path.EndsWith(".razor", StringComparison.Ordinal) || path.EndsWith(".cs", StringComparison.Ordinal);

    private static IEnumerable<(string Path, string Source)> SourceFiles(string project)
    {
        var root = Path.Combine(RepositoryRoot(), project);
        return Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories)
            .Where(IsSource)
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal) &&
                        !p.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Select(p => (Path.GetRelativePath(RepositoryRoot(), p).Replace('\\', '/'), File.ReadAllText(p)));
    }

    private sealed record ResourceFile(string Path, string Project, string Area, string? Culture,
        IReadOnlyList<(string Key, string Value)> Entries);

    // ZauberCMS.Components/Resources/ZauberText/General.resx, General.fr.resx
    private static IEnumerable<ResourceFile> ResourceFiles()
    {
        foreach (var project in Projects)
        {
            var folder = Path.Combine(RepositoryRoot(), project, "Resources", ZauberText.ResourceFolder);
            foreach (var path in Directory.EnumerateFiles(folder, "*.resx").Order(StringComparer.Ordinal))
            {
                var name = Path.GetFileNameWithoutExtension(path).Split('.');
                var entries = XDocument.Load(path).Root!.Elements("data")
                    .Select(d => ((string)d.Attribute("name")!, (string?)d.Element("value") ?? string.Empty))
                    .ToList();
                yield return new ResourceFile(Path.GetRelativePath(RepositoryRoot(), path).Replace('\\', '/'), project,
                    name[0], name.Length > 1 ? name[1] : null, entries);
            }
        }
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "ZauberCMS.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("ZauberCMS.sln not found above the test output.");
    }

    // area_name, or a plural form of one: area_name_few (D170)
    [GeneratedRegex("^[a-z][A-Za-z0-9]*_[a-z][A-Za-z0-9]*(?:_(?:zero|one|two|few|many|other))?$")]
    private static partial Regex KeyName();

    [GeneratedRegex("^(?<base>[a-z][A-Za-z0-9]*_[a-z][A-Za-z0-9]*)_(?<form>zero|one|two|few|many|other)$")]
    private static partial Regex PluralFormName();

    // text.Plural("contextMenus_recycleBinItemsDeleted", count, …): the key without a form
    [GeneratedRegex("""\.Plural\(\s*"(?<key>[a-z][A-Za-z0-9]*_[a-z][A-Za-z0-9]*(?:_[a-z]+)?)"\s*,""")]
    private static partial Regex PluralUse();

    // count == 1 ? L["…"] / text.Plural("…"): a text chosen in code by a count of one (ZA-322)
    [GeneratedRegex("""(?:==|!=)\s*1\s*\?\s*(?:\w+\.)*(?:\w+\s*\[|Plural\()\s*"[a-z]""")]
    private static partial Regex CountChoice();

    // English that stands in for plural forms: "folder(s)" (not "http(s)")
    [GeneratedRegex(@"(?<!http)\(s\)")]
    private static partial Regex OptionalPlural();

    // A count of a total with its noun in the plural: "{0} of {1} pages", "{0} of {1:N0} characters" (ZA-986)
    [GeneratedRegex(@"\{\d+(?::[^}]*)?\}\s+of\s+\{\d+(?::[^}]*)?\}\s+\p{L}+s\b")]
    private static partial Regex CountOfTotal();

    [GeneratedRegex(@"\b(?:Seo|Url)s?\b")]
    private static partial Regex MixedCaseAcronym();

    // L["general_save"], text["contextMenus_delete", name], Localizer["seo_title"]
    [GeneratedRegex("""\[\s*"(?<key>[a-z][A-Za-z0-9]*_[a-z][A-Za-z0-9]*(?:_[a-z]+)?)"\s*[,\]]""")]
    private static partial Regex KeyUse();

    [GeneratedRegex(@"\{(?<index>\d+)(?:[,:][^}]*)?\}")]
    private static partial Regex Placeholder();

    [GeneratedRegex(@"@\*.*?\*@", RegexOptions.Singleline)]
    private static partial Regex RazorComment();

    [GeneratedRegex(@"^\s*(?://|\*|/\*).*$", RegexOptions.Multiline)]
    private static partial Regex CommentLine();

    [GeneratedRegex("<!--.*?-->", RegexOptions.Singleline)]
    private static partial Regex HtmlComment();

    [GeneratedRegex(@"<(script|style)\b.*?</\1>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex ScriptOrStyle();

    [GeneratedRegex("&#?[A-Za-z0-9]+;")]
    private static partial Regex Entity();

    [GeneratedRegex(">(?<text>[^<>]+)<")]
    private static partial Regex TextNode();

    [GeneratedRegex(@"\b(?:Text|Title|Placeholder|Label|EmptyText|title|placeholder|aria-label|alt)=""(?<text>[^""]*)""")]
    private static partial Regex TextAttribute();

    [GeneratedRegex("[A-Za-z]{2,}")]
    private static partial Regex Word();

    // Lines whose literals are for logs, exceptions and attributes
    // logger.LogWarning(…) and Serilog's static Log.Warning(…)
    [GeneratedRegex(@"\bLog\.?(?:Trace|Debug|Information|Warning|Error|Critical|Verbose|Fatal)?\(|\bthrow\b|Exception\(|\bnameof\(|\[Obsolete|\[Description")]
    private static partial Regex NotForReaders();

    [GeneratedRegex(@"(?:\b(?:Summary|Detail|Text|Title|OkButtonText|CancelButtonText|Heading|Name|TabName|Description|Placeholder)\s*(?:=>|=)\s*|\b(?:Show\w*Notifications?|Confirm|Alert|OpenSidePanel<[^>()]+>|Show<[^>()]+>)\(\s*)\$?""(?<text>(?:[^""\\]|\\.)*)""")]
    private static partial Regex UiLiteral();

    [GeneratedRegex(@"\$?""(?<text>[A-Z][a-z]+(?: [^""]+)+)""")]
    private static partial Regex Sentence();
}
