using ZauberCMS.Core.Content.Models;

namespace ZauberCMS.Core.Content.Parameters;

/// <summary>What <see cref="Interfaces.IBlockLabelService.GetBlockLabelAsync"/> writes a label for.</summary>
public class GetBlockLabelParameters
{
    /// <summary>The block, with its values (<c>PropertyData</c>).</summary>
    public required Models.Content Block { get; set; }

    /// <summary>The block's element type, whose <see cref="ContentType.BlockLabel"/> is the template.</summary>
    public required ContentType ElementType { get; set; }

    /// <summary>The block's place in its list, from 0 (<c>{{$index}}</c>; <c>{{$position}}</c> is this plus 1).</summary>
    public int Index { get; set; }
}
