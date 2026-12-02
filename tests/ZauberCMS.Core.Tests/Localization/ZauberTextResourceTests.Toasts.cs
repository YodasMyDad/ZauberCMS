using System.Text.RegularExpressions;

namespace ZauberCMS.Core.Tests.Localization;

/// <summary>
/// ZA-781, UI guide §6.7: a toast's title says what happened and to what ("'Home' saved"), the item's name in single
/// quotes, and its text is at most one sentence. Each <c>ToastSuccess</c>, <c>ToastInfo</c>, <c>ToastWarning</c>,
/// <c>ToastError</c>, <c>Toast</c> and <c>ToastResult</c> call is read from the source, its title's and text's keys
/// found as the guard above finds them, and their English held to the rule. A service's or Identity's words (a text
/// built at run time) are the service's, and are not read; a title must be a ZauberText key.
/// </summary>
public partial class ZauberTextResourceTests
{
    // The helper and the legacy extension make toasts of a message's type (workspace/c10-e); everything else goes
    // through them
    private static readonly HashSet<string> ToastHelpers =
    [
        "ZauberCMS.Components/Core/Extensions/AdminToast.cs",
        "ZauberCMS.Components/Core/Extensions/NotificationServiceExtensions.cs"
    ];

    // The helper's own titles: a call names what happened instead
    private static readonly HashSet<string> MessageTypeTitles = ["general_success", "general_info", "general_warning", "general_error"];

    // A title read from a variable, and the keys it is set from
    private static readonly Dictionary<string, string[]> ToastTitlesFromVariables = new(StringComparer.Ordinal)
    {
        // _missing: what the page did not find, said once it is drawn (ZA-592)
        ["ZauberCMS.Components/Admin/StructureSection/ContentTypeEditor.razor: message"] = ["content_contentTypeDoesNotExist"],
        ["ZauberCMS.Components/Admin/UsersSection/RoleEditor.razor: message"] = ["membership_roleNotFound"],
        ["ZauberCMS.Components/Admin/UsersSection/UserEditor.razor: message"] = ["membership_userNotFound"],
        // ContentPublishing.UnpublishAsync's success title, from its two callers
        ["ZauberCMS.Components/ContextMenus/ContentMenus/PublishContentContextMenu.cs: unpublishedText"] =
            ["contextMenus_contentUnpublished", "content_itemUnpublished"]
    };

    private const string OneSentence = "text of one sentence";
    private const string OneLine = "title of one line";
    private const string SubjectFirst = "title that starts with what it is about";
    private const string QuotedName = "name in quotes";
    private const string SentenceCase = "sentence case";

    // The words that are approved as they are, each excused from one rule
    private static readonly Dictionary<string, (string Rule, string Reason)> ApprovedToastWords = new(StringComparer.Ordinal)
    {
        ["trees_actionFailedDetail"] = (OneSentence, "two sentences: the approved s12-a text"),
        ["shared_noActions"] = (OneLine, "a sentence with its full stop as the title: the approved s12-a toast"),
        ["general_actionFailed"] = (SubjectFirst, "\"Action failed\" of any tree or Actions menu action: the approved s12-a title"),
        ["shared_saveRefused"] = (SubjectFirst, "\"Not saved\" over the form it is about: the approved s12-f title"),
        ["content_movedToRecycleBin"] = (SubjectFirst, "\"Moved to the recycle bin\": the approved s12-e toast"),
        ["contextMenus_mediaMovedToRecycleBin"] = (SubjectFirst, "\"Moved to the recycle bin\": the approved s12-e toast"),
        ["editors_deletedItemsRemoved"] = (SubjectFirst, "\"Deleted\" describes its subject, the deleted items"),
        ["content_versionRestored"] = (QuotedName, "{0} is the version's number"),
        ["content_versionNotRestored"] = (QuotedName, "{0} is the version's number"),
        ["editors_pickMax"] = (QuotedName, "{0} is the picker's maximum"),
        ["shared_loadFailed"] = (QuotedName, "R3.3's inline error, its {0} a region's title; the recycle bin's row toast reuses it")
    };

