namespace ZauberCMS.Core.Shared.Validation;

/// <summary>What checking a value against a property's pattern found (<see cref="PropertyPatterns.Match"/>, Roadmap D270).</summary>
public enum PatternMatch
{
    /// <summary>No pattern, or no value to check.</summary>
    NotChecked,

    /// <summary>The value matches the pattern.</summary>
    Matches,

    /// <summary>The value does not match the pattern.</summary>
    DoesNotMatch,

    /// <summary>The pattern is not a regular expression .NET can read, so the value could not be checked.</summary>
    InvalidPattern,

    /// <summary>Matching took longer than <see cref="PropertyPatterns.MatchTimeout"/>, so the value could not be checked.</summary>
    TimedOut
}
