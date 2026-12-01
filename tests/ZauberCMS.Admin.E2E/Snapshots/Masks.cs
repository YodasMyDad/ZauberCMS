using Microsoft.Playwright;

namespace ZauberCMS.Admin.E2E.Snapshots;

/// <summary>
/// What changes between two runs on the same sample data, painted over in a screenshot: dates, times and relative
/// times ("3 minutes ago"), ids (GUIDs, also in addresses and fields), the Gravatar pictures, and toasts (which come
/// and go on a timer).
/// </summary>
public static class Masks
{
    public const string Attribute = "data-e2e-mask";

    private const string MarkScript =
        """
        () => {
          const moving = [
            /\b\d+\s+(second|minute|hour|day|week|month|year)s?\b/i,
            /\b(a|an|one)\s+(second|minute|hour|day|week|month|year)\b/i,
            /\b(just now|ago|from now|yesterday|today|tomorrow)\b/i,
            /\b\d{1,4}[\/.\-]\d{1,2}[\/.\-]\d{1,4}\b/,
            /\b\d{1,2}:\d{2}\b/,
            /\b(Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)[a-z]*\.?\s+\d{1,2}\b/i,
            /\b\d{1,2}\s+(Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)[a-z]*\b/i,
            /[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}/i
          ];
          const isMoving = t => !!t && moving.some(r => r.test(t));
          let count = 0;
          const walker = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
          for (let node = walker.nextNode(); node; node = walker.nextNode()) {
            const parent = node.parentElement;
            if (parent && !['SCRIPT', 'STYLE', 'NOSCRIPT'].includes(parent.tagName) && isMoving(node.nodeValue)) {
              parent.setAttribute('data-e2e-mask', '');
              count++;
            }
          }
          for (const field of document.querySelectorAll('input, textarea')) {
            if (isMoving(field.value)) { field.setAttribute('data-e2e-mask', ''); count++; }
          }
          return count;
        }
        """;

    /// <summary>Marks the moving parts of the page and returns the locators to mask.</summary>
    public static async Task<IEnumerable<ILocator>> MarkAsync(IPage page)
    {
        await page.EvaluateAsync<int>(MarkScript);
        return [page.Locator($"[{Attribute}], .rz-gravatar, .rz-notification-item")];
    }
}
