using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Content.Services;
using ZauberCMS.Core.Tests.Infrastructure;
using ContentItem = ZauberCMS.Core.Content.Models.Content;
using MediaItem = ZauberCMS.Core.Media.Models.Media;
using PropertyType = ZauberCMS.Core.Shared.Models.PropertyType;

namespace ZauberCMS.Core.Tests.Content;

/// <summary>
/// ZP-025 (Roadmap D212–D214): an element type's block label template. Stored on the type (all three databases),
/// carried by an export and an import, and written by <see cref="IBlockLabelService"/>: aliases in double braces
/// become their values as plain text (through a discovered formatter per editor, a site's winning over ZauberCMS's),
/// <c>{{$index}}</c> and <c>{{$position}}</c> the block's place, and a template whose values are all empty gives
/// nothing, so the block keeps its name.
/// </summary>
public class BlockLabelTests : IAsyncLifetime
{
    protected virtual string DatabaseProvider => TestSite.SqliteProvider;

    private TestSite _site = null!;

    public async ValueTask InitializeAsync() =>
        _site = await TestSite.CreateAsync(databaseProvider: DatabaseProvider);

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<T> With<TService, T>(Func<TService, Task<T>> call) where TService : notnull
    {
        using var scope = _site.CreateScope();
        return await call(scope.ServiceProvider.GetRequiredService<TService>());
    }

    private async Task<ContentType> SaveTypeAsync(ContentType type)
    {
        var result = await With<IContentService, Core.Shared.Models.HandlerResult<ContentType>>(s =>
            s.SaveContentTypeAsync(new SaveContentTypeParameters { ContentType = type }, Ct));
        Assert.True(result.Success, TestSite.Describe(result.Messages));
        return result.Entity!;
    }

    private static PropertyType Property(string alias, string editorAlias) =>
        new() { Alias = alias, Name = alias, ComponentAlias = editorAlias };

    private static ContentItem Block(ContentType type, params (string Alias, string? Value)[] values) => new()
    {
        Name = "Block one",
        ContentTypeId = type.Id,
        IsNestedContent = true,
        PropertyData = values.Select(v => new ContentPropertyValue
        {
            Alias = v.Alias,
            Value = v.Value ?? string.Empty,
            ContentTypePropertyId = (type.ContentProperties.FirstOrDefault(p => p.Alias == v.Alias)?.Id) ?? Guid.NewGuid()
        }).ToList()
    };

    private Task<string?> LabelAsync(ContentType type, ContentItem block, int index = 0) =>
        With<IBlockLabelService, string?>(s => s.GetBlockLabelAsync(new GetBlockLabelParameters
        {
            Block = block, ElementType = type, Index = index
        }, Ct));

    [Fact]
    public async Task ZP025_the_label_template_is_stored_on_the_element_type_and_changed_by_a_save()
    {
        var type = await SaveTypeAsync(new ContentType
        {
            Name = "FAQ item", Alias = "faqItem", IsElementType = true, BlockLabel = "{{question}}"
        });

        var stored = await With<IContentService, ContentType?>(s =>
            s.GetContentTypeAsync(new GetContentTypeParameters { Id = type.Id }, Ct));
        Assert.Equal("{{question}}", stored!.BlockLabel);

        // An update goes through MapTo, which copies the template
        stored.BlockLabel = "Q: {{question}}";
        await SaveTypeAsync(stored);
        var updated = await With<IContentService, ContentType?>(s =>
            s.GetContentTypeAsync(new GetContentTypeParameters { Id = type.Id }, Ct));
        Assert.Equal("Q: {{question}}", updated!.BlockLabel);
    }

