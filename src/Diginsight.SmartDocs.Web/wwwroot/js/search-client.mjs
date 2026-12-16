// Imported only after an authorized local manifest. No search data is written to browser storage.
let current, active, sequence = 0;

function stop(session) {
    if (!session) return;
    if (current === session) { current = undefined; active = undefined; }
    session.worker.terminate();
    for (const request of session.pending.values()) {
        clearTimeout(request.timer);
        request.reject(new Error('Local search unavailable'));
    }
    session.pending.clear();
}

export function reset(keepReady = false) {
    if (!keepReady || !current?.ready || active?.sent) stop(current);
    active = undefined;
}

export function cancel(id) {
    if (active?.id !== id) return;
    // SQLite is synchronous on its dedicated thread. Termination also interrupts a running query.
    if (active.sent) stop(current);
    active = undefined;
}

function send(session, type, fields, timeout) {
    const id = ++sequence;
    return new Promise((resolve, reject) => {
        session.pending.set(id, { resolve, reject, timer: setTimeout(() => stop(session), timeout) });
        try { session.worker.postMessage({ ...fields, type, id }); }
        catch { stop(session); }
    });
}

function open(key, manifest, sql) {
    const worker = new Worker(new URL('./search-worker.mjs', import.meta.url), { type: 'module', name: 'smartdocs-search' });
    const session = current = { worker, key, pending: new Map(), ready: false };
    worker.onerror = e => { e.preventDefault(); stop(session); };
    worker.onmessageerror = () => stop(session);
    worker.onmessage = ({ data }) => {
        const pending = session.pending.get(data?.id);
        if (!pending || !data.ok) { stop(session); return; }
        session.pending.delete(data.id);
        clearTimeout(pending.timer);
        pending.resolve(data.value);
    };
    session.opening = send(session, 'open', { manifest, sql }, 15000).then(() => { session.ready = true; });
    return session;
}

export async function query(id, m, sql, match, exact, after = null) {
    const link = navigator.connection;
    if (!globalThis.Worker || !globalThis.crypto?.subtle || !navigator.onLine ||
        link?.saveData || ['slow-2g', '2g', '3g'].includes(link?.effectiveType) ||
        (navigator.deviceMemory && navigator.deviceMemory < 2))
        throw new Error('Local search unavailable');
    if (active) cancel(active.id);
    const key = JSON.stringify([m.spaceId, m.revision, m.sha256, m.indexUrl, m.schema, m.encodedBytes, m.decodedBytes]);
    if (current?.key !== key) reset();
    const session = current ?? open(key, m, sql);
    const ticket = active = { id, sent: false };
    try {
        await session.opening;
        if (ticket !== active || current !== session || !navigator.onLine) throw new Error('Local search cancelled');
        ticket.sent = true;
        return await send(session, 'query', { match, exact, after }, 3000);
    } finally {
        if (active === ticket) active = undefined;
    }
}

addEventListener('offline', () => reset());
addEventListener('pagehide', () => reset());