    // A title that starts with what happened and not with what it happened to ("Saved", "Not saved", "Moved to …"),
    // or with a word that names nothing ("Error", "Action failed")
    private static readonly HashSet<string> NoSubjectWords = new(["Action", "Error", "Success", "Info", "Warning", "Done", "Sorry"],
        StringComparer.OrdinalIgnoreCase);

    [Fact]
    public void ZA781_a_toast_says_what_happened_to_what_in_a_title_of_one_line_and_at_most_one_sentence()
    {
        var english = ResourceFiles().Where(f => f.Culture is null).SelectMany(f => f.Entries)
            .ToDictionary(e => e.Key, e => e.Value, StringComparer.Ordinal);
        var problems = new List<string>();
        var excused = new HashSet<string>(StringComparer.Ordinal);
        var variablesSeen = new HashSet<string>(StringComparer.Ordinal);
        var calls = 0;
        foreach (var project in CodeProjects)
        {
            foreach (var (path, file) in SourceFiles(project))
            {
                if (ToastHelpers.Contains(path))
                {
                    continue;
                }

                var source = Blank(Blank(file, RazorComment()), CommentLine());
                foreach (Match direct in DirectNotification().Matches(source))
                {
                    problems.Add($"{path}:{LineOf(source, direct.Index)}: {direct.Value.TrimStart('.')} shows a notification " +
                                 "past AdminToast: use ToastSuccess, ToastInfo, ToastWarning, ToastError or ToastResult");
                }

                foreach (Match call in ToastCall().Matches(source))
                {
                    calls++;
                    var at = $"{path}:{LineOf(source, call.Index)}";
                    var arguments = ArgumentTexts(source, call.Index + call.Length);
                    // Toast(kind, title, text) and ToastResult(result, title, L): the title second
                    var titleAt = call.Groups["kind"].Success && call.Groups["kind"].Value != "Result" ? 0 : 1;
                    var title = arguments.ElementAtOrDefault(titleAt) ?? string.Empty;
                    var titleKeys = KeysIn(title).ToList();
                    if (titleKeys.Count == 0)
                    {
                        var variable = $"{path}: {title.Trim()}";
                        if (ToastTitlesFromVariables.TryGetValue(variable, out var setFrom))
                        {
                            variablesSeen.Add(variable);
                            titleKeys = setFrom.Select(k => (k, false)).ToList();
                        }
                        else
                        {
                            problems.Add($"{at}: the title \"{title.Trim()}\" is not a ZauberText key: write what happened " +
                                         "as a title and pass a service's or Identity's words as the text");
                        }
                    }

                    foreach (var (key, plural) in titleKeys)
                    {
                        if (MessageTypeTitles.Contains(key))
                        {
                            problems.Add($"{at}: {key} is a message's type, the helper's own title: say what happened to what");
                            continue;
                        }

                        foreach (var value in Texts(english, key, plural))
                        {
                            problems.AddRange(TitleProblems(value, plural)
                                .Where(rule => !Excused(key, rule.Rule, excused))
                                .Select(rule => $"{at}: {key} \"{value}\": {rule.Problem}"));
                        }
                    }

                    var textAt = titleAt + 1;
                    if (call.Groups["kind"].Value == "Result" || arguments.Count <= textAt)
                    {
                        continue;
                    }

                    foreach (var (key, plural) in KeysIn(arguments[textAt]))
                    {
                        foreach (var value in Texts(english, key, plural))
                        {
                            if (MoreThanOneSentence().IsMatch(value) && !Excused(key, OneSentence, excused))
                            {
                                problems.Add($"{at}: {key} \"{value}\": the text is more than one sentence, or a question");
                            }
                        }
                    }
                }
            }
        }

        // An excuse or a variable nothing needs any more goes, so the lists stay the exceptions they are
        problems.AddRange(ApprovedToastWords.Where(a => !excused.Contains($"{a.Key}|{a.Value.Rule}"))
            .Select(a => $"{a.Key} is excused from the {a.Value.Rule} rule but needs it no more: take it out"));
        problems.AddRange(ToastTitlesFromVariables.Keys.Where(v => !variablesSeen.Contains(v))
            .Select(v => $"{v} is not a toast's title any more: take it out"));

        Assert.True(calls > 100, $"Only {calls} toast calls found: the scan is broken");
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    private static bool Excused(string key, string rule, HashSet<string> excused)
    {
        if (!ApprovedToastWords.TryGetValue(key, out var approved) || approved.Rule != rule)
        {
            return false;
        }

        excused.Add($"{key}|{rule}");
        return true;
    }

    // What breaks the title rule: more than one line, no subject, a capital after the name, the name not quoted
    private static IEnumerable<(string Rule, string Problem)> TitleProblems(string value, bool plural)
    {
        if (MoreThanOneSentence().IsMatch(value) || value.EndsWith('.'))
        {
            yield return (OneLine, "a title is one line, with no full stop and no question");
        }

        var words = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var first = words[0].Trim('\'');
        if (words.Length < 2 ||
            (!Placeholder().IsMatch(value) && (NoSubjectWords.Contains(first) || first == "Not" || first.EndsWith("ed", StringComparison.Ordinal))))
        {
            yield return (SubjectFirst, "the title says what happened to what (\"'Home' saved\", \"Recycle bin emptied\")");
        }

        if (CapitalAfterPlaceholder().IsMatch(value))
        {
            yield return (SentenceCase, "sentence case: no capital after the name (\"'{0}' saved\")");
        }

        // A plural's {0} is its count
        if (!plural && value.Contains("{0}", StringComparison.Ordinal) && !value.Contains("'{0}'", StringComparison.Ordinal))
        {
            yield return (QuotedName, "the item's name is in single quotes: '{0}'");
        }
    }

    // The keys an argument reads: L["key"…] and L.Plural("key", …), the second true for a plural
    private static IEnumerable<(string Key, bool Plural)> KeysIn(string argument) =>
        KeyUse().Matches(argument).Select(m => (m.Groups["key"].Value, false))
            .Concat(PluralUse().Matches(argument).Select(m => (m.Groups["key"].Value, true)));

    // A key's English, every form of a plural one; a key not in the files is the guard above's to report
    private static IEnumerable<string> Texts(Dictionary<string, string> english, string key, bool plural) =>
        plural
            ? english.Where(e => PluralFormName().Match(e.Key) is { Success: true } form && form.Groups["base"].Value == key)
                .Select(e => e.Value)
            : english.TryGetValue(key, out var value) ? [value] : [];

    // The arguments of the call whose '(' is just before start, each one's source, split at its top-level commas
    private static List<string> ArgumentTexts(string source, int start)
    {
        var arguments = new List<string>();
        var depth = 0;
        var from = start;
        for (var i = start; i < source.Length; i++)
        {
            var c = source[i];
            if (c is '"' or '$' or '@' && StringAt(source, i))
            {
                i = SkipString(source, i) - 1;
            }
            else if (c == '\'')
            {
                i = source.IndexOf('\'', i + (source[i + 1] == '\\' ? 3 : 2));
            }
            else if (c is '(' or '[' or '{')
            {
                depth++;
            }
            else if (c is ')' or ']' or '}')
            {
                if (depth-- == 0)
                {
                    arguments.Add(source[from..i]);
                    return arguments;
                }
            }
            else if (c == ',' && depth == 0)
            {
                arguments.Add(source[from..i]);
                from = i + 1;
            }
        }

        throw new InvalidOperationException($"No end to the argument list at {start}");
    }

    // NotificationService.ToastSuccess(…), ToastInfo, ToastWarning, ToastError, Toast(kind, …), ToastResult(…)
    [GeneratedRegex(@"\.Toast(?<kind>Success|Info|Warning|Error|Result)?\(")]
    private static partial Regex ToastCall();

    // Radzen's own call, or the legacy extension's
    [GeneratedRegex(@"\.(?:Notify|Show(?:Error|Warning|Success)?Notifications?)\(")]
    private static partial Regex DirectNotification();

    // A sentence's end with more after it, or a question
    [GeneratedRegex(@"[.!?]\s+\S|\?$")]
    private static partial Regex MoreThanOneSentence();

    [GeneratedRegex(@"\}'?\s+\p{Lu}")]
    private static partial Regex CapitalAfterPlaceholder();
}
