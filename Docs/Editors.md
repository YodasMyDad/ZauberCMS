# Property Editors

Paths relative to `ZauberCMS.Components/` unless prefixed. Reference set to copy: `Editors/NumericProperty.razor` +
`Editors/Settings/NumericPropertySettings.razor` + `Editors/Models/NumericPropertySettingsModel.cs`. For an editor
that opens a dialog: `Editors/EditorNotesProperty.razor` + `Editors/Dialogs/EditorNotesDialog.razor`.

`IContentProperty` takes the modal's `IModalService`, so it is in the ZauberCMS.Components assembly (namespace
`ZauberCMS.Core.Content.Interfaces`, Roadmap D51): a class library with editors references `ZauberCMS.Components`
(or the `ZauberCMS` package), not only `ZauberCMS.Core`. `IContentPropertySettings<T>` stays in Core.

## Files

| File | Implements |
| --- | --- |
| `Editors/XProperty.razor` | `IContentProperty` (`ZauberCMS.Components/Core/Content/Interfaces/IContentProperty.cs`; namespace `ZauberCMS.Core.Content.Interfaces`, assembly ZauberCMS.Components) |
| `Editors/Models/XSettingsModel.cs` (optional) | plain class, public get/set, parameterless ctor |
| `Editors/Settings/XSettings.razor` (optional) | `IContentPropertySettings<XSettingsModel>` |

## Editor contract

- **Metadata** (`Name`, `Alias`, `Description`, `Icon`, `Category`, `SettingsComponent`, `Scripts`, `Styles`, `FullWidth`) is read
  from an instance discovery builds (`ExtensionManager`: constructor injection, no `[Inject]` properties) —
  plain initialisers, or values from a constructor parameter. The built-in editors take
  `IStringLocalizer<ZauberText>` that way for `Name` and `Description` (keys `editors_*`, [AdminUI.md](AdminUI.md)
  "Localisation", rule 6), and keep a parameterless constructor for code that reads only their alias or type
  (`new TextProperty().Alias`), whose text is then ZauberCMS's English, and `Name`/`Description` setters on every
  one (a value set wins, so a subclass can rename one; Roadmap D120). An editor of a plugin does the same with its
  own area, or keeps plain strings.
- **Subclassing a built-in editor.** A subclass with only a parameterless constructor calls the editor's
  parameterless one, so its text is ZauberCMS's English (set `Name`/`Description` to rename it). For the admin's
  language, give the subclass a constructor taking `IStringLocalizer<ZauberText>` that passes it to the base, and
  mark it `[ActivatorUtilitiesConstructor]`: the attribute is not inherited, and a component with two public
  constructors and no mark cannot be built by Blazor ("multiple constructors") or by discovery.
- `Alias` must be globally unique (the "Add property" picker resolves by it). Third-party editors must not use the
  `ZauberCMS.` prefix.
