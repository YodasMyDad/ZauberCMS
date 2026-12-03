using System.Text.Json;
using Blazored.Modal;
using Blazored.Modal.Services;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Radzen;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Dialogs;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Components.Editors.Settings;
using ZauberCMS.Components.Shared;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// The Block List's settings form (UI redesign R4.10c; mock-ups editor-settings/f10-b v2, f10-b-2, f10-b-3; RV-37):
/// Blocks rows (an element type and its settings type each), loaded from the settings saved before them too; the
/// minimum and maximum, a minimum over the maximum refused on Save under both boxes; the element-type picker, whose
/// types already in the list are greyed out and can't be chosen.
/// </summary>
public class BlockListEditorSettingsTests
{
    private static readonly ContentType Hero = new() { Name = "Hero", Alias = "hero", Icon = "panorama", IsElementType = true };
    private static readonly ContentType Text = new() { Name = "Text", Alias = "text", Icon = "notes", IsElementType = true };
    private static readonly string[] BlocksCss = ["/css/blocks.css"];
    private static readonly ContentType HeroSettings = new() { Name = "Hero settings", Alias = "heroSettings", IsElementType = true };

    [Fact]
    public void Legacy_ids_load_as_blocks()
    {
        using var context = NewContext();
        var saved = new List<string>();
        var cut = RenderSettings(context, JsonSerializer.Serialize(new
        {
            AllowedElementTypeIds = new[] { Hero.Id, Text.Id }, Stylesheets = BlocksCss
        }), saved);

        var rows = cut.FindAll(".zauber-block-type-row");
        Assert.Equal(["Hero", "Text"], rows.Select(r => r.QuerySelector(".zauber-block-type-name")!.TextContent));
        Assert.Equal(["Remove Hero", "Remove Text"],
            rows.Select(r => r.QuerySelector("[data-zauber-remove=block-type]")!.GetAttribute("aria-label")));
        Assert.Equal("Settings type for Hero",
            rows[0].QuerySelector(".zauber-block-type-settings")!.GetAttribute("aria-label"));

        // Saved, they are Blocks rows: the old key is not written again
        cut.Find("form").Submit();
        var json = Assert.Single(saved);
        using var document = JsonDocument.Parse(json);
        Assert.False(document.RootElement.TryGetProperty("AllowedElementTypeIds", out _));
        Assert.False(document.RootElement.TryGetProperty("Styleheets", out _));
        var model = JsonSerializer.Deserialize<BlockListEditorSettingsModel>(json)!;
        Assert.Equal([Hero.Id, Text.Id], model.Blocks.Select(b => b.ElementTypeId));
        Assert.All(model.Blocks, b => Assert.Null(b.SettingsElementTypeId));
        Assert.Equal(["/css/blocks.css"], model.Stylesheets);
    }

    [Fact]
    public void Blocks_rows_keep_their_settings_types_and_the_old_property_is_a_view_of_them()
    {
        var model = JsonSerializer.Deserialize<BlockListEditorSettingsModel>(JsonSerializer.Serialize(new
        {
            Blocks = new object[]
            {
                new { ElementTypeId = Hero.Id, SettingsElementTypeId = HeroSettings.Id },
                new { ElementTypeId = Text.Id }
            },
            // Blocks win over the old key
            AllowedElementTypeIds = new[] { Text.Id }
        }))!;

        Assert.Equal([Hero.Id, Text.Id], model.AllowedElementTypeIds);
        Assert.Equal(HeroSettings.Id, model.SettingsElementTypeOf(Hero.Id));

        // Code written before Blocks sets the old property: rows, keeping a row's settings type
        model.AllowedElementTypeIds = [Hero.Id];
        Assert.Equal(HeroSettings.Id, Assert.Single(model.Blocks).SettingsElementTypeId);
    }

