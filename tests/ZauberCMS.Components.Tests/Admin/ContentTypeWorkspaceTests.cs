using System.Text.RegularExpressions;

namespace ZauberCMS.Components.Tests.Admin;

/// <summary>
/// The content type workspace's markup (R5.1; UI-UX guide §6.14, §7.10; mock-ups types/t01-a, t20-a, t20-b): the band,
/// the canvas and the footer of the content workspace, the whole of it the type's form. Behaviour is in the E2E
/// TypeEditorTests; these pin what used to be pinned on the old header (D390, ZP-230, ZA-670).
/// </summary>
public class ContentTypeWorkspaceTests
{
    private static string Editor => EditorPanelFixesTests.Source("Admin/StructureSection/ContentTypeEditor.razor");

    [Fact]
    public void R51_the_workspace_is_the_form_so_enter_in_the_name_box_saves()
    {
        var source = Editor;
        var form = source.IndexOf("<EditForm Model=\"ContentType\" OnSubmit=\"Save\" class=\"zauber-ws\">", StringComparison.Ordinal);
        var band = source.IndexOf("<div class=\"zauber-ws-head\">", StringComparison.Ordinal);
        var nameBox = source.IndexOf("Name=\"Name\"", StringComparison.Ordinal);
        var canvas = source.IndexOf("<div class=\"zauber-ws-scroll\">", StringComparison.Ordinal);
        var summary = source.IndexOf("<FormErrorSummary/>", StringComparison.Ordinal);
        var footer = source.IndexOf("<AdminFooterActions SaveSubmitsForm=\"true\"", StringComparison.Ordinal);
        var formEnd = source.IndexOf("</EditForm>", StringComparison.Ordinal);

        // The band with the name box, then the canvas with the summary over the cards, then the footer whose Save is
        // the form's submit (Ctrl S presses it, R3.7): all in the one form, which is the workspace (.zauber-ws)
        Assert.True(form >= 0 && band > form && nameBox > band && canvas > nameBox && summary > canvas && footer > summary &&
                    formEnd > footer, "The type workspace is not one form: band, canvas with the summary, footer");
    }

    [Fact]
    public void R51_the_band_ends_with_the_actions_menu_of_the_stored_type()
    {
        var row = Regex.Match(Editor, "<div class=\"zauber-ws-row has-sub\">(?<body>.*?)\r?\n        </div>\r?\n",
            RegexOptions.Singleline).Groups["body"].Value;

        // Back, the icon, the name, the views, then the tree's menus for the stored type (ZP-230), only once it is saved
        var back = row.IndexOf("Icon=\"arrow_back\"", StringComparison.Ordinal);
        var views = row.IndexOf("<RadzenSelectBar TValue=\"WorkspaceView\"", StringComparison.Ordinal);
        var menu = row.IndexOf("<EntityActionsMenu LoadItem=\"@LoadStoredTypeAsync\"", StringComparison.Ordinal);
        Assert.True(back >= 0 && views > back && menu > views, "The band's row is not Back … views, Actions");
        Assert.Contains("class=\"zauber-ws-actions\"", row[menu..], StringComparison.Ordinal);
        Assert.Matches(@"@if \(ContentTypeId != null\)\s*\{\s*<EntityActionsMenu", row);
    }

    [Fact]
    public void R51_the_alias_lock_is_a_named_button_and_the_alias_follows_the_name_only_while_new()
    {
        var source = Editor;

        // The lock is a button with its name and tooltip (t20-a, t20-b), not a muted decoration (ZA-670's icon)
        // One button across both states, so it keeps the focus when it locks (ZA-1065)
        Assert.Contains("<IconButton @ref=\"_lockButton\" Icon=\"@(_aliasUnlocked ? \"lock_open\" : \"lock_outline\")\"", source, StringComparison.Ordinal);
        Assert.Contains("Label=\"@(_aliasUnlocked ? L[\"structure_lockAlias\"] : L[\"structure_unlockAlias\"])\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("<RadzenIcon Icon=\"lock_outline\"", source, StringComparison.Ordinal);
        // Following: only while new (RV-38; it was every rename, ContentTypeEditor.razor:54 before R5.1)
        Assert.Contains("_aliasFollowsName = ContentTypeId == null;", source, StringComparison.Ordinal);
        Assert.Matches(@"if \(_aliasFollowsName && !_aliasUnlocked\)\s*\{\s*ContentType\.Alias = _slugHelper\.GenerateSlug\(name\);", source);
    }
}
