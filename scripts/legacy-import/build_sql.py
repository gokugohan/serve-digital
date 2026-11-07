"""Turn the parsed SERVE register lists (parse_lists.py output) into idempotent SQL files, one per business type.

    python -I build_sql.py <parsed-json-dir> <output-dir>

Each file can be run directly:   psql -1 -d servedigital -f legacy-enin.sql
or loaded from the back office (Configuration > Load data), which runs the same file.
Re-running is safe: rows already loaded (matched by their list key) are skipped.
The first line of every file is a header the API reads: `-- serve-legacy-import key=... type=... rows=... label=...`.
"""
import json, re, sys, unicodedata
from datetime import date
from pathlib import Path

SRC, OUT = Path(sys.argv[1]), Path(sys.argv[2])
OUT.mkdir(parents=True, exist_ok=True)

# list file -> (key, BusinessType, label)
LISTS = {
    "Data-ENIN-september": ("enin", "SoleTrader", "ENIN (sole trader)"),
    "Data-UNIPESOAL-LDA-september": ("unipessoal-lda", "SingleShareholderCompany", "Unipessoal, Lda"),
    "Data-LDA-september": ("lda", "LimitedLiabilityCompany", "Lda (limited liability company)"),
    "Data-RP-september": ("rp", "ForeignBranch", "R.P. (foreign branch)"),
    "Data-SA-oct26-Copy": ("sa", "JointStockCompany", "S.A. (joint-stock company)"),
    "Data-EP-LAST": ("ep", "StateOwnedEnterprise", "E.P. (state-owned enterprise)"),
}
MUNICIPALITIES = {
    "aileu": "Aileu", "ainaro": "Ainaro", "baucau": "Baucau", "bobonaro": "Bobonaro", "covalima": "Covalima",
    "dili": "Dili", "ermera": "Ermera", "lautem": "Lautém", "liquica": "Liquiçá", "manatuto": "Manatuto",
    "manufahi": "Manufahi", "oecusse": "Oecusse", "viqueque": "Viqueque", "atauro": "Atauro",
    "lospalos": "Lautém", "maliana": "Bobonaro", "suai": "Covalima", "gleno": "Ermera", "same": "Manufahi",
}


def fold(s):
    return unicodedata.normalize("NFKD", s or "").encode("ascii", "ignore").decode().lower().strip()


def q(s):
    return "NULL" if s is None else "'" + str(s).replace("'", "''") + "'"


DATE_RX = re.compile(r"(\d{1,2})\s*[-/]\s*(\d{1,2})\s*[-/]\s*(\d{4})")


def split_name_date(raw):
    name = re.sub(r"\s+", " ", raw or "").strip()
    reg = None
    ms = list(DATE_RX.finditer(name))
    if ms:
        m = ms[-1]
        try:
            reg = date(int(m.group(3)), int(m.group(2)), int(m.group(1)))
        except ValueError:
            reg = None
        if reg and 1990 <= reg.year <= 2030:
            name = name[: m.start()]
        else:
            reg = None
    name = name.rstrip(" ,.(-")
    return name[:200], reg


def money(s):
    s = (s or "").strip()
    if not s:
        return None
    if re.fullmatch(r"\d{1,3}(\.\d{3})+", s):
        s = s.replace(".", "")
    else:
        s = s.replace(",", "")
    try:
        v = float(s)
    except ValueError:
        return None
    return v if 0 < v < 1e13 else None


def address(office):
    """Return (municipality, administrative post, suco, street) from the published 'Sede da Sociedade'."""
    o = re.sub(r"\s+", " ", office or "").strip()
    if not o:
        return ("Dili", None, None, "Not recorded")
    parts = [p.strip() for p in o.split(",") if p.strip()]
    if parts and fold(parts[-1]).replace(" ", "-") in ("timor-leste", "timor-lest"):
        parts = parts[:-1]
    if len(parts) >= 4:  # street..., suco, administrative post, municipality
        return (parts[-1], parts[-3], parts[-2], ", ".join(parts[:-3]))
    key = fold(o)
    if key in MUNICIPALITIES:
        return (MUNICIPALITIES[key], None, None, o)
    # A bare place name: SERVE's early registrations were issued in Dili, so it is read as a suco there.
    return ("Dili", None, o, o)


