using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Json;
using ZauberCMS.Core.Content.Interfaces;

namespace ZauberCMS.Components.Admin.StructureSection.Dialogs;

/// <summary>
/// Whether a property editor's settings component holds settings other than the ones it was given (ZP-040, Roadmap
/// D260): its <see cref="IContentPropertySettings{T}.Settings"/>, as JSON (as <c>SavePropertySettings</c> writes them),
/// against the property's stored settings and against what the component held once it had loaded (one that fills
/// defaults in as it loads, such as an empty first row, has changed nothing). Read through the interface, so a
/// plugin's settings component is asked the same way; a component that is not one has nothing to compare.
/// </summary>
internal static class PropertySettingsChanges
{
    private static readonly ConcurrentDictionary<Type, (Type Settings, PropertyInfo Property)?> Contracts = new();

    /// <summary>The settings <paramref name="component"/> holds now, as JSON; null when it is no settings component.</summary>
    public static string? Snapshot(object? component)
    {
        if (component == null || Contract(component.GetType()) is not { } contract)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Serialize(contract.Property.GetValue(component), contract.Settings);
        }
        catch (Exception ex) when (ex is NotSupportedException or TargetInvocationException or MemberAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// True when the settings held differ from the stored ones (<paramref name="given"/>) and from
    /// <paramref name="loaded"/>, the <see cref="Snapshot"/> taken once the component had loaded (null: not taken).
    /// </summary>
    public static bool Differ(object? component, string? given, string? loaded = null)
    {
        if (component == null || Contract(component.GetType()) is not { } contract || Snapshot(component) is not { } held)
        {
            return false;
        }

        try
        {
            var stored = string.IsNullOrWhiteSpace(given)
                ? Activator.CreateInstance(contract.Settings)
                : JsonSerializer.Deserialize(given, contract.Settings);
            return !string.Equals(held, JsonSerializer.Serialize(stored, contract.Settings), StringComparison.Ordinal) &&
                   !string.Equals(held, loaded, StringComparison.Ordinal);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or MissingMethodException or
                                       TargetInvocationException or MemberAccessException)
        {
            // Settings that cannot be read or made again: nothing the question could compare
            return false;
        }
    }

    private static (Type Settings, PropertyInfo Property)? Contract(Type componentType) =>
        Contracts.GetOrAdd(componentType, static type =>
        {
            var contract = type.GetInterfaces().FirstOrDefault(x =>
                x.IsGenericType && x.GetGenericTypeDefinition() == typeof(IContentPropertySettings<>));
            var property = contract?.GetProperty(nameof(IContentPropertySettings<object>.Settings));
            return contract == null || property == null ? null : (contract.GetGenericArguments()[0], property);
        });
}
