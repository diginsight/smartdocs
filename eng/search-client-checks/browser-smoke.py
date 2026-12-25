"""Run against a locally built Debug host: python eng/search-client-checks/browser-smoke.py.

Requires Python Playwright and its Chromium browser. No deployment, account or external site is used.
Pass --measure for cold/warm desktop measurements on a three-space split of the repository's own docs.
"""
import argparse
import gzip
import http.client
import json
import os
import re
import shutil
import socket
import subprocess
import tempfile
import time
import urllib.request
from pathlib import Path
from urllib.parse import urlsplit

from playwright.sync_api import expect, sync_playwright


def check_browser(base, work):
    with sync_playwright() as pw, pw.chromium.launch(channel="chromium") as browser:
        context = browser.new_context()
        trace = []
        context.on("request", lambda r: trace.append((r.method, urlsplit(r.url).path)))
        page = context.new_page()
        page.goto(base + "/manual", wait_until="domcontentloaded")
        button = page.get_by_role("button", name=re.compile("Search$"))
        dialog = page.get_by_role("dialog", name="Search documentation")
        box = dialog.get_by_role("searchbox")
        scope = dialog.get_by_role("combobox")
        status = dialog.get_by_role("status")

        def traffic():
            return [p for _, p in trace if p.startswith("/_search/")]

        def open_search():
            # The first paint is SSR. The button becomes interactive after WASM hydration.
            for _ in range(60):
                button.click()
                if dialog.is_visible():
                    break
                page.wait_for_timeout(150)
            expect(dialog).to_be_visible()
            expect(box).to_be_focused()

        open_search()
        box.fill("l")
        page.wait_for_timeout(320)
        assert not traffic() and not any("/js/search-" in p or "/sqlite3." in p for _, p in trace), trace
        expect(scope).to_have_value("manual")
        box.fill("la")
        box.fill("lavender oscillator")
        link = dialog.get_by_role("link", name="Calibrate the sensor")
        # A genuine cold server may return 503 before the initial generation is ready.
        if not link.is_visible():
            status.filter(has_text=re.compile("matching article|temporarily unavailable")).wait_for(timeout=20000)
        if "unavailable" in status.inner_text():
            retry = dialog.get_by_role("button", name="Retry")
            expect(retry).to_be_enabled(timeout=6500)
            retry.click()
        expect(link).to_have_attribute("href", "/manual/instrument#calibration-port", timeout=20000)
        assert not any(p == "/_search/query" for p in traffic()), "Worker unexpectedly fell back to server."
        assert sum("/_search/index/" in p for p in traffic()) == 1 and len(page.workers) == 1, trace
        before = traffic()
        box.fill("unmatchable")
        expect(status).to_have_text("No matching articles.")
        box.fill("oscillator")
        expect(link).to_be_visible()
        assert before == traffic(), "Warm scoped input made a server request."
        box.fill("paginationprobe")
        expect(status).to_have_text("Showing 20 matching articles.")
        more = dialog.get_by_role("button", name="Show more", exact=True)
        more.click()
        expect(status).to_have_text("Showing 40 matching articles.")
        more.click()
        expect(status).to_have_text("45 matching articles.")
        expect(more).not_to_be_visible()
        routes = dialog.locator(".search-title").evaluate_all("(links) => links.map(a=>a.getAttribute('href'))")
        assert len(routes) == len(set(routes)) == 45, routes
        assert before == traffic(), "Local paging made a server request."
        box.fill("oscillator")
        expect(link).to_be_visible()
        entries = page.evaluate("performance.getEntriesByType('resource').map(e=>[e.name,e.encodedBodySize])")
        entries += page.workers[0].evaluate("performance.getEntriesByType('resource').map(e=>[e.name,e.encodedBodySize])")
        cold = {u: size for u, size in entries if any(k in u for k in ("/js/search-", "/sqlite3.", "/_search/index/"))}
        assert len(cold) >= 4 and 0 < sum(cold.values()) <= 1024 * 1024, cold
        print("Cold local resource bytes:", sum(cold.values()), cold)
        box.press("ArrowDown")
        page.keyboard.press("Enter")
        expect(page).to_have_url(base + "/manual/instrument#calibration-port")
        expect(page.locator("article #calibration-port")).to_be_visible()
        page.reload()
        expect(page.locator("article #calibration-port")).to_be_visible()
        page.go_back()
        expect(page).to_have_url(re.compile(r"/manual/?$"))
        page.go_forward()
        expect(page.locator("article #calibration-port")).to_be_visible()
        open_search()
        box.fill("oscillator")
        expect(link).to_be_visible(timeout=15000)
        link.click()
        expect(dialog).not_to_be_visible()
        expect(page.locator("article #calibration-port")).to_be_visible()
        page.goto(base + "/", wait_until="domcontentloaded")
        open_search()
        expect(scope).to_have_value("")
        before = len(traffic())
        box.fill("os")
        box.fill("oscillator")
        expect(status).to_have_text("2 matching articles.", timeout=15000)
        assert traffic()[before:] == ["/_search/query"], traffic()[before:]
        box.press("Escape")
        expect(dialog).not_to_be_visible()
        expect(button).to_be_focused()
        page.goto(base + "/manual", wait_until="domcontentloaded")
        open_search()
        page.evaluate("Object.defineProperty(navigator,'connection',{configurable:true,value:{effectiveType:'3g'}})")
        before = len(traffic())
        box.fill("lavender")
        expect(status).to_contain_text("Searched on the server.", timeout=15000)
        assert traffic()[before:] == ["/_search/manifest", "/_search/query"], traffic()[before:]
        assert len(page.workers) == 0
        box.fill("paginationprobe")
        expect(status).to_have_text("Showing 20 matching articles. Searched on the server.")
        page.route("**/_search/query", lambda route: route.fulfill(status=409), times=1)
        before = len(traffic())
        more.click()
        expect(more).to_be_enabled()
        expect(status).to_have_text("Showing 20 matching articles. Searched on the server.")
        assert traffic()[before:].count("/_search/query") == 2, "A stale continuation must restart the search once."
        more.click()
        expect(status).to_have_text("Showing 40 matching articles. Searched on the server.")
        more.click()
        expect(status).to_have_text("45 matching articles. Searched on the server.")
        expect(more).not_to_be_visible()
        routes = dialog.locator(".search-title").evaluate_all("(links) => links.map(a=>a.getAttribute('href'))")
        assert len(routes) == len(set(routes)) == 45, routes
        box.press("Escape")
        expect(dialog).not_to_be_visible()
        page.evaluate("delete navigator.connection")
        open_search()
        box.fill("lavender")
        expect(link).to_be_visible(timeout=15000)
        assert len(page.workers) == 1
        # Revoke a formerly public space while this tab still has its database in memory.
        (work / "manual" / "metadata.yml").write_text("schema: smartdocs-metadata/v1\naccess: {requires: [authenticated]}\n")
        page.wait_for_function("""async () => (await fetch('/_search/manifest?space=manual',
            {cache:'no-store'})).status === 404""", timeout=12000, polling=400)
        expect(link).not_to_be_visible(timeout=12000)
        print("PASS: no startup/empty search traffic, real worker, warm local input, section links/history, "
              "one federated request, three-page local/server search, stale-cursor restart, slow-connection server fallback, "
              "focus restoration and public-to-private revocation.")


