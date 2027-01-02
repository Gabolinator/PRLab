import assert from 'node:assert/strict';
import test from 'node:test';
import { attach } from '../../../PRLab.UI/wwwroot/js/bottomSheet.js';

class Element extends EventTarget {
    attributes = new Set();
    attributeValues = new Map();
    styles = new Map();
    captured = new Set();
    dataset = { drag: 'Handle' };
    offsetHeight = 400;
    clientHeight = 200;
    scrollHeight = 200;
    naturalHeight = 400;
    naturalCollapsedHeight = 32;
    snapHeights = new Map();
    open = false;
    style = {
        setProperty: (name, value) => this.styles.set(name, value),
        removeProperty: name => this.styles.delete(name),
        getPropertyValue: name => this.styles.get(name) ?? ''
    };
    toggleAttribute(name, enabled) { enabled ? this.attributes.add(name) : this.attributes.delete(name); }
    setAttribute(name, value = '') { this.attributes.add(name); this.attributeValues.set(name, value); }
    removeAttribute(name) { this.attributes.delete(name); this.attributeValues.delete(name); }
    hasAttribute(name) { return this.attributes.has(name); }
    getBoundingClientRect() {
        const dragHeight = this.styles.get('--sheet-drag-height');
        const snapHeight = this.styles.get('--sheet-snap-height');
        const expandedHeight = this.snapHeights.get(snapHeight) ?? (snapHeight?.endsWith('rem')
            ? Number.parseFloat(snapHeight) * 16 : this.naturalHeight);
        const collapsedSetting = this.styles.get('--sheet-collapsed-height');
        const collapsedHeight = this.snapHeights.get(collapsedSetting) ?? (collapsedSetting?.endsWith('rem')
            ? Number.parseFloat(collapsedSetting) * 16 : this.naturalCollapsedHeight);
        const height = this.animation?.height ?? (dragHeight ? Number.parseFloat(dragHeight) * 16
            : this.hasAttribute('data-collapsed') ? collapsedHeight : expandedHeight);
        return { top: 700 - height, bottom: 700, left: 0, right: 400, height };
    }
    animate(keyframes, options) {
        const element = this;
        const animation = {
            keyframes, options, height: Number.parseFloat(keyframes[0].height) * 16,
            cancelled: false,
            cancel() {
                this.cancelled = true;
                if (element.animation === this) element.animation = undefined;
            },
            finish() {
                this.height = Number.parseFloat(keyframes[1].height) * 16;
                this.onfinish?.();
            }
        };
        this.animation = animation;
        return animation;
    }
    contains(target) { return target === this; }
    closest() { return null; }
    setPointerCapture(id) { this.captured.add(id); }
    hasPointerCapture(id) { return this.captured.has(id); }
    releasePointerCapture(id) { this.captured.delete(id); }
    showModal() { this.open = true; this.modal = true; }
    show() { this.open = true; this.modal = false; }
    close() { this.open = false; }
}

