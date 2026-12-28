// Draggable sidebar resizer. Drag the handle to resize; double-click to reset.
// Width is stored in the CSS variable --sidebar-width and persisted to localStorage.
window.appUi = {
    readBootstrap: function () {
        var element = document.getElementById('smartdocs-bootstrap');
        return element ? element.textContent : null;
    },

    waitForIdle: function () {
        return new Promise(function (resolve) {
            if (window.requestIdleCallback) {
                window.requestIdleCallback(function () { resolve(); }, { timeout: 2000 });
            } else {
                window.setTimeout(resolve, 0);
            }
        });
    },

    initResizer: function () {
        try {
            var saved = localStorage.getItem('lh-sidebar-width');
            if (saved) {
                document.documentElement.style.setProperty('--sidebar-width', saved);
            }
        } catch (e) { /* ignore */ }

        var resizer = document.querySelector('.sidebar-resizer');
        if (!resizer || resizer.dataset.init === '1') {
            return;
        }
        resizer.dataset.init = '1';

        var dragging = false;
        var minWidth = 180;
        var maxWidth = 640;

        function clientX(e) {
            return e.touches && e.touches.length ? e.touches[0].clientX : e.clientX;
        }

        function onMove(e) {
            if (!dragging) { return; }
            var width = Math.max(minWidth, Math.min(maxWidth, clientX(e)));
            document.documentElement.style.setProperty('--sidebar-width', width + 'px');
        }

        function stop() {
            if (!dragging) { return; }
            dragging = false;
            document.body.style.userSelect = '';
            document.body.style.cursor = '';
            try {
                var w = getComputedStyle(document.documentElement).getPropertyValue('--sidebar-width').trim();
                localStorage.setItem('lh-sidebar-width', w);
            } catch (e) { /* ignore */ }
        }

        resizer.addEventListener('mousedown', function () {
            dragging = true;
            document.body.style.userSelect = 'none';
            document.body.style.cursor = 'col-resize';
        });
        resizer.addEventListener('touchstart', function () { dragging = true; }, { passive: true });
        window.addEventListener('mousemove', onMove);
        window.addEventListener('touchmove', onMove, { passive: true });
        window.addEventListener('mouseup', stop);
        window.addEventListener('touchend', stop);

        resizer.addEventListener('dblclick', function () {
            document.documentElement.style.setProperty('--sidebar-width', '280px');
            try { localStorage.setItem('lh-sidebar-width', '280px'); } catch (e) { /* ignore */ }
        });
    },

    // Resizer for the docked right-hand TOC pane. The handle sits on the pane's
    // LEFT edge and is (re)created by Blazor whenever the pane is shown, so we use
    // event delegation on the document instead of binding to a specific element.
    initTocResizer: function () {
        if (window.__lhTocResizerInit) { return; }
        window.__lhTocResizerInit = true;

        try {
            var saved = localStorage.getItem('lh-toc-width');
            if (saved) {
                document.documentElement.style.setProperty('--toc-width', saved);
            }
        } catch (e) { /* ignore */ }

        var dragging = false;
        var minWidth = 180;
        var maxWidth = 560;

        function clientX(e) {
            return e.touches && e.touches.length ? e.touches[0].clientX : e.clientX;
        }

        function onMove(e) {
            if (!dragging) { return; }
            // Pane is docked to the right edge; width grows as the pointer moves left.
            var width = Math.max(minWidth, Math.min(maxWidth, window.innerWidth - clientX(e)));
            document.documentElement.style.setProperty('--toc-width', width + 'px');
        }

        function stop() {
            if (!dragging) { return; }
            dragging = false;
            document.body.style.userSelect = '';
            document.body.style.cursor = '';
            try {
                var w = getComputedStyle(document.documentElement).getPropertyValue('--toc-width').trim();
                if (w) { localStorage.setItem('lh-toc-width', w); }
            } catch (e) { /* ignore */ }
        }

        document.addEventListener('mousedown', function (e) {
            if (e.target && e.target.classList && e.target.classList.contains('toc-resizer')) {
                dragging = true;
                document.body.style.userSelect = 'none';
                document.body.style.cursor = 'col-resize';
                e.preventDefault();
            }
        });
        document.addEventListener('dblclick', function (e) {
            if (e.target && e.target.classList && e.target.classList.contains('toc-resizer')) {
                document.documentElement.style.setProperty('--toc-width', '260px');
                try { localStorage.setItem('lh-toc-width', '260px'); } catch (e2) { /* ignore */ }
            }
        });
        window.addEventListener('mousemove', onMove);
        window.addEventListener('touchmove', onMove, { passive: true });
        window.addEventListener('mouseup', stop);
        window.addEventListener('touchend', stop);
    },

    // Scroll the currently-selected sidebar item into view (called after navigation).
    scrollActiveNavIntoView: function () {
        try {
            var el = document.querySelector('.sidebar .nav-link.active');
            if (el) { el.scrollIntoView({ block: 'nearest', inline: 'nearest' }); }
        } catch (e) { /* ignore */ }
    },

    // Responsive: collapse the sidebar to the icon rail on narrow viewports (usable via the hover
    // flyout), expand it on wide ones. Only notifies Blazor when crossing the breakpoint.
    initResponsive: function (dotNetRef) {
        if (window.__lhResponsive) { return; }
        window.__lhResponsive = true;

        var breakpoint = 820;
        var last = null;
        var timer;

        function report() {
            var collapsed = window.innerWidth < breakpoint;
            if (collapsed === last) { return; }
            last = collapsed;
            try { dotNetRef.invokeMethodAsync('SetSidebarCollapsed', collapsed); } catch (e) { /* ignore */ }
        }

        report();
        window.addEventListener('resize', function () {
            clearTimeout(timer);
            timer = setTimeout(report, 120);
        });
    },

    // Publish the live header height as --header-h so the fixed panels (notifications, collapsed
    // sidebar flyout) dock under it exactly, even when the section tabs wrap onto a second line.
    initHeaderMetrics: function () {
        if (window.__lhHeaderMetrics) { return; }
        window.__lhHeaderMetrics = true;

        function apply() {
            var page = document.querySelector('.page');
            if (!page) { return; }
            var top = document.querySelector('.topbar');
            var tabs = document.querySelector('.tabbar');
            var h = (top ? top.offsetHeight : 0) + (tabs ? tabs.offsetHeight : 0);
            if (h > 0) { page.style.setProperty('--header-h', h + 'px'); }
        }

        apply();

        if (window.ResizeObserver) {
            var ro = new ResizeObserver(apply);
            var top = document.querySelector('.topbar');
            var tabs = document.querySelector('.tabbar');
            if (top) { ro.observe(top); }
            if (tabs) { ro.observe(tabs); }
        }

        window.addEventListener('resize', apply);
    }
};

