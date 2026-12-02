using Microsoft.AspNetCore.Components;

namespace ZauberCMS.Core.Installer.Components;

/// <summary>
/// The installer's stylesheet, inline icons and script. They are written into the page: the installer runs before the
/// site has a database or static files, so it must not depend on static stylesheets, an icon font or a CDN. Its one
/// external file is the admin's Inter font, which <see cref="Middleware.InstallerMiddleware"/> serves itself
/// (<see cref="FontPath"/>); without it the page falls back to the system's sans-serif.
/// </summary>
internal static class InstallerAssets
{
    /// <summary>
    /// The admin's font (Inter Variable, which Radzen.Blazor ships and the admin's zauber-theme.css loads from this
    /// address), served by the installer itself because it runs before the site's static files (Roadmap D365, D507).
    /// Once the site is installed the static files serve the same address.
    /// </summary>
    public const string FontPath = "/_content/Radzen.Blazor/fonts/InterVariable.woff2";

    /// <summary>The <c>@font-face</c> for <see cref="FontPath"/> at <paramref name="fontUrl"/> (the path base and the path, URL-escaped).</summary>
    public static string FontFace(string fontUrl) =>
        "@font-face { font-family: \"Inter\"; src: url(\"" + fontUrl + "\") format(\"woff2-variations\"), " +
        "url(\"" + fontUrl + "\") format(\"woff2\"); font-weight: 100 900; font-style: normal; font-display: swap; }\n";

    // Inline SVGs (Material Symbols Outlined paths) so notices, password toggles and the language select need no icon font
    // or data-URI background images (the installer's CSP is default-src 'none').
    public static readonly MarkupString ErrorIcon = new(
        "<svg class=\"notice-icon\" viewBox=\"0 0 24 24\" aria-hidden=\"true\" focusable=\"false\">" +
        "<path fill=\"currentColor\" d=\"M11 15h2v2h-2v-2Zm0-8h2v6h-2V7Zm.99-5C6.47 2 2 6.48 2 12s4.47 10 9.99 10C17.52 22 22 17.52 22 12S17.52 2 11.99 2ZM12 20c-4.42 0-8-3.58-8-8s3.58-8 8-8 8 3.58 8 8-3.58 8-8 8Z\"/>" +
        "</svg>");

    public static readonly MarkupString FieldErrorIcon = new(
        "<svg class=\"field-error-icon\" viewBox=\"0 0 24 24\" aria-hidden=\"true\" focusable=\"false\">" +
        "<path fill=\"currentColor\" d=\"M11 15h2v2h-2v-2Zm0-8h2v6h-2V7Zm.99-5C6.47 2 2 6.48 2 12s4.47 10 9.99 10C17.52 22 22 17.52 22 12S17.52 2 11.99 2ZM12 20c-4.42 0-8-3.58-8-8s3.58-8 8-8 8 3.58 8 8-3.58 8-8 8Z\"/>" +
        "</svg>");

    public static readonly MarkupString SuccessIcon = new(
        "<svg class=\"notice-icon\" viewBox=\"0 0 24 24\" aria-hidden=\"true\" focusable=\"false\">" +
        "<path fill=\"currentColor\" d=\"M16.59 7.58 10 14.17l-3.59-3.58L5 12l5 5 8-8-1.41-1.42ZM12 2C6.48 2 2 6.48 2 12s4.48 10 10 10 10-4.48 10-10S17.52 2 12 2Zm0 18c-4.41 0-8-3.59-8-8s3.59-8 8-8 8 3.59 8 8-3.59 8-8 8Z\"/>" +
        "</svg>");

    public static readonly MarkupString EyeIcons = new(
        "<svg class=\"icon-show\" viewBox=\"0 0 24 24\" aria-hidden=\"true\" focusable=\"false\">" +
        "<path fill=\"currentColor\" d=\"M12 6.5c3.79 0 7.17 2.13 8.82 5.5-1.65 3.37-5.03 5.5-8.82 5.5S4.83 15.37 3.18 12C4.83 8.63 8.21 6.5 12 6.5m0-2C7 4.5 2.73 7.61 1 12c1.73 4.39 6 7.5 11 7.5s9.27-3.11 11-7.5c-1.73-4.39-6-7.5-11-7.5Zm0 5a2.5 2.5 0 1 1 0 5 2.5 2.5 0 0 1 0-5m0-2c-2.48 0-4.5 2.02-4.5 4.5s2.02 4.5 4.5 4.5 4.5-2.02 4.5-4.5-2.02-4.5-4.5-4.5Z\"/>" +
        "</svg>" +
        "<svg class=\"icon-hide\" viewBox=\"0 0 24 24\" aria-hidden=\"true\" focusable=\"false\">" +
        "<path fill=\"currentColor\" d=\"M12 6.5c3.79 0 7.17 2.13 8.82 5.5a10.2 10.2 0 0 1-2.55 3.32l1.42 1.42A11.84 11.84 0 0 0 23 12c-1.73-4.39-6-7.5-11-7.5-1.4 0-2.74.25-3.98.7l1.64 1.64A8.3 8.3 0 0 1 12 6.5Zm-9.19-2.81L1.39 5.11l2.29 2.29A11.84 11.84 0 0 0 1 12c1.73 4.39 6 7.5 11 7.5 1.55 0 3.03-.3 4.38-.84l2.5 2.5 1.41-1.41L2.81 3.69ZM12 17.5c-3.79 0-7.17-2.13-8.82-5.5a10.2 10.2 0 0 1 1.94-2.74l2.47 2.47A4.46 4.46 0 0 0 7.5 12c0 2.48 2.02 4.5 4.5 4.5.54 0 1.05-.1 1.53-.27l1.68 1.68c-1 .38-2.08.59-3.21.59Zm0-8c-.21 0-.42.03-.62.08l3.04 3.04c.05-.2.08-.41.08-.62 0-1.38-1.12-2.5-2.5-2.5Z\"/>" +
        "</svg>");

