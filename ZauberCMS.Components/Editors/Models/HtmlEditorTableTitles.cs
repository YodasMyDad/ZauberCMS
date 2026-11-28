using System.Globalization;
using Microsoft.Extensions.Localization;
using Radzen;
using Radzen.Blazor;

namespace ZauberCMS.Components.Editors.Models;

/// <summary>
/// The titles of Radzen's HTML editor table tools (insert a row or column, delete one, merge, split). Radzen's
/// <c>RadzenHtmlEditorTableTools</c> (13.3 and 13.4) titles its toolbar buttons from the editor's <c>TableStrings</c>
/// only, which are empty by default (its right-click menu falls back to Radzen's own text, the toolbar does not), so the buttons had
/// no name (ZA-350, Roadmap D282). An editor with the default tools, or with <c>RadzenHtmlEditorTableTools</c> (a
/// plugin's too), passes <c>TableStrings="@HtmlEditorTableTitles.Create(L, radzenLocalizer)"</c>. Each title is a
/// site's translation of Radzen's own key (<c>radzen_HtmlEditorTable_InsertRowAbove</c>, D93) when there is one, else
/// ZauberCMS's text, in Radzen's English words.
/// </summary>
public static class HtmlEditorTableTitles
{
    /// <summary>The nine table tools' titles, in the current UI culture.</summary>
    /// <param name="text">ZauberCMS's text (a component's <c>L</c>).</param>
    /// <param name="radzen">Radzen's text bridge (<see cref="ILocalizer"/>, registered by the admin), or null.</param>
    public static HtmlEditorTableStrings Create(IStringLocalizer text, ILocalizer? radzen)
    {
        var culture = CultureInfo.CurrentUICulture;
        string? Site(string radzenKey) => radzen?.Get(radzenKey, culture);

        return new HtmlEditorTableStrings
        {
            InsertRowAbove = Site("HtmlEditorTable_InsertRowAbove") ?? text["editors_htmlEditorInsertRowAbove"],
            InsertRowBelow = Site("HtmlEditorTable_InsertRowBelow") ?? text["editors_htmlEditorInsertRowBelow"],
            InsertColumnLeft = Site("HtmlEditorTable_InsertColumnLeft") ?? text["editors_htmlEditorInsertColumnLeft"],
            InsertColumnRight = Site("HtmlEditorTable_InsertColumnRight") ?? text["editors_htmlEditorInsertColumnRight"],
            DeleteRow = Site("HtmlEditorTable_DeleteRow") ?? text["editors_htmlEditorDeleteRow"],
            DeleteColumn = Site("HtmlEditorTable_DeleteColumn") ?? text["editors_htmlEditorDeleteColumn"],
            MergeRight = Site("HtmlEditorTable_MergeRight") ?? text["editors_htmlEditorMergeRight"],
            MergeDown = Site("HtmlEditorTable_MergeDown") ?? text["editors_htmlEditorMergeDown"],
            SplitCell = Site("HtmlEditorTable_SplitCell") ?? text["editors_htmlEditorSplitCell"],
        };
    }
}
