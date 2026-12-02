using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Options;
using ZauberCMS.Core.Settings;
using ZauberCMS.Core.Shared.Services;

namespace ZauberCMS.Components.Editors.Models;

/// <summary>
/// A rich text editor's stored HTML shown to read (UI redesign R3.17, guide §6.2: read-only is the value as text, the
/// editor not loaded; mock-ups <c>editors/e07-a</c>, <c>e08-a</c>): the rendering sanitiser's rules
/// (<see cref="DefaultHtmlSanitizerService"/>, ZA-572), without its path base, which belongs to a rendered page, not to
/// stored text (D141). Links stay links. One per editor: the last value's markup is kept, so a render that changes
/// nothing sanitises nothing.
/// </summary>
internal sealed class ReadOnlyHtml
{
    private DefaultHtmlSanitizerService? _sanitiser;
    private string? _html;
    private MarkupString _markup = new(string.Empty);

    /// <summary>The sanitised markup of <paramref name="html"/>; empty for none.</summary>
    public MarkupString Of(string? html, IOptions<ZauberSettings> options)
    {
        if (!string.Equals(html, _html, StringComparison.Ordinal))
        {
            _html = html;
            _markup = string.IsNullOrWhiteSpace(html)
                ? new MarkupString(string.Empty)
                : new MarkupString((_sanitiser ??= new DefaultHtmlSanitizerService(options)).Sanitize(html));
        }

        return _markup;
    }
}
