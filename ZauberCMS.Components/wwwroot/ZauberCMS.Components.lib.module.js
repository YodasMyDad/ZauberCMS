// Blazor JavaScript initializer for ZauberCMS static SSR <PageScript> components.
// Automatically discovered by blazor.web.js so every consumer site gets <PageScript Src="..." />
// lifecycle hooks (onLoad, onUpdate, onDispose) across Blazor enhanced navigation without
// needing a per-site *.lib.module.js copy.

const pageScriptInfoBySrc = new Map();

function resolveModuleUrl(src) {
    if (!src) {
        return null;
    }

    // Resolve both "./path/to/file.js" and "path/to/file.js" (including @Assets[...] paths)
    // against document.baseURI so <ImportMap> and UsePathBase("/site") both work cleanly.
    const normalized = src.startsWith('./') ? src.slice(2) : src;
    return new URL(normalized, document.baseURI).toString();
}

function invokeLifecycle(src, hookName, fn) {
    if (typeof fn !== 'function') {
        return;
    }

    try {
        fn();
    } catch (err) {
        console.error(`ZauberCMS PageScript '${src}' ${hookName}() threw:`, err);
    }
}

function registerPageScriptElement(src) {
    if (!src) {
        throw new Error('Must provide a non-empty value for the "src" attribute.');
    }

    const resolvedSrc = resolveModuleUrl(src);
    let pageScriptInfo = pageScriptInfoBySrc.get(resolvedSrc);

    if (pageScriptInfo) {
        pageScriptInfo.referenceCount++;
    } else {
        pageScriptInfo = { referenceCount: 1, module: null };
        pageScriptInfoBySrc.set(resolvedSrc, pageScriptInfo);
        initializePageScriptModule(resolvedSrc, pageScriptInfo);
    }
}

function unregisterPageScriptElement(src) {
    const resolvedSrc = resolveModuleUrl(src);
    if (!resolvedSrc) {
        return;
    }

    const pageScriptInfo = pageScriptInfoBySrc.get(resolvedSrc);
    if (!pageScriptInfo) {
        return;
    }

    pageScriptInfo.referenceCount--;
}

async function initializePageScriptModule(resolvedSrc, pageScriptInfo) {
    let module;
    try {
        module = await import(resolvedSrc);
    } catch (err) {
        console.error(`ZauberCMS PageScript failed to load '${resolvedSrc}':`, err);
        if (pageScriptInfoBySrc.get(resolvedSrc) === pageScriptInfo) {
            pageScriptInfoBySrc.delete(resolvedSrc);
        }
        return;
    }

    if (pageScriptInfoBySrc.get(resolvedSrc) !== pageScriptInfo || pageScriptInfo.referenceCount <= 0) {
        return;
    }

    pageScriptInfo.module = module;
    invokeLifecycle(resolvedSrc, 'onLoad', module.onLoad);
    invokeLifecycle(resolvedSrc, 'onUpdate', module.onUpdate);
}

function onEnhancedLoad() {
    for (const [src, { module, referenceCount }] of pageScriptInfoBySrc) {
        if (referenceCount <= 0) {
            invokeLifecycle(src, 'onDispose', module?.onDispose);
            pageScriptInfoBySrc.delete(src);
        }
    }

    for (const [src, { module }] of pageScriptInfoBySrc) {
        invokeLifecycle(src, 'onUpdate', module?.onUpdate);
    }
}

export function afterWebStarted(blazor) {
    // Respect an app or library that already registered the <page-script> custom element.
    if (customElements.get('page-script')) {
        return;
    }

    customElements.define('page-script', class extends HTMLElement {
        static observedAttributes = ['src'];

        connectedCallback() {
            const src = this.getAttribute('src');
            if (src && this._registeredSrc !== src) {
                if (this._registeredSrc) {
                    unregisterPageScriptElement(this._registeredSrc);
                }
                this._registeredSrc = src;
                registerPageScriptElement(src);
            }
        }

        attributeChangedCallback(name, oldValue, newValue) {
            if (name !== 'src' || !this.isConnected || oldValue === newValue) {
                return;
            }

            if (this._registeredSrc) {
                unregisterPageScriptElement(this._registeredSrc);
                this._registeredSrc = null;
            }

            if (newValue) {
                this._registeredSrc = newValue;
                registerPageScriptElement(newValue);
            }
        }

        disconnectedCallback() {
            if (this._registeredSrc) {
                unregisterPageScriptElement(this._registeredSrc);
                this._registeredSrc = null;
            }
        }
    });

    blazor.addEventListener('enhancedload', onEnhancedLoad);
}
