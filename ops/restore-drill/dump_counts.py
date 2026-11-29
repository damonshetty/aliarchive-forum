#!/usr/bin/env python3
"""Count rows per table straight from a Discourse backup's dump.sql.gz.

Reads the tar.gz as a stream and counts the data lines in each
`COPY public.<table> ... FROM stdin;` block. Prints JSON with counts ONLY:
no row content, usernames or emails ever leave this function.

Usage: dump_counts.py <backup.tar.gz> [table ...]
"""
import gzip, json, re, sys, tarfile

DEFAULT_TABLES = ["topics", "posts", "users", "categories", "uploads", "themes", "tags"]
COPY_RE = re.compile(rb"^COPY public\.(\"?[a-z_]+\"?) ")


def count_rows(stream, tables):
    counts = {t: 0 for t in tables}
    seen = set()
    current = None
    for line in stream:
        if current is None:
            m = COPY_RE.match(line)
            if m:
                name = m.group(1).strip(b'"').decode()
                current = name if name in counts else "__skip__"
                if name in counts:
                    seen.add(name)
            continue
        if line.startswith(b"\\.") and line.strip() == b"\\.":
            current = None
            continue
        if current != "__skip__":
            counts[current] += 1
    missing = [t for t in tables if t not in seen]
    return counts, missing


def counts_from_backup(path, tables=DEFAULT_TABLES):
    with tarfile.open(path, "r:gz") as tar:
        member = next((m for m in tar.getmembers() if m.name.endswith("dump.sql.gz")), None)
        if member is None:
            raise SystemExit("no dump.sql.gz in backup")
        with gzip.GzipFile(fileobj=tar.extractfile(member)) as dump:
            return count_rows(dump, tables)


if __name__ == "__main__":
    if len(sys.argv) < 2:
        raise SystemExit(__doc__)
    tables = sys.argv[2:] or DEFAULT_TABLES
    counts, missing = counts_from_backup(sys.argv[1], tables)
    print(json.dumps({"counts": counts, "missing_tables": missing}, sort_keys=True))
