using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Services;

namespace ZauberCMS.Core.Content.Services;

/// <summary>
/// The default <see cref="IBlockLabelService"/>: the element type's <see cref="ContentType.BlockLabel"/> with each
/// <c>{{alias}}</c> replaced by the text of the block's value for that property (through the discovered
/// <see cref="IBlockLabelValueFormatter"/> of the property's editor, else <see cref="BlockLabelText.FromValue"/>), and
/// <c>{{$index}}</c> / <c>{{$position}}</c> by the block's place from 0 / from 1 (any other <c>{{$…}}</c> is empty).
/// Aliases are matched ignoring case; an alias the block has no property for is empty; text outside the braces is
/// kept as written. Docs/BlockListEditor.md "Block labels".
/// </summary>
public partial class BlockLabelService(
    ExtensionManager extensionManager,
    IContentService contentService,
    ICacheService cacheService,
    ILogger<BlockLabelService> logger) : IBlockLabelService
{
    private Dictionary<string, IBlockLabelValueFormatter>? _formatters;

    /// <summary>
    /// Discovered formatters by editor alias, built once per scope. A site's or plugin's own wins over ZauberCMS's; of
    /// two of a site's or plugins' own for one editor the first is used and a warning logged; one whose constructor
    /// throws is logged and left out, so the others still work.
    /// </summary>
    protected IReadOnlyDictionary<string, IBlockLabelValueFormatter> Formatters
    {
        get
        {
            if (_formatters != null) return _formatters;

            var coreAssembly = typeof(BlockLabelService).Assembly;
            var formatters = new Dictionary<string, IBlockLabelValueFormatter>(StringComparer.OrdinalIgnoreCase);
            foreach (var type in extensionManager.GetImplementations<IBlockLabelValueFormatter>(true).Values
                         .Where(t => !t.IsAbstract)
                         .OrderBy(t => t.Assembly == coreAssembly ? 0 : 1))
            {
                IBlockLabelValueFormatter formatter;
                try
                {
                    formatter = (IBlockLabelValueFormatter)extensionManager.CreateInstance(type);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "The block label formatter {Formatter} could not be created; its editor's values show as text",
                        type.FullName);
                    continue;
                }

                if (formatter.EditorAlias.IsNullOrWhiteSpace()) continue;

                if (formatters.TryGetValue(formatter.EditorAlias, out var existing) &&
                    existing.GetType().Assembly != coreAssembly)
                {
                    logger.LogWarning("Two block label formatters for the editor {EditorAlias}: {Used} and {Ignored}",
                        formatter.EditorAlias, existing.GetType().FullName, type.FullName);
                    continue;
                }

                formatters[formatter.EditorAlias] = formatter;
            }

            _formatters = formatters;
            return _formatters;
        }
    }

    /// <inheritdoc />
    public virtual async Task<string?> GetBlockLabelAsync(GetBlockLabelParameters parameters,
        CancellationToken cancellationToken = default)
    {
        var template = parameters.ElementType.BlockLabel;
        if (template.IsNullOrWhiteSpace()) return null;

        var tokens = Token().Matches(template);
        Dictionary<string, PropertyType>? properties = null;
        var compositionsRead = false;
        var namesProperties = false;
        var anyValue = false;
        var label = new StringBuilder();
        var last = 0;
        foreach (Match token in tokens)
        {
            label.Append(template, last, token.Index - last);
            last = token.Index + token.Length;

            var name = token.Groups[1].Value;
            if (name.StartsWith('$'))
            {
                if (string.Equals(name, "$index", StringComparison.OrdinalIgnoreCase))
                {
                    label.Append(parameters.Index.ToString(System.Globalization.CultureInfo.CurrentCulture));
                }
                else if (string.Equals(name, "$position", StringComparison.OrdinalIgnoreCase))
                {
                    label.Append((parameters.Index + 1).ToString(System.Globalization.CultureInfo.CurrentCulture));
                }

                continue;
            }

            namesProperties = true;
            properties ??= OwnProperties(parameters.ElementType);
            if (!properties.ContainsKey(name) && ContentTypeCompositions.CompositionIdsOf(parameters.ElementType).Count > 0 &&
                !compositionsRead)
            {
                // Only for an alias the type itself does not have
                foreach (var property in await CompositionPropertiesAsync(parameters.ElementType, cancellationToken))
                {
                    properties.TryAdd(property.Alias!, property);
                }

                compositionsRead = true;
            }

            var text = await FormatValueAsync(parameters.Block, name, properties, cancellationToken);
            if (text.Length > 0)
            {
                anyValue = true;
                label.Append(text);
            }
        }

        label.Append(template, last, template.Length - last);

        // A template that names properties, none of which has a value yet (a new block), says nothing about the
        // block: its name says more than the template's words alone
        if (namesProperties && !anyValue) return null;

        var result = BlockLabelText.Normalise(label.ToString());
        return result.Length == 0 ? null : result;
    }

    /// <summary>The text of the block's value for the property <paramref name="alias"/>; empty for none.</summary>
    protected virtual async Task<string> FormatValueAsync(Models.Content block, string alias,
        IReadOnlyDictionary<string, PropertyType> properties, CancellationToken cancellationToken)
    {
        // By the property's id first: a value keeps the alias it was saved with when the property's alias changes
        var property = properties.GetValueOrDefault(alias);
        var value = (property == null ? null : block.PropertyData.FirstOrDefault(x => x.ContentTypePropertyId == property.Id))
                    ?? block.PropertyData.FirstOrDefault(x => string.Equals(x.Alias, alias, StringComparison.OrdinalIgnoreCase));
        if (value == null || value.Value.IsNullOrWhiteSpace()) return string.Empty;

        property ??= properties.Values.FirstOrDefault(p => p.Id == value.ContentTypePropertyId);
        if (property?.ComponentAlias != null && Formatters.TryGetValue(property.ComponentAlias, out var formatter))
        {
            try
            {
                var text = await formatter.FormatAsync(
                    new BlockLabelValueContext { Value = value.Value, Property = property, Block = block },
                    cancellationToken);
                // A formatter writes text; anything it leaves in is shown as text, never as markup
                return BlockLabelText.Normalise(text);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // A label must never stop the editor: the value is shown as the default would show it
                logger.LogWarning(ex, "The block label formatter {Formatter} failed for the property {Alias}",
                    formatter.GetType().FullName, alias);
            }
        }

        return BlockLabelText.FromValue(value.Value);
    }

    /// <summary>The element type's own properties, by alias.</summary>
    private static Dictionary<string, PropertyType> OwnProperties(ContentType elementType)
    {
        var properties = new Dictionary<string, PropertyType>(StringComparer.OrdinalIgnoreCase);
        foreach (var property in elementType.ContentProperties.Where(p => p.Alias != null))
        {
            properties.TryAdd(property.Alias!, property);
        }

        return properties;
    }

    /// <summary>
    /// The properties of the element type's compositions, read through the cache (under the <c>ContentType</c>
    /// prefix, which every save of a content type clears): a list asks for the label of every block again after each
    /// change, and the compositions are the same for all of them.
    /// </summary>
    private async Task<List<PropertyType>> CompositionPropertiesAsync(ContentType elementType,
        CancellationToken cancellationToken)
    {
        var ids = ContentTypeCompositions.CompositionIdsOf(elementType).Order().ToList();
        var key = $"{nameof(ContentType)}-BlockLabelCompositions-{string.Join(',', ids)}";
        var properties = await cacheService.GetSetCachedItemAsync(key, async () =>
        {
            var compositions = await contentService.QueryContentTypesAsync(new QueryContentTypesParameters
            {
                Ids = ids,
                OnlyCompositions = true,
                IncludeElementTypes = true,
                AmountPerPage = ids.Count
            }, cancellationToken);
            // Only compositions, by the one rule (ContentTypeCompositions, COMP-8)
            return ContentTypeCompositions.CompositionsOf(elementType, compositions.Items)
                .SelectMany(x => x.ContentProperties).Where(p => p.Alias != null).ToList();
        });
        return properties ?? [];
    }

    // {{alias}} or {{$name}}, spaces allowed inside the braces
    [GeneratedRegex(@"\{\{\s*(\$?[A-Za-z0-9_][A-Za-z0-9_.\-]*)\s*\}\}", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex Token();
}