function setup(mode = 'Handle', prefersReducedMotion = true, collapsible = false, configuration = {}) {
    const sheet = new Element();
    const handle = new Element();
    const regions = new Element();
    const collapsedContent = new Element();
    const content = new Element();
    const inner = new Element();
    const win = new EventTarget();
    const reasons = [];
    const notifications = [];
    let disconnected = false;
    let onRemoval;
    let onResize;
    sheet.dataset.drag = mode;
    sheet.dataset.collapsible = String(collapsible);
    handle.dataset.dismissLabel = 'Close';
    handle.dataset.collapseLabel = 'Collapse';
    handle.dataset.expandLabel = 'Expand';
    sheet.querySelector = selector => ({ '[data-sheet-handle]': handle,
        '[data-sheet-regions]': regions, '[data-sheet-collapsed-content]': collapsedContent,
        '[data-sheet-content]': content, '[data-sheet-content-inner]': inner })[selector];
    sheet.ownerDocument = { defaultView: win, documentElement: { style: { overflow: '' } } };
    handle.focus = () => { sheet.ownerDocument.activeElement = handle; };
    win.getComputedStyle = () => ({ fontSize: '16px', overflowY: 'auto' });
    win.ResizeObserver = class {
        constructor(callback) { onResize = callback; }
        observe() {}
        disconnect() { disconnected = true; }
    };
    win.MutationObserver = class {
        constructor(callback) { onRemoval = callback; }
        observe() {}
        disconnect() {}
    };
    sheet.isConnected = true;
    const motion = new EventTarget();
    motion.matches = prefersReducedMotion;
    win.matchMedia = () => motion;
    win.clearTimeout = clearTimeout;
    win.setTimeout = setTimeout;
    sheet.style.setProperty('--sheet-height', 'auto');
    sheet.style.setProperty('--sheet-max-height', '100%');
    const interaction = attach(sheet, { invokeMethodAsync: async (method, ...args) => {
        if (method === 'RequestDismissAsync') reasons.push(args[0]);
        else notifications.push({ method, args });
    } });

    function dispatch(element, type, target, x, y, timeStamp) {
        const event = new Event(type, { cancelable: true });
        Object.defineProperties(event, {
            target: { value: target }, clientX: { value: x }, clientY: { value: y },
            pointerId: { value: 1 }, isPrimary: { value: true }, button: { value: 0 }, detail: { value: 1 }
        });
        if (timeStamp !== undefined) Object.defineProperty(event, 'timeStamp', { value: timeStamp });
        element.dispatchEvent(event);
        return event;
    }

    interaction.sync(true, true, true, 0.25, configuration);
    return { sheet, handle, regions, collapsedContent, content, win, reasons, notifications, interaction, dispatch,
        disconnected: () => disconnected,
        resize: () => onResize(),
        setReducedMotion: value => { motion.matches = value; motion.dispatchEvent(new Event('change')); },
        setHeight: (height, naturalHeight, maximumHeight = '100%') => {
            sheet.style.setProperty('--sheet-height', height);
            sheet.style.setProperty('--sheet-max-height', maximumHeight);
            sheet.naturalHeight = naturalHeight;
            onRemoval();
        },
        setCollapsedHeight: (height, naturalHeight = 32, hasContent = true) => {
            sheet.style.setProperty('--sheet-collapsed-height', height);
            sheet.naturalCollapsedHeight = naturalHeight;
            sheet.toggleAttribute('data-has-collapsed-content', hasContent);
            onRemoval();
        },
        remove: () => { sheet.isConnected = false; onRemoval(); } };
}

test('drag follows pointer and requests controlled dismissal above threshold', async () => {
    const { sheet, handle, win, reasons, dispatch, interaction } = setup();
    dispatch(sheet, 'pointerdown', handle, 100, 320);
    dispatch(win, 'pointermove', handle, 100, 440);
    assert.equal(sheet.styles.get('--sheet-offset'), '7.5rem');
    dispatch(win, 'pointerup', handle, 100, 440);
    assert.deepEqual(reasons, [3]);
    assert.equal(sheet.open, true);
    assert.equal(sheet.styles.get('--sheet-offset'), '7.5rem');
    await Promise.resolve();
    await Promise.resolve();
    assert.equal(sheet.styles.has('--sheet-offset'), false);
    interaction.dispose();
});

test('short, horizontal and cancelled gestures do not dismiss', () => {
    const { sheet, handle, win, reasons, dispatch, interaction } = setup();
    dispatch(sheet, 'pointerdown', handle, 100, 320);
    dispatch(win, 'pointermove', handle, 100, 350);
    dispatch(win, 'pointerup', handle, 100, 350);
    dispatch(sheet, 'pointerdown', handle, 100, 320);
    dispatch(win, 'pointermove', handle, 200, 325);
    dispatch(win, 'pointerup', handle, 200, 500);
    dispatch(sheet, 'pointerdown', handle, 100, 320);
    dispatch(win, 'pointermove', handle, 100, 500);
    dispatch(win, 'pointercancel', handle, 100, 500);
    assert.deepEqual(reasons, []);
    assert.equal(sheet.styles.has('--sheet-offset'), false);
    assert.equal(sheet.captured.size, 0);
    interaction.dispose();
});

test('scrolling content and interactive children retain their gestures', () => {
    const { sheet, content, win, reasons, dispatch, interaction } = setup('EntireSheet');
    content.scrollHeight = 500;
    dispatch(sheet, 'pointerdown', content, 100, 320);
    assert.equal(dispatch(win, 'pointermove', content, 100, 550).defaultPrevented, false);
    dispatch(win, 'pointerup', content, 100, 550);
    const slider = new Element();
    slider.closest = () => slider;
    dispatch(sheet, 'pointerdown', slider, 100, 320);
    assert.equal(dispatch(win, 'pointermove', slider, 100, 550).defaultPrevented, false);
    dispatch(win, 'pointerup', slider, 100, 550);
    assert.deepEqual(reasons, []);
    interaction.dispose();
});

test('visibility and modality updates close and dispose all listeners', () => {
    const { sheet, handle, reasons, dispatch, interaction, disconnected } = setup();
    assert.equal(sheet.modal, true);
    assert.equal(sheet.ownerDocument.documentElement.style.overflow, 'hidden');
    interaction.sync(true, false, true, 0.25);
    assert.equal(sheet.modal, false);
    assert.equal(sheet.ownerDocument.documentElement.style.overflow, '');
    interaction.sync(false, false, true, 0.25);
    assert.equal(sheet.open, false);
    interaction.dispose();
    dispatch(sheet, 'click', handle, 100, 320);
    assert.deepEqual(reasons, []);
    assert.equal(disconnected(), true);
});

