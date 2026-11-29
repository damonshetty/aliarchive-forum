#!/usr/bin/env python3
"""Build a tiny SYNTHETIC Discourse-style backup for CI (no real forum data).

Writes <out>/aa-fixture-backup.tar.gz containing dump.sql.gz (plain pg_dump
format: CREATE TABLE + COPY ... FROM stdin blocks) and an empty uploads/ dir,
plus the expected counts in <out>/expected.json.
"""
import gzip, io, json, sys, tarfile
from pathlib import Path

ROWS = {"topics": 7, "posts": 19, "users": 3, "categories": 4, "uploads": 2, "themes": 2, "tags": 1}


def dump_sql():
    out = ["-- synthetic fixture, not forum data", "SET client_encoding = 'UTF8';"]
    for t, n in ROWS.items():
        out.append(f"CREATE TABLE public.{t} (id integer PRIMARY KEY, label text);")
        out.append(f"COPY public.{t} (id, label) FROM stdin;")
        out += [f"{i}\tfixture-{t}-{i}" for i in range(1, n + 1)]
        out.append("\\.")
        out.append("")
    # A table we do not count, to prove the parser skips it.
    out += ["CREATE TABLE public.post_actions (id integer);", "COPY public.post_actions (id) FROM stdin;", "1", "2", "\\.", ""]
    return "\n".join(out).encode()


def main(out_dir):
    out = Path(out_dir); out.mkdir(parents=True, exist_ok=True)
    path = out / "aa-fixture-backup.tar.gz"
    with tarfile.open(path, "w:gz") as tar:
        data = gzip.compress(dump_sql())
        info = tarfile.TarInfo("dump.sql.gz"); info.size = len(data)
        tar.addfile(info, io.BytesIO(data))
        d = tarfile.TarInfo("uploads/default"); d.type = tarfile.DIRTYPE
        tar.addfile(d)
    (out / "expected.json").write_text(json.dumps(ROWS, sort_keys=True))
    print(path)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "fixture-out")
