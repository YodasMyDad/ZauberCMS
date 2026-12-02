using System.Text.RegularExpressions;
using Microsoft.Extensions.Localization;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Validation.Models;

namespace ZauberCMS.Core.Shared.Validation;

/// <summary>
/// A property's validation as Umbraco's property "Validation" setting has it (Roadmap D270, ZP-070): a value that is
/// required, with a message of its own, and a regular expression the value must match, with a message of its own
/// (<see cref="PropertyType.RequiredMessage"/>, <see cref="PropertyType.ValidationPattern"/>,
/// <see cref="PropertyType.ValidationPatternMessage"/>). The page's and the user's validators check them on every save,
/// the admin's property host as a value changes, and the content type's and role's validators refuse a pattern .NET
/// cannot read. A site's own validator can use the same checks.
/// </summary>
public static class PropertyPatterns
{
    /// <summary>
    /// How long one value may take to match (a pattern that backtracks without end cannot hold up a save), as .NET's
    /// <c>RegularExpressionAttribute</c> allows by default.
    /// </summary>
    public static readonly TimeSpan MatchTimeout = TimeSpan.FromSeconds(2);

    /// <summary>The options a pattern is read with: the same in every admin language.</summary>
    public const RegexOptions Options = RegexOptions.CultureInvariant;

    /// <summary>
    /// An email address: Umbraco's "Validate as an email address", matching the whole value. It checks the form only,
    /// as Umbraco's does: <c>name@example.com</c>.
    /// </summary>
    public const string EmailAddress = @"^[a-zA-Z0-9_.+-]+@[a-zA-Z0-9-]+\.[a-zA-Z0-9.-]+$";

    /// <summary>A whole number of digits (no sign or decimals): Umbraco's "Validate as a number".</summary>
    public const string Number = "^[0-9]*$";

    /// <summary>
    /// An address starting <c>http://</c> or <c>https://</c> with a host name that has a top-level domain, a port if
    /// given, and any path: Umbraco's "Validate as a URL", matching the whole value. International host names
    /// (<c>bücher.example</c>) are letters too.
    /// </summary>
    public const string Url = @"^https?://[\p{L}\p{N}.-]+\.\p{L}{2,}(:[0-9]{1,5})?([/?#]\S*)?$";

    /// <summary>
    /// True when <paramref name="pattern"/> is a regular expression .NET can read, or is empty (no pattern). When it is
    /// not, <paramref name="errorPosition"/> is where in it the reading failed, counted from 1 (0 when not known).
    /// </summary>
    public static bool IsValidPattern(string? pattern, out int errorPosition)
    {
        errorPosition = 0;
        if (string.IsNullOrEmpty(pattern))
        {
            return true;
        }

        try
        {
            _ = new Regex(pattern, Options, MatchTimeout);
            return true;
        }
        catch (RegexParseException ex)
        {
            // Not a failure of ours: the pattern as typed, reported back to whoever typed it
            errorPosition = Math.Max(1, ex.Offset);
            return false;
        }
        catch (ArgumentException)
        {
            // An option or timeout .NET refuses: the pattern cannot be used either
            return false;
        }
    }

    /// <summary>
    /// Whether <paramref name="value"/> matches <paramref name="pattern"/>, as <c>Regex.IsMatch</c> matches it (anywhere
    /// in the value unless the pattern starts with <c>^</c> and ends with <c>$</c>). An empty pattern or an empty value
    /// is not checked (<see cref="PatternMatch.NotChecked"/>): Umbraco checks a pattern only on a value, and an empty
    /// one is the "required" check's.
    /// </summary>
    public static PatternMatch Match(string? pattern, string? value) => Match(pattern, value, MatchTimeout);

    /// <summary>As <see cref="Match(string?, string?)"/>, with another timeout (the tests' short one).</summary>
    internal static PatternMatch Match(string? pattern, string? value, TimeSpan timeout)
    {
        if (string.IsNullOrEmpty(pattern) || string.IsNullOrWhiteSpace(value))
        {
            return PatternMatch.NotChecked;
        }

        try
        {
            return Regex.IsMatch(value, pattern, Options, timeout) ? PatternMatch.Matches : PatternMatch.DoesNotMatch;
        }
        catch (RegexMatchTimeoutException)
        {
            // Reported to the caller, which refuses the value and says why: the value is not let through unchecked
            return PatternMatch.TimedOut;
        }
        catch (ArgumentException)
        {
            // A stored pattern the type editor would refuse (an import, an older save): reported as such
            return PatternMatch.InvalidPattern;
        }
    }

