export function attach(track, dotNet) {
    const handle = track.querySelector('.slider-handle');
    const button = handle.querySelector('button');
    const listeners = new AbortController();
    const view = track.ownerDocument.defaultView;
    let pointerId = null;
    let startX = 0;
    let samples = [];
    let animationFrame = null;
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

    function isUnlocked(offset, travel) {
        const tolerance = Math.min(getRootFontSize() * 0.25, travel * 0.05);
        return travel > 0 && offset >= travel - tolerance;
    }

    function setPosition(offset, travel) {
        const progress = travel > 0 ? offset / travel * 100 : 0;
        handle.style.setProperty('--slider-offset', `${offset / getRootFontSize()}rem`);
        track.style.setProperty('--slider-progress', `${progress}%`);
        track.toggleAttribute('data-unlocked', isUnlocked(offset, travel));
    }

    function isInertiaEnabled() {
        return track.hasAttribute('data-inertia-enabled');
    }

    function recordSample(event) {
        const sampleWindow = Number(track.getAttribute('data-inertia-sample-window') ?? 100);
        samples.push({ x: event.clientX, time: event.timeStamp });
        const cutoff = event.timeStamp - sampleWindow;
        samples = samples.filter(sample => sample.time >= cutoff);
    }

    function getReleaseVelocity() {
        const first = samples[0];
        const last = samples[samples.length - 1];
        const elapsed = (last.time - first.time) / 1000;
        return elapsed > 0 ? (last.x - first.x) / getRootFontSize() / elapsed : 0;
    }

    function releasePointer() {
        const capturedPointer = pointerId;
        pointerId = null;
        handle.removeAttribute('data-dragging');

        if (capturedPointer !== null && button.hasPointerCapture(capturedPointer)) {
            button.releasePointerCapture(capturedPointer);
        }
    }

    function reset() {
        if (animationFrame !== null) {
            view.cancelAnimationFrame(animationFrame);
            animationFrame = null;
        }

        releasePointer();
        samples = [];
        handle.style.removeProperty('--slider-offset');
        track.style.removeProperty('--slider-progress');
        track.removeAttribute('data-unlocked');
    }

    async function complete() {
        if (button.disabled || completing || disposed) {
            return;
        }

        completing = true;
        track.setAttribute('data-unlocked', '');
        try {
            await dotNet.invokeMethodAsync('CompleteSlideAsync');
        } finally {
            reset();
            completing = false;
        }
    }

    function startInertia(offset, velocity) {
        const deceleration = Number(track.getAttribute('data-inertia-deceleration') ?? 70);
        const startOffset = offset / getRootFontSize();
        const startTime = view.performance.now();
        const stopTime = velocity / deceleration;
        releasePointer();
        samples = [];

        function animate(timestamp) {
            animationFrame = null;
            if (disposed || button.disabled || !isInertiaEnabled()) {
                reset();
                return;
            }

            const elapsed = Math.min(stopTime, Math.max(0, (timestamp - startTime) / 1000));
            const distance = startOffset + velocity * elapsed - deceleration * elapsed * elapsed / 2;
            const travel = getTravel();
            const nextOffset = Math.min(travel, distance * getRootFontSize());
            setPosition(nextOffset, travel);

            if (isUnlocked(nextOffset, travel)) {
                setPosition(travel, travel);
                void complete();
            } else if (elapsed >= stopTime || travel === 0) {
                reset();
            } else {
                animationFrame = view.requestAnimationFrame(animate);
            }
        }

        animationFrame = view.requestAnimationFrame(animate);
    }

    function pointerDown(event) {
        if (button.disabled || completing || pointerId !== null || !event.isPrimary || event.button !== 0) {
            return;
        }

        event.preventDefault();
        reset();
        pointerId = event.pointerId;
        startX = event.clientX;
        recordSample(event);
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
        recordSample(event);
        setPosition(offset, travel);
    }

    function pointerUp(event) {
        if (event.pointerId !== pointerId) {
            return;
        }

        const travel = getTravel();
        const offset = getOffset(event.clientX, travel);
        const finished = isUnlocked(offset, travel);
        recordSample(event);
        const velocity = getReleaseVelocity();
        const minimumVelocity = Number(track.getAttribute('data-inertia-minimum-velocity') ?? 8);

        if (button.disabled) {
            reset();
        } else if (finished) {
            reset();
            void complete();
        } else if (isInertiaEnabled() && travel > 0 && velocity > 0 && velocity >= minimumVelocity) {
            setPosition(offset, travel);
            startInertia(offset, velocity);
        } else {
            reset();
        }
    }

    function pointerCancel(event) {
        if (event.pointerId === pointerId) {
            reset();
        }
    }

    function click(event) {
        // Native keyboard and assistive technology activation has no pointer click count.
        if (event.detail === 0 && pointerId === null && animationFrame === null) {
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
