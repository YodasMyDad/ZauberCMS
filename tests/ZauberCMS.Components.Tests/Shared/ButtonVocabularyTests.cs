using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Radzen;
using ZauberCMS.Components.Shared;

namespace ZauberCMS.Components.Tests.Shared;

/// <summary>
/// The shared buttons render the button vocabulary's roles (Docs/ui-ux/UI-UX-GUIDE.md §6.1, Roadmap R1.4): a footer's
/// Save is the primary role (Primary, filled), its Cancel the secondary one (Base, outlined), and an icon button the
/// tertiary one (Base, text) named by its label; md (the default) or sm, nothing else. Read from the classes Radzen
/// gives the button (<c>rz-primary</c>, <c>rz-variant-filled</c>, <c>rz-shade-default</c>, <c>rz-button-md</c>).
/// The source guard (TypographyGuardTests.Buttons_use_the_vocabulary) checks every other button's markup.
/// </summary>
public class ButtonVocabularyTests
{
    private static readonly ButtonRole Primary = new("primary", "filled", "default", "md");
    private static readonly ButtonRole Secondary = new("base", "outlined", "default", "md");

    [Fact]
    public void Save_is_the_primary_role_filled_at_the_default_size()
    {
        using var context = new AdminTestContext();
        var footer = context.Render<AdminFooterActions>(p => p.Add(f => f.Save, () => { }));

        var save = Assert.Single(footer.FindAll("button"));
        Assert.Equal(Primary, RoleOf(save));
        Assert.Equal("Save", TextOf(save));
        Assert.Equal("button", save.GetAttribute("type"));
    }

    [Fact]
    public void Cancel_is_the_secondary_role_before_save()
    {
        using var context = new AdminTestContext();
        var footer = context.Render<AdminFooterActions>(p => p
            .Add(f => f.Save, () => { })
            .Add(f => f.Cancel, () => { }));

        var buttons = footer.FindAll("button");
        Assert.Equal(["Cancel", "Save"], buttons.Select(TextOf));
        Assert.Equal(Secondary, RoleOf(buttons[0]));
        Assert.Equal(Primary, RoleOf(buttons[1]));
    }

    [Fact]
    public void A_form_s_save_is_its_submit_button_in_the_primary_role()
    {
        using var context = new AdminTestContext();
        var footer = context.Render<AdminFooterActions>(p => p
            .Add(f => f.SaveSubmitsForm, true)
            .Add(f => f.Cancel, () => { }));

        var buttons = footer.FindAll("button");
        Assert.Equal(Secondary, RoleOf(buttons[0]));
        Assert.Equal(Primary, RoleOf(buttons[1]));
        Assert.Equal("submit", buttons[1].GetAttribute("type"));
    }

    [Fact]
    public void Busy_or_with_nothing_to_save_the_buttons_keep_their_roles()
    {
        using var context = new AdminTestContext();
        var busy = context.Render<AdminFooterActions>(p => p
            .Add(f => f.Save, () => { })
            .Add(f => f.Cancel, () => { })
            .Add(f => f.IsBusy, true));
        var unchanged = context.Render<AdminFooterActions>(p => p
            .Add(f => f.Save, () => { })
            .Add(f => f.SaveDisabled, true));

        Assert.Equal([Secondary, Primary], busy.FindAll("button").Select(RoleOf));
        Assert.Equal(Primary, RoleOf(Assert.Single(unchanged.FindAll("button"))));
    }

    [Fact]
    public void A_footer_without_save_or_cancel_has_only_its_own_buttons()
    {
        using var context = new AdminTestContext();
        var footer = context.Render<AdminFooterActions>(p => p
            .Add(f => f.Breadcrumb, "Home")
            .AddChildContent("<span>Saved</span>"));

        Assert.Empty(footer.FindAll("button"));
    }

    [Fact]
    public void Save_and_cancel_run_what_they_are_given()
    {
        using var context = new AdminTestContext();
        var pressed = new List<string>();
        var footer = context.Render<AdminFooterActions>(p => p
            .Add(f => f.Save, () => pressed.Add("save"))
            .Add(f => f.Cancel, () => pressed.Add("cancel")));

        footer.FindAll("button")[0].Click();
        footer.FindAll("button")[1].Click();

        Assert.Equal(["cancel", "save"], pressed);
    }

    [Fact]
    public void An_icon_button_is_the_tertiary_role_named_by_its_label()
    {
        using var context = new AdminTestContext();
        var clicks = 0;
        var icon = context.Render<IconButton>(p => p
            .Add(b => b.Icon, "close")
            .Add(b => b.Label, "Remove Home")
            .Add(b => b.Click, EventCallbackFor(() => clicks++)));

        var button = icon.Find("button");
        Assert.Equal(new ButtonRole("base", "text", "default", "md"), RoleOf(button));
        Assert.Equal("Remove Home", button.GetAttribute("aria-label"));
        Assert.Equal("Remove Home", button.GetAttribute("title"));
        Assert.Equal("button", button.GetAttribute("type"));
        Assert.Null(button.QuerySelector(".rz-button-text")); // the icon only: its name is the label

        button.Click();
        Assert.Equal(1, clicks);
    }

    [Fact]
    public void An_icon_button_in_a_row_or_toolbar_is_small_and_keeps_its_role()
    {
        using var context = new AdminTestContext();
        var icon = context.Render<IconButton>(p => p
            .Add(b => b.Icon, "keyboard_arrow_up")
            .Add(b => b.Label, "Move up")
            .Add(b => b.Size, ButtonSize.Small));

        Assert.Equal(new ButtonRole("base", "text", "default", "sm"), RoleOf(icon.Find("button")));
    }

    private sealed record ButtonRole(string Style, string Variant, string Shade, string Size);

    private static readonly string[] Styles =
        ["primary", "secondary", "base", "success", "danger", "warning", "info", "light", "dark"];

    private static readonly string[] Sizes = ["xs", "sm", "md", "lg"];

    // The role Radzen's classes give the button: rz-{style}, rz-variant-{variant}, rz-shade-{shade}, rz-button-{size}
    private static ButtonRole RoleOf(IElement button)
    {
        var classes = button.ClassList.ToList();
        Assert.Contains("rz-button", classes);
        return new ButtonRole(
            Assert.Single(Styles, style => classes.Contains("rz-" + style)),
            Single(classes, "rz-variant-"),
            Single(classes, "rz-shade-"),
            Assert.Single(Sizes, size => classes.Contains("rz-button-" + size)));
    }

    // The button's text (Radzen writes the icon's name in the same box)
    private static string? TextOf(IElement button) => button.QuerySelector(".rz-button-text")?.TextContent.Trim();

    private static string Single(List<string> classes, string prefix) =>
        Assert.Single(classes, c => c.StartsWith(prefix, StringComparison.Ordinal))[prefix.Length..];

    private static Microsoft.AspNetCore.Components.EventCallback<MouseEventArgs> EventCallbackFor(Action action) =>
        Microsoft.AspNetCore.Components.EventCallback.Factory.Create<MouseEventArgs>(new object(), action);
}
