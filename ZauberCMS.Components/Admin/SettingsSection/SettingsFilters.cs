namespace ZauberCMS.Components.Admin.SettingsSection;

/// <summary>
/// The text filter of a Settings list (R7.3, R7.4; guide §6.5: one toolbar filter, server-side), as the grid filter
/// strings the data services take (<c>DataGridParameters.Filter</c>, <c>DataGridLanguageDictionaryParameters.Filter</c>):
/// Dynamic LINQ, checked by the services' guard. What was typed is a string literal in it, its quotes and backslashes
/// escaped, so it is only ever text to look for.
/// </summary>
internal static class SettingsFilters
{
    /// <summary>
    /// The filter for the rows whose <paramref name="property"/> (a string) holds <paramref name="text"/>, whatever its
    /// case (case-insensitive on every database: both sides lower-cased, as Radzen's grid filters); null when the text
    /// is empty.
    /// </summary>
    public static string? Contains(string property, string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        return $"x => (x.{property} ?? \"\").ToLower().Contains({Literal(text.Trim())}.ToLower())";
    }

    // A Dynamic LINQ string literal: in double quotes, a backslash and a double quote escaped with a backslash
    private static string Literal(string text) =>
        "\"" + text.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";
}