def people(row, key):
    out, seen = [], {}

    def add(names, role):
        for n in names:
            n = re.sub(r"\s+", " ", n).strip(" ,.")
            if not n:
                continue
            k = fold(n)
            if k in seen:
                out[seen[k]]["role"] += f" and {role.lower()}"
                continue
            seen[k] = len(out)
            out.append({"name": n[:200], "role": role})

    if key == "enin":
        add(row["board"], "Owner")
    else:
        add(row["partners"], "Shareholder" if key == "ep" else "Partner")
        add(row["board"], "Administrator")
        add(row["fiscal"], "Sole auditor")
        add(row["secretary"], "Secretary")
    for r in out:
        r["role"] = r["role"][:100]
    return out


BATCH = 400
COLS = "key,id,name,btype,tin,capital,reg,street,muni,post,suco,reps,note"
HEAD = (
    "CREATE TEMP TABLE _li (key text PRIMARY KEY, id uuid DEFAULT gen_random_uuid(), name text, btype text, tin text,\n"
    "  capital numeric, reg timestamptz, street text, muni text, post text, suco text, reps jsonb, note text);"
)
ACTOR = (
    "(SELECT ur.\"UserId\" AS id FROM identity.\"UserRoles\" ur JOIN identity.\"Roles\" r ON r.\"Id\" = ur.\"RoleId\" "
    "WHERE r.\"Name\" = 'Administrator' ORDER BY ur.\"UserId\" LIMIT 1)"
)
TAIL = f"""DO $$ BEGIN
  IF NOT EXISTS (SELECT 1 FROM identity."UserRoles" ur JOIN identity."Roles" r ON r."Id" = ur."RoleId" WHERE r."Name" = 'Administrator') THEN
    RAISE EXCEPTION 'No Administrator user exists; create one before loading.';
  END IF;
END $$;
DELETE FROM _li l USING registry."BusinessRecordHistories" h WHERE h."FieldName" = 'LegacyImport' AND h."NewValue" = l.key;
UPDATE _li l SET tin = NULL, note = l.note || '; TIN already on another record' WHERE l.tin IS NOT NULL
  AND EXISTS (SELECT 1 FROM registry."BusinessRecords" b WHERE b."TaxIdentificationNumber" = l.tin);
INSERT INTO registry."BusinessRecords" ("Id","LegalName","BusinessType","Status","CreatedAtUtc","CreatedByUserId","UpdatedAtUtc","UpdatedByUserId",
    "AddressMunicipality","AddressAdministrativePost","AddressSuco","AddressStreet","ShareCapital","TaxIdentificationNumber")
  SELECT l.id, l.name, l.btype, 'Active', coalesce(l.reg, now()), a.id, now(), a.id, l.muni, l.post, l.suco, l.street, l.capital, l.tin
  FROM _li l CROSS JOIN LATERAL {ACTOR} a;
INSERT INTO registry."BusinessRepresentatives" ("Id","BusinessRecordId","FullName","IdentificationNumber","Role","IsActive","AppointedDate")
  SELECT gen_random_uuid(), l.id, p->>'name', 'Not recorded', p->>'role', true, coalesce(l.reg, now())
  FROM _li l CROSS JOIN LATERAL jsonb_array_elements(l.reps) p;
INSERT INTO registry."BusinessRecordHistories" ("Id","BusinessRecordId","FieldName","OldValue","NewValue","ChangedByUserId","ChangedAtUtc","ChangeReason")
  SELECT gen_random_uuid(), l.id, 'LegacyImport', NULL, l.key, a.id, now(), l.note
  FROM _li l CROSS JOIN LATERAL {ACTOR} a;
-- Every loaded business gets an NUE from the same sequence new approvals use (oldest registration first).
-- This also backfills businesses loaded earlier without one.
UPDATE registry."BusinessRecords" b
  SET "BusinessNumber" = 'TL-' || lpad(nextval('registry."NueSequence"')::text, 8, '0')
  FROM (SELECT b2."Id" FROM registry."BusinessRecords" b2
        WHERE b2."BusinessNumber" IS NULL
          AND EXISTS (SELECT 1 FROM registry."BusinessRecordHistories" h WHERE h."BusinessRecordId" = b2."Id" AND h."FieldName" = 'LegacyImport')
        ORDER BY b2."CreatedAtUtc", b2."Id") n
  WHERE b."Id" = n."Id";
DROP TABLE _li;"""

