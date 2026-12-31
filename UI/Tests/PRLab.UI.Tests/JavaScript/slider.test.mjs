import assert from 'node:assert/strict';
import test from 'node:test';
import { attach } from '../../../PRLab.UI/wwwroot/js/slider.js';

class Element extends EventTarget {
    attributes = new Map();
    styles = new Map();

    style = {
        setProperty: (name, value) => this.styles.set(name, value),
        removeProperty: name => this.styles.delete(name)
    };

    setAttribute(name, value = '') {
        this.attributes.set(name, value);
    }

    removeAttribute(name) {
        this.attributes.delete(name);
    }

    toggleAttribute(name, enabled) {
        if (enabled) this.setAttribute(name);
        else this.removeAttribute(name);
    }

    hasAttribute(name) {
        return this.attributes.has(name);
    }

    getAttribute(name) {
        return this.attributes.get(name) ?? null;
    }
}

function createSlider({ inertia = false, deceleration = 70, minimumVelocity = 8, sampleWindow = 100 } = {}) {
    const track = new Element();
    const handle = new Element();
    const button = new Element();
    const capturedPointers = new Set();
    const completions = [];
    const frames = new Map();
    let frameId = 0;
    let time = 0;

    track.querySelector = () => handle;
    handle.querySelector = () => button;
    track.getBoundingClientRect = () => ({ width: 200 });
    handle.getBoundingClientRect = () => ({ width: 48 });
    const root = {};
    track.toggleAttribute('data-inertia-enabled', inertia);
    track.setAttribute('data-inertia-deceleration', String(deceleration));
    track.setAttribute('data-inertia-minimum-velocity', String(minimumVelocity));
    track.setAttribute('data-inertia-sample-window', String(sampleWindow));
    track.ownerDocument = {
        documentElement: root,
        defaultView: {
            getComputedStyle: element => element === root ? { fontSize: '16px' } : { left: '4px' },
            performance: { now: () => time },
            requestAnimationFrame(callback) {
                frames.set(++frameId, callback);
                return frameId;
            },
            cancelAnimationFrame(id) { frames.delete(id); }
        }
    };
    button.disabled = false;
    button.focus = () => {};
    button.setPointerCapture = pointer => capturedPointers.add(pointer);
    button.hasPointerCapture = pointer => capturedPointers.has(pointer);
    button.releasePointerCapture = pointer => capturedPointers.delete(pointer);

    let finishCompletion;
    const dotNet = {
        invokeMethodAsync(method) {
            completions.push(method);
            return new Promise(resolve => { finishCompletion = resolve; });
        }
    };

    const interaction = attach(track, dotNet);
    const pointer = (type, clientX, milliseconds = 10) => {
        time += milliseconds;
        const event = Object.assign(new Event(type, { cancelable: true }), {
            clientX, pointerId: 1, isPrimary: true, button: 0
        });
        Object.defineProperty(event, 'timeStamp', { value: time });
        button.dispatchEvent(event);
    };

    return {
        track, handle, button, completions, interaction, pointer,
        get pendingFrames() { return frames.size; },
        advance(milliseconds) {
            time += milliseconds;
            const pending = [...frames.entries()];
            frames.clear();
            for (const [, callback] of pending) callback(time);
        },
        async finish() {
            finishCompletion();
            await Promise.resolve();
        }
    };
}

test('unlock feedback follows the completion threshold and clears when dragged back or canceled', () => {
    const slider = createSlider();
    slider.pointer('pointerdown', 20);
    slider.pointer('pointermove', 159);
    assert.equal(slider.track.hasAttribute('data-unlocked'), false);
    slider.pointer('pointermove', 160);
    assert.equal(slider.track.hasAttribute('data-unlocked'), true);
    slider.pointer('pointermove', 120);
    assert.equal(slider.track.hasAttribute('data-unlocked'), false);
    slider.pointer('pointermove', 164);
    assert.equal(slider.track.hasAttribute('data-unlocked'), true);
    slider.pointer('pointercancel', 164);
    assert.equal(slider.track.hasAttribute('data-unlocked'), false);
    assert.equal(slider.track.styles.has('--slider-progress'), false);
    assert.deepEqual(slider.completions, []);
    slider.interaction.dispose();
});

test('a fast forward swipe animates to the end, unlocks and completes once', async () => {
    const slider = createSlider({ inertia: true });
    slider.pointer('pointerdown', 20);
    slider.pointer('pointermove', 68, 20);
    slider.pointer('pointerup', 68, 10);

    assert.equal(slider.pendingFrames, 1);
    assert.equal(slider.handle.styles.get('--slider-offset'), '3rem');
    assert.equal(slider.track.hasAttribute('data-unlocked'), false);
    assert.deepEqual(slider.completions, []);

    slider.advance(16);
    assert.ok(parseFloat(slider.handle.styles.get('--slider-offset')) > 3);
    slider.advance(100);
    assert.equal(slider.handle.styles.get('--slider-offset'), '9rem');
    assert.equal(slider.track.hasAttribute('data-unlocked'), true);
    assert.equal(slider.pendingFrames, 0);
    assert.deepEqual(slider.completions, ['CompleteSlideAsync']);

    await slider.finish();
    assert.equal(slider.track.hasAttribute('data-unlocked'), false);
    assert.equal(slider.handle.styles.has('--slider-offset'), false);
    slider.interaction.dispose();
});