    public static readonly MarkupString ChevronIcon = new(
        "<svg class=\"select-chevron\" viewBox=\"0 0 24 24\" aria-hidden=\"true\" focusable=\"false\">" +
        "<path fill=\"currentColor\" d=\"M16.59 8.59 12 13.17 7.41 8.59 6 10l6 6 6-6-1.41-1.41Z\"/>" +
        "</svg>");

    // Token-driven subset of ZauberCMS's design system (Docs/ui-ux/tokens/tokens.json, R8.5, account/j05-a..j05-o),
    // written inline because no static files exist before install (Roadmap D365, D506, D507).
    // Dark mode honours the admin theme cookie (data-zauber-theme="dark" | "light") and otherwise follows
    // prefers-color-scheme: dark.
    public const string Css = """
        :root {
          color-scheme: light;
          --zauber-color-canvas: #F4F5F7;
          --zauber-color-surface: #FFFFFF;
          --zauber-color-surface-alt: #F9FAFB;
          --zauber-color-surface-hover: #EEF0F3;
          --zauber-color-divider: #E4E6EB;
          --zauber-color-border-control: #848A9A;
          --zauber-color-border-control-hover: #5B6170;
          --zauber-color-text-title: #12141C;
          --zauber-color-text: #2B2F3A;
          --zauber-color-text-secondary: #555B6A;
          --zauber-color-text-tertiary: #60667A;
          --zauber-color-accent: #3B55E6;
          --zauber-color-accent-hover: #2F47CC;
          --zauber-color-accent-pressed: #263CB0;
          --zauber-color-accent-tint: #ECEFFE;
          --zauber-color-on-accent: #FFFFFF;
          --zauber-color-on-accent-tint: #2236B0;
          --zauber-color-positive: #0E7A46;
          --zauber-color-positive-text: #0E7A46;
          --zauber-color-positive-tint: #E7F4EC;
          --zauber-color-on-positive-tint: #0B5E36;
          --zauber-color-danger: #C62B3B;
          --zauber-color-danger-text: #C62B3B;
          --zauber-color-danger-tint: #FCECEE;
          --zauber-color-on-danger-tint: #A3202F;
          --zauber-color-header-bg: #121527;
          --zauber-color-header-text: #A9AFC2;
          --zauber-color-header-text-active: #FFFFFF;
          --zauber-color-header-hover: #1E2236;
          --zauber-color-spark: #F2B544;
          --zauber-color-focus: #3B55E6;
          --zauber-font-sans: "Inter", "Segoe UI", system-ui, -apple-system, sans-serif;
          --zauber-font-features: "cv11", "ss01";
          --zauber-font-mono: ui-monospace, "Cascadia Mono", "Segoe UI Mono", Menlo, monospace;
          --zauber-type-display: 600 24px/32px;
          --zauber-type-body: 400 14px/20px;
          --zauber-type-label: 500 14px/20px;
          --zauber-type-small: 400 13px/18px;
          --zauber-space-1: 4px;
          --zauber-space-2: 8px;
          --zauber-space-3: 12px;
          --zauber-space-4: 16px;
          --zauber-space-5: 20px;
          --zauber-space-6: 24px;
          --zauber-space-7: 32px;
          --zauber-space-8: 40px;
          --zauber-space-9: 48px;
          --zauber-space-10: 64px;
          --zauber-space-icon-gap: 6px;
          --zauber-space-button-inline: 14px;
          --zauber-radius-sm: 4px;
          --zauber-radius-md: 6px;
          --zauber-radius-lg: 8px;
          --zauber-radius-full: 999px;
          --zauber-size-icon: 20px;
          --zauber-size-icon-sm: 18px;
          --zauber-size-touch-target: 44px;
          --zauber-focus-width: 2px;
          --zauber-focus-offset: 2px;
          --zauber-motion-fast: 120ms cubic-bezier(0.2, 0, 0, 1);
          --zauber-motion-spin: 800ms linear;
          --zauber-opacity-disabled: 0.45;
        }
        :root[data-zauber-theme="dark"] {
          color-scheme: dark;
          --zauber-color-canvas: #09090B;
          --zauber-color-surface: #18181B;
          --zauber-color-surface-alt: #1C1C1F;
          --zauber-color-surface-hover: #27272A;
          --zauber-color-divider: rgba(255,255,255,0.1);
          --zauber-color-border-control: #71717A;
          --zauber-color-border-control-hover: #A1A1AA;
          --zauber-color-text-title: #FAFAFA;
          --zauber-color-text: #E4E4E7;
          --zauber-color-text-secondary: #A1A1AA;
          --zauber-color-text-tertiary: #8B8B94;
          --zauber-color-accent: #4A63E8;
          --zauber-color-accent-hover: #3F59DA;
          --zauber-color-accent-pressed: #3650CC;
          --zauber-color-accent-tint: #27272A;
          --zauber-color-on-accent-tint: #FAFAFA;
          --zauber-color-positive: #13804B;
          --zauber-color-positive-text: #5FD394;
          --zauber-color-positive-tint: #1A2E25;
          --zauber-color-on-positive-tint: #8EE3B4;
          --zauber-color-danger: #D0384A;
          --zauber-color-danger-text: #FF6467;
          --zauber-color-danger-tint: #342124;
          --zauber-color-on-danger-tint: #FFB3BA;
          --zauber-color-header-bg: #09090B;
          --zauber-color-header-text: #A1A1AA;
          --zauber-color-header-text-active: #FAFAFA;
          --zauber-color-header-hover: #18181B;
          --zauber-color-focus: #7185F4;
        }
        @media (prefers-color-scheme: dark) {
          :root:not([data-zauber-theme="light"]) {
            color-scheme: dark;
            --zauber-color-canvas: #09090B;
            --zauber-color-surface: #18181B;
            --zauber-color-surface-alt: #1C1C1F;
            --zauber-color-surface-hover: #27272A;
            --zauber-color-divider: rgba(255,255,255,0.1);
            --zauber-color-border-control: #71717A;
            --zauber-color-border-control-hover: #A1A1AA;
            --zauber-color-text-title: #FAFAFA;
            --zauber-color-text: #E4E4E7;
            --zauber-color-text-secondary: #A1A1AA;
            --zauber-color-text-tertiary: #8B8B94;
            --zauber-color-accent: #4A63E8;
            --zauber-color-accent-hover: #3F59DA;
            --zauber-color-accent-pressed: #3650CC;
            --zauber-color-accent-tint: #27272A;
            --zauber-color-on-accent-tint: #FAFAFA;
            --zauber-color-positive: #13804B;
            --zauber-color-positive-text: #5FD394;
            --zauber-color-positive-tint: #1A2E25;
            --zauber-color-on-positive-tint: #8EE3B4;
            --zauber-color-danger: #D0384A;
            --zauber-color-danger-text: #FF6467;
            --zauber-color-danger-tint: #342124;
            --zauber-color-on-danger-tint: #FFB3BA;
            --zauber-color-header-bg: #09090B;
            --zauber-color-header-text: #A1A1AA;
            --zauber-color-header-text-active: #FAFAFA;
            --zauber-color-header-hover: #18181B;
            --zauber-color-focus: #7185F4;
          }
        }

        *, *::before, *::after { box-sizing: border-box; }
        html { -webkit-text-size-adjust: 100%; }
        body {
          margin: 0;
          min-height: 100vh;
          display: grid;
          grid-template-columns: 336px minmax(0, 1fr);
          font: var(--zauber-type-body) var(--zauber-font-sans);
          font-feature-settings: var(--zauber-font-features);
          color: var(--zauber-color-text);
          background: var(--zauber-color-surface);
        }

        .zauber-sr-only {
          position: absolute;
          width: 1px;
          height: 1px;
          padding: 0;
          margin: -1px;
          overflow: hidden;
          clip: rect(0, 0, 0, 0);
          white-space: nowrap;
          border: 0;
        }
        [hidden], .zauber-sr-only[hidden] { display: none; }

        /* Left rail: brand, steps, security note, version (header tokens) */
        .rail {
          display: flex;
          flex-direction: column;
          padding: var(--zauber-space-8) var(--zauber-space-7) var(--zauber-space-7);
          background: var(--zauber-color-header-bg);
          color: var(--zauber-color-header-text);
        }
        :root[data-zauber-theme="dark"] .rail { border-inline-end: 1px solid var(--zauber-color-divider); }
        @media (prefers-color-scheme: dark) {
          :root:not([data-zauber-theme="light"]) .rail { border-inline-end: 1px solid var(--zauber-color-divider); }
        }
        .brand {
          display: inline-flex;
          align-items: center;
          gap: 10px;
          font-weight: 600;
          font-size: 17px;
          line-height: 24px;
          color: var(--zauber-color-header-text-active);
        }
        .brand svg { width: 36px; height: 24px; fill: var(--zauber-color-spark); flex: none; }

        .steps { list-style: none; margin: var(--zauber-space-9) 0 0; padding: 0; }
        .steps li {
          position: relative;
          padding: 0 0 28px 32px;
          font: var(--zauber-type-body) var(--zauber-font-sans);
          color: var(--zauber-color-header-text);
        }
        .steps li::before {
          content: "";
          position: absolute;
          left: 4px;
          top: 5px;
          width: 10px;
          height: 10px;
          box-sizing: border-box;
          border: 1.5px solid currentColor;
          border-radius: var(--zauber-radius-full);
        }
        .steps li::after {
          content: "";
          position: absolute;
          left: 8.5px;
          top: 21px;
          bottom: 5px;
          width: 1px;
          background: var(--zauber-color-header-hover);
        }
        .steps li:last-child { padding-bottom: 0; }
        .steps li:last-child::after { display: none; }
        .steps li[data-state="done"] { color: var(--zauber-color-header-text-active); }
        .steps li[data-state="done"]::before {
          background: var(--zauber-color-header-text-active);
          border-color: var(--zauber-color-header-text-active);
        }
        .steps li[data-state="current"] { color: var(--zauber-color-header-text-active); font-weight: 600; }
        /* The star from the tip of the wand marks the step you are on */
        .steps li[data-state="current"]::before {
          left: -1px;
          top: 0;
          width: 20px;
          height: 20px;
          border: 0;
          border-radius: 0;
          background: var(--zauber-color-spark);
          clip-path: polygon(50% 0, 61% 39%, 100% 50%, 61% 61%, 50% 100%, 39% 61%, 0 50%, 39% 39%);
        }
        .steps small {
          display: block;
          font: var(--zauber-type-small) var(--zauber-font-sans);
          color: var(--zauber-color-header-text);
        }
        .rail-note {
          margin-top: auto;
          padding-top: var(--zauber-space-8);
          font: var(--zauber-type-small) var(--zauber-font-sans);
          color: var(--zauber-color-header-text);
        }
        .rail-note p { margin: 0 0 var(--zauber-space-2); }
        .rail-note p:last-child { margin-bottom: 0; }

        /* Right sheet: centred 560px column on surface */
        main {
          display: flex;
          flex-direction: column;
          align-items: center;
          justify-content: flex-start;
          padding: var(--zauber-space-10) var(--zauber-space-8);
          background: var(--zauber-color-surface);
        }
        .sheet { width: 100%; max-width: 560px; }
        h1 {
          margin: 0 0 6px;
          font: var(--zauber-type-display) var(--zauber-font-sans);
          letter-spacing: -0.015em;
          color: var(--zauber-color-text-title);
        }
        h1:focus { outline: none; }
        .lead {
          margin: 0 0 var(--zauber-space-7);
          max-width: 520px;
          font: var(--zauber-type-body) var(--zauber-font-sans);
          color: var(--zauber-color-text-secondary);
        }
        h1 + .notice, h1 + form, h1 + p.text { margin-top: var(--zauber-space-5); }
        p.text {
          margin: 0 0 var(--zauber-space-4);
          font: var(--zauber-type-body) var(--zauber-font-sans);
          color: var(--zauber-color-text);
          overflow-wrap: anywhere;
        }
        code {
          font: var(--zauber-type-small) var(--zauber-font-mono);
          padding: 1px 4px;
          border-radius: var(--zauber-radius-sm);
          background: var(--zauber-color-surface-hover);
          color: var(--zauber-color-text-title);
        }

        /* Form, fields and help under labels */
        form { display: flex; flex-direction: column; gap: var(--zauber-space-5); }
        .fields, .for-fields, .for-login { display: flex; flex-direction: column; gap: var(--zauber-space-5); }
        .field { display: flex; flex-direction: column; gap: var(--zauber-space-icon-gap); }
        .field > label, .legend {
          display: block;
          font: var(--zauber-type-label) var(--zauber-font-sans);
          color: var(--zauber-color-text-title);
          margin: 0;
        }
        .hint {
          margin: 0;
          font: var(--zauber-type-small) var(--zauber-font-sans);
          color: var(--zauber-color-text-secondary);
        }
        .fieldset-hint { margin-top: var(--zauber-space-2); }
        .field-error {
          display: flex;
          gap: var(--zauber-space-icon-gap);
          align-items: flex-start;
          margin: 0;
          font: var(--zauber-type-small) var(--zauber-font-sans);
          color: var(--zauber-color-danger-text);
        }
        .field-error[hidden] { display: none; }
        .field-error-icon { width: 16px; height: 16px; margin-top: 1px; flex: none; }

        input[type="text"],
        input[type="email"],
        input[type="password"],
        input[type="number"],
        select,
        textarea {
          width: 100%;
          height: var(--zauber-size-touch-target);
          padding: 0 var(--zauber-space-3);
          font: var(--zauber-type-body) var(--zauber-font-sans);
          color: var(--zauber-color-text);
          background: var(--zauber-color-surface);
          border: 1px solid var(--zauber-color-border-control);
          border-radius: var(--zauber-radius-md);
        }
        input::placeholder, textarea::placeholder { color: var(--zauber-color-text-tertiary); }
        textarea {
          height: auto;
          min-height: 88px;
          padding: 10px var(--zauber-space-3);
          resize: vertical;
          font: var(--zauber-type-small) var(--zauber-font-mono);
        }
        input:hover, select:hover, textarea:hover { border-color: var(--zauber-color-border-control-hover); }
        input:focus, select:focus, textarea:focus {
          border-color: var(--zauber-color-focus);
          outline: var(--zauber-focus-width) solid var(--zauber-color-focus);
          outline-offset: var(--zauber-focus-offset);
        }
        input[aria-invalid="true"] {
          border-color: var(--zauber-color-danger);
          box-shadow: 0 0 0 1px var(--zauber-color-danger);
        }
        input[aria-invalid="true"]:hover, input[aria-invalid="true"]:focus {
          border-color: var(--zauber-color-danger);
        }
        :focus-visible {
          outline: var(--zauber-focus-width) solid var(--zauber-color-focus);
          outline-offset: var(--zauber-focus-offset);
        }

        /* Select with inline chevron (CSP default-src 'none' forbids data-URI backgrounds) */
        .select-wrap { position: relative; display: block; }
        .select-wrap select { appearance: none; padding-inline-end: 36px; cursor: pointer; }
        .select-chevron {
          position: absolute;
          right: 10px;
          top: 50%;
          transform: translateY(-50%);
          width: var(--zauber-size-icon);
          height: var(--zauber-size-icon);
          color: var(--zauber-color-text-secondary);
          pointer-events: none;
        }

        /* Show password: in-box icon toggle (40px inside 44px input on desktop; 44px at <=768px) */
        .pw { position: relative; display: block; }
        .pw input { padding-inline-end: var(--zauber-size-touch-target); }
        .pw-toggle {
          position: absolute;
          right: 2px;
          top: 2px;
          width: 40px;
          height: 40px;
          min-width: 40px;
          min-height: 40px;
          padding: 0;
          border: 0;
          border-radius: var(--zauber-radius-md);
          background: transparent;
          color: var(--zauber-color-text-secondary);
          display: inline-flex;
          align-items: center;
          justify-content: center;
          cursor: pointer;
        }
        .pw-toggle:hover { background: var(--zauber-color-surface-hover); color: var(--zauber-color-text-title); }
        .pw-toggle:focus-visible {
          outline: var(--zauber-focus-width) solid var(--zauber-color-focus);
          outline-offset: -2px;
        }
        .pw-toggle svg { width: var(--zauber-size-icon-sm); height: var(--zauber-size-icon-sm); }
        .pw-toggle[data-shown="1"] .icon-show { display: none; }
        .pw-toggle:not([data-shown="1"]) .icon-hide { display: none; }

        .pair { display: grid; grid-template-columns: minmax(0, 1fr) 128px; gap: var(--zauber-space-4); }

        /* Choice cards with visible radios (database and starter content) */
        fieldset { border: 0; padding: 0; margin: 0; min-width: 0; }
        legend.legend { padding: 0; margin: 0 0 var(--zauber-space-icon-gap); }
        .choices { display: grid; gap: var(--zauber-space-3); }
        .choices.across { grid-template-columns: repeat(3, minmax(0, 1fr)); }
        .choice {
          position: relative;
          display: block;
          padding: 14px 14px 14px 42px;
          border: 1px solid var(--zauber-color-border-control);
          border-radius: var(--zauber-radius-lg);
          background: var(--zauber-color-surface);
          cursor: pointer;
        }
        .choice:hover { border-color: var(--zauber-color-border-control-hover); }
        .choice input {
          position: absolute;
          left: 14px;
          top: 15px;
          width: 18px;
          height: 18px;
          margin: 0;
          accent-color: var(--zauber-color-accent);
          cursor: pointer;
        }
        .choice input:focus-visible { outline: none; }
        .choice b {
          display: block;
          margin-bottom: 2px;
          font: var(--zauber-type-label) var(--zauber-font-sans);
          color: var(--zauber-color-text-title);
        }
        .choice span {
          display: block;
          font: var(--zauber-type-small) var(--zauber-font-sans);
          color: var(--zauber-color-text-secondary);
        }
        .choice:has(input:checked) {
          border-color: var(--zauber-color-accent);
          box-shadow: inset 0 0 0 1px var(--zauber-color-accent);
          background: var(--zauber-color-accent-tint);
        }
        .choice:has(input:checked) span { color: var(--zauber-color-on-accent-tint); }
        .choice:has(input:focus-visible) {
          outline: var(--zauber-focus-width) solid var(--zauber-color-focus);
          outline-offset: var(--zauber-focus-offset);
        }
        @media (forced-colors: active) {
          .choice:has(input:checked) { outline: 3px solid Highlight; outline-offset: -3px; }
        }

        /* Checkboxes with label and help beside them */
        .check {
          display: grid;
          grid-template-columns: 18px minmax(0, 1fr);
          gap: 2px var(--zauber-space-3);
          align-items: start;
        }
        .check input {
          width: 18px;
          height: 18px;
          margin: 3px 0 0;
          accent-color: var(--zauber-color-accent);
          cursor: pointer;
        }
        .check label {
          display: inline-flex;
          align-items: center;
          min-height: var(--zauber-space-6);
          font: var(--zauber-type-label) var(--zauber-font-sans);
          color: var(--zauber-color-text-title);
          cursor: pointer;
        }
        .check .hint { grid-column: 2; }

        /* Database provider field visibility, with or without script */
        @supports selector(:has(*)) {
          .for-sqlite, .for-sqlserver, .for-postgresql, .for-server, .for-string { display: none; }
          form:has(#db-sqlite:checked) .field.for-sqlite,
          form:has(#db-sqlserver:checked) .field.for-server,
          form:has(#db-postgresql:checked) .field.for-server,
          form:has(#db-sqlserver:checked) .for-login,
          form:has(#db-postgresql:checked) .for-login,
          form:has(#db-string:checked) .field.for-string { display: flex; }
          form:has(#db-sqlserver:checked) .hint.for-sqlserver { display: block; }
          form:has(#db-sqlserver:checked) .pair.for-server,
          form:has(#db-postgresql:checked) .pair.for-server,
          form:has(#db-sqlserver:checked) .check.for-sqlserver { display: grid; }
          form:has(#db-string:checked) .for-fields { display: none; }
          form:has(#db-integrated:checked):has(#db-sqlserver:checked) .for-login { display: none; }
          form:has(#db-sqlserver:checked) .pair.for-server { grid-template-columns: minmax(0, 1fr); }
          form:has(#db-sqlserver:checked) .for-port { display: none; }
        }

        /* Action row: Back (tertiary) on left; secondary and primary on right */
        .actions {
          display: flex;
          align-items: center;
          gap: var(--zauber-space-3);
          margin-top: var(--zauber-space-6);
        }
        form > .actions { margin-top: var(--zauber-space-3); }
        .actions-grow { flex: 1; }
        .btn-primary, .btn-secondary, .btn-tertiary {
          height: var(--zauber-size-touch-target);
          padding: 0 var(--zauber-space-button-inline);
          border-radius: var(--zauber-radius-md);
          font: var(--zauber-type-body) var(--zauber-font-sans);
          font-weight: 500;
          letter-spacing: 0;
          text-transform: none;
          white-space: nowrap;
          display: inline-flex;
          align-items: center;
          justify-content: center;
          gap: var(--zauber-space-icon-gap);
          cursor: pointer;
          text-decoration: none;
        }
        .btn-primary {
          background: var(--zauber-color-accent);
          color: var(--zauber-color-on-accent);
          border: 1px solid var(--zauber-color-accent);
        }
        .btn-primary:hover {
          background: var(--zauber-color-accent-hover);
          border-color: var(--zauber-color-accent-hover);
        }
        .btn-primary:active {
          background: var(--zauber-color-accent-pressed);
          border-color: var(--zauber-color-accent-pressed);
        }
        .btn-secondary {
          background: var(--zauber-color-surface);
          color: var(--zauber-color-text);
          border: 1px solid var(--zauber-color-border-control);
        }
        .btn-secondary:hover {
          background: var(--zauber-color-surface-hover);
          border-color: var(--zauber-color-border-control-hover);
        }
        .btn-tertiary {
          background: transparent;
          color: var(--zauber-color-text);
          border: 1px solid transparent;
        }
        .btn-tertiary:hover {
          background: var(--zauber-color-surface-hover);
          color: var(--zauber-color-text-title);
        }
        button[aria-busy="true"] { cursor: progress; }
        button[aria-busy="true"]:not(.btn-state) { opacity: var(--zauber-opacity-disabled); }

        /* Busy button keeping its widest face (guide §6.1) */
        .btn-state { display: inline-grid; place-items: center; }
        .btn-face {
          grid-area: 1 / 1;
          display: inline-flex;
          align-items: center;
          justify-content: center;
          gap: var(--zauber-space-icon-gap);
        }
        .btn-state .btn-face-busy { visibility: hidden; }
        .btn-state[aria-busy="true"] .btn-face-idle { visibility: hidden; }
        .btn-state[aria-busy="true"] .btn-face-busy { visibility: visible; }
        .spin {
          width: 14px;
          height: 14px;
          border-radius: var(--zauber-radius-full);
          border: 2px solid color-mix(in srgb, currentColor 28%, transparent);
          border-top-color: currentColor;
          animation: inst-spin var(--zauber-motion-spin) infinite;
          flex: none;
        }
        @keyframes inst-spin { to { transform: rotate(360deg); } }

        /* Notices (alerts and status messages) */
        .notice {
          display: flex;
          gap: 10px;
          align-items: flex-start;
          padding: var(--zauber-space-3) var(--zauber-space-button-inline);
          margin: 0 0 var(--zauber-space-6);
          border-radius: var(--zauber-radius-lg);
          border: 1px solid transparent;
          font: var(--zauber-type-body) var(--zauber-font-sans);
          overflow-wrap: anywhere;
        }
        form > .notice { margin-bottom: 0; }
        .notice > div { min-width: 0; flex: 1; }
        .notice p { margin: 0; }
        .notice ul { margin: 0; padding-left: 18px; }
        .notice-icon { width: var(--zauber-size-icon); height: var(--zauber-size-icon); flex: none; }
        .notice.bad {
          background: var(--zauber-color-danger-tint);
          color: var(--zauber-color-on-danger-tint);
          border-color: color-mix(in srgb, var(--zauber-color-danger) 30%, transparent);
        }
        .notice.bad .notice-icon { color: var(--zauber-color-danger-text); }
        .notice.good {
          background: var(--zauber-color-positive-tint);
          color: var(--zauber-color-on-positive-tint);
          border-color: color-mix(in srgb, var(--zauber-color-positive) 30%, transparent);
        }
        .notice.good .notice-icon { color: var(--zauber-color-positive-text); }
        .notice:focus { outline: var(--zauber-focus-width) solid var(--zauber-color-focus); outline-offset: var(--zauber-focus-offset); }

        /* Review summary */
        .review { margin: 0 0 var(--zauber-space-2); border-top: 1px solid var(--zauber-color-divider); }
        .review > div {
          display: grid;
          grid-template-columns: 176px minmax(0, 1fr);
          gap: var(--zauber-space-4);
          padding: var(--zauber-space-3) 0;
          border-bottom: 1px solid var(--zauber-color-divider);
        }
        .review dt { font: var(--zauber-type-body) var(--zauber-font-sans); color: var(--zauber-color-text-secondary); }
        .review dd {
          margin: 0;
          font: var(--zauber-type-label) var(--zauber-font-sans);
          color: var(--zauber-color-text-title);
          overflow-wrap: anywhere;
        }
        .review dd .hint { margin-top: 2px; font-weight: 400; }

        /* Manual configuration code snippets */
        pre {
          margin: 0 0 var(--zauber-space-4);
          padding: var(--zauber-space-3) var(--zauber-space-4);
          overflow-x: auto;
          border: 1px solid var(--zauber-color-divider);
          border-radius: var(--zauber-radius-md);
          background: var(--zauber-color-surface-alt);
          font: var(--zauber-type-small) var(--zauber-font-mono);
          color: var(--zauber-color-text-title);
          white-space: pre;
        }

        /* Without script: every setup part on one page, no stepping, no review summary, no password toggle */
        html:not(.js) [data-go],
        html:not(.js) [data-reveal],
        html:not(.js) [data-pane="review"] .review,
        html:not(.js) [data-pane="review"] .lead { display: none; }
        html:not(.js) .pw input { padding-inline-end: var(--zauber-space-3); }
        html:not(.js) [data-pane] { margin-bottom: var(--zauber-space-8); }
        html:not(.js) [data-pane]:last-of-type { margin-bottom: 0; }
        html:not(.js) [data-pane] .actions { margin-top: var(--zauber-space-4); }

        /* Mobile (<=768px, account/j05-o) */
        @media (max-width: 768px) {
          body { grid-template-columns: minmax(0, 1fr); grid-template-rows: auto 1fr; }
          .rail { padding: var(--zauber-space-4) var(--zauber-space-5); }
          :root[data-zauber-theme="dark"] .rail {
            border-inline-end: 0;
            border-bottom: 1px solid var(--zauber-color-divider);
          }
          .rail-note { display: none; }
          .steps {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            gap: var(--zauber-space-4);
            margin-top: var(--zauber-space-4);
          }
          .steps li { padding: 0 0 0 26px; min-height: 20px; }
          .steps li::after { display: none; }
          .steps small { display: none; }
          .steps li:not([data-state="current"]) .step-name {
            position: absolute;
            width: 1px;
            height: 1px;
            padding: 0;
            margin: -1px;
            overflow: hidden;
            clip: rect(0, 0, 0, 0);
            white-space: nowrap;
            border: 0;
          }
          main { padding: var(--zauber-space-7) var(--zauber-space-5) var(--zauber-space-8); }
          .choices.across { grid-template-columns: minmax(0, 1fr); }
          .pair { grid-template-columns: minmax(0, 1fr); }
          .review > div { grid-template-columns: minmax(0, 1fr); gap: 2px; }
          .actions { flex-direction: column-reverse; align-items: stretch; }
          .actions-grow { display: none; }
          .actions .btn-primary, .actions .btn-secondary, .actions .btn-tertiary {
            width: 100%;
            justify-content: center;
          }
          .check { grid-template-columns: 24px minmax(0, 1fr); align-items: center; }
          .check input { width: 24px; height: 24px; margin: 0; }
          .check label { min-height: var(--zauber-size-touch-target); }
          .pw-toggle {
            right: 0;
            top: 0;
            width: var(--zauber-size-touch-target);
            height: var(--zauber-size-touch-target);
            min-width: var(--zauber-size-touch-target);
            min-height: var(--zauber-size-touch-target);
          }
        }
        @media (max-width: 768px) and (prefers-color-scheme: dark) {
          :root:not([data-zauber-theme="light"]) .rail {
            border-inline-end: 0;
            border-bottom: 1px solid var(--zauber-color-divider);
          }
        }

        @media (prefers-reduced-motion: no-preference) {
          .btn-primary, .btn-secondary, .btn-tertiary, .pw-toggle, input, select, textarea, .choice {
            transition: background-color var(--zauber-motion-fast), border-color var(--zauber-motion-fast), color var(--zauber-motion-fast);
          }
        }
        @media (prefers-reduced-motion: reduce) {
          :root { --zauber-motion-fast: 0ms linear; --zauber-motion-spin: 0ms linear; }
          .spin { animation: none; }
        }
        """;