for stem, (key, btype, label) in LISTS.items():
    f = SRC / f"{stem}.json"
    if not f.exists():
        print("missing", f)
        continue
    rows = json.load(open(f, encoding="utf-8"))
    seen_tin, recs, nodate = {}, {}, 0
    section, prev_no = 1, 0  # a PDF can hold several lists whose numbering restarts at 1
    for r in rows:
        if r["no"].isdigit():
            if int(r["no"]) < prev_no:
                section += 1
            prev_no = int(r["no"])
        name, reg = split_name_date(r["name"])
        if reg is None and r.get("registered"):  # the parser already split the date off the name
            try:
                reg = date.fromisoformat(r["registered"])
            except ValueError:
                reg = None
            if reg and not 1990 <= reg.year <= 2030:
                reg = None
        if not name:
            continue
        k = f"{key}:{r['no']}" if section == 1 else f"{key}:s{section}-{r['no']}"
        if k in recs:
            continue
        tin = re.sub(r"[^0-9A-Za-z]", "", r["tin"] or "")[:30] or None
        notes = [f"Imported from SERVE, I.P. published register ({label}), list no. {r['no']}"]
        if r["file"]:
            notes.append(f"file {r['file']}")
        if tin and tin in seen_tin:
            notes.append(f"TIN {tin} also on {seen_tin[tin]}; not repeated here")
            tin = None
        elif tin:
            seen_tin[tin] = k
        muni, post, suco, street = address(r["office"])
        if r["office"]:
            notes.append("address as published: " + re.sub(r"\s+", " ", r["office"])[:150])
        nodate += reg is None
        recs[k] = (k, name, btype, tin, money(r["capital"]), reg, street[:300], muni, post, suco, people(r, key), "; ".join(notes)[:500])
    recs = list(recs.values())
    if section > 1:
        print(f"  note: {key} numbering restarts {section - 1} time(s); later sections are keyed {key}:s<n>-<no>")

    lines = [
        f"-- serve-legacy-import key={key} type={btype} rows={len(recs)} label={label}",
        "-- Generated from SERVE, I.P.'s published register list. Contains personal data: do not commit or publish.",
        "-- Run with: psql -1 -d servedigital -f <this file>. Safe to re-run: loaded rows are skipped.",
        "DROP TABLE IF EXISTS _li;",
        HEAD,
    ]
    for i in range(0, len(recs), BATCH):
        vals = ",\n".join(
            "(" + ",".join([
                q(k), "DEFAULT", q(n), q(b), q(t), "NULL" if c is None else repr(c),
                "NULL" if d is None else f"'{d.isoformat()}'", q(st), q(m), q(p), q(su),
                q(json.dumps(rp, ensure_ascii=False)) + "::jsonb", q(nt),
            ]) + ")"
            for k, n, b, t, c, d, st, m, p, su, rp, nt in recs[i : i + BATCH]
        )
        lines.append(f"INSERT INTO _li ({COLS}) VALUES\n{vals};")
    lines.append(TAIL)
    (OUT / f"legacy-{key}.sql").write_text("\n".join(lines) + "\n", encoding="utf-8", newline="\n")
    print(f"legacy-{key}.sql: {len(recs)} businesses ({nodate} without a registration date, "
          f"{sum(1 for r in recs if r[3] is None)} without a TIN)")