test('disabling inertia preserves ordinary drag completion and insufficient swipes reset', async () => {
    const disabled = createSlider();
    disabled.pointer('pointerdown', 20);
    disabled.pointer('pointermove', 68, 20);
    disabled.pointer('pointerup', 68);
    assert.equal(disabled.pendingFrames, 0);
    assert.deepEqual(disabled.completions, []);

    disabled.pointer('pointerdown', 20);
    disabled.pointer('pointermove', 164);
    disabled.pointer('pointerup', 164);
    assert.deepEqual(disabled.completions, ['CompleteSlideAsync']);
    await disabled.finish();
    disabled.interaction.dispose();

    const slow = createSlider({ inertia: true });
    slow.pointer('pointerdown', 20);
    slow.pointer('pointermove', 68, 500);
    slow.pointer('pointerup', 68);
    assert.equal(slow.pendingFrames, 0);
    assert.deepEqual(slow.completions, []);
    slow.interaction.dispose();
});

test('configured velocity and deceleration determine whether inertia can reach the end', () => {
    const highThreshold = createSlider({ inertia: true, minimumVelocity: 1000 });
    highThreshold.pointer('pointerdown', 20);
    highThreshold.pointer('pointermove', 68, 20);
    highThreshold.pointer('pointerup', 68);
    assert.equal(highThreshold.pendingFrames, 0);
    highThreshold.interaction.dispose();

    const highDeceleration = createSlider({ inertia: true, deceleration: 10000 });
    highDeceleration.pointer('pointerdown', 20);
    highDeceleration.pointer('pointermove', 68, 20);
    highDeceleration.pointer('pointerup', 68);
    highDeceleration.advance(100);
    assert.equal(highDeceleration.pendingFrames, 0);
    assert.equal(highDeceleration.track.hasAttribute('data-unlocked'), false);
    assert.deepEqual(highDeceleration.completions, []);
    highDeceleration.interaction.dispose();
});

test('release velocity uses the configured sample window and ignores a stale swipe', () => {
    const shortWindow = createSlider({ inertia: true, sampleWindow: 30 });
    shortWindow.pointer('pointerdown', 20);
    shortWindow.pointer('pointermove', 100, 20);
    shortWindow.pointer('pointerup', 100, 80);
    assert.equal(shortWindow.pendingFrames, 0);
    shortWindow.interaction.dispose();

    const longWindow = createSlider({ inertia: true, sampleWindow: 150 });
    longWindow.pointer('pointerdown', 20);
    longWindow.pointer('pointermove', 100, 20);
    longWindow.pointer('pointerup', 100, 80);
    assert.equal(longWindow.pendingFrames, 1);
    longWindow.interaction.dispose();
});

test('a reverse swipe, disabling inertia during animation, and disposal never complete the slide', () => {
    const slider = createSlider({ inertia: true });
    slider.pointer('pointerdown', 20);
    slider.pointer('pointermove', 90, 200);
    slider.pointer('pointermove', 68, 20);
    slider.pointer('pointerup', 68);
    assert.equal(slider.pendingFrames, 0);

    slider.pointer('pointerdown', 20);
    slider.pointer('pointermove', 68, 20);
    slider.pointer('pointerup', 68);
    slider.track.removeAttribute('data-inertia-enabled');
    slider.advance(16);
    assert.equal(slider.pendingFrames, 0);
    assert.equal(slider.handle.styles.has('--slider-offset'), false);

    slider.track.setAttribute('data-inertia-enabled', 'true');
    slider.pointer('pointerdown', 20);
    slider.pointer('pointermove', 68, 20);
    slider.pointer('pointerup', 68);
    assert.equal(slider.pendingFrames, 1);
    slider.interaction.dispose();
    assert.equal(slider.pendingFrames, 0);
    slider.advance(100);
    assert.deepEqual(slider.completions, []);
});

test('feedback resets on incomplete release and remains active only during successful completion', async () => {
    const slider = createSlider();
    slider.pointer('pointerdown', 20);
    slider.pointer('pointermove', 150);
    slider.pointer('pointerup', 150);
    assert.equal(slider.track.hasAttribute('data-unlocked'), false);
    assert.deepEqual(slider.completions, []);

    slider.pointer('pointerdown', 20);
    slider.pointer('pointermove', 160);
    slider.pointer('pointerup', 160);
    assert.deepEqual(slider.completions, ['CompleteSlideAsync']);
    assert.equal(slider.track.hasAttribute('data-unlocked'), true);
    await slider.finish();
    assert.equal(slider.track.hasAttribute('data-unlocked'), false);
    slider.interaction.dispose();
});

test('keyboard activation uses the same feedback and disabled sliders cannot unlock', async () => {
    const slider = createSlider();
    slider.button.disabled = true;
    slider.pointer('pointerdown', 20);
    slider.pointer('pointermove', 164);
    slider.button.dispatchEvent(Object.assign(new Event('click'), { detail: 0 }));
    assert.equal(slider.track.hasAttribute('data-unlocked'), false);
    assert.deepEqual(slider.completions, []);

    slider.button.disabled = false;
    slider.button.dispatchEvent(Object.assign(new Event('click'), { detail: 0 }));
    assert.equal(slider.track.hasAttribute('data-unlocked'), true);
    await slider.finish();
    assert.equal(slider.track.hasAttribute('data-unlocked'), false);
    slider.interaction.dispose();
});