// The native dialog traps focus without loading any search module, even on an empty open.
(function () {
    var lifetime;
    appUi.openSearchDialog = function (element, receiver) {
        if (!lifetime) {
            lifetime = new AbortController();
            var options = { signal: lifetime.signal };
            function report(foreground) {
                receiver.invokeMethodAsync('SearchEnvironmentChanged', foreground, navigator.onLine).catch(function () {});
            }
            function update() { report(!document.hidden); }
            document.addEventListener('visibilitychange', update, options);
            window.addEventListener('offline', update, options);
            window.addEventListener('online', update, options);
            window.addEventListener('pagehide', function () { report(false); }, options);
            window.addEventListener('pageshow', update, options);
            update();
        }
        var input = element.querySelector('input');
        function dismiss() { receiver.invokeMethodAsync('Dismiss').catch(function () {}); }
        element.addEventListener('cancel', function (event) { event.preventDefault(); dismiss(); });
        element.addEventListener('click', function (event) {
            if (event.target !== element) return;
            var r = element.getBoundingClientRect();
            if (event.clientX < r.left || event.clientX > r.right || event.clientY < r.top || event.clientY > r.bottom) dismiss();
        });
        element.addEventListener('keydown', function (event) {
            if (event.isComposing || event.ctrlKey || event.altKey || event.metaKey || event.shiftKey) return;
            // A nonempty input[type=search] otherwise consumes the first Escape to clear its text.
            if (event.key === 'Escape') {
                event.preventDefault();
                dismiss();
                return;
            }
            var onInput = event.target === input;
            if (!onInput && !event.target.matches('a[href]')) return;
            var links = Array.from(element.querySelectorAll('a[data-search-hit]'));
            if (!links.length) return;
            if (event.key === 'Enter' && onInput) {
                event.preventDefault();
                links[0].click();
            } else if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
                event.preventDefault();
                var index = links.indexOf(event.target);
                var next = event.key === 'ArrowDown' ? Math.min(index + 1, links.length - 1) : index - 1;
                (links[next] || input).focus();
            }
        });
        if (!element.open) element.showModal();
        input.focus();
    };
    appUi.closeSearchDialog = function () {
        var dialog = document.querySelector('dialog.search-box');
        if (dialog?.open) dialog.close();
        document.querySelector('.topbar-search:not(:disabled)')?.focus({ preventScroll: true });
    };
    appUi.forgetSearchDialog = function () {
        lifetime?.abort();
        lifetime = null;
    };
})();

