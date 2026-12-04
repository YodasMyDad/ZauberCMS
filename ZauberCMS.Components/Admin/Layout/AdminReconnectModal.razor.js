// Admin SignalR reconnection modal (.NET 10/11 ReconnectModal contract).
// Listens to blazor.web.js's components-reconnect-state-changed events on #components-reconnect-modal,
// retries automatically when a sleeping/backgrounded tab becomes visible again, and reloads when the server
// rejects an expired circuit.
const reconnectModal = document.getElementById("components-reconnect-modal");

if (reconnectModal) {
    reconnectModal.addEventListener("components-reconnect-state-changed", handleReconnectStateChanged);
    // Keep the modal open while disconnected so Escape does not leave the user on a dead circuit.
    reconnectModal.addEventListener("cancel", (event) => event.preventDefault());

    const retryButton = document.getElementById("components-reconnect-button");
    retryButton?.addEventListener("click", retry);

    const resumeButton = document.getElementById("components-resume-button");
    resumeButton?.addEventListener("click", resume);

    document.getElementById("components-reconnect-reload-button")?.addEventListener("click", () => location.reload());
    document.getElementById("components-resume-reload-button")?.addEventListener("click", () => location.reload());

    function handleReconnectStateChanged(event) {
        const state = event.detail.state;
        if (state === "show") {
            if (!reconnectModal.open) {
                reconnectModal.showModal();
            }
        } else if (state === "hide") {
            document.removeEventListener("visibilitychange", retryWhenDocumentBecomesVisible);
            if (reconnectModal.open) {
                reconnectModal.close();
            }
        } else if (state === "paused") {
            if (!reconnectModal.open) {
                reconnectModal.showModal();
            }
            resumeButton?.focus();
        } else if (state === "failed") {
            document.addEventListener("visibilitychange", retryWhenDocumentBecomesVisible);
            retryButton?.focus();
        } else if (state === "resume-failed") {
            if (!reconnectModal.open) {
                reconnectModal.showModal();
            }
            resumeButton?.focus();
        } else if (state === "rejected") {
            location.reload();
        }
    }

    async function retry() {
        document.removeEventListener("visibilitychange", retryWhenDocumentBecomesVisible);

        try {
            // Reconnect asynchronously returns true on success, false when the server rejected the circuit,
            // or throws when the server could not be reached.
            const successful = await Blazor.reconnect();
            if (!successful) {
                const resumeSuccessful = await Blazor.resumeCircuit();
                if (!resumeSuccessful) {
                    location.reload();
                } else if (reconnectModal.open) {
                    reconnectModal.close();
                }
            }
        } catch {
            // Server is still unavailable; try again when the tab becomes visible.
            document.addEventListener("visibilitychange", retryWhenDocumentBecomesVisible);
        }
    }

    async function resume() {
        try {
            const successful = await Blazor.resumeCircuit();
            if (!successful) {
                location.reload();
            } else if (reconnectModal.open) {
                reconnectModal.close();
            }
        } catch {
            reconnectModal.classList.replace("components-reconnect-paused", "components-reconnect-resume-failed");
        }
    }

    async function retryWhenDocumentBecomesVisible() {
        if (document.visibilityState === "visible") {
            await retry();
        }
    }
}