    public const string Script = """
        (function () {
          var root = document.documentElement;
          root.classList.add('js');

          // Show the password while typing it: there is no "confirm" field to catch a typo
          Array.prototype.forEach.call(document.querySelectorAll('[data-reveal]'), function (button) {
            button.addEventListener('click', function () {
              var input = document.getElementById(button.getAttribute('data-reveal'));
              if (!input) { return; }
              var show = input.type === 'password';
              input.type = show ? 'text' : 'password';
              if (show) { button.setAttribute('data-shown', '1'); } else { button.removeAttribute('data-shown'); }
              var label = button.getAttribute(show ? 'data-hide' : 'data-show');
              if (label) {
                button.setAttribute('aria-label', label);
                button.setAttribute('title', label);
              }
            });
          });

          function setButtonBusy(button, busy) {
            if (!button) { return; }
            if (busy) {
              button.setAttribute('aria-busy', 'true');
              button.setAttribute('aria-disabled', 'true');
            } else {
              button.removeAttribute('aria-busy');
              button.removeAttribute('aria-disabled');
            }
            var idle = button.querySelector('.btn-face-idle');
            var busyFace = button.querySelector('.btn-face-busy');
            if (idle && busyFace) {
              if (busy) {
                idle.setAttribute('aria-hidden', 'true');
                busyFace.removeAttribute('aria-hidden');
              } else {
                idle.removeAttribute('aria-hidden');
                busyFace.setAttribute('aria-hidden', 'true');
              }
            }
          }

          // One click is enough: creating a database or installing takes a few seconds
          Array.prototype.forEach.call(document.querySelectorAll('form'), function (form) {
            form.addEventListener('submit', function (event) {
              var button = event.submitter;
              if (form.getAttribute('data-sent')) { event.preventDefault(); return; }
              form.setAttribute('data-sent', '1');
              setButtonBusy(button, true);
            });
          });

          // Coming back with the browser's Back button must not leave a form that refuses to send
          window.addEventListener('pageshow', function () {
            Array.prototype.forEach.call(document.querySelectorAll('form[data-sent]'), function (form) {
              form.removeAttribute('data-sent');
              Array.prototype.forEach.call(form.querySelectorAll('[aria-busy]'), function (b) { setButtonBusy(b, false); });
            });
          });

          // A refused step: take a keyboard or screen-reader user to the reason
          var problem = document.querySelector('.notice.bad');
          if (problem) { problem.setAttribute('tabindex', '-1'); problem.focus(); }

          var form = document.querySelector('[data-installer]');
          if (!form) { return; }

          var panes = Array.prototype.slice.call(form.querySelectorAll('[data-pane]'));
          var rail = Array.prototype.slice.call(document.querySelectorAll('[data-rail]'));
          var current = 0;

          function indexOf(name) {
            for (var i = 0; i < panes.length; i++) { if (panes[i].getAttribute('data-pane') === name) { return i; } }
            return -1;
          }

          function valueOf(name) {
            var checked = form.querySelector('input[type="radio"][name="' + name + '"]:checked');
            if (checked) { return checked.getAttribute('data-label') || checked.value; }
            var field = form.elements[name];
            if (!field) { return ''; }
            if (field.tagName === 'SELECT') { return field.selectedIndex < 0 ? '' : field.options[field.selectedIndex].text; }
            return field.value;
          }

          function fillReview() {
            Array.prototype.forEach.call(form.querySelectorAll('[data-review]'), function (cell) {
              var name = cell.getAttribute('data-review');
              var field = form.elements[name];
              if (field && field.type === 'checkbox') {
                cell.textContent = field.checked ? cell.getAttribute('data-on') : cell.getAttribute('data-off');
              } else {
                cell.textContent = valueOf(name);
              }
            });
          }

          function show(index, focus) {
            current = index;
            panes.forEach(function (pane, i) { pane.hidden = i !== index; });
            rail.forEach(function (item) {
              var at = indexOf(item.getAttribute('data-rail'));
              var state = at < 0 || at < index ? 'done' : at === index ? 'current' : 'todo';
              item.setAttribute('data-state', state);
              if (state === 'current') { item.setAttribute('aria-current', 'step'); } else { item.removeAttribute('aria-current'); }
              var doneText = item.querySelector('[data-done-text]');
              if (doneText) { doneText.hidden = state !== 'done'; }
            });
            if (panes[index].getAttribute('data-pane') === 'review') { fillReview(); }
            if (focus) {
              var heading = panes[index].querySelector('h1');
              if (heading) { heading.setAttribute('tabindex', '-1'); heading.focus(); }
              window.scrollTo(0, 0);
            }
          }

          function passwordErrors(input) {
            var v = input.value || '';
            var errors = [];
            var min = parseInt(input.getAttribute('data-pw-min') || '0', 10);
            if (min > 0 && v.length < min) { errors.push(input.getAttribute('data-pw-min-msg')); }
            if (input.getAttribute('data-pw-digit') === '1' && !/[0-9]/.test(v)) { errors.push(input.getAttribute('data-pw-digit-msg')); }
            if (input.getAttribute('data-pw-lower') === '1' && !/[a-z]/.test(v)) { errors.push(input.getAttribute('data-pw-lower-msg')); }
            if (input.getAttribute('data-pw-upper') === '1' && !/[A-Z]/.test(v)) { errors.push(input.getAttribute('data-pw-upper-msg')); }
            if (input.getAttribute('data-pw-symbol') === '1' && !/[^a-zA-Z0-9]/.test(v)) { errors.push(input.getAttribute('data-pw-symbol-msg')); }
            var unique = parseInt(input.getAttribute('data-pw-unique') || '0', 10);
            if (unique > 1) {
              var seen = {};
              var count = 0;
              for (var i = 0; i < v.length; i++) { if (!seen[v.charAt(i)]) { seen[v.charAt(i)] = 1; count++; } }
              if (count < unique) { errors.push(input.getAttribute('data-pw-unique-msg')); }
            }
            return errors.filter(Boolean);
          }

          function validatePassword(input, focusOnError) {
            var box = document.getElementById(input.id + '-error');
            var textSlot = box ? (box.querySelector('[data-error-text]') || box) : null;
            var errors = passwordErrors(input);
            if (errors.length === 0) {
              input.removeAttribute('aria-invalid');
              if (textSlot) { textSlot.textContent = ''; }
              if (box) { box.hidden = true; }
              return true;
            }
            input.setAttribute('aria-invalid', 'true');
            if (textSlot) { textSlot.textContent = errors.join(' '); }
            if (box) { box.hidden = false; }
            if (focusOnError) { input.focus(); }
            return false;
          }

          var pwInput = form.querySelector('[data-pw-min]');
          if (pwInput) {
            pwInput.addEventListener('input', function () {
              if (pwInput.getAttribute('aria-invalid') === 'true') { validatePassword(pwInput, false); }
            });
          }

          function paneIsValid(pane) {
            var fields = pane.querySelectorAll('input, select');
            for (var i = 0; i < fields.length; i++) {
              if (!fields[i].checkValidity()) { fields[i].reportValidity(); return false; }
              if (fields[i].hasAttribute('data-pw-min') && !validatePassword(fields[i], true)) { return false; }
            }
            return true;
          }

          form.addEventListener('click', function (event) {
            var button = event.target.closest('[data-go]');
            if (!button) { return; }
            event.preventDefault();
            if (button.getAttribute('data-go') === 'back') { show(Math.max(0, current - 1), true); }
            else if (paneIsValid(panes[current])) { show(Math.min(panes.length - 1, current + 1), true); }
          });

          // Enter in a field moves to the next step; only the last step sends the form
          form.addEventListener('keydown', function (event) {
            if (event.key !== 'Enter' || event.target.tagName !== 'INPUT' || current >= panes.length - 1) { return; }
            event.preventDefault();
            if (paneIsValid(panes[current])) { show(current + 1, true); }
          });

          show(Math.max(0, indexOf(form.getAttribute('data-start'))), false);
        })();
        """;
}