// Space activates a focused link (anchors respond only to Enter by default), so Tabbing to a
// menu/article link and pressing Space selects it — matching button-like keyboard behaviour.
(function () {
    if (window.__lhSpaceActivate) { return; }
    window.__lhSpaceActivate = true;

    document.addEventListener('keydown', function (e) {
        if (e.key !== ' ' && e.key !== 'Spacebar') { return; }

        var el = document.activeElement;
        if (!el) { return; }

        if (el.tagName === 'A' && (
            el.classList.contains('nav-link') ||
            el.classList.contains('topmenu-link') ||
            el.classList.contains('breadcrumb-link') ||
            el.classList.contains('crumb-navbtn'))) {
            e.preventDefault();
            el.click();
            return;
        }

        // Folder summary: Space toggles expand/collapse (via the twisty, so it never navigates).
        if (el.tagName === 'SUMMARY' && el.closest('.dynnav')) {
            var tw = el.querySelector('.nav-twisty');
            if (tw) { e.preventDefault(); tw.click(); }
        }
    });
})();

// Sidebar keyboard: Arrow Up/Down move focus between menu items (like Tab / Shift+Tab); the menu
// no longer scrolls on plain arrows. Ctrl+Arrow Up/Down scrolls the menu instead.
(function () {
    if (window.__lhArrowNav) { return; }
    window.__lhArrowNav = true;

    function menuItems() {
        return Array.prototype.slice.call(
            document.querySelectorAll('.dynnav .nav-list a.nav-link, .dynnav .nav-list summary'));
    }

    function scrollParent(el) {
        var n = el;
        while (n && n !== document.body) {
            var s = getComputedStyle(n);
            if (/(auto|scroll)/.test(s.overflowY) && n.scrollHeight > n.clientHeight) { return n; }
            n = n.parentElement;
        }
        return document.scrollingElement || document.documentElement;
    }

    document.addEventListener('keydown', function (e) {
        if (e.key !== 'ArrowDown' && e.key !== 'ArrowUp') { return; }

        var el = document.activeElement;
        var isItem = el && ((el.tagName === 'A' && el.classList.contains('nav-link')) || el.tagName === 'SUMMARY');
        if (!isItem || !el.closest('.dynnav')) { return; }

        // Ctrl+Arrow → scroll the menu (the behaviour plain arrows used to have).
        if (e.ctrlKey) {
            e.preventDefault();
            scrollParent(el).scrollBy({ top: e.key === 'ArrowDown' ? 64 : -64 });
            return;
        }

        // Plain Arrow → move focus to the previous/next visible menu item.
        e.preventDefault();
        var items = menuItems();
        var i = items.indexOf(el);
        if (i < 0) { return; }
        var next = e.key === 'ArrowDown' ? i + 1 : i - 1;
        if (next >= 0 && next < items.length) {
            items[next].focus();
        }
    });
})();

// Left/Right arrows on a focused folder (section) collapse/expand it (standard tree behaviour).
// Sections are Blazor-controlled <details>, so we click the <summary> to keep Blazor's open state
// and lazy child-loading in sync rather than toggling the DOM attribute directly.
(function () {
    if (window.__lhTreeArrows) { return; }
    window.__lhTreeArrows = true;

    document.addEventListener('keydown', function (e) {
        if (e.key !== 'ArrowRight' && e.key !== 'ArrowLeft') { return; }

        var el = document.activeElement;
        if (!el || !el.closest('.dynnav')) { return; }

        // Article link: Left arrow selects (focuses) the containing folder.
        if (el.tagName === 'A' && el.classList.contains('nav-link')) {
            if (e.key === 'ArrowLeft') {
                var pd = el.closest('details');
                var psum = pd && pd.querySelector(':scope > summary');
                if (psum) { e.preventDefault(); psum.focus(); }
            }
            return;
        }

        // Folder summary: Right opens (or steps into first child); Left collapses (or steps to parent).
        // Expand/collapse goes through the twisty so it never navigates — only structural movement.
        if (el.tagName !== 'SUMMARY') { return; }

        var details = el.parentElement;
        if (!details || details.tagName !== 'DETAILS') { return; }
        var twisty = el.querySelector('.nav-twisty');

        if (e.key === 'ArrowRight') {
            e.preventDefault();
            if (!details.open) {
                if (twisty) { twisty.click(); } // open (no navigation)
            } else {
                var child = details.querySelector(':scope > ul.nav-list a.nav-link, :scope > ul.nav-list summary');
                if (child) { child.focus(); } // already open → step into first child
            }
        } else { // ArrowLeft
            e.preventDefault();
            if (details.open) {
                if (twisty) { twisty.click(); } // collapse (no navigation)
            } else {
                var parent = details.parentElement && details.parentElement.closest('details');
                var ps = parent && parent.querySelector(':scope > summary');
                if (ps) { ps.focus(); } // already closed → go to parent folder
            }
        }
    });
})();

