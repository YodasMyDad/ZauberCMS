using Blazored.Modal;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.JSInterop;
using Radzen;
using ZauberCMS.Components.Admin.Layout;
using ZauberCMS.Components.Shared;
using ZauberCMS.Core.Media.Services;
using ZauberCMS.Core.Plugins.Interfaces;
using ZauberCMS.Core.Shared.Services;

namespace ZauberCMS.Components.Startup;

/// <summary>
/// Registers the admin's UI services: Radzen's (dialogs, notifications, context menus, tooltips), the vendored modal
/// and the UI-side helpers that show notifications. They were registered by Core's <c>AddZauberCms</c> until the UI
/// moved out of Core (ZA-091, Roadmap D51); the bootstrap finds this class in ZauberCMS.Components as it finds any
/// start-up plugin, so a site calls nothing new.
/// </summary>
internal sealed class AdminUiStartup : IStartupPlugin
{
    public void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddRadzenComponents();
        // Radzen's own text through ZauberCMS's (Roadmap D93): a site that registers its own ILocalizer keeps it
        services.TryAddSingleton<ILocalizer, RadzenTextLocalizer>();
        services.AddBlazoredModal();
        services.AddScoped(typeof(ValidateService<>));
        services.AddScoped<MediaValidationService>();
        // "Discard changes?" before unsaved changes are dropped (ZA-317); a site may ask its own way
        services.TryAddScoped<IUnsavedChangesPrompt, UnsavedChangesPrompt>();
        // Circuit connection state so out-of-band AppState delete navigations defer while disconnected (ZA-1351)
        services.AddScoped<CircuitConnectionState>();
        services.AddScoped<CircuitHandler, CircuitConnectionHandler>();
        // A page whose item is gone, or that was just saved, leaves without the question (ZA-351, ZA-1351)
        services.TryAddScoped<UnsavedChangesNavigation>(sp => new UnsavedChangesNavigation(
            sp.GetRequiredService<NavigationManager>(),
            sp.GetRequiredService<IJSRuntime>(),
            sp.GetService<CircuitConnectionState>()));
        // The page open in the editor with unsaved changes, for the content tree's dot (R2.8)
        services.TryAddScoped<ZauberCMS.Components.Admin.ContentSection.UnsavedContentState>();
        // The pages a tree's or the Actions menu's item is running on, for their editor (ZA-725)
        services.TryAddScoped<ZauberCMS.Components.Admin.ContentSection.ContentActionsInProgress>();
        // The user's copied blocks, in the browser (UI redesign R4.9, RV-466); a site may keep them its own way
        services.TryAddScoped<ZauberCMS.Core.Content.Interfaces.IBlockClipboardStore,
            ZauberCMS.Components.Editors.Models.BrowserBlockClipboardStore>();
        // The admin's light or dark theme is kept in a cookie, so a full page load keeps it (ZA-319)
        services.AddRadzenCookieThemeService(options =>
        {
            options.Name = AdminTheme.CookieName;
            options.Duration = AdminTheme.CookieDuration;
            options.SameSite = CookieSameSiteMode.Lax;
        });
    }
}
