// Set up event handlers for Blazor's .NET 10/11 reconnection modal
const reconnectModal = document.getElementById("components-reconnect-modal");
if (reconnectModal) {
    reconnectModal.addEventListener("components-reconnect-state-changed", handleReconnectStateChanged);

    const retryButton = document.getElementById("components-reconnect-button");
    retryButton?.addEventListener("click", retry);

    const resumeButton = document.getElementById("components-resume-button");
    resumeButton?.addEventListener("click", resume);
}

function handleReconnectStateChanged(event) {
    if (event.detail.state === "show" || event.detail.state === "paused" || event.detail.state === "resume-failed") {
        if (!reconnectModal.open) {
            reconnectModal.showModal();
        }
    } else if (event.detail.state === "hide") {
        if (reconnectModal.open) {
            reconnectModal.close();
        }
    } else if (event.detail.state === "failed") {
        document.addEventListener("visibilitychange", retryWhenDocumentBecomesVisible);
    } else if (event.detail.state === "rejected") {
        location.reload();
    }
}

async function retry() {
    document.removeEventListener("visibilitychange", retryWhenDocumentBecomesVisible);

    try {
        // Reconnect asynchronously returns:
        // - true on success
        // - false when the server rejected the circuit (e.g. unknown circuit ID)
        // - throws when the server is unreachable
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
