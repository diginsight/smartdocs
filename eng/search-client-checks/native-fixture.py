"""Build a synthetic v1 index and query it with the *host's restored* SQLitePCLRaw binary, in memory."""
import base64
import ctypes as c
import json
from pathlib import Path
import platform
import re
import sys

SRC = Path(__file__).resolve().parents[2] / "src"
WEB = SRC / "Diginsight.SmartDocs.Web"
assets = json.loads((WEB / "obj" / "project.assets.json").read_text(encoding="utf-8-sig"))
package = next(v for k, v in assets["libraries"].items() if k.startswith("SQLitePCLRaw.lib.e_sqlite3/"))
osname, lib = {"Windows": ("win", "e_sqlite3.dll"), "Linux": ("linux", "libe_sqlite3.so"),
               "Darwin": ("osx", "libe_sqlite3.dylib")}[platform.system()]
arch = {"amd64": "x64", "x86_64": "x64", "aarch64": "arm64"}.get(platform.machine().lower(), platform.machine().lower())
binary = Path(package["path"]) / "runtimes" / f"{osname}-{arch}" / "native" / lib
sqlite = c.CDLL(str(next(p / binary for p in map(Path, assets["packageFolders"]) if (p / binary).is_file())))


def api(name, result, *args):
    fn = getattr(sqlite, "sqlite3_" + name)
    fn.restype, fn.argtypes = result, list(args)
    return fn


ptr, string, integer, int64 = c.c_void_p, c.c_char_p, c.c_int, c.c_int64
db = ptr()
assert api("open", integer, string, c.POINTER(ptr))(b":memory:", c.byref(db)) == 0
errmsg = api("errmsg", string, ptr)


def check(rc):
    if rc != 0:
        raise ValueError(errmsg(db).decode("utf-8"))


builder = (WEB / "Search" / "SearchIndexBuilder.cs").read_text(encoding="utf-8")
ddl = [re.search(rf'const string {name}Table = "([^"]+)";', builder)[1] for name in ("Articles", "Sections", "Postings", "RankedTerms")]
schema = "PRAGMA application_id=0x53445331; PRAGMA user_version=1;\n" + ";\n".join(ddl) + ";"
data = """
INSERT INTO articles VALUES(1,'reference/http','Reference','HTTP endpoints','http endpoints',1),(2,'guide','Guide','Navigation','navigation',0);
INSERT INTO sections VALUES(1,1,0,NULL,NULL,NULL),(2,1,1,'nav:α','Navigation','navigation'),(3,2,0,NULL,NULL,NULL);
INSERT INTO postings(rowid,title,heading,body) VALUES
(1,'HTTP endpoints',NULL,'Simple introduction'),(2,NULL,'Navigation','A flattened article index for Café C# and \uE000NET telemetry_counter.'),
(3,'Navigation',NULL,'See the navigation list.');
WITH RECURSIVE n(i) AS (SELECT 1 UNION ALL SELECT i+1 FROM n WHERE i<26)
INSERT INTO articles SELECT i+3,printf('page-%02d',i),'Guide','Paging fixture','paging fixture',i+1 FROM n;
INSERT INTO sections SELECT articleId,articleId,0,NULL,NULL,NULL FROM articles WHERE articleId>3;
INSERT INTO postings(rowid,title,heading,body) SELECT articleId,'Paging fixture',NULL,'Pagingfixture' FROM articles WHERE articleId>3;
INSERT INTO sections SELECT articleId+100,articleId,1,'details','Details','details' FROM articles WHERE articleId>3;
INSERT INTO postings(rowid,title,heading,body) SELECT articleId+100,NULL,'Details','Pagingfixture' FROM articles WHERE articleId>3;
"""
check(api("exec", integer, ptr, string, ptr, ptr, ptr)(db, (schema + data).encode(), None, None, None))
source = (SRC / "Diginsight.SmartDocs.Web.Shared" / "Search" / "SearchSql.cs").read_text(encoding="utf-8")
sql = re.search(r'CommandText\s*=\s*"""(.*?)"""', source, re.S)[1].strip()
prepare = api("prepare_v2", integer, ptr, string, integer, c.POINTER(ptr), ptr)
bind_index = api("bind_parameter_index", integer, ptr, string)
bind = api("bind_text", integer, ptr, integer, string, integer, ptr)
bind_int = api("bind_int64", integer, ptr, integer, int64)
step = api("step", integer, ptr)
col_count = api("column_count", integer, ptr)
col_name = api("column_name", string, ptr, integer)
col_type = api("column_type", integer, ptr, integer)
col_text = api("column_text", string, ptr, integer)
col_int = api("column_int64", int64, ptr, integer)
col_double = api("column_double", c.c_double, ptr, integer)
finish = api("finalize", integer, ptr)


def query(match, exact):
    stmt = ptr()
    check(prepare(db, sql.encode(), -1, c.byref(stmt), None))
    try:
        for key, value in [("$match", match), ("$exact", exact), ("$limit", 21),
                           ("$afterTier", -1), ("$afterRank", 0), ("$afterInclusive", 0)]:
            index = bind_index(stmt, key.encode())
            check(bind_int(stmt, index, value) if isinstance(value, int) else
                  bind(stmt, index, value.encode(), -1, ptr(-1)))
        rows = []
        while (rc := step(stmt)) == 100:
            row = {}
            for i in range(col_count(stmt)):
                t = col_type(stmt, i)
                row[col_name(stmt, i).decode()] = (None if t == 5 else col_int(stmt, i) if t == 1 else
                    col_double(stmt, i) if t == 2 else col_text(stmt, i).decode())
            rows.append(row)
        if rc != 101:
            check(rc)
        return rows
    finally:
        finish(stmt)


examples = json.loads(sys.stdin.buffer.read())
expected = [query(match, exact) for match, exact in examples]
size = int64()
image = api("serialize", ptr, ptr, string, c.POINTER(int64), integer)(db, b"main", c.byref(size), 0)
if not image:
    raise RuntimeError("Could not serialize fixture")
try:
    print(json.dumps({"database": base64.b64encode(c.string_at(image, size.value)).decode(), "expected": expected,
                      "sql": sql, "native": api("libversion", string)().decode()}))
finally:
    api("free", None, ptr)(image)
    api("close", integer, ptr)(db)