    /// <summary>
    /// The message to show when <paramref name="property"/>'s pattern refuses <paramref name="value"/>, or null when
    /// it may be saved: the property's own <see cref="PropertyType.ValidationPatternMessage"/> as written, else
    /// ZauberCMS's in the current language. A pattern that cannot be read or that takes too long refuses the value
    /// too, saying so: the check is never skipped.
    /// </summary>
    /// <param name="text">ZauberCMS's text (<c>IStringLocalizer&lt;ZauberText&gt;</c>, a component's <c>L</c>).</param>
    public static string? PatternError(PropertyType property, string? value, IStringLocalizer text)
    {
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(text);
        var name = NameOf(property);
        return Match(property.ValidationPattern, value) switch
        {
            PatternMatch.DoesNotMatch => property.ValidationPatternMessage.IsNullOrWhiteSpace()
                ? text["shared_propertyPatternMismatch", name]
                : property.ValidationPatternMessage!.Trim(),
            PatternMatch.TimedOut => text["shared_propertyPatternTimedOut", name],
            PatternMatch.InvalidPattern => text["shared_propertyPatternBroken", name],
            _ => null
        };
    }

    /// <summary>
    /// The editor alias of the switch (true/false) editor, whose required value must be on (<see cref="IsMissing"/>).
    /// </summary>
    public const string SwitchEditorAlias = "ZauberCMS.TrueFalse";

    /// <summary>
    /// True when <paramref name="value"/> does not give a required <paramref name="property"/> a value: it is empty, an
    /// empty JSON list or object (<c>[]</c>, <c>{}</c>, white space ignored), or, for the switch
    /// (<see cref="SwitchEditorAlias"/>), off. An editor that stores a list or a map writes <c>[]</c> or <c>{}</c> once
    /// its last entry goes (List, Dictionary, the component picker), which passed as a value (ZA-868); Umbraco's
    /// mandatory check counts an empty JSON value as empty (<c>RequiredValidator.ValidateRequired</c>,
    /// <c>DetectIsEmptyJson</c>). A required switch must be on, as Umbraco's mandatory toggle
    /// (<c>TrueFalseValueRequiredValidator</c>; ZA-851): once turned off its value "False" was not empty, so it passed.
    /// </summary>
    public static bool IsMissing(PropertyType property, string? value)
    {
        ArgumentNullException.ThrowIfNull(property);
        if (value.IsNullOrWhiteSpace() || IsEmptyJson(value))
        {
            return true;
        }

        return string.Equals(property.ComponentAlias, SwitchEditorAlias, StringComparison.OrdinalIgnoreCase) &&
               bool.TryParse(value.Trim(), out var on) && !on;
    }

    // An empty JSON list or object, white space ignored ("[ ]", "{\n}"), as Umbraco's DetectIsEmptyJson reads it
    private static bool IsEmptyJson(string value)
    {
        var text = value.AsSpan().Trim();
        if (text.Length < 2 || !((text[0] == '[' && text[^1] == ']') || (text[0] == '{' && text[^1] == '}')))
        {
            return false;
        }

        return text[1..^1].IsWhiteSpace();
    }

    /// <summary>
    /// The message for <paramref name="property"/> when it is required and empty: its own
    /// <see cref="PropertyType.RequiredMessage"/> as written, else <paramref name="defaultMessage"/>.
    /// </summary>
    public static string RequiredError(PropertyType property, string defaultMessage)
    {
        ArgumentNullException.ThrowIfNull(property);
        return property.RequiredMessage.IsNullOrWhiteSpace() ? defaultMessage : property.RequiredMessage!.Trim();
    }

    /// <summary>
    /// Adds a message under each of <paramref name="properties"/> whose pattern .NET cannot read
    /// (<see cref="ValidationFields.PropertyValidation"/>): a content type or role with one is not saved (Roadmap D270).
    /// </summary>
    public static void AddInvalidPatternErrors(ValidateResult result, IEnumerable<PropertyType> properties, IStringLocalizer text)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(properties);
        ArgumentNullException.ThrowIfNull(text);
        foreach (var property in properties)
        {
            if (!IsValidPattern(property.ValidationPattern, out var position))
            {
                result.AddFieldError(ValidationFields.PropertyValidation(property.Id),
                    text["shared_propertyPatternInvalid", NameOf(property), position]);
            }
        }
    }

    private static string NameOf(PropertyType property) =>
        (property.Name.IsNullOrWhiteSpace() ? property.Alias : property.Name)?.Trim() ?? string.Empty;
}
