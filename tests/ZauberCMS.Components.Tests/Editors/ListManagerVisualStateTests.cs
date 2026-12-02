using System.Text.Json;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Shared;
using ZauberCMS.Components.Tests.Admin;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Validation;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// The List manager (E11, UI redesign R3.17; mock-ups <c>editors/e11-a</c>, <c>e11-b</c>, <c>e11-c</c>; RV-34): each
/// value in its own box with an outlined trash Remove, the new value's box and a labelled Add after them; its error,
/// read-only and refused states. Global settings' lists are the same <see cref="ListEditor{TItem}"/>.
/// </summary>
public class ListManagerVisualStateTests
{
    private static readonly string[] OneValue = ["Amara Okafor"];

    private static readonly string Team = JsonSerializer.Serialize(new[] { "Amara Okafor", "Tom Fenwick", "Priya Hale" });

    [Fact]
    public void Default_each_value_in_a_box_with_remove_then_the_new_value_and_add()
    {
        using var context = new AdminTestContext();
        var host = EditorHost.Render<ListManagerProperty>(context, "Project team", Team);

        var rows = host.Rendered.FindAll("li.zauber-list-row");
        Assert.Equal(["Amara Okafor", "Tom Fenwick", "Priya Hale"],
            rows.Select(row => row.QuerySelector("input")!.GetAttribute("value")));
        // Focus is Radzen's input ring on each box (guide §4.8): each is a Radzen text box, named
        Assert.All(rows, row =>
        {
            var box = row.QuerySelector("input")!;
            Assert.Contains("rz-textbox", box.ClassList);
            Assert.Equal("Value", box.GetAttribute("aria-label"));
        });

        // Remove: an outlined trash icon button named by its value (RV-34)
        var remove = rows[1].QuerySelector("button")!;
        Assert.Equal("Remove Tom Fenwick", remove.GetAttribute("aria-label"));
        Assert.Contains("rz-variant-outlined", remove.ClassList);
        Assert.Contains("rz-button-icon-only", remove.ClassList);
        Assert.Contains("delete", remove.TextContent);

        // The new value's box and a labelled Add, after the values (Umbraco puts Add last)
        var add = host.Rendered.Find(".zauber-list-add");
        Assert.True(host.Rendered.Markup.IndexOf("zauber-list-values", StringComparison.Ordinal) <
                    host.Rendered.Markup.IndexOf("zauber-list-add", StringComparison.Ordinal));
        Assert.Equal("New value", add.QuerySelector("input")!.GetAttribute("aria-label"));
        Assert.Null(add.QuerySelector("input")!.GetAttribute("placeholder"));
        var addButton = add.QuerySelector("button")!;
        Assert.Equal("Add", addButton.TextContent.Trim().Replace("add", string.Empty, StringComparison.Ordinal).Trim());
        Assert.Contains("rz-variant-outlined", addButton.ClassList);
        Assert.DoesNotContain("aria-invalid", host.Rendered.Markup);
    }

    [Fact]
    public void Error_marks_the_new_value_box_and_ties_it_to_the_message()
    {
        using var context = new AdminTestContext();
        var host = EditorHost.Render<ListManagerProperty>(context, "Project team", invalid: true);

        Assert.Equal("true", host.Group.GetAttribute("data-zauber-invalid"));
        Assert.Contains(host.Message, host.Rendered.Find(".zauber-field-message").TextContent);
        // Required with nothing in it: the new value's box is the one control, it takes the danger edge
        var box = host.Rendered.Find(".zauber-list-add input");
        Assert.Equal("true", box.GetAttribute("aria-invalid"));
        Assert.Equal(host.MessageId, box.GetAttribute("aria-describedby"));
        Assert.Empty(host.Rendered.FindAll("li.zauber-list-row"));
    }

    [Fact]
    public void Read_only_the_values_as_text_one_a_line()
    {
        using var context = new AdminTestContext();
        var host = EditorHost.Render<ListManagerProperty>(context, "Project team", Team, readOnly: true);

        var list = host.Rendered.Find("ul.zauber-ro");
        Assert.Equal(["Amara Okafor", "Tom Fenwick", "Priya Hale"], list.QuerySelectorAll("li").Select(li => li.TextContent));
        Assert.Empty(host.Rendered.FindAll("input"));
        Assert.Empty(host.Rendered.FindAll("button"));
    }

