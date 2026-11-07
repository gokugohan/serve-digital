"""Parse SERVE's published company-register PDFs into JSON (one file per list). Output stays outside the repo."""
import fitz, json, re, sys, time, unicodedata
from pathlib import Path

SRC = Path(sys.argv[1]); OUT = Path(sys.argv[2]); OUT.mkdir(parents=True, exist_ok=True)

def norm(s): return re.sub(r"[^a-z]", "", unicodedata.normalize("NFKD", (s or "").lower()).encode("ascii", "ignore").decode())

# header keyword -> field
HEADERS = [("nomedafirma", "firm"), ("sede", "office"), ("tin", "tin"), ("socios", "partners"),
           ("capital", "capital"), ("conselho", "board"), ("fiscal", "fiscal"), ("secret", "secretary"),
           ("processo", "file"), ("n", "no")]
def field_for(h):
    n = norm(h)
    for key, f in HEADERS:
        if n.startswith(key) or (key != "n" and key in n): return f
    return None

DATE = re.compile(r"\(\s*(\d{1,2})\s*-\s*(\d{1,2})\s*-\s*(\d{4})\s*\)\s*[.,]?\s*$")
def clean(s): return re.sub(r"\s+", " ", (s or "").replace("-\n", "-")).strip()
def split_people(s):
    s = clean(s)
    return [p.strip() for p in re.split(r"\s*,\s*", s) if p.strip()] if s else []

def parse_row(rec, cols):
    r = {f: (rec[i] or "") for i, f in cols.items() if f}
    firm = clean(r.get("firm"))
    m = DATE.search(firm)
    reg = None
    if m:
        d, mo, y = map(int, m.groups()); reg = f"{y:04d}-{mo:02d}-{d:02d}"
        firm = firm[:m.start()].rstrip(" ,.")
    return {
        "no": clean(r.get("no")), "name": firm, "registered": reg, "office": clean(r.get("office")),
        "tin": clean(r.get("tin")).replace(" ", ""), "partners": split_people(r.get("partners")),
        "capital": clean(r.get("capital")), "board": split_people(r.get("board")),
        "fiscal": split_people(r.get("fiscal")), "secretary": split_people(r.get("secretary")),
        "file": clean(r.get("file")),
    }

for pdf in sorted(SRC.glob("Data-*.pdf")):
    t0 = time.time(); doc = fitz.open(pdf); rows = []; cols = None; skipped = 0
    for pno, page in enumerate(doc, 1):
        for tab in page.find_tables().tables:
            for rec in tab.extract():
                first = norm(rec[0])
                if first in ("n", "no", "nº", "n") and any("firma" in norm(c) for c in rec if c):
                    cols = {i: field_for(h) for i, h in enumerate(rec) if h}; continue
                if cols is None or not any((c or "").strip() for c in rec): skipped += 1; continue
                row = parse_row(rec, cols); row["page"] = pno; rows.append(row)
    (OUT / (pdf.stem + ".json")).write_text(json.dumps(rows, ensure_ascii=False), encoding="utf-8")
    print(f"{pdf.name}: pages={len(doc)} rows={len(rows)} skipped={skipped} cols={cols} {time.time()-t0:.0f}s", flush=True)
