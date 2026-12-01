using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Blazored.Modal;

/// <summary>
/// ZauberCMS (UI redesign R3.1): a modal's content, drawn once. The modal's frame draws again when the panels change
/// (a side panel's level, breadcrumb and Back follow the stack), and the content must not be handed its parameters
/// again then: a panel that sets itself up in <c>OnParametersSet</c> would lose what was typed in it when a panel
/// opened over it. The content's own components still draw themselves as they change.
/// </summary>
internal sealed class ShieldedContent : ComponentBase
{
    [Parameter] public RenderFragment? ChildContent { get; set; }

    protected override bool ShouldRender() => false;

    protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, ChildContent);
}
