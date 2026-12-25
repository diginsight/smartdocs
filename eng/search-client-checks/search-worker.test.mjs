// node --test eng\search-client-checks\search-worker.test.mjs
// Requires Node 22+, Python 3, and a restored Web project (no build or network).
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { once } from 'node:events';
import { readFile } from 'node:fs/promises';
import { fileURLToPath } from 'node:url';
import { Worker, isMainThread, parentPort, workerData } from 'node:worker_threads';
import { gzipSync, gunzipSync } from 'node:zlib';

const scripts = new URL('../../src/Diginsight.SmartDocs.Web/wwwroot/js/', import.meta.url);
const wasm = new URL('vendor/sqlite-3.54.1/sqlite3.wasm', scripts);
const origin = 'https://smartdocs.invalid';

if (!isMainThread) {
    // Substitute only the browser transport. Run the unmodified production worker/module/WASM
    // on a real worker thread with no network, credentials, localStorage or OPFS implementation.
    const fetches = [];
    globalThis.WorkerGlobalScope = class {};
    globalThis.location = new URL('/js/search-worker.mjs', origin);
    globalThis.self = globalThis;
    globalThis.postMessage = result => parentPort.postMessage({ ...result, fetches });
    globalThis.fetch = async (url, options) => {
        fetches.push(String(url));
        if (String(url) === wasm.href) {
            return new Response(await readFile(wasm), { headers: { 'Content-Type': 'application/wasm' } });
        }
        assert.equal(new URL(url).origin, origin);
        assert.equal(options.redirect, 'error');
        assert.equal(options.mode, 'same-origin');
        assert.equal(options.credentials, 'same-origin');
        assert.equal(options.cache, 'no-store');
        return new Response(gunzipSync(workerData.gzip), {
            headers: { 'Content-Encoding': 'gzip', 'Content-Length': String(workerData.gzip.length) }
        });
    };
    Object.defineProperty(globalThis, 'process', { value: undefined });
    await import(new URL('search-worker.mjs', scripts));
    parentPort.on('message', data => self.onmessage({ data }));
} else {
    const { test } = await import('node:test');
    const queries = [
        ['"navigation"*', 'navigation'], ['"http endpoints"', 'http endpoints'],
        ['"flattened article index"', 'flattened article index'], ['"telemet"*', 'telemet'],
        ['"cafe"', 'cafe'], ['("c#"* OR "csharp"*)', 'csharp'], ['("\ue000net"* OR "dotnet"*)', 'dotnet'],
        ['"telemetry_counter"', 'telemetry_counter'], ['"pagingfixture"', 'pagingfixture'], ['"missingbodyword"', 'missingbodyword']
    ];
    const native = spawnSync(process.env.PYTHON || (process.platform === 'win32' ? 'python' : 'python3'),
        [fileURLToPath(new URL('./native-fixture.py', import.meta.url))], { input: JSON.stringify(queries), encoding: 'utf8' });
    assert.equal(native.status, 0, native.stderr || 'Expected Python and the restored native host package.');
    const fixture = JSON.parse(native.stdout);
    const bytes = Buffer.from(fixture.database, 'base64'), gzip = gzipSync(bytes);
    const digest = createHash('sha256').update(bytes).digest('hex');
    const manifest = { mode: 'local', spaceId: 'fixture', revision: 'r1', schema: 1, sha256: digest,
        indexUrl: '/_search/index/fixture/r1/' + digest, encodedBytes: gzip.length, decodedBytes: bytes.length };

    async function exercise(run) {
        const worker = new Worker(new URL(import.meta.url), { workerData: { gzip } });
        let id = 0;
        async function send(type, fields) {
            const response = once(worker, 'message', { signal: AbortSignal.timeout(10000) });
            worker.postMessage({ id: ++id, type, ...fields });
            return (await response)[0];
        }
        try { await run(send); } finally { await worker.terminate(); }
    }

    test(`SQLitePCLRaw ${fixture.native} and pinned WASM 3.54.1 return the same ranked passages`, async () => {
        assert.ok(fixture.expected.slice(0, -1).every(rows => rows.length));
        assert.deepEqual(fixture.expected[0].map(h => [h.tier, h.anchor]), [[0, null], [1, 'nav:α']]);
        await exercise(async send => {
            const opened = await send('open', { manifest, sql: fixture.sql });
            assert.equal(opened.ok, true);
            assert.deepEqual(opened.fetches, [wasm.href, origin + manifest.indexUrl]);
            for (const [i, [match, exact]] of queries.entries()) {
                const answer = await send('query', { match, exact });
                assert.equal(answer.ok, true);
                assert.equal(answer.value.length, fixture.expected[i].length);
                assert.deepEqual(answer.fetches, opened.fetches, 'Warm queries perform no I/O');
                for (const [j, { score, ...hit }] of answer.value.entries()) {
                    const { score: nativeScore, ...nativeHit } = fixture.expected[i][j];
                    assert.deepEqual(hit, nativeHit);
                    assert.ok(Math.abs(nativeScore - score) < 1e-10);
                }
            }
        });
    });

    test('The worker can reach matches after the first twenty without downloading another index', async () => {
        await exercise(async send => {
            const opened = await send('open', { manifest, sql: fixture.sql });
            assert.equal(opened.ok, true);
            const first = await send('query', { match: '"pagingfixture"', exact: 'pagingfixture' });
            assert.equal(first.ok, true);
            assert.equal(first.value.length, 42, 'Twenty-one two-passage articles include lookahead');
            const boundary = first.value[38];
            const next = await send('query', { match: '"pagingfixture"', exact: 'pagingfixture',
                after: { tier: boundary.tier, rank: boundary.rank, spaceId: 'fixture', version: 'r1' } });
            assert.equal(next.ok, true);
            assert.equal(next.value.length, 12);
            assert.deepEqual([...new Set([...first.value.slice(0, 40), ...next.value].map(h => h.route))],
                Array.from({ length: 26 }, (_, i) => `page-${String(i + 1).padStart(2, '0')}`));
            assert.deepEqual(next.fetches, opened.fetches);
        });
    });

    test('Wrong scope, origin, schema and over-budget descriptors fetch no bytes', async () => {
        await exercise(async send => {
            for (const patch of [{ spaceId: 'different' }, { indexUrl: 'https://foreign.invalid/index' },
                { schema: 2 }, { encodedBytes: 1048577 }, { decodedBytes: 8388609 }]) {
                const result = await send('open', { manifest: { ...manifest, ...patch }, sql: fixture.sql });
                assert.equal(result.ok, false);
                assert.deepEqual(result.fetches, []);
            }
        });
    });

    test('Digest, encoded/decoded lengths and a read-only statement are enforced before results', async () => {
        const wrong = '0'.repeat(64);
        for (const [patch, sql] of [[{ sha256: wrong, indexUrl: manifest.indexUrl.replace(digest, wrong) }, fixture.sql],
            [{ encodedBytes: gzip.length + 1 }, fixture.sql], [{ decodedBytes: bytes.length - 1 }, fixture.sql],
            [{ decodedBytes: bytes.length + 1 }, fixture.sql], [{}, 'DELETE FROM articles']]) {
            await exercise(async send => {
                assert.equal((await send('open', { manifest: { ...manifest, ...patch }, sql })).ok, false);
                assert.equal((await send('query', { match: '"test"', exact: 'test' })).ok, false);
            });
        }
    });

    test('The tab coalesces cold opens, forgets superseded queries and retires worker generations', async () => {
        const workers = [];
        class BrowserWorker {
            calls = [];
            constructor() { workers.push(this); }
            postMessage(data) {
                this.calls.push(data);
                if (data.type === 'query') queueMicrotask(() => this.reply(data.id, [{ ordinal: 1 }]));
            }
            reply(id, value) { this.onmessage({ data: { id, ok: true, value } }); }
            terminate() { this.terminated = true; }
        }
        Object.defineProperty(globalThis, 'navigator', { value: { onLine: true }, configurable: true });
        globalThis.Worker = BrowserWorker;
        const env = new EventTarget();
        globalThis.addEventListener = env.addEventListener.bind(env);
        const client = await import(new URL('search-client.mjs', scripts));
        const first = client.query(1, manifest, fixture.sql, 'old', '');
        const cancelled = assert.rejects(first);
        client.cancel(1);
        const second = client.query(2, manifest, fixture.sql, 'new', '');
        assert.equal(workers.length, 1);
        workers[0].reply(workers[0].calls[0].id);
        await cancelled;
        assert.deepEqual(await second, [{ ordinal: 1 }]);
        client.reset(true); // Close/reopen after the caller revalidates the same manifest.
        await client.query(3, manifest, fixture.sql, 'again', '');
        assert.deepEqual(workers[0].calls.map(x => x.type === 'open' ? 'open' : x.match), ['open', 'new', 'again']);
        const next = client.query(4, { ...manifest, revision: 'r2' }, fixture.sql, 'generation', '');
        assert.equal(workers.length, 2);
        assert.equal(workers[0].terminated, true);
        env.dispatchEvent(new Event('offline'));
        await assert.rejects(next);
        assert.equal(workers[1].terminated, true);
        navigator.onLine = false;
        await assert.rejects(client.query(5, manifest, fixture.sql, 'offline', ''));
        assert.equal(workers.length, 2);
    });
}
