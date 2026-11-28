using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace ZauberCMS.Components.Shared;

/// <summary>
/// A heading in the admin (Docs/AdminUI.md "Typography and page layout", Roadmap D361): its <see cref="Role"/> is how
/// it looks, its <see cref="Level"/> is its tag (<c>h1</c>–<c>h6</c>), its place in the page's outline (WCAG 2.1
/// 1.3.1, D150), so the two are chosen apart: a group's heading in a side panel is an <c>h3</c> under the panel's
/// <c>h2</c> title and looks like every other group's. Use it in place of a raw <c>&lt;h3&gt;</c>, Radzen's
/// <c>TextStyle.H*</c> or a bold <c>div</c>. Attributes it does not declare (<c>id</c>, <c>class</c>, …) go to the
/// heading; a <c>class</c> is added to the role's.
/// </summary>
public sealed class AdminHeading : ComponentBase
{
    /// <summary>How the heading looks: a page's title, a box's or a group's. A box's by default.</summary>
    [Parameter] public AdminHeadingRole Role { get; set; } = AdminHeadingRole.Box;

    /// <summary>
    /// The tag's level, 1 to 6, from the headings above it on the page or in the panel; null for the role's usual one
    /// (a page 1, a box 2, a group 3).
    /// </summary>
    [Parameter] public int? Level { get; set; }

    /// <summary>The heading's text.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Other attributes, given to the heading.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    /// <summary>The class of a role: <c>zauber-page-title</c>, <c>zauber-box-title</c> or <c>zauber-group-title</c>.</summary>
    internal static string RoleClass(AdminHeadingRole role) => role switch
    {
        AdminHeadingRole.Page => "zauber-page-title",
        AdminHeadingRole.Group => "zauber-group-title",
        _ => "zauber-box-title"
    };

    /// <summary>The level a role's heading has when none is given: a page 1, a box 2, a group 3.</summary>
    internal static int DefaultLevel(AdminHeadingRole role) => role switch
    {
        AdminHeadingRole.Page => 1,
        AdminHeadingRole.Group => 3,
        _ => 2
    };

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (Level is < 1 or > 6)
        {
            throw new ArgumentOutOfRangeException(nameof(Level), Level, "A heading's level is 1 to 6.");
        }
    }

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        var css = RoleClass(Role);
        if (AdditionalAttributes != null && AdditionalAttributes.TryGetValue("class", out var extra) &&
            extra?.ToString() is { Length: > 0 } extraClass)
        {
            css += " " + extraClass;
        }

        builder.OpenElement(0, "h" + (Level ?? DefaultLevel(Role)).ToString(System.Globalization.CultureInfo.InvariantCulture));
        builder.AddMultipleAttributes(1, AdditionalAttributes);
        // After the others: the last value of an attribute wins, so this one is the role's class with any given
        builder.AddAttribute(2, "class", css);
        builder.AddContent(3, ChildContent);
        builder.CloseElement();
    }
}
