using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Radzen;
using ZauberCMS.Components.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Data.Interfaces;
using ZauberCMS.Core.Email.Interfaces;
using ZauberCMS.Core.Languages.Interfaces;
using ZauberCMS.Core.Localization;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Seo.Interfaces;
using ZauberCMS.Core.Shared;
using ZauberCMS.Core.Shared.Services;
using ZauberCMS.Core.Tags.Interfaces;

namespace ZauberCMS.Components.Tests.Shared;

/// <summary>
/// Renders one admin component to HTML with what every component of the package is given (_Imports.razor injects
/// the Core services: here they throw if called) and the services a test adds. Errors that an error boundary catches
/// are recorded.
/// </summary>
internal static class AdminRenderer
{
    public static async Task<string> RenderAsync<TComponent>(Action<IServiceCollection> addServices,
        IDictionary<string, object?>? parameters = null, List<Exception>? caught = null)
        where TComponent : IComponent
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.Configure<CircuitOptions>(options => options.DetailedErrors = false);
        services.AddSingleton<IErrorBoundaryLogger>(new RecordingErrorBoundaryLogger(caught ?? []));
        services.AddSingleton<IJSRuntime, NoJsRuntime>();
        services.AddSingleton<NavigationManager, AdminNavigationManager>();
        AddImportedServices(services);

        addServices(services);

        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<TComponent>(
                ParameterView.FromDictionary(parameters ?? new Dictionary<string, object?>()));
            return output.ToHtmlString();
        });
    }

    /// <summary>The Core services _Imports.razor injects into every component of the package; here they throw if
    /// called. ZauberCMS's text (<c>L</c>) is the real one, from the English resources (Roadmap D90).</summary>
    public static void AddImportedServices(IServiceCollection services)
    {
        services.AddZauberText([typeof(ZauberText).Assembly, typeof(AdminErrorBoundary).Assembly],
            [typeof(ZauberText).Assembly, typeof(AdminErrorBoundary).Assembly]);
        var injected = new[]
        {
            typeof(IContentService), typeof(IMembershipService), typeof(IMediaService), typeof(ILanguageService),
            typeof(ITagService), typeof(ISeoService), typeof(IEmailService), typeof(IDataService)
        };
        foreach (var type in injected)
        {
            services.AddSingleton(type, AdminErrorBoundaryTests.Unused.Create(type));
        }

        // What every editor's unsaved-changes guard is given (ZP-040); a test that asks registers its own
        services.TryAddSingleton<TreeState>();
        services.TryAddSingleton<IUnsavedChangesPrompt, NotAskedPrompt>();
        services.TryAddScoped<UnsavedChangesNavigation>();
    }

    // Rendering a page asks nothing: a question here is a test's mistake
    private sealed class NotAskedPrompt : IUnsavedChangesPrompt
    {
        public Task<bool> ConfirmDiscardAsync() => throw new InvalidOperationException("No question was expected");
    }

    /// <summary>
    /// What a page's Actions menu (<c>EntityActionsMenu</c>, on the content and media pages, Roadmap D220) and the
    /// built-in tree context menus are given besides: discovery, the admin state, a signed-in administrator and the
    /// authorisation services; Radzen's services too (<c>AddRadzenComponents</c>), unless a test added them.
    /// </summary>
    public static void AddActionsMenuServices(IServiceCollection services)
    {
        if (services.All(s => s.ServiceType != typeof(Radzen.ContextMenuService)))
        {
            services.AddRadzenComponents();
        }

        services.AddSingleton<ExtensionManager>();
        services.AddSingleton<TreeState>();
        services.AddSingleton<AppState>();
        services.AddSingleton(Fake<ICacheService>.Create((method, _) =>
            throw new InvalidOperationException($"{method.Name} was not expected")));
        services.AddSingleton<AuthenticationStateProvider>(new SignedInAdministrator());
        services.AddAuthorizationCore();
        // The Delete items of the Structure and Users trees check access when run (ZP-280, Roadmap D473); a test that
        // runs one registers its own
        services.TryAdd(ServiceDescriptor.Singleton(typeof(ZauberCMS.Core.Sections.Interfaces.IBackOfficeAccessService),
            AdminErrorBoundaryTests.Unused.Create(typeof(ZauberCMS.Core.Sections.Interfaces.IBackOfficeAccessService))));
        // The content tree's Publish runs the editor's validators (R2.7); its Unpublish is the publishing service's
        // (ZA-902), which a test that runs it registers
        services.TryAdd(ServiceDescriptor.Scoped(typeof(ZauberCMS.Core.Shared.Services.ValidateService<>),
            typeof(ZauberCMS.Core.Shared.Services.ValidateService<>)));
        services.TryAdd(ServiceDescriptor.Singleton(typeof(ZauberCMS.Core.Content.Interfaces.IContentPublishingService),
            AdminErrorBoundaryTests.Unused.Create(typeof(ZauberCMS.Core.Content.Interfaces.IContentPublishingService))));
    }

    /// <summary>A service provider with what every component is given (<see cref="RenderAsync{TComponent}"/>'s) and
    /// what the test adds, for building components' collaborators outside a render.</summary>
    public static ServiceProvider CreateServices(Action<IServiceCollection> addServices)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IJSRuntime, NoJsRuntime>();
        services.AddSingleton<NavigationManager, AdminNavigationManager>();
        AddImportedServices(services);
        addServices(services);
        return services.BuildServiceProvider();
    }

    private sealed class SignedInAdministrator : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.Name, "admin"),
                new Claim(ClaimTypes.Role, ZauberCMS.Core.Constants.Roles.AdminRoleName)
            ], "Test"))));
    }

    private sealed class RecordingErrorBoundaryLogger(List<Exception> caught) : IErrorBoundaryLogger
    {
        public ValueTask LogErrorAsync(Exception exception)
        {
            caught.Add(exception);
            return ValueTask.CompletedTask;
        }
    }

    private sealed class AdminNavigationManager : NavigationManager
    {
        public AdminNavigationManager() => Initialize("https://localhost/", "https://localhost/admin");
    }

    private sealed class NoJsRuntime : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => default;
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => default;
    }
}

/// <summary>Records what a component logs.</summary>
internal sealed class RecordingLoggerProvider : ILoggerProvider
{
    public List<(LogLevel Level, string Message, Exception? Exception)> Entries { get; } = [];

    public ILogger CreateLogger(string categoryName) => new Logger(this);

    public void Dispose()
    {
    }

    private sealed class Logger(RecordingLoggerProvider owner) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            lock (owner.Entries)
            {
                owner.Entries.Add((logLevel, formatter(state, exception), exception));
            }
        }
    }
}