test('backdrop and Escape request dismissal and dragging can be non-dismissing', async () => {
    const { sheet, handle, win, reasons, dispatch, interaction } = setup();
    interaction.sync(true, true, false, 0.25);
    dispatch(sheet, 'pointerdown', sheet, 100, 50);
    dispatch(sheet, 'click', sheet, 100, 50);
    await Promise.resolve();
    sheet.dispatchEvent(new Event('cancel', { cancelable: true }));
    await Promise.resolve();
    dispatch(sheet, 'pointerdown', handle, 100, 320);
    dispatch(win, 'pointermove', handle, 100, 550);
    dispatch(win, 'pointerup', handle, 100, 550);
    assert.deepEqual(reasons, [1, 2]);
    interaction.dispose();
});

test('header and whole-sheet targets allow non-interactive drag surfaces', () => {
    const headerExample = setup('Header');
    const header = new Element();
    header.closest = selector => selector === '[data-sheet-header]' ? header : null;
    headerExample.dispatch(headerExample.sheet, 'pointerdown', header, 100, 320);
    headerExample.dispatch(headerExample.win, 'pointermove', header, 100, 400);
    assert.equal(headerExample.sheet.styles.get('--sheet-offset'), '5rem');
    headerExample.dispatch(headerExample.win, 'pointercancel', header, 100, 400);
    headerExample.interaction.dispose();

    const entire = setup('EntireSheet');
    entire.dispatch(entire.sheet, 'pointerdown', entire.content, 100, 320);
    entire.dispatch(entire.win, 'pointermove', entire.content, 100, 400);
    assert.equal(entire.sheet.styles.get('--sheet-offset'), '5rem');
    entire.interaction.dispose();
});

test('removing the sheet unlocks the page and disposes its listeners', () => {
    const { sheet, handle, win, dispatch, reasons, remove, disconnected } = setup();
    dispatch(sheet, 'pointerdown', handle, 100, 320);
    dispatch(win, 'pointermove', handle, 100, 400);
    remove();
    assert.equal(sheet.ownerDocument.documentElement.style.overflow, '');
    assert.equal(sheet.open, false);
    assert.equal(disconnected(), true);
    assert.equal(sheet.captured.size, 0);
    dispatch(win, 'pointerup', handle, 100, 500);
    assert.deepEqual(reasons, []);
});

test('open sheet animates between auto, fixed and relative heights and restores intrinsic sizing', () => {
    const { sheet, interaction, setHeight } = setup('Handle', false);
    assert.equal(sheet.animation, undefined);
    setHeight('22rem', 352);
    assert.deepEqual(sheet.animation.keyframes, [
        { height: '25rem', maxHeight: 'var(--sheet-available-height)' },
        { height: '22rem', maxHeight: 'var(--sheet-available-height)' }
    ]);
    sheet.animation.finish();
    assert.equal(sheet.animation, undefined);
    setHeight('65vh', 520);
    assert.equal(sheet.animation.keyframes[0].height, '22rem');
    assert.equal(sheet.animation.keyframes[1].height, '32.5rem');
    sheet.animation.finish();
    setHeight('auto', 400);
    assert.equal(sheet.animation.keyframes[0].height, '32.5rem');
    assert.equal(sheet.animation.keyframes[1].height, '25rem');
    sheet.animation.finish();
    assert.equal(sheet.style.getPropertyValue('--sheet-height'), 'auto');
    assert.equal(sheet.animation, undefined);
    assert.equal(sheet.open, true);
    interaction.dispose();
});

test('rapid changes start from the current animated height and honor maximum height changes', () => {
    const { sheet, interaction, setHeight } = setup('Handle', false);
    setHeight('65vh', 560);
    const first = sheet.animation;
    first.height = 480;
    setHeight('65vh', 320, '40vh');
    assert.equal(first.cancelled, true);
    assert.equal(sheet.animation.keyframes[0].height, '30rem');
    assert.equal(sheet.animation.keyframes[1].height, '20rem');
    // A stale completion must not cancel the replacement animation.
    first.onfinish();
    assert.equal(sheet.animation.keyframes[1].height, '20rem');
    sheet.animation.finish();
    assert.equal(sheet.animation, undefined);
    interaction.dispose();
});

