namespace ZauberCMS.Components.Shared;

/// <summary>
/// A field of a form whose <see cref="FormErrorSummary"/> lists each problem as a link to its field (UI redesign R3.8;
/// mock-up <c>03-workspace-content-validation</c>): its validation key and the label the summary shows for it.
/// </summary>
/// <param name="Field">The field's key in the form's <see cref="FormValidation"/> (<c>nameof(Content.Name)</c>, a
/// <c>ValidationFields</c> key), as its <see cref="FieldMessage"/> has it.</param>
/// <param name="Label">What the summary calls it: the field's label, with where it is when that is not in view
/// ("SEO › Meta description").</param>
public sealed record FormErrorSummaryField(string Field, string Label);
