// Gives the browser a file made in the admin to save (Roadmap R5.18: a content type's Export, mock-up types/t36-a):
// the text as a Blob behind an object URL, saved through a link with the download attribute (the admin's
// navigation script leaves such a link alone), then the URL is let go.
export function downloadText(fileName, text, type) {
    const blob = new Blob([text], { type: type || 'application/octet-stream' });
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    link.hidden = true;
    document.body.appendChild(link);
    try {
        link.click();
    } finally {
        link.remove();
        // After the click has handed the file over
        setTimeout(() => URL.revokeObjectURL(url), 0);
    }
}
