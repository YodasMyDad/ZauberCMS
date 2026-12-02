using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Content.Validation;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Membership.Validation;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Validation;
using ZauberCMS.Core.Tests.Infrastructure;

namespace ZauberCMS.Core.Tests.Shared;

/// <summary>
/// A property's validation as Umbraco's property "Validation" has it (Roadmap D270, ZP-070): required with a message of
/// its own, a regular expression with a message of its own, checked by the page's and the user's validators; a
/// pattern .NET cannot read is refused when the content type or role is saved.
/// </summary>
public class PropertyPatternTests : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private TestSite _site = null!;

    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync();

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Theory]
    [InlineData(null, "anything", PatternMatch.NotChecked)]
    [InlineData("", "anything", PatternMatch.NotChecked)]
    [InlineData("^[0-9]+$", "", PatternMatch.NotChecked)]
    [InlineData("^[0-9]+$", "   ", PatternMatch.NotChecked)]
    [InlineData("^[0-9]+$", "123", PatternMatch.Matches)]
    [InlineData("^[0-9]+$", "12a", PatternMatch.DoesNotMatch)]
    // As Regex.IsMatch and Umbraco's own check: anywhere in the value unless the pattern is anchored
    [InlineData("[0-9]+", "abc 12", PatternMatch.Matches)]
    [InlineData("[", "abc", PatternMatch.InvalidPattern)]
    public void A_value_is_matched_as_Regex_IsMatch_matches_it_and_an_empty_one_is_not_checked(string? pattern,
        string value, PatternMatch expected)
    {
        Assert.Equal(expected, PropertyPatterns.Match(pattern, value));
    }

    [Theory]
    [InlineData(PropertyPatterns.EmailAddress, "someone@example.com", true)]
    [InlineData(PropertyPatterns.EmailAddress, "first.last+tag@mail.example.co.uk", true)]
    [InlineData(PropertyPatterns.EmailAddress, "not an email someone@example.com", false)]
    [InlineData(PropertyPatterns.EmailAddress, "someone@", false)]
    [InlineData(PropertyPatterns.Number, "2026", true)]
    [InlineData(PropertyPatterns.Number, "-1", false)]
    [InlineData(PropertyPatterns.Number, "1.5", false)]
    [InlineData(PropertyPatterns.Url, "https://example.com", true)]
    [InlineData(PropertyPatterns.Url, "http://www.example.com/path?q=1", true)]
    [InlineData(PropertyPatterns.Url, "https://example.com:8080/path", true)]
    [InlineData(PropertyPatterns.Url, "https://bücher.example/", true)]
    [InlineData(PropertyPatterns.Url, "ftp://example.com", false)]
    [InlineData(PropertyPatterns.Url, "https://localhost", false)]
    [InlineData(PropertyPatterns.Url, "see https://example.com", false)]
    public void The_presets_match_the_whole_value(string pattern, string value, bool matches)
    {
        Assert.True(PropertyPatterns.IsValidPattern(pattern, out _));
        Assert.Equal(matches ? PatternMatch.Matches : PatternMatch.DoesNotMatch, PropertyPatterns.Match(pattern, value));
    }

    [Fact]
    public void A_pattern_that_backtracks_without_end_times_out_instead_of_holding_up_the_save()
    {
        // Exponential on a backtracking engine: (a+)+ against a run of a's that cannot end the match
        var match = PropertyPatterns.Match("^(a+)+$", new string('a', 40) + "!", TimeSpan.FromMilliseconds(50));

        Assert.Equal(PatternMatch.TimedOut, match);
        Assert.True(PropertyPatterns.MatchTimeout > TimeSpan.Zero);
    }

    [Fact]
    public void A_pattern_dotnet_cannot_read_says_where()
    {
        Assert.True(PropertyPatterns.IsValidPattern(null, out _));
        Assert.True(PropertyPatterns.IsValidPattern("^[A-Z]{2}[0-9]{4}$", out _));
        Assert.False(PropertyPatterns.IsValidPattern("^[A-Z", out var position));
        Assert.True(position > 0);
    }

    [Fact]
    public void The_message_is_the_propertys_own_as_written_else_zaubercms()
    {
        var own = new PropertyType { Name = "Postcode", ValidationPattern = "^[0-9]{4}$", ValidationPatternMessage = "  Four digits, please  " };
        var standard = new PropertyType { Name = "Postcode", ValidationPattern = "^[0-9]{4}$" };
        var broken = new PropertyType { Name = "Postcode", ValidationPattern = "^[0-9" };

        Assert.Equal("Four digits, please", PropertyPatterns.PatternError(own, "12345", TestText.Localizer));
        Assert.Equal("Postcode is not in the expected format.", PropertyPatterns.PatternError(standard, "12345", TestText.Localizer));
        Assert.Null(PropertyPatterns.PatternError(standard, "1234", TestText.Localizer));
        Assert.Null(PropertyPatterns.PatternError(standard, "", TestText.Localizer));
        // A stored pattern that cannot be read (an import) refuses the value and says so: never let through unchecked
        Assert.Contains("not a valid regular expression", PropertyPatterns.PatternError(broken, "1234", TestText.Localizer));
        Assert.Equal("Fill this in", PropertyPatterns.RequiredError(new PropertyType { RequiredMessage = " Fill this in " }, "Postcode is required"));
        Assert.Equal("Postcode is required", PropertyPatterns.RequiredError(new PropertyType(), "Postcode is required"));
    }

    [Fact]
    public async Task A_page_shows_the_propertys_own_messages_under_its_value()
    {
        var postcode = new PropertyType
        {
            Name = "Postcode", Alias = "postcode", Component = "x", ValidationPattern = "^[0-9]{4}$",
            ValidationPatternMessage = "Four digits"
        };
        var title = new PropertyType
        {
            Name = "Title", Alias = "title", Component = "x", IsRequired = true, RequiredMessage = "Give the page a title",
            ValidationPattern = "^[A-Z]"
        };
        var sku = new PropertyType { Name = "SKU", Alias = "sku", Component = "x", ValidationPattern = "^[A-Z]{3}$" };
        var type = await SaveTypeAsync(new ContentType { Name = "Shop", Alias = "shop", ContentProperties = [postcode, title, sku] });

        var page = new ZauberCMS.Core.Content.Models.Content { Name = "Shop", ContentTypeId = type.Id };
        page.PropertyData.Add(new ContentPropertyValue { ContentTypePropertyId = postcode.Id, Alias = "postcode", Value = "123" });
        page.PropertyData.Add(new ContentPropertyValue { ContentTypePropertyId = title.Id, Alias = "title", Value = "" });
        page.PropertyData.Add(new ContentPropertyValue { ContentTypePropertyId = sku.Id, Alias = "sku", Value = "ABC" });

        var result = await ValidatePageAsync(page);

        // The empty title is refused as required only (its pattern is not checked on no value); the SKU matches
        Assert.Equal(
            [(ValidationFields.PropertyValue(postcode.Id), "Four digits"), (ValidationFields.PropertyValue(title.Id), "Give the page a title")],
            result.FieldErrors.Select(x => (x.Field, x.Message)));
    }

    [Fact]
    public async Task ZA720_a_required_property_with_no_stored_value_is_refused_as_an_empty_one()
    {
        // A property added to the type after the page was saved has no value row on it. The tree's Publish checks the
        // page as stored and published it empty; the editor adds a row per property first, so it said "required"
        var title = new PropertyType { Name = "Title", Alias = "title", Component = "x", IsRequired = true };
        var code = new PropertyType { Name = "Code", Alias = "code", Component = "x", ValidationPattern = "^[0-9]+$" };
        var type = await SaveTypeAsync(new ContentType { Name = "Event", Alias = "event", ContentProperties = [title, code] });

        var stored = new ZauberCMS.Core.Content.Models.Content { Name = "Launch", ContentTypeId = type.Id };
        var edited = new ZauberCMS.Core.Content.Models.Content { Name = "Launch", ContentTypeId = type.Id };
        edited.PropertyData.Add(new ContentPropertyValue { ContentTypePropertyId = title.Id, Alias = "title" });
        edited.PropertyData.Add(new ContentPropertyValue { ContentTypePropertyId = code.Id, Alias = "code" });

        var fromTree = (await ValidatePageAsync(stored)).FieldErrors.Select(x => (x.Field, x.Message)).ToList();
        var fromEditor = (await ValidatePageAsync(edited)).FieldErrors.Select(x => (x.Field, x.Message)).ToList();

        // One message, under its field, the same both ways; no value is not checked against the code's pattern
        Assert.Equal([(ValidationFields.PropertyValue(title.Id), "Title is required")], fromTree);
        Assert.Equal(fromEditor, fromTree);
    }

    // ZA-868: an editor that stores a list or a map writes "[]" or "{}" once its last entry goes, which passed the
    // required check as a value; an empty JSON list or object is no value (Umbraco's DetectIsEmptyJson), white space
    // ignored, and anything in it is one
    [Theory]
    [InlineData("[]", true)]
    [InlineData("{}", true)]
    [InlineData(" [ ] ", true)]
    [InlineData("{\r\n}", true)]
    [InlineData("[\"Amara Okafor\"]", false)]
    [InlineData("{\"Phone\":\"020 7946 0000\"}", false)]
    [InlineData("[", false)]
    [InlineData("[x]", false)]
    [InlineData("Plain text", false)]
    public void ZA868_an_empty_json_list_or_object_is_no_value(string value, bool missing) =>
        Assert.Equal(missing, PropertyPatterns.IsMissing(new PropertyType { ComponentAlias = "ZauberCMS.ListManager" }, value));

    [Fact]
    public async Task ZA868_a_required_list_dictionary_or_component_picker_left_empty_is_refused()
    {
        var team = new PropertyType
        {
            Name = "Project team", Alias = "team", Component = "ZauberCMS.Components.Editors.ListManagerProperty",
            ComponentAlias = "ZauberCMS.ListManager", IsRequired = true
        };
        var contacts = new PropertyType
        {
            Name = "Contacts", Alias = "contacts", Component = "ZauberCMS.Components.Editors.DictionaryManagerProperty",
            ComponentAlias = "ZauberCMS.DictionaryManager", IsRequired = true
        };
        var sidebar = new PropertyType
        {
            Name = "Sidebar", Alias = "sidebar", Component = "ZauberCMS.Components.Editors.CustomComponentPicker",
            ComponentAlias = "ZauberCMS.CustomComponentPicker", IsRequired = true
        };
        var type = await SaveTypeAsync(new ContentType { Name = "Project", Alias = "project", ContentProperties = [team, contacts, sidebar] });

        // Each editor's value once its last entry was removed
        var page = new ZauberCMS.Core.Content.Models.Content { Name = "Riverside", ContentTypeId = type.Id };
        page.PropertyData.Add(new ContentPropertyValue { ContentTypePropertyId = team.Id, Alias = "team", Value = "[]" });
        page.PropertyData.Add(new ContentPropertyValue { ContentTypePropertyId = contacts.Id, Alias = "contacts", Value = "{}" });
        page.PropertyData.Add(new ContentPropertyValue { ContentTypePropertyId = sidebar.Id, Alias = "sidebar", Value = "[]" });

        Assert.Equal(
            [
                (ValidationFields.PropertyValue(team.Id), "Project team is required"),
                (ValidationFields.PropertyValue(contacts.Id), "Contacts is required"),
                (ValidationFields.PropertyValue(sidebar.Id), "Sidebar is required")
            ],
            (await ValidatePageAsync(page)).FieldErrors.Select(x => (x.Field, x.Message)));

        // With an entry each, the page passes
        page.PropertyData[0].Value = "[\"Amara Okafor\"]";
        page.PropertyData[1].Value = "{\"Phone\":\"020 7946 0000\"}";
        page.PropertyData[2].Value = "[\"Site.Components.ContactForm\"]";
        Assert.Empty((await ValidatePageAsync(page)).FieldErrors);
    }

    [Fact]
    public async Task A_compositions_pattern_is_checked_on_the_page()
    {
        var code = new PropertyType { Name = "Code", Alias = "code", Component = "x", ValidationPattern = "^[0-9]+$" };
        var composition = await SaveTypeAsync(new ContentType { Name = "Codes", Alias = "codes", IsComposition = true, ContentProperties = [code] });
        var type = await SaveTypeAsync(new ContentType { Name = "Product", Alias = "product", CompositionIds = [composition.Id] });

        var page = new ZauberCMS.Core.Content.Models.Content { Name = "Product", ContentTypeId = type.Id };
        page.PropertyData.Add(new ContentPropertyValue { ContentTypePropertyId = code.Id, Alias = "code", Value = "x1" });

        var result = await ValidatePageAsync(page);

        var error = Assert.Single(result.FieldErrors);
        Assert.Equal((ValidationFields.PropertyValue(code.Id), "Code is not in the expected format."), (error.Field, error.Message));
    }

    [Fact]
    public async Task A_user_shows_the_propertys_own_messages_under_its_value()
    {
        var phone = new PropertyType { Name = "Phone", IsRequired = true, RequiredMessage = "We need a phone number" };
        var membership = new PropertyType { Name = "Membership", ValidationPattern = "^M[0-9]{5}$" };
        var role = new Role { Name = "Members", Properties = [phone, membership] };
        var user = new User { UserName = "someone" };
        user.UserRoles.Add(new UserRole { Role = role, User = user });
        user.PropertyData.Add(new UserPropertyValue { ContentTypePropertyId = phone.Id, Value = "" });
        user.PropertyData.Add(new UserPropertyValue { ContentTypePropertyId = membership.Id, Value = "12345" });

        var result = await new ValidateUser(TestText.Localizer).Validate(user);

        Assert.Equal(
            [(ValidationFields.PropertyValue(phone.Id), "We need a phone number"), (ValidationFields.PropertyValue(membership.Id), "Membership is not in the expected format.")],
            result.FieldErrors.Select(x => (x.Field, x.Message)));
    }

    [Fact]
    public async Task A_content_type_or_role_with_a_pattern_dotnet_cannot_read_is_refused_under_that_property()
    {
        var broken = new PropertyType { Name = "Code", Alias = "code", ValidationPattern = "(unclosed" };
        var fine = new PropertyType { Name = "Other", Alias = "other", ValidationPattern = "^ok$" };
        // A composition's property shown on the type is the composition's to correct
        var fromComposition = new PropertyType { Name = "Seo", Alias = "seo", ValidationPattern = "[", IsFromComposition = true };

        var typeResult = await new ValidateContentType(TestText.Localizer).Validate(
            new ContentType { Name = "Product", ContentProperties = [broken, fine, fromComposition] });
        var roleResult = await new ValidateRole(TestText.Localizer).Validate(new Role { Name = "Members", Properties = [broken, fine] });

        var typeError = Assert.Single(typeResult.FieldErrors);
        Assert.Equal(ValidationFields.PropertyValidation(broken.Id), typeError.Field);
        Assert.StartsWith("The pattern of Code is not a valid regular expression", typeError.Message);
        Assert.Equal(ValidationFields.PropertyValidation(broken.Id), Assert.Single(roleResult.FieldErrors).Field);
    }

    [Fact]
    public async Task A_propertys_validation_is_stored_with_its_content_type()
    {
        var postcode = new PropertyType
        {
            Name = "Postcode", Alias = "postcode", Component = "x", IsRequired = true, RequiredMessage = "Enter a postcode",
            ValidationPattern = PropertyPatterns.Number, ValidationPatternMessage = "Digits only"
        };
        var type = await SaveTypeAsync(new ContentType { Name = "Address", Alias = "address", ContentProperties = [postcode] });

        using var scope = _site.CreateScope();
        var stored = await scope.ServiceProvider.GetRequiredService<IContentService>()
            .GetContentTypeAsync(new GetContentTypeParameters { Id = type.Id }, Ct);

        var property = Assert.Single(stored!.ContentProperties);
        Assert.Equal(("Enter a postcode", PropertyPatterns.Number, "Digits only"),
            (property.RequiredMessage, property.ValidationPattern, property.ValidationPatternMessage));
    }

    [Fact]
    public async Task A_role_propertys_validation_is_stored_with_its_role()
    {
        var membership = new PropertyType
        {
            Name = "Membership", Alias = "membership", Component = "x", RequiredMessage = "Your number, please",
            ValidationPattern = "^M[0-9]{5}$", ValidationPatternMessage = "M and five digits"
        };
        using (var scope = _site.CreateScope())
        {
            var saved = await scope.ServiceProvider.GetRequiredService<ZauberCMS.Core.Membership.Interfaces.IMembershipService>()
                .SaveRoleAsync(new ZauberCMS.Core.Membership.Parameters.SaveRoleParameters { Role = new Role { Name = "Members", Properties = [membership] } }, Ct);
            Assert.True(saved.Success, TestSite.Describe(saved.Messages));
        }

        var stored = await _site.QueryDatabaseAsync(db =>
            Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.SingleAsync(db.Roles, x => x.Name == "Members", Ct));

        var property = Assert.Single(stored.Properties);
        Assert.Equal(("Your number, please", "^M[0-9]{5}$", "M and five digits"),
            (property.RequiredMessage, property.ValidationPattern, property.ValidationPatternMessage));
    }

    private async Task<ContentType> SaveTypeAsync(ContentType type)
    {
        using var scope = _site.CreateScope();
        var saved = await scope.ServiceProvider.GetRequiredService<IContentService>()
            .SaveContentTypeAsync(new SaveContentTypeParameters { ContentType = type }, Ct);
        Assert.True(saved.Success, TestSite.Describe(saved.Messages));
        return saved.Entity!;
    }

    private async Task<ZauberCMS.Core.Shared.Validation.Models.ValidateResult> ValidatePageAsync(
        ZauberCMS.Core.Content.Models.Content page)
    {
        using var scope = _site.CreateScope();
        return await new ValidateContent(scope.ServiceProvider.GetRequiredService<IContentService>(), TestText.Localizer)
            .Validate(page);
    }
}
