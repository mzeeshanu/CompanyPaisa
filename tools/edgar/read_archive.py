"""Reader C: EdgarTools over the filing archive, offline (ADR 0002, stage 2).

Each complete annual report in the archive (E:\\CompanyPaisa\\archive) is unpacked to a temporary folder: its XBRL
instance, schema and presentation, calculation and label linkbases. EdgarTools builds the income statement from those
files alone (XBRL.from_files) and its own Financials logic picks revenue and net income for each year the statement
shows. Those become reader "C" rows in facts.db, beside readers A and B (tools/CompanyPaisa.Extractor), with the
concept, label and period of the line EdgarTools chose.

Nothing here touches the network: every socket that isn't loopback is refused before EdgarTools is imported (asyncio
needs a loopback socket pair on Windows). Filings already read are skipped (table reader_c_progress), so a stopped run
picks up where it left off (filings that failed are tried again); --force reads them all again.

    powershell -ExecutionPolicy Bypass -File tools\\edgar\\run.ps1 read-archive [--ciks 320193,886982] [--limit 50]
        [--workers 4] [--force]
"""
from __future__ import annotations

import socket

_connect = socket.socket.connect


def _loopback_only(self, address, *args):
    if isinstance(address, tuple) and str(address[0]) in ("127.0.0.1", "::1", "localhost"):
        return _connect(self, address, *args)
    raise ConnectionRefusedError(f"reader C is offline: refused a connection to {address!r}")


socket.socket.connect = _loopback_only  # before anything else can open a connection

import argparse  # noqa: E402
import gzip  # noqa: E402
import json  # noqa: E402
import logging  # noqa: E402
import re  # noqa: E402
import shutil  # noqa: E402
import sqlite3  # noqa: E402
import sys  # noqa: E402
import tempfile  # noqa: E402
import time  # noqa: E402
import warnings  # noqa: E402
from collections import Counter  # noqa: E402
from concurrent.futures import ProcessPoolExecutor, as_completed  # noqa: E402
from datetime import date, datetime, timezone  # noqa: E402
from pathlib import Path  # noqa: E402

REPO = Path(__file__).resolve().parents[2]
SETTINGS = REPO / "tools" / "CompanyPaisa.Extractor" / "appsettings.json"
READER = "C"
FY_COLUMN = re.compile(r"^(\d{4}-\d{2}-\d{2}) \(FY\)$")
INSTANCE = re.compile(r"(_htm\.xml|\d{8}\.xml)$", re.I)
LINKBASE = re.compile(r"_(cal|def|lab|pre)\.xml$", re.I)

READINGS_TABLE = """
CREATE TABLE IF NOT EXISTS readings (
    reader TEXT NOT NULL, cik TEXT NOT NULL, accession TEXT NOT NULL, form TEXT NOT NULL, filed TEXT NOT NULL,
    measure TEXT NOT NULL, period_start TEXT, period_end TEXT NOT NULL, value TEXT NOT NULL, unit TEXT NOT NULL,
    concept TEXT NOT NULL, label TEXT, headline INTEGER NOT NULL, note TEXT, read_utc TEXT NOT NULL,
    PRIMARY KEY (reader, cik, accession, measure, period_end, concept, unit));
CREATE INDEX IF NOT EXISTS readings_by_figure ON readings (cik, measure, period_end);
CREATE TABLE IF NOT EXISTS reader_c_progress (
    accession TEXT NOT NULL PRIMARY KEY, status TEXT NOT NULL, note TEXT, read_utc TEXT NOT NULL);
"""


def settings() -> tuple[Path, Path]:
    """The archive root and facts.db, from the extractor's own settings (one place to change them)."""
    data = json.loads(SETTINGS.read_text(encoding="utf-8-sig"))
    return Path(data["Archive"]["Root"]), Path(data["Extraction"]["FactsDb"])


def filings(archive: Path, ciks: set[str] | None, limit: int | None) -> list[dict]:
    """Complete filings in the catalog, each with every company that lists it (joint filings list several)."""
    db = sqlite3.connect(f"file:{archive / 'catalog.db'}?mode=ro", uri=True)
    rows = db.execute("""
        SELECT f.accession, f.cik, f.form, f.filed, fc.cik FROM filings f
        JOIN filing_companies fc ON fc.source = f.source AND fc.accession = f.accession
        WHERE f.source = 'sec' AND f.complete = 1 ORDER BY fc.cik, f.filed""").fetchall()
    db.close()
    by_accession: dict[str, dict] = {}
    companies: list[str] = []
    for accession, folder_cik, form, filed, cik in rows:
        if ciks is not None and cik not in ciks:
            continue
        if cik not in companies:
            if limit is not None and len(companies) >= limit:
                continue
            companies.append(cik)
        job = by_accession.setdefault(accession, {"accession": accession, "folder_cik": folder_cik, "form": form,
                                                  "filed": filed, "ciks": []})
        job["ciks"].append(cik)
    return list(by_accession.values())


