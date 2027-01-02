import assert from 'node:assert/strict';
import { test } from 'node:test';
import { attach } from '../../../PRLab.UI/wwwroot/js/slider.js';

function setup(rootFontSize = 16) {
    const button = new EventTarget();
    button.disabled = false;
    button.focus = () => {};
    let capture = null;
    button.setPointerCapture = id => { capture = id; };
    button.hasPointerCapture = id => capture === id;
    button.releasePointerCapture = () => { capture = null; };

    let offset = null;
    const attributes = new Map();
    const handle = {
        getBoundingClientRect: () => ({ width: 46 * rootFontSize / 16 }),
        querySelector: () => button,
        setAttribute: (name, value) => attributes.set(name, value),
        removeAttribute: name => attributes.delete(name),
        style: {
            setProperty: (_, value) => { offset = value; },
            removeProperty: () => { offset = null; }
        }
    };
    let progress = null;
    const trackAttributes = new Map();
    const documentElement = {};
    const track = {
        ownerDocument: {
            documentElement,
            defaultView: {
                getComputedStyle: element => element === documentElement
                    ? { fontSize: `${rootFontSize}px` }
                    : { left: `${5 * rootFontSize / 16}px` }
            }
        },
        getBoundingClientRect: () => ({ width: 350 * rootFontSize / 16 }),
        querySelector: () => handle,
        setAttribute: (name, value) => trackAttributes.set(name, value),
        removeAttribute: name => trackAttributes.delete(name),
        hasAttribute: name => trackAttributes.has(name),
        getAttribute: name => trackAttributes.get(name) ?? null,
        toggleAttribute(name, enabled) {
            if (enabled) trackAttributes.set(name, '');
            else trackAttributes.delete(name);
        },
        style: {
            setProperty: (_, value) => { progress = value; },
            removeProperty: () => { progress = null; }
        }
    };
    const calls = [];
    const interaction = attach(track, { invokeMethodAsync: async method => calls.push(method) });

    function pointer(type, x, pointerId = 1) {
        const event = new Event(type, { cancelable: true });
        Object.assign(event, { pointerId, clientX: x, isPrimary: true, button: 0 });
        button.dispatchEvent(event);
    }

    function click(detail) {
        const event = new Event('click');
        Object.assign(event, { detail });
        button.dispatchEvent(event);
    }

    return { button, pointer, click, calls, interaction, offset: () => offset, progress: () => progress, dragging: () => attributes.has('data-dragging') };
}

test('a partial slide resets without completion', () => {
    const slider = setup();
    slider.pointer('pointerdown', 25);
    slider.pointer('pointermove', 150);
    assert.equal(slider.offset(), '7.8125rem');
    assert.equal(slider.dragging(), true);
    slider.pointer('pointerup', 150);
    assert.equal(slider.offset(), null);
    assert.equal(slider.progress(), null);
    assert.equal(slider.dragging(), false);
    assert.deepEqual(slider.calls, []);
    slider.interaction.dispose();
});

test('a full slide clamps to the end and dispatches exactly once on release', () => {
    const slider = setup();
    slider.pointer('pointerdown', 25);
    slider.pointer('pointermove', 500);
    assert.equal(slider.offset(), '18.375rem');
    assert.equal(slider.progress(), '100%');
    assert.deepEqual(slider.calls, []);
    slider.pointer('pointerup', 500);
    slider.click(1);
    assert.equal(slider.offset(), null);
    assert.equal(slider.progress(), null);
    assert.equal(slider.dragging(), false);
    assert.deepEqual(slider.calls, ['CompleteSlideAsync']);
    slider.interaction.dispose();
});

test('cancelled pointer capture never completes', () => {
    const slider = setup();
    slider.pointer('pointerdown', 25);
    slider.pointer('pointermove', 500);
    slider.pointer('pointercancel', 500);
    slider.pointer('pointerup', 500);
    assert.equal(slider.offset(), null);
    assert.equal(slider.progress(), null);
    assert.equal(slider.dragging(), false);
    assert.deepEqual(slider.calls, []);
    slider.interaction.dispose();
});

test('disabled slider rejects dragging and keyboard activation', () => {
    const slider = setup();
    slider.button.disabled = true;
    slider.pointer('pointerdown', 25);
    slider.pointer('pointerup', 500);
    slider.click(0);
    assert.deepEqual(slider.calls, []);
    slider.interaction.dispose();
});

test('keyboard activation is equivalent to a completed slide and pointer click is not', () => {
    const slider = setup();
    slider.click(1);
    assert.deepEqual(slider.calls, []);
    slider.click(0);
    assert.deepEqual(slider.calls, ['CompleteSlideAsync']);
    slider.interaction.dispose();
});

test('disposing removes listeners and resets an active drag', () => {
    const slider = setup();
    slider.pointer('pointerdown', 25);
    slider.pointer('pointermove', 300);
    slider.interaction.dispose();
    slider.pointer('pointerup', 500);
    slider.click(0);
    assert.equal(slider.offset(), null);
    assert.equal(slider.progress(), null);
    assert.equal(slider.dragging(), false);
    assert.deepEqual(slider.calls, []);
});
test('track interpolation follows normalized drag progress in both directions', () => {
    const slider = setup();
    slider.pointer('pointerdown', 25);
    slider.pointer('pointermove', 172);
    assert.equal(slider.progress(), '50%');
    slider.pointer('pointermove', 25);
    assert.equal(slider.progress(), '0%');
    slider.pointer('pointermove', -100);
    assert.equal(slider.progress(), '0%');
    slider.pointer('pointerup', 25);
    assert.equal(slider.progress(), null);
    assert.deepEqual(slider.calls, []);
    slider.interaction.dispose();
});
test('drag offset and completion scale with a larger root font size', () => {
    const slider = setup(20);
    slider.pointer('pointerdown', 25);
    slider.pointer('pointermove', 208.75);
    assert.equal(slider.offset(), '9.1875rem');
    assert.equal(slider.progress(), '50%');
    slider.pointer('pointermove', 500);
    assert.equal(slider.offset(), '18.375rem');
    assert.equal(slider.progress(), '100%');
    slider.pointer('pointerup', 500);
    assert.deepEqual(slider.calls, ['CompleteSlideAsync']);
    assert.equal(slider.offset(), null);
    slider.interaction.dispose();
});