def check_disabled(base):
    with sync_playwright() as pw, pw.chromium.launch(channel="chromium") as browser:
        page = browser.new_page()
        paths = []
        page.on("request", lambda r: paths.append(urlsplit(r.url).path))
        page.goto(base + "/manual/instrument#calibration-port", wait_until="domcontentloaded")
        expect(page.locator("article #calibration-port")).to_be_visible()
        expect(page.get_by_role("button", name=re.compile("Search$"))).to_be_disabled()
        sidebar = page.get_by_role("searchbox", name="Filter menu")
        hit = page.locator(".nav-search-results a[href='/manual/instrument']")
        for i in range(40):
            sidebar.fill("instru" if i % 2 == 0 else "instrum")
            page.wait_for_timeout(300)
            if hit.is_visible():
                break
        expect(hit).to_be_visible()
        assert not any(p.startswith("/_search/") or "/js/search-" in p or "/sqlite3." in p for p in paths)
        assert page.request.post(base + "/_search/query", data={"scope": "all-visible", "text": "instrument"}).status in (404, 405)
        print("PASS: disabled top bar and unmapped query API; article links and sidebar title filtering still work.")


def report_worker_memory(context, page):
    session = context.new_cdp_session(page)
    url = page.workers[0].url
    target, = [t for t in session.send("Target.getTargets")["targetInfos"] if t["type"] == "worker" and t["url"] == url]
    child = session.send("Target.attachToTarget", {"targetId": target["targetId"], "flatten": False})["sessionId"]
    replies = []
    session.on("Target.receivedMessageFromTarget", lambda e: replies.append(json.loads(e["message"])) if e["sessionId"] == child else None)
    session.send("Target.sendMessageToTarget", {"sessionId": child, "message": '{"id":1,"method":"Runtime.getHeapUsage"}'})
    for _ in range(100):
        if any(r.get("id") == 1 for r in replies):
            break
        page.wait_for_timeout(20)
    reply, = [r for r in replies if r.get("id") == 1]
    usage = reply["result"]
    print("Retained worker isolate, not peak process RSS:", {k: int(v) for k, v in usage.items()}, flush=True)
    session.detach()


