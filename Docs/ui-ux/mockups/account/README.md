# Batch 12: account pages, installer and system pages (M8.4)

The mock-ups that P8 builds the account pages, the installer and the system pages from: R8.4 (J02–J04, J08), R8.5 (J05)
and R8.6 (J06, J07). The sign-in page (J01, M8.3) is in `../screens-05-12/` (`s11-b`…`s11-h`, listed below), and its
card is the frame every account page here uses. Drawn 1 Dec; approved by Lee under L-8 on 1 Dec (ROADMAP "Mock-ups
pre-approved").

**Frozen (Lee, 1 Dec):** after the design-track commit these pages are the frozen record of the approved design; a later change to `mockups/css`, `tokens/` or the app's CSS never means re-rendering the PNGs; only a screen whose design changes gets its own pages redrawn ([`../src/README.md`](../src/README.md)).

Every page is light and dark: 34 pages here, 68 HTML and 68 PNG (@1x). Render with `../src/render.py`
([`../src/README.md`](../src/README.md)). The HTML pages are the source (RV-18). Pages render at 1440×900, full page;
`j05-o` (its name has `390`) at 390×844.

## Pages

J01 sign in, in `../screens-05-12/html/` and `png/` (M8.3 → R8.4):

| Pages | Screen | Task | Shows |
|---|---|---|---|
| `s11-b-sign-in` | J01 | M8.3 → R8.4 | Redrawn: Register and one external login on; no caption on the image; the site name as the lede; Remember me unchecked; the Microsoft button has no icon; Show password has `aria-controls`; the "or" rule is `aria-hidden` |
| `s11-c-mobile-390-sign-in-error` | J01 | M8.3 → R8.4 | Redrawn: wrong email or password at 390; the password cleared after the refused post; both boxes `aria-invalid` and `aria-describedby` the alert |
| `s11-d-sign-in-plain` | J01 | M8.3 → R8.4 | The base page, with neither Register nor an external login: only "Forgot your password?" under the button; Show password focused, with its tooltip |
| `s11-e-sign-in-password-shown` | J01 | M8.3 → R8.4 | The password shown as text; the button reads "Hide password" (`visibility_off`), focused, with its tooltip |
| `s11-f-sign-in-locked-out` | J01 | M8.3 → R8.4 | The lockout after six wrong passwords: the alert, the email kept, the password cleared, no field marked |
| `s11-g-mobile-390-sign-in-password-shown` | J01 | M8.3 → R8.4 | The base page at 390, password shown, a 44px toggle |
| `s11-h-sign-in-already-signed-in` | J01 | M8.3 → R8.4 | Log in while signed in: the h1, the site name, "You are already logged in." and Log out |

In this folder. J02–J04, J07 and J08 use the sign-in frame: the bundled image on the left (hidden at ≤768), the account
card on the right with the Zauber mark, an h1, a lede, and links underlined.

| Pages | Screen | Task | Shows |
|---|---|---|---|
| `j02-a-forgot-password` | J02 | M8.4 → R8.4 | "Forgot your password?": the lede, Email, Send reset link, Back to log in |
| `j02-b-forgot-password-sent` | J02 | M8.4 → R8.4 | The success status ("If the email matches an account, a password reset link has been sent.") and the back link; no form |
| `j02-c-reset-password` | J02 | M8.4 → R8.4 | "Reset your password": the lede, Email (filled from the link), New password and Confirm password (each with Show password), Reset password, the back link |
| `j02-d-reset-password-refused` | J02 | M8.4 → R8.4 | The summary alert, both passwords cleared, Confirm password in error with its field message (the compare rule) |
| `j02-e-reset-password-done` | J02 | M8.4 → R8.4 | "Your password has been reset. Log in with your new password.", Log in as a link; no form |
| `j02-f-reset-link-not-valid` | J02 | M8.4 → R8.4 | The error, Ask for a new link (to Forgot password) and Back to log in; no form |
| `j03-a-register` | J03 | M8.4 → R8.4 | "Create an account": Username, Email, Password (Show password), Register, "or", "Log in using your Microsoft account", the back link |
| `j03-b-register-refused` | J03 | M8.4 → R8.4 | The summary with two errors, and each message under Email and Password (`aria-invalid`, `aria-describedby`) |
| `j03-c-register-check-email` | J03 | M8.4 → R8.4 | The success status (when `SignInRequireConfirmedAccount` is on) and the back link; no form |
| `j03-d-confirm-email` | J03 | M8.4 → R8.4 | "Thank you for confirming your email." and Go to log in |
| `j03-e-confirm-email-failed` | J03 | M8.4 → R8.4 | "The confirmation link is not valid." and Go to log in |
| `j03-f-external-login-failed` | J03 | M8.4 → R8.4 | The h1 "Log in with Microsoft", the error (the wording with registration on) and the back link |
| `j04-a-access-denied` | J04 | M8.4 → R8.4 | As `../workspace/c17-c`: "Access denied", the lede and three links (the parts of the admin you can open, sign in with another account, the home page) |
| `j05-a-database-sqlite` | J05 | M8.4 → R8.5 | The installer: the rail (brand, the step list, the "anyone can install it" note, the version) and the centred 560px sheet. The database step with its defaults: SQLite, SQL Server and PostgreSQL as cards, File name, a connection string instead, Test the connection, Set up the database |
| `j05-b-database-sql-server-tested` | J05 | M8.4 → R8.5 | SQL Server's fields, with "Connected to the database …" |
| `j05-c-database-connection-string-failed` | J05 | M8.4 → R8.5 | PostgreSQL by connection string, with "Could not connect: …" as an alert |
| `j05-d-manual-configuration` | J05 | M8.4 → R8.5 | "One thing to do by hand": why, the two settings as `appsettings.json` and as environment variables, Open the installer again |
| `j05-e-administrator` | J05 | M8.4 → R8.5 | "Create the administrator": User name, Email address, Password with its rules under the label and the in-box toggle; Database done in the rail |
| `j05-f-your-site` | J05 | M8.4 → R8.5 | "Name your site": Site name, Language (a closed dropdown), Let visitors create accounts (off); Back, Continue |
| `j05-g-starter-content` | J05 | M8.4 → R8.5 | "Start with some content?": An empty site and the template's starter site as cards, the starter site chosen |
| `j05-h-review` | J05 | M8.4 → R8.5 | "Ready to install": every value; Back, Install ZauberCMS |
| `j05-i-install-refused` | J05 | M8.4 → R8.5 | The refusal notice above the part, the administrator part open, the password to type again |
| `j05-j-existing-site-administrator` | J05 | M8.4 → R8.5 | A database that already has pages (D500): three steps only, the lede "This database already has the site Fenwick Hale Architects, with 42 pages." |
| `j05-k-existing-site-review` | J05 | M8.4 → R8.5 | Its review: the site name with "Already in this database. Not changed." |
| `j05-l-installed-with-warnings` | J05 | M8.4 → R8.5 | Installed, with a list of warnings; every step done in the rail; Open the admin |
| `j05-m-database-unusable` | J05 | M8.4 → R8.5 | "The database cannot be used": the error and Try again |
| `j05-n-too-many-attempts` | J05 | M8.4 → R8.5 | "Too many attempts": wait, then Back to the installer |
| `j05-o-mobile-390-administrator` | J05 | M8.4 → R8.5 | The administrator step at 390: the rail is a top band of dots with only the current step's name; the buttons stack, the primary first and full width |
| `j06-a-admin-not-found` | J06 | M8.4 → R8.6 | An unknown address in Content: the shell and the Content sidebar (nothing selected); in the workspace, as `../workspace/c02-c`, `search_off`, "Page not found", one line, Go to Content |
| `j06-b-admin-no-access` | J06 | M8.4 → R8.6 | An Editor (Amara Okafor) opens Settings: the header lists only Content and Media, none current; no sidebar; a `lock` tile, "You don't have access to this section", "None of your roles opens **Settings**…", Go to Content (the user's first section) |
| `j07-a-admin-address-refused` | J07 | M8.4 → R8.6 | The IP allow-list refusal in the account card: "The admin isn't available here", the lede, "Your address 203.0.113.42", Go to the home page |
| `j08-a-not-found` | J08 | M8.4 → R8.4 | The site's 404: "We can't find that page", the lede, Go to the home page |
| `j08-b-missing-view` | J08 | M8.4 → R8.4 | "Missing view" and the line naming the page |
| `j08-c-new-site` | J08 | M8.4 → R8.4 | "New install": the text, Go to the admin (primary), the documentation link with its icon and "(opens in a new tab)" |

Stylesheets: every page loads Radzen's `standard(-dark).css`, `zauber-theme.css`, `../css/zauber-components.css` and
`../css/zauber-surface.css`; then `../screens-05-12/css/zauber-screens.css` for the account card (`.zs-auth`,
`.zs-field`, `.zs-pw`, `.zs-check`, `.zs-or`, `.zs-ext`, `.zs-formerr`) on every page but J06, which loads
`../workspace/css/zauber-ws-states.css` (`.zws-state`) instead; then `css/zauber-account.css` last (prefix `zj-`: the
status tones `.zj-ok` and `.zj-warn`, field messages, Show password, the link lists, the installer's rail, sheet, choice
cards and buttons, the shell with no section for `j06-b`, ≤768). The new `s11-*` pages load it too. The account card stays
in `zauber-screens.css` (M0.9 left it there): its art panel uses literal colours (`#12141C`, `#fff`, an rgba shadow) until
it has colour tokens (RV-47).

## Decisions (Umbraco basis; ROADMAP decision register)

Umbraco's account pages are under `src/Umbraco.Web.UI.Login/src/`; its installer and back office under
`src/Umbraco.Web.UI.Client/src/` (`apps/…`, `packages/…`).

- **RV-11 and RV-44, one layout for every account page:** the image and the card, as Umbraco's auth layout
  (`components/layouts/auth-layout.element.ts`); the image is bundled and a site replaces the layout through
  `IAccountLayout`.
- **RV-44, Show password:** an icon button inside the box, its label switching between "Show password" and "Hide
  password" (`auth.element.ts:294-300`, `localization/lang/en.ts:57-58`), on every password box (sign in, register, both on
  reset); RV-11: a small script adds it, since the pages are static.
- **RV-44, forgot password:** heading, instruction, Email, submit and back, then a confirmation with no form
  (`components/pages/reset-password.page.element.ts:38-98`, `components/layouts/confirmation-layout.element.ts`).
- **RV-44, reset password:** New password and Confirm password, each with the toggle
  (`components/layouts/new-password-layout.element.ts:150-202`).
- **RV-44, a link that is not valid:** the message and the back link, no form (`auth.element.ts:365-367`).
- **RV-44, Back to log in:** with a back arrow on every secondary page (`components/back-to-login-button.element.ts`).
- **RV-44, external login:** the button carries the sentence ("Log in using your {0} account", as Umbraco's
  `auth_signInWith`, `localization/lang/en.ts`) and no icon: an authentication scheme has none.
- **RV-44, the installer:** a rail and a sheet (`apps/installer/shared/layout/installer-layout.element.ts`); Back on the
  left, the primary on the right (`apps/installer/database/installer-database.element.ts:385-388, 441-448`); the password
  box with its toggle (`apps/installer/user/installer-user.element.ts:92-101`). Our step list stays (guide §7.10). A
  database that already has pages asks only for the administrator (D500).
- **RV-44, admin 404 and 403:** the 404 keeps the shell and shows a not-found view in the main area
  (`packages/core/router/route/not-found/route-not-found.element.ts`, `apps/backoffice/components/backoffice-main.element.ts:75-78`);
  a refused section shows the shell with no sidebar and guide §7.9's wording.
- **RV-11, the IP refusal:** a page in the account card, not a bare 403.
- **RV-47, shared CSS:** the account card (`.zs-auth` and its parts) waits for colour tokens for its art panel; the
  success and warning tones (`.zj-ok`, `.zj-warn`) become an `ok` tone on the shared `.zauber-alert`, beside `warn`.

## Build notes (what the code must change to match)

`ZC/` = `ZauberCMS.Components/`.

- **R8.4, layout:** `ZC/Pages/BlankLayout.razor:20-23` (one card) becomes the split; the h1, lede, fields (44px, label
  above), alerts and links as `../screens-05-12/s11-b`.
- **R8.4, bug: the password is sent back in the page.** After a refused post a static SSR `InputText type="password"`
  renders the posted value into the HTML: clear `Password` and `ConfirmPassword` before rendering, on Login, Register and
  Reset; test `AccountTests.Refused_post_does_not_send_the_password_back`.
- **R8.4, pages:** Forgot password's h1 is `account_enterEmail` today (`ZC/Account/Pages/ForgotPassword.razor:14`): it
  becomes `account_forgotPassword`, with the lede and Send reset link; the form goes after the send. Reset password's
  placeholders go (`ResetPassword.razor:30, 35`; guide §6.2); a missing or bad code (`:70-78`), and a done reset, show no
  form. Register's h1 is "Create an account" (`Register.razor:47`). ExternalLogin's title is `account_register` and it has
  no h1 (`ExternalLogin.razor:18`): both become "Log in with {provider}". `StatusMessage` (`ZC/Account/Shared/StatusMessage.razor:71`)
  shows an icon per kind, with a success tone. NewSite drops its separate logo (the card has the mark).
- **R8.5:** no static files before install: serve `zauber-theme.css`, Radzen's CSS and the icon font from the middleware
  as it serves the font (D365), or inline the subset in `InstallerAssets`; the eye and notice icons are inline SVG. Dark
  follows `prefers-color-scheme`, and the admin's theme cookie when present. The text Show/Hide buttons
  (`ZauberCMS.Core/Installer/Components/InstallerDatabaseStep.razor:72`, `InstallerSetupStep.razor:40`) become the in-box
  toggle. A failed Test the connection is `role="alert"` (today both outcomes are `role="status"`,
  `InstallerNotices.razor:21`). **Bug:** `PaneState` (`InstallerPage.razor:97-100`) draws "Installed with warnings" with
  Administrator to Review still to do (drawn all done, `j05-l`), and "Too many attempts" with a database configured as all
  done (drawn Database done and the rest to do, `j05-n`). `Docs/Installer.md` ("Request flow": the installer's look)
  describes the old look: update it with R8.5.
- **R8.6:** `ZauberCMS.Core/Membership/Middleware/AdminAccessMiddleware.cs:48-54` ends an IP refusal with a bare 403: render
  `j07-a` with status 403, outside an `/admin` route (through `HtmlRenderer`, as the installer does, or by re-executing a
  static `/Account/…` page); the address is `context.Connection.RemoteIpAddress` after forwarded headers.
  `ZC/Account/Shared/RedirectNotAuthorized.razor:10-15` sends a signed-in user to Access denied: a user with a section sees
  `j06-b` instead (also from `ForbidAsync`); a user with none, and a refused page outside the admin, still see J04.
  `ZauberCMS/Components/Routes.razor` gets a not-found route under `/admin`, shown in `SectionLayout` with the sidebar of
  the section whose `IndexUrl` the path is under (none when it is under no section). `Docs/AdminUI.md` "Access" says what
  a refused plugin page now shows.

## Not drawn or left out

- **Not drawn:** the installer's no-script fallback (every part on one page) and its busy Install button ("Installing…",
  guide §6.1); a CAPTCHA provider's component on Register (none ships; it goes above the button); registration off (the
  site's 404, `j08-a`); the admin 404 for an address under no section (the same view with no sidebar).
- J04 keeps the links of `../workspace/c17-c` (`.zj-links` is a copy of `.zpub-links`).
- `j06-b` signs in as an Editor because an administrator opens every section.

## Strings

New or changed `.resx` keys (Components `Account.resx` unless noted). The pages show the wording. R1.8 takes the
sentence-case changes; new keys come with their task. J01's own keys go with the sign-in pages
(`../screens-05-12/README.md`); those the pages here reuse are below.

- **R8.4, changed:** `account_resetYourPassword` "Reset your password" (no full stop); `account_createAccount` "Create a
  new account." → "Create an account"; `account_goToLoginPage` "Go to the Login Page" → "Go to log in";
  `account_resetCodeMissing` → "The reset link is not complete. Ask for a new one."; `account_confirmationCheckFailed` →
  "The confirmation link is not complete."; `account_notFoundTitle` "404 Missing Page" → "Page not found";
  `account_notFound` "Whooops, we can't find that page!" → "We can't find that page"; `account_missingView` → "Missing
  view"; `account_missingViewDetail` → "The page '{0}' has no view: none is selected for it, or the one selected has been
  deleted."; `account_newInstall` → "New install"; `account_newSiteNoContent` → "There's no content yet. Sign in to the
  admin with the administrator account you created when you installed the site.". Core `Membership.resx`:
  `membership_passwordResetDone` → "Your password has been reset. {0}Log in{1} with your new password.";
  `membership_checkEmailToConfirm` gets a full stop; `membership_fieldInvalidEmail` → "Enter a valid email address.";
  `membership_fieldLengthBetween_other` → "The {1} must be at least {2} and at most {0} characters long.".
- **R8.4, new:** `account_showPassword` "Show password"; `account_hidePassword` "Hide password"; `account_or` "or";
  `account_forgotPasswordLead` "Enter the email address of your account. We'll send you a link to reset your password.";
  `account_sendResetLink` "Send reset link"; `account_backToLogIn` "Back to log in"; `account_resetPasswordLead` "Choose a
  new password for your account."; `account_newPassword` "New password"; `account_askForNewLink` "Ask for a new link";
  `account_logInWithProviderHeading` "Log in with {0}"; `account_notFoundDetail` "The address may be mistyped, or the page
  has moved or been removed."; `account_opensInNewTab` "(opens in a new tab)".
- **R8.4, reused:** `account_forgotPassword` (Forgot password's h1), `account_logInWithProvider` (the external login
  button), `account_register`, `account_resetCodeInvalid` (`j02-f`).
- **R8.4, no longer used:** `account_enterEmail`, `account_reset`, and the placeholders `account_enterPassword` and
  `account_confirmPasswordPlaceholder`.
- **R8.5** (Core `Installer.resx`): new `installer_showPassword` "Show password", `installer_hidePassword` "Hide
  password", `installer_stepDone` ", done" (visually hidden); `installer_show` and `installer_hide` are no longer used once
  the toggle is an icon. The busy Install button needs an "Installing…" key.
- **R8.6** (`Layout.resx`, J06): new `layout_pageNotFound` "Page not found"; `layout_pageNotFoundDetail` "There's no admin
  page at this address in {0}. The link may be out of date."; `layout_goToSection` "Go to {0}"; `layout_noSectionAccess`
  "You don't have access to this section"; `layout_noSectionAccessDetail` "None of your roles opens {0}. If you need it,
  ask an administrator to give one of your roles access.". J07 (`Account.resx`): new `account_adminAddressRefused` "The
  admin isn't available here"; `account_adminAddressRefusedDetail` "The admin opens only from the network addresses this
  site allows. To use it from here, ask an administrator to add your address."; `account_yourAddress` "Your address".
