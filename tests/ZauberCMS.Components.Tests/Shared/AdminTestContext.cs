using Bunit;
using Radzen;

namespace ZauberCMS.Components.Tests.Shared;

/// <summary>
/// A bUnit context for an admin component that a test renders and clicks (Docs/ui-ux/UI-UX-GUIDE.md §14.2): what every
/// component of the package is given (<see cref="AdminRenderer.AddImportedServices"/>: ZauberCMS's English text as
/// <c>L</c>, the Core services _Imports.razor injects, which throw if called) and Radzen's services. JavaScript calls
/// are answered loosely (nothing), as a browserless render needs. A test adds what its component needs besides.
/// </summary>
internal sealed class AdminTestContext : BunitContext
{
    public AdminTestContext()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddRadzenComponents();
        AdminRenderer.AddImportedServices(Services);
    }
}