    [Fact]
    public async Task ZP025_an_export_carries_the_template_and_a_package_made_before_it_keeps_the_types_own()
    {
        var type = await SaveTypeAsync(new ContentType
        {
            Name = "FAQ item", Alias = "faqItem", IsElementType = true, BlockLabel = "{{question}}"
        });

        var json = await With<IContentService, string?>(s => s.ExportContentTypeAsync("faqItem", false, Ct));
        Assert.Contains("\"BlockLabel\":\"{{question}}\"", json!.Replace(" ", string.Empty, StringComparison.Ordinal));

        // A package from before block labels has no BlockLabel at all: the existing template stays
        var older = json.Replace("\"BlockLabel\"", "\"SomethingElse\"", StringComparison.Ordinal);
        var imported = await With<IContentService, Core.Shared.Models.HandlerResult<ContentType>>(s =>
            s.ImportContentTypeAsync(new ImportContentTypeParameters { Json = older, UpdateExisting = true }, Ct));
        Assert.True(imported.Success, TestSite.Describe(imported.Messages));
        var kept = await With<IContentService, ContentType?>(s =>
            s.GetContentTypeAsync(new GetContentTypeParameters { Id = type.Id }, Ct));
        Assert.Equal("{{question}}", kept!.BlockLabel);

        // One that says "none" (empty) clears it
        var cleared = json.Replace("\"BlockLabel\": \"{{question}}\"", "\"BlockLabel\": \"\"", StringComparison.Ordinal)
            .Replace("\"BlockLabel\":\"{{question}}\"", "\"BlockLabel\":\"\"", StringComparison.Ordinal);
        Assert.True((await With<IContentService, Core.Shared.Models.HandlerResult<ContentType>>(s =>
            s.ImportContentTypeAsync(new ImportContentTypeParameters { Json = cleared, UpdateExisting = true }, Ct))).Success);
        var none = await With<IContentService, ContentType?>(s =>
            s.GetContentTypeAsync(new GetContentTypeParameters { Id = type.Id }, Ct));
        Assert.Null(none!.BlockLabel);
    }

    [Fact]
    public async Task ZP025_aliases_become_their_values_as_text_and_index_and_position_the_blocks_place()
    {
        var type = new ContentType
        {
            Name = "FAQ item", IsElementType = true,
            BlockLabel = "#{{$position}} ({{ $index }}): {{ Question }} - {{answer}}{{nothing}}",
            ContentProperties = [Property("question", "ZauberCMS.Textbox"), Property("answer", "ZauberCMS.RichTextEditor")]
        };
        var block = Block(type, ("question", "Opening   hours?"),
            ("answer", "<p>We are <strong>open</strong> &amp; ready</p><script>alert(1)</script>"));

        Assert.Equal("#3 (2): Opening hours? - We are open & ready", await LabelAsync(type, block, index: 2));
    }

    [Fact]
    public async Task ZP025_no_template_or_a_template_whose_values_are_all_empty_gives_no_label()
    {
        var type = new ContentType
        {
            Name = "FAQ item", IsElementType = true, BlockLabel = "Question: {{question}}",
            ContentProperties = [Property("question", "ZauberCMS.Textbox")]
        };

        Assert.Null(await LabelAsync(type, Block(type, ("question", "  "))));
        Assert.Null(await LabelAsync(type, Block(type)));
        type.BlockLabel = " ";
        Assert.Null(await LabelAsync(type, Block(type, ("question", "Opening hours?"))));

        // Words with no alias are a label of their own
        type.BlockLabel = "Opening times";
        Assert.Equal("Opening times", await LabelAsync(type, Block(type)));
    }

    [Fact]
    public async Task ZP025_a_long_value_is_cut_at_a_word_and_a_json_list_shows_its_words_not_its_ids()
    {
        var type = new ContentType
        {
            Name = "Card", IsElementType = true, BlockLabel = "{{body}}",
            ContentProperties = [Property("body", "ZauberCMS.TextArea"), Property("colours", "ZauberCMS.CheckboxList")]
        };
        var label = await LabelAsync(type, Block(type, ("body", string.Join(' ', Enumerable.Repeat("word", 80)))));
        Assert.True(label!.Length <= BlockLabelText.MaxLength + 1, label);
        Assert.EndsWith("word…", label);

        type.BlockLabel = "{{colours}}";
        Assert.Equal("Red, Blue", await LabelAsync(type,
            Block(type, ("colours", $"[\"Red\",\"{Guid.NewGuid()}\",\"Blue\",{{\"x\":1}}]"))));
    }

