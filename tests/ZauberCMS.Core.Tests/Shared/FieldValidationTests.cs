using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Content.Validation;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Languages.Interfaces;
using ZauberCMS.Core.Languages.Models;
using ZauberCMS.Core.Languages.Parameters;
using ZauberCMS.Core.Languages.Validation;
using ZauberCMS.Core.Media.Validation;
using ZauberCMS.Core.Membership.Interfaces;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Membership.Parameters;
using ZauberCMS.Core.Membership.Validation;
using ZauberCMS.Core.Shared.Models;
using ZauberCMS.Core.Shared.Validation;
using ZauberCMS.Core.Shared.Validation.Models;
using ZauberCMS.Core.Tests.Infrastructure;

namespace ZauberCMS.Core.Tests.Shared;

/// <summary>
/// Validation next to the field (Roadmap D230, ZP-023): the built-in validators and the save methods say which field
/// a message is about, so the admin shows it under that field; a message about no field still reaches the caller.
/// </summary>
public class FieldValidationTests : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private TestSite _site = null!;

    public async ValueTask InitializeAsync() => _site = await TestSite.CreateAsync();

    public async ValueTask DisposeAsync() => await _site.DisposeAsync();

    [Fact]
    public void A_result_keeps_messages_with_and_without_a_field_apart()
    {
        var result = new ValidateResult()
            .AddError("The whole item")
            .AddFieldError("Name", "Enter a name")
            .AddFieldError("Url", "Enter a name");

        Assert.False(result.IsValid);
        Assert.Equal(["The whole item"], result.ErrorMessages);
        Assert.Equal(["Name", "Url"], result.FieldErrors.Select(x => x.Field));
        // Shown without their fields (a notification): every text once, the item's first
        Assert.Equal(["The whole item", "Enter a name"], result.AllMessages);
        Assert.True(new ValidateResult().IsValid);
    }

    [Fact]
    public void A_validator_written_before_fields_works_as_before()
    {
        // ErrorMessages filled directly, as every IValidate<T> did: still invalid, still every message
        var result = new ValidateResult { ErrorMessages = ["Old style"] };

        Assert.False(result.IsValid);
        Assert.Empty(result.FieldErrors);
        Assert.Equal(["Old style"], result.AllMessages);
    }

    [Fact]
    public async Task A_content_type_marks_its_name_and_each_unnamed_property()
    {
        var named = new PropertyType { Name = "Title", Alias = "title" };
        var unnamed = new PropertyType { Alias = "x" };
        var type = new ContentType { Name = " ", ContentProperties = [named, unnamed] };

        var result = await new ValidateContentType(TestText.Localizer).Validate(type);

        Assert.Empty(result.ErrorMessages);
        Assert.Equal([nameof(ContentType.Name), ValidationFields.PropertyName(unnamed.Id)],
            result.FieldErrors.Select(x => x.Field));
    }

    // ZA-1289: Change alias took an empty alias (or one that cleans to nothing) and the type saved it, the property's
    // values then read by no alias; a name an alias can't be made from ("!!!") left it empty too
    [Fact]
    public async Task ZA1289_a_property_with_a_name_and_no_alias_is_refused_under_its_name()
    {
        var noAlias = new PropertyType { Name = "Teaser", Alias = "" };
        var spaces = new PropertyType { Name = "!!!", Alias = "  " };
        var named = new PropertyType { Name = "Title", Alias = "title" };
        var fromComposition = new PropertyType { Name = "Heading", Alias = "", IsFromComposition = true };
        var type = new ContentType { Name = "Article", ContentProperties = [noAlias, spaces, named, fromComposition] };

        var result = await new ValidateContentType(TestText.Localizer).Validate(type);

        Assert.Equal([ValidationFields.PropertyName(noAlias.Id), ValidationFields.PropertyName(spaces.Id)],
            result.FieldErrors.Select(x => x.Field));
        Assert.All(result.FieldErrors, e => Assert.Equal("Enter an alias for this property", e.Message));
    }

    [Fact]
    public async Task ZA451_a_compositions_unnamed_property_does_not_refuse_the_types_save()
    {
        // The type's page validates the properties it shows, a composition's too: those are the composition's to name
        var fromComposition = new PropertyType { Alias = "heading", IsFromComposition = true };
        var own = new PropertyType { Alias = "intro" };
        var type = new ContentType { Name = "Article", ContentProperties = [own, fromComposition] };

        var result = await new ValidateContentType(TestText.Localizer).Validate(type);

        Assert.Equal([ValidationFields.PropertyName(own.Id)], result.FieldErrors.Select(x => x.Field));

        // On the composition's own page every property is its own
        var composition = new ContentType { Name = "Heading", IsComposition = true, ContentProperties = [fromComposition] };
        Assert.Equal([ValidationFields.PropertyName(fromComposition.Id)],
            (await new ValidateContentType(TestText.Localizer).Validate(composition)).FieldErrors.Select(x => x.Field));
    }

    [Fact]
    public async Task A_role_marks_its_name_and_each_unnamed_property()
    {
        var unnamed = new PropertyType();
        var role = new Role { Name = "", Properties = [unnamed, new PropertyType { Name = "Bio" }] };

        var result = await new ValidateRole(TestText.Localizer).Validate(role);

        Assert.Equal([nameof(Role.Name), ValidationFields.PropertyName(unnamed.Id)],
            result.FieldErrors.Select(x => x.Field));
    }

    [Fact]
    public async Task A_dictionary_item_marks_its_key_and_each_language_without_text()
    {
        var english = Guid.NewGuid();
        var french = Guid.NewGuid();
        var item = new LanguageDictionary
        {
            Key = "",
            Texts = [new LanguageText { LanguageId = english, Value = "Hello" }, new LanguageText { LanguageId = french }]
        };

        var result = await new ValidateLanguageDictionary(TestText.Localizer).Validate(item);

        // Every language without text, each under its own box (it stopped at the first before)
        Assert.Equal([nameof(LanguageDictionary.Key), ValidationFields.DictionaryText(french)],
            result.FieldErrors.Select(x => x.Field));
    }

    [Fact]
    public async Task Media_and_users_mark_their_names_and_required_properties()
    {
        var media = await new ValidateMedia(TestText.Localizer).Validate(new ZauberCMS.Core.Media.Models.Media());
        Assert.Equal([nameof(ZauberCMS.Core.Media.Models.Media.Name)], media.FieldErrors.Select(x => x.Field));

        var required = new PropertyType { Name = "Phone", IsRequired = true };
        var role = new Role { Name = "Members", Properties = [required] };
        var user = new User { UserName = "" };
        user.UserRoles.Add(new UserRole { Role = role, User = user });
        user.PropertyData.Add(new UserPropertyValue { ContentTypePropertyId = required.Id, Value = "" });

        var result = await new ValidateUser(TestText.Localizer).Validate(user);

        Assert.Equal([nameof(User.UserName), ValidationFields.PropertyValue(required.Id)],
            result.FieldErrors.Select(x => x.Field));
    }

    [Fact]
    public async Task A_page_marks_its_name_and_each_required_property_without_a_value()
    {
        var required = new PropertyType { Name = "Title", Alias = "title", IsRequired = true, Component = "x" };
        ContentType type;
        using (var scope = _site.CreateScope())
        {
            var saved = await scope.ServiceProvider.GetRequiredService<IContentService>().SaveContentTypeAsync(
                new SaveContentTypeParameters
                {
                    ContentType = new ContentType { Name = "Article", Alias = "article", ContentProperties = [required] }
                }, Ct);
            Assert.True(saved.Success, TestSite.Describe(saved.Messages));
            type = saved.Entity!;
        }

        var page = new ZauberCMS.Core.Content.Models.Content { Name = "", ContentTypeId = type.Id };
        page.PropertyData.Add(new ContentPropertyValue { ContentTypePropertyId = required.Id, Alias = "title", Value = " " });

        using var validateScope = _site.CreateScope();
        var result = await new ValidateContent(validateScope.ServiceProvider.GetRequiredService<IContentService>(),
            TestText.Localizer).Validate(page);

        Assert.Equal([nameof(ZauberCMS.Core.Content.Models.Content.Name), ValidationFields.PropertyValue(required.Id)],
            result.FieldErrors.Select(x => x.Field));
    }

    [Fact]
    public async Task ZA385_A_required_property_that_comes_with_a_composition_is_checked()
    {
        var required = new PropertyType { Name = "Summary", Alias = "summary", IsRequired = true, Component = "x" };
        ContentType pageType;
        using (var scope = _site.CreateScope())
        {
            var contentService = scope.ServiceProvider.GetRequiredService<IContentService>();
            var composition = await contentService.SaveContentTypeAsync(new SaveContentTypeParameters
            {
                ContentType = new ContentType { Name = "Seo", Alias = "seo", IsComposition = true, ContentProperties = [required] }
            }, Ct);
            Assert.True(composition.Success, TestSite.Describe(composition.Messages));
            var page = await contentService.SaveContentTypeAsync(new SaveContentTypeParameters
            {
                ContentType = new ContentType { Name = "News", Alias = "news", CompositionIds = [composition.Entity!.Id] }
            }, Ct);
            Assert.True(page.Success, TestSite.Describe(page.Messages));
            pageType = page.Entity!;
        }

        var item = new ZauberCMS.Core.Content.Models.Content { Name = "Today", ContentTypeId = pageType.Id };
        item.PropertyData.Add(new ContentPropertyValue { ContentTypePropertyId = required.Id, Alias = "summary", Value = "" });

        using var validateScope = _site.CreateScope();
        var result = await new ValidateContent(validateScope.ServiceProvider.GetRequiredService<IContentService>(),
            TestText.Localizer).Validate(item);

        Assert.Equal(ValidationFields.PropertyValue(required.Id), Assert.Single(result.FieldErrors).Field);
    }

    [Fact]
    public async Task A_content_type_alias_taken_and_a_property_alias_used_twice_name_their_fields()
    {
        await _site.CreateContentTypeAsync("article");
        using var scope = _site.CreateScope();
        var contentService = scope.ServiceProvider.GetRequiredService<IContentService>();

        var taken = await contentService.SaveContentTypeAsync(new SaveContentTypeParameters
        {
            ContentType = new ContentType { Name = "Article", Alias = "article" }
        }, Ct);
        var second = new PropertyType { Name = "Title", Alias = "title" };
        var twice = await contentService.SaveContentTypeAsync(new SaveContentTypeParameters
        {
            ContentType = new ContentType
            {
                Name = "News", Alias = "news",
                ContentProperties = [new PropertyType { Name = "Title", Alias = "title" }, second]
            }
        }, Ct);

        Assert.False(taken.Success);
        Assert.Equal(nameof(ContentType.Alias), Assert.Single(taken.Messages.ErrorMessages()).Field);
        Assert.False(twice.Success);
        Assert.Equal(ValidationFields.PropertyName(second.Id), Assert.Single(twice.Messages.ErrorMessages()).Field);
    }

    [Fact]
    public async Task A_language_the_site_has_and_a_missing_culture_name_the_culture()
    {
        using var scope = _site.CreateScope();
        var languages = scope.ServiceProvider.GetRequiredService<ILanguageService>();
        Assert.True((await languages.SaveLanguageAsync(
            new SaveLanguageParameters { CultureInfo = CultureInfo.GetCultureInfo("fr-FR") }, Ct)).Success);

        var again = await languages.SaveLanguageAsync(
            new SaveLanguageParameters { CultureInfo = CultureInfo.GetCultureInfo("fr-FR") }, Ct);
        var none = await languages.SaveLanguageAsync(new SaveLanguageParameters(), Ct);

        Assert.Equal(nameof(SaveLanguageParameters.CultureInfo), Assert.Single(again.Messages).Field);
        Assert.Equal(nameof(SaveLanguageParameters.CultureInfo), Assert.Single(none.Messages).Field);
        Assert.Equal("Choose a language", none.Messages[0].Message);
    }

    [Fact]
    public async Task ZA384_A_dictionary_item_refused_at_a_text_saves_from_the_same_panel_once_it_is_allowed()
    {
        // The panel stays open after a refusal (ZA-380) and saves the same object again
        using var scope = _site.CreateScope();
        var languages = scope.ServiceProvider.GetRequiredService<ILanguageService>();
        var french = (await languages.SaveLanguageAsync(
            new SaveLanguageParameters { CultureInfo = CultureInfo.GetCultureInfo("fr-FR") }, Ct)).Entity!;
        var item = new LanguageDictionary { Key = "greeting" };
        var text = new LanguageText { LanguageId = french.Id, LanguageDictionaryId = item.Id, Value = "Bonjour" };

        using (var recorder = SaveHookRecorder.Start())
        {
            recorder.Veto = (row, _) => row is LanguageText;
            item.Texts = [text];
            Assert.False((await languages.SaveLanguageDictionaryAsync(
                new SaveLanguageDictionaryParameters { LanguageDictionary = item }, Ct)).Success);
        }

        item.Texts = [text];
        var saved = await languages.SaveLanguageDictionaryAsync(
            new SaveLanguageDictionaryParameters { LanguageDictionary = item }, Ct);

        Assert.True(saved.Success, TestSite.Describe(saved.Messages));
        Assert.Equal("Bonjour", await _site.QueryDatabaseAsync(db =>
            db.LanguageTexts.Where(x => x.Id == text.Id).Select(x => x.Value).SingleAsync(Ct)));
    }

    [Fact]
    public async Task Your_accounts_refusals_name_their_fields()
    {
        var user = await _site.CreateUserAsync("account");
        using var scope = _site.CreateScope();
        var membership = scope.ServiceProvider.GetRequiredService<IMembershipService>();

        var noPassword = await membership.ChangePasswordAsync(
            new ChangePasswordParameters { UserId = user.Id, CurrentPassword = "x", NewPassword = "" }, Ct);
        var badAddress = await membership.RequestEmailChangeAsync(
            new RequestEmailChangeParameters { UserId = user.Id, NewEmailAddress = "not an address", CurrentPassword = "x" }, Ct);
        var noName = await membership.ChangeUserNameAsync(new ChangeUserNameParameters { UserId = user.Id, Name = " " }, Ct);

        Assert.Equal(nameof(ChangePasswordParameters.NewPassword), Assert.Single(noPassword.Messages).Field);
        Assert.Equal(nameof(RequestEmailChangeParameters.NewEmailAddress), Assert.Single(badAddress.Messages).Field);
        Assert.Equal(nameof(User.UserName), Assert.Single(noName.Messages).Field);
    }

    [Fact]
    public void Identity_errors_name_the_field_by_their_code()
    {
        var describer = new IdentityErrorDescriber();
        var errors = new[]
        {
            describer.DuplicateUserName("a"), describer.InvalidEmail("b"), describer.DuplicateRoleName("c"),
            describer.PasswordTooShort(8), describer.PasswordMismatch(), describer.ConcurrencyFailure()
        };

        var fields = errors.ToResultMessages("NewPassword", "CurrentPassword").Select(x => x.Field).ToList();
        var defaults = errors.ToResultMessages().Select(x => x.Field).ToList();

        Assert.Equal([nameof(User.UserName), nameof(User.Email), nameof(Role.Name), "NewPassword", "CurrentPassword", null],
            fields);
        Assert.Equal([nameof(User.UserName), nameof(User.Email), nameof(Role.Name), "Password", null, null], defaults);
        Assert.All(errors.ToResultMessages(), x => Assert.Equal(ResultMessageType.Error, x.MessageType));
    }

    [Fact]
    public void A_service_message_without_a_field_is_as_before()
    {
        var result = new HandlerResult<string>();
        result.AddMessage("About everything", ResultMessageType.Error);
        result.AddMessage("About the URL", ResultMessageType.Error, "Url");

        Assert.Null(result.Messages[0].Field);
        Assert.Equal("Url", result.Messages[1].Field);
        Assert.Equal("Url", new ResultMessage("x", ResultMessageType.Error, "Url").Field);
    }
}
