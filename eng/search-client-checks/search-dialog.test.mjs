import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import vm from 'node:vm';

const script = await readFile(new URL('../../src/Diginsight.SmartDocs.Web/wwwroot/js/app-ui.js', import.meta.url), 'utf8');

function browser(path) {
    const window = new EventTarget(), document = new EventTarget(), timers = [];
    let rendered, dialog;
    const trigger = { focus() { document.activeElement = trigger; } };
    document.querySelector = s => s.startsWith('article') ? rendered : s.startsWith('dialog') ? dialog
        : s.startsWith('.topbar-search') ? trigger : null;
    const context = { window, document, history: {}, location: new URL(path, 'https://smartdocs.invalid'),
        navigator: { onLine: true }, CSS: { escape: s => s }, AbortController,
        setTimeout(f) { timers.push(f); } };
    // app-ui.js is a regular browser script with window properties visible as globals.
    Object.defineProperty(context, 'appUi', { get: () => window.appUi });
    vm.runInNewContext(script, context);
    return {
        context, window, document, trigger, timers, app: context.appUi,
        setArticle(value) { rendered = value; }, setDialog(value) { dialog = value; }
    };
}

test('keyboard and native dialog close work before an index or any search is requested', () => {
    const { app, document, trigger, setDialog } = browser('/guide');
    const dialog = new EventTarget(), receiver = [];
    function item() {
        return { clicks: 0, focus() { document.activeElement = this; }, click() { this.clicks++; }, matches: () => true };
    }
    const input = item(), links = [item(), item()];
    Object.assign(dialog, { open: false, showModal() { this.open = true; }, close() { this.open = false; },
        querySelector: () => input, querySelectorAll: () => links });
    setDialog(dialog);
    app.openSearchDialog(dialog, { invokeMethodAsync(...args) { receiver.push(args); return Promise.resolve(); } });
    assert.equal(dialog.open, true);
    assert.equal(document.activeElement, input);
    function key(name) {
        const event = new Event('keydown', { cancelable: true });
        // A DOM key bubbles from its focused element to the dialog.
        Object.defineProperties(event, { key: { value: name }, target: { get: () => document.activeElement } });
        dialog.dispatchEvent(event);
        return event.defaultPrevented;
    }
    assert.equal(key('Enter'), true);
    assert.equal(links[0].clicks, 1);
    for (const [name, expected] of [['ArrowDown', links[0]], ['ArrowDown', links[1]],
        ['ArrowUp', links[0]], ['ArrowUp', input]]) {
        assert.equal(key(name), true);
        assert.equal(document.activeElement, expected);
    }
    assert.equal(key('Escape'), true);
    dialog.dispatchEvent(new Event('cancel', { cancelable: true }));
    assert.deepEqual(receiver.map(x => x[0]), ['SearchEnvironmentChanged', 'Dismiss', 'Dismiss']);
    app.closeSearchDialog();
    assert.equal(dialog.open, false);
    assert.equal(document.activeElement, trigger);
    app.forgetSearchDialog();
});

test('deep links and history wait for the requested article and preserve the authored fragment', () => {
    const tab = browser('/first#nav%3A%CE%B1');
    const visits = [];
    function article(route) {
        const target = { scrollIntoView() { visits.push(route); }, getAttribute: () => null,
            setAttribute() {}, removeAttribute() {}, focus() {} };
        return { dataset: { documentRoute: route }, querySelector: s => s === '#nav:α' ? target : null };
    }
    tab.setArticle(article('old'));
    tab.app.articleFragmentRendered();
    assert.deepEqual(visits, []);
    tab.setArticle(article('first'));
    tab.app.articleFragmentRendered();
    tab.app.articleFragmentRendered();
    assert.deepEqual(visits, ['first']);
    tab.context.location.pathname = '/second';
    tab.window.dispatchEvent(new Event('popstate'));
    tab.timers.splice(0).forEach(f => f());
    assert.deepEqual(visits, ['first'], 'A same-named heading in the old document is not the destination');
    tab.setArticle(article('second'));
    tab.app.articleFragmentRendered();
    assert.deepEqual(visits, ['first', 'second']);
    assert.equal(tab.context.location.hash, '#nav%3A%CE%B1');
    tab.context.location.pathname = '/first';
    tab.window.dispatchEvent(new Event('popstate'));
    tab.setArticle(article('first'));
    tab.app.articleFragmentRendered();
    assert.deepEqual(visits, ['first', 'second', 'first']);
});
