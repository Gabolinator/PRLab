export function attach(track, dotNet) {
    const handle = track.querySelector('.slider-handle');
    const button = handle.querySelector('button');
    const listeners = new AbortController();
    const view = track.ownerDocument.defaultView;
    let pointerId = null;
    let startX = 0;
    let completing = false;
    let disposed = false;

    function getTravel() {
        const trackWidth = track.getBoundingClientRect().width;
        const handleWidth = handle.getBoundingClientRect().width;
        const inset = parseFloat(view.getComputedStyle(handle).left);
        return Math.max(0, trackWidth - handleWidth - 2 * inset);
    }

    function getRootFontSize() {
        return parseFloat(view.getComputedStyle(track.ownerDocument.documentElement).fontSize);
    }

    function getOffset(clientX, travel) {
        return Math.min(travel, Math.max(0, clientX - startX));
    }

    function reset() {
        const capturedPointer = pointerId;
        pointerId = null;
        handle.style.removeProperty('--slider-offset');
        track.style.removeProperty('--slider-progress');
        handle.removeAttribute('data-dragging');

        if (capturedPointer !== null && button.hasPointerCapture(capturedPointer)) {
            button.releasePointerCapture(capturedPointer);
        }
    }

    async function complete() {
        if (button.disabled || completing || disposed) {
            return;
        }

        completing = true;
        try {
            await dotNet.invokeMethodAsync('CompleteSlideAsync');
        } finally {
            completing = false;
        }
    }

    function pointerDown(event) {
        if (button.disabled || completing || pointerId !== null || !event.isPrimary || event.button !== 0) {
            return;
        }

        event.preventDefault();
        pointerId = event.pointerId;
        startX = event.clientX;
        button.focus({ preventScroll: true });
        button.setPointerCapture(pointerId);
        handle.setAttribute('data-dragging', '');
    }

    function pointerMove(event) {
        if (event.pointerId !== pointerId) {
            return;
        }

        if (button.disabled) {
            reset();
            return;
        }

        const travel = getTravel();
        const offset = getOffset(event.clientX, travel);
        const progress = travel > 0 ? offset / travel * 100 : 0;
        handle.style.setProperty('--slider-offset', `${offset / getRootFontSize()}rem`);
        track.style.setProperty('--slider-progress', `${progress}%`);
    }

    function pointerUp(event) {
        if (event.pointerId !== pointerId) {
            return;
        }

        const travel = getTravel();
        const offset = getOffset(event.clientX, travel);
        const tolerance = Math.min(getRootFontSize() * 0.25, travel * 0.05);
        const finished = travel > 0 && offset >= travel - tolerance;
        reset();

        if (finished) {
            void complete();
        }
    }

    function pointerCancel(event) {
        if (event.pointerId === pointerId) {
            reset();
        }
    }

    function click(event) {
        // Native keyboard and assistive technology activation has no pointer click count.
        if (event.detail === 0 && pointerId === null) {
            void complete();
        }
    }

    const options = { signal: listeners.signal };
    button.addEventListener('pointerdown', pointerDown, options);
    button.addEventListener('pointermove', pointerMove, options);
    button.addEventListener('pointerup', pointerUp, options);
    button.addEventListener('pointercancel', pointerCancel, options);
    button.addEventListener('lostpointercapture', pointerCancel, options);
    button.addEventListener('click', click, options);

    return {
        dispose() {
            disposed = true;
            listeners.abort();
            reset();
        }
    };
}