test('transition to auto remeasures when content changes before completion', () => {
    const { sheet, interaction, setHeight } = setup('Handle', false);
    setHeight('22rem', 352);
    sheet.animation.finish();
    setHeight('auto', 400);
    sheet.naturalHeight = 480;
    sheet.animation.finish();
    assert.equal(sheet.animation.keyframes[0].height, '25rem');
    assert.equal(sheet.animation.keyframes[1].height, '30rem');
    sheet.animation.finish();
    assert.equal(sheet.animation, undefined);
    interaction.dispose();
});

test('reduced motion and closing or removing a sheet prevent stale height animations', () => {
    const reduced = setup();
    reduced.setHeight('22rem', 352);
    assert.equal(reduced.sheet.animation, undefined);
    reduced.interaction.dispose();

    const active = setup('Handle', false);
    active.setHeight('22rem', 352);
    const animation = active.sheet.animation;
    active.setReducedMotion(true);
    assert.equal(animation.cancelled, true);
    assert.equal(active.sheet.animation, undefined);
    active.interaction.sync(false, true, true, 0.25);
    active.setHeight('auto', 400);
    assert.equal(active.sheet.animation, undefined);
    active.interaction.sync(true, true, true, 0.25);
    assert.equal(active.sheet.animation, undefined);
    active.setReducedMotion(false);
    active.setHeight('65vh', 520);
    const removedAnimation = active.sheet.animation;
    active.remove();
    assert.equal(removedAnimation.cancelled, true);
    assert.equal(active.sheet.animation, undefined);
});

test('drag down collapses to the handle and drag up expands without dismissal', () => {
    const { sheet, handle, regions, win, reasons, interaction, dispatch } = setup('Handle', false, true);
    dispatch(sheet, 'pointerdown', handle, 100, 320);
    dispatch(win, 'pointermove', handle, 100, 440);
    assert.equal(sheet.styles.get('--sheet-drag-height'), '17.5rem');
    dispatch(win, 'pointerup', handle, 100, 440);
    assert.equal(sheet.hasAttribute('data-collapsed'), true);
    assert.equal(regions.inert, true);
    assert.equal(handle.attributeValues.get('aria-expanded'), 'false');
    assert.equal(handle.attributeValues.get('aria-label'), 'Expand');
    assert.equal(sheet.animation.keyframes[0].height, '17.5rem');
    assert.equal(sheet.animation.keyframes[1].height, '2rem');
    sheet.animation.finish();
    assert.equal(sheet.getBoundingClientRect().height, 32);
    assert.equal(sheet.open, true);

    dispatch(sheet, 'pointerdown', handle, 100, 680);
    dispatch(win, 'pointermove', handle, 100, 520);
    assert.equal(sheet.styles.get('--sheet-drag-height'), '12rem');
    dispatch(win, 'pointerup', handle, 100, 520);
    assert.equal(sheet.hasAttribute('data-collapsed'), false);
    assert.equal(regions.inert, false);
    assert.equal(handle.attributeValues.get('aria-expanded'), 'true');
    assert.equal(handle.attributeValues.get('aria-label'), 'Collapse');
    assert.equal(sheet.animation.keyframes[0].height, '12rem');
    assert.equal(sheet.animation.keyframes[1].height, '25rem');
    sheet.animation.finish();
    assert.equal(sheet.getBoundingClientRect().height, 400);
    assert.deepEqual(reasons, []);
    interaction.dispose();
});

test('drag cannot move the handle beyond its collapsed height and short or cancelled gestures restore state', () => {
    const { sheet, handle, win, interaction, dispatch } = setup('Handle', false, true);
    dispatch(sheet, 'pointerdown', handle, 100, 320);
    dispatch(win, 'pointermove', handle, 100, 350);
    dispatch(win, 'pointerup', handle, 100, 350);
    assert.equal(sheet.hasAttribute('data-collapsed'), false);
    assert.equal(sheet.animation.keyframes[1].height, '25rem');
    sheet.animation.finish();
    dispatch(sheet, 'pointerdown', handle, 100, 320);
    dispatch(win, 'pointermove', handle, 100, 1000);
    assert.equal(sheet.getBoundingClientRect().height, 32);
    dispatch(win, 'pointerup', handle, 100, 1000);
    assert.equal(sheet.hasAttribute('data-collapsed'), true);
    assert.equal(sheet.animation, undefined);

    dispatch(sheet, 'pointerdown', handle, 100, 680);
    dispatch(win, 'pointermove', handle, 100, 640);
    dispatch(win, 'pointerup', handle, 100, 640);
    assert.equal(sheet.hasAttribute('data-collapsed'), true);
    assert.equal(sheet.animation.keyframes[1].height, '2rem');
    sheet.animation.finish();
    dispatch(sheet, 'pointerdown', handle, 100, 680);
    dispatch(win, 'pointermove', handle, 100, 500);
    dispatch(win, 'pointercancel', handle, 100, 500);
    assert.equal(sheet.hasAttribute('data-collapsed'), true);
    assert.equal(sheet.animation.keyframes[1].height, '2rem');
    assert.equal(sheet.captured.size, 0);
    interaction.dispose();
});

