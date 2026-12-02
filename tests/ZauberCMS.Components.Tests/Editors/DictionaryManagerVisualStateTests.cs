using System.Text.Json;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Tests.Admin;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Validation;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// The Dictionary manager (E11, UI redesign R3.17; mock-ups <c>editors/e11-a</c>, <c>e11-b</c>, <c>e11-c</c>; RV-34): a
/// key and a value box per pair with an outlined trash Remove, a caption row naming the columns, the new pair and a
/// labelled Add last; its error and read-only states, and a refused pair (no key, a key already used, a key edited to
/// one in use) said under its boxes, which keep what was typed.
/// </summary>
public class DictionaryManagerVisualStateTests
{
    private static readonly string Facts = JsonSerializer.Serialize(new Dictionary<string, string>
    {
        ["Client"] = "Private client",
        ["Location"] = "Hackney, London",
        ["Completed"] = "2025",
        ["Floor area"] = "142 m²"
    });

    // Bug (ZA-868): with its last pair removed the dictionary stored "{}", which the page's required check took for a
    // value
    [Fact]
    public void ZA868_a_required_dictionary_whose_last_pair_is_removed_is_refused()
    {
        using var context = new AdminTestContext();
        var host = EditorHost.Render<DictionaryManagerProperty>(context, "Project facts",
            JsonSerializer.Serialize(new Dictionary<string, string> { ["Client"] = "Private client" }));

        host.Rendered.Find(".zauber-kv-remove button[aria-label='Remove Client']").Click();

        var sent = host.Changes[^1];
        Assert.Equal("{}", sent);
        Assert.True(PropertyPatterns.IsMissing(new PropertyType { ComponentAlias = "ZauberCMS.DictionaryManager", IsRequired = true }, sent));
    }

    [Fact]
    public void Default_a_key_and_value_box_per_pair_with_remove_then_the_new_pair_and_add()
    {
        using var context = new AdminTestContext();
        var host = EditorHost.Render<DictionaryManagerProperty>(context, "Project facts", Facts);

        // The caption row names the columns for the eye; each box carries its own name
        var head = host.Rendered.Find(".zauber-kv-head");
        Assert.Equal("true", head.GetAttribute("aria-hidden"));
        Assert.Equal(["Key", "Value", ""], head.Children.Select(c => c.TextContent));

        var pairs = host.Rendered.FindAll(".zauber-kv:not(.zauber-kv-head):not(.zauber-kv-add)");
        Assert.Equal(4, pairs.Count);
        var second = pairs[1];
        var key = second.QuerySelector(".zauber-kv-key input")!;
        Assert.Equal("Location", key.GetAttribute("value"));
        Assert.Equal("Key", key.GetAttribute("aria-label"));
        Assert.Contains("rz-textbox", key.ClassList);
        Assert.Equal("Value for Location", second.QuerySelector(".zauber-kv-value input")!.GetAttribute("aria-label"));
        var remove = second.QuerySelector(".zauber-kv-remove button")!;
        Assert.Equal("Remove Location", remove.GetAttribute("aria-label"));
        Assert.Contains("rz-variant-outlined", remove.ClassList);
        Assert.Contains("delete", remove.TextContent);

        // The new pair and Add last
        var add = host.Rendered.Find(".zauber-kv-add");
        Assert.Equal(["New key", "New value"], add.QuerySelectorAll("input").Select(i => i.GetAttribute("aria-label")));
        Assert.Contains("Add", add.QuerySelector("button")!.TextContent);
        Assert.DoesNotContain("aria-invalid", host.Rendered.Markup);
    }

