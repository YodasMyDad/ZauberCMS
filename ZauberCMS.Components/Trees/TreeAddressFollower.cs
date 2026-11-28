using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.Logging;
using ZauberCMS.Core.Shared;

namespace ZauberCMS.Components.Trees;

/// <summary>
/// A section tree follows the page shown (ZA-369, Roadmap D262): on every navigation, however it came (a click in the
/// tree, Back, a link in the admin, the address bar) and after a navigation an editor kept ("Discard changes?", Stay),
/// the tree is given the address shown and selects that page's node, opening the levels above it. Umbraco's tree syncs
/// to the open document the same way. The address is relative to the site (the path base taken off), with its query
/// and fragment taken off, and starts with a slash.
/// </summary>
internal sealed class TreeAddressFollower : IDisposable
{
    private readonly NavigationManager _navigationManager;
    private readonly TreeState _treeState;
    private readonly Func<string, Func<bool>, Task> _follow;
    private readonly ILogger _logger;

    // The navigation being followed: one that has come since wins over a follow still loading its item
    private int _current;

    /// <param name="follow">Given the address shown and whether it is still the latest one: an item loaded for it is
    /// shown only while it is (a navigation since wins).</param>
    public TreeAddressFollower(NavigationManager navigationManager, TreeState treeState,
        Func<string, Func<bool>, Task> follow, ILogger logger)
    {
        _navigationManager = navigationManager;
        _treeState = treeState;
        _follow = follow;
        _logger = logger;
        _navigationManager.LocationChanged += OnLocationChanged;
        _treeState.OnNavigationKept += OnNavigationKept;
    }

    /// <summary>The address now shown, as the tree is given it.</summary>
    public string Shown => PathOf(_navigationManager.Uri);

    /// <summary>Follows the address now shown (the tree's first render).</summary>
    public Task FollowShownAsync() => RunAsync(_navigationManager.Uri);

    // Both are raised in the circuit, on its dispatcher: a navigation and a guard keeping one
    private void OnLocationChanged(object? sender, LocationChangedEventArgs e) => _ = RunAsync(e.Location);

    private void OnNavigationKept() => _ = RunAsync(_navigationManager.Uri);

    private async Task RunAsync(string location)
    {
        var number = ++_current;
        try
        {
            await _follow(PathOf(location), () => number == _current);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The tree keeps the node it had: the page is shown all the same
            _logger.LogWarning(ex, "The tree could not select the node of the page shown");
        }
    }

    private string PathOf(string location)
    {
        var relative = _navigationManager.ToBaseRelativePath(_navigationManager.ToAbsoluteUri(location).AbsoluteUri);
        var end = relative.IndexOfAny(['?', '#']);
        return "/" + (end < 0 ? relative : relative[..end]);
    }

    /// <summary>
    /// The item id in <paramref name="path"/> after one of <paramref name="prefixes"/> (<c>/admin/content/updatecontent/{id}</c>),
    /// or null when the address is no such page.
    /// </summary>
    public static Guid? IdAfter(string path, params string[] prefixes)
    {
        foreach (var prefix in prefixes)
        {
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

    /// <summary>Whether <paramref name="path"/> is the page <paramref name="url"/> (a node's address), in any case.</summary>
    public static bool IsPage(string path, string? url) =>
        !string.IsNullOrEmpty(url) && string.Equals(path.TrimEnd('/'), ("/" + url.TrimStart('/')).TrimEnd('/'),
            StringComparison.OrdinalIgnoreCase);

    public void Dispose()
    {
        _navigationManager.LocationChanged -= OnLocationChanged;
        _treeState.OnNavigationKept -= OnNavigationKept;
    }
}
