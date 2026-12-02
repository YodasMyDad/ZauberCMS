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