    [Fact]
    public async Task ZP025_picked_pages_and_media_are_named_and_a_date_is_written_in_the_admins_culture()
    {
        var pageType = await SaveTypeAsync(new ContentType { Name = "Page", Alias = "labelPage", AllowAtRoot = true });
        var save = await With<IContentService, Core.Shared.Models.HandlerResult<ContentItem>>(s =>
            s.SaveContentAsync(new SaveContentParameters
            {
                Content = new ContentItem { Name = "Contact us", ContentTypeId = pageType.Id, Published = true }
            }, Ct));
        Assert.True(save.Success, TestSite.Describe(save.Messages));
        var media = new MediaItem { Name = "Logo", Url = "/media/logo.png" };
        await _site.QueryDatabaseAsync(async db =>
        {
            db.Medias.Add(media);
            return await db.SaveChangesAsync(Ct);
        });

        // ZauberCMS's media picker formatter, on its own: the site's formatter in this assembly replaces it below
        using (var scope = _site.CreateScope())
        {
            var mediaFormatter = ActivatorUtilities.CreateInstance<MediaPickerBlockLabelFormatter>(scope.ServiceProvider);
            Assert.Equal("Logo", await mediaFormatter.FormatAsync(new BlockLabelValueContext
            {
                Value = $"[\"{media.Id}\",\"{Guid.NewGuid()}\"]",
                Property = Property("image", "ZauberCMS.MediaPicker"),
                Block = new ContentItem()
            }, Ct));
        }

        var type = new ContentType
        {
            Name = "Link", IsElementType = true, BlockLabel = "{{page}} / {{image}} / {{when}}",
            ContentProperties =
            [
                Property("page", "ZauberCMS.ContentPicker"), Property("image", "ZauberCMS.MediaPicker"),
                Property("when", "ZauberCMS.DatePicker")
            ]
        };
        var block = Block(type, ("page", $"[\"{save.Entity!.Id}\"]"), ("image", $"[\"{media.Id}\"]"),
            ("when", "2026-11-28T00:00:00"));

        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-GB");
        try
        {
            // The site's media picker formatter (this test assembly) wins over ZauberCMS's
            Assert.Equal("Contact us / 1 media item / 28/11/2026", await LabelAsync(type, block));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public async Task ZP025_a_property_of_a_composition_is_found_and_written_by_its_editors_formatter()
    {
        var composition = await SaveTypeAsync(new ContentType
        {
            Name = "Dated", Alias = "dated", IsComposition = true,
            ContentProperties = [Property("when", "ZauberCMS.DatePicker")]
        });
        var type = new ContentType
        {
            Name = "Event", IsElementType = true, BlockLabel = "{{when}}", CompositionIds = [composition.Id]
        };
        var block = Block(type, ("when", "2026-11-28T00:00:00"));
        block.PropertyData[0].ContentTypePropertyId = composition.ContentProperties[0].Id;

        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-GB");
        try
        {
            Assert.Equal("28/11/2026", await LabelAsync(type, block));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public async Task ZP025_a_sites_formatter_is_discovered_and_one_that_throws_shows_the_value()
    {
        var type = new ContentType
        {
            Name = "Card", IsElementType = true, BlockLabel = "{{code}} {{title}} {{broken}}",
            ContentProperties =
            [
                Property("code", ShoutingFormatter.Alias), Property("title", "ZauberCMS.Numeric"),
                Property("broken", ThrowingFormatter.Alias)
            ]
        };

        var label = await LabelAsync(type, Block(type, ("code", "abc"), ("title", "42"), ("broken", "<i>kept</i>")));

        // The site's own formatters (this test assembly) are used, and markup they write is shown as text
        Assert.Equal("ABC <number>42</number> kept", label);
    }

    [Fact]
    public void ZP025_plain_text_removes_markup_and_hidden_characters()
    {
        Assert.Equal("a < b and c", BlockLabelText.PlainText("a < b\u200Band\r\n\tc"));
        Assert.Equal("Title", BlockLabelText.PlainText("<style>p{}</style><h2 class=\"x\">Title</h2>"));
        Assert.Equal("[draft] Title", BlockLabelText.FromValue("[draft] Title"));
        Assert.Equal(string.Empty, BlockLabelText.FromValue(Guid.NewGuid().ToString()));
        Assert.Equal(string.Empty, BlockLabelText.FromValue("{\"lat\":1,\"lng\":2}"));
        Assert.Equal("1, true", BlockLabelText.FromValue("[1, true, null, [\"x\"]]"));

        // A "<" that starts no tag stays (a textbox's value is text)
        Assert.Equal("x < 5 and y > 3, A <-> B", BlockLabelText.PlainText("x < 5 and y > 3, A <-> B"));
        // A soft hyphen and a direction control are dropped without a space; a zero-width joiner stays
        var softHyphen = ((char)0x00AD).ToString();
        var rightToLeftOverride = ((char)0x202E).ToString();
        var joiner = ((char)0x200C).ToString();
        Assert.Equal("Donaudampf abc", BlockLabelText.PlainText("Donau" + softHyphen + "dampf " + rightToLeftOverride + "abc"));
        Assert.Equal("Donaudampf", BlockLabelText.PlainText("Donau&shy;dampf"));
        Assert.Equal("mi" + joiner + "xa", BlockLabelText.PlainText("mi" + joiner + "xa"));
        // A cut never splits a character outside the basic plane (an emoji is two UTF-16 units)
        var emoji = char.ConvertFromUtf32(0x1F600);
        var cut = BlockLabelText.Normalise(new string('a', 9) + emoji + "bbb", maxLength: 10);
        Assert.Equal(new string('a', 9) + "…", cut);
    }

    [Fact]
    public async Task ZP025_a_time_only_picker_shows_its_time_and_a_renamed_alias_still_finds_its_values()
    {
        var starts = Property("starts", "ZauberCMS.DatePicker");
        starts.Settings = "{\"ShowTimeOnly\":true}";
        var type = new ContentType
        {
            Name = "Slot", IsElementType = true, BlockLabel = "{{starts}}", ContentProperties = [starts]
        };
        // Saved under the property's old alias: the value is found by the property's id
        var block = Block(type, ("starts", "2026-11-28T14:30:00"));
        block.PropertyData[0].Alias = "startTime";

        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-GB");
        try
        {
            Assert.Equal("14:30", await LabelAsync(type, block));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}

/// <summary>A formatter that cannot be built (its service is not registered): it is logged and left out, and every
/// other formatter still works (every test here runs with it discovered).</summary>
public class UnbuildableFormatter(UnbuildableFormatter.NotRegistered service) : IBlockLabelValueFormatter
{
    public sealed class NotRegistered;

    public string EditorAlias => ShoutingFormatter.Alias + service.GetHashCode();

    public Task<string?> FormatAsync(BlockLabelValueContext context, CancellationToken cancellationToken = default) =>
        Task.FromResult<string?>("never");
}

/// <summary>A site's formatter for an editor of its own.</summary>
public class ShoutingFormatter : IBlockLabelValueFormatter
{
    public const string Alias = "Tests.Shouting";
    public string EditorAlias => Alias;

    public Task<string?> FormatAsync(BlockLabelValueContext context, CancellationToken cancellationToken = default) =>
        Task.FromResult(context.Value?.ToUpperInvariant());
}

/// <summary>A site's formatter for an editor ZauberCMS ships but writes no label text for.</summary>
public class SiteNumericFormatter : IBlockLabelValueFormatter
{
    public string EditorAlias => "ZauberCMS.Numeric";

    public Task<string?> FormatAsync(BlockLabelValueContext context, CancellationToken cancellationToken = default) =>
        Task.FromResult<string?>($"<number>{context.Value}</number>");
}

/// <summary>A site's formatter for an editor ZauberCMS has a formatter for: the site's wins.</summary>
public class SiteMediaPickerFormatter : IBlockLabelValueFormatter
{
    public string EditorAlias => "ZauberCMS.MediaPicker";

    public Task<string?> FormatAsync(BlockLabelValueContext context, CancellationToken cancellationToken = default) =>
        Task.FromResult<string?>($"{Core.Extensions.PickerValueExtensions.ToPickerIds(context.Value).Count} media item");
}

/// <summary>A formatter that fails: the label shows the value as the default would.</summary>
public class ThrowingFormatter : IBlockLabelValueFormatter
{
    public const string Alias = "Tests.Throwing";
    public string EditorAlias => Alias;

    public Task<string?> FormatAsync(BlockLabelValueContext context, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("The formatter failed");
}

/// <summary>The same tests on a real PostgreSQL (Roadmap D15); skipped without Docker.</summary>
public class BlockLabelTestsOnPostgreSql : BlockLabelTests
{
    protected override string DatabaseProvider => TestSite.PostgreSqlProvider;
}

/// <summary>The same tests on SQL Server; skipped without <c>ZAUBER_TEST_SQLSERVER</c>.</summary>
public class BlockLabelTestsOnSqlServer : BlockLabelTests
{
    protected override string DatabaseProvider => TestSite.SqlServerProvider;
}