    // Bug (R3.17, M3.9; e11-c): Add with a value already in the list emptied the box and said nothing
    // (ListEditor.razor:55-58). Now the box keeps it, says why under it, and typing clears the message.
    [Fact]
    public void A_value_already_in_the_list_is_refused_under_its_box_and_kept()
    {
        using var context = new AdminTestContext();
        var host = EditorHost.Render<ListManagerProperty>(context, "Project team", Team);

        host.Rendered.Find(".zauber-list-add input").Input("Tom Fenwick");
        host.Rendered.Find(".zauber-list-add button").Click();

        var box = host.Rendered.Find(".zauber-list-add input");
        Assert.Equal("Tom Fenwick", box.GetAttribute("value"));
        Assert.Equal("true", box.GetAttribute("aria-invalid"));
        var message = host.Rendered.Find(".zauber-list-add + .zauber-field-message");
        Assert.Equal("Tom Fenwick is already in the list", message.TextContent.Replace("error", string.Empty).Trim());
        Assert.Equal(message.GetAttribute("id"), box.GetAttribute("aria-describedby"));
        // Nothing was saved or changed: no value reported, no toast
        Assert.Empty(host.Changes);
        Assert.Equal(3, host.Rendered.FindAll("li.zauber-list-row").Count);

        // Typing clears the message
        host.Rendered.Find(".zauber-list-add input").Input("Tom Fenwick-Hale");
        Assert.Empty(host.Rendered.FindAll(".zauber-field-message"));
        Assert.Null(host.Rendered.Find(".zauber-list-add input").GetAttribute("aria-invalid"));
    }

    [Fact]
    public void Add_and_Enter_add_the_value_after_the_others_and_empty_the_box()
    {
        using var context = new AdminTestContext();
        var host = EditorHost.Render<ListManagerProperty>(context, "Project team", Team);

        host.Rendered.Find(".zauber-list-add input").Input("  Jo Marsh ");
        host.Rendered.Find(".zauber-list-add button").Click();
        Assert.Equal(["Amara Okafor", "Tom Fenwick", "Priya Hale", "Jo Marsh"],
            JsonSerializer.Deserialize<string[]>(host.Changes[^1])!);
        Assert.Equal(string.Empty, host.Rendered.Find(".zauber-list-add input").GetAttribute("value") ?? string.Empty);

        // Enter in the box adds too, as Umbraco's multiple text string (the script keeps the form from saving)
        host.Rendered.Find(".zauber-list-add input").Input("Sam Reid");
        host.Rendered.Find("[data-zauber-enter-adds]").KeyDown(new KeyboardEventArgs { Key = "Enter" });
        Assert.Equal("Sam Reid", JsonSerializer.Deserialize<string[]>(host.Changes[^1])![^1]);

        // An empty box adds nothing and says nothing
        var changes = host.Changes.Count;
        host.Rendered.Find(".zauber-list-add button").Click();
        Assert.Equal(changes, host.Changes.Count);
        Assert.Empty(host.Rendered.FindAll(".zauber-field-message"));
    }

    // Bug (ZA-868): with its last value removed the list stored "[]", which the page's required check took for a value
    [Fact]
    public void ZA868_a_required_list_whose_last_value_is_removed_is_refused()
    {
        using var context = new AdminTestContext();
        var host = EditorHost.Render<ListManagerProperty>(context, "Project team", JsonSerializer.Serialize(OneValue));

        host.Rendered.Find("li.zauber-list-row button[aria-label='Remove Amara Okafor']").Click();

        var sent = host.Changes[^1];
        Assert.Equal("[]", sent);
        Assert.True(PropertyPatterns.IsMissing(new PropertyType { ComponentAlias = "ZauberCMS.ListManager", IsRequired = true }, sent));
    }

    [Fact]
    public void Global_settings_list_without_a_host_works_the_same()
    {
        using var context = new AdminTestContext();
        var values = new List<string> { "jpg" };
        List<string>? changed = null;
        var list = context.Render<ListEditor<string>>(p => p
            .Add(x => x.Value, values)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<List<string>>(this, v => changed = v)));

        list.Find(".zauber-list-add input").Input("png");
        list.Find(".zauber-list-add button").Click();

        Assert.Equal(["jpg", "png"], changed);
        Assert.Null(list.Find(".zauber-list-add input").GetAttribute("aria-invalid"));
    }

    [Fact]
    public void At_390_every_box_and_button_is_a_44px_target()
    {
        var css = EditorPanelFixesTests.Source("Shared/ListEditor.razor.css");

        var mobile = css[css.IndexOf("@media (max-width: 768px)", StringComparison.Ordinal)..];
        Assert.Contains("min-height: var(--zauber-size-touch-target)", mobile);
        Assert.Contains("min-width: var(--zauber-size-touch-target)", mobile);
    }
}
