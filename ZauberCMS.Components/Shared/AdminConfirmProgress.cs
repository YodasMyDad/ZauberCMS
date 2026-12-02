namespace ZauberCMS.Components.Shared;

/// <summary>
/// How far what an <see cref="AdminConfirm"/> started has got (<see cref="AdminConfirmOptions.RunAsync"/>; guide §6.12,
/// mock-up <c>workspace/c19-b</c>): shown as its text, a bar and the percentage.
/// </summary>
/// <param name="Current">How many of <paramref name="Total"/> it is on ("page 10 of 19").</param>
/// <param name="Total">How many there are in all.</param>
/// <param name="Text">What it is doing, said by screen readers as it changes: "Publishing page 10 of 19…".</param>
/// <param name="ValueText">The bar's value in words, "10 of 19 pages"; the percentage when not set.</param>
public sealed record AdminConfirmProgress(int Current, int Total, string Text, string? ValueText = null);