test('handle activation toggles collapse, restores focus and expands to the latest height', () => {
    const { sheet, handle, regions, interaction, dispatch, setHeight, reasons } = setup('Handle', true, true);
    sheet.ownerDocument.activeElement = regions;
    interaction.sync(true, true, false, 0.25);
    dispatch(sheet, 'click', handle, 100, 320);
    assert.equal(sheet.hasAttribute('data-collapsed'), true);
    assert.equal(sheet.ownerDocument.activeElement, handle);
    setHeight('65vh', 520);
    assert.equal(sheet.getBoundingClientRect().height, 32);
    dispatch(sheet, 'click', handle, 100, 680);
    assert.equal(sheet.hasAttribute('data-collapsed'), false);
    assert.equal(sheet.getBoundingClientRect().height, 520);
    assert.deepEqual(reasons, []);

    dispatch(sheet, 'click', handle, 100, 320);
    interaction.sync(false, true, false, 0.25);
    assert.equal(sheet.open, false);
    assert.equal(sheet.hasAttribute('data-collapsed'), false);
    interaction.sync(true, true, false, 0.25);
    assert.equal(sheet.getBoundingClientRect().height, 520);
    interaction.dispose();
});

test('disabling collapsibility while collapsed expands and restores dismissal behavior', () => {
    const { sheet, handle, regions, interaction, dispatch, reasons } = setup('Handle', true, true);
    dispatch(sheet, 'click', handle, 100, 320);
    assert.equal(regions.inert, true);
    sheet.dataset.collapsible = 'false';
    interaction.sync(true, true, true, 0.25);
    assert.equal(sheet.hasAttribute('data-collapsed'), false);
    assert.equal(regions.inert, false);
    assert.equal(handle.hasAttribute('aria-expanded'), false);
    assert.equal(handle.attributeValues.get('aria-label'), 'Close');
    dispatch(sheet, 'click', handle, 100, 320);
    assert.deepEqual(reasons, [0]);
    interaction.dispose();
});

const snapConfiguration = {
    snapPoints: ['10rem', '25rem', '40rem'], defaultIndex: 1, activeIndex: null,
    enableInertia: true, inertiaDeceleration: 70, minimumInertiaVelocity: 8,
    velocitySampleWindowMilliseconds: 100, reportSelected: true, reportReached: true,
    reportDragStarted: true, reportDragChanged: true
};

function events(notifications, method) {
    return notifications.filter(notification => notification.method === method).map(notification => notification.args);
}

test('default snap point and programmatic selection animate and report only the final destination', () => {
    const example = setup('Handle', false, true, snapConfiguration);
    const { sheet, interaction, notifications, regions } = example;
    assert.equal(sheet.getBoundingClientRect().height, 400);
    assert.deepEqual(events(notifications, 'NotifySnapPointSelectedAsync'), [[1]]);
    assert.deepEqual(events(notifications, 'NotifySnapPointReachedAsync'), [[1, 25]]);
    notifications.length = 0;

    interaction.sync(true, true, true, 0.25, { ...snapConfiguration, activeIndex: 2 });
    const first = sheet.animation;
    assert.equal(first.keyframes[1].height, '40rem');
    first.height = 480;
    interaction.sync(true, true, true, 0.25, { ...snapConfiguration, activeIndex: 0 });
    assert.equal(first.cancelled, true);
    assert.equal(sheet.animation.keyframes[0].height, '30rem');
    assert.equal(sheet.animation.keyframes[1].height, '10rem');
    first.onfinish();
    assert.deepEqual(events(notifications, 'NotifySnapPointReachedAsync'), []);
    sheet.animation.finish();
    assert.deepEqual(events(notifications, 'NotifySnapPointReachedAsync'), [[0, 10]]);
    assert.deepEqual(events(notifications, 'NotifySnapPointSelectedAsync'), []);

    interaction.sync(true, true, true, 0.25, { ...snapConfiguration, activeIndex: -1 });
    assert.equal(regions.inert, true);
    sheet.animation.finish();
    assert.deepEqual(events(notifications, 'NotifySnapPointReachedAsync'), [[0, 10], [-1, 2]]);
    interaction.dispose();
});

