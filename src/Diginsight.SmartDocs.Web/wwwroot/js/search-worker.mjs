// The host subtracts the deployed engine's encoded size before offering local mode.
const maxEncodedIndex = 1024 * 1024, maxDecodedIndex = 8 * 1024 * 1024;

function indexLocation(m) {
    if (m.mode !== 'local' || m.schema !== 1 || !/^[a-f0-9]{64}$/i.test(m.sha256) ||
        !Number.isSafeInteger(m.encodedBytes) || m.encodedBytes <= 0 || m.encodedBytes > maxEncodedIndex ||
        !Number.isSafeInteger(m.decodedBytes) || m.decodedBytes <= 0 || m.decodedBytes > maxDecodedIndex ||
        !m.indexUrl?.startsWith('/_search/index/')) throw new Error('Invalid local manifest');
    const url = new URL(m.indexUrl, location.origin);
    const parts = url.pathname.split('/').map(s => decodeURIComponent(s));
    if (url.origin !== location.origin || url.search || url.hash || parts.length !== 6 ||
        parts[1] !== '_search' || parts[2] !== 'index' || parts[3] !== m.spaceId || parts[4] !== m.revision ||
        parts[5].toLowerCase() !== m.sha256.toLowerCase()) throw new Error('Invalid local URL');
    return url;
}

async function openIndex(m, sql) {
    const url = indexLocation(m);
    globalThis.sqlite3ApiConfig = { disable: { vfs: {
        kvvfs: true, opfs: true, 'opfs-vfs': true, 'opfs-sahpool': true, 'opfs-wl': true
    } } };
    const { default: init } = await import('./vendor/sqlite-3.54.1/sqlite3.mjs');
    const sqlite = await init({ wasmMemory: new WebAssembly.Memory({ initial: 128, maximum: 256 }) });
    if (!sqlite.capi.sqlite3_compileoption_used('ENABLE_FTS5')) throw new Error('Incompatible engine');

    const response = await fetch(url, { mode: 'same-origin', credentials: 'same-origin', redirect: 'error',
        cache: 'no-store', referrerPolicy: 'no-referrer' });
    const length = response.headers.get('Content-Length');
    if (response.status !== 200 || !response.body || response.headers.get('Content-Encoding') !== 'gzip' ||
        (length !== null && Number(length) !== m.encodedBytes)) throw new Error('Index unavailable');

    // fetch has already decoded HTTP gzip. Stream straight into the bounded WASM heap, not a
    // .NET byte[] or an additional whole-file JS buffer. Check the digest before SQLite sees it.
    const { capi, wasm } = sqlite;
    const db = new sqlite.oo1.DB(':memory:');
    let ptr = wasm.alloc(m.decodedBytes);
    try {
        const bytes = wasm.heap8u().subarray(ptr, ptr + m.decodedBytes);
        const reader = response.body.getReader();
        let offset = 0;
        try {
            for (;;) {
                const { value, done } = await reader.read();
                if (done) break;
                if (value.byteLength > bytes.length - offset) throw new Error('Oversized index');
                bytes.set(value, offset);
                offset += value.byteLength;
            }
        } finally {
            await reader.cancel();
        }
        if (offset !== bytes.length) throw new Error('Incomplete index');
        const hash = new Uint8Array(await crypto.subtle.digest('SHA-256', bytes));
        if (Array.from(hash, b => b.toString(16).padStart(2, '0')).join('') !== m.sha256.toLowerCase())
            throw new Error('Unverified index');
        const size = BigInt(m.decodedBytes);
        const rc = capi.sqlite3_deserialize(db.pointer, 'main', ptr, size, size,
            capi.SQLITE_DESERIALIZE_FREEONCLOSE | capi.SQLITE_DESERIALIZE_READONLY);
        ptr = 0; // FREEONCLOSE transfers ownership even on deserialize failure.
        db.checkRc(rc);
        db.exec('PRAGMA query_only=ON; PRAGMA trusted_schema=OFF; PRAGMA temp_store=MEMORY; PRAGMA cache_size=-512');
        if (db.selectValue('PRAGMA application_id') !== 0x53445331 || db.selectValue('PRAGMA user_version') !== m.schema)
            throw new Error('Incompatible index');
        const stmt = db.prepare(sql);
        if (!capi.sqlite3_stmt_readonly(stmt.pointer)) throw new Error('Read-only query required');
        return (match, exact, after) => {
            const rows = [];
            try {
                stmt.bind({ $match: match, $exact: exact, $limit: 21,
                    $afterTier: after?.tier ?? -1, $afterRank: after?.rank ?? 0,
                    $afterInclusive: after && m.spaceId > after.spaceId ? 1 : 0 });
                while (stmt.step()) {
                    if (rows.length >= 42) throw new Error('Unbounded result');
                    rows.push(stmt.get({}));
                }
                return rows;
            } finally { stmt.reset(true); }
        };
    } catch (e) {
        if (ptr) wasm.dealloc(ptr);
        db.close();
        throw e;
    }
}

let run;
self.onmessage = async ({ data }) => {
    try {
        let value;
        if (data.type === 'open' && !run) run = await openIndex(data.manifest, data.sql);
        else if (data.type === 'query' && run) value = run(data.match, data.exact, data.after);
        else throw new Error('Unexpected message');
        self.postMessage({ id: data.id, ok: true, value });
    } catch {
        // Do not echo errors containing SQL, terms, storage coordinates or document text.
        self.postMessage({ id: data.id, ok: false });
    }
};
