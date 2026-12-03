using System.Text.Json;
using Blazored.Modal;
using Blazored.Modal.Services;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Components.Admin;
using ZauberCMS.Components.Editors;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Services;
using ZauberCMS.Core.Plugins;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// ZA-1135: a move writes the list's value, which its host gives back to it (the property row,
/// <see cref="DynamicContentProperty"/>, draws the list with the page's value). The scope's cascade gave the list again
/// the value it had been given before the move, so the list read its blocks from the database with the old order, then
/// again with the new one: two reads and the old order drawn between, after every move. The list now loads only a value
/// it has not been given before (or a new scope), so the rows and their previews stay as they are.
/// </summary>
public class BlockListReloadTests
{
    [Fact]
    public void ZA1135_a_move_given_back_by_the_host_reads_nothing_again()
    {
        using var context = new AdminTestContext();
        var a = BlockListKeyboardTests.Block(BlockListKeyboardTests.FaqTypeId, "A", "Alpha?");
        var b = BlockListKeyboardTests.Block(BlockListKeyboardTests.FaqTypeId, "B", "Bravo?");
        var c = BlockListKeyboardTests.Block(BlockListKeyboardTests.FaqTypeId, "C", "Charlie?");
        var reads = 0;
        context.Services.AddScoped<ExtensionManager>();
        context.Services.AddScoped<IBlockLabelService, BlockLabelService>();
        context.Services.AddSingleton(Fake<ZauberCMS.Core.Shared.Services.ICacheService>.Create((_, args) =>
            ((Delegate)args![1]!).DynamicInvoke()));
        context.Services.AddSingleton(Fake<IContentService>.Create((method, args) => method.Name switch
        {
            nameof(IContentService.QueryContentTypesAsync) => Task.FromResult(
                new PaginatedList<ContentType> { Items = [BlockListKeyboardTests.FaqType, BlockListKeyboardTests.PlainType] }),
            nameof(IContentService.QueryContentAsync) => Read((ZauberCMS.Core.Content.Parameters.QueryContentParameters)args![0]!),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        Task<PaginatedList<Content>> Read(ZauberCMS.Core.Content.Parameters.QueryContentParameters query)
        {
            reads++;
            return Task.FromResult(new PaginatedList<Content> { Items = new[] { a, b, c }.Where(x => query.Ids.Contains(x.Id)).ToList() });
        }

        var host = context.Render<ListHost>(p => p.Add(x => x.Value, JsonSerializer.Serialize(new[] { a.Id, b.Id, c.Id })));
        host.WaitForAssertion(() => Assert.Equal(3, host.FindAll(".block-list-item").Count));
        Assert.Equal(1, reads);

        // Alt+↓ on A's Edit: the value changes and the host draws the list again with it
        host.Find("button[aria-label='Edit Q: Alpha?']").KeyDown(new KeyboardEventArgs { Key = "ArrowDown", AltKey = true });
        host.WaitForAssertion(() => Assert.Equal(JsonSerializer.Serialize(new[] { b.Id, a.Id, c.Id }), host.Instance.Value));
        Assert.Equal(["Q: Bravo?", "Q: Alpha?", "Q: Charlie?"],
            host.FindAll(".block-list-item").Select(r => r.GetAttribute("aria-label")!));
        Assert.True(host.Instance.Renders > 1, "The host did not draw the list again with its new value");
        Assert.Equal(1, reads);

        // A value the host had not given since (the page's value put back, a version restored) is read again
        host.Render(p => p.Add(x => x.Value, JsonSerializer.Serialize(new[] { a.Id, b.Id, c.Id })));
        host.WaitForAssertion(() => Assert.Equal(["Q: Alpha?", "Q: Bravo?", "Q: Charlie?"],
            host.FindAll(".block-list-item").Select(r => r.GetAttribute("aria-label")!)));
        Assert.Equal(2, reads);
    }

    [Fact]
    public async Task ZA1573_open_block_waits_for_in_flight_load_across_unchanged_rerender()
    {
        using var context = new AdminTestContext();
        var a = BlockListKeyboardTests.Block(BlockListKeyboardTests.FaqTypeId, "A", "Alpha?");
        var contentRead = new TaskCompletionSource<PaginatedList<Content>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var opened = new List<string>();
        var modal = Fake<IModalService>.Create((method, args) =>
        {
            if (method.Name != nameof(IModalService.Show) || args![0] is not string title)
            {
                throw new InvalidOperationException($"{method.Name} was not expected");
            }

            opened.Add(title);
            return Fake<IModalReference>.Create((reference, _) => reference.Name switch
            {
                "get_Result" => Task.FromResult(ModalResult.Cancel()),
                _ => throw new InvalidOperationException($"{reference.Name} was not expected")
            });
        });

        context.Services.AddScoped<ExtensionManager>();
        context.Services.AddScoped<IBlockLabelService, BlockLabelService>();
        context.Services.AddSingleton(Fake<ZauberCMS.Core.Shared.Services.ICacheService>.Create((_, args) =>
            ((Delegate)args![1]!).DynamicInvoke()));
        context.Services.AddSingleton(Fake<IContentService>.Create((method, _) => method.Name switch
        {
            nameof(IContentService.QueryContentTypesAsync) => Task.FromResult(
                new PaginatedList<ContentType> { Items = [BlockListKeyboardTests.FaqType] }),
            nameof(IContentService.QueryContentAsync) => contentRead.Task,
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        }));

        var value = JsonSerializer.Serialize(new[] { a.Id });
        var host = context.Render<ListHost>(p => p
            .Add(x => x.Value, value)
            .Add(x => x.ModalService, modal));

        // Parent re-renders with the same value while the initial block read is still in flight (as ContentEditor.GoToBlock
        // does via ShowField + StateHasChanged before calling OpenBlockAsync). The in-flight load must not be dropped.
        host.Render(p => p
            .Add(x => x.Value, value)
            .Add(x => x.ModalService, modal));

        var opener = (IBlockListOpener)host.FindComponent<BlockListEditorProperty>().Instance;
        var openTask = host.InvokeAsync(() => opener.OpenBlockAsync(a.Id, new BlockTarget(a.Id, null, false)));

        contentRead.SetResult(new PaginatedList<Content> { Items = [a] });
        await openTask;

        Assert.Single(opened);
    }

    /// <summary>The page's property row round the list, as the content editor draws it: it keeps the value it is given.</summary>
    private sealed class ListHost : ComponentBase
    {
        private readonly ContentEditScope _scope = ContentEditScope.CreateRoot();
        private readonly Content _page = new() { Name = "Page" };

        [Parameter] public string Value { get; set; } = string.Empty;
        [Parameter] public IModalService? ModalService { get; set; }

        public int Renders { get; private set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            Renders++;
            builder.OpenComponent<CascadingValue<IModalService>>(0);
            builder.AddComponentParameter(1, nameof(CascadingValue<IModalService>.Value), ModalService!);
            builder.AddComponentParameter(2, nameof(CascadingValue<IModalService>.ChildContent), (RenderFragment)(modal =>
            {
                modal.OpenComponent<CascadingValue<ContentEditScope>>(0);
                modal.AddComponentParameter(1, nameof(CascadingValue<ContentEditScope>.Value), _scope);
                modal.AddComponentParameter(2, nameof(CascadingValue<ContentEditScope>.ChildContent), (RenderFragment)(row =>
                {
                    row.OpenComponent<DynamicContentProperty>(0);
                    row.AddComponentParameter(1, nameof(DynamicContentProperty.ComponentType), typeof(BlockListEditorProperty));
                    row.AddComponentParameter(2, nameof(DynamicContentProperty.Value), Value);
                    row.AddComponentParameter(3, nameof(DynamicContentProperty.Settings), "{}");
                    row.AddComponentParameter(4, nameof(DynamicContentProperty.Content), _page);
                    row.AddComponentParameter(5, nameof(DynamicContentProperty.PropertyAlias), "faqs");
                    row.AddComponentParameter(6, nameof(DynamicContentProperty.ValueChanged),
                        EventCallback.Factory.Create<string>(this, value => Value = value));
                    row.CloseComponent();
                }));
                modal.CloseComponent();
            }));
            builder.CloseComponent();
        }
    }
}
