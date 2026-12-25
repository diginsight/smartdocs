"""Reproduce the self-hosted SQLite 3.54.1 assets. This is never run by a build or a reader."""
import hashlib
import io
from pathlib import Path
from urllib.request import urlopen
from zipfile import ZipFile

ROOT = Path(__file__).resolve().parents[2]
DEST = ROOT / "src" / "Diginsight.SmartDocs.Web" / "wwwroot" / "js" / "vendor" / "sqlite-3.54.1"
ARCHIVE = "https://sqlite.org/2026/sqlite-wasm-3540100.zip"
# Published in https://sqlite.org/download.html (PRODUCT,3.54.1,2026/sqlite-wasm-3540100.zip).
ARCHIVE_SHA3 = "87e24f6a4588692310b7942dc2fa7c7275bb9ba2e01d553e4115aa4a904a0050"
SHA256 = {
    "sqlite3.mjs": "7f66120f5bb79d0646af88f5c27510ed26d731e801d96e4024d24878dec5a86a",
    "sqlite3.wasm": "10fd727b37924755edc12c2f3ead0d54155d8f2d9f2abf6a1ef9b2b2597e0a51",
    "EMSCRIPTEN-LICENSE.txt": "620a78084fc7ca97c0b5dea9abf891f3ffcadfdbf305276f099c9c4e12fc1d86",
    "MUSL-COPYRIGHT.txt": "f9bc4423732350eb0b3f7ed7e91d530298476f8fec0c6c427a1c04ade22655af",
}


def fetch(url):
    with urlopen(url, timeout=30) as response:
        return response.read()


if __name__ == "__main__":
    archive = fetch(ARCHIVE)
    if hashlib.sha3_256(archive).hexdigest() != ARCHIVE_SHA3:
        raise SystemExit("Unexpected upstream archive checksum.")
    with ZipFile(io.BytesIO(archive)) as entries:
        files = {n: entries.read("sqlite-wasm-3540100/jswasm/" + n) for n in ("sqlite3.mjs", "sqlite3.wasm")}
    sdk = "https://raw.githubusercontent.com/emscripten-core/emscripten/5.0.1/"
    files["EMSCRIPTEN-LICENSE.txt"] = fetch(sdk + "LICENSE")
    files["MUSL-COPYRIGHT.txt"] = fetch(sdk + "system/lib/libc/musl/COPYRIGHT")
    for name, data in files.items():
        if hashlib.sha256(data).hexdigest() != SHA256[name]:
            raise SystemExit("Unexpected upstream file checksum: " + name)
    DEST.mkdir(parents=True, exist_ok=True)
    for name, data in files.items():
        (DEST / name).write_bytes(data)
