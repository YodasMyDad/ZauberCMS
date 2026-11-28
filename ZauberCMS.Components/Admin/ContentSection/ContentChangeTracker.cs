using ZauberCMS.Core.Content.Models;

namespace ZauberCMS.Components.Admin.ContentSection;

/// <summary>
/// Whether a content editor's working copy differs from what it last loaded or saved (ZA-317): the values the editor
/// changes (the name, the System tab's fields, a block's Published switch and every property's value). A value set
/// back to what it was is no change; no value and an empty one are the same. Block edits waiting in the editor's
/// scope are the editor's to add (<see cref="ZauberCMS.Components.Editors.Models.ContentEditScope.Drafts"/>).
/// </summary>
internal sealed class ContentChangeTracker
{
    private Snapshot? _saved;

    /// <summary>What <paramref name="content"/> holds now is the saved state: no changes from here.</summary>
    public void Remember(Content content) => _saved = Snapshot.Of(content);

    /// <summary>Nothing remembered: no changes (an editor still loading, or choosing a content type).</summary>
    public void Forget() => _saved = null;

    /// <summary>True when <paramref name="content"/> differs from what was remembered.</summary>
    public bool HasChanges(Content? content) => _saved != null && content != null && !_saved.Matches(content);

    /// <summary>
    /// The item was changed elsewhere while <paramref name="edited"/> held unsaved changes (ZA-372): what is stored now
    /// (<paramref name="stored"/>, a fresh working copy) is remembered as the saved state, and it takes every value
    /// <paramref name="edited"/> changed, so the edits are kept on top of it and a save keeps what was done elsewhere
    /// to the rest (a move, another person's other fields). Returns true when what is stored differs from what was
    /// remembered before; false when nothing was (a copy of the page, a sort that did not move it).
    /// </summary>
    public bool Rebase(Content edited, Content stored)
    {
        var before = _saved;
        _saved = Snapshot.Of(stored);
        if (before == null)
        {
            return false;
        }

        var changedElsewhere = !before.Matches(stored) || edited.DateUpdated != stored.DateUpdated;
        var now = Snapshot.Of(edited);
        if (now.Name != before.Name) stored.Name = edited.Name;
        if (now.ViewComponent != before.ViewComponent) stored.ViewComponent = edited.ViewComponent;
        if (now.Url != before.Url) stored.Url = edited.Url;
        if (now.HideFromNavigation != before.HideFromNavigation) stored.HideFromNavigation = edited.HideFromNavigation;
        if (now.InternalRedirectId != before.InternalRedirectId) stored.InternalRedirectId = edited.InternalRedirectId;
        if (now.DateCreated != before.DateCreated) stored.DateCreated = edited.DateCreated;
        if (now.Published != before.Published) stored.Published = edited.Published;

        foreach (var (id, value) in now.Values)
        {
            var was = before.Values.GetValueOrDefault(id) ?? string.Empty;
            var target = stored.PropertyData.FirstOrDefault(p => p.ContentTypePropertyId == id);
            if (!string.Equals(was, value, StringComparison.Ordinal) && target != null)
            {
                target.Value = value;
                target.DateUpdated = DateTime.UtcNow;
            }
        }

        stored.InvalidateContentValuesCache();
        return changedElsewhere;
    }

    private sealed record Snapshot(
        string Name,
        Guid ContentTypeId,
        string ViewComponent,
        string Url,
        bool HideFromNavigation,
        Guid? InternalRedirectId,
        DateTime DateCreated,
        bool Published,
        Dictionary<Guid, string> Values)
    {
        public static Snapshot Of(Content content) => new(
            content.Name ?? string.Empty,
            content.ContentTypeId,
            content.ViewComponent,
            content.Url ?? string.Empty,
            content.HideFromNavigation,
            content.InternalRedirectId,
            content.DateCreated,
            content.Published,
            ValuesOf(content));

        public bool Matches(Content content)
        {
            var now = Of(content);
            return Name == now.Name && ContentTypeId == now.ContentTypeId && ViewComponent == now.ViewComponent &&
                   Url == now.Url && HideFromNavigation == now.HideFromNavigation &&
                   InternalRedirectId == now.InternalRedirectId && DateCreated == now.DateCreated &&
                   Published == now.Published && SameValues(Values, now.Values);
        }

        private static Dictionary<Guid, string> ValuesOf(Content content)
        {
            var values = new Dictionary<Guid, string>();
            foreach (var value in content.PropertyData)
            {
                values[value.ContentTypePropertyId] = value.Value ?? string.Empty;
            }

            return values;
        }

        private static bool SameValues(Dictionary<Guid, string> saved, Dictionary<Guid, string> now)
        {
            // A property the editor added with no value (one the content type gained) is no change
            foreach (var (id, value) in now)
            {
                if (!saved.TryGetValue(id, out var before) ? value.Length != 0 : !string.Equals(before, value, StringComparison.Ordinal))
                {
                    return false;
                }
            }

            foreach (var (id, value) in saved)
            {
                if (!now.ContainsKey(id) && value.Length != 0)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
