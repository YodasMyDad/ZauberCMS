let scrollPos = 0;
let onScroll = null;

export function onLoad() {
    onScroll = () => {
        const mainNav = document.getElementById('mainNav');
        if (!mainNav) {
            return;
        }

        const headerHeight = mainNav.clientHeight;
        const currentTop = document.body.getBoundingClientRect().top * -1;
        if (currentTop < scrollPos) {
            // Scrolling Up
            if (currentTop > 0 && mainNav.classList.contains('is-fixed')) {
                mainNav.classList.add('is-visible');
            } else {
                mainNav.classList.remove('is-visible', 'is-fixed');
            }
        } else {
            // Scrolling Down
            mainNav.classList.remove('is-visible');
            if (currentTop > headerHeight && !mainNav.classList.contains('is-fixed')) {
                mainNav.classList.add('is-fixed');
            }
        }
        scrollPos = currentTop;
    };

    window.addEventListener('scroll', onScroll, { passive: true });
}

export function onUpdate() {
    scrollPos = document.body.getBoundingClientRect().top * -1;
}

export function onDispose() {
    if (onScroll) {
        window.removeEventListener('scroll', onScroll);
        onScroll = null;
    }
}