    [Fact]
    public void Min_over_max_refused()
    {
        using var context = NewContext();
        var saved = new List<string>();
        var cut = RenderSettings(context, JsonSerializer.Serialize(new { MinBlocks = 4, MaxBlocks = 2 }), saved);

        cut.Find("form").Submit();

        Assert.Empty(saved);
        Assert.Contains("One field needs correcting before this can be saved.", cut.Find(".zauber-form-errors").TextContent);
        var message = cut.Find(".zauber-field-message");
        Assert.Equal("The minimum can't be more than the maximum.", message.QuerySelector("span")!.TextContent.Trim());
        var minimum = cut.Find("input[name=blockListSettingsMin]");
        var maximum = cut.Find("input[name=blockListSettingsMax]");
        Assert.Equal("true", minimum.GetAttribute("aria-invalid"));
        Assert.Equal("true", maximum.GetAttribute("aria-invalid"));
        Assert.Contains(message.Id!, minimum.GetAttribute("aria-describedby"));
        Assert.Contains(message.Id!, maximum.GetAttribute("aria-describedby"));

        // A minimum at or under the maximum saves; empty is no limit
        cut.Find("input[name=blockListSettingsMax]").Change("4");
        cut.Find("form").Submit();
        var model = JsonSerializer.Deserialize<BlockListEditorSettingsModel>(Assert.Single(saved))!;
        Assert.Equal((4, 4), (model.MinBlocks, model.MaxBlocks));
        Assert.Empty(cut.FindAll(".zauber-field-message"));
    }

    [Fact]
    public void Used_types_not_pickable()
    {
        using var context = NewContext();
        AdminRenderer.AddActionsMenuServices(context.Services);
        var cut = context.Render<ElementTypePickerPanel>(p => p
            .Add(x => x.Used, (IReadOnlyCollection<Guid>)[Hero.Id]));

        // The tree: the type already in the list is greyed out and said so, and aria-describedby points to that note
        var usedNote = cut.Find(".zauber-picker-status p");
        Assert.Equal("Greyed-out element types are already in this list.", usedNote.TextContent.Trim());
        Assert.False(string.IsNullOrWhiteSpace(usedNote.Id));
        Assert.Equal(usedNote.Id, cut.Find("[role=tree]").GetAttribute("aria-describedby"));
        // Search box is focused on open
        Assert.Contains(context.JSInterop.Invocations, inv =>
            inv.Identifier.Contains("focus", StringComparison.OrdinalIgnoreCase));
        cut.WaitForAssertion(() =>
        {
            var hero = cut.FindAll(".zauber-tree-name").Single(n => n.GetAttribute("title") == "Hero");
            Assert.Equal("true", hero.GetAttribute("data-zauber-tree-off"));
            Assert.Contains(", can't be chosen", hero.TextContent);
            var text = cut.FindAll(".zauber-tree-name").Single(n => n.GetAttribute("title") == "Text");
            Assert.Null(text.GetAttribute("data-zauber-tree-off"));
        });

        // The search: the same, and a click on it chooses nothing
        cut.Find("input[type=search]").Input("e");
        Assert.Equal(["Hero", "Hero settings", "Text"],
            cut.FindAll(".zauber-picker-result-name").Select(n => n.TextContent));
        Assert.Equal("true", Result(cut, "Hero").GetAttribute("aria-disabled"));
        Assert.Contains(", can't be chosen", Result(cut, "Hero").TextContent);
        Result(cut, "Hero").Click();
        Assert.Equal("false", Result(cut, "Hero").GetAttribute("aria-pressed"));

        Result(cut, "Text").Click();
        Assert.Equal("true", Result(cut, "Text").GetAttribute("aria-pressed"));
        Assert.Null(Result(cut, "Text").GetAttribute("aria-disabled"));
    }

    [Fact]
    public void Remove_block_type_confirm_uses_warning_lead_icon()
    {
        using var context = NewContext();
        var dialogService = context.Services.GetRequiredService<DialogService>();
        AdminConfirmOptions? captured = null;
        dialogService.OnOpen += (_, _, parameters, _) =>
        {
            captured = parameters[nameof(AdminConfirm.Options)] as AdminConfirmOptions;
            dialogService.Close(false);
        };

        var cut = RenderSettings(context, JsonSerializer.Serialize(new
        {
            Blocks = new[] { new { ElementTypeId = Hero.Id } }
        }), []);

        cut.Find("[data-zauber-remove=block-type]").Click();

        Assert.NotNull(captured);
        Assert.Equal("warning", captured!.Icon);
        Assert.Equal(AdminConfirmTone.Warning, captured.IconTone);
        Assert.False(captured.Danger);
        Assert.Equal("Remove", captured.ConfirmText);
    }