- **`Category`** (UI redesign R5.14, Lee's B10; RV-10): the group the type editor's editor picker lists the editor
  under. A default member (`=> "Common"`), so an editor written before it compiles and is in Common. The built-in
  groups are `Common`, `Lists`, `Media`, `Pickers`, `RichContent` and `Structure`, shown in the admin's language
  (`editors_category*`); give one of them to join it, or a name of your own, shown as written (a group of its own in
  the picker). The picker (`ListContentTypeProperties`, mock-ups `types/t02-a`, `t02-b`, `t10-b`) lists the groups
  and the editors in name order under plain headings, its search matches names across every group, and a group with
  no match is not shown. Its list is the shared `ItemChooser` with `Group` (a plugin's own chooser can group too).
- Required `[Parameter]`s — `DynamicContentProperty` always passes them and throws if one is missing:
  `string? Value`, `EventCallback<string> ValueChanged`, `string? Settings`, `Content? Content`.
- **Read-only** (ZP-260, Roadmap D460; Umbraco's property editor UIs take `readonly`): declare
  `[Parameter] public bool ReadOnly { get; set; }` (`IContentProperty.ReadOnly` documents it; its default `=> false`
  keeps an editor written before it compiling). `DynamicContentProperty` passes it only to an editor that declares it,
  true when its own `ReadOnly` is set or it sits in a read-only `ReadOnlyFields` (the page of an item in the recycle
  bin, a block opened from one), and while it is true drops any `ValueChanged` the editor raises. Honour it as the
  built-in editors do: show the value to read (Radzen's `ReadOnly` where the component has it, so the value can be
  selected and copied, `Disabled` where it has not; a native box `readonly`), offer nothing that changes it (no add,
  remove, choose, clear or sort buttons, no drag; the rich text and code editors load no editor and show the stored
  value as text, `.zauber-ro.rte` with the HTML sanitised and `.zauber-ro.code` in the monospace font, UI redesign
  R3.17), raise no `ValueChanged`, and let
  what only reads stay (open an item to read it, as the Block List opens its blocks in a read-only panel and the
  navigation tree its items). Read it on every render: a page restored from the bin is editable again. The content and
  media pages pass `ReadOnlyFields` `DisableNativeControls="false"` (Roadmap D491): a disabled fieldset would also
  disable a read-only text box, so its text could not be copied. An editor that takes no `ReadOnly` keeps working, and
  on those pages the host puts it in its own disabled fieldset, so its native boxes and buttons still cannot be
  changed; its changes are not taken. A plugin page that leaves `DisableNativeControls` at its default (true) keeps
  the fieldset disabling every native box in it (D421).
- Optional: `[Parameter] string? PropertyAlias`. An editor that holds blocks (nested content) takes the cascading
  `ContentEditScope` and registers an `INestedContentReferenceProvider` for its alias
  (see [BlockListEditor.md](BlockListEditor.md) §7). `ISupportsBlockListChanges` is obsolete and never called. Its
  blocks copy and paste through `IBlockClipboardService` too, which finds them by the same provider (§13 there).
- An editor never writes to the database: it only raises `ValueChanged`, and the page save writes what the value
  implies, in its transaction. An editor whose value holds tags registers an `ITagReferenceProvider` for its alias, and
  the save writes the item's tag links from the published value (the built-in `ZauberCMS.Tags` editor does this;
  [Services.md](Services.md) "Deletes", Tags).
- `[CascadingParameter] IModalService? ModalService` for dialogs (`ModalService.OpenSidePanel<T>(…)`, then `await modal.Result`).
- **Unsaved changes** ([AdminUI.md](AdminUI.md) "Unsaved changes", ZA-317): the page asks "Discard unsaved changes?" when a
  value differs from the one it loaded. Raise `ValueChanged` when the person changes the value, not as the editor
  loads: an editor that rewrites its value on load (to tidy its format) makes the page ask before it is left, as
  Umbraco's does. Reporting the same value again is no change.
- **Accessibility** ([AdminUI.md](AdminUI.md) "Accessibility", Roadmap D150–D152): the page wraps the editor in a
  group named by the property. An editor whose control is a single input names it with the property's name:
  `[CascadingParameter] public DynamicContentProperty? Host { get; set; }` and `aria-label="@Host?.PropertyName"`
  (null outside a page); an editor with several controls names each by its job (`L["myPlugin_…"]`). Icon-only
  buttons are `<IconButton Icon="…" Label="@L["…"]"/>`; nothing but a button or a link takes a click.
- **Validation** ([AdminUI.md](AdminUI.md) "Validation next to the field", Roadmap D231, D270): "Value required" and a
  property's pattern are checked on the value the editor reports, as stored (the save, and the host as soon as
  `ValueChanged` is raised), with the message under the editor; an editor needs nothing for that. A pattern suits an
  editor whose value is the text typed; on a JSON value it matches the JSON. Inside a block the same rules hold: the
  block's panel checks them on Done and Back, and the page's save checks every block it reaches, opened or not
  (`SaveContentParameters.ValidateBlocks`, UI redesign R4.18; [BlockListEditor.md](BlockListEditor.md) §3, §4), so an
  editor's value in a block is held to them as on the page.
- **States** (UI redesign R3.17, `Docs/ui-ux/UI-UX-GUIDE.md` §6.2, §7.6; RV-180): an editor draws its own error state:
  a box marks itself `aria-invalid` (`Host.InputAttributes`, `Host.AriaInvalid`, `Host.DescribedBy`, as the built-in
  ones do), a group or a button takes the danger edge the guide draws. Put `class="zauber-editor-states"` on the
  editor's root element and the host draws no line of its own beside it; without it the host's line stays (D231).
  Read-only shows the value as text (`zauber-ro`; `multi` for several lines), never a disabled control.
- **"Value required"** is checked by `PropertyPatterns.IsMissing(property, value)` (Core): an empty value, an empty
  JSON list or object (`[]`, `{}`, white space ignored: what an editor that stores a list or a map writes once its last
  entry goes, as Umbraco's mandatory check reads a JSON value; ZA-868, RV-257), or, for the switch
  (`ZauberCMS.TrueFalse`), one that is off, so a required switch must be on, as Umbraco's mandatory toggle (RV-181,
  ZA-851). An editor that clears its value reports an empty one: the number and the rating do (ZA-850, ZA-852); a list
  editor may store `[]` or `{}` and still be refused when required.
- **A picker's picks** are shown with the one picked-item card (RV-182): `PickedItemCard` (`ZauberCMS.Components.Shared`:
  `Name`, `Meta`, `Icon` or `ImageUrl`, `Draft`, `ReadOnly`, `ShowHandle`, `MoveUp`, `MoveDown`, `Open`, `Remove`, and
  `Actions` for buttons of its own, first), a list of them with drag and Move up/down as `PickedItemList<TItem>`, and
  Add or Replace as `PickerAddButton` (dashed; `Invalid`, `Disabled` with the line it is `DescribedBy`; `FocusAsync()`
  when what was above it is gone). A plugin's picker uses them to look and behave as the content and media pickers do;
  the rich text link panel's chosen page and the navigation editor's Add use them too.
- `Content` is **null** when the editor renders for User/Role properties — handle it.
- `SettingsComponent = null` → admin shows "No settings available".
- `Scripts`/`Styles` are emitted on every `/admin` page; use `_content/{AssemblyName}/…` paths.

## Persistence

- A property type stores `Component = editorType.FullName` and `ComponentAlias = Alias`. **Renaming the class or
  namespace orphans every existing property** using it (the sitemap also hard-codes
  `ZauberCMS.Components.Editors.SeoProperty`).
- The value is always a **string**; complex values are JSON. Emit with `await ValueChanged.InvokeAsync(value)`; don't
  assign your own `Value` parameter (the parent owns it, and its next render overwrites what you wrote).
- The front-end reads it with `content.GetValue<T>(alias)` → `StringExtensions.ToValue<T>`, so the stored format must
  deserialise to the `T` consumers request. Changing a value format is a breaking change: existing rows keep the old
  shape, so the read side must take both (as the pickers do, Roadmap D30).