def measure(base, spaces, shaped=False):
    # Time completed requests (including auth, ranking, serialization and reading their response).
    host = http.client.HTTPConnection(urlsplit(base).netloc, timeout=15)

    def request(method, path, data=None):
        for _ in range(10):
            start = time.perf_counter()
            host.request(method, path, body=json.dumps(data) if data else None,
                         headers={"Accept-Encoding": "gzip", "Content-Type": "application/json"})
            response = host.getresponse()
            raw = response.read()
            elapsed = (time.perf_counter() - start) * 1000
            if response.status in (429, 503):
                time.sleep(max(1, int(response.getheader("Retry-After", "2"))))
                continue
            assert response.status == 200, (path, response.status)
            if response.getheader("Content-Encoding") == "gzip":
                raw = gzip.decompress(raw)
            return json.loads(raw), elapsed
        raise RuntimeError("Fixture did not become ready within the retry budget.")

    def report(label, times):
        print(f"{label}: n={len(times)}, p95={sorted(times)[18]:.1f} ms", flush=True)

    sizes = {}
    for name in spaces:
        start = time.perf_counter()
        m, _ = request("GET", "/_search/manifest?space=" + name)
        print(f"{name}: mode={m['mode']}, encoded={m.get('encodedBytes')}, decoded={m.get('decodedBytes')}, "
              f"cold readiness including retries={(time.perf_counter()-start)*1000:.0f} ms", flush=True)
        if name == "manual":
            assert m["mode"] == "local", "This checkout exceeds the local budget; do not benchmark an implicit fallback."
            sizes[m["indexUrl"]] = m["encodedBytes"]
            sizes["/_search/manifest"] = len(json.dumps(m))
    phrase = '"flattened article index"'
    for scope in ({"scope": "space", "spaceId": "manual"}, {"scope": "all-visible"}):
        times = []
        for i in range(20):
            result, elapsed = request("POST", "/_search/query", dict(scope, text=phrase if i % 2 == 0 else "navigation"))
            assert result["complete"] and result["articles"]
            times.append(elapsed)
        report("Warm HTTP " + scope["scope"], times)
    host.close()
    time.sleep(5)  # Replenish the deliberately exercised server bucket before timing fresh tabs.

    cold, warm = [], []
    # A fresh context per sample avoids mistaking an HTTP cache or already-compiled worker for
    # a cold tab. Start the clock at manifest dispatch (cold) / worker postMessage (warm).
    with sync_playwright() as pw, pw.chromium.launch(channel="chromium") as browser:
        for _ in range(20):
            context = browser.new_context()
            page = context.new_page()
            page.goto(base + "/manual/06.00-reference/02-http-endpoints", wait_until="domcontentloaded")
            button = page.get_by_role("button", name=re.compile("Search$"))
            box = page.get_by_role("dialog", name="Search documentation").get_by_role("searchbox")
            for _ in range(60):
                button.click()
                if box.is_visible():
                    break
                page.wait_for_timeout(150)
            expect(box).to_be_focused()
            # Chromium's worker target does not implement CDP network emulation. Delay dispatch,
            # not the response: actual content negotiation, decoding and hash verification still run.
            if shaped:
                context.new_cdp_session(page).send("Emulation.setCPUThrottlingRate", {"rate": 4})
                shaped_paths = []

                def throttle(route):
                    url = urlsplit(route.request.url)
                    if url.path not in sizes:
                        assert url.path.startswith("/js/"), url.path
                        connection = http.client.HTTPConnection(urlsplit(base).netloc, timeout=15)
                        try:
                            connection.request("GET", url.path, headers={"Accept-Encoding": route.request.all_headers().get("accept-encoding", "gzip, br")})
                            response = connection.getresponse()
                            assert response.status == 200, (url.path, response.status)
                            sizes[url.path] = len(response.read())
                        finally:
                            connection.close()
                    time.sleep(0.080 + sizes[url.path] / 1250000)
                    shaped_paths.append(url.path)
                    route.continue_()

                context.route(re.compile("^" + re.escape(base) + r"/(?:_search/(?:index/|manifest\?)|js/(?:search-|vendor/sqlite-))"), throttle)
            page.evaluate("""() => {
                const post = Worker.prototype.postMessage;
                Worker.prototype.postMessage = function(message, ...rest) {
                    if (message.type === 'query') window.workerDispatch = performance.now();
                    return post.call(this, message, ...rest);
                };
            }""")
            for text, is_cold in ((phrase, True), ("navigation", False)):
                elapsed = page.evaluate("""([text, cold]) => new Promise((resolve,reject) => {
                    const status = document.querySelector('dialog [role=status]');
                    const input = document.querySelector('dialog input');
                    const timer = setTimeout(() => { observer.disconnect(); reject(Error(status.textContent)); }, 12000);
                    const observer = new MutationObserver(() => {
                        if (!/matching article/.test(status.textContent)) return;
                        clearTimeout(timer);
                        observer.disconnect();
                        const start = cold ? performance.getEntriesByType('resource')
                            .find(e => e.name.includes('/_search/manifest?space=manual'))?.startTime : window.workerDispatch;
                        if (!start || !window.workerDispatch || status.textContent.includes('server'))
                            reject(Error('Expected local worker dispatch'));
                        else resolve(performance.now() - start);
                    });
                    observer.observe(status, {subtree:true, childList:true, characterData:true});
                    input.value = text;
                    input.dispatchEvent(new Event('input', {bubbles:true}));
                })""", [text, is_cold])
                (cold if is_cold else warm).append(elapsed)
            if shaped:
                assert any(p.endswith(".wasm") for p in shaped_paths) and any("/_search/index/" in p for p in shaped_paths), shaped_paths
                durations = page.workers[0].evaluate("""performance.getEntriesByType('resource')
                    .filter(e => e.name.endsWith('.wasm') || e.name.includes('/_search/index/'))
                    .map(e => [e.encodedBodySize,e.duration])""")
                assert len(durations) == 2 and all(ms >= size / 1250 for size, ms in durations), durations
            if len(warm) == 1:
                report_worker_memory(context, page)
            context.close()
    report("Cold local manifest dispatch to rendered matches", cold)
    report("Warm local worker dispatch to rendered matches", warm)


