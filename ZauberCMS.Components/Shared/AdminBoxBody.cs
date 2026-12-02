namespace ZauberCMS.Components.Shared;

/// <summary>
/// The body of an <see cref="AdminBox"/> that is the one editor surface's card (UI-UX guide §6.14 "Group card"): no
/// padding on the card, its head (the headline, a line under it and the card's own actions) over a hairline, and its
/// body laid out as one of these.
/// </summary>
public enum AdminBoxBody
{
    /// <summary>Property rows (<c>EditorRow</c>) or a list: space-2 over and under, space-6 at the sides.</summary>
    Rows,

    /// <summary>Text or a list of terms: space-5 over and under, space-6 at the sides.</summary>
    Padded,

    /// <summary>No padding: a list or a grid that reaches the card's edges.</summary>
    Flush
}
