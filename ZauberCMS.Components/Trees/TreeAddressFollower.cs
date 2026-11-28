using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.Logging;
using ZauberCMS.Core.Shared;

namespace ZauberCMS.Components.Trees;

/// <summary>
/// Makes a section tree follow the page shown (ZA-369, Roadmap D262; public for a plugin's tree, ZP-180, D410). On
/// every navigation, however it came (a click in the tree, Back, a link in the admin, the address bar), and after a
/// navigation an editor kept ("Discard changes?", Stay, <see cref="TreeState.OnNavigationKept"/>), the tree is given
/// the address shown and selects that page's node, opening the levels above it. Umbraco's tree syncs to the open
/// workspace the same way, a package's tree too.
/// </summary>
/// <remarks>
/// The address is relative to the site (the path base taken off), unescaped, without its query and fragment, and
/// starts with a slash: <c>/admin/products/{id}</c>. The tree makes one in <c>OnInitialized</c>, before any await (a
/// navigation meanwhile is followed too), calls <see cref="FollowShownAsync"/> once it is first drawn and disposes it
/// with itself. The follow function runs in the circuit, on its dispatcher (where navigations and Stay are raised), so
/// it may change the tree's state and call <c>StateHasChanged</c>; a follow that throws is logged (a cancellation at
/// the debug level) and the tree keeps the node it had. Docs/AdminUI.md "Tree data" has an example.
/// </remarks>
public sealed class TreeAddressFollower : IDisposable
{
    private readonly NavigationManager _navigationManager;
    private readonly TreeState _treeState;
    private readonly Func<string, Func<bool>, Task> _follow;
    private readonly ILogger _logger;

    // The navigation being followed: one that has come since, or the follower disposed, wins over a follow still
    // loading its item
    private int _current;
    private bool _disposed;

    /// <summary>Starts following the navigations of the circuit <paramref name="navigationManager"/> belongs to.</summary>
    /// <param name="navigationManager">The circuit's navigation manager (the tree's <c>[Inject]</c>).</param>
    /// <param name="treeState">The circuit's tree state, which says when an editor kept a navigation.</param>
    /// <param name="follow">Given the address shown and whether it is still the latest one: an item it loads is shown
    /// only while it is (a navigation since, or the tree disposed, wins). It can pass the check on to
    /// <see cref="TreeLevelPages.RevealAsync{T}"/>.</param>
    /// <param name="logger">Where a follow that fails is logged.</param>
    public TreeAddressFollower(NavigationManager navigationManager, TreeState treeState,
        Func<string, Func<bool>, Task> follow, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(navigationManager);
        ArgumentNullException.ThrowIfNull(treeState);
        ArgumentNullException.ThrowIfNull(follow);
        ArgumentNullException.ThrowIfNull(logger);
        _navigationManager = navigationManager;
        _treeState = treeState;
        _follow = follow;
        _logger = logger;
        _navigationManager.LocationChanged += OnLocationChanged;
        _treeState.OnNavigationKept += OnNavigationKept;
    }

    /// <summary>The address now shown, as the follow function is given it (a click on the node of the page shown
    /// does nothing: <see cref="IsPage"/> of this and the node's address).</summary>
    public string ShownPath => PathOf(_navigationManager.Uri);

    /// <summary>Follows the address now shown: the tree calls it once it is first drawn, and again once nodes it
    /// matches the address against are in when they come after that (the recycle bins after their first load).</summary>
    public Task FollowShownAsync() => RunAsync(_navigationManager.Uri);

    // Both are raised in the circuit, on its dispatcher: a navigation and a guard keeping one
    private void OnLocationChanged(object? sender, LocationChangedEventArgs e) => _ = RunAsync(e.Location);

    private void OnNavigationKept() => _ = RunAsync(_navigationManager.Uri);

    private async Task RunAsync(string location)
    {
        if (_disposed)
        {
            return;
        }

        var number = ++_current;
        try
        {
            await _follow(PathOf(location), () => number == _current && !_disposed);
        }
        catch (OperationCanceledException ex)
        {
            // Canceled (the circuit going, a query's timeout): the tree keeps the node it had
            _logger.LogDebug(ex, "The tree's follow of the page shown was canceled");
        }
        catch (Exception ex)
        {
            // The tree keeps the node it had: the page is shown all the same
            _logger.LogWarning(ex, "The tree could not select the node of the page shown");
        }
    }

    private string PathOf(string location)
    {
        var relative = _navigationManager.ToBaseRelativePath(_navigationManager.ToAbsoluteUri(location).AbsoluteUri);
        var end = relative.IndexOfAny(['?', '#']);
        return "/" + Uri.UnescapeDataString(end < 0 ? relative : relative[..end]);
    }

    /// <summary>
    /// The item id in <paramref name="path"/> after one of <paramref name="prefixes"/> (<c>/admin/products</c> in
    /// <c>/admin/products/{id}</c> or <c>/admin/products/{id}/variants</c>), in any case, or null when the address is no
    /// such page (the prefix alone, another address, a segment that is not a GUID).
    /// </summary>
    /// <param name="path">The address shown, as the follow function is given it.</param>
    /// <param name="prefixes">The addresses of the tree's item pages without their id, relative to the site (with or
    /// without a slash at either end, escaped or not); the first that matches gives the id.</param>
    public static Guid? IdAfter(string path, params string[] prefixes)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(prefixes);
        foreach (var each in prefixes)
        {
            if (each is null)
            {
                throw new ArgumentException("A prefix is null.", nameof(prefixes));
            }

            var trimmed = Uri.UnescapeDataString(each).Trim('/');
            var prefix = trimmed.Length == 0 ? "" : "/" + trimmed;
            if (path.Length > prefix.Length + 1 && path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                path[prefix.Length] == '/')
            {
                var rest = path[(prefix.Length + 1)..];
                var slash = rest.IndexOf('/', StringComparison.Ordinal);
                if (Guid.TryParse(slash < 0 ? rest : rest[..slash], out var id))
                {
                    return id;
                }
            }
        }

        return null;
    }

    /// <summary>Whether <paramref name="path"/> is the page at <paramref name="url"/> (a node's address, relative to
    /// the site, as <c>TreeStub.Url</c> holds it): the same path in any case, with or without a slash at either end,
    /// the node's escaped or not and its query and fragment left out.</summary>
    /// <param name="path">The address shown, as the follow function is given it.</param>
    /// <param name="url">The node's address; null or empty is no page.</param>
    public static bool IsPage(string path, string? url)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (string.IsNullOrEmpty(url))
        {
            return false;
        }

        var end = url.IndexOfAny(['?', '#']);
        return string.Equals("/" + path.Trim('/'), "/" + Uri.UnescapeDataString(end < 0 ? url : url[..end]).Trim('/'),
            StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Stops following: no navigation is followed after it, and a follow still loading is told it is no
    /// longer the latest.</summary>
    public void Dispose()
    {
        _disposed = true;
        _navigationManager.LocationChanged -= OnLocationChanged;
        _treeState.OnNavigationKept -= OnNavigationKept;
    }
}
