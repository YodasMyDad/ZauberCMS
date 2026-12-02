// ZauberCMS (UI redesign R3.10; guide §7.4; mock-up 04-workspace-info): the Info view's Copy link and Copy ID. The
// browser's clipboard, which the admin has as a secure page (https, or localhost); false when it refused, so the view
// says it could not copy.
export async function copy(text) {
    try {
        await navigator.clipboard.writeText(text);
        return true;
    } catch {
        return false;
    }
}
