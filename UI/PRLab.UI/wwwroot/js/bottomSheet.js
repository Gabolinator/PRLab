const reasons = { handle: 0, backdrop: 1, escape: 2, drag: 3 };
const interactive = 'button, input, select, textarea, a, label, [contenteditable], [tabindex], [role="button"], [role="slider"], [data-sheet-no-drag], .prlab-slider';
const scrollLocks = new WeakMap();
const collapsedIndex = -1;
const dragReportInterval = 50;

function lockPage(doc) {
    const root = doc.documentElement;
    const lock = scrollLocks.get(doc);
    if (lock) {
        lock.count++;
        return;
    }
    scrollLocks.set(doc, { count: 1, overflow: root.style.overflow });
    root.style.overflow = 'hidden';
}

function unlockPage(doc) {
    const lock = scrollLocks.get(doc);
    if (!lock || --lock.count > 0) return;
    doc.documentElement.style.overflow = lock.overflow;
    scrollLocks.delete(doc);
}

export function attach(sheet, reference) {
    const doc = sheet.ownerDocument;
    const win = doc.defaultView;
    const handle = sheet.querySelector('[data-sheet-handle]');
    const regions = sheet.querySelector('[data-sheet-regions]');
    const collapsedContent = sheet.querySelector('[data-sheet-collapsed-content]');
    const content = sheet.querySelector('[data-sheet-content]');
    const inner = sheet.querySelector('[data-sheet-content-inner]');
    const viewport = win.visualViewport;
    const listeners = new AbortController();
    const options = { signal: listeners.signal };
    let gesture;
    let requestedOpen = false;
    let modal = false;
    let canDismiss = true;
    let threshold = 0.25;
    let closeTimer;
    let requesting = false;
    let suppressClick = false;
    let backdropDown = false;
    let pageLocked = false;
    let disposed = false;
    let collapsed = false;
    let snapPoints = [];
    let activeIndex = 0;
    let lastExpandedIndex = 0;
    let configuration = {};
    let pendingDestination = false;
    let destinationTimer;
    let heightAnimation;
    let lastHeight;
    let height = sheet.style.getPropertyValue('--sheet-height');
    let maximumHeight = sheet.style.getPropertyValue('--sheet-max-height');
    let collapsedHeight = sheet.style.getPropertyValue('--sheet-collapsed-height');
    let hasCollapsedContent = sheet.hasAttribute('data-has-collapsed-content');
    const reducedMotion = win.matchMedia('(prefers-reduced-motion: reduce)');

    function rem(pixels) {
        return pixels / parseFloat(win.getComputedStyle(doc.documentElement).fontSize);
    }

    function updateViewport() {
        if (viewport) {
            sheet.style.setProperty('--sheet-viewport-height', rem(viewport.height) + 'rem');
            sheet.style.setProperty('--sheet-viewport-bottom',
                rem(Math.max(0, win.innerHeight - viewport.height - viewport.offsetTop)) + 'rem');
        }
    }

    function updateOverflow() {
        sheet.toggleAttribute('data-content-fits', content.scrollHeight <= content.clientHeight + 1);
        sheet.toggleAttribute('data-collapsed-content-fits', collapsedContent.scrollHeight <= collapsedContent.clientHeight + 1);
        if (sheet.open && !heightAnimation) lastHeight = measureHeight();
    }

    function measureHeight() {
        return sheet.getBoundingClientRect().height;
    }

    function notify(method, ...args) {
        void reference.invokeMethodAsync(method, ...args).catch(error => {
            if (!disposed) console.error(error);
        });
    }

    function cancelDestination() {
        pendingDestination = false;
        win.clearTimeout(destinationTimer);
    }

    function finishDestination() {
        if (!pendingDestination) return;
        pendingDestination = false;
        if (configuration.reportReached && requestedOpen && sheet.hasAttribute('data-visible')) {
            notify('NotifySnapPointReachedAsync', activeIndex, rem(measureHeight()));
        }
    }

    function scheduleTranslationReached() {
        if (!configuration.reportReached || !requestedOpen) return;
        cancelDestination();
        pendingDestination = true;
        if (reducedMotion.matches) finishDestination();
        else destinationTimer = win.setTimeout(finishDestination, 230);
    }

    function cancelHeightAnimation() {
        const animation = heightAnimation;
        heightAnimation = undefined;
        animation?.cancel();
        sheet.removeAttribute('data-height-animating');
    }

    function animateHeight(from) {
        cancelHeightAnimation();
        const to = measureHeight();
        lastHeight = to;

        if (!requestedOpen || !sheet.hasAttribute('data-visible') || reducedMotion.matches ||
            from === undefined || Math.abs(from - to) < 0.5 || !sheet.animate) {
            finishDestination();
            return;
        }

        // Use measured lengths for both endpoints, including intrinsic (auto) heights.
        // The viewport limit remains active even when the configured maximum changes.
        const keyframes = [from, to].map(value => ({
            height: rem(value) + 'rem',
            maxHeight: 'var(--sheet-available-height)'
        }));
        const animation = sheet.animate(keyframes, { duration: 220, easing: 'ease', fill: 'both' });
        heightAnimation = animation;
        sheet.setAttribute('data-height-animating', '');
        animation.onfinish = () => {
            if (heightAnimation !== animation) return;
            // Resolve the natural height again in case content or viewport changed mid-transition.
            animateHeight(measureHeight());
        };
    }

    function updateHeight() {
        applySnapHeight();
        const nextHeight = sheet.style.getPropertyValue('--sheet-height');
        const nextMaximum = sheet.style.getPropertyValue('--sheet-max-height');
        const nextCollapsedHeight = sheet.style.getPropertyValue('--sheet-collapsed-height');
        const nextHasCollapsedContent = sheet.hasAttribute('data-has-collapsed-content');
        const maximumChanged = maximumHeight !== nextMaximum;
        const expandedChanged = height !== nextHeight;
        const collapsedChanged = collapsedHeight !== nextCollapsedHeight || hasCollapsedContent !== nextHasCollapsedContent;
        height = nextHeight;
        maximumHeight = nextMaximum;
        collapsedHeight = nextCollapsedHeight;
        hasCollapsedContent = nextHasCollapsedContent;

        if (!maximumChanged && !(collapsed ? collapsedChanged : expandedChanged) && !(gesture?.resize && collapsedChanged)) {
            restoreDragStyle();
            return;
        }

        if (!sheet.open || !requestedOpen || !sheet.hasAttribute('data-visible')) return;

        const from = heightAnimation || gesture?.resize ? measureHeight() : lastHeight;
        if (gesture?.resize) resetGesture();
        updateViewport();
        if (configuration.reportReached && (collapsed ? collapsedChanged || maximumChanged : snapPoints.length === 0 || maximumChanged)) {
            pendingDestination = true;
        }
        animateHeight(from);
    }

    function canCollapse() {
        return sheet.dataset.collapsible === 'true';
    }

    function validIndex(index) {
        return index === collapsedIndex ? canCollapse() : Number.isInteger(index) && index >= 0 && index < Math.max(1, snapPoints.length);
    }

    function applySnapHeight() {
        const value = snapPoints[lastExpandedIndex] ?? '';
        if (sheet.style.getPropertyValue('--sheet-snap-height') === value) return;
        if (value) sheet.style.setProperty('--sheet-snap-height', value);
        else sheet.style.removeProperty('--sheet-snap-height');
    }

    function applySnapPoint(index) {
        activeIndex = index;
        if (index !== collapsedIndex) lastExpandedIndex = index;
        applySnapHeight();
        applyCollapsedState(index === collapsedIndex);
    }

    function selectSnapPoint(index, from = measureHeight(), reportSelection = true) {
        const changed = index !== activeIndex;
        cancelDestination();
        applySnapPoint(index);
        pendingDestination = configuration.reportReached;
        if (changed && reportSelection && configuration.reportSelected) {
            notify('NotifySnapPointSelectedAsync', index);
        }
        animateHeight(from);
    }

    function updateHandle() {
        if (snapPoints.length > 1) handle.setAttribute('aria-keyshortcuts', 'ArrowUp ArrowDown');
        else handle.removeAttribute('aria-keyshortcuts');
        if (canCollapse()) {
            handle.setAttribute('aria-expanded', String(!collapsed));
            handle.setAttribute('aria-label', collapsed ? handle.dataset.expandLabel : handle.dataset.collapseLabel);
        } else {
            handle.removeAttribute('aria-expanded');
            handle.setAttribute('aria-label', handle.dataset.dismissLabel);
        }
    }

    function applyCollapsedState(value) {
        collapsed = value;
        const inactiveContent = collapsed ? regions : collapsedContent;
        if (inactiveContent.contains(doc.activeElement)) handle.focus({ preventScroll: true });
        sheet.toggleAttribute('data-collapsed', collapsed);
        regions.inert = collapsed;
        collapsedContent.inert = !collapsed;
        updateHandle();
    }

    function setCollapsed(value, from = measureHeight()) {
        selectSnapPoint(value ? collapsedIndex : lastExpandedIndex, from);
    }

    function startResize() {
        const from = measureHeight();
        cancelDestination();
        cancelHeightAnimation();
        // Measure the opposite state without rendering it, keeping Auto content in the DOM.
        sheet.toggleAttribute('data-collapsed', !collapsed);
        const to = measureHeight();
        sheet.toggleAttribute('data-collapsed', collapsed);
        return { from, to };
    }

    function measureSnapPoints() {
        sheet.removeAttribute('data-collapsed');
        const points = snapPoints.map((value, index) => {
            sheet.style.setProperty('--sheet-snap-height', value);
            return { index, height: measureHeight() };
        });
        if (canCollapse()) {
            sheet.setAttribute('data-collapsed', '');
            points.push({ index: collapsedIndex, height: measureHeight() });
        }
        sheet.toggleAttribute('data-collapsed', collapsed);
        applySnapHeight();
        return points;
    }

    function startSnapResize() {
        const from = measureHeight();
        cancelDestination();
        cancelHeightAnimation();
        const points = measureSnapPoints();
        const minimum = Math.min(...points.map(point => point.height));
        const maximum = Math.max(...points.map(point => point.height));
        return { from, points, minimum, maximum };
    }

    function recordSample(event) {
        const cutoff = event.timeStamp - (configuration.velocitySampleWindowMilliseconds ?? 100);
        gesture.samples.push({ y: event.clientY, time: event.timeStamp });
        gesture.samples = gesture.samples.filter(sample => sample.time >= cutoff);
    }

    function releaseVelocity() {
        const first = gesture.samples[0];
        const last = gesture.samples.at(-1);
        if (!first || !last || last.time <= first.time) return 0;
        return rem(first.y - last.y) / ((last.time - first.time) / 1000);
    }

    function nearestSnapPoint(points, currentHeight, velocity, direction) {
        let projected = currentHeight;
        if (configuration.enableInertia && Math.abs(velocity) >= (configuration.minimumInertiaVelocity ?? 8)) {
            const distance = velocity * Math.abs(velocity) / (2 * (configuration.inertiaDeceleration ?? 70));
            projected += distance * parseFloat(win.getComputedStyle(doc.documentElement).fontSize);
        }
        // Compare resolved geometry, preserving the caller's indexes even when points are unordered or clipped.
        return points.reduce((nearest, point) => {
            const distance = Math.abs(point.height - projected);
            const nearestDistance = Math.abs(nearest.height - projected);
            if (Math.abs(distance - nearestDistance) < 0.5 && Math.abs(point.height - nearest.height) < 0.5 &&
                (point.index === collapsedIndex || nearest.index === collapsedIndex)) {
                if (direction < 0) return point.index === collapsedIndex ? point : nearest;
                if (direction > 0) return point.index === collapsedIndex ? nearest : point;
            }
            if (distance < nearestDistance || (distance === nearestDistance && point.index === activeIndex)) return point;
            return nearest;
        }).index;
    }

    function stepSnapPoint(direction) {
        const from = measureHeight();
        cancelHeightAnimation();
        const points = measureSnapPoints();
        const selected = points.find(point => point.index === activeIndex);
        if (!selected) return;
        const equivalent = points.find(point => point.index !== activeIndex && Math.abs(point.height - selected.height) < 0.5 &&
            (direction < 0 ? point.index === collapsedIndex : activeIndex === collapsedIndex));
        if (equivalent) {
            selectSnapPoint(equivalent.index, from);
            return;
        }
        const adjacent = points.filter(point => (point.height - selected.height) * direction > 0.5)
            .sort((left, right) => (left.height - right.height) * direction)[0];
        if (adjacent) selectSnapPoint(adjacent.index, from);
        else animateHeight(from);
    }

    function reportDrag(method, currentHeight, velocity) {
        const resize = gesture.resize;
        const minimum = resize?.minimum ?? (resize ? Math.min(resize.from, resize.to) : 0);
        const maximum = resize?.maximum ?? (resize ? Math.max(resize.from, resize.to) : gesture.startHeight);
        const progress = maximum > minimum ? Math.min(1, Math.max(0, (currentHeight - minimum) / (maximum - minimum))) : 1;
        notify(method, rem(currentHeight), progress, velocity);
    }

    function reportDragChanged(event, currentHeight, force = false) {
        if (!configuration.reportDragChanged || (!force && event.timeStamp - gesture.lastReport < dragReportInterval)) return;
        gesture.lastReport = event.timeStamp;
        reportDrag('NotifyDragChangedAsync', currentHeight, releaseVelocity());
    }

    function restoreDragStyle() {
        if (!gesture?.dragging) return;
        const name = gesture.resize ? '--sheet-drag-height' : '--sheet-offset';
        const value = rem(gesture.resize ? gesture.currentHeight : gesture.offset) + 'rem';
        if (sheet.style.getPropertyValue(name) !== value) sheet.style.setProperty(name, value);
    }

    const observer = new win.ResizeObserver(updateOverflow);
    observer.observe(sheet);
    observer.observe(content);
    observer.observe(inner);
    observer.observe(collapsedContent);
    viewport?.addEventListener('resize', updateViewport, options);
    viewport?.addEventListener('scroll', updateViewport, options);
    reducedMotion.addEventListener?.('change', () => {
        if (reducedMotion.matches && heightAnimation) {
            cancelHeightAnimation();
            lastHeight = measureHeight();
            finishDestination();
        }
    }, options);
    const removalObserver = new win.MutationObserver(() => {
        if (!sheet.isConnected) dispose();
        else updateHeight();
    });
    removalObserver.observe(doc.documentElement, { childList: true, subtree: true });
    removalObserver.observe(sheet, { attributes: true, attributeFilter: ['style', 'data-has-collapsed-content'] });

    async function request(reason) {
        if (requesting || !requestedOpen) return;
        requesting = true;
        try {
            await reference.invokeMethodAsync('RequestDismissAsync', reason);
        } finally {
            requesting = false;
        }
    }

    function resetGesture(keepOffset = false) {
        const pointerId = gesture?.id;
        gesture = undefined;
        sheet.removeAttribute('data-dragging');
        sheet.style.removeProperty('--sheet-drag-height');
        if (!keepOffset) sheet.style.removeProperty('--sheet-offset');
        if (pointerId !== undefined && sheet.hasPointerCapture(pointerId)) {
            sheet.releasePointerCapture(pointerId);
        }
    }

    function outside(event) {
        const rect = sheet.getBoundingClientRect();
        return event.target === sheet && (event.clientY < rect.top || event.clientY > rect.bottom ||
            event.clientX < rect.left || event.clientX > rect.right);
    }

    function dragAllowed(event) {
        const target = event.target;
        const mode = sheet.dataset.drag;
        if (mode === 'None' || outside(event)) return false;
        if (handle.contains(target)) return true;
        if (target.closest(interactive)) return false;
        if (collapsed && (mode !== 'EntireSheet' || !collapsedContent.contains(target))) return false;
        if (mode === 'Handle') return false;
        if (target.closest('[data-sheet-header]')) return true;
        if (mode !== 'EntireSheet') return false;
        // A scrollable body owns vertical scrolling. Its handle and header remain draggable.
        const scrollableContent = collapsed ? collapsedContent : content;
        if (scrollableContent.contains(target) && scrollableContent.scrollHeight > scrollableContent.clientHeight + 1) return false;
        for (let element = target; element && element !== sheet; element = element.parentElement) {
            if (element.scrollHeight > element.clientHeight + 1 &&
                /auto|scroll/.test(win.getComputedStyle(element).overflowY)) return false;
        }
        return true;
    }

    function pointerDown(event) {
        suppressClick = false;
        backdropDown = outside(event);
        if (!requestedOpen || requesting || gesture || !event.isPrimary || event.button !== 0 || !dragAllowed(event)) return;
        gesture = { id: event.pointerId, x: event.clientX, y: event.clientY, offset: 0, dragging: false,
            startHeight: measureHeight(), samples: [], lastReport: -Infinity };
        recordSample(event);
    }

    function pointerMove(event) {
        if (!gesture || gesture.id !== event.pointerId) return;
        const dy = event.clientY - gesture.y;
        const dx = event.clientX - gesture.x;
        const distance = snapPoints.length > 1 ? Math.abs(dy) : collapsed ? -dy : dy;
        recordSample(event);
        if (!gesture.dragging) {
            if (Math.abs(dx) > 5 && Math.abs(dx) >= Math.abs(dy)) {
                resetGesture();
                return;
            }
            if (distance < 5 || distance <= Math.abs(dx)) return;
            gesture.dragging = true;
            cancelDestination();
            sheet.setPointerCapture(event.pointerId);
            if (snapPoints.length > 1) gesture.resize = startSnapResize();
            else if (canCollapse()) gesture.resize = startResize();
            sheet.setAttribute('data-dragging', '');
            if (configuration.reportDragStarted) {
                reportDrag('NotifyDragStartedAsync', gesture.resize?.from ?? gesture.startHeight, releaseVelocity());
            }
        }
        gesture.offset = Math.max(0, distance);
        if (gesture.resize?.points) {
            const { from, minimum, maximum } = gesture.resize;
            const nextHeight = Math.min(maximum, Math.max(minimum, from - dy));
            gesture.currentHeight = nextHeight;
            sheet.style.setProperty('--sheet-drag-height', rem(nextHeight) + 'rem');
            reportDragChanged(event, nextHeight);
        } else if (gesture.resize) {
            const { from, to } = gesture.resize;
            const travel = Math.abs(to - from);
            const direction = Math.sign(to - from);
            const nextHeight = from + direction * Math.min(travel, gesture.offset);
            gesture.currentHeight = nextHeight;
            sheet.style.setProperty('--sheet-drag-height', rem(nextHeight) + 'rem');
            reportDragChanged(event, nextHeight);
        } else {
            sheet.style.setProperty('--sheet-offset', rem(gesture.offset) + 'rem');
            reportDragChanged(event, Math.max(0, gesture.startHeight - gesture.offset));
        }
        event.preventDefault();
    }

    function pointerUp(event) {
        if (!gesture || gesture.id !== event.pointerId) return;
        const dragged = gesture.dragging;
        suppressClick = dragged;
        recordSample(event);
        const from = gesture.resize ? measureHeight() : Math.max(0, gesture.startHeight - gesture.offset);
        if (dragged) reportDragChanged(event, from, true);
        if (gesture.resize?.points) {
            const index = nearestSnapPoint(gesture.resize.points, from, releaseVelocity(), Math.sign(gesture.y - event.clientY));
            resetGesture();
            selectSnapPoint(index, from);
            return;
        }
        if (gesture.resize) {
            const travel = Math.abs(gesture.resize.to - gesture.resize.from);
            const changeState = gesture.offset >= Math.max(5, travel * threshold);
            resetGesture();
            setCollapsed(changeState ? !collapsed : collapsed, from);
            return;
        }
        const dismiss = dragged && canDismiss && gesture.offset >= sheet.offsetHeight * threshold;
        resetGesture(dismiss);
        if (dismiss) {
            void request(reasons.drag).finally(() => {
                sheet.style.removeProperty('--sheet-offset');
                scheduleTranslationReached();
            });
        } else if (dragged) scheduleTranslationReached();
    }

    function pointerCancel(event) {
        if (gesture?.id === event.pointerId) {
            suppressClick = gesture.dragging;
            const from = gesture.resize ? measureHeight() : undefined;
            resetGesture();
            if (from !== undefined) {
                pendingDestination = configuration.reportReached;
                animateHeight(from);
            } else if (suppressClick) scheduleTranslationReached();
        }
    }

    sheet.addEventListener('pointerdown', pointerDown, options);
    win.addEventListener('pointermove', pointerMove, options);
    win.addEventListener('pointerup', pointerUp, options);
    win.addEventListener('pointercancel', pointerCancel, options);
    sheet.addEventListener('lostpointercapture', event => {
        // Touch pointers can implicitly capture the handle before capture transfers to the sheet.
        // The former capture target's bubbling event must not cancel the sheet's gesture.
        if (event.target === sheet) pointerCancel(event);
    }, options);
    sheet.addEventListener('click', event => {
        if (suppressClick && event.detail !== 0) {
            suppressClick = false;
            event.preventDefault();
            event.stopImmediatePropagation();
            return;
        }
        if (handle.contains(event.target)) {
            if (canCollapse() && requestedOpen) setCollapsed(!collapsed);
            else void request(reasons.handle);
        }
        else if (modal && backdropDown && outside(event)) void request(reasons.backdrop);
        backdropDown = false;
    }, { ...options, capture: true });

    sheet.addEventListener('cancel', event => {
        event.preventDefault();
        void request(reasons.escape);
    }, options);
    sheet.addEventListener('keydown', event => {
        if (requestedOpen && snapPoints.length > 1 && handle.contains(event.target) &&
            (event.key === 'ArrowUp' || event.key === 'ArrowDown')) {
            event.preventDefault();
            if (gesture) resetGesture();
            stepSnapPoint(event.key === 'ArrowUp' ? 1 : -1);
        } else if (!modal && event.key === 'Escape' && !event.defaultPrevented) {
            event.preventDefault();
            void request(reasons.escape);
        }
    }, options);

    function close() {
        cancelDestination();
        cancelHeightAnimation();
        lastHeight = undefined;
        if (sheet.open) sheet.close();
        applyCollapsedState(false);
        if (pageLocked) {
            unlockPage(doc);
            pageLocked = false;
        }
    }

    function dispose() {
        if (disposed) return;
        disposed = true;
        requestedOpen = false;
        listeners.abort();
        observer.disconnect();
        removalObserver.disconnect();
        win.clearTimeout(closeTimer);
        resetGesture();
        close();
    }

    return {
        sync(open, nextModal, dismissOnDrag, dismissFraction, nextConfiguration = configuration) {
            if (disposed) return;
            const wasOpen = requestedOpen;
            const nextPoints = nextConfiguration.snapPoints ?? [];
            const pointsChanged = nextPoints.length !== snapPoints.length || nextPoints.some((point, index) => point !== snapPoints[index]);
            const requestedIndex = nextConfiguration.activeIndex;
            const selectionChanged = requestedIndex !== configuration.activeIndex;
            configuration = nextConfiguration;
            snapPoints = nextPoints;
            requestedOpen = open;
            canDismiss = dismissOnDrag;
            threshold = dismissFraction;
            if (sheet.dataset.drag === 'None' || !open) resetGesture();
            if (open) {
                win.clearTimeout(closeTimer);
                if (sheet.open && modal !== nextModal) {
                    resetGesture();
                    close();
                }
                modal = nextModal;
                updateViewport();
                const opening = !sheet.open || !wasOpen;
                const defaultIndex = configuration.defaultIndex ?? 0;
                if (!validIndex(lastExpandedIndex) || lastExpandedIndex === collapsedIndex) lastExpandedIndex = 0;
                if (opening) {
                    const initialIndex = requestedIndex ?? defaultIndex;
                    lastExpandedIndex = defaultIndex === collapsedIndex ? 0 : defaultIndex;
                    applySnapPoint(initialIndex);
                } else if ((selectionChanged && requestedIndex != null && requestedIndex !== activeIndex) ||
                    pointsChanged || !validIndex(activeIndex)) {
                    const from = heightAnimation || gesture?.resize ? measureHeight() : lastHeight;
                    if (gesture) resetGesture();
                    const index = selectionChanged && requestedIndex != null ? requestedIndex
                        : validIndex(activeIndex) ? activeIndex : validIndex(lastExpandedIndex) ? lastExpandedIndex : defaultIndex;
                    selectSnapPoint(index, from, requestedIndex == null || index !== requestedIndex);
                } else {
                    applySnapHeight();
                    updateHandle();
                }
                if (!sheet.open) {
                    if (modal) {
                        sheet.showModal();
                        lockPage(doc);
                        pageLocked = true;
                    } else sheet.show();
                    // Establish the off-screen layout before applying the opening transform.
                    sheet.getBoundingClientRect();
                }
                updateHeight();
                updateOverflow();
                sheet.setAttribute('data-visible', '');
                if (opening) {
                    if (requestedIndex == null && configuration.reportSelected) notify('NotifySnapPointSelectedAsync', activeIndex);
                    pendingDestination = configuration.reportReached;
                    finishDestination();
                }
            } else if (sheet.open && sheet.hasAttribute('data-visible')) {
                cancelDestination();
                sheet.removeAttribute('data-visible');
                if (reducedMotion.matches) close();
                else closeTimer = win.setTimeout(close, 230);
            }
        },
        dispose
    };
}

