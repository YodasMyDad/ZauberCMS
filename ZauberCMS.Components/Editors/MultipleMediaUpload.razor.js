// Hands files to the upload's file input, as its own "change" event: pasted into the drop zone, or dropped or pasted
// on a page's own target (the folder view's canvas, R6.2). The input is disabled while the queue runs: what is dropped
// or pasted then is ignored, as a new pick would make the earlier files unreadable (ZA-100).
function handOver(inputFile, files) {
    if (inputFile.disabled || !files || files.length === 0) {
        return;
    }
    inputFile.files = files;
    inputFile.dispatchEvent(new Event('change', { bubbles: true }));
}

export function initializeFilePaste(fileDropContainer, inputFile) {

    function onPaste(e) {
        handOver(inputFile, e.clipboardData && e.clipboardData.files);
    }

    fileDropContainer.addEventListener('paste', onPaste);

    return {
        dispose: () => {
            fileDropContainer.removeEventListener('paste', onPaste);
        }
    }
}

// A page's drop target (by id): while files are dragged over it, it has the class is-dragover, which shows its
// "Drop files to upload to …" layer (CSS); a drop hands the files to the input. Only a drag that carries files counts,
// so dragging a card or text in the page does nothing. Pasting files there uploads them too.
export function initializeDropTarget(targetId, inputFile) {
    const target = document.getElementById(targetId);
    if (!target) {
        return { dispose: () => { } };
    }

    // dragenter and dragleave fire for every child crossed: the target is left when the count is back at 0
    let depth = 0;
    const carriesFiles = e => !!e.dataTransfer && Array.from(e.dataTransfer.types || []).includes('Files');

    function clear() {
        depth = 0;
        target.classList.remove('is-dragover');
    }

    function onEnter(e) {
        if (!carriesFiles(e)) {
            return;
        }
        e.preventDefault();
        depth++;
        if (!inputFile.disabled) {
            target.classList.add('is-dragover');
        }
    }

    function onOver(e) {
        if (!carriesFiles(e)) {
            return;
        }
        e.preventDefault();
        e.dataTransfer.dropEffect = inputFile.disabled ? 'none' : 'copy';
    }

    function onLeave(e) {
        if (!carriesFiles(e)) {
            return;
        }
        depth = Math.max(0, depth - 1);
        if (depth === 0) {
            target.classList.remove('is-dragover');
        }
    }

    function onDrop(e) {
        if (!carriesFiles(e)) {
            return;
        }
        e.preventDefault();
        clear();
        handOver(inputFile, e.dataTransfer.files);
    }

    // A button of the page marked data-zauber-upload-choose (the folder's Upload, its empty state's Upload files) opens
    // the chooser in the click itself: a browser opens it only from a user's click, and Safari not after the round
    // trip .NET's handler would take. The click goes no further, so the button's own handler (the way when this
    // script is not there) does not open it a second time
    function onChoose(e) {
        const button = e.target instanceof Element ? e.target.closest('[data-zauber-upload-choose]') : null;
        if (!button || !target.contains(button)) {
            return;
        }
        e.preventDefault();
        e.stopPropagation();
        if (!inputFile.disabled) {
            inputFile.click();
        }
    }

    function onPaste(e) {
        // Not while typing in a box: a pasted file there is the box's
        if (e.target instanceof HTMLInputElement || e.target instanceof HTMLTextAreaElement) {
            return;
        }
        handOver(inputFile, e.clipboardData && e.clipboardData.files);
    }

    target.addEventListener('dragenter', onEnter);
    target.addEventListener('dragover', onOver);
    target.addEventListener('dragleave', onLeave);
    target.addEventListener('drop', onDrop);
    target.addEventListener('paste', onPaste);
    target.addEventListener('click', onChoose, true);
    // A drag that ends outside the window (Escape, a drop elsewhere) never leaves the target
    window.addEventListener('dragend', clear);

    return {
        dispose: () => {
            target.removeEventListener('dragenter', onEnter);
            target.removeEventListener('dragover', onOver);
            target.removeEventListener('dragleave', onLeave);
            target.removeEventListener('drop', onDrop);
            target.removeEventListener('paste', onPaste);
            target.removeEventListener('click', onChoose, true);
            window.removeEventListener('dragend', clear);
            clear();
        }
    };
}

// The browser's file chooser, from a page's Upload button (the keyboard's and a phone's way)
export function chooseFiles(inputFile) {
    if (!inputFile.disabled) {
        inputFile.click();
    }
}
