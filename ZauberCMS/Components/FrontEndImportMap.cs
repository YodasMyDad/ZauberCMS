using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Components;

namespace ZauberCMS.Components;

/// <summary>
/// Builds a cached front-end <see cref="ImportMapDefinition"/> by stripping ZauberCMS's back-office-only packages
/// from the application's static web assets import map. Consumer site scripts, collocated <c>.razor.js</c> modules,
/// third-party front-end Razor class libraries, and <c>_framework/</c> entries are kept intact.
/// </summary>
internal static class FrontEndImportMap
{
    private static readonly string[] AdminAssetPrefixes =
    [
        "_content/BlazorMonaco/",
        "_content/Radzen.Blazor/",
        "_content/TinyMCE.Blazor/",
        "_content/ZauberCMS.Components/",
        "_content/ZauberCMS.RTE/",
    ];

    private static readonly ConditionalWeakTable<ImportMapDefinition, ImportMapDefinition> Cache = new();

    /// <summary>
    /// Returns a cached copy of <paramref name="source"/> with ZauberCMS admin-only package assets removed, or
    /// <c>null</c> when <paramref name="source"/> is <c>null</c>.
    /// </summary>
    public static ImportMapDefinition? Filter(ImportMapDefinition? source) =>
        source is null ? null : Cache.GetValue(source, BuildFiltered);

    /// <summary>
    /// True when <paramref name="definition"/> has at least one import, scope, or integrity entry to render.
    /// </summary>
    public static bool HasEntries(ImportMapDefinition? definition) =>
        definition is not null &&
        (definition.Imports?.Count > 0 || definition.Scopes?.Count > 0 || definition.Integrity?.Count > 0);

    internal static bool IsAdminAsset(string path)
    {
        var span = path.AsSpan();
        if (span.StartsWith("./", StringComparison.Ordinal))
        {
            span = span[2..];
        }
        else if (span.StartsWith("/", StringComparison.Ordinal))
        {
            span = span[1..];
        }

        if (IsFrontEndZauberComponentAsset(span))
        {
            return false;
        }

        foreach (var prefix in AdminAssetPrefixes)
        {
            if (span.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    // Public front-end JS shipped by ZauberCMS.Components: the <PageScript> Blazor JS initializer.
    // Keeps both the logical path and the fingerprinted asset path in the front-end import map while
    // omitting every back-office script/module in ZauberCMS.Components.
    private static bool IsFrontEndZauberComponentAsset(ReadOnlySpan<char> span)
    {
        const string folder = "_content/ZauberCMS.Components/";
        const string filePrefix = "_content/ZauberCMS.Components/ZauberCMS.Components.";
        const string fileSuffix = ".lib.module.js";

        return span.StartsWith(filePrefix, StringComparison.OrdinalIgnoreCase) &&
               span.EndsWith(fileSuffix, StringComparison.OrdinalIgnoreCase) &&
               span[folder.Length..].IndexOf('/') < 0;
    }

    private static ImportMapDefinition BuildFiltered(ImportMapDefinition source)
    {
        var changed = false;

        IReadOnlyDictionary<string, string>? imports = null;
        if (source.Imports is { Count: > 0 })
        {
            var filtered = new Dictionary<string, string>(source.Imports.Count, StringComparer.Ordinal);
            foreach (var (key, value) in source.Imports)
            {
                if (IsAdminAsset(key) || IsAdminAsset(value))
                {
                    changed = true;
                    continue;
                }

                filtered[key] = value;
            }

            if (filtered.Count > 0)
            {
                imports = filtered;
            }
        }

        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? scopes = null;
        if (source.Scopes is { Count: > 0 })
        {
            var filteredScopes = new Dictionary<string, IReadOnlyDictionary<string, string>>(source.Scopes.Count, StringComparer.Ordinal);
            foreach (var (scopeKey, scopeMap) in source.Scopes)
            {
                if (IsAdminAsset(scopeKey))
                {
                    changed = true;
                    continue;
                }

                var filteredScopeMap = new Dictionary<string, string>(scopeMap.Count, StringComparer.Ordinal);
                foreach (var (key, value) in scopeMap)
                {
                    if (IsAdminAsset(key) || IsAdminAsset(value))
                    {
                        changed = true;
                        continue;
                    }

                    filteredScopeMap[key] = value;
                }

                if (filteredScopeMap.Count > 0 || scopeMap.Count == 0)
                {
                    filteredScopes[scopeKey] = filteredScopeMap;
                }
            }

            if (filteredScopes.Count > 0)
            {
                scopes = filteredScopes;
            }
        }

        IReadOnlyDictionary<string, string>? integrity = null;
        if (source.Integrity is { Count: > 0 })
        {
            var filtered = new Dictionary<string, string>(source.Integrity.Count, StringComparer.Ordinal);
            foreach (var (key, value) in source.Integrity)
            {
                if (IsAdminAsset(key))
                {
                    changed = true;
                    continue;
                }

                filtered[key] = value;
            }

            if (filtered.Count > 0)
            {
                integrity = filtered;
            }
        }

        return changed ? new ImportMapDefinition(imports, scopes, integrity) : source;
    }
}
