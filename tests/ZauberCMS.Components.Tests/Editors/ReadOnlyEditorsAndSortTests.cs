using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Blazored.Modal;
using Blazored.Modal.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Radzen;
using ZauberCMS.Components.Admin;
using ZauberCMS.Components.Admin.Shared;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Components;
using ZauberCMS.Components.Editors.Dialogs;
using ZauberCMS.Components.Shared;
using ZauberCMS.Components.Tests.Admin;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Services;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Services;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tags.Interfaces;
using ZauberCMS.Core.Tags.Models;
using ZauberCMS.Core.Tags.Parameters;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// Phase 10ui-2h: a read-only state for property editors (ZP-260, Roadmap D460–D462), the navigation editor's Sort
/// panel by keyboard (ZA-571, D463), a sort by name or date created in the Sort panels (ZP-281, D464), and the
/// Editors' and Media's editing panels as forms with Cancel (ZP-231, D465).
/// </summary>
public class ReadOnlyEditorsAndSortTests
{
    // ZP-260: the contract ------------------------------------------------------------------------------------------

    public static TheoryData<string> BuiltInEditors()
    {
        var data = new TheoryData<string>();
        foreach (var type in typeof(TextProperty).Assembly.GetTypes()
                     .Where(t => t is { IsClass: true, IsAbstract: false, IsPublic: true } && typeof(IContentProperty).IsAssignableFrom(t))
                     .OrderBy(t => t.FullName, StringComparer.Ordinal))
        {
            data.Add(type.FullName!);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(BuiltInEditors))]
    public void ZP260_every_built_in_property_editor_takes_ReadOnly(string editor)
    {
        var type = typeof(TextProperty).Assembly.GetType(editor)!;

        // DynamicContentProperty passes ReadOnly only to an editor that declares it as a parameter (Umbraco's readonly)
        Assert.True(DynamicContentProperty.DeclaresReadOnly(type), $"{editor} has no [Parameter] bool ReadOnly");
    }

    [Fact]
    public void ZP260_the_interface_s_default_is_editable_so_an_editor_written_before_it_compiles_unchanged()
    {
        IContentProperty old = new OldPluginEditor();

        Assert.False(old.ReadOnly);
        Assert.False(DynamicContentProperty.DeclaresReadOnly(typeof(OldPluginEditor)));
        // A property named ReadOnly that is not a parameter is not one Blazor could set
        Assert.False(DynamicContentProperty.DeclaresReadOnly(typeof(NotAParameterEditor)));
    }

