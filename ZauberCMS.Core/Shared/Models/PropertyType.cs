using ZauberCMS.Core.Extensions;

namespace ZauberCMS.Core.Shared.Models;

public class PropertyType
{
    public Guid Id { get; set; } = Guid.NewGuid().NewSequentialGuid();
    public string? Name { get; set; }
    public string? Alias { get; set; }
    public string? Description { get; set; }
    public string? Component { get; set; }
    public string? ComponentAlias { get; set; }
    public string? Settings { get; set; }
    public bool IsRequired { get; set; }
    public bool FullWidth { get; set; }
    public int SortOrder { get; set; }
    public Guid? TabId { get; set; }
    public string? TabAlias { get; set; }
    public bool ShowAlias { get; set; } = true;
    public bool IsFromComposition { get; set; }

    /// <summary>
    /// The message shown when <see cref="IsRequired"/> and the value is empty, as written (plain text, any language);
    /// empty for ZauberCMS's own ("{name} is required"). Umbraco's "Custom message" for "Mandatory" (Roadmap D270).
    /// </summary>
    public string? RequiredMessage { get; set; }

    /// <summary>
    /// A .NET regular expression a value must match to be saved; empty for none. It is matched as
    /// <c>Regex.IsMatch</c> does, anywhere in the value unless it starts with <c>^</c> and ends with <c>$</c>, with a
    /// timeout, and an empty value is not checked (that is <see cref="IsRequired"/>'s). Umbraco's property "Regular
    /// expression" validation (Roadmap D270, <c>PropertyPatterns</c>).
    /// </summary>
    public string? ValidationPattern { get; set; }

    /// <summary>
    /// The message shown when the value does not match <see cref="ValidationPattern"/>, as written (plain text); empty
    /// for ZauberCMS's own ("{name} is not in the expected format"). Umbraco's "Custom message" for the regular
    /// expression (Roadmap D270).
    /// </summary>
    public string? ValidationPatternMessage { get; set; }
}
