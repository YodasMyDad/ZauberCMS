namespace ZauberCMS.Core;

public static class Urls
{
    public const string AdminBaseUrl = "/admin";
    /// <summary>Where a signed-in user with at least one admin section sees a refused admin address in the admin shell (R8.6, J06-b).</summary>
    public const string AdminNoAccess = AdminBaseUrl + "/noaccess";
    public const string AdminUsersBaseUrl = AdminBaseUrl + "/users";
    public const string AdminMediaBaseUrl = AdminBaseUrl + "/media";
    public const string AdminContentBaseUrl = AdminBaseUrl + "/content";
    public const string AdminSettingsBaseUrl = AdminBaseUrl + "/settings";
    public const string AdminStructureBaseUrl = AdminBaseUrl + "/structure";
    public const string AdminFormsBaseUrl = AdminBaseUrl + "/forms";
    
    public const string ApiRefreshSignIn = "/api/auth/refreshsignin";
    public const string ApiLogout = "/api/auth/logout";
        
    public const string AdminCreateContent = AdminContentBaseUrl + "/createcontent";
    public const string AdminUpdateContent = AdminContentBaseUrl + "/updatecontent";

    /// <summary>
    /// The preview of a page's saved draft (UI redesign R3.12): <c>/admin/content/preview/{id}</c>. Build the address
    /// with <c>ContentPreview.Url(id)</c>, under a path base through <c>NavigationManager.ToSiteUrl</c>.
    /// </summary>
    public const string AdminContentPreview = AdminContentBaseUrl + "/preview";

    /// <summary>
    /// The content recycle bin's page (UI redesign R3.22): what is in the bin, with Restore, Delete and Empty
    /// recycle bin. Under the Content section's address, so the section's access applies (Roadmap D66).
    /// </summary>
    public const string AdminContentRecycleBin = AdminContentBaseUrl + "/recyclebin";

    public const string AdminCreateMedia = AdminMediaBaseUrl + "/createmedia";
    public const string AdminUpdateMedia = AdminMediaBaseUrl + "/updatemedia";
    public const string AdminCreateMediaFolder = AdminMediaBaseUrl + "/createfolder";
    public const string AdminMediaFolder = AdminMediaBaseUrl + "/folder";

    /// <summary>
    /// The media recycle bin's page (UI redesign R3.22), under the Media section's address, so the section's access
    /// applies (Roadmap D66).
    /// </summary>
    public const string AdminMediaRecycleBin = AdminMediaBaseUrl + "/recyclebin";
    
    public const string AdminUsersEditRole = AdminUsersBaseUrl + "/editrole";
    public const string AdminUsersAddRole = AdminUsersBaseUrl + "/addrole";
    public const string AdminUsersEdit = AdminUsersBaseUrl + "/edit";
    public const string AdminUsersList = AdminUsersBaseUrl + "/list";
    
    public const string AdminStructureUpdateContentType = AdminStructureBaseUrl + "/updatecontentype";
    public const string AdminStructureCreateContentType = AdminStructureBaseUrl + "/createcontentype";
    public const string AdminStructureCopyContentType = AdminStructureBaseUrl + "/copycontentype";
    public const string AdminStructureCreateElementType = AdminStructureBaseUrl + "/createelementtype";
    public const string AdminStructureCreateComposition = AdminStructureBaseUrl + "/createcomposition";
    public const string AdminStructureCreateFolder = AdminStructureBaseUrl + "/createfolder";
    public const string AdminStructureCreateFolderWithParent = AdminStructureBaseUrl + "/createfolderwithparent";
    
    public const string AdminSettingsAuditLog = AdminSettingsBaseUrl + "/auditlog";
    public const string AdminSettingsLanguages = AdminSettingsBaseUrl + "/languages";
    public const string AdminSettingsLanguageDictionaries = AdminSettingsBaseUrl + "/languagedictionaries";
    public const string AdminSettingsGlobalSettings = AdminSettingsBaseUrl + "/globalsettings";

    private const string AdminSeoBaseUrl = AdminBaseUrl + "/seo";
    public const string AdminSeoPageChecker = AdminSeoBaseUrl + "/pagechecker";
    public const string AdminSeoSitemaps = AdminSeoBaseUrl + "/sitemaps";
    public const string AdminSeoRedirects = AdminSeoBaseUrl + "/redirects";
        
    public static class Account
    {
            
        /// <summary>Where a signed-in user is sent when a page refuses them: the cookie's default access-denied
        /// address (Roadmap D67).</summary>
        public const string AccessDenied = "/account/accessdenied";
        /// <summary>Static page shown with status 403 when the admin IP allow-list refuses a request (R8.6, J07-a).</summary>
        public const string AdminAddressRefused = "/account/adminaddressrefused";
        public const string ConfirmEmail = "/account/confirmemail";
        public const string ConfirmEmailChange = "/account/confirmemailchange";
        public const string ExternalLogin = "/account/externallogin";
        public const string ForgotPassword = "/account/forgotpassword";
        public const string ForgotPasswordConfirmation = "/account/forgotpasswordconfirmation";
        public const string Login = "/account/login";
        public const string LoginWith2Fa = "/account/loginwith2fa";
        public const string LoginWithRecoveryCode = "/account/loginwithrecoverycode";
        public const string Logout = "/account/logout";
        public const string Register = "/account/register";
        public const string RegisterConfirmation = "/account/registerconfirmation";
        public const string ResendEmailConfirmation = "/account/resendemailconfirmation";
        public const string ResetPassword = "/account/resetpassword";
        public const string ResetPasswordConfirmation = "/account/resetpasswordconfirmation";
        public const string UserProfile = "/account/manage/profile";
    }
}