    [Fact]
    public void Stylesheets_group_is_labelled_and_add_block_type_passes_property_subtitle()
    {
        using var context = NewContext();
        ModalOptions? capturedOptions = null;
        var modalRef = Fake<IModalReference>.Create((method, _) => method.Name switch
        {
            "get_Result" => Task.FromResult(ModalResult.Cancel()),
            _ => null
        });
        var modalService = Fake<IModalService>.Create((method, args) =>
        {
            if (method.Name == nameof(IModalService.Show))
            {
                capturedOptions = args?.OfType<ModalOptions>().FirstOrDefault();
                return modalRef;
            }

            return null;
        });

        var property = new PropertyType { Name = "Body", Alias = "body" };
        var settingsContext = new PropertySettingsContext(property, new BlockListEditorProperty(), "Article");

        var cut = context.Render<CascadingValue<PropertySettingsContext>>(p => p
            .Add(x => x.Value, settingsContext)
            .AddChildContent<CascadingValue<IModalService>>(m => m
                .Add(x => x.Value, modalService)
                .AddChildContent<BlockListEditorSettings>(s => s
                    .Add(x => x.SettingsModel, "{}"))));

        var group = cut.Find("[role=group][aria-labelledby=blockListSettingsStylesheetsLabel]");
        Assert.Equal("blockListSettingsStylesheetsHelp", group.GetAttribute("aria-describedby"));
        Assert.NotNull(cut.Find("#blockListSettingsStylesheetsLabel"));
        Assert.NotNull(cut.Find("#blockListSettingsStylesheetsHelp"));

        cut.Find("[data-zauber-list-add=block-type]").Click();
        Assert.NotNull(capturedOptions);
        Assert.Equal("For Body", capturedOptions!.Subtitle);
    }

    [Fact]
    public void Expand_previews_by_default_defaults_off_and_round_trips()
    {
        using var context = NewContext();
        var saved = new List<string>();
        var cut = RenderSettings(context, "{}", saved);

        var label = cut.Find("label[for=blockListSettingsExpandPreviews]");
        Assert.Equal("Expand previews by default", label.TextContent.Trim());
        var toggle = cut.Find("input[name=blockListSettingsExpandPreviews]");
        Assert.False(toggle.HasAttribute("checked"));

        // Enable and save
        cut.Find(".rz-switch").Click();
        cut.Find("form").Submit();
        var json = Assert.Single(saved);
        var model = JsonSerializer.Deserialize<BlockListEditorSettingsModel>(json)!;
        Assert.True(model.ExpandPreviewsByDefault);

        // Reloading saved settings restores the checked state
        var reloaded = RenderSettings(context, json, []);
        Assert.True(reloaded.Find("input[name=blockListSettingsExpandPreviews]").HasAttribute("checked"));
    }

    // A search result's button, by the type's name
    private static AngleSharp.Dom.IElement Result(IRenderedComponent<ElementTypePickerPanel> cut, string name) =>
        cut.FindAll(".zauber-picker-result")
            .Single(r => r.QuerySelector(".zauber-picker-result-name")!.TextContent == name);

    private static AdminTestContext NewContext()
    {
        var context = new AdminTestContext();
        context.Services.AddSingleton(Fake<IContentService>.Create((method, _) => method.Name switch
        {
            nameof(IContentService.QueryContentTypesAsync) => Task.FromResult(new PaginatedList<ContentType>
            {
                Items = [Hero, HeroSettings, Text]
            }),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));
        return context;
    }

    private static IRenderedComponent<BlockListEditorSettings> RenderSettings(BunitContext context, string settings,
        List<string> saved) =>
        context.Render<BlockListEditorSettings>(p => p
            .Add(x => x.SettingsModel, settings)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<string>(saved, saved.Add)));
}