test('slow drag settles at the nearest point and reports throttled drag data before reaching it', () => {
    const { sheet, handle, interaction, win, dispatch, notifications, reasons } = setup('Handle', false, false, snapConfiguration);
    notifications.length = 0;
    dispatch(sheet, 'pointerdown', handle, 100, 320, 0);
    dispatch(win, 'pointermove', handle, 100, 350, 20);
    dispatch(win, 'pointermove', handle, 100, 390, 40);
    dispatch(win, 'pointermove', handle, 100, 440, 80);
    dispatch(win, 'pointermove', handle, 100, 470, 100);
    assert.equal(sheet.styles.get('--sheet-drag-height'), '15.625rem');
    dispatch(win, 'pointerup', handle, 100, 470, 400);
    assert.equal(sheet.animation.keyframes[1].height, '10rem');
    assert.deepEqual(events(notifications, 'NotifySnapPointSelectedAsync'), [[0]]);
    assert.equal(events(notifications, 'NotifyDragStartedAsync').length, 1);
    const updates = events(notifications, 'NotifyDragChangedAsync');
    assert.equal(updates.length, 3);
    assert.equal(updates.at(-1)[0], 15.625);
    assert.equal(updates.at(-1)[2], 0);
    assert.ok(updates[0][2] < 0);
    assert.deepEqual(events(notifications, 'NotifySnapPointReachedAsync'), []);
    // Bound value echoed by a parent during the animation must not restart it.
    const animation = sheet.animation;
    interaction.sync(true, true, true, 0.25, { ...snapConfiguration, activeIndex: 0 });
    assert.equal(sheet.animation, animation);
    sheet.animation.finish();
    assert.deepEqual(events(notifications, 'NotifySnapPointReachedAsync'), [[0, 10]]);
    assert.deepEqual(reasons, []);
    interaction.dispose();
});

test('fast upward and downward flicks can skip intermediate snap points', () => {
    const config = { ...snapConfiguration, defaultIndex: 0 };
    const { sheet, handle, interaction, win, dispatch, notifications } = setup('Handle', false, true, config);
    notifications.length = 0;
    dispatch(sheet, 'pointerdown', handle, 100, 560, 0);
    dispatch(win, 'pointermove', handle, 100, 480, 50);
    dispatch(win, 'pointerup', handle, 100, 480, 60);
    assert.equal(sheet.animation.keyframes[1].height, '40rem');
    sheet.animation.finish();
    dispatch(sheet, 'pointerdown', handle, 100, 80, 200);
    dispatch(win, 'pointermove', handle, 100, 180, 250);
    dispatch(win, 'pointerup', handle, 100, 180, 260);
    assert.equal(sheet.animation.keyframes[1].height, '2rem');
    sheet.animation.finish();
    assert.deepEqual(events(notifications, 'NotifySnapPointSelectedAsync'), [[2], [-1]]);
    assert.deepEqual(events(notifications, 'NotifySnapPointReachedAsync'), [[2, 40], [-1, 2]]);
    interaction.dispose();
});

test('inertia disabled or a stale release uses the nearest geometric point', () => {
    for (const [enabled, releaseTime] of [[false, 60], [true, 400]]) {
        const config = { ...snapConfiguration, defaultIndex: 0, enableInertia: enabled };
        const { sheet, handle, interaction, win, dispatch, notifications } = setup('Handle', false, false, config);
        notifications.length = 0;
        dispatch(sheet, 'pointerdown', handle, 100, 560, 0);
        dispatch(win, 'pointermove', handle, 100, 480, 50);
        dispatch(win, 'pointerup', handle, 100, 480, releaseTime);
        assert.equal(sheet.animation.keyframes[1].height, '10rem');
        sheet.animation.finish();
        assert.deepEqual(events(notifications, 'NotifySnapPointSelectedAsync'), []);
        assert.deepEqual(events(notifications, 'NotifySnapPointReachedAsync'), [[0, 10]]);
        interaction.dispose();
    }
});

test('mixed and unordered snap points use measured heights, retaining indexes when capped points coincide', () => {
    const config = { ...snapConfiguration, snapPoints: ['40rem', 'auto', '10rem'], defaultIndex: 1, enableInertia: false };
    const { sheet, handle, interaction, win, dispatch, notifications } = setup('Handle', true, false, config);
    sheet.snapHeights.set('40rem', 400);
    notifications.length = 0;
    // Auto and the capped first point have the same rendered height. Stay on the current index.
    dispatch(sheet, 'pointerdown', handle, 100, 320, 0);
    dispatch(win, 'pointermove', handle, 100, 330, 50);
    dispatch(win, 'pointerup', handle, 100, 330, 60);
    assert.deepEqual(events(notifications, 'NotifySnapPointSelectedAsync'), []);
    assert.deepEqual(events(notifications, 'NotifySnapPointReachedAsync'), [[1, 25]]);
    dispatch(sheet, 'pointerdown', handle, 100, 320, 100);
    dispatch(win, 'pointermove', handle, 100, 540, 200);
    dispatch(win, 'pointerup', handle, 100, 540, 210);
    assert.deepEqual(events(notifications, 'NotifySnapPointSelectedAsync'), [[2]]);
    assert.deepEqual(events(notifications, 'NotifySnapPointReachedAsync'), [[1, 25], [2, 10]]);
    interaction.dispose();
});

