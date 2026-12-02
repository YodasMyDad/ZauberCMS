using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Content.Services;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Tests.Infrastructure;
using ContentItem = ZauberCMS.Core.Content.Models.Content;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// Copying a block to the clipboard and pasting it (UI redesign R4.9; RV-465, RV-468): a copy holds the block, its
/// settings row and every block inside it, as the editor shows them; a paste gives every row a new id with the values
/// pointing at the new ones, and is refused whole, with its reason, when the list it goes in would break a rule.
/// </summary>
public class BlockClipboardTests : IAsyncLifetime
{
    /// <summary>Overridden by the PostgreSQL and SQL Server copies of this class at the end of the file.</summary>
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private static readonly JsonSerializerOptions CaseInsensitiveJson = new() { PropertyNameCaseInsensitive = true };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private TestSite _site = null!;
    private ContentBuilder _build = null!;
    private ContentType _item = null!;
    private ContentType _section = null!;
    private ContentType _hero = null!;
    private ContentType _heroSettings = null!;
    private ContentType _text = null!;
    private ContentType _page = null!;
    private ContentType _textOnlyPage = null!;

    // The page's list: sections, and heroes with their settings
    private string _pageListSettings = string.Empty;

    public async ValueTask InitializeAsync()
    {
        _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);
        _build = new ContentBuilder(_site);
        _item = await _build.TypeAsync("item", isElementType: true, properties: [ContentBuilder.TextBox("question")]);
        _text = await _build.TypeAsync("text", isElementType: true, properties: [ContentBuilder.TextBox("body")]);
        _section = await _build.TypeAsync("section", isElementType: true,
            properties: [ContentBuilder.TextBox("heading"), ContentBuilder.BlockList("items", _item.Id)]);
        _hero = await _build.TypeAsync("hero", isElementType: true, properties: [ContentBuilder.TextBox("title")]);
        _heroSettings = await _build.TypeAsync("heroSettings", isElementType: true,
            properties: [ContentBuilder.TextBox("background")]);