def statement_files(folder: Path) -> dict[str, Path] | None:
    """The archived files EdgarTools builds statements from; None without an instance, schema and presentation."""
    names = [p.name[:-3] for p in folder.glob("*.gz")]
    found: dict[str, Path] = {}
    for name in names:
        lower = name.lower()
        if lower.endswith(".xsd"):
            found["schema_file"] = folder / (name + ".gz")
        elif lower.endswith("_pre.xml"):
            found["presentation_file"] = folder / (name + ".gz")
        elif lower.endswith("_cal.xml"):
            found["calculation_file"] = folder / (name + ".gz")
        elif lower.endswith("_lab.xml"):
            found["label_file"] = folder / (name + ".gz")
        elif INSTANCE.search(name) and not LINKBASE.search(name) and "instance_file" not in found:
            found["instance_file"] = folder / (name + ".gz")
    if not {"instance_file", "schema_file"} <= found.keys():
        return None
    # Since about 2024 many filers embed their linkbases in the schema instead of separate _pre/_cal/_lab files.
    if "presentation_file" not in found and not embeds_presentation(found["schema_file"]):
        return None
    return found


def embeds_presentation(schema: Path) -> bool:
    """Whether a (gzipped) schema carries its own presentation linkbase."""
    with gzip.open(schema, "rb") as f:
        return b"presentationLink" in f.read()


# A period date with whitespace around it ("\n2015-12-31"): EdgarTools reads the first ten characters and fails.
PERIOD_DATE = re.compile(rb"(<(?:\w+:)?(?:startDate|endDate|instant)>)\s*([^<]*?)\s*(</)")


def unpack(path: Path, target: Path, role: str) -> None:
    """Un-gzip one archived file; an instance's period dates lose surrounding whitespace (XML-insignificant here)."""
    with gzip.open(path, "rb") as source:
        data = source.read()
    if role == "instance_file":
        data = PERIOD_DATE.sub(rb"\1\2\3", data)
    target.write_bytes(data)


def number(value) -> float | None:
    try:
        v = float(value)
    except (TypeError, ValueError):
        return None
    return None if v != v else v


def text(v: float) -> str:
    """The value as facts.db keeps it (readers A and B write invariant decimals: 1528200000, -1.5)."""
    return str(int(v)) if float(v).is_integer() else repr(v)


def provenance(xbrl, concept: str, end: str, value: float) -> tuple[str | None, str | None]:
    """The start and currency of the consolidated fact behind a statement line (same concept, end and value)."""
    try:
        facts = xbrl.facts.get_facts_by_concept(concept.split(":", 1)[-1])
    except Exception:  # noqa: BLE001 - EdgarTools' lookups raise many kinds; provenance is best effort
        return None, None
    if facts is None or len(facts) == 0:
        return None, None
    for _, f in facts.iterrows():
        if f.get("is_dimensioned") or str(f.get("concept")) != concept or f.get("period_type") != "duration":
            continue
        fact_end = str(f.get("period_end"))[:10]
        if fact_end and abs((date.fromisoformat(fact_end) - date.fromisoformat(end)).days) <= 3 \
                and number(f.get("numeric_value")) == value:
            unit = f.get("currency") or f.get("unit_ref")
            return str(f.get("period_start"))[:10], None if unit is None else str(unit).upper()
    return None, None