test('keyboard steps through measured snap heights including the collapsed handle', () => {
    const { sheet, handle, interaction, notifications } = setup('Handle', true, true, {
        ...snapConfiguration, snapPoints: ['40rem', '10rem', '25rem'], defaultIndex: 1
    });
    notifications.length = 0;
    function press(key) {
        const event = new Event('keydown', { cancelable: true });
        Object.defineProperties(event, { target: { value: handle }, key: { value: key } });
        sheet.dispatchEvent(event);
        assert.equal(event.defaultPrevented, true);
    }
    assert.equal(handle.attributeValues.get('aria-keyshortcuts'), 'ArrowUp ArrowDown');
    press('ArrowUp');
    press('ArrowUp');
    press('ArrowUp');
    press('ArrowDown');
    press('ArrowDown');
    press('ArrowDown');
    assert.deepEqual(events(notifications, 'NotifySnapPointSelectedAsync'), [[2], [0], [2], [1], [-1]]);
    assert.deepEqual(events(notifications, 'NotifySnapPointReachedAsync'), [[2, 25], [0, 40], [2, 25], [1, 10], [-1, 2]]);
    interaction.dispose();
});

test('one explicit snap point preserves legacy drag dismissal and supports programmatic collapse', async () => {
    const config = { ...snapConfiguration, snapPoints: ['25rem'], defaultIndex: 0 };
    const legacy = setup('Handle', true, false, config);
    legacy.dispatch(legacy.sheet, 'pointerdown', legacy.handle, 100, 320, 0);
    legacy.dispatch(legacy.win, 'pointermove', legacy.handle, 100, 440, 50);
    legacy.dispatch(legacy.win, 'pointerup', legacy.handle, 100, 440, 60);
    assert.deepEqual(legacy.reasons, [3]);
    await Promise.resolve();
    await Promise.resolve();
    legacy.interaction.dispose();

    const collapsed = setup('Handle', true, true, config);
    collapsed.interaction.sync(true, true, true, 0.25, { ...config, activeIndex: -1 });
    assert.equal(collapsed.sheet.getBoundingClientRect().height, 32);
    collapsed.interaction.sync(true, true, true, 0.25, { ...config, activeIndex: 0 });
    assert.equal(collapsed.sheet.getBoundingClientRect().height, 400);
    collapsed.interaction.dispose();
});

test('new points and closed programmatic selection resolve without stale destinations', () => {
    const config = { ...snapConfiguration, defaultIndex: 0 };
    const { sheet, interaction, notifications, setReducedMotion } = setup('Handle', false, false, config);
    notifications.length = 0;
    interaction.sync(true, true, true, 0.25, { ...config, activeIndex: 2 });
    const old = sheet.animation;
    setReducedMotion(true);
    assert.equal(old.cancelled, true);
    assert.deepEqual(events(notifications, 'NotifySnapPointReachedAsync'), [[2, 40]]);
    interaction.sync(false, true, true, 0.25, { ...config, activeIndex: 2 });
    notifications.length = 0;
    interaction.sync(false, true, true, 0.25, { ...config, activeIndex: 1 });
    assert.deepEqual(notifications, []);
    interaction.sync(true, true, true, 0.25, { ...config, activeIndex: 1 });
    assert.equal(sheet.getBoundingClientRect().height, 400);
    assert.deepEqual(events(notifications, 'NotifySnapPointReachedAsync'), [[1, 25]]);
    interaction.dispose();
});

test('capture transfer from a child does not cancel the sheet drag, but loss on the sheet does', () => {
    const { sheet, handle, interaction, win, dispatch } = setup('Handle', true, false, snapConfiguration);
    interaction.sync(true, false, true, 0.25, snapConfiguration);
    const root = sheet.ownerDocument.documentElement;
    assert.equal(root.style.overflow, '');

    dispatch(sheet, 'pointerdown', handle, 100, 320, 0);
    dispatch(win, 'pointermove', handle, 100, 400, 50);
    dispatch(sheet, 'lostpointercapture', handle, 100, 400, 60);
    dispatch(win, 'pointermove', handle, 100, 440, 150);
    assert.equal(sheet.styles.get('--sheet-drag-height'), '17.5rem');
    assert.equal(sheet.hasAttribute('data-dragging'), true);
    assert.equal(root.style.overflow, '');
    dispatch(sheet, 'lostpointercapture', sheet, 100, 440, 160);
    assert.equal(sheet.hasAttribute('data-dragging'), false);
    assert.equal(sheet.styles.has('--sheet-drag-height'), false);
    interaction.dispose();
});

