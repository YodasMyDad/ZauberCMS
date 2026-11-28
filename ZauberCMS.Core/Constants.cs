namespace ZauberCMS.Core;

public static class Constants
{
    public const string SettingsConfigName = "Zauber";
    public const string GlobalSettings = "GlobalSettings";

    public static readonly List<string> InternalContentViews = ["MissingView", "NewSite", "NotFound404"];
    
    public static class Guids
    {
        public static readonly Guid ContentTypeSystemTabId = new("8282a912-408f-49dd-ab84-b19600d55aef");
        public static readonly Guid ContentTypeTreeRootId = new("bdff0832-1b3d-43b9-b546-1db5ade35b8b");
        public static readonly Guid ElementTypeTreeRootId = new("88e68720-fb1e-40b0-8735-35c5666235e1");
        public static readonly Guid AuditTreeRootId = new("4eb614c6-f399-4a50-8e36-6e3d1d716879");
        public static readonly Guid SitemapTreeRootId = new("02648d85-5dab-4dfd-a0d8-750c9fd2d35b");
        public static readonly Guid SeoPageCheckerTreeRootId = new("6c168aeb-7a7d-4507-a9e9-6b9273129667");
        public static readonly Guid SeoRedirectsRootId = new("dffecd82-58b8-49d7-b6b1-1ca771c6de3e");
        public static readonly Guid LanguageTreeRootId = new("b8f3582d-fa55-4448-88b6-6389413bfcd2");
        public static readonly Guid LanguageDictionaryTreeRootId = new("72bffd18-ec43-4e85-8569-596fcd60a14c");
        public static readonly Guid UsersTreeRootId = new("86000c41-647d-49d2-9de5-e481b7b4a1c1");
        public static readonly Guid RolesTreeRootId = new("b30e0814-d163-40d3-8913-65225cfa3652");
        public static readonly Guid RecycleBinRootId = new("97a0c80e-cbf2-4a70-a185-5a199f4cb8e2");
        public static readonly Guid MediaRecycleBinRootId = new("3f1d6c0e-8b4a-4e57-9a2d-6c0b7e5f41a9");
    }
    
    public static List<string> UserAgents { get; } =
    [
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/96.0.4664.45 Safari/537.36",
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:94.0) Gecko/20100101 Firefox/94.0",
        "Mozilla/5.0 (Windows NT 10.0; WOW64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/96.0.4664.45 Safari/537.36",
        "Mozilla/5.0 (Windows NT 10.0) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/96.0.4664.45 Safari/537.36",
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/96.0.4664.45 Safari/537.36 Edg/96.0.1054.29",
        "Mozilla/5.0 (Macintosh; Intel Mac OS X 12_0_1) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/96.0.4664.45 Safari/537.36 Edg/94.0.992.31",
        "Mozilla/5.0 (Macintosh; Intel Mac OS X 12_0_1) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/15.0 Safari/605.1.15",
        "Mozilla/5.0 (X11; CrOS x86_64 14150.87.0) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/94.0.4606.124 Safari/537.36",
        "Mozilla/5.0 (X11; CrOS armv7l 14150.87.0) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/94.0.4606.124 Safari/537.36"
    ];

    
    public static class Claims
    {
        public const string ProfileImage = "ProfileImage";
        public const string Md5Hash = "Md5Hash";
    }
    
    public static class ExtendedDataKeys
    {
        public const string PipelineAdditionalModel = "PipelineAdditionalModel";
        public const string TempUiMessages = "TempUiMessages";
        public const string IsExternalLogin = "IsExternalLogin";
        public const string NewEmailAddress = "NewEmailAddress";

        /// <summary>On a <c>Role</c>: the aliases of the admin sections its members may open (Roadmap D66). Read and
        /// write it with <c>RoleExtensions.GetAllowedSections</c> / <c>SetAllowedSections</c>.</summary>
        public const string AllowedSections = "AllowedSections";

        /// <summary>On a <c>User</c>: the culture name of the admin language the user chose (Roadmap D180); none
        /// means <c>Zauber:AdminDefaultLanguage</c>. Read and write it with <c>AdminCulture.GetAdminLanguage</c> /
        /// <c>SetAdminLanguage</c>.</summary>
        public const string AdminLanguage = "AdminLanguage";

        /// <summary>On a <c>Media</c> item: the focal point of its image (Roadmap D252); none is the centre. Read and
        /// write it with <c>ImageCropperExtensions.GetFocalPoint</c> / <c>SetFocalPoint</c>.</summary>
        public const string FocalPoint = "FocalPoint";
    }
    
    public static class Assets
    {
        public const string DefaultEmailTemplate = "default.html";
    }

    public static class Identity
    {
        public const string LoginCallbackAction = "LoginCallback";
        public const string LinkLoginCallbackAction = "LinkLoginCallback";
    }
    
    public static class Sections
    {
        public const string ContentSection = "ContentSection";
        public const string MediaSection = "MediaSection";
        public const string SettingsSection = "SettingsSection";
        public const string StructureSection = "StructureSection";
        public const string UsersSection = "UsersSection";
        public const string FormsSection = "FormsSection";

        public static class Trees
        {
            public const string UsersTree = "UsersTree";
            public const string RecycleBinTree = "RecycleBinTree";
            public const string SettingsLanguagesTree = "SettingsLanguagesTree";
            
            public const string ContentTree = "ContentTree";
            public const string GenericTree = "GenericTree";
            public const string MediaTree = "MediaTree";
            public const string MediaRecycleBinTree = "MediaRecycleBinTree";
            public const string NavigationPropertyTree = "NavigationPropertyTree";
            public const string BaseTree = "BaseTree";
            
            public const string ContentTypeTree = "ContentTypeTree";
            
            public const string StructureContentTypeTree = "StructureContentTypeTree";
            // Its own value (ZA-025): it was "StructureContentTypeTree", so a menu for either tree showed on both
            public const string StructureElementTypeTree = "StructureElementTypeTree";
            public const string StructureCompositionsTree = "StructureCompositionsTree";
        }
        
        public static class SectionNavGroups
        {
            public const string ContentNavGroup = "ContentNavGroup";
            
            public const string MediaNavGroup = "MediaNavGroup";
            
            public const string UsersNavGroup = "UsersNavGroup";
            
            public const string SettingsLanguagesNavGroup = "SettingsLanguagesNavGroup";
            public const string SettingsAdvancedNavGroup = "SettingsAdvancedNavGroup";
            public const string SettingsNavGroup = "SettingsNavGroup";
            public const string SettingsSeoNavGroup = "SettingsSeoNavGroup";
            
            public const string StructureContentTypesNavGroup = "StructureContentTypesNavGroup";
            public const string StructureElementTypesNavGroup = "StructureElementTypesNavGroup";
            public const string StructureCompositionsNavGroup = "StructureCompositionsNavGroup";
        }
    }
    
    public static class Roles
    {
        /// <summary>The administrators' role: every section of the admin, always (Roadmap D38). It cannot be
        /// renamed or deleted.</summary>
        public const string AdminRoleName = "Admin";
        public const string StandardRoleName = "Member";

        /// <summary>The back-office role ZauberCMS seeds once, with the Content and Media sections (Roadmap D38,
        /// D69). A site may rename, change or delete it.</summary>
        public const string EditorRoleName = "Editor";
    }
}