def main():
    repo = Path(__file__).resolve().parents[2]
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("dll", nargs="?", type=Path, default=repo / "src/Diginsight.SmartDocs.Web/bin/Debug/net10.0/Diginsight.SmartDocs.Web.dll")
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--measure", action="store_true")
    mode.add_argument("--disabled", action="store_true", help="Verify the default, search-disabled deployment.")
    parser.add_argument("--shaped", action="store_true", help="With --measure, emulate 10 Mbit/s, 80 ms RTT and 4x page CPU slowdown.")
    args = parser.parse_args()
    if args.shaped and not args.measure:
        parser.error("--shaped requires --measure")
    dll = args.dll.resolve()
    if not dll.is_file():
        raise RuntimeError("Build the web project in Debug first.")
    with tempfile.TemporaryDirectory(prefix="smartdocs-browser-check-") as temp:
        work = Path(temp)
        subprocess.run(["git", "init", "--quiet", str(work)], check=True)
        inputs = {
            "manual/index.md": "# Field manual\n\nIntroduction.",
            "manual/instrument.md": "# Instrument specifications\n\n## Calibrate the sensor {#calibration-port}\n\nAttach the lavender oscillator.",
            "guide/index.md": "# Operator guide\n\n## Troubleshooting\n\nCheck the oscillator.",
        }
        inputs.update({f"manual/page-{i:02d}.md": f"# Paging example {i}\n\npaginationprobe." for i in range(45)})
        for name, text in inputs.items():
            file = work / name
            file.parent.mkdir(exist_ok=True)
            file.write_text(text, encoding="utf-8")
        spaces = ["manual", "guide"]
        if args.measure:
            spaces.append("architecture")
            docs = repo / "src/docs"
            for file in docs.rglob("*"):
                if not file.is_file() or (file.suffix.lower() != ".md" and file.name != "metadata.yml"):
                    continue
                relative = file.relative_to(docs)
                dest = {"02.00-getting-started": "guide", "03.00-architecture": "architecture"}.get(relative.parts[0], "manual")
                target = work / dest / relative
                target.parent.mkdir(exist_ok=True, parents=True)
                shutil.copyfile(file, target)
        site = {"Title": "Search acceptance", "Search": {"Enabled": True, "ClientEnabled": True},
                "NavigationWarmupEnabled": False, "Spaces": [{"Id": s, "RouteBase": "/" + s, "Source": "FileSystem",
                "FileSystem": {"RootPath": str(work / s), "WatchForChanges": True}} for s in spaces]}
        if args.disabled:
            del site["Search"]
        (work / "appsettings.json").write_text(json.dumps({"Site": site, "ReloadStaticAssetsAtRuntime": False, "Observability": {
            "Log4NetEnabled": False, "ConsoleEnabled": False, "DebugEnabled": False}}))
        with socket.socket() as sock:
            sock.bind(("127.0.0.1", 0))
            port = sock.getsockname()[1]
        base = f"http://127.0.0.1:{port}"
        env = dict(os.environ, ASPNETCORE_ENVIRONMENT="Development", DOTNET_ENVIRONMENT="Development")
        cache = work / "tmp"
        cache.mkdir()
        env.update(TEMP=str(cache), TMP=str(cache), TMPDIR=str(cache))
        for key in ("AppsettingsEnvironmentName", "ExternalConfigurationFolder"):
            env.pop(key, None)
        with (work / "host.log").open("w+") as log:
            command = ["dotnet", str(dll), "--urls", base, "--contentRoot", str(work)]
            if not dll.with_suffix(".staticwebassets.runtime.json").exists() and (dll.parent / "wwwroot").is_dir():
                command.extend(["--webroot", str(dll.parent / "wwwroot")])
            server = subprocess.Popen(command, cwd=work,
                                      env=env, stdout=log, stderr=subprocess.STDOUT)
            try:
                for _ in range(80):
                    if server.poll() is not None:
                        log.seek(0)
                        raise RuntimeError(log.read()[-4000:])
                    try:
                        with urllib.request.urlopen(base + "/_site", timeout=3) as res:
                            assert json.load(res)["title"] == site["Title"]
                        break
                    except (urllib.error.URLError, TimeoutError):
                        time.sleep(0.25)
                else:
                    raise RuntimeError("Fixture did not become ready.")
                if args.measure:
                    measure(base, spaces, args.shaped)
                elif args.disabled:
                    check_disabled(base)
                else:
                    check_browser(base, work)
            finally:
                server.terminate()
                server.wait(timeout=15)


if __name__ == "__main__":
    main()