// CSS :only-child ignores text nodes, so it also matches icons in the middle of a sentence.
// Enhance the rendered HTML rather than changing the stored Markdown render format.
(function () {
    function hasProse(block) {
        return Array.from(block.childNodes).some(node => node.nodeType === Node.TEXT_NODE && node.textContent.trim());
    }

    function prepareScreenshots() {
        const article = document.querySelector('article[data-document-route]');
        if (!article) return;

        const candidates = article.querySelectorAll(
            'p > img:only-child, p > a:only-child > img:only-child, td > img, td > a > img:only-child');
        for (const image of candidates) {
            const link = image.parentElement.matches('a') ? image.parentElement : null;
            const block = (link || image).parentElement;
            if (block.classList.contains('screenshot') || hasProse(block) || (link && hasProse(link))) continue;
            if (!/^https?:\/\/[^?#]+\.(?:png|jpe?g|gif|webp|avif|bmp)(?:[?#]|$)/i.test(image.src)) continue;

            let caption;
            if (block.matches('td')) {
                // A flow cell can include a fragment target, line breaks and an italic caption.
                if (Array.from(block.children).some(el => el !== (link || image) && !el.matches('a[id]:empty, br, em'))) continue;
                caption = block.querySelector(':scope > em');
            } else {
                const next = block.nextElementSibling;
                if (next?.matches('p') && next.querySelector(':scope > em:only-child') && !hasProse(next)) caption = next;
            }

            block.classList.add('screenshot');
            caption?.classList.add('screenshot-caption');
            if (!link) {
                const full = document.createElement('a');
                full.href = image.src;
                full.target = '_blank';
                full.rel = 'noopener';
                full.className = 'full-size';
                full.title = 'Open full-size image in a new tab';
                full.setAttribute('aria-label', image.alt ? `${full.title}: ${image.alt}` : full.title);
                image.replaceWith(full);
                full.append(image);
            } else if (link.href === image.src && !link.hasAttribute('download')) {
                link.classList.add('full-size');
            }
        }
    }

    prepareScreenshots();
    appUi.renderArticle = function () {
        prepareScreenshots();
        appUi.renderMermaid();
    };
})();

// ---------------------------------------------------------------------------
// Mermaid diagrams. The Markdown renderer emits ```mermaid fences as
// <pre class="mermaid">…source…</pre>; here we lazily import the local bundle
// and turn those into SVG after each
// content render. Diagrams re-render on theme change so they match light/dark.
(function () {
    var loadPromise = null;

    function isDark() {
        try {
            var bg = getComputedStyle(document.body).backgroundColor || '';
            var m = bg.match(/rgba?\((\d+),\s*(\d+),\s*(\d+)/i);
            if (!m) { return false; }
            var lum = (0.2126 * +m[1] + 0.7152 * +m[2] + 0.0722 * +m[3]) / 255;
            return lum < 0.5;
        } catch (e) { return false; }
    }

    function load() {
        if (loadPromise) { return loadPromise; }
        loadPromise = import('/js/mermaid.bundle.mjs')
            .then(function (mod) {
                var mermaid = mod.default;
                mermaid.initialize({ startOnLoad: false, theme: isDark() ? 'dark' : 'default' });
                return mermaid;
            });
        return loadPromise;
    }

    function run(nodes) {
        if (!nodes.length) { return; }
        load().then(function (mermaid) {
            nodes.forEach(function (n) {
                if (!n.hasAttribute('data-src')) { n.setAttribute('data-src', n.textContent); }
            });
            return mermaid.run({ nodes: nodes, suppressErrors: true });
        }).catch(function (error) { console.error('Could not render Mermaid diagram:', error); });
    }

    window.appUi = window.appUi || {};

    // Render any not-yet-processed diagrams (called after each content render).
    window.appUi.renderMermaid = function () {
        run(Array.prototype.slice.call(document.querySelectorAll('pre.mermaid:not([data-processed])')));
    };

    // Restore original source and re-render all diagrams with the current theme (on light/dark switch).
    window.appUi.rerenderMermaid = function () {
        if (!loadPromise) { window.appUi.renderMermaid(); return; }
        var all = Array.prototype.slice.call(document.querySelectorAll('pre.mermaid'));
        all.forEach(function (n) {
            var src = n.getAttribute('data-src');
            if (src !== null) { n.textContent = src; n.removeAttribute('data-processed'); }
        });
        load().then(function (mermaid) {
            try { mermaid.initialize({ startOnLoad: false, theme: isDark() ? 'dark' : 'default' }); } catch (e) { /* ignore */ }
            run(all);
        });
    };
})();

/* ---------------------------------------------------------------------------
   In-page anchors: scroll instead of navigating away.

   App.razor declares <base href="/">, and the HTML spec resolves a fragment-only
   href against the document base — not against the current URL. So every "#section"
   link (the table of contents, and any anchor an author writes inside an article)
   resolved to "/#section" and threw the reader out of the article onto the site
   root, without scrolling anywhere.

   Handled here rather than by rewriting hrefs, because it has to cover links that
   come from rendered Markdown as well as the ones the app renders itself.
   --------------------------------------------------------------------------- */
(function () {
    function fragmentOf(anchor) {
        var raw = anchor.getAttribute('href');
        return raw && raw.length > 1 && raw.charAt(0) === '#' ? raw.slice(1) : null;
    }

    function currentArticle() {
        var article = document.querySelector('article[data-document-route]');
        if (!article) return null;
        var route = location.pathname.replace(/^\/+|\/+$/g, '');
        var decoded = route;
        try { decoded = decodeURIComponent(route); } catch (e) { /* use literal path */ }
        var rendered = article.dataset.documentRoute.toLowerCase();
        return rendered === route.toLowerCase() || rendered === decoded.toLowerCase() ? article : null;
    }

    function find(id) {
        var rendered = document.querySelector('article[data-document-route]');
        if (rendered && !currentArticle()) return null; // The previous article can have the very same ID.
        var root = rendered || document;
        var decoded;
        try { decoded = decodeURIComponent(id); } catch (e) { decoded = id; }
        return root.querySelector('#' + CSS.escape(decoded))
            || root.querySelector('#' + CSS.escape(id))
            || root.querySelector('[name="' + CSS.escape(decoded) + '"]');
    }

    function reveal(target, smooth) {
        target.scrollIntoView({ behavior: smooth ? 'smooth' : 'auto', block: 'start' });

        // Move the caret so the heading is where keyboard and screen-reader users continue from.
        var restore = target.getAttribute('tabindex');
        if (restore === null) { target.setAttribute('tabindex', '-1'); }
        target.focus({ preventScroll: true });
        if (restore === null) { target.removeAttribute('tabindex'); }
    }

    function scrollerOf(el) {
        var e = el.parentElement;
        while (e) {
            if (/auto|scroll/.test(getComputedStyle(e).overflowY)) { return e; }
            e = e.parentElement;
        }
        return null;
    }

    function settled(target) {
        var box = scrollerOf(target);
        if (!box) { return true; }

        // A scroller that cannot scroll yet is not "already at the end" - it is a page that has not
        // finished arriving. Conflating the two made a single early scroll look successful while
        // the reader was still sitting at the top of the article.
        var overflows = box.scrollHeight - box.clientHeight > 1;
        var atTop = Math.abs(target.getBoundingClientRect().top - box.getBoundingClientRect().top) < 4;
        var atEnd = overflows && box.scrollTop >= box.scrollHeight - box.clientHeight - 1;

        return atTop || atEnd;
    }

    // Reaching the section once is not enough. The article arrives after the runtime boots, it
    // keeps growing as images lay out, and the runtime later replaces the rendered article - which
    // puts the reader back at the top. So keep re-asserting the requested section until the budget
    // runs out, and let any real gesture from the reader end the watch immediately.
    var cancelWatch = null;

    function honour(id, budgetMs) {
        cancelCorrection();
        var done = false;
        var timer;
        var destination = location.href;
        var deadline = Date.now() + budgetMs;
        var revealed = false;
        function stop() {
            done = true;
            clearTimeout(timer);
            if (cancelWatch === stop) cancelWatch = null;
            window.removeEventListener('wheel', stop);
            window.removeEventListener('keydown', stop);
            window.removeEventListener('touchstart', stop);
            window.removeEventListener('pointerdown', stop);
        }

        // Only one section can be the destination: without this, clicking a second entry while the
        // first watch is still running leaves two watches fighting over the same scroller.
        if (cancelWatch) { cancelWatch(); }
        cancelWatch = stop;

        function tick() {
            if (done) { return; }
            if (location.href !== destination) { stop(); return; }

            var target = find(id);
            if (target && (!revealed || !settled(target))) { reveal(target, false); revealed = true; }

            if (Date.now() > deadline) { stop(); } else { timer = setTimeout(tick, 120); }
        }

        window.addEventListener('wheel', stop, { passive: true, once: true });
        window.addEventListener('keydown', stop, { once: true });
        window.addEventListener('touchstart', stop, { passive: true, once: true });
        window.addEventListener('pointerdown', stop, { once: true });

        tick();
    }

    var lastUrl, lastArticle;
    function followCurrent(force) {
        var article = currentArticle();
        if (force || location.href !== lastUrl || article !== lastArticle) {
            lastUrl = location.href;
            lastArticle = article;
            if (location.hash.length > 1) honour(location.hash.slice(1), 8000);
            else if (cancelWatch) cancelWatch();
        }
    }
    // The browser changes the URL before Blazor releases the outgoing article. Keep its entry key
    // with the rendered visit, never with the current URL. History holds values only, not DOM nodes.
    const visits = new Map();
    const headings = 'h1[id],h2[id],h3[id],h4[id],h5[id],h6[id]';
    const blocks = 'h1,h2,h3,h4,h5,h6,p,li,tr,pre';
    const entryKey = () => window.navigation?.currentEntry?.key;
    const prefix = el => el.textContent.trim().replace(/\s+/g, ' ').slice(0, 80);
    let visit, traversal;

    function describe(article, el) {
        const before = [];
        for (const heading of article.querySelectorAll(headings)) {
            if (!(heading.compareDocumentPosition(el) & Node.DOCUMENT_POSITION_FOLLOWING)) break;
            before.push(heading.id);
        }
        return { id: el.id, type: el.localName, text: prefix(el), before: before.reverse() };
    }

    function uniqueId(article, id) {
        if (!id) return null;
        const matches = article.querySelectorAll('#' + CSS.escape(id));
        return matches.length === 1 ? matches[0] : null;
    }

    function inSection(article, mark) {
        const result = [];
        let section;
        for (const el of article.querySelectorAll(headings + ',' + mark.type)) {
            if (section === mark.before[0] && el.localName === mark.type) result.push(el);
            if (el.matches(headings)) section = el.id;
        }
        return result;
    }

    function resolve(article, mark) {
        const byId = uniqueId(article, mark.id);
        if (byId?.localName === mark.type) return byId;
        const matches = inSection(article, mark).filter(el => prefix(el) === mark.text);
        return matches.length === 1 ? matches[0] : null;
    }

    function capture({ article, box }) {
        const max = box.scrollHeight - box.clientHeight;
        if (max <= 0 || box.scrollTop <= 0 || !box.clientHeight) return { progress: 0 };
        const rect = box.getBoundingClientRect();
        const y = rect.top + box.clientHeight * 0.15;
        let el = document.elementFromPoint(rect.left + box.clientWidth / 2, y)?.closest(blocks);
        if (!el || !article.contains(el)) {
            // Whitespace between blocks: choose the next visible one, preferring a nested block.
            el = null;
            for (const candidate of article.querySelectorAll(blocks)) {
                if (el && !el.contains(candidate)) break;
                const bounds = candidate.getBoundingClientRect();
                if (bounds.top >= rect.bottom) break;
                if (bounds.bottom > y && bounds.height) el = candidate;
            }
        }
        const point = { progress: box.scrollTop / max };
        if (el) {
            point.mark = describe(article, el);
            point.offset = (el.getBoundingClientRect().top - rect.top) / box.clientHeight;
        }
        return point;
    }

    function align({ article, box }, point) {
        const mark = point.mark;
        let target = mark && resolve(article, mark);
        const offset = target ? point.offset * box.clientHeight : 0;
        if (mark && !target) {
            for (const id of mark.before) {
                const heading = uniqueId(article, id);
                if (heading?.matches(headings)) { target = heading; break; }
            }
        }
        const max = Math.max(0, box.scrollHeight - box.clientHeight);
        const top = target
            ? box.scrollTop + target.getBoundingClientRect().top - box.getBoundingClientRect().top - offset
            : point.progress * max;
        box.scrollTop = Math.max(0, Math.min(max, top));
    }

    // Endpoints use text offsets across inline markup. Short surrounding quotes distinguish a
    // surviving caret from the same numeric offset in unrelated replacement text.
    function endpoint(article, node, offset) {
        const el = (node.nodeType === Node.TEXT_NODE ? node.parentElement : node).closest(blocks);
        if (!el || !article.contains(el)) return null;
        const range = document.createRange();
        range.selectNodeContents(el);
        range.setEnd(node, offset);
        const index = range.toString().length;
        const text = el.textContent;
        return {
            mark: describe(article, el),
            left: text.slice(Math.max(0, index - 32), index), right: text.slice(index, index + 32)
        };
    }

    function findQuote(candidates, quote, offset) {
        if (!quote) return null;
        let found;
        for (const el of candidates) {
            const text = el.textContent;
            const start = text.indexOf(quote);
            if (start < 0) continue;
            if (found || start !== text.lastIndexOf(quote)) return null;
            let remaining = start + offset;
            const walker = document.createTreeWalker(el, NodeFilter.SHOW_TEXT);
            for (let node = walker.nextNode(); node; node = walker.nextNode()) {
                if (remaining <= node.length) {
                    found = [node, remaining];
                    break;
                }
                remaining -= node.length;
            }
        }
        return found;
    }

    function locate(article, saved, selected, start) {
        const match = resolve(article, saved.mark);
        const candidates = match ? [match] : inSection(article, saved.mark);
        const exact = findQuote(candidates, saved.left + saved.right, saved.left.length);
        if (exact) return exact;
        // An edit immediately beside the caret can change one side of the quote. Accept the other
        // side only when the two sides don't now point to different places.
        if (selected) return findQuote(candidates, selected, start ? 0 : selected.length);
        const left = findQuote(candidates, saved.left, saved.left.length);
        const right = findQuote(candidates, saved.right, 0);
        return left && right ? null : left || right;
    }

    function captureSelection(article) {
        const selection = window.getSelection();
        if (!selection?.rangeCount || !article.contains(selection.anchorNode) || !article.contains(selection.focusNode))
            return null;
        const anchor = endpoint(article, selection.anchorNode, selection.anchorOffset);
        const focus = selection.isCollapsed ? anchor : endpoint(article, selection.focusNode, selection.focusOffset);
        const range = selection.getRangeAt(0);
        const forward = range.startContainer === selection.anchorNode && range.startOffset === selection.anchorOffset;
        return anchor && focus ? { anchor, focus, forward, text: selection.toString() } : null;
    }

    function restoreSelection(article, saved) {
        if (!saved || (document.activeElement !== document.body && !article.contains(document.activeElement))) return;
        const anchor = locate(article, saved.anchor, saved.text, saved.forward);
        const focus = saved.anchor === saved.focus ? anchor : locate(article, saved.focus, saved.text, !saved.forward);
        if (!anchor || !focus) return;
        const selection = window.getSelection();
        selection.setBaseAndExtent(...anchor, ...focus);
        if (selection.toString() !== saved.text) selection.removeAllRanges();
    }

    function cancelCorrection() {
        if (!visit) return;
        visit.target = null;
        visit.swap = null;
        clearTimeout(visit.timer);
    }

    function correct(v, point) {
        if (cancelWatch || !point || currentArticle() !== v.article) return;
        v.target = point;
        align(v, point);
        v.sample = point;
        clearTimeout(v.timer);
        v.timer = setTimeout(() => {
            v.target = null;
            v.sample = capture(v);
        }, 2000);
    }

    function geometry(v) {
        return [v.box.clientWidth, v.box.clientHeight, v.article.clientWidth].join(':');
    }

    function observe(v) {
        const { article, box } = v;
        v.size = geometry(v);
        v.listeners = new AbortController();
        const options = { passive: true, signal: v.listeners.signal };
        for (const event of ['wheel', 'touchstart', 'pointerdown', 'keydown']) {
            window.addEventListener(event, cancelCorrection, options);
        }
        box.addEventListener('scroll', () => {
            if (v.frame) return;
            v.frame = requestAnimationFrame(() => {
                v.frame = 0;
                if (!v.target && !v.swap && v.size === geometry(v)) v.sample = capture(v);
            });
        }, options);

        // ResizeObserver runs after layout but before paint. Recompute the delta, not an absolute
        // scrollTop: the browser may already have compensated for some of the change.
        v.resize = new ResizeObserver(() => {
            if (visit !== v || currentArticle() !== article) return;
            const size = geometry(v);
            if (size !== v.size) {
                v.size = size;
                correct(v, v.target || v.sample);
            } else if (v.target) {
                align(v, v.target);
            }
        });
        v.resize.observe(box);
        v.resize.observe(article);

        v.mutations = new MutationObserver(() => {
            if (visit !== v || currentArticle() !== article) return;
            if (v.swap) {
                const swap = v.swap;
                v.swap = null;
                restoreSelection(article, swap.selection);
                correct(v, swap.point);
            } else if (v.target && !v.layoutFrame) {
                v.layoutFrame = requestAnimationFrame(() => {
                    v.layoutFrame = 0;
                    if (v.target && currentArticle() === article) align(v, v.target);
                });
            }
        });
        v.mutations.observe(box, { childList: true, subtree: true });
    }

    appUi.articleChanging = function () {
        if (visit && visit.article === currentArticle()) {
            visit.swap = { point: capture(visit), selection: captureSelection(visit.article) };
        }
    };

    appUi.articleLeaving = function () {
        if (cancelWatch) cancelWatch();
        lastArticle = null;
        if (!visit) return;
        const v = visit;
        if (v.key) {
            const point = v.article.isConnected && v.article.dataset.documentRoute === v.route ? capture(v) : v.sample;
            visits.delete(v.key);
            visits.set(v.key, { route: v.route, point });
            if (visits.size > 32) visits.delete(visits.keys().next().value);
        }
        cancelCorrection();
        v.listeners.abort();
        cancelAnimationFrame(v.frame);
        cancelAnimationFrame(v.layoutFrame);
        v.mutations.disconnect();
        v.resize.disconnect();
        visit = null;
    };

    appUi.articleWithdrawn = function () {
        const route = visit?.route;
        appUi.articleLeaving();
        for (const [key, record] of visits) if (record.route === route) visits.delete(key);
    };

    appUi.articleArrived = function () {
        const article = currentArticle();
        const box = article && scrollerOf(article);
        if (!box) return;
        if (visit) appUi.articleLeaving();
        const key = entryKey();
        const route = article.dataset.documentRoute;
        const saved = key && traversal === key && visits.get(key);
        traversal = null;
        visit = { article, box, route, key };
        if (saved && saved.route === route) correct(visit, saved.point);
        else box.scrollTop = 0;
        visit.sample = capture(visit);
        observe(visit);
        followCurrent(true);
    };

    window.addEventListener('popstate', function () {
        traversal = entryKey();
        if (currentArticle()) followCurrent(true);
    }, true);
    window.addEventListener('hashchange', function () { followCurrent(false); });

    // On window, not document: capture travels window -> document -> element, so a window-level
    // capture listener is guaranteed to see the click before the router's document-level one,
    // whichever script happened to load first.
    window.addEventListener('click', function (e) {
        if (e.defaultPrevented || e.button !== 0 || e.metaKey || e.ctrlKey || e.shiftKey || e.altKey) {
            return;
        }

        var anchor = e.target && e.target.closest ? e.target.closest('a[href]') : null;
        if (!anchor || anchor.target === '_blank') { return; }

        var id = fragmentOf(anchor);
        if (!id) {
            // A rooted search result is a real navigation, including its back-stack entry.
            // The renderer handles slow cross-page loads; same-page links may not render again.
            if (anchor.hash && anchor.closest('.search-box')) {
                var destination = anchor.href;
                setTimeout(function () { if (location.href === destination) followCurrent(true); }, 0);
            }
            return;
        }

        // Always take the click, even when the heading cannot be found this instant: the runtime
        // swaps the rendered article in and out, and during that gap the browser's own handling
        // would resolve "#section" against the base href and throw the reader onto the site root.
        // stopPropagation is needed too, because the router listens for document clicks as well.
        e.preventDefault();
        e.stopPropagation();

        try { history.replaceState(history.state, '', location.pathname + location.search + '#' + id); } catch (err) { /* ignore */ }
        var target = find(id);
        if (target) {
            reveal(target, true);
            honour(id, 8000);
        } else {
            honour(id, 8000);
        }
    }, true);

    // A pasted or reloaded "…#section" URL has to land on the section too.
    if (location.hash.length > 1) followCurrent(true);
})();