    [Fact]
    public async Task ZP260_an_editor_without_ReadOnly_still_renders_and_its_changes_are_not_taken_while_read_only()
    {
        var caught = new List<Exception>();
        var changes = new List<string>();
        var html = await RenderHostAsync(typeof(OldPluginEditor), readOnly: true, changes, caught);

        // DynamicComponent throws on a parameter its component lacks: none was passed, and the editor drew
        Assert.Empty(caught);
        Assert.Contains("value=stored;", html, StringComparison.Ordinal);
        // Its change goes nowhere: the page keeps the value it loaded (and has nothing to ask about)
        Assert.Contains("can-change=False", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ZP260_ReadOnly_reaches_an_editor_that_declares_it_from_its_host()
    {
        var html = await RenderHostAsync(typeof(NewPluginEditor), readOnly: true, [], []);
        Assert.Contains("read-only=True;", html, StringComparison.Ordinal);
        Assert.Contains("can-change=False", html, StringComparison.Ordinal);

        var editable = await RenderHostAsync(typeof(NewPluginEditor), readOnly: false, [], []);
        Assert.Contains("read-only=False;", editable, StringComparison.Ordinal);
        Assert.Contains("can-change=True", editable, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ZP260_the_read_only_fields_round_an_editor_make_it_read_only()
    {
        // The content editor puts a binned page's fields in a ReadOnlyFields: each editor in it is read-only
        RenderFragment fields = builder =>
        {
            builder.OpenComponent<DynamicContentProperty>(0);
            builder.AddComponentParameter(1, nameof(DynamicContentProperty.ComponentType), typeof(NewPluginEditor));
            builder.AddComponentParameter(2, nameof(DynamicContentProperty.Value), "stored");
            builder.CloseComponent();
        };
        var html = await AdminRenderer.RenderAsync<ReadOnlyFields>(_ => { }, new Dictionary<string, object?>
        {
            [nameof(ReadOnlyFields.ReadOnly)] = true,
            // As the content editor's tabs (D491): the fieldset stays, and does not disable a read-only editor's text
            [nameof(ReadOnlyFields.DisableNativeControls)] = false,
            [nameof(ReadOnlyFields.ChildContent)] = fields
        });

        Assert.Contains("<fieldset class=\"zauber-read-only-fields\"", html, StringComparison.Ordinal);
        Assert.DoesNotMatch("<fieldset[^>]* disabled", html);
        Assert.Contains("read-only=True;", html, StringComparison.Ordinal);
        Assert.Contains("can-change=False", html, StringComparison.Ordinal);
    }

    // ZP-260: the built-in editors ----------------------------------------------------------------------------------

    [Fact]
    public async Task ZP260_a_text_box_is_read_only_not_disabled_so_its_value_can_be_read_and_copied()
    {
        var html = await AdminRenderer.RenderAsync<TextProperty>(_ => { }, new Dictionary<string, object?>
        {
            [nameof(TextProperty.Value)] = "Hello",
            [nameof(TextProperty.Settings)] = "{}",
            ["ReadOnly"] = true
        });

        var input = Regex.Match(html, "<input[^>]*>").Value;
        Assert.Contains("readonly", input, StringComparison.Ordinal);
        Assert.DoesNotContain("disabled", input, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(typeof(ContentPickerProperty), "Add content")]
    [InlineData(typeof(MediaPickerProperty), "Add media")]
    public async Task ZP260_a_picker_shows_no_add_or_remove_and_does_not_drag_when_read_only(Type picker, string add)
    {
        var editable = await RenderPickerAsync(picker, readOnly: false);
        Assert.Contains(add, editable, StringComparison.Ordinal);

        var html = await RenderPickerAsync(picker, readOnly: true);
        Assert.DoesNotContain(add, html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-zauber-list", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ZP260_a_read_only_block_list_offers_no_add_move_or_delete_and_opens_its_blocks_to_read()
    {
        var html = await RenderBlockListAsync(readOnly: true, new Content { Name = "Intro", ContentTypeId = PlainTypeId, IsNestedContent = true, Published = true });

        // Open is a link, not a button (D462): a disabled fieldset disables every button inside it. The content page
        // no longer disables the tab's fieldset (D491), and the link still opens the block.
        Assert.Matches("<a [^>]*role=\"button\"[^>]*aria-label=\"Open Intro\"", html);
        Assert.Contains("tabindex=\"0\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("aria-label=\"Edit Intro\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("aria-label=\"Delete Intro\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("aria-label=\"Move Intro up\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Add block", html, StringComparison.Ordinal);
        Assert.DoesNotContain("aria-haspopup=\"menu\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("block-drop-zone", html, StringComparison.Ordinal);
        Assert.Contains("draggable=\"false\"", html, StringComparison.Ordinal);

        var editable = await RenderBlockListAsync(readOnly: false, new Content { Name = "Intro", ContentTypeId = PlainTypeId, IsNestedContent = true, Published = true });
        Assert.Matches("<button [^>]*aria-label=\"Edit Intro\"", editable);
        Assert.Contains("Add block", editable, StringComparison.Ordinal);
    }

    [Fact]
    public void ZP260_a_read_only_block_opens_in_a_read_only_content_editor_that_has_close_and_keeps_nothing()
    {
        var list = EditorPanelFixesTests.Source("Editors/BlockListEditorProperty.razor");
        var editor = EditorPanelFixesTests.Source("Admin/ContentSection/ContentEditor.razor");

        Assert.Contains("contentParams.Add(nameof(ContentEditor.ReadOnly), true);", list, StringComparison.Ordinal);
        Assert.Contains("if (ReadOnly || result is not { Confirmed: true", list, StringComparison.Ordinal);
        // The editor: its tabs' fields read-only, Close in place of Save for a block, nothing saved, nothing asked
        Assert.Contains("private bool IsReadOnly => ReadOnly || WorkingCopy?.Deleted == true;", editor, StringComparison.Ordinal);
        Assert.Equal(1, Regex.Count(editor, "<ReadOnlyFields ReadOnly=\"@IsReadOnly\" DisableNativeControls=\"false\">"));
        // Info's own fields (R3.10, R3.20) are given the editor's read-only state by ContentInfoView
        Assert.Contains("Templates=\"@ContentViews\" ReadOnly=\"@IsReadOnly\"", editor, StringComparison.Ordinal);
        Assert.Contains("@if (IsReadOnly && IsBlockList == true)", editor, StringComparison.Ordinal);
        Assert.Contains("Text=\"@L[\"general_close\"]\" Click=\"@Cancel\"", editor, StringComparison.Ordinal);
        Assert.Contains("!Loading && !IsReadOnly && (_savedValues", editor, StringComparison.Ordinal);
    }

    // ZP-281: the Sort panel's sort by a column -----------------------------------------------------------------------

    private static Content Child(string name, int sortOrder, int day) =>
        new() { Name = name, SortOrder = sortOrder, DateCreated = new DateTime(2026, 1, day, 0, 0, 0, DateTimeKind.Utc) };

    [Fact]
    public void ZP281_sort_by_name_orders_every_row_and_hands_out_the_sort_orders_they_had()
    {
        var (charlie, alpha, bravo) = (Child("Charlie", 0, 1), Child("alpha", 1, 2), Child("Bravo", 2, 3));
        var order = new SortChildrenOrder<Content>([charlie, alpha, bravo]);

        Assert.True(order.SortBy(x => x.Name!, StringComparer.Create(CultureInfo.InvariantCulture, true), descending: false));
        Assert.Equal([alpha, bravo, charlie], order.Shown);
        Assert.True(order.HasChanges);
        // Nothing written until Save; then the numbers 0, 1, 2 in the new order, each row that changed given back
        Assert.Equal(1, alpha.SortOrder);
        var saved = order.Apply();
        Assert.Equal([0, 1, 2], new[] { alpha.SortOrder, bravo.SortOrder, charlie.SortOrder });
        Assert.Equal([alpha, bravo, charlie], saved);
    }

    [Fact]
    public void ZP281_a_sort_back_to_the_order_first_shown_is_no_change()
    {
        var items = new List<Content> { Child("B", 0, 2), Child("A", 1, 1), Child("C", 2, 3) };
        var order = new SortChildrenOrder<Content>(items);

        Assert.True(order.SortBy(x => x.DateCreated, Comparer<DateTime>.Default, descending: false));
        Assert.True(order.HasChanges);
        // By date: A, B, C; then name Z to A, then back to the order given: the rows as given
        Assert.Equal(["A", "B", "C"], order.Shown.Select(x => x.Name));
        Assert.True(order.SortBy(x => x.Name!, StringComparer.Ordinal, descending: true));
        Assert.True(order.SortBy(x => x.Name == "B" ? 0 : x.Name == "A" ? 1 : 2, Comparer<int>.Default, descending: false));
        Assert.False(order.HasChanges);
        Assert.Empty(order.Apply());
    }

    [Fact]
    public void ZP281_rows_that_shared_a_sort_order_get_one_each_in_the_new_order_and_one_already_there_keeps_its_own()
    {
        // Never sorted: every page 0
        var (b, a, c) = (Child("B", 0, 1), Child("A", 0, 2), Child("C", 0, 3));
        var order = new SortChildrenOrder<Content>([b, a, c]);

        Assert.True(order.SortBy(x => x.Name!, StringComparer.Ordinal, descending: true));
        Assert.Equal([c, b, a], order.Shown);
        order.Apply();
        Assert.Equal([0, 1, 2], new[] { c.SortOrder, b.SortOrder, a.SortOrder });

        // A sort to the order shown already does nothing
        var same = new SortChildrenOrder<Content>([Child("A", 3, 1), Child("B", 7, 2)]);
        Assert.False(same.SortBy(x => x.Name!, StringComparer.Ordinal, descending: false));
    }

    [Fact]
    public async Task ZP281_the_sort_panel_s_buttons_order_the_rows_by_name_and_date_created_and_say_so()
    {
        await using var site = await PanelHost.CreateAsync();
        await site.OpenPanelAsync<SortChilden<Content>>(new Dictionary<string, object>
        {
            [nameof(SortChilden<Content>.Items)] = new List<Content> { Child("Charlie", 0, 2), Child("alpha", 1, 3), Child("Bravo", 2, 1) }
        });

        await site.ClickAsync("Name, A to Z");
        Assert.Equal(["alpha", "Bravo", "Charlie"], site.RowNames<Content>(x => x.Name));
        Assert.Equal("Rows sorted: Name, A to Z", site.Status());

        await site.ClickAsync("Date created, newest first");
        Assert.Equal(["alpha", "Charlie", "Bravo"], site.RowNames<Content>(x => x.Name));
        Assert.Equal("Rows sorted: Date created, newest first", site.Status());

        // In a group named by its label, outlined as a panel's other actions (D372)
        Assert.Contains(site.Renderer.Elements(), e => e["role"] == "group" && e["aria-labelledby"]?.StartsWith("zauberSortBy", StringComparison.Ordinal) == true);
    }

    // ZA-571: the navigation editor's Sort panel by keyboard ---------------------------------------------------------

    private static List<NavigationItem> Navigation() => [new() { Name = "Home" }, new() { Name = "About" }, new() { Name = "Contact" }];

    [Fact]
    public async Task ZA571_each_navigation_row_has_an_up_and_a_down_named_with_it_and_a_move_is_said()
    {
        var items = Navigation();
        await using var site = await PanelHost.CreateAsync();
        var panel = await site.OpenPanelAsync<NavigationItemSort>(new Dictionary<string, object>
        {
            [nameof(NavigationItemSort.Items)] = items
        });

        await site.ClickAsync("Move Home down");
        Assert.Equal(["About", "Home", "Contact"], site.RowNames<NavigationItem>(x => x.Name));
        Assert.Equal("Home moved to position 2 of 3", site.Status());
        // First and last: nothing moves, nothing is said again
        await site.ClickAsync("Move About up");
        Assert.Equal(["About", "Home", "Contact"], site.RowNames<NavigationItem>(x => x.Name));

        await site.ClickAsync("Name, A to Z");
        Assert.Equal(["About", "Contact", "Home"], site.RowNames<NavigationItem>(x => x.Name));
        Assert.Equal("Rows sorted: Name, A to Z", site.Status());

        // Save is the form's submit: the panel closes with the new order, put on the list given
        await site.SubmitAsync();
        var result = await panel.Result.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        Assert.Equal(["About", "Contact", "Home"], Assert.IsType<List<NavigationItem>>(result.Data).Select(x => x.Name));
        Assert.Equal(["About", "Contact", "Home"], items.Select(x => x.Name));
    }

    [Fact]
    public async Task ZA571_cancel_beside_save_closes_the_navigation_sort_and_leaves_the_order()
    {
        var items = Navigation();
        await using var site = await PanelHost.CreateAsync();
        var panel = await site.OpenPanelAsync<NavigationItemSort>(new Dictionary<string, object>
        {
            [nameof(NavigationItemSort.Items)] = items
        });

        await site.ClickTextAsync("Cancel");
        Assert.True((await panel.Result.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken)).Cancelled);
        Assert.Equal(["Home", "About", "Contact"], items.Select(x => x.Name));
    }

    // ZP-231: the Editors' and Media's editing panels as forms -------------------------------------------------------

    public static TheoryData<string> EditingPanels()
    {
        var data = new TheoryData<string>
        {
            "Editors/Dialogs/NavigationItemSort.razor",
            "Editors/Dialogs/ContentLinkDialog.razor",
            "Admin/MediaSection/Dialogs/MoveMedia.razor"
        };
        foreach (var file in Directory.GetFiles(Path.Combine(ComponentsRoot(), "Editors", "Settings"), "*.razor")
                     .Where(f => !f.EndsWith("ImageCropDefinitionsEditor.razor", StringComparison.Ordinal) &&
                                 !f.EndsWith("PropertySettingsInfo.razor", StringComparison.Ordinal))
                     .Order(StringComparer.Ordinal))
        {
            data.Add("Editors/Settings/" + Path.GetFileName(file));
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(EditingPanels))]
    public void ZP231_an_editors_or_media_editing_panel_is_a_form_whose_footer_submits_with_cancel_beside_it(string panel)
    {
        var source = EditorPanelFixesTests.Source(panel);
        // A settings form on the one pattern (R5.5): PropertySettingsForm's form, footer and Cancel, checked there
        if (EditorPanelFixesTests.IsOnSettingsFormPattern(source, panel))
        {
            return;
        }

        Assert.Matches("<form( class=\"[a-z-]+\")? @onsubmit=\"[A-Za-z]+\" @onsubmit:preventDefault>", source);
        Assert.Contains("SaveSubmitsForm=\"true\"", source, StringComparison.Ordinal);
        Assert.Matches("Cancel=\"(@\\(\\(\\) => BlazoredModal\\.RequestCloseAsync\\(\\)\\)|Cancel|@CancelAsync)\"", source);
        Assert.True(source.LastIndexOf("</form>", StringComparison.Ordinal) > source.LastIndexOf("<AdminFooterActions", StringComparison.Ordinal),
            $"{panel}: the footer is not inside the form");
        Assert.DoesNotContain("ButtonType.Submit", source, StringComparison.Ordinal);
        Assert.DoesNotContain("<AdminFooterActions Save=", source, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Editors/Dialogs/NavigationItemEditor.razor")]
    [InlineData("Admin/MediaSection/Dialogs/UpdateMediaForm.razor")]
    public void ZP231_the_item_upload_and_media_forms_submit_from_the_footer_with_cancel_in_a_panel(string panel)
    {
        var source = EditorPanelFixesTests.Source(panel);

        // The upload's form also takes the media picker's tab panel role (@attributes, R3.17)
        Assert.Matches("<(form @onsubmit=\"Save\" @onsubmit:preventDefault( @attributes=\"AdditionalAttributes\")?|EditForm Model=\"NavigationItem\" OnSubmit=\"Save\")>", source);
        Assert.Contains("SaveSubmitsForm=\"true\"", source, StringComparison.Ordinal);
        Assert.Matches("Cancel=\"@(\\(\\(\\) => BlazoredModal\\.RequestCloseAsync\\(\\)\\)|CancelCallback|PanelCancel)\"", source);
        Assert.DoesNotContain("ButtonType.Submit", source, StringComparison.Ordinal);
    }

    [Fact]
    public void ZP231_the_upload_shows_close_only_where_it_is_the_panel()
    {
        // R6.2: nothing is staged, so the upload's own panel has Close only (RV-41), opened by MediaPanels for the
        // folder's "…" and the section header; inside a chooser or on a page the panel round it is not the upload's
        var panels = EditorPanelFixesTests.Source("Admin/MediaSection/MediaPanels.cs");
        var menu = EditorPanelFixesTests.Source("ContextMenus/MediaMenus/UploadMediaContextMenu.cs");

        Assert.Contains("{ nameof(MultipleMediaUpload.ShowClose), true }", panels, StringComparison.Ordinal);
        Assert.Contains("MediaPanels.Upload(", menu, StringComparison.Ordinal);
    }

    // ZA-611 ---------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task ZA611_each_tag_has_an_up_and_a_down_named_with_it_and_a_move_is_saved_at_once()
    {
        var news = new Tag { TagName = "News", SortOrder = 0 };
        var blog = new Tag { TagName = "Blog", SortOrder = 1 };
        var saved = new List<SaveTagParameters>();
        var tags = Fake<ITagService>.Create((method, args) => method.Name switch
        {
            nameof(ITagService.QueryTagAsync) => Task.FromResult(new PaginatedList<Tag> { Items = [news, blog] }),
            nameof(ITagService.SaveTagAsync) => Remember((SaveTagParameters)args![0]!),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        });

        Task<HandlerResult<Tag>> Remember(SaveTagParameters parameters)
        {
            saved.Add(new SaveTagParameters { Id = parameters.Id, TagName = parameters.TagName, SortOrder = parameters.SortOrder });
            return Task.FromResult(new HandlerResult<Tag> { Success = true });
        }

        await using var site = await PanelHost.CreateAsync(services => services.AddSingleton(tags));
        await site.Renderer.RenderAsync<TagEditor>();

        Assert.Contains(site.Renderer.Elements(), e => e["aria-label"] == "Move News up");
        Assert.Contains(site.Renderer.Elements(), e => e["aria-label"] == "Move News down");
        Assert.Contains(site.Renderer.Elements(), e => e["aria-label"] == "Move Blog up");
        Assert.Contains(site.Renderer.Elements(), e => e["aria-label"] == "Move Blog down");
        Assert.Contains(site.Renderer.Elements(), e => e["aria-label"] == "Remove News");

        await site.ClickAsync("Move News down");
        Assert.Equal(["Blog", "News"], site.RowNames<Tag>(tag => tag.TagName));
        Assert.Equal("News moved to position 2 of 2", site.Status());
        // The order a drag already stored: each tag's sort order, at once. No second save
        Assert.Equal([blog.Id, news.Id], saved.Select(item => item.Id));
        Assert.Equal([0, 1], saved.Select(item => item.SortOrder));

        var savedCount = saved.Count;
        await site.ClickAsync("Move Blog up");
        Assert.Equal(["Blog", "News"], site.RowNames<Tag>(tag => tag.TagName));
        Assert.Equal(savedCount, saved.Count);
    }

    // ZA-640 ---------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task ZA640_renaming_a_tag_keeps_its_sort_order()
    {
        var news = new Tag { TagName = "News", SortOrder = 0 };
        var blog = new Tag { TagName = "Blog", SortOrder = 4 };
        var saved = new List<SaveTagParameters>();
        var tags = Fake<ITagService>.Create((method, args) => method.Name switch
        {
            nameof(ITagService.QueryTagAsync) => Task.FromResult(new PaginatedList<Tag> { Items = [news, blog] }),
            nameof(ITagService.SaveTagAsync) => Remember((SaveTagParameters)args![0]!),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        });

        Task<HandlerResult<Tag>> Remember(SaveTagParameters parameters)
        {
            saved.Add(new SaveTagParameters { Id = parameters.Id, TagName = parameters.TagName, SortOrder = parameters.SortOrder });
            return Task.FromResult(new HandlerResult<Tag> { Success = true });
        }

        await using var site = await PanelHost.CreateAsync(services => services.AddSingleton(tags));
        await site.Renderer.RenderAsync<TagEditor>();

        var box = site.Renderer.Elements().Single(e => e.Name == "input" && e["value"] == "Blog");
        await site.Renderer.RaiseAsync(box, "onchange", new ChangeEventArgs { Value = "Blog two" });

        var rename = Assert.Single(saved);
        Assert.Equal(blog.Id, rename.Id);
        Assert.Equal("Blog two", rename.TagName);
        // The save writes the sort order it is given, and the parameter's default is 0
        Assert.Equal(4, rename.SortOrder);
    }

    // ZA-612 ---------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task ZA612_a_read_only_text_value_is_not_disabled_and_its_change_is_dropped()
    {
        var changes = new List<string>();
        RenderFragment text = builder =>
        {
            builder.OpenComponent<DynamicContentProperty>(0);
            builder.AddComponentParameter(1, nameof(DynamicContentProperty.ComponentType), typeof(TextProperty));
            builder.AddComponentParameter(2, nameof(DynamicContentProperty.Value), "Hello");
            builder.AddComponentParameter(3, nameof(DynamicContentProperty.Settings), "{}");
            builder.AddComponentParameter(4, nameof(DynamicContentProperty.ValueChanged),
                EventCallback.Factory.Create<string>(new object(), changes.Add));
            builder.CloseComponent();
        };
        var html = await AdminRenderer.RenderAsync<ReadOnlyFields>(services => services.AddRadzenComponents(),
            new Dictionary<string, object?>
            {
                [nameof(ReadOnlyFields.ReadOnly)] = true,
                [nameof(ReadOnlyFields.DisableNativeControls)] = false,
                [nameof(ReadOnlyFields.ChildContent)] = text
            });

        // Not inside a disabled fieldset, and not disabled itself: the text can be selected and copied
        Assert.DoesNotMatch("<fieldset[^>]* disabled", html);
        var input = Regex.Match(html, "<input[^>]*>").Value;
        Assert.Contains("readonly", input, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("disabled", input, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Hello", input, StringComparison.Ordinal);
        Assert.Empty(changes);

        // The host still drops ValueChanged for an editor that declares ReadOnly
        var told = await RenderInFieldsAsync(typeof(NewPluginEditor));
        Assert.Contains("read-only=True;", told, StringComparison.Ordinal);
        Assert.Contains("can-change=False", told, StringComparison.Ordinal);
        Assert.DoesNotMatch("<fieldset[^>]* disabled", told);

        // An editor that ignores ReadOnly cannot change the value: its boxes are disabled, and the change is dropped
        var old = await RenderInFieldsAsync(typeof(OldInputEditor));
        Assert.Contains("can-change=False", old, StringComparison.Ordinal);
        Assert.Matches("<fieldset class=\"zauber-read-only-fields\" disabled", old);
        Assert.Contains("id=\"old-value\"", old, StringComparison.Ordinal);
    }

    // ZA-711: the host put an editor that takes no ReadOnly in a bare fieldset with ReadOnlyFields' class, but the rules
    // for that class are ReadOnlyFields' scoped CSS, so they never reached it: Radzen's switches, drop-downs and check
    // boxes (drawn without a native box) still took the pointer. It is a ReadOnlyFields now, its scope with it.
    [Fact]
    public async Task ZA711_an_editor_without_read_only_is_in_a_read_only_fields_with_its_scoped_rules()
    {
        var html = await RenderInFieldsAsync(typeof(OldInputEditor));
        var fieldsets = Regex.Matches(html, "<fieldset[^>]*>").Select(m => m.Value).ToList();
        Assert.Equal(2, fieldsets.Count);

        // The page's fields (enabled, D491) and the host's round the old editor (disabled) carry the same scope
        var scope = Regex.Match(fieldsets[0], @"\sb-[a-z0-9]{10}\b").Value.Trim();
        Assert.NotEmpty(scope);
        Assert.DoesNotContain(" disabled", fieldsets[0], StringComparison.Ordinal);
        Assert.Contains(" disabled", fieldsets[1], StringComparison.Ordinal);
        Assert.Contains(scope, fieldsets[1], StringComparison.Ordinal);
    }

    private static Task<string> RenderInFieldsAsync(Type editor)
    {
        RenderFragment fields = builder =>
        {
            builder.OpenComponent<DynamicContentProperty>(0);
            builder.AddComponentParameter(1, nameof(DynamicContentProperty.ComponentType), editor);
            builder.AddComponentParameter(2, nameof(DynamicContentProperty.Value), "stored");
            builder.CloseComponent();
        };
        return AdminRenderer.RenderAsync<ReadOnlyFields>(_ => { }, new Dictionary<string, object?>
        {
            [nameof(ReadOnlyFields.ReadOnly)] = true,
            [nameof(ReadOnlyFields.DisableNativeControls)] = false,
            [nameof(ReadOnlyFields.ChildContent)] = fields
        });
    }

    // ZA-610 ---------------------------------------------------------------------------------------------------------

    [Fact]
    public void ZA610_a_tag_added_in_the_tag_panel_is_listed_as_stored()
    {
        var source = EditorPanelFixesTests.Source("Shared/TagEditor.razor");
        var add = source[source.IndexOf("private async Task AddItem()", StringComparison.Ordinal)..];
        add = add[..add.IndexOf("\n    }", StringComparison.Ordinal)];

        // It listed the new Tag object, whose id the service never used: renaming or sorting it made a second tag
        Assert.DoesNotContain("Tags.Add(_newItem)", add, StringComparison.Ordinal);
        Assert.Contains("await LoadTagsAsync();", add, StringComparison.Ordinal);
    }

    // Helpers --------------------------------------------------------------------------------------------------------

    private static Task<string> RenderHostAsync(Type editor, bool readOnly, List<string> changes, List<Exception> caught) =>
        AdminRenderer.RenderAsync<DynamicContentProperty>(_ => { }, new Dictionary<string, object?>
        {
            [nameof(DynamicContentProperty.ComponentType)] = editor,
            [nameof(DynamicContentProperty.Value)] = "stored",
            [nameof(DynamicContentProperty.ReadOnly)] = readOnly,
            [nameof(DynamicContentProperty.ValueChanged)] = EventCallback.Factory.Create<string>(new object(), changes.Add)
        }, caught);

    private static Task<string> RenderPickerAsync(Type picker, bool readOnly) =>
        AdminRenderer.RenderAsync<DynamicComponent>(services =>
        {
            services.AddRadzenComponents();
            services.AddOptions();
            services.AddSingleton<IImageUrlGenerator, ImageResizeUrlGenerator>();
        }, new Dictionary<string, object?>
        {
            [nameof(DynamicComponent.Type)] = picker,
            [nameof(DynamicComponent.Parameters)] = new Dictionary<string, object>
            {
                ["Value"] = string.Empty,
                ["Settings"] = "{}",
                ["ReadOnly"] = readOnly
            }
        });

    private static readonly Guid PlainTypeId = Guid.NewGuid();

    private static Task<string> RenderBlockListAsync(bool readOnly, params Content[] blocks) =>
        AdminRenderer.RenderAsync<BlockListEditorProperty>(services =>
        {
            services.AddSingleton<DialogService>();
            services.AddSingleton<NotificationService>();
            // A row's ⋮ menu (R4.15)
            services.AddSingleton<ContextMenuService>();
            services.AddScoped<ExtensionManager>();
            services.AddScoped<IBlockLabelService, BlockLabelService>();
            services.AddSingleton(Fake<ZauberCMS.Core.Shared.Services.ICacheService>.Create((_, args) =>
                ((Delegate)args![1]!).DynamicInvoke()));
            services.AddSingleton(Fake<IContentService>.Create((method, _) => method.Name switch
            {
                nameof(IContentService.QueryContentTypesAsync) => Task.FromResult(new PaginatedList<ContentType>
                {
                    Items = [new ContentType { Id = PlainTypeId, Name = "Text", Alias = "text", IsElementType = true }]
                }),
                nameof(IContentService.QueryContentAsync) => Task.FromResult(new PaginatedList<Content> { Items = blocks }),
                _ => throw new InvalidOperationException($"{method.Name} was not expected")
            }));
        }, new Dictionary<string, object?>
        {
            [nameof(BlockListEditorProperty.Value)] = JsonSerializer.Serialize(blocks.Select(b => b.Id)),
            [nameof(BlockListEditorProperty.Settings)] = "{}",
            [nameof(BlockListEditorProperty.ReadOnly)] = readOnly
        });

    private static string ComponentsRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "ZauberCMS.sln")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory?.FullName ?? throw new InvalidOperationException("ZauberCMS.sln not found"), "ZauberCMS.Components");
    }

    // An editor written before ReadOnly (a plugin's): it declares none
    private sealed class OldPluginEditor : ComponentBase, IContentProperty
    {
        public string Name => "Old";
        public string Alias => "Tests.Old";
        public string Description => string.Empty;
        public string Icon => "edit";
        public Type? SettingsComponent { get; set; }
        [Parameter] public string? Value { get; set; }
        [Parameter] public EventCallback<string> ValueChanged { get; set; }
        [Parameter] public string? Settings { get; set; }
        [Parameter] public Content? Content { get; set; }
        public IModalService? ModalService { get; set; }
        public List<string> Scripts { get; set; } = [];
        public List<string> Styles { get; set; } = [];
        public bool FullWidth { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder) =>
            builder.AddContent(0, $"value={Value}; can-change={ValueChanged.HasDelegate}");
    }

    // An editor that honours ReadOnly
    private sealed class NewPluginEditor : ComponentBase, IContentProperty
    {
        public string Name => "New";
        public string Alias => "Tests.New";
        public string Description => string.Empty;
        public string Icon => "edit";
        public Type? SettingsComponent { get; set; }
        [Parameter] public string? Value { get; set; }
        [Parameter] public EventCallback<string> ValueChanged { get; set; }
        [Parameter] public string? Settings { get; set; }
        [Parameter] public Content? Content { get; set; }
        [Parameter] public bool ReadOnly { get; set; }
        public IModalService? ModalService { get; set; }
        public List<string> Scripts { get; set; } = [];
        public List<string> Styles { get; set; } = [];
        public bool FullWidth { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder) =>
            builder.AddContent(0, $"read-only={ReadOnly}; can-change={ValueChanged.HasDelegate}");
    }

    // An editor written before ReadOnly, with a native box the disabled fieldset has to block (D491)
    private sealed class OldInputEditor : ComponentBase, IContentProperty
    {
        public string Name => "Old input";
        public string Alias => "Tests.OldInput";
        public string Description => string.Empty;
        public string Icon => "edit";
        public Type? SettingsComponent { get; set; }
        [Parameter] public string? Value { get; set; }
        [Parameter] public EventCallback<string> ValueChanged { get; set; }
        [Parameter] public string? Settings { get; set; }
        [Parameter] public Content? Content { get; set; }
        public IModalService? ModalService { get; set; }
        public List<string> Scripts { get; set; } = [];
        public List<string> Styles { get; set; } = [];
        public bool FullWidth { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "input");
            builder.AddAttribute(1, "id", "old-value");
            builder.AddAttribute(2, "value", Value);
            builder.CloseElement();
            builder.AddContent(3, $"can-change={ValueChanged.HasDelegate}");
        }
    }

    // A ReadOnly that is not a parameter: Blazor could not set it
    private sealed class NotAParameterEditor : ComponentBase
    {
        public bool ReadOnly { get; set; }
    }

    // Side panels in a modal host, driven as a person does: buttons by their names, the form by its submit
    private sealed class PanelHost : IAsyncDisposable
    {
        private readonly ServiceProvider _provider;

        private PanelHost(ServiceProvider provider)
        {
            _provider = provider;
            ModalService = provider.GetRequiredService<IModalService>();
            Renderer = new InteractiveRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        }

        public IModalService ModalService { get; }
        public InteractiveRenderer Renderer { get; }

        public static Task<PanelHost> CreateAsync() => CreateAsync(_ => { });

        public static async Task<PanelHost> CreateAsync(Action<IServiceCollection> add)
        {
            var provider = AdminRenderer.CreateServices(services =>
            {
                services.AddRadzenComponents();
                services.AddOptions();
                services.AddSingleton<IJSRuntime, NoModuleJs>();
                services.AddSingleton<NavigationManager, LockableNavigationManager>();
                services.AddSingleton<IModalService, ModalService>();
                services.AddSingleton<IImageUrlGenerator, ImageResizeUrlGenerator>();
                services.AddSingleton<IErrorBoundaryLogger, ThrowingErrorBoundaryLogger>();
                services.AddSingleton<IUnsavedChangesPrompt>(new UnsavedChangesTests.FakePrompt(true, false));
                add(services);
            });
            var host = new PanelHost(provider);
            await host.Renderer.RenderAsync<CascadingBlazoredModal>();
            return host;
        }

        public Task<IModalReference> OpenPanelAsync<TPanel>(Dictionary<string, object> parameters) where TPanel : ComponentBase =>
            Renderer.Dispatcher.InvokeAsync(() => ModalService.OpenSidePanel<TPanel>("Panel", parameters));

        public Task ClickAsync(string label) =>
            Renderer.RaiseAsync(Renderer.Elements().Single(e => e.Name == "button" && (e["aria-label"] == label || e.Text.Trim() == label)),
                "onclick", new MouseEventArgs());

        public Task ClickTextAsync(string text) =>
            Renderer.RaiseAsync(Renderer.Elements().Single(e => e.Name == "button" && e.Text.Trim() == text), "onclick", new MouseEventArgs());

        public Task SubmitAsync() =>
            Renderer.RaiseAsync(Renderer.Elements().Single(e => e.Name == "form"), "onsubmit", EventArgs.Empty);

        public List<string?> RowNames<TItem>(Func<TItem, string?> name) =>
            Renderer.Components<SortRows<TItem>>().Single().Items.Select(name).ToList();

        public string Status() =>
            Renderer.Elements().Single(e => e["role"] == "status" && e["aria-live"] == "polite").Text.Trim().TrimEnd(' ');

        public async ValueTask DisposeAsync()
        {
            Assert.Empty(Renderer.Errors);
            await Renderer.DisposeAsync();
            await _provider.DisposeAsync();
        }
    }

    // A panel's content that throws is caught by the panel's boundary: here, a test failure
    private sealed class ThrowingErrorBoundaryLogger : IErrorBoundaryLogger
    {
        public ValueTask LogErrorAsync(Exception exception) => throw new InvalidOperationException("A panel failed", exception);
    }

    // The sortable list's script: a module whose calls do nothing
    private sealed class NoModuleJs : IJSRuntime, IJSObjectReference
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => Result<TValue>();

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
            Result<TValue>();

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;

        private ValueTask<TValue> Result<TValue>() =>
            typeof(TValue) == typeof(IJSObjectReference) ? new((TValue)(object)this) : default;
    }
}
