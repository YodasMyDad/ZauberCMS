using Microsoft.Playwright;

namespace ZauberCMS.Admin.E2E.Infrastructure;

/// <summary>
/// Holds a component's script module (served under its fingerprinted name, <c>Folder/Name.&lt;hash&gt;.razor.js</c>)
/// until <see cref="Release"/>: a slow first load, as long as a test needs. The component imports it as it first
/// renders, so until then it runs without it.
/// </summary>
public sealed class HeldScript
{
    private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private HeldScript()
    {
    }

    /// <summary>
    /// Holds, on <paramref name="page"/>, the script whose address contains <paramref name="path"/> (for example
    /// <c>/Trees/BaseTree.</c>). Call it before the page is opened.
    /// </summary>
    public static async Task<HeldScript> HoldAsync(IPage page, string path)
    {
        var held = new HeldScript();
        await page.RouteAsync(url => url.Contains(path, StringComparison.Ordinal) &&
                                     url.Split('?')[0].EndsWith(".razor.js", StringComparison.Ordinal), async route =>
        {
            await held._release.Task;
            await route.ContinueAsync();
        });
        return held;
    }

    /// <summary>Lets the script load.</summary>
    public void Release() => _release.TrySetResult();
}
