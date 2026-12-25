// Timed Playwright replay for the article-preview decision. Run it once against a host started with
// Site__ArticlePreviewEnabled=false (control) and once with the default (preview), from any page whose
// sidebar lists the fixture folder. The default fixture is the local src/docs reference folder: five
// sibling articles, each primed until the client itself has requested it, and a sixth start route.
// For a different fixture, supply options.headings keyed by article slug, including the start route.
// Selections follow fixed schedules that never wait for responses. Returns article GETs per sequence,
// selection-to-heading latency, and any outcome that reached the screen after a newer selection.
async (page, options = {}) => {
    const folder = options.folder ?? '/06.00-reference/';
    const headings = options.headings ?? {
        '01-configuration-settings': 'Configuration settings',
        '02-http-endpoints': 'HTTP and hub endpoints',
        '03-navigation-hub-contract': 'Navigation hub contract',
        '04-folder-metadata-schema': 'Folder metadata schema',
        '05-article-front-matter': 'Article front matter',
        '06-navigation-rules': 'Navigation rules',
    };
    const start = folder + (options.start ?? '06-navigation-rules');
    const articles = (options.articles ?? Object.keys(headings)).map(a => folder + a).filter(route => route !== start);
    const expected = route => headings[route.slice(folder.length)];
    for (const route of [...articles, start]) {
        if (!expected(route)?.trim()) throw Error('Missing expected heading: ' + route);
    }
    const runs = options.runs ?? 5;
    const settleMs = options.settleMs ?? 3000;
    const schedules = options.schedules ?? {
        rapid: [200, 200, 200, 200], mixed: [200, 650, 1300, 350], deliberate: [2200, 2200, 2200, 2200],
    };

    const cdp = await page.context().newCDPSession(page);
    await cdp.send('Network.enable');
    const requests = new Map(), validators = new Set(), wire = new Map();
    cdp.on('Network.requestWillBeSent', e => {
        const path = new URL(e.request.url).pathname;
        if (path.startsWith('/_page/')) requests.set(e.requestId, { route: path.slice('/_page'.length), wall: e.wallTime * 1000 });
    });
    cdp.on('Network.requestWillBeSentExtraInfo', e => {
        if (Object.keys(e.headers).some(k => k.toLowerCase() === 'if-none-match')) validators.add(e.requestId);
    });
    cdp.on('Network.responseReceivedExtraInfo', e => wire.set(e.requestId, e.statusCode));

    const sleep = ms => new Promise(r => setTimeout(r, ms));
    const pct = (values, p) => {
        if (values.length === 0) return null;
        const sorted = [...values].sort((a, b) => a - b);
        return Math.round(sorted[Math.ceil(sorted.length * p) - 1]);
    };
    const summary = values => ({ count: values.length, median: pct(values, 0.5), p95: pct(values, 0.95) });

    try {
        const site = await page.evaluate(() => fetch('/_site').then(r => r.json()));
        const mode = site.articlePreviewDisabled ? 'control' : 'preview';

        const select = (routes, gaps, measure = false) => page.evaluate(async ({ routes, gaps, measure, settleMs }) => {
            const walls = [], log = [];
            let selection = -1, lastHeading, lastKey;
            const snapshot = () => {
                const article = document.querySelector('article[data-document-route]');
                const route = article?.getAttribute('data-document-route') ?? null;
                const h1 = article?.querySelector('h1');
                const heading = h1?.checkVisibility({ visibilityProperty: true, opacityProperty: true })
                    ? h1.innerText.trim() : null;
                const status = document.querySelector('.article-check')?.textContent.trim() ?? '';
                const key = JSON.stringify([route, heading, status]);
                const entry = { wall: Date.now(), selection, route, heading, status };
                // An old article remaining in place is not a new outcome. A replacement or a
                // change to its heading or check status is, even before the next article renders.
                if (selection >= 0 && (key !== lastKey || h1 !== lastHeading)) log.push(entry);
                lastKey = key;
                lastHeading = h1;
                return entry;
            };
            const observer = new MutationObserver(snapshot);
            if (measure) {
                snapshot();
                observer.observe(document.body, { subtree: true, childList: true, characterData: true, attributes: true });
            }
            try {
                for (let i = 0; i < routes.length; i++) {
                    const link = [...document.links].find(a => a.pathname === routes[i] && !a.hash);
                    if (!link) throw Error('Missing navigation link: ' + routes[i]);
                    // Stamp the selection before dispatch, even if two events share a millisecond.
                    selection = i;
                    walls.push(Date.now());
                    link.click();
                    if (i < routes.length - 1) await new Promise(r => setTimeout(r, gaps[i]));
                }
                if (measure) {
                    await new Promise(r => setTimeout(r, settleMs));
                    return { walls, log, final: snapshot(), path: location.pathname };
                }
            } finally {
                observer.disconnect();
            }
        }, { routes, gaps, measure, settleMs });
        const settled = route => page.waitForFunction(({ route, heading }) => {
            const article = document.querySelector('article[data-document-route]');
            const h1 = article?.querySelector('h1');
            return location.pathname === route && article?.getAttribute('data-document-route') === route.slice(1) &&
                h1?.checkVisibility({ visibilityProperty: true, opacityProperty: true }) && h1.innerText.trim() === heading &&
                (document.querySelector('.article-check')?.textContent.trim() ?? '') === '';
        }, { route, heading: expected(route) }, { timeout: 15000 });

        // Prime the five articles, then begin each sequence from the sixth route. A selection made before
        // the client is interactive is served by the host without a /_page request and saves nothing, so
        // an article counts as primed only once the client itself requested it.
        const primed = [];
        for (const route of articles) {
            for (let attempt = 1; ; attempt++) {
                const from = Date.now();
                await select([route], []); await settled(route); await sleep(1200);
                const loaded = [...requests.values()].some(r => r.route === route && r.wall >= from - 5);
                if (loaded || attempt === 3) { primed.push({ route, attempt, loaded }); break; }
                await select([start], []); await settled(start);
            }
        }
        if (primed.some(p => !p.loaded)) throw Error('Priming failed: ' + JSON.stringify(primed));

        const results = {};
        const allLatencies = [];
        let violations = 0, incorrect = 0;
        for (const [name, gaps] of Object.entries(schedules)) {
            const sequences = [];
            for (let run = 0; run < runs; run++) {
                await select([start], []); await settled(start); await sleep(settleMs);

                const { walls, log, final, path } = await select(articles, gaps, true);
                const gets = [...requests.entries()].filter(([, r]) => r.wall >= walls[0] && r.wall <= final.wall)
                    .map(([id, r]) => ({ article: articles.indexOf(r.route), afterMs: Math.round(r.wall - walls[0]),
                        conditional: validators.has(id), wire: wire.get(id) ?? null }));

                const first = new Map(), errors = [];
                let superseded = 0;
                for (const entry of log) {
                    if (entry.heading === null) continue;
                    const i = entry.selection, route = articles[i];
                    if (entry.route !== route.slice(1)) {
                        superseded++;
                        errors.push({ ...entry, expectedRoute: route });
                    } else if (entry.heading !== expected(route)) {
                        errors.push({ ...entry, expectedHeading: expected(route) });
                    } else if (!first.has(i)) {
                        first.set(i, entry.wall - walls[i]);
                    }
                }
                const latencies = [...first.values()];
                const notShown = articles.length - first.size;
                const target = articles.at(-1);
                const correct = errors.length === 0 && path === target && final.route === target.slice(1) &&
                    final.heading === expected(target) && final.status === '';
                if (!correct) incorrect++;
                violations += superseded;
                allLatencies.push(...latencies);
                sequences.push({ gapsMs: walls.slice(1).map((w, i) => w - walls[i]), gets, latencies: latencies.map(Math.round),
                    notShown, superseded, correct, errors, final });
            }
            const latencies = sequences.flatMap(s => s.latencies);
            results[name] = {
                getsPerSequence: sequences.map(s => s.gets.length),
                conditionalWire304: sequences.flatMap(s => s.gets).filter(g => g.conditional && g.wire === 304).length,
                latency: summary(latencies),
                notShown: sequences.reduce((n, s) => n + s.notShown, 0),
                superseded: sequences.reduce((n, s) => n + s.superseded, 0),
                correct: sequences.every(s => s.correct),
                sequences,
            };
        }
        return { mode, runs, settleMs, primed, latency: summary(allLatencies), violations, incorrect, schedules: results };
    } finally { await cdp.detach(); }
}
