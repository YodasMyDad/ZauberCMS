namespace ZauberCMS.Components.Admin.ContentSection;

/// <summary>
/// The pages a tree's or the Actions menu's item (<c>ITreeContextMenu</c>) is running on in this circuit now, so the
/// page's open editor knows a change of one raised meanwhile (Publish, Unpublish) is the user's own: it shows the page
/// as stored then and says nothing, as after its own save, instead of "changed elsewhere" (ZA-725). One per circuit.
/// </summary>
internal sealed class ContentActionsInProgress
{
    private readonly Dictionary<Guid, int> _running = [];

    /// <summary>An item starts running on <paramref name="contentId"/>; disposing the result says it has finished.</summary>
    public IDisposable Start(Guid contentId)
    {
        _running[contentId] = _running.GetValueOrDefault(contentId) + 1;
        return new Running(this, contentId);
    }

    /// <summary>Whether an item is running on <paramref name="contentId"/> in this circuit.</summary>
    public bool IsRunningOn(Guid contentId) => _running.ContainsKey(contentId);

    private void End(Guid contentId)
    {
        if (_running.TryGetValue(contentId, out var count) && count > 1)
        {
            _running[contentId] = count - 1;
        }
        else
        {
            _running.Remove(contentId);
        }
    }

    private sealed class Running(ContentActionsInProgress owner, Guid contentId) : IDisposable
    {
        private bool _ended;

        public void Dispose()
        {
            if (!_ended)
            {
                _ended = true;
                owner.End(contentId);
            }
        }
    }
}
