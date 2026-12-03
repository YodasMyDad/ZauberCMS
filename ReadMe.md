# ZauberCMS - The Blazor CMS

ZauberCMS is a fully featured CMS built in .NET 11. The CMS is inspired by Umbraco but built entirely in Blazor.

**Front End (Your website):** Fast static server-side rendering (static SSR) with the ability to add Blazor components for interactivity (As recommended by MS) using @rendermode

**Admin (Manage Website):** Built entirely with InteractiveServer and using Radzen components for the main UI.

The goal is simple: a CMS that’s simple, super easy to extend, highly modular, and doesn’t require learning a verbose front-end framework or dealing with complex build tools. With Blazor, customization is quick, straightforward and very .NET friendly. 
 
✅ Built With Blazor  
✅ Visual Page Builder & Editor (Optional)  
✅ Manage Content, Media & Users  
✅ Custom Languages & Cultures  
✅ SEO Features Built In (Sitemaps, Redirects + More)  
✅ Protect Content & Media (Role Based)  
✅ Highly & Easily Customizable Using C#  
✅ Full Documentation  
✅ And loads more...

Website: [www.zaubercms.com](https://www.zaubercms.com/)

You can also find us on [Twitter / X](https://twitter.com/zaubercms) and [Facebook](https://www.facebook.com/profile.php?id=61573440519581)

![ZauberCMS v5 Content Editor with live styled Block List previews](https://raw.githubusercontent.com/YodasMyDad/ZauberCMS/main-static/Docs/screenshots/content-editor.png)
*ZauberCMS v5 Content Editor with live Shadow DOM Block List previews rendered using your own site stylesheet.*

## Getting Started

Fastest way to get started building your own website is using the .NET Template, firstly install the ZauberCMS template

```ps
# Ensure we have the latest ZauberCMS templates
dotnet new install ZauberCMS.Template --force

# Create your CMS
dotnet new zaubercms -n "YourSiteName"
```

You can also use Nuget and full instructions on how to use it are below

https://aptitude.gitbook.io/zaubercms/getting-started/quick-start

> **Upgrading an existing v4 site to v5?** Do not run the template over an existing site — follow the [v4 to v5 Upgrade Guide](Docs/UpgradingToV5.md) to upgrade your project in place.

**DO NOT USE THE SOURCE CODE TO BUILD YOUR SITE. USE THE TEMPLATE OR NUGET PACKAGE!**

## Getting Started Video

This video shows building a very simple site from scratch, hopefully you'll see how easy it is! This is an older version of the CMS and some of the services have changed, but the concepts are the same.

[![Starter Site Build YouTube Video](https://files.gitbook.com/v0/b/gitbook-x-prod.appspot.com/o/spaces%2FVr2cbdfxDGZK1u2Fd59w%2Fuploads%2FPInFco2RCtXOrEN3hFVY%2Fgetting-started.png?alt=media&token=58bcda5e-0cf8-4789-b797-fb0f85a174b4)](https://www.youtube.com/watch?v=BvULaHbiIEU)

## Example Site

This repo comes with a starter site example so you can see some of the most common concepts, if you clone this repo, build and run the **ZauberCMS.Web** project you will see the starter kit. Its sample database has the sample content but no accounts, so the first time you run it the installer asks you to create the administrator account. The pages are already there, so it does not ask you to name the site or add starter content. After that, go to /admin and sign in with it.

**Use the example site:** If you want to use this starter site as a starting point for your own website. Remove the project from the source, and remove the project reference in the csproj and uncomment the nuget package reference.

    <ItemGroup>
      <!--Remove this line 👇🏼 and uncomment the below line-->
      <ProjectReference Include="..\ZauberCMS\ZauberCMS.csproj" />
      <!--<PackageReference Include="ZauberCMS" Version="x.y.z" />  (latest version from nuget.org)-->
    </ItemGroup>



_Again, DO NOT  use the entire source code to build your own site. You are supposed to use the Nuget package (or Template) like above._ 

## Documentation

For full documentation click the link below

https://aptitude.gitbook.io/zaubercms

- [Upgrading from v4 to v5](Docs/UpgradingToV5.md)

## Progress & Issues

You can follow progress, roadmap items and release features on the GitHub project board:

https://github.com/users/YodasMyDad/projects/9

## Screenshots

### Dark Mode & Stacked Slide-Over Panels
Switch between light and dark themes at any time. Nested blocks open in stacked slide-over panels with breadcrumbs and a depth indicator, so editors never lose their place in the page.

![ZauberCMS v5 dark mode with two-level stacked slide-over side panel](https://raw.githubusercontent.com/YodasMyDad/ZauberCMS/main-static/Docs/screenshots/dark-mode-panels.png)

### Built-in Image Cropper & Focal Point Editor
Pick a focal point once and review every responsive crop live alongside your content — non-destructively, with no external image pipeline required.

![ZauberCMS v5 built-in image cropper and focal point editor](https://raw.githubusercontent.com/YodasMyDad/ZauberCMS/main-static/Docs/screenshots/image-cropper.png)

### Media Library
Organise images, folders, and documents in grid or table view with instant search, sorting, and drag-and-drop uploads.

![ZauberCMS v5 Media Library grid view](https://raw.githubusercontent.com/YodasMyDad/ZauberCMS/main-static/Docs/screenshots/media-library.png)

### Content Types & Structure Designer
Model content types, reusable element types, and compositions in plain Blazor with tabs, custom property editors, and inline validation rules.

![ZauberCMS v5 Structure and Content Type Designer](https://raw.githubusercontent.com/YodasMyDad/ZauberCMS/main-static/Docs/screenshots/content-types.png)

### Content Dashboard & Team Activity
Jump back into recent edits, review pages with unpublished changes, and keep track of updates across your editorial team.

![ZauberCMS v5 Content Dashboard](https://raw.githubusercontent.com/YodasMyDad/ZauberCMS/main-static/Docs/screenshots/content-dashboard.png)

### List Views & Publishing Workflow
Manage large collections like blogs or catalogues with fast filtering, sortable columns, and clear draft, changed, and published states.

![ZauberCMS v5 Journal List View with publishing statuses](https://raw.githubusercontent.com/YodasMyDad/ZauberCMS/main-static/Docs/screenshots/content-list-view.png)