    [Fact]
    public void Error_marks_the_new_pairs_boxes_and_ties_them_to_the_message()
    {
        using var context = new AdminTestContext();
        var host = EditorHost.Render<DictionaryManagerProperty>(context, "Project facts", invalid: true);

        Assert.Equal("true", host.Group.GetAttribute("data-zauber-invalid"));
        Assert.Contains(host.Message, host.Rendered.Find(".zauber-field-message").TextContent);
        Assert.All(host.Rendered.FindAll(".zauber-kv-add input"), box =>
        {
            Assert.Equal("true", box.GetAttribute("aria-invalid"));
            Assert.Equal(host.MessageId, box.GetAttribute("aria-describedby"));
        });
        // No pairs: the new pair is the first row
        Assert.Contains("zauber-kv-first", host.Rendered.Find(".zauber-kv-add").ClassList);
    }

    [Fact]
    public void Read_only_the_keys_and_values_as_text()
    {
        using var context = new AdminTestContext();
        var host = EditorHost.Render<DictionaryManagerProperty>(context, "Project facts", Facts, readOnly: true);

        var list = host.Rendered.Find("dl.zauber-kv-ro");
        Assert.Equal(["Client", "Location", "Completed", "Floor area"], list.QuerySelectorAll("dt").Select(x => x.TextContent));
        Assert.Equal("Hackney, London", list.QuerySelectorAll("dd")[1].TextContent);
        Assert.Empty(host.Rendered.FindAll("input"));
        Assert.Empty(host.Rendered.FindAll("button"));
    }

    // Bug (R3.17, M3.9; e11-c): Add with a key already used, or a value with no key, emptied nothing and said nothing
    // (DictionaryEditor.razor:49-59). Now the new key's box says why under the pair and keeps what was typed.
    [Theory]
    [InlineData("Location", "Islington, London", "There is already a key named Location")]
    [InlineData("", "Grade II listed", "Enter a key for this value")]
    [InlineData("   ", "Grade II listed", "Enter a key for this value")]
    public void A_new_pair_that_cannot_be_added_is_refused_under_it_and_kept(string newKey, string newValue, string expected)
    {
        using var context = new AdminTestContext();
        var host = EditorHost.Render<DictionaryManagerProperty>(context, "Project facts", Facts);

        var boxes = host.Rendered.FindAll(".zauber-kv-add input");
        boxes[0].Input(newKey);
        host.Rendered.FindAll(".zauber-kv-add input")[1].Input(newValue);
        host.Rendered.Find(".zauber-kv-add button").Click();

        var key = host.Rendered.FindAll(".zauber-kv-add input")[0];
        var message = host.Rendered.Find(".zauber-kv-add + .zauber-kv-message .zauber-field-message");
        Assert.Equal(expected, message.TextContent.Replace("error", string.Empty).Trim());
        Assert.Equal("true", key.GetAttribute("aria-invalid"));
        Assert.Equal(message.GetAttribute("id"), key.GetAttribute("aria-describedby"));
        Assert.Equal(newKey, key.GetAttribute("value") ?? string.Empty);
        Assert.Equal(newValue, host.Rendered.FindAll(".zauber-kv-add input")[1].GetAttribute("value"));
        Assert.Empty(host.Changes);

        // Typing in the key's box clears the message
        host.Rendered.FindAll(".zauber-kv-add input")[0].Input("Listing");
        Assert.Empty(host.Rendered.FindAll(".zauber-kv-message"));
        host.Rendered.Find(".zauber-kv-add button").Click();
        Assert.Equal(newValue, JsonSerializer.Deserialize<Dictionary<string, string>>(host.Changes.Single())!["Listing"]);
    }

