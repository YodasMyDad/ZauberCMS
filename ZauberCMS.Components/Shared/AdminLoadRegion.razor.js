// ZauberCMS (UI-UX guide §6.12, §9; ZA-964): a region that loads again (AdminLoadRegion: a list's sort, its pager, a
// change) keeps its content drawn for its first 300 ms; when the skeleton then takes the content's place, the focus on
// one of its controls (a sort header, a page number, a row's "…") would fall to the page with it. The region takes it
// first, as after Retry, so the keyboard user stays where they were. A focus elsewhere is left alone.

export function holdFocus(region) {
    const active = document.activeElement;
    if (region instanceof HTMLElement && active instanceof HTMLElement && active !== region && region.contains(active)) {
        region.focus({ preventScroll: true });
    }
}
