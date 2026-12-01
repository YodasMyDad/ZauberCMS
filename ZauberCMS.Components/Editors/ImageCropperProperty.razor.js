// The Image Cropper's pointer handling (Roadmap D244). The keys are handled in ImageCropperProperty.razor; this only
// keeps the arrow and +/- keys from scrolling the page while the focal point or a crop area has the focus (and Escape
// on a crop area from closing a side panel), follows a drag on screen, and reports where it ended. Positions are
// fractions of the image (0 to 1).
const states = new WeakMap();
const keys = ['ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown', '+', '=', '-', '_'];
const minWidth = 0.02;

export function init(root, component) {
    if (!root || states.has(root)) {
        return;
    }

    const state = { component, drag: null };
    state.keydown = event => {
        if (!event.target.closest) {
            return;
        }

        // Escape on a crop's area ends its editing (the component handles it), and must not close a side panel the
        // editor is in (the panel leaves an Escape that was handled alone, D154)
        if (event.key === 'Escape' && event.target.closest('.zauber-cropper-move')) {
            event.preventDefault();
        } else if (keys.includes(event.key) && event.target.closest('[data-cropper-keys]')) {
            event.preventDefault();
        }
    };
    state.down = event => start(state, root, event);
    state.move = event => follow(state, event);
    state.up = event => end(state, event);

    root.addEventListener('keydown', state.keydown);
    root.addEventListener('pointerdown', state.down);
    root.addEventListener('pointermove', state.move);
    root.addEventListener('pointerup', state.up);
    root.addEventListener('pointercancel', state.up);
    states.set(root, state);
}

export function dispose(root) {
    const state = root && states.get(root);
    if (!state) {
        return;
    }

    root.removeEventListener('keydown', state.keydown);
    root.removeEventListener('pointerdown', state.down);
    root.removeEventListener('pointermove', state.move);
    root.removeEventListener('pointerup', state.up);
    root.removeEventListener('pointercancel', state.up);
    states.delete(root);
}

// The size of the image as the browser shows it (turned as its EXIF orientation says)
export function naturalSize(image) {
    return image && image.complete ? [image.naturalWidth, image.naturalHeight] : [0, 0];
}

export function focus(root, selector) {
    root?.querySelector(selector)?.focus();
}

function start(state, root, event) {
    if (event.button !== 0) {
        return;
    }

    const stage = event.target.closest('.zauber-cropper-stage');
    // A read-only cropper (Roadmap D460) shows its focal point and moves nothing
    if (!stage || !root.contains(stage) || stage.dataset.mode === 'readonly') {
        return;
    }

    const rect = stage.getBoundingClientRect();
    if (rect.width <= 0 || rect.height <= 0) {
        return;
    }

    if (stage.dataset.mode === 'crop') {
        const box = stage.querySelector('.zauber-cropper-box');
        if (!box || !box.contains(event.target)) {
            return;
        }

        state.drag = {
            kind: event.target.closest('.zauber-cropper-handle') ? 'resize' : 'move',
            stage, rect, box,
            focus: box.querySelector('[data-cropper-keys]'),
            x: event.clientX, y: event.clientY,
            left: box.offsetLeft / rect.width, top: box.offsetTop / rect.height,
            width: box.offsetWidth / rect.width, height: box.offsetHeight / rect.height
        };
    } else {
        const marker = stage.querySelector('.zauber-cropper-focal');
        if (!marker) {
            return;
        }

        state.drag = { kind: 'focal', stage, rect, marker, focus: marker };
        placeFocal(state.drag, event);
    }

    stage.setPointerCapture(event.pointerId);
    event.preventDefault();
}

function follow(state, event) {
    const drag = state.drag;
    if (!drag) {
        return;
    }

    if (drag.kind === 'focal') {
        placeFocal(drag, event);
        return;
    }

    const dx = (event.clientX - drag.x) / drag.rect.width;
    const dy = (event.clientY - drag.y) / drag.rect.height;
    if (drag.kind === 'move') {
        drag.newLeft = clamp(drag.left + dx, 0, 1 - drag.width);
        drag.newTop = clamp(drag.top + dy, 0, 1 - drag.height);
        drag.box.style.setProperty('--zc-cropper-crop-x', percent(drag.newLeft));
        drag.box.style.setProperty('--zc-cropper-crop-y', percent(drag.newTop));
        return;
    }

    // From the corner, keeping the crop's shape
    const shape = drag.width > 0 ? drag.height / drag.width : 1;
    let width = clamp(drag.width + dx, minWidth, 1 - drag.left);
    if (drag.top + width * shape > 1) {
        width = (1 - drag.top) / shape;
    }

    drag.newWidth = width;
    drag.box.style.setProperty('--zc-cropper-crop-width', percent(width));
    drag.box.style.setProperty('--zc-cropper-crop-height', percent(width * shape));
}

function end(state, event) {
    const drag = state.drag;
    if (!drag) {
        return;
    }

    state.drag = null;
    if (drag.stage.hasPointerCapture(event.pointerId)) {
        drag.stage.releasePointerCapture(event.pointerId);
    }

    // The keys go on from where the pointer left the focal point or the area
    drag.focus?.focus({ preventScroll: true });

    let change;
    if (drag.kind === 'focal') {
        change = state.component.invokeMethodAsync('SetFocalPointFromPointer', drag.left, drag.top);
    } else if (drag.kind === 'move' && drag.newLeft !== undefined) {
        change = state.component.invokeMethodAsync('SetCropAreaFromPointer', drag.newLeft, drag.newTop, drag.width);
    } else if (drag.kind === 'resize' && drag.newWidth !== undefined) {
        change = state.component.invokeMethodAsync('SetCropAreaFromPointer', drag.left, drag.top, drag.newWidth);
    }

    change?.catch(error => console.error('Image cropper: the change could not be applied', error));
}

function placeFocal(drag, event) {
    drag.left = clamp((event.clientX - drag.rect.left) / drag.rect.width, 0, 1);
    drag.top = clamp((event.clientY - drag.rect.top) / drag.rect.height, 0, 1);
    drag.marker.style.setProperty('--zc-cropper-focal-x', percent(drag.left));
    drag.marker.style.setProperty('--zc-cropper-focal-y', percent(drag.top));
}

function clamp(value, min, max) {
    return Math.min(Math.max(value, min), Math.max(min, max));
}

function percent(fraction) {
    return (fraction * 100) + '%';
}