def read_filing(job: dict, archive: str) -> dict:
    """Worker: one filing → its reader C rows, or why there are none."""
    logging.disable(logging.WARNING)
    warnings.filterwarnings("ignore")
    folder = Path(archive) / "sec" / "cik" / job["folder_cik"] / "filings" / job["accession"]
    files = statement_files(folder)
    if files is None:
        return {**job, "status": "no statement files", "rows": []}
    scratch = Path(tempfile.mkdtemp(prefix="cp-reader-c-"))
    try:
        unpacked = {}
        for role, path in files.items():
            target = scratch / path.name[:-3]
            unpack(path, target, role)
            unpacked[role] = target
        from edgar.financials import Financials
        from edgar.xbrl import XBRL

        xbrl = XBRL.from_files(**unpacked)
        financials = Financials(xbrl)
        statement = financials.income_statement()
        if statement is None:
            return {**job, "status": "no income statement", "rows": []}
        table = statement.to_dataframe()
        columns = [(m.group(1), c) for c in table.columns if (m := FY_COLUMN.match(str(c)))]
        lines = [r for _, r in table.iterrows() if not (r.get("abstract") or r.get("dimension") or r.get("is_breakdown"))]
        rows = []
        for offset, (end, column) in enumerate(columns):
            for measure, value in (("Revenue", number(financials.get_revenue(offset))),
                                   ("NetIncome", number(financials.get_net_income(offset)))):
                if value is None:
                    continue
                line = next((r for r in lines if number(r[column]) == value), None)
                concept = "" if line is None else str(line["concept"]).replace("_", ":", 1)
                start, unit = provenance(xbrl, concept, end, value) if concept else (None, None)
                note = None if line is not None else "EdgarTools' figure is on no line of its income statement"
                rows.append({"measure": measure, "start": start, "end": end, "value": text(value), "unit": unit or "USD",
                             "concept": concept, "label": None if line is None else str(line["label"]).strip(),
                             "note": note})
        return {**job, "status": "read" if rows else "no figures", "rows": rows}
    except Exception as e:  # noqa: BLE001 - one bad filing must not stop the run; it is recorded with its error
        return {**job, "status": "error", "note": f"{type(e).__name__}: {e}"[:500], "rows": []}
    finally:
        shutil.rmtree(scratch, ignore_errors=True)


def save(db: sqlite3.Connection, result: dict) -> None:
    """Replaces what reader C said about this filing, for every company that lists it. A filing whose statement files
    aren't archived yet is left unrecorded, so the next run reads it."""
    if result["status"] == "no statement files":
        return
    now = datetime.now(timezone.utc).isoformat()
    with db:
        db.execute("DELETE FROM readings WHERE reader = ? AND accession = ?", (READER, result["accession"]))
        for cik in result["ciks"]:
            for r in result["rows"]:
                db.execute("""INSERT OR REPLACE INTO readings (reader, cik, accession, form, filed, measure, period_start,
                    period_end, value, unit, concept, label, headline, note, read_utc)
                    VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, 1, ?, ?)""",
                           (READER, cik, result["accession"], result["form"], result["filed"], r["measure"], r["start"],
                            r["end"], r["value"], r["unit"], r["concept"], r["label"], r["note"], now))
        db.execute("INSERT OR REPLACE INTO reader_c_progress (accession, status, note, read_utc) VALUES (?, ?, ?, ?)",
                   (result["accession"], result["status"], result.get("note"), now))


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--ciks", help="only these companies (CIKs, comma-separated)")
    parser.add_argument("--limit", type=int, help="only the first N companies (by CIK)")
    parser.add_argument("--workers", type=int, default=4)
    parser.add_argument("--force", action="store_true", help="read filings already read again")
    args = parser.parse_args()

    archive, facts = settings()
    ciks = None if not args.ciks else {c.strip().zfill(10) for c in args.ciks.split(",") if c.strip()}
    jobs = filings(archive, ciks, args.limit)
    db = sqlite3.connect(facts, timeout=60)
    db.executescript("PRAGMA journal_mode = WAL; PRAGMA busy_timeout = 60000;" + READINGS_TABLE)
    if not args.force:
        done = {a for (a,) in db.execute("SELECT accession FROM reader_c_progress WHERE status <> 'error'")}
        jobs = [j for j in jobs if j["accession"] not in done]
    print(f"Reader C: {len(jobs):,} filings to read with {args.workers} workers (archive {archive}, facts {facts})", flush=True)

    started, statuses, readings = time.monotonic(), Counter(), 0
    with ProcessPoolExecutor(max_workers=args.workers) as pool:
        pending = [pool.submit(read_filing, job, str(archive)) for job in jobs]
        for n, future in enumerate(as_completed(pending), 1):
            result = future.result()
            save(db, result)
            statuses[result["status"]] += 1
            readings += len(result["rows"]) * len(result["ciks"])
            if n % 200 == 0 or n == len(pending):
                rate = n / max(time.monotonic() - started, 1e-9)
                print(f"  {n:,}/{len(pending):,} filings, {readings:,} readings, {rate:.1f}/s; {dict(statuses)}", flush=True)
    db.close()
    elapsed = time.monotonic() - started
    print(f"Done in {elapsed / 60:.1f} min: {dict(statuses)}; {readings:,} readings", flush=True)
    return 0


if __name__ == "__main__":
    sys.exit(main())