test('collapsed height and content participate in animations and only the active region is interactive', () => {
    const { sheet, handle, regions, collapsedContent, interaction, setCollapsedHeight, notifications } =
        setup('Handle', false, true, snapConfiguration);
    notifications.length = 0;
    setCollapsedHeight('8rem');
    assert.equal(sheet.animation, undefined);
    assert.equal(collapsedContent.inert, true);
    interaction.sync(true, true, true, 0.25, { ...snapConfiguration, activeIndex: -1 });
    assert.equal(sheet.animation.keyframes[1].height, '8rem');
    assert.equal(regions.inert, true);
    assert.equal(collapsedContent.inert, false);
    sheet.animation.finish();
    assert.deepEqual(events(notifications, 'NotifySnapPointReachedAsync'), [[-1, 8]]);

    setCollapsedHeight('auto', 160);
    assert.equal(sheet.animation.keyframes[0].height, '8rem');
    assert.equal(sheet.animation.keyframes[1].height, '10rem');
    sheet.animation.finish();
    assert.deepEqual(events(notifications, 'NotifySnapPointReachedAsync'), [[-1, 8], [-1, 10]]);
    sheet.ownerDocument.activeElement = collapsedContent;
    interaction.sync(true, true, true, 0.25, { ...snapConfiguration, activeIndex: 1 });
    assert.equal(sheet.ownerDocument.activeElement, handle);
    assert.equal(regions.inert, false);
    assert.equal(collapsedContent.inert, true);
    sheet.animation.finish();
    assert.equal(sheet.getBoundingClientRect().height, 400);
    interaction.dispose();
});

test('collapsed content can share an expanded snap height and drag still changes the visible state', () => {
    const config = { ...snapConfiguration, defaultIndex: 0, enableInertia: false };
    const { sheet, handle, collapsedContent, interaction, setCollapsedHeight, win, dispatch, notifications } =
        setup('Handle', true, true, config);
    setCollapsedHeight('10rem');
    notifications.length = 0;
    dispatch(sheet, 'pointerdown', handle, 100, 560, 0);
    dispatch(win, 'pointermove', handle, 100, 600, 100);
    dispatch(win, 'pointerup', handle, 100, 600, 110);
    assert.equal(sheet.getBoundingClientRect().height, 160);
    assert.equal(sheet.hasAttribute('data-collapsed'), true);
    assert.equal(collapsedContent.inert, false);

    dispatch(sheet, 'pointerdown', handle, 100, 560, 200);
    dispatch(win, 'pointermove', handle, 100, 540, 300);
    dispatch(win, 'pointerup', handle, 100, 540, 310);
    assert.equal(sheet.getBoundingClientRect().height, 160);
    assert.equal(sheet.hasAttribute('data-collapsed'), false);
    assert.equal(collapsedContent.inert, true);
    assert.deepEqual(events(notifications, 'NotifySnapPointSelectedAsync'), [[-1], [0]]);
    interaction.dispose();
});

test('collapsed content respects interactive children and scrollable areas for whole-sheet dragging', () => {
    const { sheet, handle, collapsedContent, interaction, win, dispatch, setCollapsedHeight } =
        setup('EntireSheet', true, true);
    setCollapsedHeight('8rem');
    dispatch(sheet, 'click', handle, 100, 320);
    const button = new Element();
    button.closest = () => button;
    dispatch(sheet, 'pointerdown', button, 100, 600);
    assert.equal(dispatch(win, 'pointermove', button, 100, 480).defaultPrevented, false);
    dispatch(win, 'pointerup', button, 100, 480);

    collapsedContent.scrollHeight = 300;
    dispatch(sheet, 'pointerdown', collapsedContent, 100, 600);
    assert.equal(dispatch(win, 'pointermove', collapsedContent, 100, 480).defaultPrevented, false);
    dispatch(win, 'pointerup', collapsedContent, 100, 480);
    collapsedContent.scrollHeight = collapsedContent.clientHeight;
    dispatch(sheet, 'pointerdown', collapsedContent, 100, 600);
    dispatch(win, 'pointermove', collapsedContent, 100, 480);
    dispatch(win, 'pointerup', collapsedContent, 100, 480);
    assert.equal(sheet.hasAttribute('data-collapsed'), false);
    interaction.dispose();
});

