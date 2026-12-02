using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Serilog;
using ZauberCMS.Core.Content.Interfaces;
using ZauberCMS.Core.Content.Parameters;
using ZauberCMS.Core.Media.Interfaces;
using ZauberCMS.Core.Media.Parameters;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Core.Extensions;

public static class IdentityExtensions
{
    /// <summary>
    /// Gets media items from a picker
    /// </summary>
    /// <param name="user">The User to get the media item from</param>
    /// <param name="alias">The property alias</param>
    /// <param name="mediaService">An injected mediaService</param>
    /// <param name="fallBackUrl">Fallback url in case the media item is null</param>
    /// <returns>List on media</returns>
    public static async Task<IEnumerable<Media.Models.Media?>> GetMedia(this User user, string alias, IMediaService mediaService, string? fallBackUrl = null)
    {
        // Both picker shapes, in the stored order (Roadmap D30)
        var mediaIds = user.GetValue<string>(alias).ToPickerIds();
        if (mediaIds.Count > 0)
        {
            var mediaItems = await mediaService.QueryMediaAsync(new QueryMediaParameters
                { Ids = mediaIds, AmountPerPage = mediaIds.Count, Cached = true });
            return mediaItems.Items.InPickerOrder(mediaIds, x => x.Id);
        }

        if (!fallBackUrl.IsNullOrWhiteSpace())
        {
            return [new Media.Models.Media{Name = fallBackUrl, Url = fallBackUrl}];
        }
        
        return [];
    }
    
    /// <summary>
    /// Gets content items from a picker
    /// </summary>
    /// <param name="user">The User to get the media item from</param>
    /// <param name="alias">The property alias</param>
    /// <param name="contentService">An injected contentService</param>
    /// <returns>List of Content</returns>
    public static async Task<IEnumerable<Content.Models.Content>> GetContent(this User user, string alias, IContentService contentService)
    {
        // Both picker shapes, in the stored order (Roadmap D30)
        var contentIds = user.GetValue<string>(alias).ToPickerIds();
        if (contentIds.Count > 0)
        {
            var contentItems = await contentService.QueryContentAsync(new QueryContentParameters
                { Ids = contentIds, AmountPerPage = contentIds.Count, Cached = true });
            // As a visitor sees them: not under a page that is unpublished or in the recycle bin (ZA-960)
            return (await ContentExtensions.OnLivePathAsync(contentItems.Items, contentService))
                .InPickerOrder(contentIds, x => x.Id);
        }

        return [];
    }
    
    public static void LogErrors<T>(this IdentityResult identityResult, ILogger<T> logger)
    {
        foreach (var identityResultError in identityResult.Errors)
        {
            logger.LogError("Identity error {Code}: {Description}", identityResultError.Code, identityResultError.Description);
        }
    }

    public static void LogErrors(this IdentityResult identityResult)
    {
        foreach (var identityResultError in identityResult.Errors)
        {
            Log.Error(identityResultError.Description);
        }
    }

    public static IEnumerable<string> ToErrorsList(this IdentityResult identityResult)
    {
        return identityResult.Errors.Select(x => x.Description);
    }

    /// <summary>
    /// ASP.NET Identity's errors as error messages, each keyed to the field it is about (Roadmap D230) by its code:
    /// a user name to <c>UserName</c>, an email address to <c>Email</c>, a role name to <c>Name</c>, a password rule to
    /// <paramref name="passwordField"/> and a wrong current password to <paramref name="currentPasswordField"/>
    /// (the fields of a <see cref="User"/> and of <c>SaveUserParameters</c> by default); any other has no field.
    /// </summary>
    public static IEnumerable<ResultMessage> ToResultMessages(this IEnumerable<IdentityError> errors,
        string passwordField = "Password", string? currentPasswordField = null) =>
        errors.Select(e => new ResultMessage(e.Description, ResultMessageType.Error,
            IdentityErrorField(e.Code, passwordField, currentPasswordField)));

    private static string? IdentityErrorField(string? code, string passwordField, string? currentPasswordField) => code switch
    {
        nameof(IdentityErrorDescriber.DuplicateUserName) or nameof(IdentityErrorDescriber.InvalidUserName) => nameof(User.UserName),
        nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.InvalidEmail) => nameof(User.Email),
        nameof(IdentityErrorDescriber.DuplicateRoleName) or nameof(IdentityErrorDescriber.InvalidRoleName) => nameof(Role.Name),
        nameof(IdentityErrorDescriber.PasswordMismatch) => currentPasswordField,
        not null when code.StartsWith("Password", StringComparison.Ordinal) => passwordField,
        _ => null
    };
}