        var blocks = ContentBuilder.BlockList("blocks");
        _pageListSettings = JsonSerializer.Serialize(new
        {
            Blocks = new object[]
            {
                new { ElementTypeId = _section.Id, SettingsElementTypeId = (Guid?)null },
                new { ElementTypeId = _hero.Id, SettingsElementTypeId = _heroSettings.Id }
            }
        });
        blocks.Settings = _pageListSettings;
        _page = await _build.TypeAsync("clipPage", properties: [blocks]);
        _textOnlyPage = await _build.TypeAsync("textOnlyPage", properties: [ContentBuilder.BlockList("blocks", _text.Id)]);
    }

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public async Task Paste_remaps_ids_and_respects_allowed_types()
    {
        var (source, section, items) = await CreateSectionPageAsync();
        var copy = await CopyOkAsync(new CopyBlockParameters
        {
            Block = await _build.LoadAsync(section.Id), Label = "Before you visit", SourceName = source.Name
        });
        Assert.Equal(section.Id, copy.BlockId);
        Assert.Equal("Before you visit", copy.Label);
        Assert.Equal(source.Name, copy.SourceName);
        Assert.Equal([section.Id, .. items.Select(i => i.Id)], copy.Blocks.Select(b => b.Id));

        // Pasted into another page's list that allows sections
        var target = await NewPageAsync(_page);
        await _build.SaveTreeOkAsync(target);
        var pasted = await PasteAsync(copy, _pageListSettings, ownerId: target.Id);
        Assert.True(pasted.Success, TestSite.Describe(pasted.Messages));
        var result = pasted.Entity!;
        var original = new HashSet<Guid>([section.Id, .. items.Select(i => i.Id)]);
        Assert.Equal(3, result.Blocks.Count);
        Assert.All(result.Blocks, b => Assert.DoesNotContain(b.Id, original));
        Assert.All(result.Blocks, b => Assert.True(b.IsNestedContent));
        Assert.Null(result.Settings);
        Assert.Same(result.Blocks[0], result.Block);
        Assert.Equal(target.Id, result.Block.RelatedContentId);

        // The block's list points at its new items, in order; each new item at the new block
        var newItems = BlockListValue.Parse(Value(result.Block, "items")).ContentIds.ToList();
        Assert.Equal(result.Blocks.Skip(1).Select(b => b.Id), newItems);
        Assert.All(result.Blocks.Skip(1), b => Assert.Equal(result.Block.Id, b.RelatedContentId));
        Assert.Equal("Is the studio step-free?", Value(result.Blocks[1], "question"));

        // The page's save stores the pasted blocks; the copied ones stay as they were
        ContentBuilder.SetValue(target, "blocks", new BlockListValue([new BlockListEntry(result.Block.Id)]).ToJson());
        await _build.SaveTreeOkAsync(target, [.. result.Blocks]);
        Assert.True(await _build.ExistsAsync(result.Block.Id));
        foreach (var id in newItems)
        {
            Assert.True(await _build.ExistsAsync(id));
        }

        Assert.Equal(Ids(items), BlockListValue.Parse(await StoredValueAsync(section.Id, "items")).ContentIds);

        // A list that does not allow its type refuses it, with the reason
        var refused = await PasteAsync(copy, JsonSerializer.Serialize(new { AllowedElementTypeIds = new[] { _text.Id } }),
            listName: "Page sections");
        AssertRefused(refused, "section isn't allowed in Page sections.");
    }

    [Fact]
    public async Task Copy_holds_the_unsaved_values_and_the_settings_row()
    {
        var hero = await _build.NewAsync(_hero, "Hero", ("title", "Welcome"));
        var settings = await _build.NewAsync(_heroSettings, "Hero settings", ("background", "dark"));
        var page = await NewPageAsync(_page, new BlockListEntry(hero.Id, settings.Id));
        await _build.SaveTreeOkAsync(page, hero, settings);

        // The settings row edited in the editor, not saved: the copy has the edit
        var editedSettings = await _build.LoadAsync(settings.Id);
        ContentBuilder.SetValue(editedSettings, "background", "light");
        var copy = await CopyOkAsync(new CopyBlockParameters
        {
            Block = await _build.LoadAsync(hero.Id), SettingsId = settings.Id, Drafts = [editedSettings]
        });

        Assert.Equal(settings.Id, copy.SettingsId);
        Assert.Equal([hero.Id, settings.Id], copy.Blocks.Select(b => b.Id));
        var pasted = await PasteAsync(copy, _pageListSettings);
        Assert.True(pasted.Success, TestSite.Describe(pasted.Messages));
        Assert.NotNull(pasted.Entity!.Settings);
        Assert.NotEqual(settings.Id, pasted.Entity.Settings!.Id);
        Assert.Equal(_heroSettings.Id, pasted.Entity.Settings.ContentTypeId);
        Assert.Equal("light", Value(pasted.Entity.Settings, "background"));
    }

    [Fact]
    public async Task Paste_refused_when_a_type_was_deleted()
    {
        var (_, section, _) = await CreateSectionPageAsync();
        var copy = await CopyOkAsync(new CopyBlockParameters { Block = await _build.LoadAsync(section.Id), Label = "Faq" });

        // A block inside it of a type gone since
        copy.Blocks[1].ContentTypeId = Guid.NewGuid();
        AssertRefused(await PasteAsync(copy, _pageListSettings), "A block inside 'Faq' is of a type deleted after it was copied.");

        // The block's own
        copy.Blocks[0].ContentTypeId = Guid.NewGuid();
        AssertRefused(await PasteAsync(copy, _pageListSettings), "The block type of 'Faq' was deleted after it was copied.");
    }

    [Fact]
    public async Task Paste_refused_when_the_list_is_full()
    {
        var (_, section, _) = await CreateSectionPageAsync();
        var copy = await CopyOkAsync(new CopyBlockParameters { Block = await _build.LoadAsync(section.Id) });
        var full = JsonSerializer.Serialize(new { AllowedElementTypeIds = new[] { _section.Id }, MaxBlocks = 2 });

        Assert.True((await PasteAsync(copy, full, listCount: 1)).Success);
        AssertRefused(await PasteAsync(copy, full, listCount: 2, listName: "Page sections"),
            "Page sections holds at most 2 blocks.");
    }

    [Fact]
    public async Task Paste_refused_deeper_than_the_nesting_limit()
    {
        var (_, section, _) = await CreateSectionPageAsync();
        var copy = await CopyOkAsync(new CopyBlockParameters { Block = await _build.LoadAsync(section.Id) });

        // Its items sit one level below it: at level 19 they are at 20, at level 20 they would be at 21
        Assert.True((await PasteAsync(copy, _pageListSettings, level: BlockLimits.MaxDepth - 1)).Success);
        AssertRefused(await PasteAsync(copy, _pageListSettings, level: BlockLimits.MaxDepth),
            $"Blocks can't be nested deeper than {BlockLimits.MaxDepth} levels.");
    }

    [Fact]
    public async Task Paste_refused_when_a_list_inside_breaks_its_rules()
    {
        var (_, section, _) = await CreateSectionPageAsync();
        var copy = await CopyOkAsync(new CopyBlockParameters { Block = await _build.LoadAsync(section.Id) });

        // A block inside of a type its list does not allow (its list's types changed after the copy)
        copy.Blocks[2].ContentTypeId = _text.Id;
        AssertRefused(await PasteAsync(copy, _pageListSettings), "Section › items: text isn't allowed in items.");
    }

    [Fact]
    public async Task Paste_leaves_out_settings_the_list_does_not_give()
    {
        var hero = await _build.NewAsync(_hero, "Hero", ("title", "Welcome"));
        var settings = await _build.NewAsync(_heroSettings, "Hero settings", ("background", "dark"));
        var page = await NewPageAsync(_page, new BlockListEntry(hero.Id, settings.Id));
        await _build.SaveTreeOkAsync(page, hero, settings);
        var copy = await CopyOkAsync(new CopyBlockParameters
        {
            Block = await _build.LoadAsync(hero.Id), SettingsId = settings.Id
        });

        // A list that allows heroes without settings: the hero alone, as its panel leaves out a stale row (RV-420)
        var noSettings = JsonSerializer.Serialize(new { AllowedElementTypeIds = new[] { _hero.Id } });
        var pasted = await PasteAsync(copy, noSettings, listName: "Sections");
        Assert.True(pasted.Success, TestSite.Describe(pasted.Messages));
        Assert.Null(pasted.Entity!.Settings);
        Assert.Equal(_hero.Id, Assert.Single(pasted.Entity.Blocks).ContentTypeId);

        // A list that gives heroes another settings type: the same
        var otherSettings = JsonSerializer.Serialize(new
        {
            Blocks = new object[] { new { ElementTypeId = _hero.Id, SettingsElementTypeId = _text.Id } }
        });
        var other = await PasteAsync(copy, otherSettings);
        Assert.True(other.Success, TestSite.Describe(other.Messages));
        Assert.Null(other.Entity!.Settings);
    }

    [Fact]
    public async Task Paste_refused_over_the_page_block_limit()
    {
        var target = await NewPageAsync(_page);
        await _build.SaveTreeOkAsync(target);

        // A copy of a section that holds as many items as a page may hold blocks: with the section, one too many
        var itemIds = Enumerable.Range(0, BlockLimits.MaxBlocks).Select(_ => Guid.NewGuid()).ToList();
        var itemsProperty = (await _build.StoredTypeAsync(_section.Id)).ContentProperties.Single(p => p.Alias == "items");
        var questionProperty = (await _build.StoredTypeAsync(_item.Id)).ContentProperties.Single();
        var sectionRow = new BlockClipboardBlock
        {
            Id = Guid.NewGuid(), ContentTypeId = _section.Id, Name = "Big", Published = true,
            Values = { [itemsProperty.Id] = new BlockListValue(itemIds.Select(id => new BlockListEntry(id))).ToJson() }
        };
        var copy = new BlockClipboardEntry
        {
            BlockId = sectionRow.Id, ContentTypeId = _section.Id, Label = "Big",
            Blocks =
            [
                sectionRow,
                .. itemIds.Select(id => new BlockClipboardBlock
                {
                    Id = id, ContentTypeId = _item.Id, Published = true, Values = { [questionProperty.Id] = "Q" }
                })
            ]
        };

        var refused = await PasteAsync(copy, _pageListSettings, ownerId: target.Id);
        Assert.False(refused.Success);
        Assert.StartsWith("This page has more blocks than can be saved",
            Assert.Single(refused.Messages, m => m.MessageType == ResultMessageType.Error).Message);

        // A new page (not stored): the copy alone is over the limit
        Assert.False((await PasteAsync(copy, _pageListSettings)).Success);
    }

    [Fact]
    public async Task Paste_refuses_corrupt_or_null_entries_without_throwing()
    {
        // Null entry
        AssertRefused(await PasteAsync(null!, _pageListSettings), "The copy of '' can't be read. Copy the block again.");

        // Empty BlockId even when a row has Id == Guid.Empty
        var emptyIdJson = $$"""
            {
              "id": "{{Guid.NewGuid()}}",
              "blockId": "{{Guid.Empty}}",
              "contentTypeId": "{{_hero.Id}}",
              "label": "Broken",
              "blocks": [
                { "id": "{{Guid.Empty}}", "contentTypeId": "{{_hero.Id}}", "published": true, "values": {} }
              ]
            }
            """;
        var emptyIdEntry = JsonSerializer.Deserialize<BlockClipboardEntry>(emptyIdJson,
            CaseInsensitiveJson)!;
        AssertRefused(await PasteAsync(emptyIdEntry, _pageListSettings),
            "The copy of 'Broken' can't be read. Copy the block again.");

        // Null Blocks list
        var nullBlocks = new BlockClipboardEntry
        {
            BlockId = Guid.NewGuid(), ContentTypeId = _hero.Id, Label = "NullBlocks", Blocks = null!
        };
        AssertRefused(await PasteAsync(nullBlocks, _pageListSettings),
            "The copy of 'NullBlocks' can't be read. Copy the block again.");

        // Null element in Blocks array
        var nullElementJson = $$"""
            {
              "id": "{{Guid.NewGuid()}}",
              "blockId": "{{Guid.NewGuid()}}",
              "contentTypeId": "{{_hero.Id}}",
              "label": null,
              "blocks": [null]
            }
            """;
        var nullElementEntry = JsonSerializer.Deserialize<BlockClipboardEntry>(nullElementJson,
            CaseInsensitiveJson)!;
        AssertRefused(await PasteAsync(nullElementEntry, _pageListSettings),
            "The copy of '' can't be read. Copy the block again.");

        // Valid root plus a row with Guid.Empty id
        var validRootId = Guid.NewGuid();
        var emptyChildRow = new BlockClipboardEntry
        {
            BlockId = validRootId, ContentTypeId = _hero.Id, Label = "Mixed",
            Blocks =
            [
                new BlockClipboardBlock { Id = validRootId, ContentTypeId = _hero.Id, Published = true },
                new BlockClipboardBlock { Id = Guid.Empty, ContentTypeId = _hero.Id, Published = true }
            ]
        };
        AssertRefused(await PasteAsync(emptyChildRow, _pageListSettings),
            "The copy of 'Mixed' can't be read. Copy the block again.");

        // Null Values dictionary and null Label: treated as empty, does not throw
        var nullValuesId = Guid.NewGuid();
        var nullValuesJson = $$"""
            {
              "id": "{{Guid.NewGuid()}}",
              "blockId": "{{nullValuesId}}",
              "contentTypeId": "{{_hero.Id}}",
              "label": null,
              "blocks": [
                { "id": "{{nullValuesId}}", "contentTypeId": "{{_hero.Id}}", "published": true, "values": null }
              ]
            }
            """;
        var nullValuesEntry = JsonSerializer.Deserialize<BlockClipboardEntry>(nullValuesJson,
            CaseInsensitiveJson)!;
        var pastedEmpty = await PasteAsync(nullValuesEntry, _pageListSettings);
        Assert.True(pastedEmpty.Success, TestSite.Describe(pastedEmpty.Messages));
        Assert.Empty(pastedEmpty.Entity!.Block.PropertyData);

        // Null property value inside Values dictionary: coalesced to string.Empty so DB NOT NULL never fails
        var titleProperty = (await _build.StoredTypeAsync(_hero.Id)).ContentProperties.Single(p => p.Alias == "title");
        var nullPropValId = Guid.NewGuid();
        var nullPropValJson = $$"""
            {
              "id": "{{Guid.NewGuid()}}",
              "blockId": "{{nullPropValId}}",
              "contentTypeId": "{{_hero.Id}}",
              "label": "NullProp",
              "blocks": [
                {
                  "id": "{{nullPropValId}}",
                  "contentTypeId": "{{_hero.Id}}",
                  "published": true,
                  "values": { "{{titleProperty.Id}}": null }
                }
              ]
            }
            """;
        var nullPropValEntry = JsonSerializer.Deserialize<BlockClipboardEntry>(nullPropValJson,
            CaseInsensitiveJson)!;
        var pastedCoalesced = await PasteAsync(nullPropValEntry, _pageListSettings);
        Assert.True(pastedCoalesced.Success, TestSite.Describe(pastedCoalesced.Messages));
        Assert.Equal(string.Empty, Assert.Single(pastedCoalesced.Entity!.Block.PropertyData).Value);
    }

    [Fact]
    public async Task Paste_refuses_non_element_types_for_nested_blocks()
    {
        var unrestricted = await _build.TypeAsync("unrestricted", isElementType: true,
            properties: [ContentBuilder.BlockList("children")]);
        var childrenProp = (await _build.StoredTypeAsync(unrestricted.Id)).ContentProperties.Single(p => p.Alias == "children");
        var composition = await _build.TypeAsync("clipComp", isComposition: true,
            properties: [ContentBuilder.TextBox("note")]);
        var folderResult = await _build.SaveTypeAsync(new ContentType
        {
            Name = "clipFolder", Alias = "clipFolder", IsFolder = true
        });
        Assert.True(folderResult.Success, TestSite.Describe(folderResult.Messages));
        var folder = folderResult.Entity!;
        var anySettings = JsonSerializer.Serialize(new { AllowedElementTypeIds = new[] { unrestricted.Id } });

        foreach (var badTypeId in new[] { _page.Id, composition.Id, folder.Id })
        {
            var rootId = Guid.NewGuid();
            var childId = Guid.NewGuid();
            var entry = new BlockClipboardEntry
            {
                BlockId = rootId, ContentTypeId = unrestricted.Id, Label = "Container",
                Blocks =
                [
                    new BlockClipboardBlock
                    {
                        Id = rootId, ContentTypeId = unrestricted.Id, Published = true,
                        Values = { [childrenProp.Id] = new BlockListValue([new BlockListEntry(childId)]).ToJson() }
                    },
                    new BlockClipboardBlock { Id = childId, ContentTypeId = badTypeId, Published = true }
                ]
            };

            AssertRefused(await PasteAsync(entry, anySettings),
                "A block inside 'Container' is of a type deleted after it was copied.");
        }

        // Composition or folder at root is also refused
        var compRootId = Guid.NewGuid();
        var compRoot = new BlockClipboardEntry
        {
            BlockId = compRootId, ContentTypeId = composition.Id, Label = "Comp",
            Blocks = [new BlockClipboardBlock { Id = compRootId, ContentTypeId = composition.Id, Published = true }]
        };
        AssertRefused(await PasteAsync(compRoot, string.Empty),
            "The block type of 'Comp' was deleted after it was copied.");
    }

    [Fact]
    public async Task Paste_refuses_cycles_shared_children_and_dangling_references()
    {
        var nest = await _build.TypeAsync("nest", isElementType: true,
            properties: [ContentBuilder.BlockList("children")]);
        var childrenProp = (await _build.StoredTypeAsync(nest.Id)).ContentProperties.Single(p => p.Alias == "children");
        var nestSettings = JsonSerializer.Serialize(new { AllowedElementTypeIds = new[] { nest.Id } });

        // (a) Self-reference: A -> A
        var selfId = Guid.NewGuid();
        var selfEntry = new BlockClipboardEntry
        {
            BlockId = selfId, ContentTypeId = nest.Id, Label = "Self",
            Blocks =
            [
                new BlockClipboardBlock
                {
                    Id = selfId, ContentTypeId = nest.Id, Published = true,
                    Values = { [childrenProp.Id] = new BlockListValue([new BlockListEntry(selfId)]).ToJson() }
                }
            ]
        };
        AssertRefused(await PasteAsync(selfEntry, nestSettings),
            "The copy of 'Self' can't be read. Copy the block again.");

        // (b) 2-node cycle: A -> B -> A
        var aId = Guid.NewGuid();
        var bId = Guid.NewGuid();
        var cycleEntry = new BlockClipboardEntry
        {
            BlockId = aId, ContentTypeId = nest.Id, Label = "Cycle",
            Blocks =
            [
                new BlockClipboardBlock
                {
                    Id = aId, ContentTypeId = nest.Id, Published = true,
                    Values = { [childrenProp.Id] = new BlockListValue([new BlockListEntry(bId)]).ToJson() }
                },
                new BlockClipboardBlock
                {
                    Id = bId, ContentTypeId = nest.Id, Published = true,
                    Values = { [childrenProp.Id] = new BlockListValue([new BlockListEntry(aId)]).ToJson() }
                }
            ]
        };
        AssertRefused(await PasteAsync(cycleEntry, nestSettings),
            "The copy of 'Cycle' can't be read. Copy the block again.");

        // (c) Two siblings referencing the same child C
        var rootId = Guid.NewGuid();
        var sib1Id = Guid.NewGuid();
        var sib2Id = Guid.NewGuid();
        var sharedId = Guid.NewGuid();
        var sharedEntry = new BlockClipboardEntry
        {
            BlockId = rootId, ContentTypeId = nest.Id, Label = "Shared",
            Blocks =
            [
                new BlockClipboardBlock
                {
                    Id = rootId, ContentTypeId = nest.Id, Published = true,
                    Values = { [childrenProp.Id] = new BlockListValue([new BlockListEntry(sib1Id), new BlockListEntry(sib2Id)]).ToJson() }
                },
                new BlockClipboardBlock
                {
                    Id = sib1Id, ContentTypeId = nest.Id, Published = true,
                    Values = { [childrenProp.Id] = new BlockListValue([new BlockListEntry(sharedId)]).ToJson() }
                },
                new BlockClipboardBlock
                {
                    Id = sib2Id, ContentTypeId = nest.Id, Published = true,
                    Values = { [childrenProp.Id] = new BlockListValue([new BlockListEntry(sharedId)]).ToJson() }
                },
                new BlockClipboardBlock { Id = sharedId, ContentTypeId = _item.Id, Published = true }
            ]
        };
        AssertRefused(await PasteAsync(sharedEntry, nestSettings),
            "The copy of 'Shared' can't be read. Copy the block again.");

        // (d) Dangling / foreign block ID owned by another page
        var (_, foreignSection, _) = await CreateSectionPageAsync();
        var foreignRootId = Guid.NewGuid();
        var foreignEntry = new BlockClipboardEntry
        {
            BlockId = foreignRootId, ContentTypeId = nest.Id, Label = "Foreign",
            Blocks =
            [
                new BlockClipboardBlock
                {
                    Id = foreignRootId, ContentTypeId = nest.Id, Published = true,
                    Values = { [childrenProp.Id] = new BlockListValue([new BlockListEntry(foreignSection.Id)]).ToJson() }
                }
            ]
        };
        AssertRefused(await PasteAsync(foreignEntry, nestSettings),
            "The copy of 'Foreign' can't be read. Copy the block again.");

        // (e) Root's own settings row reused inside a nested list
        var withSettings = JsonSerializer.Serialize(new
        {
            Blocks = new[] { new { ElementTypeId = nest.Id, SettingsElementTypeId = (Guid?)_heroSettings.Id } }
        });
        var sRootId = Guid.NewGuid();
        var sSettingsId = Guid.NewGuid();
        var reusedSettingsEntry = new BlockClipboardEntry
        {
            BlockId = sRootId, SettingsId = sSettingsId, ContentTypeId = nest.Id, Label = "ReusedSettings",
            Blocks =
            [
                new BlockClipboardBlock
                {
                    Id = sRootId, ContentTypeId = nest.Id, Published = true,
                    Values = { [childrenProp.Id] = new BlockListValue([new BlockListEntry(sSettingsId)]).ToJson() }
                },
                new BlockClipboardBlock { Id = sSettingsId, ContentTypeId = _heroSettings.Id, Published = true }
            ]
        };
        AssertRefused(await PasteAsync(reusedSettingsEntry, withSettings),
            "The copy of 'ReusedSettings' can't be read. Copy the block again.");
    }

    [Fact]
    public async Task Paste_enforces_depth_and_block_count_bounds_during_traversal()
    {
        var nest = await _build.TypeAsync("deepNest", isElementType: true,
            properties: [ContentBuilder.BlockList("children")]);
        var childrenProp = (await _build.StoredTypeAsync(nest.Id)).ContentProperties.Single(p => p.Alias == "children");
        var nestSettings = JsonSerializer.Serialize(new { AllowedElementTypeIds = new[] { nest.Id } });

        // Level > MaxDepth refused immediately
        var leafId = Guid.NewGuid();
        var leaf = new BlockClipboardEntry
        {
            BlockId = leafId, ContentTypeId = nest.Id, Label = "Leaf",
            Blocks = [new BlockClipboardBlock { Id = leafId, ContentTypeId = nest.Id, Published = true }]
        };
        AssertRefused(await PasteAsync(leaf, nestSettings, level: BlockLimits.MaxDepth + 1),
            $"Blocks can't be nested deeper than {BlockLimits.MaxDepth} levels.");

        // 200-level deep chain aborts cleanly at MaxDepth without walking all 200 levels
        var chainIds = Enumerable.Range(0, 200).Select(_ => Guid.NewGuid()).ToList();
        var deepChain = new BlockClipboardEntry
        {
            BlockId = chainIds[0], ContentTypeId = nest.Id, Label = "Deep",
            Blocks = chainIds.Select((id, idx) => new BlockClipboardBlock
            {
                Id = id, ContentTypeId = nest.Id, Published = true,
                Values = idx + 1 < chainIds.Count
                    ? new Dictionary<Guid, string>
                    {
                        [childrenProp.Id] = new BlockListValue([new BlockListEntry(chainIds[idx + 1])]).ToJson()
                    }
                    : []
            }).ToList()
        };
        AssertRefused(await PasteAsync(deepChain, nestSettings, level: 1),
            $"Blocks can't be nested deeper than {BlockLimits.MaxDepth} levels.");

        // 10,000 unreachable garbage rows refused fast up front with content_tooManyBlocks
        var garbageRootId = Guid.NewGuid();
        var garbage = new BlockClipboardEntry
        {
            BlockId = garbageRootId, ContentTypeId = nest.Id, Label = "Garbage",
            Blocks =
            [
                new BlockClipboardBlock { Id = garbageRootId, ContentTypeId = nest.Id, Published = true },
                .. Enumerable.Range(0, 10_000).Select(_ => new BlockClipboardBlock
                {
                    Id = Guid.NewGuid(), ContentTypeId = Guid.NewGuid(), Published = true
                })
            ]
        };
        var refusedGarbage = await PasteAsync(garbage, nestSettings);
        Assert.False(refusedGarbage.Success);
        Assert.StartsWith("This page has more blocks than can be saved",
            Assert.Single(refusedGarbage.Messages, m => m.MessageType == ResultMessageType.Error).Message);
    }

    [Fact]
    public async Task Paste_enforces_nested_min_blocks_when_property_is_absent_or_malformed()
    {
        var requiredItems = ContentBuilder.BlockList("items", _item.Id);
        requiredItems.Settings = JsonSerializer.Serialize(new
        {
            AllowedElementTypeIds = new[] { _item.Id }, MinBlocks = 1
        });
        var minSection = await _build.TypeAsync("minSection", isElementType: true,
            properties: [ContentBuilder.TextBox("heading"), requiredItems]);
        var itemsProp = (await _build.StoredTypeAsync(minSection.Id)).ContentProperties.Single(p => p.Alias == "items");
        var allowMinSection = JsonSerializer.Serialize(new { AllowedElementTypeIds = new[] { minSection.Id } });

        // Absent property key in row.Values
        var absentId = Guid.NewGuid();
        var absentEntry = new BlockClipboardEntry
        {
            BlockId = absentId, ContentTypeId = minSection.Id, Label = "MinSec",
            Blocks = [new BlockClipboardBlock { Id = absentId, ContentTypeId = minSection.Id, Name = "MinSec", Published = true }]
        };
        AssertRefused(await PasteAsync(absentEntry, allowMinSection),
            "MinSec › items: This list needs at least 1 block. Add 1 more.");

        // Malformed non-empty value on Block List property
        var malformedId = Guid.NewGuid();
        var malformedEntry = new BlockClipboardEntry
        {
            BlockId = malformedId, ContentTypeId = minSection.Id, Label = "MinSec",
            Blocks =
            [
                new BlockClipboardBlock
                {
                    Id = malformedId, ContentTypeId = minSection.Id, Name = "MinSec", Published = true,
                    Values = { [itemsProp.Id] = "{}" }
                }
            ]
        };
        AssertRefused(await PasteAsync(malformedEntry, allowMinSection),
            "MinSec › items: This list needs at least 1 block. Add 1 more.");
    }

    [Fact]
    public async Task Paste_counts_unsaved_page_blocks_and_new_pages_against_block_limit()
    {
        var itemsProperty = (await _build.StoredTypeAsync(_section.Id)).ContentProperties.Single(p => p.Alias == "items");

        BlockClipboardEntry BuildSectionCopy(int itemCount)
        {
            var secId = Guid.NewGuid();
            var ids = Enumerable.Range(0, itemCount).Select(_ => Guid.NewGuid()).ToList();
            return new BlockClipboardEntry
            {
                BlockId = secId, ContentTypeId = _section.Id, Label = "Big",
                Blocks =
                [
                    new BlockClipboardBlock
                    {
                        Id = secId, ContentTypeId = _section.Id, Name = "Big", Published = true,
                        Values = { [itemsProperty.Id] = new BlockListValue(ids.Select(id => new BlockListEntry(id))).ToJson() }
                    },
                    .. ids.Select(id => new BlockClipboardBlock { Id = id, ContentTypeId = _item.Id, Published = true })
                ]
            };
        }

        // Build 3,000 unsaved blocks (1 section + 2,999 items) held on a page
        var unsavedItems = Enumerable.Range(0, 2999).Select(_ => new ContentItem
        {
            ContentTypeId = _item.Id, ContentTypeAlias = _item.Alias, IsNestedContent = true, Published = true
        }).ToList();
        var unsavedSection = new ContentItem
        {
            ContentTypeId = _section.Id, ContentTypeAlias = _section.Alias, IsNestedContent = true, Published = true,
            PropertyData =
            [
                new ContentPropertyValue
                {
                    Alias = "items", ContentTypePropertyId = itemsProperty.Id,
                    Value = new BlockListValue(unsavedItems.Select(i => new BlockListEntry(i.Id))).ToJson()
                }
            ]
        };
        foreach (var item in unsavedItems)
        {
            item.RelatedContentId = unsavedSection.Id;
        }

        // (a) Saved page with 0 DB blocks, but unsaved page draft in Drafts holds 3,000 blocks
        var savedPage = await NewPageAsync(_page);
        await _build.SaveTreeOkAsync(savedPage);
        var editedPage = await _build.LoadAsync(savedPage.Id);
        ContentBuilder.SetValue(editedPage, "blocks", new BlockListValue([new BlockListEntry(unsavedSection.Id)]).ToJson());
        List<ContentItem> savedPageDrafts = [editedPage, unsavedSection, .. unsavedItems];

        var copy2001 = BuildSectionCopy(2000); // 1 section + 2,000 items = 2,001 blocks -> 3,000 + 2,001 = 5,001 > 5,000
        var refusedSaved = await PasteAsync(copy2001, _pageListSettings, ownerId: savedPage.Id, drafts: savedPageDrafts);
        Assert.False(refusedSaved.Success);
        Assert.StartsWith("This page has more blocks than can be saved",
            Assert.Single(refusedSaved.Messages, m => m.MessageType == ResultMessageType.Error).Message);

        // (b) Brand-new unsaved page (not in DB) passed in Drafts holds 3,000 blocks
        var newPage = await NewPageAsync(_page, new BlockListEntry(unsavedSection.Id));
        List<ContentItem> newPageDrafts = [newPage, unsavedSection, .. unsavedItems];
        var refusedNew = await PasteAsync(copy2001, _pageListSettings, ownerId: newPage.Id, drafts: newPageDrafts);
        Assert.False(refusedNew.Success);
        Assert.StartsWith("This page has more blocks than can be saved",
            Assert.Single(refusedNew.Messages, m => m.MessageType == ResultMessageType.Error).Message);

        // (c) Brand-new unsaved page passed via RootContent (with OwnerId = null) holds 3,000 blocks
        List<ContentItem> blockOnlyDrafts = [unsavedSection, .. unsavedItems];
        var refusedRoot = await PasteAsync(copy2001, _pageListSettings, ownerId: null, drafts: blockOnlyDrafts,
            rootContent: newPage);
        Assert.False(refusedRoot.Success);
        Assert.StartsWith("This page has more blocks than can be saved",
            Assert.Single(refusedRoot.Messages, m => m.MessageType == ResultMessageType.Error).Message);

        // (d) Exactly 5,000 blocks total (3,000 existing + 2,000 pasted) succeeds
        var copy2000 = BuildSectionCopy(1999);
        var fits = await PasteAsync(copy2000, _pageListSettings, ownerId: null, drafts: blockOnlyDrafts,
            rootContent: newPage);
        Assert.True(fits.Success, TestSite.Describe(fits.Messages));
    }

    [Fact]
    public async Task BlockClipboardService_can_be_decorated_via_DI()
    {
        var (_, section, _) = await CreateSectionPageAsync();
        using var scope = _site.CreateScope();
        var inner = ActivatorUtilities.CreateInstance<BlockClipboardService>(scope.ServiceProvider);
        var decorator = new RecordingBlockClipboardDecorator(inner);

        var copyResult = await decorator.CopyBlockAsync(new CopyBlockParameters
        {
            Block = await _build.LoadAsync(section.Id), Label = "Decorated"
        }, Ct);
        Assert.True(copyResult.Success, TestSite.Describe(copyResult.Messages));
        Assert.Equal(1, decorator.CopyCalls);

        var pasteResult = await decorator.PasteBlockAsync(new PasteBlockParameters
        {
            Entry = copyResult.Entity!, ListSettings = _pageListSettings, ListName = "blocks"
        }, Ct);
        Assert.True(pasteResult.Success, TestSite.Describe(pasteResult.Messages));
        Assert.Equal(1, decorator.PasteCalls);
    }

    private sealed class RecordingBlockClipboardDecorator(BlockClipboardService inner) : IBlockClipboardService
    {
        public int CopyCalls { get; private set; }
        public int PasteCalls { get; private set; }

        public Task<HandlerResult<BlockClipboardEntry>> CopyBlockAsync(CopyBlockParameters parameters,
            CancellationToken cancellationToken = default)
        {
            CopyCalls++;
            return inner.CopyBlockAsync(parameters, cancellationToken);
        }

        public Task<HandlerResult<PastedBlock>> PasteBlockAsync(PasteBlockParameters parameters,
            CancellationToken cancellationToken = default)
        {
            PasteCalls++;
            return inner.PasteBlockAsync(parameters, cancellationToken);
        }
    }

    // ---- helpers ----

    /// <summary>A published page with one section block that holds two items.</summary>
    private async Task<(ContentItem Page, ContentItem Section, ContentItem[] Items)> CreateSectionPageAsync()
    {
        var first = await _build.NewAsync(_item, "First", ("question", "Is the studio step-free?"));
        var second = await _build.NewAsync(_item, "Second", ("question", "Can I bring a brief?"));
        var section = await _build.NewAsync(_section, "Section", ("heading", "Before you visit"),
            ("items", ContentBuilder.Ids(first, second)));
        var page = await NewPageAsync(_page, new BlockListEntry(section.Id));
        await _build.SaveTreeOkAsync(page, section, first, second);
        return (page, section, [first, second]);
    }

    private Task<ContentItem> NewPageAsync(ContentType type, params BlockListEntry[] entries) =>
        _build.NewAsync(type, "Page " + Guid.NewGuid().ToString("N")[..6], ("blocks", new BlockListValue(entries).ToJson()));

    private async Task<BlockClipboardEntry> CopyOkAsync(CopyBlockParameters parameters)
    {
        using var scope = _site.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<IBlockClipboardService>().CopyBlockAsync(parameters, Ct);
        Assert.True(result.Success, TestSite.Describe(result.Messages));
        return result.Entity!;
    }

    private async Task<HandlerResult<PastedBlock>> PasteAsync(BlockClipboardEntry entry, string listSettings,
        int listCount = 0, int level = 1, Guid? ownerId = null, string listName = "blocks",
        IReadOnlyCollection<ContentItem>? drafts = null, ContentItem? rootContent = null)
    {
        using var scope = _site.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IBlockClipboardService>().PasteBlockAsync(
            new PasteBlockParameters
            {
                Entry = entry, ListSettings = listSettings, ListCount = listCount, Level = level, OwnerId = ownerId,
                ListName = listName, Drafts = drafts ?? [], RootContent = rootContent
            }, Ct);
    }

    private static void AssertRefused(HandlerResult<PastedBlock> result, string message)
    {
        Assert.False(result.Success);
        Assert.Null(result.Entity);
        Assert.Equal(message, Assert.Single(result.Messages, m => m.MessageType == ResultMessageType.Error).Message);
    }

    private static string? Value(ContentItem content, string alias) =>
        content.PropertyData.SingleOrDefault(p => p.Alias == alias)?.Value;

    private static List<Guid> Ids(IEnumerable<ContentItem> items) => items.Select(i => i.Id).ToList();

    private Task<string?> StoredValueAsync(Guid contentId, string alias) =>
        _site.QueryDatabaseAsync(db => db.ContentPropertyValues.AsNoTracking()
            .Where(x => x.ContentId == contentId && x.Alias == alias).Select(x => x.Value).SingleOrDefaultAsync(Ct));
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class BlockClipboardTestsOnPostgreSql : BlockClipboardTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class BlockClipboardTestsOnSqlServer : BlockClipboardTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
