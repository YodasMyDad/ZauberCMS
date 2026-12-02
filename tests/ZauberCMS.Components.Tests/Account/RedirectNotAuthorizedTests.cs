using System.Security.Claims;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Account.Shared;
using ZauberCMS.Components.Admin;
using ZauberCMS.Components.Admin.Layout;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Sections.Interfaces;
using ZauberCMS.Core.Sections.Models;

namespace ZauberCMS.Components.Tests.Account;

/// <summary>
/// Regression tests for ZA-1493: <see cref="RedirectNotAuthorized"/> must not clear <c>_showAdminNoAccess</c>
/// before awaiting <see cref="IBackOfficeAccessService.GetSectionsAsync"/>, which would unmount and remount
/// <see cref="SectionLayout"/> on every parameter re-set.
/// </summary>
public class RedirectNotAuthorizedTests
{
    [Fact]
    public async Task ZA1493_Parameter_reset_while_showing_AdminNoAccess_keeps_SectionLayout_mounted_during_await()
    {
        var ct = Xunit.TestContext.Current.CancellationToken;
        var firstCall = new TaskCompletionSource<IReadOnlyList<ISection>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondCallStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondCall = new TaskCompletionSource<IReadOnlyList<ISection>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var callCount = 0;

        var access = new ControlledBackOfficeAccessService(() =>
        {
            var n = Interlocked.Increment(ref callCount);
            if (n == 1)
            {
                return firstCall.Task;
            }

            secondCallStarted.TrySetResult();
            return secondCall.Task;
        });

        using var ctx = new AdminTestContext();
        ctx.ComponentFactories.AddStub<SectionLayout>();
        ctx.ComponentFactories.AddStub<AdminNoAccess>();
        var navigation = new FixedNavigationManager("https://localhost/admin/settings");
        ctx.Services.AddSingleton<NavigationManager>(navigation);
        ctx.Services.AddSingleton<IBackOfficeAccessService>(access);

        var user1 = AuthenticatedUser("erin");
        var cut = ctx.Render<RedirectNotAuthorized>(p => p.Add(x => x.User, user1));

        // First GetSectionsAsync completes with an allowed section -> SectionLayout mounts with AdminNoAccess
        firstCall.SetResult([new FakeSection("Content", "ContentSection", "/admin/content")]);
        await cut.InvokeAsync(() => Task.CompletedTask);
        Assert.Single(cut.FindComponents<Bunit.TestDoubles.Stub<SectionLayout>>());

        // Trigger OnParametersSetAsync again (e.g., CascadingAuthenticationState refresh) while second call is pending
        var user2 = AuthenticatedUser("erin");
        var rerenderTask = cut.InvokeAsync(() => cut.Render(p => p.Add(x => x.User, user2)));
        await secondCallStarted.Task.WaitAsync(TimeSpan.FromSeconds(5), ct);

        // SectionLayout MUST remain mounted while GetSectionsAsync is still pending (no blank flash / unmount)
        Assert.Single(cut.FindComponents<Bunit.TestDoubles.Stub<SectionLayout>>());

        // Completing the second call keeps SectionLayout mounted
        secondCall.SetResult([new FakeSection("Content", "ContentSection", "/admin/content")]);
        await rerenderTask.WaitAsync(TimeSpan.FromSeconds(5), ct);
        Assert.Single(cut.FindComponents<Bunit.TestDoubles.Stub<SectionLayout>>());
        Assert.Empty(navigation.Navigated);
    }

    private static ClaimsPrincipal AuthenticatedUser(string name) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.Name, name)], "Test"));

    private sealed class FixedNavigationManager : NavigationManager
    {
        public FixedNavigationManager(string uri) => Initialize("https://localhost/", uri);
        public List<string> Navigated { get; } = [];
        protected override void NavigateToCore(string uri, NavigationOptions options) => Navigated.Add(uri);
    }

    private sealed class FakeSection(string name, string alias, string indexUrl) : ISection
    {
        public string Name => name;
        public string Alias => alias;
        public string IndexUrl => indexUrl;
        public int SortOrder => 0;
    }

    private sealed class ControlledBackOfficeAccessService(Func<Task<IReadOnlyList<ISection>>> onGetSections) : IBackOfficeAccessService
    {
        public IReadOnlyList<ISection> GetAllSections() => [];
        public Task<IReadOnlyList<ISection>> GetSectionsAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default) => onGetSections();
        public Task<bool> CanOpenSectionAsync(ClaimsPrincipal user, string sectionAlias, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public ISection? GetSectionForPath(string? path) => null;
        public bool CanGiveRole(ClaimsPrincipal editor, string? roleName) => false;
        public Task<BackOfficeAccessResult> CanEditUserAsync(ClaimsPrincipal editor, Guid userId, CancellationToken cancellationToken = default) => Task.FromResult(BackOfficeAccessResult.Allow);
        public Task<BackOfficeAccessResult> CanSetUserRolesAsync(ClaimsPrincipal editor, Guid userId, IEnumerable<string> roleNames, CancellationToken cancellationToken = default) => Task.FromResult(BackOfficeAccessResult.Allow);
        public Task<BackOfficeAccessResult> CanEditRoleAsync(ClaimsPrincipal editor, Guid roleId, CancellationToken cancellationToken = default) => Task.FromResult(BackOfficeAccessResult.Allow);
        public Task<BackOfficeAccessResult> CanSaveRoleAsync(ClaimsPrincipal editor, Role role, CancellationToken cancellationToken = default) => Task.FromResult(BackOfficeAccessResult.Allow);
        public Task<BackOfficeAccessResult> CanDeleteRoleAsync(ClaimsPrincipal editor, Guid roleId, CancellationToken cancellationToken = default) => Task.FromResult(BackOfficeAccessResult.Allow);
    }
}
