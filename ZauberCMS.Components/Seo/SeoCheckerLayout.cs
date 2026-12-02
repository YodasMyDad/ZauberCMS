namespace ZauberCMS.Components.Seo;

/// <summary>
/// Where a <see cref="SeoChecker"/> is shown, which decides how its parts are laid out (UI redesign R7.5; mock-ups
/// <c>admin/p23-*</c>, <c>p26-a</c>, <c>p26-b</c>).
/// </summary>
public enum SeoCheckerLayout
{
    /// <summary>A page of its own (Settings › SEO checker): the address in a card, the results in a "Results" card
    /// whose title is an <c>h2</c>.</summary>
    Page,

    /// <summary>A side panel over a page (the tree's "SEO checker"): as <see cref="Page"/>, the results card's title an
    /// <c>h3</c> under the panel's <c>h2</c>, and a footer with Close.</summary>
    Panel,

    /// <summary>The SEO property's "SEO checker" tab: the address row, then the results under a "Results" caption, with
    /// no cards (they are inside the property's own card).</summary>
    Property
}