- **Pickers** (content, media, users) store a JSON array of ids in the order the editor chose, even for one item:
  write with `ids.ToPickerValue()`, read with `value.ToPickerIds()` (`Core/Extensions/PickerValueExtensions.cs`),
  which also reads a bare id from before D30. Query the items with `AmountPerPage = ids.Count` (the default is 10)
  and put them back in order with `InPickerOrder`; queries return their own order. Save after a drag, not only after
  an add or remove. `GetContentItems` / `GetMediaItems` / `GetUsers` do this for views. At its most items
  (`MaxAllowed`) a picker of one item replaces it ("Replace media", "Replace content"), and a picker of more disables
  its add button with a caption tied to it by `aria-describedby` ("You can pick up to 3 items: remove one to pick
  another"; `PickerLimit`, ZP-026, D209), as Umbraco's pickers do. The media panel (`MediaTreeWithUpload`, the Media
  Picker's and the Image Cropper's; UI redesign R6.6) is Umbraco's grid of cards: a folder's card opens it (and sets the
  Upload tab's folder), a file's is chosen up to the property's maximum (`MaxAllowed`), types it doesn't take are
  greyed out with a line saying why, and a folder is chosen by its corner checkbox only when Allowed media types tick
  Folder (ZA-993); Folder alone takes folders only, so every file is greyed out (ZA-1261; none ticked is any type).
  Search spans every folder. A folder's card is named by its text ("Hackney Folder", RV-446). Opening a folder (its card or the path) moves the focus to its first card, else to the
  place in the path, and Show more to the first card it added, as the folder view's (ZA-1262); Show more waits while a folder or a
  search loads (ZA-1263). It opens with the picks chosen (`Chosen`) and Choose closes it with the
  chosen items, the picks first: the Media Picker keeps each kept pick's crops and focal point by id. Images show as
  pictures (RV-336); Docs/AdminUI.md "Media" has the rest.
- **API keys** are stored by name, never by value (ZA-214, Roadmap D73): the API Key Picker and TinyMCE's settings
  keep the key's name, and the value is read on the server where it is used, with
  `IApiKeyService.GetPickedApiKeyAsync(value)` (a value stored before v5 is the key itself and comes back as it is;
  the picker shows it as its key's name and stores the name from the next save) or `GetApiKeyAsync(name)` for a fixed
  name (Google Maps reads `GoogleMaps`). Keys come from `Zauber:ApiKeys` in configuration, which wins, and Global
  Settings. Never render a key into the admin. A key that a script in the browser needs (TinyMCE's cloud key, the
  Maps JavaScript key) reaches the browser anyway: restrict it to the site's domains with its provider.
- **Numbers and dates** are stored in the invariant culture (`1.5`, `2026-11-26T14:30:00`, format `"s"`); the admin
  runs in each user's admin language (`AdminDefaultLanguage` unless they chose one, D180) and a page in its own language, so a culture-formatted value reads differently on the
  site. `ToValue<double|decimal|DateTime>` reads the invariant form first and the current culture's as a fallback,
  for values written before D31.
- An editor that reads files with `InputFile` must copy each file when it is chosen (`StagedBrowserFile`, used by
  `MultipleMediaUpload`, which copies each file it takes before its queue saves them one at a time): Blazor's
  `IBrowserFile` can't be read after the input's next change.
- **In a block's label** (an element type's `{{alias}}`, [BlockListEditor.md](BlockListEditor.md) §9) a value is shown
  as its plain text (HTML removed, a JSON list's words joined, ids left out). An editor whose value means something
  else to a person (picked items, a code, a reference) implements `IBlockLabelValueFormatter` for its alias, as the
  content, media and date pickers do (discovered; a site's own wins).

## Settings round-trip

- Settings component receives `[Parameter] string? SettingsModel` and `[Parameter] EventCallback<string> ValueChanged`.
- Load: `Settings = this.GetPropertySettings();`  Save: `await this.SavePropertySettings(Settings);`
  (`ZauberCMS.Core/Extensions/PropertyExtensions.cs`). Saving closes the panel with the JSON, which is written to
  `PropertyType.Settings` and persisted **when the content type is saved**.
- **Unsaved settings** (ZP-040, [AdminUI.md](AdminUI.md) "Unsaved changes"): closing the settings panel asks
  "Discard unsaved changes?" while the component's `Settings` (the interface's) differ, as JSON, both from the
  `SettingsModel` it was given and from what it held once it had loaded (so defaults filled in as it loads, such as
  an empty first row, are no change); a plugin's settings component gets this with nothing to add.
- **The panel's look: one form pattern** (UI redesign R5.5; mock-ups `editor-settings/f10-*`; Roadmap D380, D465):
  each setting is an `EditorRow` with a `PropertyInfo`, and every ZauberCMS settings component wraps its rows in
  `PropertySettingsForm` (`ZauberCMS.Components.Editors.Settings`, public): `<PropertySettingsForm OnSave="Save">`
  rows `</PropertySettingsForm>`, where `Save` runs `SavePropertySettings`. It is the form (Enter in a box saves), the
  form's error summary (`Validation`, a `FormValidation`), the line saying whose settings these are with the
  editor's chip (`PropertySettingsInfo`), the rows in one tab card, any cards after it (`After`; a notice before it,
  `Before`), and the panel's footer: Cancel, which asks "Discard unsaved changes?" after an edit, then the primary
  Save (`SaveText` for another verb). Two or more `Views` (names, with `@bind-View`) are underline tabs in the panel's
  header band and the card is the chosen one's tab panel (the list editors' Settings and Data). The panel itself
  (`ContentTypePropertySettingsEditor`) titles itself with the property's name, "<editor> settings" under it, and
  says the settings belong to the property on its type (`OwnerName`, given by the opener), or for a composition's
  property that they apply to every type that uses it. A form of many switches sets `CompactRows` (each row a
  `space-3` step above and under, the rich text editor's 26, `f10-n`), and a form whose switches need saying what they
  do gives its own sentence for that line, `Info` (`{0}` the property, in bold as in every such line, `{1}` the type; a composition's
  property keeps its own sentence; UI redesign P5g). A plugin's settings component wraps its rows the same way
  and looks and works like ZauberCMS's own; one that keeps its own `<form>` and `<AdminFooterActions
  SaveSubmitsForm="true" Cancel="…"/>` still works, and the panel draws the line and chip above it.
- **An editor's own text** uses the admin's roles, as the content editor's fields do: a hint under an input (a limit,
  "the most allowed", an unknown key) is `<p class="zauber-help">` with an id the input's `aria-describedby` names; a
  small fact (a size, an alias) `zauber-meta`; a name over a box `zauber-label`; a heading `AdminHeading`. Never
  Radzen's `TextStyle` captions or subtitles, a font size of its own or a Tailwind colour; an icon beside text is
  `zauber-icon-sm`, and a larger icon gets its size from `--rz-icon-size` in the editor's `.razor.css`.
- **An editor's layout and buttons** follow the admin's design system ([ui-ux/UI-UX-GUIDE.md](ui-ux/UI-UX-GUIDE.md)
  §5.4, §6.1): no inline `Style=`, no Tailwind and no `rz-p-*`/`rz-m-*` utilities. Use the shared classes
  (`zauber-full-width` for a box as wide as the row, `zauber-row`, `zauber-stack`, `zauber-listbox` for a list of
  choices) or the editor's `.razor.css` with `var(--zauber-*)`/`var(--rz-*)` values only, and give a `RadzenStack` a
  token gap (`Gap="var(--zauber-space-2)"`). A value that changes as the editor is used (a position, a chosen colour)
  is the one thing set on the element, as a custom property its class reads (`style="--zc-cropper-focal-x: 30%"`,
  the Image Cropper). Such a property is the component's own, named `--zc-<component>-<name>`; a `--zauber-*` name is
  a design token and only `tokens.json` adds one (AdminUI.md "Styling"). An Add or Choose button inside the editor is secondary (`ButtonStyle.Base`, `Variant.Outlined`), a
  row's or a toolbar's button tertiary (`ButtonStyle.Base`, `Variant.Text`, an `IconButton` when it shows only an
  icon); primary is a panel's one main action, and Success is for Save and publish only.
- Editor reads it: `var settings = Settings.FromJson<XSettingsModel>();` (string extension) or
  `this.GetPropertySettings<XSettingsModel>()`.
- Adding a settings property: give it a default so old JSON still deserialises. Never rename/remove one without a
  compat read (see `BlockListEditorSettingsModel` reading the old `Styleheets` key, and its `AllowedElementTypeIds`,
  read into `Blocks` rows and no longer written, UI redesign R4.10c).

## Variants

- List editors (checkbox, dropdown, radio) share `Editors/Models/ListPropertyBaseComponent.cs` and
  `Settings/ListPropertySettings.razor`; data sources via `IDataListSource`. The editors call `GetItemsAsync`
  (default: `GetItems`); a source that queries a database implements `GetItemsAsync` (Phase 10). The settings'
  Data view (R5.5, `f10-j`, `f10-j-b`) is Manual data (the items: a name editors see and the value stored, Remove on
  each, the new item and Add item last; an item with no name is left out on Save) or Datasource (the site's sources
  by name, with Clear, which hands the focus back to the drop-down, and the source's `Description`, which describes the
  drop-down only when the source has one; ZA-1290, ZA-1297). It opens on what is saved, and saving Manual data drops the
  data source, which the editors read first, so the typed items are what they list. The Tags settings' site tags are
  in a card of their own marked "Saved at once": `TagEditor` saves each change at once, for the whole site; Enter in
  its new-tag box adds the tag and never sends the settings form (`data-zauber-enter-adds`, ZA-1294).
- Rich-text toolbar extensions: `Editors/ToolbarItems/`.
- Block lists: [BlockListEditor.md](BlockListEditor.md). Settings (`BlockListEditorSettingsModel`, §12 there;
  `editor-settings/f10-b` on `PropertySettingsForm`): `Blocks` (`BlockListBlockType` rows of element type and optional
  settings element type; legacy `AllowedElementTypeIds` still loads and maps to/from `Blocks`), `MinBlocks`,
  `MaxBlocks`, `CreateLabel` (Add button label), `Stylesheets` and `ExpandPreviewsByDefault` (default `false`; opens
  block previews automatically on load and when adding/pasting blocks, `ZA-1571`). Adding a block type opens `ElementTypePickerPanel`
  (single-choice element-type tree with already listed types greyed out via `ContentTypeTree.Selectable` / `Chosen`).
  A block whose type has a settings element type shows Content | Settings views in its side panel (§3 there, R4.10d);
  rows start closed by default (unless `ExpandPreviewsByDefault` is enabled) with session-only Expand all / Collapse all, drag with a dashed drop slot, a ⋮ row menu, and
  keyboard grab mode (Space/Enter on the handle, arrow keys, Space/Enter/Tab to drop, Escape to put back; Alt+↑/↓ and
  Delete from row buttons; §10 there). Copy and paste (§13 there, R4.9): Copy to clipboard in the row's ⋮ menu, the
  catalogue's Clipboard tab (`BlockClipboardView`) and Paste beside Add block, backed by the replaceable
  `IBlockClipboardService` and `IBlockClipboardStore` (default `BrowserBlockClipboardStore`, per user in browser local
  storage, 20 newest kept).

## Availability

Editors appear in the "Add property" panel (`Admin/StructureSection/Dialogs/ListContentTypeProperties.razor`) for
content types **and** roles. An editor in a separate class library appears only if that assembly is scanned
(`builder.AddZauberCms(assembly)`).

## Rich-text editor (ZauberCMS.RTE)

`ZauberCMSEditorProperty.razor` hosts `ZauberRichTextEditor`. Things that bite:

- **Toolbar items are registered, not auto-discovered by the editor.** `ZauberSetup` calls
  `AddZauberRte(o => o.AddToolbarItemsFromAssembly(...))` for every discovery assembly, so a public `IToolbarItem`
  / `ToolbarItemBase` in a scanned assembly still appears — but only if its id is also in the layout built in
  `BuildEditorSettings`. Items are created per editor instance (ctor DI works; instance fields are safe).
- Icons: use `IconSvg` (inline SVG, `stroke="currentColor"`, 24×24 viewBox). No icon font is shipped.
- Settings types are immutable records — build `EditorSettings` once (not per render) with object initialisers.
- The editor loads its own stylesheet and script; the host page needs no `<link>` or script tag for it. Admin
  CSS cannot restyle the editor through bare element selectors — use the `--rte-*` tokens or class selectors
  such as `.zauber-rte .rte-content p`.
- **Content is sanitised in the browser with `HtmlPolicy` on load.** Tags outside the policy are stripped and lost on
  the next save; `script`, `style`, `object`, `embed`, form controls and `svg` are always stripped.
  `data-contentid` / `data-mediaid` survive. The server still sanitises separately.
- **Content links follow their page.** When a value opens, a link with `data-contentid` whose href no longer
  matches the page's URL is rewritten to `ContentUrl.SiteRelative` (`/blog`; a `?query` or `#fragment` is kept);
  both sides are compared through `ContentUrl.Normalize`, so `/blog` and `blog` are the same. A link to an
  unpublished or recycled page is kept; only a link to a page that no longer exists becomes plain text. Editing a content link on
  the Manual tab keeps its `data-contentid` while the URL still points at that page. Under a path base the
  stored href stays the site path; the default sanitiser renders it below the path base (D141). A typed site
  address (`/contact`, no `data-contentid`) is rendered as typed.
- **Video embeds are placeholders, not iframes.** The `embed` toolbar item stores
  `<figure data-embed="youtube" data-embed-id="…" data-embed-url="…">`. An existing `<iframe>` from an allowed
  provider is converted to a placeholder when the editor loads the value; an iframe from anywhere else is
  removed with a warning toast. The provider list comes from `IRichTextEmbedService.Providers` (Core; default
  YouTube and Vimeo), and the same service turns placeholders into players when the site renders the value
  (see FrontEnd.md). A site adds a provider by registering its own `IRichTextEmbedService` — usually a subclass
  of `DefaultRichTextEmbedService` overriding `Providers` — after `AddZauberCms`.
- **Theme follows the admin's** (UI redesign R3.17, RV-192): it starts in the admin's light or dark theme and follows
  the admin's switch (`ThemeService.ThemeChanged`); while it shows the admin's theme its `--rte-*` colours are the
  admin's tokens (`zauber-components.css`, `.zauber-zrte`), so the toolbar's own theme switch shows the package's other
  palette. Its editing area is named by the property (`AriaLabel`).
- **The block format menu is ZauberCMS's** (`ToolbarItems/HeadingsToolbarItem`, internal; ZA-654, RV-193): it takes the
  package's `headings` item's place by its id and is named by the block it shows first ("Paragraph, headings", WCAG
  2.5.3). A site's own item with the id `headings` still replaces it.
- `InsertContentLinkItem` selects the whole existing link *before* it opens the dialog, so the saved selection
  covers it and the edited link replaces the old one.

## Radzen rich text editor (`ZauberCMS.RichTextEditor`, Roadmap D420)

`RichTextEditorProperty.razor` hosts Radzen's `RadzenHtmlEditor` with the tools its settings allow. Its link tool is
ZauberCMS's, not Radzen's (ZA-531: Radzen's own dialog has boxes without labels): `Dialogs/RichTextEditor/InsertLink`
(public, a `RadzenHtmlEditorButtonBase` tool as `InsertMedia` is; Ctrl+K) opens the same `ContentLinkDialog` side panel
as the Zauber editor's link item: a page from the tree (`data-contentid`) or a typed address, with text, title,
target and rel. The cursor in a link opens the panel on that link (Manual, its address), and the whole link is
selected first (`InsertLink.razor.js`), so the new one replaces it; the HTML is `InsertContentLinkItem`'s. A selected
picture (or a linked one) stays inside the link, as Radzen's own tool kept it. A site that builds its own
`RadzenHtmlEditor` adds `<InsertLink/>` (and `<InsertMedia/>`) among its tools. Insert image shows when it is allowed
on its own too (its group needed a link tool before, ZA-577).

**Toolbar, panels and states (UI redesign R3.18, mock-ups `editors/e07-*`, RV-190, RV-191, RV-194, RV-195).** The tools
come in one order of groups, the text style first (text style, font, size; undo, redo; the styles; the aligns; indent;
the lists; the colours with Remove styling; sub- and superscript; link, unlink, image; source), a group only with a
tool the site allowed, a hairline between groups. The editor sits in one frame (`.zauber-html-editor`): the ring round it
while the focus is in it, the danger edge while its property has a message. The link panel opens on Content (the tree in
a card, the chosen page as a card with its address) or, for a link at the cursor, on Manual; its main button is "Add",
or "Update" for an existing link; leaving Manual for Content with an address or text typed asks "Switch to Content?"
(our confirm, not the browser's). Insert image opens `InsertMediaPanel` (public, the ZauberCMS editor's Insert media
uses it too): the media tree in a card and Close; one click on an image inserts it.

**The value is sanitised before Radzen draws it (ZA-572).** Radzen writes its value into the page as HTML, so a stored
value with an event handler or a `javascript:` address ran in the browser of every admin who opened the page. The
editor gives Radzen the stored value through the rendering sanitiser's rules (`DefaultHtmlSanitizerService`, built
without a request, so page links keep their site path and get no path base, D141), and sanitises what is pasted;
its own changes, handed back by the page, are not sanitised again (that would redraw them under the cursor). What
the rules drop (script, handlers, unknown schemes) is gone from the value at its next save, as ZauberCMS's own editor
does on load; a colour in a `style` is written in the sanitiser's form (`rgba(…)`).

## E08–E14 in the admin's design (UI redesign R3.17, mock-ups `editors/e08`–`e14`)

- **TinyMCE** takes `skin` `oxide`/`oxide-dark` and `content_css` `default`/`dark` from the admin's theme and is made
  again when the admin switches; **the code editor** (Monaco) is `zauber-vs` or `zauber-vs-dark` the same way (one
  theme for every Monaco on the page), and is made only once the page's Monaco script has defined `monaco` (ZA-867:
  BlazorMonaco made it too early on some full page loads, and the property showed its error). Those two themes are
  Monaco's `vs` and `vs-dark` with the tokens they drew under 4.5:1 (an HTML attribute's name, a comment in dark) in a
  design token's colour, read from the page, so a site that sets the tokens sets them too; its script switches every
  Monaco when the admin's mode changes (ZA-1013, RV-286; measured in `Docs/ui-ux/contrast.md`). Both sit in one frame
  with the ring and the danger edge, as the rich text editors do (RV-191, RV-192). While TinyMCE's script cannot load
  (no network, a blocked host, a CSP), TinyMCE.Blazor's own text area shows: a hidden label names it by the property,
  and it is drawn in the input's colours; there is no "could not load" message, as Umbraco has none (RV-284). The
  ZauberCMS editor draws a pressed tool outlined (Umbraco's `look="outline"`), not filled with the accent (RV-283).
- **Navigation** (RV-199): a row's "…" has Create…, Sort children… (only with items under it), a separator and a red
  Delete that asks first; deleting the last item stores no value, so a required navigation refuses an empty one
  (ZA-866). A row opens its item and is never left selected (ZA-940, RV-258). An item linked to a page stores the
  page's link (`/about-us`, `ContentUrl.NavigationItemUrl`), not its stored URL (`about-us`): the item panel's Choose
  content writes it, and the editor re-syncs every level from the page as it opens, so a value stored before without
  the slash is shown, and next sent, with it (ZA-941, RV-255). A typed address is kept as typed.
- **List and Dictionary** (RV-198): Add sits after the values, Enter adds (it no longer saves the page, ZA-864); a value
  already in the list, a key already used or no key is refused under its box with what was typed kept (ZA-860,
  ZA-861). An empty one stores `[]` (or `{}`), which the required check reads as no value (ZA-868, RV-257); so does
  the component picker, whose Clear stored `"null"`.
- **Google Maps** is not loaded without an API key: the warning alert says one is needed, the stored place stays
  (RV-196). **SEO**: the meta description takes more than 160 characters and warns, as the title does (ZA-862, RV-198).
- **Editor notes**: a background colour in the settings picks the nearest alert tone by hue (danger, warning, positive,
  information; none or grey: the accent tint), never an inline colour; stored settings keep working (RV-197).

## Smaller editor dialogs (Phase 10ui-2d)

- The link panel's Manual tab sends the address as it is typed (`Immediate`), so Save is enabled before the box is
  left (ZA-537).
- The navigation editor's item panel shows its messages under their boxes, tied to them (`FormValidation`, ZA-537);
  its Sort panel orders a copy and closes with the ordered list on Save (`ModalResult.Ok(List<NavigationItem>)`),
  asking "Discard unsaved changes?" when closed with a new order (ZA-539). The list it was given takes the new order on Save
  only (it was reordered while it was dragged), so a caller that opened `NavigationItemSort` itself keeps working.
  Each row has an Up and a Down named with the item beside the drag, the focus kept and the place said politely, and
  "Sort by" Name, A to Z or Z to A (ZA-571, ZP-281, D463, D464; the content Sort panel's `SortRows`). Both panels are
  forms with Cancel beside Save (D465); read-only (`NavigationItemEditor.ReadOnly`, a page in the recycle bin) the
  item panel shows the item to read (Open in new window as "On" or "Off", ZA-992) and Close.
- The upload (`MultipleMediaUpload`, mock-up `editors/e05-d`; R6.2) uploads on drop: the folder row (Select folder,
  then the folder), the drop zone (the file input laid over it, unseen, so a click opens the chooser and a drop lands
  on it; named "Choose files to upload or drop them here"), "These files weren't added" with each refused file's
  reason, and the queue (Waiting, Uploading…, Uploaded). There is no Upload or Clear button any more (ZA-537's), since
  nothing is staged. Attributes it does not declare go to its root. Docs/AdminUI.md "Media" has its parameters.
- The icon chooser (`ListMaterialIconsDialog`) matches its search in any case, names that start with it first and
  then those that contain it, a space standing for the names' underscore; it draws 200 icons at a time with "Show
  more" and says how many it found to a screen reader (ZA-538).

## Image Cropper (`ZauberCMS.ImageCropper`, Roadmap D240–D244)

`Editors/ImageCropperProperty.razor` (+ `.razor.js`, `.razor.css`) and `Editors/Settings/ImageCropperPropertySettings.razor`;
the value and settings types are in Core (`ZauberCMS.Core.Media.Models`), so a view reads them without the admin.

- **What it holds**: one image from the media library (picked, or uploaded, in the media panel the Media Picker
  uses; only a JPEG, PNG, WebP, GIF or BMP file is taken: an SVG or TIFF cannot be cut), its focal point and the crops
  the settings define. The stored file is never
  changed: crops are data and the site cuts the image when it serves it (D156, as Umbraco's Image Cropper). Crops on
  the Media Picker: below, "Media Picker crops" (D251–D253).
- **Settings** (`ImageCropperSettings`): a list of crops (`Editors/Settings/ImageCropDefinitionsEditor.razor`, shared
  with the Media Picker's settings), each an alias a view asks for and the width and height in pixels of the image it
  gives (Umbraco's Image Cropper data type). An alias is needed and unique (without case); a
  size must be inside ImageResize's `Bounds` (16–4096 by default; a site sets them on `ImageResizeOptions` itself,
  they are not a `Zauber:ImageResize` setting), or the resizer would refuse it. A refused save shows each message
  under its crop's box (`Crops[0].Alias`, `.Width`, `.Height`; AdminUI.md "Validation next to the field").
- **Value** (`ImageCropperValue`, JSON in Umbraco's shape with the media id added):
  `{"mediaId":"…","src":"media/…/photo.jpg","focalPoint":{"left":0.5,"top":0.3},"crops":[{"alias":"banner","width":1200,"height":400,"coordinates":{"x1":0,"y1":0.1,"x2":0,"y2":0.4}}]}`.
  Fractions 0–1 (four places); a crop's `coordinates` are Umbraco's: `x1`/`y1` from the left and top edges, `x2`/`y2`
  from the **right and bottom** edges; a crop without them follows the focal point (no focal point is the centre).
  The editor writes every crop of the settings (one the settings dropped goes at the next write); no image is an
  empty value. `ImageCropperValue.Parse` never throws: empty or unreadable is no image, a Media Picker's value (`["id"]`
  or a bare id: the property's editor was changed) is that image, other text is the image's address, and a focal point
  or coordinates outside the image are dropped. `src` is the media item's address when the value was written; the
  editor and `GetImageCropperAsync` read the media item's address now.
- **Editing**: click or drag on the image to set the focal point, or move the focal point button with the arrow keys
  (1%, Shift 10%), or type it in the two boxes. Each crop has a card (a button, `aria-pressed` while open) that shows
  the area the site will show (CSS, no server copy per key press); opening one shows its area over the image: drag it
  or its corner (the area keeps the crop's shape), or with the focus on it the arrow keys move it (1%, Shift 10%),
  `+`/`-` make it bigger or smaller round its centre (5%) and Escape ends its editing (inside a block's side panel too:
  Escape on the area does not close the panel), or type left, top and width in the boxes; "Follow the focal point"
  removes the area chosen by hand, "Done" goes back to the focal point. An area of another shape (the crop's size
  changed since) is shown, and served, trimmed to the crop's shape round its centre. What a key changes is read out
  (a `role="status"` region); the focus goes to the area when a crop opens and back to its card when it closes, to
  the focal point when an image is chosen and to "Choose image" when it is removed. The
  image shown is the media item's through the crop step at 1600 px wide (written by the site's `IImageUrlGenerator`),
  so it is turned as its EXIF orientation says (the fractions are of the image as shown, as the site cuts it). The script only follows the pointer; the keys are
  handled in the component, and `admin-accessibility.js` keeps the arrow and `+`/`-` keys from scrolling the page and
  Escape on a crop's area from closing the side panel the editor is in, from the first render (ZA-751).
- **Layout and states** (R3.17, mock-ups `editors/e06-a`, `e06-b`): inline in the row, the image's name with Change
  image and Remove image, then the image and, in a column of the label column's width beside it (Umbraco's
  image-cropper-field `#main`, `#side`; under it at 768px and below), the crop cards. "Centre the focal point" ("Use
  the media item's focal point" with one inherited) is there only once the focal point has moved, and "Follow the
  focal point" only for an area chosen by hand (Umbraco shows its reset only then); pressing one gives the focus to
  the focal point or the area. With no image: "No image chosen." and Choose image as the dashed placeholder
  (`PickerAddButton`), its danger edge in error. An image no longer in the library: the warning alert
  (`editors_imageCropperMissing`), the stored address, Change image and Remove image (described by the warning) and a
  tile where the image was; no stage and no crops. Read-only: the name, the image with its focal point and the crop
  cards to read (disabled); no help, numbers or buttons. Choose and Change image open the media picker's panel
  (`MediaTreeWithUpload`) with "For {property}" under its title, as a picker of one image (R6.6): Choose hands the
  image over.
- The editor needs no `Scripts`/`Styles` entry: its module is imported from `_content/ZauberCMS.Components/` and its
  CSS is in the package's scoped stylesheet.
- Three parameters let other screens use it on an image they give (D252, D253): `FixedImage` (no choosing, changing or
  removing the image), `InheritedFocalPoint` (shown and followed while the value has none of its own; its reset button
  is then "Use the media item's focal point") and `AllowFocalPoint` (false: only the crops).
- Rendering: [FrontEnd.md](FrontEnd.md) "Images and crops".

## Media Picker crops (`ZauberCMS.MediaPicker`, Roadmap D251–D253)

Umbraco's Media Picker 3 "local crops": a picked image can carry its own focal point and crop areas.

- **Settings** (`MediaPickerSettings`, which extends Core's `MediaPickerCropSettings`): besides the maximum and the
  media kinds, "Focal point per item" (`EnableLocalFocalPoint`) and the crops of each picked image (`Crops`, the
  Image Cropper's list, with its checks: a refused save shows each message under its crop's box). Either one gives each picked image a crop button (`Editors/Components/MediaPickerItemCrops.razor`,
  an `IconButton` named "Focal point and crops of {name}", the first of the picked-item card's actions) that opens a
  side panel (`MediaPickerCropPanel.razor`, "Crops: {name}", "For {property}"; mock-up `editors/e05-c`: one card) with
  the Image Cropper's editor on that image: the media
  item's own focal point (D252) is shown and followed while the pick has none; "Done" or the panel's close ends it.
  Each change goes to the picker's value at once, as the cropper's changes do (a block's panel keeps or drops them
  with the block). Only an image the crop step can cut (JPEG, PNG, WebP, GIF, BMP) has the button.
- **Value** (D251): the JSON array of ids (`["…","…"]`, D30) while no pick has a focal point or an area of its own,
  so a picker without crops, and every value stored before, stays as it was; once one has, Umbraco's array of picked
  items: `[{"mediaKey":"…","focalPoint":{"left":0.3,"top":0.6},"crops":[{"alias":"banner","width":1200,"height":400,"coordinates":{…}}]}]`
  (a pick with nothing of its own is `{"mediaKey":"…","crops":[]}`; only crops with an area are stored, the settings
  give the rest). `MediaPickerValue.Parse` reads both, a bare id, Umbraco's value (`key`, `mediaTypeAlias` ignored)
  and `mediaId` for `mediaKey`, and never throws; `ToPickerIds()` reads the ids of either shape, so `GetMediaItems`,
  `GetValue<List<Guid>>`, the usage search and the other pickers' readers take both; an Image Cropper's value (the
  property's editor was changed) reads as one pick. With "Focal point per item" off, a stored focal point of a pick is
  kept but not used (Umbraco's `ApplyConfiguration`; when the content type is loaded with the page).
- **The media item's focal point** (D252): the media page of an image the crop step can cut shows the cropper in its
  Image row (`FixedImage`, no crops; its bar the file's name, `FileName`, and the page's Remove image, `FileActions`;
  read-only in the recycle bin; R6.3); it is stored in the item's `ExtendedData` (`FocalPoint`) and saved with the
  page. Crops of the image follow it wherever it is used: a pick without its own, `media.GetCropUrl(width,
  height)`, the Open Graph image.

## Content Picker (`ZauberCMS.ContentPicker`, UI redesign R3.17, R3.19)

- The value is a JSON array of page ids, in the order shown (D30). Each pick is a `PickedItemCard`: the type's icon,
  the name with "Draft" when the page isn't published, its address on the site (`ContentUrl.SiteRelative`), then Move
  up, Move down (with two or more), Open (the page's editor in a new tab, so this page keeps its changes) and Remove.
  Add content (Replace content for a picker of one) opens the panel; at the editor's maximum it is disabled and the
  line under it says why (`editors_pickerFull`).
- The panel (`ContentPickerPanel`, `ZauberCMS.Components.Editors.Dialogs`; RV-183, mock-ups `editors/e04-b`–`e04-d`)
  opens with the picks chosen. A search by name (`QueryContentAsync`, drafts too, never blocks or the recycle bin)
  replaces the tree as it is typed; a click (Enter, Space) chooses or unchooses a page in the tree or the results, up
  to the maximum ("2 of 3 chosen"); a picker of one moves its one choice, which its tree shows selected wherever it
  was made (ZA-990). Pages the settings rule out are greyed out, not hidden, with one line above saying why: a type
  not in Allowed content types (none ticked is any type, RV-49), or below the top level with Only root content. Choose writes the chosen pages, the picks first in their order and the
  new ones after in the order chosen; Cancel, Close and Escape change nothing.
- The tree marks what a picker chooses through `ContentTree`'s `Chosen` (a tick and ", chosen") and `Selectable`
  (R3.16's, which Copy and Move use too: a page it refuses is greyed out, said as ", can't be chosen", its row
  `aria-disabled`, and a click on it chooses nothing; its caret still opens it), which a plugin's picker can use too.
  The panel lets a pick the settings no longer allow be clicked, so it can be unchosen.