    // Bug (R3.17, M3.9; e11-c): a key edited to one another pair has, or emptied, was dropped silently
    // (DictionaryEditor.razor:82-88): the box showed the refused key while the pair kept its old one
    [Theory]
    [InlineData("Client", "There is already a key named Client")]
    [InlineData("", "Enter a key for this value")]
    public void A_key_edited_to_one_in_use_or_to_nothing_is_refused_under_its_pair(string edited, string expected)
    {
        using var context = new AdminTestContext();
        var host = EditorHost.Render<DictionaryManagerProperty>(context, "Project facts", Facts);

        PairKey(host, 2).Change(edited);

        var key = PairKey(host, 2);
        Assert.Equal(edited, key.GetAttribute("value") ?? string.Empty);
        Assert.Equal("true", key.GetAttribute("aria-invalid"));
        // Under that pair, across its columns, before the next pair
        var message = host.Rendered.Find(".zauber-kv-message .zauber-field-message");
        Assert.Equal(expected, message.TextContent.Replace("error", string.Empty).Trim());
        Assert.Equal(message.GetAttribute("id"), key.GetAttribute("aria-describedby"));
        // The pair keeps its key: nothing changed
        Assert.Empty(host.Changes);
        Assert.Equal("Value for Completed", host.Rendered.FindAll(".zauber-kv-value input")[2].GetAttribute("aria-label"));

        // Typing clears the message; a key not in use is taken, the pairs keep their order
        PairKey(host, 2).Input("Year");
        Assert.Empty(host.Rendered.FindAll(".zauber-kv-message"));
        PairKey(host, 2).Change("Year");
        var saved = JsonSerializer.Deserialize<Dictionary<string, string>>(host.Changes.Single())!;
        Assert.Equal(["Client", "Location", "Year", "Floor area"], saved.Keys);
        Assert.Equal("2025", saved["Year"]);
    }

    // A refused key typed away and back to the same text fires no change event: leaving the box checks it again, so the
    // box never shows a key the pair does not have with nothing said (P3h review)
    [Fact]
    public void A_refused_key_typed_back_is_refused_again_when_its_box_is_left()
    {
        using var context = new AdminTestContext();
        var host = EditorHost.Render<DictionaryManagerProperty>(context, "Project facts", Facts);

        PairKey(host, 2).Change("Client");
        Assert.Single(host.Rendered.FindAll(".zauber-kv-message"));
        PairKey(host, 2).Input("Client");
        Assert.Empty(host.Rendered.FindAll(".zauber-kv-message"));

        PairKey(host, 2).FocusOut();
        Assert.Single(host.Rendered.FindAll(".zauber-kv-message"));
        Assert.Equal("true", PairKey(host, 2).GetAttribute("aria-invalid"));
        Assert.Empty(host.Changes);
    }

    [Fact]
    public void Enter_in_the_new_pair_adds_it()
    {
        using var context = new AdminTestContext();
        var host = EditorHost.Render<DictionaryManagerProperty>(context, "Project facts", Facts);

        host.Rendered.FindAll(".zauber-kv-add input")[0].Input("Architect");
        host.Rendered.FindAll(".zauber-kv-add input")[1].Input("Fenwick Hale");
        host.Rendered.FindAll("[data-zauber-enter-adds]")[1].KeyDown(new KeyboardEventArgs { Key = "Enter" });

        var saved = JsonSerializer.Deserialize<Dictionary<string, string>>(host.Changes.Single())!;
        Assert.Equal("Architect", saved.Keys.Last());
        Assert.Equal("Fenwick Hale", saved["Architect"]);
    }

    [Fact]
    public void At_390_the_pairs_stack_with_each_box_named_and_44px_targets()
    {
        var css = EditorPanelFixesTests.Source("Shared/DictionaryEditor.razor.css");

        var mobile = css[css.IndexOf("@media (max-width: 768px)", StringComparison.Ordinal)..];
        Assert.Contains("grid-template-areas: \"kl kl\" \"k x\" \"vl vl\" \"v v\"", mobile);
        Assert.Contains("min-height: var(--zauber-size-touch-target)", mobile);
        Assert.Contains(".zauber-kv-label {", mobile);
    }

    private static AngleSharp.Dom.IElement PairKey(EditorHost host, int index) =>
        host.Rendered.FindAll(".zauber-kv:not(.zauber-kv-head):not(.zauber-kv-add) .zauber-kv-key input")[index];
}
