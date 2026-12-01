namespace ZauberCMS.Components.Admin.ContentSection;

/// <summary>
/// The page open in the content editor while it holds changes not saved (Roadmap R2.8; guide §7.2 state 8): the
/// editor of a page (not a block's side panel) says so after each render, from its <see cref="ContentChangeTracker"/>,
/// and the content tree draws the amber dot on that page's node. One per circuit, so one page at a time.
/// </summary>
internal sealed class UnsavedContentState
{
    /// <summary>The page with unsaved changes; null when there is none.</summary>
    public Guid? ContentId { get; private set; }

    /// <summary>Raised when the page with unsaved changes changes, or there stops being one.</summary>
    public event Action? Changed;

    /// <summary>Whether <paramref name="contentId"/> is the page with unsaved changes.</summary>
    public bool HasUnsavedChanges(Guid contentId) => ContentId == contentId;

    /// <summary>The editor of <paramref name="contentId"/> holds changes (<paramref name="hasChanges"/>) or not.</summary>
    public void Set(Guid contentId, bool hasChanges)
    {
        var next = hasChanges ? contentId : ContentId == contentId ? null : ContentId;
        if (next == ContentId)
        {
            return;
        }

        ContentId = next;
        Changed?.Invoke();
    }

    /// <summary>The editor of <paramref name="contentId"/> is gone: its changes went with it.</summary>
    public void Clear(Guid contentId) => Set(contentId, hasChanges: false);
}
