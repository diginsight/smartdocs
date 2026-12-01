// Playwright replay for the visible synthetic scale fixture, starting at item 1, article 2 or 3.
async page => {
    const cdp = await page.context().newCDPSession(page);
    await cdp.send('Network.enable');
    const ids = new Set();
    const responses = new Map();
    const validators = new Set();
    cdp.on('Network.requestWillBeSent', e => {
        if (new URL(e.request.url).pathname.startsWith('/_page/')) ids.add(e.requestId);
    });
    cdp.on('Network.requestWillBeSentExtraInfo', e => {
        if (Object.keys(e.headers).some(k => k.toLowerCase() === 'if-none-match')) validators.add(e.requestId);
    });
    cdp.on('Network.responseReceivedExtraInfo', e => responses.set(e.requestId, e.statusCode));
    try {
        const {times, overlap} = await page.evaluate(async () => {
            const samples = [];
            let hub, hubStart, hubEnd, socket;
            async function connect() {
                hubStart = performance.now();
                socket = new WebSocket(`${location.protocol === 'https:' ? 'wss:' : 'ws:'}//${location.host}/_nav/hub`);
                try {
                    await new Promise((ok, fail) => {
                        const deadline = setTimeout(()=>fail(Error('Hub initialization deadline')),15000);
                        socket.onopen = () => socket.send('{"protocol":"json","version":1}\x1e');
                        socket.onerror = () => {clearTimeout(deadline);fail(Error('Hub connection failed'));};
                        socket.onmessage = ({data}) => {
                            if (data.split('\x1e').filter(Boolean).map(s=>JSON.parse(s)).some(m=>m.target==='CountsReady')) {
                                clearTimeout(deadline); hubEnd=performance.now(); ok();
                            }
                        };
                    });
                } finally { socket.close(); }
            }
            performance.setResourceTimingBufferSize(4000);
            for (let i=0; i<102; i++) {
                if (i===4 && window.name==='perf02-hub') hub=connect();
                const h = document.querySelector('.markdown-body h1').textContent.trim();
                const title = h === 'Item 1, article 2' ? 'Item 1, article 3' : 'Item 1, article 2';
                const link = [...document.links].find(a => a.textContent.trim() === title);
                if (!link) throw Error(`Missing navigation link: ${title}`);
                const path = link.pathname, start = performance.now();
                await new Promise((ok, fail) => {
                    const obs = new MutationObserver(() => {
                        if (location.pathname === path && document.querySelector('.markdown-body h1')?.textContent.trim() === title) {
                            clearTimeout(timer); obs.disconnect(); ok();
                        }
                    });
                    const timer = setTimeout(() => { obs.disconnect(); fail(Error(`Heading deadline: ${path}`)); },10000);
                    obs.observe(document.body,{subtree:true, characterData:true,childList:true});
                    link.click();
                });
                const end = performance.now(), url = location.origin+'/_page'+path;
                let r = performance.getEntriesByName(url).at(-1);
                for (let n=0; n<50 && (!r || r.startTime<start-1); n++) {
                    await new Promise(resolve=>setTimeout(resolve,10));
                    r = performance.getEntriesByName(url).at(-1);
                }
                if (!r || r.startTime < start-1) throw Error(`No new article GET: ${path}`);
                if (i>=2) samples.push([end-start,r.responseStart-r.requestStart,start,end]);
            }
            await hub;
            return {times:samples, overlap:hub ? {
                initMs:+(hubEnd-hubStart).toFixed(1), selections:samples.filter(s=>s[2]<hubEnd && s[3]>hubStart).length
            } : null};
        });
        const measured = [...ids].slice(2);
        const q = (i,n) => +times.map(t=>t[i]).sort((a,b)=>a-b)[Math.ceil(times.length*n)-1].toFixed(2);
        if (measured.length!==100 || measured.some(id=>!validators.has(id) || responses.get(id)!==304)) throw Error('Expected 100 conditional wire 304s');
        return {visits:times.length,conditional:measured.length, wire304:measured.length,overlap,
            selectionP50:q(0,.5),selectionP95:q(0,.95),ttfbP50:q(1,.5),ttfbP95:q(1,.95)};
    } finally { await cdp.detach(); }
}
