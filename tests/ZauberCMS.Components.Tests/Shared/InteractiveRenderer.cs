// BL0006: a test renderer reads the render tree's frames and dispatches events, as Blazor's own renderers do
#pragma warning disable BL0006
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.Logging;

namespace ZauberCMS.Components.Tests.Shared;

/// <summary>
/// Renders components as a circuit does, so a test can find an element's event handler and raise it (a click, a
/// typed letter) and see what the component does (ZA-316, ZA-317). The HTML renderer cannot raise events.
/// </summary>
internal sealed class InteractiveRenderer(IServiceProvider services, ILoggerFactory loggerFactory)
    : Renderer(services, loggerFactory)
{
    private readonly HashSet<int> _components = [];

    public override Dispatcher Dispatcher { get; } = Dispatcher.CreateDefault();

    /// <summary>Exceptions the components threw.</summary>
    public List<Exception> Errors { get; } = [];

    public Task<TComponent> RenderAsync<TComponent>(IDictionary<string, object?>? parameters = null)
        where TComponent : IComponent =>
        Dispatcher.InvokeAsync(async () =>
        {
            var component = (TComponent)InstantiateComponent(typeof(TComponent));
            var id = AssignRootComponentId(component);
            await RenderRootComponentAsync(id, ParameterView.FromDictionary(parameters ?? new Dictionary<string, object?>()));
            return component;
        });

    /// <summary>Every element now on the page with its attributes and event handlers, in render order.</summary>
    public IReadOnlyList<RenderedElement> Elements()
    {
        var elements = new List<RenderedElement>();
        foreach (var id in _components.Order())
        {
            var frames = GetCurrentRenderTreeFrames(id);
            for (var i = 0; i < frames.Count; i++)
            {
                var frame = frames.Array[i];
                if (frame.FrameType != RenderTreeFrameType.Element)
                {
                    continue;
                }

                var attributes = new Dictionary<string, string?>(StringComparer.Ordinal);
                var handlers = new Dictionary<string, ulong>(StringComparer.Ordinal);
                var text = new List<string>();
                var end = Math.Min(i + frame.ElementSubtreeLength, frames.Count);
                var j = i + 1;
                // The element's own attributes come straight after it
                for (; j < end && frames.Array[j].FrameType == RenderTreeFrameType.Attribute; j++)
                {
                    var attribute = frames.Array[j];
                    if (attribute.AttributeEventHandlerId != 0)
                    {
                        handlers[attribute.AttributeName] = attribute.AttributeEventHandlerId;
                    }
                    else
                    {
                        attributes[attribute.AttributeName] = attribute.AttributeValue?.ToString();
                    }
                }

                for (; j < end; j++)
                {
                    var child = frames.Array[j];
                    if (child.FrameType is RenderTreeFrameType.Text or RenderTreeFrameType.Markup)
                    {
                        text.Add(child.FrameType == RenderTreeFrameType.Text ? child.TextContent : child.MarkupContent);
                    }
                }

                elements.Add(new RenderedElement(frame.ElementName, attributes, handlers, string.Concat(text).Trim()));
            }
        }

        return elements;
    }

    /// <summary>The components of type <typeparamref name="T"/> now rendered, in render order.</summary>
    public IEnumerable<T> Components<T>() =>
        _components.Order().Select(id => GetComponentState(id).Component).OfType<T>().ToList();

    /// <summary>Raises <paramref name="eventName"/> (<c>onclick</c>, <c>oninput</c>) on <paramref name="element"/>.</summary>
    public Task RaiseAsync(RenderedElement element, string eventName, EventArgs args) =>
        Dispatcher.InvokeAsync(() => DispatchEventAsync(element.Handlers[eventName], new EventFieldInfo(), args));

    /// <summary>Disposes the components, as a circuit that ends does.</summary>
    public new ValueTask DisposeAsync() => base.DisposeAsync();

    protected override void HandleException(Exception exception) => Errors.Add(exception);

    protected override Task UpdateDisplayAsync(in RenderBatch renderBatch)
    {
        for (var i = 0; i < renderBatch.UpdatedComponents.Count; i++)
        {
            _components.Add(renderBatch.UpdatedComponents.Array[i].ComponentId);
        }

        for (var i = 0; i < renderBatch.DisposedComponentIDs.Count; i++)
        {
            _components.Remove(renderBatch.DisposedComponentIDs.Array[i]);
        }

        return Task.CompletedTask;
    }
}

/// <summary>An element as rendered: its name, attributes, event handlers and the text directly inside its subtree's own frames.</summary>
internal sealed record RenderedElement(string Name, IReadOnlyDictionary<string, string?> Attributes,
    IReadOnlyDictionary<string, ulong> Handlers, string Text)
{
    public string? this[string attribute] => Attributes.GetValueOrDefault(attribute);
}

/// <summary>
/// A navigation manager whose navigations go through the location-changing handlers (a <c>NavigationLock</c>), as
/// the browser's do; a navigation that one prevents does not happen.
/// </summary>
internal sealed class LockableNavigationManager : NavigationManager
{
    public LockableNavigationManager() => Initialize("https://localhost/", "https://localhost/admin/content");

    public bool LockOn { get; private set; }

    protected override void SetNavigationLockState(bool value) => LockOn = value;

    protected override void NavigateToCore(string uri, NavigationOptions options) => _ = NavigateAsync(uri);

    /// <summary>Navigates as a click on a link does; true when it happened.</summary>
    public async Task<bool> NavigateAsync(string uri)
    {
        var absolute = ToAbsoluteUri(uri).ToString();
        if (!await NotifyLocationChangingAsync(absolute, state: null, isNavigationIntercepted: true))
        {
            return false;
        }

        Uri = absolute;
        NotifyLocationChanged(isInterceptedLink: true);
        return true;
    }

    protected override void HandleLocationChangingHandlerException(Exception ex, LocationChangingContext context) =>
        throw new InvalidOperationException("A location-changing handler failed", ex);
}
