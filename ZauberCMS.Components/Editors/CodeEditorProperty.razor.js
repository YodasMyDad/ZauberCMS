// The code editor waits for Monaco (ZA-867): the page loads Monaco's editor.main.js, which defines window.monaco a
// moment later, after its own parts load; BlazorMonaco makes its editor at once and failed when monaco was not there.
// Resolves true once monaco is defined, false after the time given.
export function whenMonaco(timeoutMs) {
    return new Promise(resolve => {
        if (typeof window.monaco !== 'undefined') {
            resolve(true);
            return;
        }

        const started = Date.now();
        const timer = setInterval(() => {
            if (typeof window.monaco !== 'undefined') {
                clearInterval(timer);
                resolve(true);
            } else if (Date.now() - started > timeoutMs) {
                clearInterval(timer);
                resolve(false);
            }
        }, 50);
    });
}

// ZA-1013: Monaco's own vs and vs-dark themes draw some tokens under 4.5:1 on their backgrounds (vs: an HTML
// attribute's name in #FF0000, 4.0:1; vs-dark: a comment, an HTML delimiter). Our themes are theirs with those tokens
// in a design token's colour, read from the page, so they follow the tokens: the danger text for Monaco's reds, the
// secondary text for its greys, the accent text for its dim blues, the positive text for its greens. Every one is at
// least 4.5:1 on #FFFFFE and #1E1E1E (contrast.md, "Code editor").
const recoloured = {
    light: [
        ['attribute.name', '--zauber-color-danger-text'],
        ['metatag.content.html', '--zauber-color-danger-text'],
        ['string.sql', '--zauber-color-danger-text'],
        ['annotation', '--zauber-color-text-secondary'],
        ['metatag.html', '--zauber-color-text-secondary'],
        ['metatag.xml', '--zauber-color-text-secondary'],
        ['operator.sql', '--zauber-color-text-secondary']
    ],
    dark: [
        ['comment', '--zauber-color-positive-text'],
        ['regexp', '--zauber-color-danger-text'],
        ['string.sql', '--zauber-color-danger-text'],
        ['annotation', '--zauber-color-text-secondary'],
        ['delimiter.html', '--zauber-color-text-secondary'],
        ['delimiter.xml', '--zauber-color-text-secondary'],
        ['variable.predefined', '--zauber-color-accent-text'],
        ['tag.id.pug', '--zauber-color-accent-text'],
        ['tag.class.pug', '--zauber-color-accent-text']
    ]
};

// A token's colour as Monaco takes it (RRGGBB), whatever form the site writes it in: the colour a probe computes
function tokenHex(probe, name) {
    probe.style.color = `var(${name})`;
    const rgb = getComputedStyle(probe).color.match(/\d+(\.\d+)?/g) || ['0', '0', '0'];
    return rgb.slice(0, 3).map(v => Math.round(Number(v)).toString(16).padStart(2, '0')).join('').toUpperCase();
}

// Defines the theme for the admin's mode now (data-zauber-theme on <html>) and returns its name
export function zauberTheme() {
    const dark = document.documentElement.getAttribute('data-zauber-theme') === 'dark';
    const name = dark ? 'zauber-vs-dark' : 'zauber-vs';
    const probe = document.createElement('span');
    probe.hidden = true;
    document.body.appendChild(probe);
    try {
        window.monaco.editor.defineTheme(name, {
            base: dark ? 'vs-dark' : 'vs',
            inherit: true,
            rules: recoloured[dark ? 'dark' : 'light'].map(([token, colour]) => ({ token, foreground: tokenHex(probe, colour) })),
            colors: {}
        });
    } finally {
        probe.remove();
    }

    return name;
}

// The admin's appearance switch changes data-zauber-theme on <html> (admin-theme.js): every Monaco on the page takes
// the other theme then, its colours read from the tokens as they now are. One watcher per page: Monaco's theme is too.
let following = false;
export function followAdminTheme() {
    if (following) {
        return;
    }

    following = true;
    new MutationObserver(() => {
        if (typeof window.monaco !== 'undefined') {
            window.monaco.editor.setTheme(zauberTheme());
        }
    }).observe(document.documentElement, { attributes: true, attributeFilter: ['data-zauber-theme'] });
}
