// ZauberCMS admin: the light or dark design tokens. zauber-theme.css switches them on data-zauber-theme on <html>.
// The page is drawn with the attribute already set from the theme cookie (App.razor); the appearance toggle calls
// set() here (SectionLayout), so the tokens change with Radzen's stylesheet, without a reload (UI-UX guide §5.3).
// Loaded by App.razor for admin pages.
window.zauberAdminTheme = {
    set(mode) {
        document.documentElement.setAttribute('data-zauber-theme', mode === 'dark' ? 'dark' : 'light');
    }
};
