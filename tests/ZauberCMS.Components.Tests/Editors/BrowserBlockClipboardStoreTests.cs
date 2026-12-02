using System.Security.Claims;
using Bunit;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;
using ZauberCMS.Components.Editors.Dialogs;
using ZauberCMS.Components.Editors.Models;
using ZauberCMS.Components.Tests.Shared;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Membership.Interfaces;

namespace ZauberCMS.Components.Tests.Editors;

/// <summary>
/// <see cref="BrowserBlockClipboardStore"/> (ZA-1352, ZA-1359, ZA-1380): untrusted browser storage JSON is defensively
/// validated and deduplicated, the store is public so sites can extend or replace it cleanly, and concurrent calls
/// share one JS module import without leaking references.
/// </summary>
public class BrowserBlockClipboardStoreTests
{
    private static ICurrentUserAccessor SignedInUser(string userId = "user-1")
    {
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId)], "test");
        var principal = new ClaimsPrincipal(identity);
        return Fake<ICurrentUserAccessor>.Create((method, _) => method.Name switch
        {
            nameof(ICurrentUserAccessor.GetPrincipalAsync) => Task.FromResult(principal),
            _ => throw new InvalidOperationException($"{method.Name} was not expected")
        });
    }

    [Fact]
    public void Store_is_public()
    {
        Assert.True(typeof(BrowserBlockClipboardStore).IsPublic);
    }

    [Fact]
    public async Task GetEntriesAsync_filters_corrupt_entries_deduplicates_ids_and_normalises_nulls()
    {
        var id1 = Guid.NewGuid();
        var id2 = Guid.NewGuid();
        var block1 = Guid.NewGuid();
        var block2 = Guid.NewGuid();
        var typeId = Guid.NewGuid();

        var corruptJson = $$"""
        {
          "version": 1,
          "entries": [
            {
              "id": "{{id1}}",
              "blockId": "{{block1}}",
              "contentTypeId": "{{typeId}}",
              "label": null,
              "sourceName": "Home",
              "blocks": [{ "id": "{{block1}}", "contentTypeId": "{{typeId}}", "values": null }]
            },
            {
              "id": "{{id1}}",
              "blockId": "{{Guid.NewGuid()}}",
              "contentTypeId": "{{typeId}}",
              "label": "Duplicate id",
              "blocks": [{ "id": "{{Guid.NewGuid()}}", "contentTypeId": "{{typeId}}", "values": {} }]
            },
            {
              "id": "{{Guid.Empty}}",
              "blockId": "{{Guid.NewGuid()}}",
              "contentTypeId": "{{typeId}}",
              "label": "Empty entry id",
              "blocks": [{ "id": "{{Guid.NewGuid()}}", "contentTypeId": "{{typeId}}", "values": {} }]
            },
            {
              "id": "{{Guid.NewGuid()}}",
              "blockId": "{{Guid.Empty}}",
              "contentTypeId": "{{typeId}}",
              "label": "Empty block id",
              "blocks": [{ "id": "{{Guid.NewGuid()}}", "contentTypeId": "{{typeId}}", "values": {} }]
            },
            {
              "id": "{{Guid.NewGuid()}}",
              "blockId": "{{Guid.NewGuid()}}",
              "contentTypeId": "{{Guid.Empty}}",
              "label": "Empty content type id",
              "blocks": [{ "id": "{{Guid.NewGuid()}}", "contentTypeId": "{{typeId}}", "values": {} }]
            },
            {
              "id": "{{Guid.NewGuid()}}",
              "blockId": "{{Guid.NewGuid()}}",
              "contentTypeId": "{{typeId}}",
              "label": "Null block element",
              "blocks": [null]
            },
            {
              "id": "{{Guid.NewGuid()}}",
              "blockId": "{{Guid.NewGuid()}}",
              "contentTypeId": "{{typeId}}",
              "label": "Block with empty id",
              "blocks": [{ "id": "{{Guid.Empty}}", "contentTypeId": "{{typeId}}", "values": {} }]
            },
            {
              "id": "{{id2}}",
              "blockId": "{{block2}}",
              "contentTypeId": "{{typeId}}",
              "label": "Valid two",
              "blocks": [{ "id": "{{block2}}", "contentTypeId": "{{typeId}}", "values": {} }]
            }
          ]
        }
        """;

        var module = new FakeJsModule(_ => corruptJson);
        var js = new FakeJsRuntime(_ => ValueTask.FromResult<IJSObjectReference>(module));
        await using var store = new BrowserBlockClipboardStore(js, SignedInUser(), NullLogger<BrowserBlockClipboardStore>.Instance);

        var entries = await store.GetEntriesAsync(Xunit.TestContext.Current.CancellationToken);

        Assert.Equal([id1, id2], entries.Select(e => e.Id));
        Assert.Equal(string.Empty, entries[0].Label);
        Assert.NotNull(entries[0].Blocks[0].Values);
        Assert.Equal("Valid two", entries[1].Label);

        // Rendering the sanitised entries in BlockClipboardView must not throw duplicate @key or NRE
        using var context = new AdminTestContext();
        var view = context.Render<BlockClipboardView>(p => p
            .Add(x => x.Entries, entries)
            .Add(x => x.ContentTypes, new Dictionary<Guid, ContentType>
            {
                [typeId] = new ContentType { Id = typeId, Name = "Quote", Alias = "quote", IsElementType = true }
            }));
        Assert.Equal(2, view.FindAll(".zauber-clipboard-entry").Count);
    }

    [Fact]
    public async Task Concurrent_GetEntriesAsync_imports_module_only_once_and_retries_after_failure()
    {
        var importCalls = 0;
        var gate = new TaskCompletionSource<IJSObjectReference>(TaskCreationOptions.RunContinuationsAsynchronously);
        var module = new FakeJsModule(_ => null);

        var js = new FakeJsRuntime(_ =>
        {
            importCalls++;
            return new ValueTask<IJSObjectReference>(gate.Task);
        });

        await using var store = new BrowserBlockClipboardStore(js, SignedInUser(), NullLogger<BrowserBlockClipboardStore>.Instance);

        var first = store.GetEntriesAsync(Xunit.TestContext.Current.CancellationToken);
        var second = store.GetEntriesAsync(Xunit.TestContext.Current.CancellationToken);
        gate.SetResult(module);
        await Task.WhenAll(first, second);

        Assert.Equal(1, importCalls);

        // If import fails, the failed task is cleared so a later call retries and succeeds
        var failFirst = true;
        var retryImportCalls = 0;
        var retryJs = new FakeJsRuntime(_ =>
        {
            retryImportCalls++;
            if (failFirst)
            {
                failFirst = false;
                return ValueTask.FromException<IJSObjectReference>(new JSException("Transient import error"));
            }

            return ValueTask.FromResult<IJSObjectReference>(module);
        });
        await using var retryStore = new BrowserBlockClipboardStore(retryJs, SignedInUser(), NullLogger<BrowserBlockClipboardStore>.Instance);
        Assert.Empty(await retryStore.GetEntriesAsync(Xunit.TestContext.Current.CancellationToken));
        Assert.Empty(await retryStore.GetEntriesAsync(Xunit.TestContext.Current.CancellationToken));
        Assert.Equal(2, retryImportCalls);
    }

    private sealed class FakeJsRuntime(Func<string, ValueTask<IJSObjectReference>> onImport) : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
            InvokeAsync<TValue>(identifier, CancellationToken.None, args);

        public async ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
        {
            if (identifier == "import")
            {
                var result = await onImport((string)args![0]!);
                return (TValue)(object)result;
            }

            throw new InvalidOperationException($"Unexpected JS call: {identifier}");
        }
    }

    private sealed class FakeJsModule(Func<string, string?> onRead) : IJSObjectReference
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
            InvokeAsync<TValue>(identifier, CancellationToken.None, args);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
            identifier switch
            {
                "read" => ValueTask.FromResult((TValue)(object?)onRead((string)args![0]!)!),
                "write" => ValueTask.FromResult((TValue)(object)true),
                _ => throw new InvalidOperationException($"Unexpected module call: {identifier}")
            };

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
