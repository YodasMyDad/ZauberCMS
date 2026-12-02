using System;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Core.Content.Parameters;

public class CopyContentParameters
{
    public Guid ContentToCopy { get; set; }
    public bool IncludeDescendants { get; set; }

    /// <summary>The page the copy goes under; null for beside the page copied (its own parent).</summary>
    public Guid? CopyTo { get; set; }

    /// <summary>True to put the copy at the top level, whatever <see cref="CopyTo"/> says (R3.16).</summary>
    public bool CopyToTopLevel { get; set; }
}