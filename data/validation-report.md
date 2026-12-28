# Data validation report — 2026-12-28 06:03 UTC

Checks everything in `companypaisa.db` together, as the website sees it — markets: pk (pk-2026.09.19), uk (uk-2026.12.27), eu (eu-2026.12.28), anz (anz-2026.12.28), sec (sec-2026.12.28).

**Errors** are values that can't be right. **Warnings** are unusual values worth a look — many are real (big acquisitions, holding-company gains, mega stock grants). Nothing here changes the data.

Findings a person has already reviewed (`data/curated/audit-decisions.csv`) are not counted again; they are listed with their decision at the end. Every open finding is in `data/audit-worklist.csv`.

- Errors: **0**
- Warnings (open): **53**
- Reviewed: **1,175**

## Checks

| Area | Check | Level | Open | Reviewed |
|---|---|---|---|---|
| Companies | Currency without an exchange rate | Error | ✓ 0 |  |
| Companies | No location at all | Error | ✓ 0 |  |
| Companies | Only a local office, no headquarters | Warning | ✓ 0 | 1 |
| Companies | Same name under two ids | Warning | ✓ 0 | 5 |
| Companies | No industry classification | Warning | 5 |  |
| Companies | Classification not checked recently | Warning | ✓ 0 |  |
| Locations | Outside its country | Error | ✓ 0 |  |
| Locations | Missing city | Warning | ✓ 0 |  |
| Financials | No figures at all | Error | ✓ 0 |  |
| Financials | Negative revenue | Warning | ✓ 0 | 155 |
| Financials | Period in the future | Error | ✓ 0 |  |
| Financials | Duplicate period | Error | ✓ 0 |  |
| Financials | Implausibly large revenue | Warning | ✓ 0 |  |
| Financials | Impossible size | Error | ✓ 0 |  |
| Financials | Another company's figures | Error | ✓ 0 |  |
| Financials | Profit far bigger than revenue | Warning | 1 | 52 |
| Financials | Revenue jumps 10× in a year | Warning | 3 | 255 |
| Financials | Quarters don't add up to the year | Warning | ✓ 0 | 65 |
| Financials | Out of date | Warning | ✓ 0 | 17 |
| Financials | Annual figures missing, quarters only | Warning | 4 | 93 |
| Pay | Negative amount | Error | ✓ 0 |  |
| Pay | Year in the future | Error | ✓ 0 |  |
| Pay | Person record missing | Error | ✓ 0 |  |
| Pay | Same person, company and year twice | Error | ✓ 0 |  |
| Pay | Salary bigger than total | Warning | ✓ 0 |  |
| Pay | Impossibly large total | Error | ✓ 0 |  |
| Pay | Record award checked by hand | Warning | ✓ 0 | 1 |
| Pay | Very large total | Warning | 1 | 65 |
| Pay | Tiny total | Warning | ✓ 0 |  |
| Pay | Name doesn't look like a person | Warning | ✓ 0 | 1 |
| Pay | Pieces don't add up to the total | Warning | ✓ 0 |  |
| EdgarTools | Revenue differs from the annual report | Warning | 16 | 373 |
| EdgarTools | Net income differs from the annual report | Warning | 23 | 92 |

## Overview

### Companies by country

| | Count |
|---|---|
| US | 3,863 |
| GB | 335 |
| SE | 300 |
| PK | 228 |
| FR | 194 |
| NO | 152 |
| IT | 148 |
| CA | 139 |
| ES | 109 |
| AU | 96 |
| DK | 84 |
| FI | 83 |
| NL | 73 |
| BE | 68 |
| AT | 50 |
| LT | 17 |
| NZ | 13 |
| SI | 9 |
| LU | 2 |
| ? | 1 |

### Companies by exchange

| | Count |
|---|---|
| Nasdaq | 2,201 |
| NYSE | 1,424 |
| LSE | 335 |
| Nasdaq Stockholm | 300 |
| Pakistan Stock Exchange | 228 |
| OTC | 215 |
| Euronext Paris | 194 |
| NYSE American | 168 |
| Oslo Børs | 152 |
| Borsa Italiana | 148 |
| Bolsa de Madrid | 109 |
| Nasdaq Copenhagen | 84 |
| Nasdaq Helsinki | 83 |
| ASX | 79 |
| Euronext Amsterdam | 73 |
| Euronext Brussels | 68 |
| Wiener Börse | 50 |
| Nasdaq Vilnius | 17 |
| NZX | 11 |
| TXSE | 10 |
| Ljubljana Stock Exchange | 9 |
| Luxembourg Stock Exchange | 2 |
| Unlisted | 2 |
| Cboe | 1 |
| NYSE Arca | 1 |

### Companies by reporting currency

| | Count |
|---|---|
| USD | 4,070 |
| EUR | 782 |
| SEK | 285 |
| GBP | 272 |
| PKR | 228 |
| NOK | 108 |
| AUD | 79 |
| DKK | 74 |
| CAD | 50 |
| NZD | 11 |
| GEL | 2 |
| CNY | 1 |
| HKD | 1 |
| MXN | 1 |

### Companies by sector

| | Count |
|---|---|
| Consumer & retail | 922 |
| Finance | 909 |
| Healthcare | 868 |
| Industrials | 842 |
| Software & IT | 463 |
| Energy & utilities | 396 |
| Real estate | 376 |
| Materials | 336 |
| Business services | 284 |
| Media & telecom | 174 |
| Technology hardware | 157 |
| Transportation | 122 |
| Semiconductors | 84 |
| Education | 19 |
| Other | 12 |

### Companies with executive pay, by country

| | Count |
|---|---|
| US | 3,454 |
| PK | 123 |
| GB | 97 |
| CA | 30 |
| AU | 3 |

### Years of annual history per company

| | Count |
|---|---|
| 10+ | 2,548 |
| 6–9 | 1,802 |
| 3–5 | 1,216 |
| 1–2 | 301 |
| 0 (quarters only) | 97 |

### Newest annual figures

| | Count |
|---|---|
| FY 2025 | 4,768 |
| FY 2026 | 837 |
| FY 2024 | 245 |
| none | 97 |
| 2023 or older | 17 |

### Rows

| | Count |
|---|---|
| Companies | 5,964 |
| Locations | 5,974 |
| Annual periods | 43,025 |
| Quarterly periods | 136,549 |
| Pay rows | 89,700 |
| People | 23,474 |

## Details

### Companies · No industry classification (5)

Neither its exchange nor the SEC gave a category (--enrich categories), so it is filed under a guessed or blank sector.

- ANN.AX (Ansell): ASX
- BDB.MI (Banco Di Desio E Della Brianza Societa' Per Azioni): Borsa Italiana
- SHV.AX (Select Harvests): ASX
- SPOL.OL (Sparebank 1 Østlandet): Oslo Børs
- TZL.AX (TZ Limited): ASX

### Financials · Profit far bigger than revenue (1)

Net profit more than 3× revenue for a company with ≥ $10M revenue — possible for holding companies and one-off gains, often a revenue sub-line.

- CNNE (Cannae Holdings, Inc.) FY 2020: revenue 585.7M, net income 1.79bn

### Financials · Revenue jumps 10× in a year (3)

Year-on-year revenue up or down more than tenfold (the larger year ≥ $10M; a year with no sales is not judged) — a real acquisition or sale, or a switch of revenue definition or units.

- FENC (Fennec Pharmaceuticals Inc.): FY 2022 1.5M → FY 2023 21.3M
- SGRX (Sangrix Inc.): FY 2021 80.5M → FY 2022 6.3M
- XTIA (XTI Aerospace, Inc.): FY 2016 53.2M → FY 2017 3.9M

### Financials · Annual figures missing, quarters only (4)

Shown with quarterly figures only; the headline 'annual revenue' comes from the last four quarters.

- CLYD (Clywedog Therapeutics Holdings, Inc.)
- GBC (Georgia Banking Co Inc)
- LYCA (Lycia Therapeutics, Inc.)
- NACB (National Capital Bancorp, Inc.)

### Pay · Very large total (1)

Total above $150M (US-dollar equivalent) in one year — happens (mega stock grants), but check it's not a unit error.

- BMNR (Bitmine Immersion Technologies, Inc.) Thomas J. Lee 2026: 188.1M

### EdgarTools · Revenue differs from the annual report (16)

Our revenue is more than 10% away from the headline revenue line of the company's own 10-K/20-F/40-F income statement, as EdgarTools reads it. Either our concept choice or its mapping is wrong; data/edgar-crosscheck.md lists them all.

- MGEE (Mge Energy Inc) FY 2025: ours 743.7M, 10-K 211.4M
- MGEE (Mge Energy Inc) FY 2024: ours 676.9M, 10-K 178.6M
- MGEE (Mge Energy Inc) FY 2023: ours 690.4M, 10-K 200.0M
- BHRB (Burke & Herbert Financial Services Corp.) FY 2025: ours 342.0M, 10-K 10.5M
- BHRB (Burke & Herbert Financial Services Corp.) FY 2024: ours 262.0M, 10-K 8.4M
- MCBS (MetroCity Bankshares, Inc.) FY 2025: ours 155.6M, 10-K 9.7M
- HBIA (Hills Bancorporation) FY 2025: ours 174.5M, 10-K 30.3M
- MCBS (MetroCity Bankshares, Inc.) FY 2024: ours 141.2M, 10-K 8.9M
- HBIA (Hills Bancorporation) FY 2023: ours 142.5M, 10-K 26.5M
- HBIA (Hills Bancorporation) FY 2024: ours 142.6M, 10-K 28.2M
- MCBS (MetroCity Bankshares, Inc.) FY 2023: ours 119.7M, 10-K 7.6M
- BHRB (Burke & Herbert Financial Services Corp.) FY 2023: ours 111.7M, 10-K 5.4M
- … and 4 more (all in the worklist)

### EdgarTools · Net income differs from the annual report (23)

Our net income is more than 10% away from the report's net income line. Often attributable-to-parent against consolidated (including minority interests); data/edgar-crosscheck.md lists them all.

- B (Barrick Mining Corp) FY 2025: ours 4.99bn, 40-F 7.15bn
- BHP (BHP Group Ltd) FY 2025: ours 9.02bn, 20-F 11.14bn
- BHP (BHP Group Ltd) FY 2024: ours 7.90bn, 20-F 9.60bn
- B (Barrick Mining Corp) FY 2024: ours 2.14bn, 40-F 3.09bn
- BEPC (Brookfield Renewable Corp) FY 2023: ours -181.0M, 20-F 308.0M
- TSAT (Telesat Corp) FY 2023: ours 157.1M, 20-F 583.3M
- TSAT (Telesat Corp) FY 2025: ours -155.4M, 20-F -530.2M
- TU (Telus Corp) FY 2025: ours 1.11bn, 40-F 777.0M
- TECK (Teck Resources Ltd) FY 2025: ours 1.40bn, 40-F 1.07bn
- BEPC (Brookfield Renewable Corp) FY 2024: ours 236.0M, 20-F 433.0M
- TSAT (Telesat Corp) FY 2024: ours -87.7M, 20-F -302.5M
- VRM (Vroom, Inc.) FY 2024: ours -165.1M, 10-K -53.1M
- … and 11 more (all in the worklist)

## Reviewed

What a person decided about each finding, and why.

### Companies · Only a local office, no headquarters (1)

- NICE (NICE Ltd.) — **real**: Israeli company (Ra'anana); only its former inContact office in Utah is on the site, by design. (2026-11-24)

### Companies · Same name under two ids (5)

- AGX, ARG.PA — Argan Inc — **real**: Two companies: Argan Inc (US electrical contractor, NYSE AGX) and Argan SA (French logistics property, Euronext ARG). (2026-11-24)
- DOM.L, DPZ — Domino's Pizza — **real**: Two companies: Domino's Pizza Inc (US, Nasdaq DPZ) and Domino's Pizza Group plc (UK and Ireland master franchisee, LSE DOM). (2026-11-24)
- FMAO, FMCB — Farmers & Merchants Bancorp Inc — **real**: Two banks: Farmers & Merchants Bank of Long Beach (OTC FMCB) and Farmers & Merchants Bancorp Inc of Archbold, Ohio (Nasdaq FMAO). (2026-11-24)
- IPAR, ITP.PA — Interparfums Inc — **real**: Interparfums SA is the Paris-listed subsidiary of Interparfums Inc (Nasdaq IPAR); both are listed and report their own accounts. (2026-11-24)
- IRE.MI, IREN — Iren S.p.A. — **real**: Two companies: IREN Ltd (Australian data centres, Nasdaq IREN) and Iren SpA (Italian utility, Borsa Italiana IRE). (2026-11-24)

### Financials · Negative revenue (155)

- ABUS (Arbutus Biopharma Corp) Q4 2016: -195,000 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- AERA (AI Era Corp.) Q2 2021: -51,200 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- ALT (Altimmune, Inc.) FY 2022: -68,000 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- AMLX (Amylyx Pharmaceuticals, Inc.) Q2 2024: -1,023,000 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- ANG-PD (American National Group Inc.) Q4 2018: -450,985,000 — **real**: Insurer / guarantor: revenue includes investment and hedging losses (e.g. Q1 2020); as filed, or the quarter derived from filed year-to-date totals. (2026-11-24)
- ANG-PD (American National Group Inc.) Q1 2020: -323,703,000 — **real**: Insurer / guarantor: revenue includes investment and hedging losses (e.g. Q1 2020); as filed, or the quarter derived from filed year-to-date totals. (2026-11-24)
- ATH-PA (Athene Holding Ltd.) Q1 2020: -1,549,000,000 — **real**: Insurer / guarantor: revenue includes investment and hedging losses (e.g. Q1 2020); as filed, or the quarter derived from filed year-to-date totals. (2026-11-24)
- ATH-PA (Athene Holding Ltd.) Q1 2022: -281,000,000 — **real**: Insurer / guarantor: revenue includes investment and hedging losses (e.g. Q1 2020); as filed, or the quarter derived from filed year-to-date totals. (2026-11-24)
- BANC (Banc Of California, Inc.) Q4 2023: -249,351,000 — **real**: Bank: revenue is net interest income plus noninterest income, negative in the quarter it sold securities at a large loss (balance-sheet repositioning); matches the filed lines. (2026-11-24)
- BENF (Beneficient) FY 2023: -54,010,000 — **real**: Asset manager / holding company: revenue includes investment losses and carried-interest reversals; as filed or derived from filed totals. (2026-11-24)
- BENF (Beneficient) FY 2025: -6,500,000 — **real**: Asset manager / holding company: revenue includes investment losses and carried-interest reversals; as filed or derived from filed totals. (2026-11-24)
- BENF (Beneficient) FY 2026: -39,125,000 — **real**: Asset manager / holding company: revenue includes investment losses and carried-interest reversals; as filed or derived from filed totals. (2026-11-24)
- BENF (Beneficient) Q1 2022: -10,811,000 — **real**: Asset manager / holding company: revenue includes investment losses and carried-interest reversals; as filed or derived from filed totals. (2026-11-24)
- BENF (Beneficient) Q2 2022: -25,117,000 — **real**: Asset manager / holding company: revenue includes investment losses and carried-interest reversals; as filed or derived from filed totals. (2026-11-24)
- BENF (Beneficient) Q3 2022: -17,099,000 — **real**: Asset manager / holding company: revenue includes investment losses and carried-interest reversals; as filed or derived from filed totals. (2026-11-24)
- BENF (Beneficient) Q3 2023: -13,000 — **real**: Asset manager / holding company: revenue includes investment losses and carried-interest reversals; as filed or derived from filed totals. (2026-11-24)
- BENF (Beneficient) Q2 2025: -12,623,000 — **real**: Asset manager / holding company: revenue includes investment losses and carried-interest reversals; as filed or derived from filed totals. (2026-11-24)
- BENF (Beneficient) Q3 2025: -2,763,000 — **real**: Asset manager / holding company: revenue includes investment losses and carried-interest reversals; as filed or derived from filed totals. (2026-11-24)
- BENF (Beneficient) Q3 2026: -13,834,000 — **real**: Asset manager / holding company: revenue includes investment losses and carried-interest reversals; as filed or derived from filed totals. (2026-11-24)
- BGDE (Big Digital Energy, Inc.) FY 2018: -4,000 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- BHF (Brighthouse Financial, Inc.) Q2 2016: -584,000,000 — **real**: Insurer / guarantor: revenue includes investment and hedging losses (e.g. Q1 2020); as filed, or the quarter derived from filed year-to-date totals. (2026-11-24)
- BHF (Brighthouse Financial, Inc.) Q4 2016: -553,000,000 — **real**: Insurer / guarantor: revenue includes investment and hedging losses (e.g. Q1 2020); as filed, or the quarter derived from filed year-to-date totals. (2026-11-24)
- BHF (Brighthouse Financial, Inc.) Q2 2020: -922,000,000 — **real**: Insurer / guarantor: revenue includes investment and hedging losses (e.g. Q1 2020); as filed, or the quarter derived from filed year-to-date totals. (2026-11-24)
- BHF (Brighthouse Financial, Inc.) Q4 2022: -127,000,000 — **real**: Insurer / guarantor: revenue includes investment and hedging losses (e.g. Q1 2020); as filed, or the quarter derived from filed year-to-date totals. (2026-11-24)
- BMRC (Bank of Marin Bancorp) Q4 2025: -36,867,000 — **real**: Bank: revenue is net interest income plus noninterest income, negative in the quarter it sold securities at a large loss (balance-sheet repositioning); matches the filed lines. (2026-11-24)
- BX (Blackstone Inc.) Q1 2020: -3,075,964,000 — **real**: Asset manager / holding company: revenue includes investment losses and carried-interest reversals; as filed or derived from filed totals. (2026-11-24)
- CAPS (Capstone Holding Corp.) FY 2018: -2,000,000 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- CFFN (Capitol Federal Financial, Inc.) FY 2023: -18,183,000 — **real**: Bank: revenue is net interest income plus noninterest income, negative in the quarter it sold securities at a large loss (balance-sheet repositioning); matches the filed lines. (2026-11-24)
- CG (Carlyle Group Inc.) Q1 2020: -745,700,000 — **real**: Asset manager / holding company: revenue includes investment losses and carried-interest reversals; as filed or derived from filed totals. (2026-11-24)
- CHMI (Cherry Hill Mortgage Investment Corp) FY 2019: -47,275,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- CHMI (Cherry Hill Mortgage Investment Corp) FY 2020: -56,471,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- CHMI (Cherry Hill Mortgage Investment Corp) FY 2023: -21,202,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- CHMI (Cherry Hill Mortgage Investment Corp) Q4 2018: -39,336,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- CHMI (Cherry Hill Mortgage Investment Corp) Q1 2019: -23,331,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- CHMI (Cherry Hill Mortgage Investment Corp) Q2 2019: -28,458,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- CHMI (Cherry Hill Mortgage Investment Corp) Q3 2019: -5,358,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- CHMI (Cherry Hill Mortgage Investment Corp) Q1 2020: -55,946,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- CHMI (Cherry Hill Mortgage Investment Corp) Q2 2020: -12,352,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- CHMI (Cherry Hill Mortgage Investment Corp) Q2 2021: -9,611,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- CHMI (Cherry Hill Mortgage Investment Corp) Q3 2021: -110,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- CHMI (Cherry Hill Mortgage Investment Corp) Q2 2022: -10,928,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- CHMI (Cherry Hill Mortgage Investment Corp) Q4 2022: -31,141,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- CHMI (Cherry Hill Mortgage Investment Corp) Q1 2023: -16,738,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- CHMI (Cherry Hill Mortgage Investment Corp) Q3 2024: -7,077,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- CHMI (Cherry Hill Mortgage Investment Corp) Q1 2025: -3,050,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- CINF (Cincinnati Financial Corp) Q1 2020: -99,000,000 — **real**: Insurer / guarantor: revenue includes investment and hedging losses (e.g. Q1 2020); as filed, or the quarter derived from filed year-to-date totals. (2026-11-24)
- CLST (Catalyst Bancorp, Inc.) Q1 2024: -3,070,000 — **real**: Bank: revenue is net interest income plus noninterest income, negative in the quarter it sold securities at a large loss (balance-sheet repositioning); matches the filed lines. (2026-11-24)
- CNX (CNX Resources Corp) Q2 2021: -127,210,000 — **real**: Energy producer / royalty trust: revenue includes derivative (hedging) losses or negative royalty adjustments; as filed. (2026-11-24)
- CNX (CNX Resources Corp) Q3 2021: -880,261,000 — **real**: Energy producer / royalty trust: revenue includes derivative (hedging) losses or negative royalty adjustments; as filed. (2026-11-24)
- CNX (CNX Resources Corp) Q1 2022: -913,098,000 — **real**: Energy producer / royalty trust: revenue includes derivative (hedging) losses or negative royalty adjustments; as filed. (2026-11-24)
- COHN (Cohen & Co Inc.) Q1 2022: -682,000 — **real**: Asset manager / holding company: revenue includes investment losses and carried-interest reversals; as filed or derived from filed totals. (2026-11-24)
- CSCIF (COSCIENS Biopharma Inc.) Q2 2022: -222,000 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- CYTK (Cytokinetics Inc) Q4 2017: -18,000 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- DYNR (Dynaresource, Inc.) Q2 2020: -3,409 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- EFC (Ellington Financial Inc.) Q1 2020: -112,178,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- EFC (Ellington Financial Inc.) Q2 2022: -32,909,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- EQH (Equitable Holdings, Inc.) Q2 2020: -2,550,000,000 — **real**: Insurer / guarantor: revenue includes investment and hedging losses (e.g. Q1 2020); as filed, or the quarter derived from filed year-to-date totals. (2026-11-24)
- ETON (Eton Pharmaceuticals, Inc.) Q3 2020: -161,000 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- FGC (FG Communities Holdings Inc.) FY 2020: -17,156,000 — **real**: Asset manager / holding company: revenue includes investment losses and carried-interest reversals; as filed or derived from filed totals. (2026-11-24)
- FGC (FG Communities Holdings Inc.) Q1 2020: -8,677,000 — **real**: Asset manager / holding company: revenue includes investment losses and carried-interest reversals; as filed or derived from filed totals. (2026-11-24)
- FMCC (Federal Home Loan Mortgage Corp) Q3 2015: -98,000,000 — **real**: Insurer / guarantor: revenue includes investment and hedging losses (e.g. Q1 2020); as filed, or the quarter derived from filed year-to-date totals. (2026-11-24)
- FMCC (Federal Home Loan Mortgage Corp) Q1 2016: -18,000,000 — **real**: Insurer / guarantor: revenue includes investment and hedging losses (e.g. Q1 2020); as filed, or the quarter derived from filed year-to-date totals. (2026-11-24)
- FOA (Finance of America Companies Inc.) Q2 2022: -21,174,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- FOA (Finance of America Companies Inc.) Q3 2022: -37,547,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- FOA (Finance of America Companies Inc.) Q2 2023: -111,897,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- FOA (Finance of America Companies Inc.) Q3 2023: -70,440,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- FOA (Finance of America Companies Inc.) Q3 2026: -57,948,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- FRHC (Freedom Holding Corp.) Q4 2017: -2,159,000 — **real**: Asset manager / holding company: revenue includes investment losses and carried-interest reversals; as filed or derived from filed totals. (2026-11-24)
- GPOR (Gulfport Energy Corp) Q2 2016: -28,158,000 — **real**: Energy producer / royalty trust: revenue includes derivative (hedging) losses or negative royalty adjustments; as filed. (2026-11-24)
- GPOR (Gulfport Energy Corp) Q3 2021: -242,528,000 — **real**: Energy producer / royalty trust: revenue includes derivative (hedging) losses or negative royalty adjustments; as filed. (2026-11-24)
- GPOR (Gulfport Energy Corp) Q1 2022: -307,816,000 — **real**: Energy producer / royalty trust: revenue includes derivative (hedging) losses or negative royalty adjustments; as filed. (2026-11-24)
- GPUS (Hyperscale Data, Inc.) Q3 2021: -30,794,000 — **real**: Asset manager / holding company: revenue includes investment losses and carried-interest reversals; as filed or derived from filed totals. (2026-11-24)
- HBNC (Horizon Bancorp Inc /In/) FY 2025: -26,966,000 — **real**: Bank: revenue is net interest income plus noninterest income, negative in the quarter it sold securities at a large loss (balance-sheet repositioning); matches the filed lines. (2026-11-24)
- HBNC (Horizon Bancorp Inc /In/) Q3 2025: -236,948,000 — **real**: Bank: revenue is net interest income plus noninterest income, negative in the quarter it sold securities at a large loss (balance-sheet repositioning); matches the filed lines. (2026-11-24)
- IEP (Icahn Enterprises L.P.) Q1 2020: -60,000,000 — **real**: Asset manager / holding company: revenue includes investment losses and carried-interest reversals; as filed or derived from filed totals. (2026-11-24)
- INBS (Intelligent Bio Solutions Inc.) Q4 2019: -798 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- INBS (Intelligent Bio Solutions Inc.) Q1 2020: -1,533 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- JMSB (John Marshall Bancorp, Inc.) Q3 2023: -4,836,000 — **real**: Bank: revenue is net interest income plus noninterest income, negative in the quarter it sold securities at a large loss (balance-sheet repositioning); matches the filed lines. (2026-11-24)
- JXN (Jackson Financial Inc.) Q2 2020: -2,332,900,000 — **real**: Insurer / guarantor: revenue includes investment and hedging losses (e.g. Q1 2020); as filed, or the quarter derived from filed year-to-date totals. (2026-11-24)
- JXN (Jackson Financial Inc.) Q4 2022: -2,014,000,000 — **real**: Insurer / guarantor: revenue includes investment and hedging losses (e.g. Q1 2020); as filed, or the quarter derived from filed year-to-date totals. (2026-11-24)
- JXN (Jackson Financial Inc.) Q1 2023: -764,000,000 — **real**: Insurer / guarantor: revenue includes investment and hedging losses (e.g. Q1 2020); as filed, or the quarter derived from filed year-to-date totals. (2026-11-24)
- JXN (Jackson Financial Inc.) Q1 2024: -322,000,000 — **real**: Insurer / guarantor: revenue includes investment and hedging losses (e.g. Q1 2020); as filed, or the quarter derived from filed year-to-date totals. (2026-11-24)
- JXN (Jackson Financial Inc.) Q2 2025: -471,000,000 — **real**: Insurer / guarantor: revenue includes investment and hedging losses (e.g. Q1 2020); as filed, or the quarter derived from filed year-to-date totals. (2026-11-24)
- KKR (KKR & Co. Inc.) Q4 2018: -178,056,000 — **real**: Asset manager / holding company: revenue includes investment losses and carried-interest reversals; as filed or derived from filed totals. (2026-11-24)
- KYNB (Kyntra Bio, Inc.) Q2 2026: -1,474,000 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- MBI (Mbia Inc) Q1 2020: -6,000,000 — **real**: Insurer / guarantor: revenue includes investment and hedging losses (e.g. Q1 2020); as filed, or the quarter derived from filed year-to-date totals. (2026-11-24)
- MBI (Mbia Inc) Q2 2024: -37,000,000 — **real**: Insurer / guarantor: revenue includes investment and hedging losses (e.g. Q1 2020); as filed, or the quarter derived from filed year-to-date totals. (2026-11-24)
- MBIO (Mustang Bio, Inc.) Q4 2018: -50,000 — **real**: The fourth quarter is the year less its first three: the year's revenue is $0, so the first quarter's $50,000 was reversed by year end. (2026-11-29)
- MCRB (Seres Therapeutics, Inc.) Q1 2023: -522,000 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- MSB (Mesabi Trust) Q2 2022: -4,366,811 — **real**: Energy producer / royalty trust: revenue includes derivative (hedging) losses or negative royalty adjustments; as filed. (2026-11-24)
- MSB (Mesabi Trust) Q4 2022: -2,172,144 — **real**: Energy producer / royalty trust: revenue includes derivative (hedging) losses or negative royalty adjustments; as filed. (2026-11-24)
- MSGK (MSG Knickerbockers Corp.) Q2 2020: -6,960,000 — **real**: Q2 2020: games cancelled (COVID-19), ticket and sponsorship refunds exceeded revenue; as filed. (2026-11-24)
- NBP (NovaBridge Biosciences) FY 2022: -1,551,000 — **source**: As tagged in its 10-K (collaboration revenue reversed that year); not yet checked further. (2026-11-29)
- NGTF (NightFood Holdings, Inc.) Q1 2016: -1,781 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- NOG (Northern Oil & Gas, Inc.) Q1 2019: -6,934,000 — **real**: Energy producer / royalty trust: revenue includes derivative (hedging) losses or negative royalty adjustments; as filed. (2026-11-24)
- ORMP (Oramed Pharmaceuticals Inc.) Q2 2016: -163,000 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- OSG (Octave Specialty Group Inc) Q1 2020: -70,000,000 — **real**: Insurer / guarantor: revenue includes investment and hedging losses (e.g. Q1 2020); as filed, or the quarter derived from filed year-to-date totals. (2026-11-24)
- PAYS (Paysign, Inc.) Q3 2020: -152,541 — **real**: Q3 2020: the 10-Q's nine-month revenue ($16.87M) is below the half-year's ($17.02M) after a revenue reversal; as filed. (2026-11-24)
- PLUG (Plug Power Inc) FY 2020: -93,237,000 — **real**: 2020: $399.7M of warrant charges to Amazon and Walmart were recorded against revenue (restated 10-K/A); as filed. (2026-11-24)
- PMT (PennyMac Mortgage Investment Trust) Q1 2020: -506,517,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- PTN (Palatin Technologies Inc) FY 2021: -188,597 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- PTN (Palatin Technologies Inc) Q3 2020: -288,560 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- PTN (Palatin Technologies Inc) Q4 2020: -163,971 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- PZG (Paramount Gold Nevada Corp.) Q2 2017: -2,928 — **source**: A $2,928 negative quarter as tagged; not yet checked why. (2026-11-29)
- QNBC (Qnb Corp.) Q3 2026: -5,790,000 — **real**: Bank: revenue is net interest income plus noninterest income, negative in the quarter it sold securities at a large loss (balance-sheet repositioning); matches the filed lines. (2026-11-24)
- RBKB (Rhinebeck Bancorp, Inc.) Q3 2024: -329,000 — **real**: Bank: revenue is net interest income plus noninterest income, negative in the quarter it sold securities at a large loss (balance-sheet repositioning); matches the filed lines. (2026-11-24)
- RC (Ready Capital Corp) Q1 2024: -54,079,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- RC (Ready Capital Corp) Q2 2024: -31,441,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- RC (Ready Capital Corp) Q2 2025: -9,773,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- RC (Ready Capital Corp) Q1 2026: -63,121,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- RC (Ready Capital Corp) Q2 2026: -13,837,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- RCL (Royal Caribbean Cruises Ltd) Q3 2020: -33,688,000 — **real**: Q3 2020: cruises suspended; the 10-Q's nine-month revenue ($2,174.7M) is below the half-year's ($2,208.4M), so the quarter is -$33.7M as filed. (2026-11-24)
- RPT (Rithm Property Trust Inc.) FY 2023: -17,074,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- RPT (Rithm Property Trust Inc.) FY 2024: -55,488,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- RPT (Rithm Property Trust Inc.) Q2 2023: -2,414,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- RPT (Rithm Property Trust Inc.) Q1 2024: -49,381,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- RPT (Rithm Property Trust Inc.) Q2 2024: -8,958,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- RPT (Rithm Property Trust Inc.) Q3 2024: -2,783,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- RWT (Redwood Trust Inc) FY 2020: -351,443,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- RWT (Redwood Trust Inc) FY 2022: -7,225,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- RWT (Redwood Trust Inc) Q1 2020: -841,544,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- RWT (Redwood Trust Inc) Q2 2022: -70,495,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- RWT (Redwood Trust Inc) Q3 2022: -2,200,000 — **real**: Mortgage REIT / lender: revenue includes fair-value losses on loans and securities; as filed, or net interest income plus other income for the quarter. (2026-11-24)
- SFNC (Simmons First National Corp) Q3 2025: -569,526,000 — **real**: Bank: revenue is net interest income plus noninterest income, negative in the quarter it sold securities at a large loss (balance-sheet repositioning); matches the filed lines. (2026-11-24)
- SLDP (Solid Power, Inc.) Q2 2026: -268,000 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- STCB (Starco Brands, Inc.) Q3 2015: -115,335 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- STEP (StepStone Group Inc.) FY 2023: -67,574,000 — **real**: Asset manager / holding company: revenue includes investment losses and carried-interest reversals; as filed or derived from filed totals. (2026-11-24)
- STEP (StepStone Group Inc.) Q2 2020: -61,413,000 — **real**: Asset manager / holding company: revenue includes investment losses and carried-interest reversals; as filed or derived from filed totals. (2026-11-24)
- STEP (StepStone Group Inc.) Q2 2022: -77,218,000 — **real**: Asset manager / holding company: revenue includes investment losses and carried-interest reversals; as filed or derived from filed totals. (2026-11-24)
- STEP (StepStone Group Inc.) Q3 2022: -158,495,000 — **real**: Asset manager / holding company: revenue includes investment losses and carried-interest reversals; as filed or derived from filed totals. (2026-11-24)
- STEP (StepStone Group Inc.) Q4 2022: -4,235,000 — **real**: Asset manager / holding company: revenue includes investment losses and carried-interest reversals; as filed or derived from filed totals. (2026-11-24)
- STEP (StepStone Group Inc.) Q4 2023: -14,612,000 — **real**: Asset manager / holding company: revenue includes investment losses and carried-interest reversals; as filed or derived from filed totals. (2026-11-24)
- STKE (SOL Strategies Inc.) Q4 2025: -4,116,831 — **real**: Asset manager / holding company: revenue includes investment losses and carried-interest reversals; as filed or derived from filed totals. (2026-11-24)
- STOK (Stoke Therapeutics, Inc.) Q2 2023: -2,481,000 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- STTK (Shattuck Labs, Inc.) Q2 2021: -4,231,000 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- TCBS (Texas Community Bancshares, Inc.) Q1 2024: -599,000 — **real**: Bank: revenue is net interest income plus noninterest income, negative in the quarter it sold securities at a large loss (balance-sheet repositioning); matches the filed lines. (2026-11-24)
- TFC (Truist Financial Corp) Q2 2024: -1,685,000,000 — **real**: Bank: revenue is net interest income plus noninterest income, negative in the quarter it sold securities at a large loss (balance-sheet repositioning); matches the filed lines. (2026-11-24)
- TNGX (Tango Therapeutics, Inc.) Q3 2020: -11,261,000 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- TRMK (Trustmark Corp) Q2 2024: -257,000 — **real**: Bank: revenue is net interest income plus noninterest income, negative in the quarter it sold securities at a large loss (balance-sheet repositioning); matches the filed lines. (2026-11-24)
- TXMD (TherapeuticsMD, Inc.) Q3 2023: -53,000 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- UCB (United Community Banks Inc) Q3 2026: -11,966,000 — **real**: Bank: revenue is net interest income plus noninterest income, negative in the quarter it sold securities at a large loss (balance-sheet repositioning); matches the filed lines. (2026-11-24)
- UTGN (Utg Inc) Q1 2020: -12,945,394 — **real**: Insurer / guarantor: revenue includes investment and hedging losses (e.g. Q1 2020); as filed, or the quarter derived from filed year-to-date totals. (2026-11-24)
- UTGN (Utg Inc) Q3 2021: -5,457,999 — **real**: Insurer / guarantor: revenue includes investment and hedging losses (e.g. Q1 2020); as filed, or the quarter derived from filed year-to-date totals. (2026-11-24)
- UTGN (Utg Inc) Q1 2023: -3,035,054 — **real**: Insurer / guarantor: revenue includes investment and hedging losses (e.g. Q1 2020); as filed, or the quarter derived from filed year-to-date totals. (2026-11-24)
- VIR (Vir Biotechnology, Inc.) Q2 2022: -40,629,000 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- VIR (Vir Biotechnology, Inc.) Q1 2026: -29,000 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- VIR (Vir Biotechnology, Inc.) Q3 2026: -188,000 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- VRCA (Verrica Pharmaceuticals Inc.) Q3 2024: -1,781,000 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- VTGN (Vistagen Therapeutics, Inc.) FY 2023: -227,000 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- VTGN (Vistagen Therapeutics, Inc.) Q3 2022: -893,000 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- WKHS (Workhorse Group Inc.) FY 2021: -851,922 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- WKHS (Workhorse Group Inc.) Q3 2021: -576,602 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- WTM (White Mountains Insurance Group Ltd) Q4 2016: -5,500,000 — **real**: Insurer / guarantor: revenue includes investment and hedging losses (e.g. Q1 2020); as filed, or the quarter derived from filed year-to-date totals. (2026-11-24)
- XCUR (Exicure, Inc.) FY 2021: -483,000 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)
- XCUR (Exicure, Inc.) Q3 2021: -3,677,000 — **real**: Small reversal of previously recognised revenue (collaboration, licence or returns) in that period; as filed or derived from the filed year-to-date and annual totals. (2026-11-24)

### Financials · Profit far bigger than revenue (52)

- ABTC (American Bitcoin Corp.) FY 2024: revenue 71.5M, net income 428.9M — **real**: 2024: profit includes fair-value gains on digital assets; as filed. Revenue is the reported top line. (2026-11-24)
- ACTG (Acacia Research Corp) FY 2020: revenue 29.8M, net income 109.2M — **real**: 2020: gains on its equity stakes (Arix Bioscience, Veritone) and investment income. Revenue is the reported top line. (2026-11-24)
- AGIO (Agios Pharmaceuticals, Inc.) FY 2024: revenue 36.5M, net income 673.7M — **real**: 2024: $905M from selling its vorasidenib royalty to Royalty Pharma, booked as a gain. Revenue is the reported top line. (2026-11-24)
- AIV (Apartment Investment & Management Co) FY 2025: revenue 138.5M, net income 547.2M — **real**: 2025: gains on property sales. Revenue is the reported top line. (2026-11-24)
- ALB.MC (Corporacion Financiera Alba, S.A.) FY 2023: revenue 50.7M, net income 234.0M — **real**: Investment company: profit is mainly gains and income from its holdings. Revenue is the reported top line. (2026-11-24)
- ALB.MC (Corporacion Financiera Alba, S.A.) FY 2024: revenue 15.1M, net income 94.1M — **real**: Investment company: profit is mainly gains and income from its holdings. Revenue is the reported top line. (2026-11-24)
- APYX (Apyx Medical Corp) FY 2018: revenue 16.7M, net income 62.7M — **real**: 2018: sale of its core surgical business to Symmetry Surgical (discontinued operations). Revenue is the reported top line. (2026-11-24)
- ARL (American Realty Investors Inc) FY 2022: revenue 37.5M, net income 373.3M — **real**: 2022: gain on selling its share of the VAA apartment joint venture. Revenue is the reported top line. (2026-11-24)
- AZTA (Azenta, Inc.) FY 2022: revenue 555.5M, net income 2.13bn — **real**: 2022: $3bn sale of its semiconductor automation business (discontinued operations). Revenue is the reported top line. (2026-11-24)
- BLEE.PA (Bleecker) FY 2021: revenue 21.8M, net income 77.4M — **real**: 2021: property revaluation gains; revenue is rents. Revenue is the reported top line. (2026-11-24)
- CHRS (Coherus Oncology, Inc.) FY 2025: revenue 42.2M, net income 168.0M — **real**: 2025: gains on selling Udenyca and other products (discontinued operations). Revenue is the reported top line. (2026-11-24)
- CNCJOB.ST (Concejo AB (publ)) FY 2020: revenue 255.7M, net income 1.34bn — **real**: 2020: profit includes gains on holdings; as filed (not yet checked against the annual report text). Revenue is the reported top line. (2026-11-24)
- CNE.L (Capricorn Energy plc) FY 2021: revenue 57.1M, net income 894.5M — **real**: 2021: refund of Indian tax (about $1.06bn) under the retrospective-tax settlement. Revenue is the reported top line. (2026-11-24)
- CREI.L (Custodian Property Income REIT plc) FY 2022: revenue 39.9M, net income 122.3M — **real**: 2022: property revaluation gains (financial year to March 2022). Revenue is the reported top line. (2026-11-24)
- CRON (Cronos Group Inc.) FY 2019: revenue 23.8M, net income 1.17bn — **real**: 2019: fair-value gain on the Altria derivative liabilities. Revenue is the reported top line. (2026-11-24)
- EAST.ST (Eastnine Ab (Publ)) FY 2021: revenue 21.5M, net income 72.3M — **real**: 2021–22: property revaluation gains. Revenue is the reported top line. (2026-11-24)
- EAST.ST (Eastnine Ab (Publ)) FY 2022: revenue 30.3M, net income 108.6M — **real**: 2021–22: property revaluation gains. Revenue is the reported top line. (2026-11-24)
- ELUT (Elutia Inc.) FY 2025: revenue 12.3M, net income 53.4M — **real**: 2025: gain on selling its BioEnvelope business. Revenue is the reported top line. (2026-11-24)
- EZE.MC (Grupo Ezentis SA) FY 2023: revenue 17.3M, net income 194.1M — **real**: 2023: gain on restructuring its debt. Revenue is the reported top line. (2026-11-24)
- FRPH (Frp Holdings, Inc.) FY 2018: revenue 22.0M, net income 124.5M — **real**: 2018: gain on selling its warehouse portfolio to Blackstone. Revenue is the reported top line. (2026-11-24)
- GAIA (Gaia, Inc) FY 2016: revenue 17.2M, net income 87.1M — **real**: 2016: gain on selling its Gaiam brand business (discontinued operations). Revenue is the reported top line. (2026-11-24)
- GIMB.BR (Gimv) FY 2021: revenue 20.3M, net income 205.7M — **real**: Investment company: profit is mainly gains on its portfolio. Revenue is the reported top line. (2026-11-24)
- GIMB.BR (Gimv) FY 2022: revenue 26.3M, net income 174.3M — **real**: Investment company: profit is mainly gains on its portfolio. Revenue is the reported top line. (2026-11-24)
- GIMB.BR (Gimv) FY 2024: revenue 33.9M, net income 217.1M — **real**: Investment company: profit is mainly gains on its portfolio. Revenue is the reported top line. (2026-11-24)
- GIMB.BR (Gimv) FY 2025: revenue 33.6M, net income 219.0M — **real**: Investment company: profit is mainly gains on its portfolio. Revenue is the reported top line. (2026-11-24)
- HEBAB.ST (Heba Fastighets Aktiebolag) FY 2021: revenue 449.6M, net income 1.48bn — **real**: 2021: property revaluation gains. Revenue is the reported top line. (2026-11-24)
- ILLR (Triller Group Inc.) FY 2021: revenue 11.5M, net income 96.5M — **real**: 2021: profit includes large non-operating fair-value gains; as filed (not yet checked against the 10-K text). Revenue is the reported top line. (2026-11-24)
- INVEB.ST (Investor Aktiebolag) FY 2021: revenue 40.74bn, net income 228.07bn — **real**: 2021: investment company: gains on its listed holdings. Revenue is the reported top line. (2026-11-24)
- IVL1L.VS (Akcinė bendrovė "Invalda INVL") FY 2024: revenue 14.1M, net income 44.4M — **real**: 2024: investment company: gains on its holdings. Revenue is the reported top line. (2026-11-24)
- JOMA.ST (John Mattson Fastighetsföretagen AB (publ)) FY 2021: revenue 407.9M, net income 1.33bn — **real**: 2021: property revaluation gains. Revenue is the reported top line. (2026-11-24)
- LGND (Ligand Pharmaceuticals Inc) FY 2019: revenue 120.3M, net income 629.3M — **real**: 2019: gain on selling its Promacta royalty to Novartis. Revenue is the reported top line. (2026-11-24)
- LMP.L (LondonMetric Property) FY 2022: revenue 133.2M, net income 734.5M — **real**: 2022: property revaluation gains. Revenue is the reported top line. (2026-11-24)
- MONT.BR (Montea) FY 2021: revenue 75.6M, net income 227.7M — **real**: 2021: property revaluation gains. Revenue is the reported top line. (2026-11-24)
- NCMI (National CineMedia, Inc.) FY 2023: revenue 165.2M, net income 705.2M — **real**: 2023: gain on deconsolidating National CineMedia LLC in its bankruptcy. Revenue is the reported top line. (2026-11-24)
- NOG.L (Nostrum Oil & Gas plc) FY 2023: revenue 119.6M, net income 831.7M — **real**: 2023: gain on restructuring its bonds. Revenue is the reported top line. (2026-11-24)
- ORCL.LU (Cpi Fim SA) FY 2021: revenue 67.6M, net income 294.1M — **real**: 2021–22: property company, profit includes revaluation and disposal gains; as filed. Revenue is the reported top line. (2026-11-24)
- ORCL.LU (Cpi Fim SA) FY 2022: revenue 46.4M, net income 147.2M — **real**: 2021–22: property company, profit includes revaluation and disposal gains; as filed. Revenue is the reported top line. (2026-11-24)
- OSG (Octave Specialty Group Inc) FY 2022: revenue 53.6M, net income 522.1M — **real**: 2022 (as Ambac): profit includes its Bank of America litigation settlement; as filed. Revenue is the reported top line. (2026-11-24)
- PRS.OL (Prosafe SE) FY 2021: revenue 141.1M, net income 927.9M — **real**: 2021: gain on its debt restructuring. Revenue is the reported top line. (2026-11-24)
- RF.PA (Eurazeo) FY 2023: revenue 343.7M, net income 1.82bn — **real**: 2023: investment company, profit includes portfolio gains; as filed. Revenue is the reported top line. (2026-11-24)
- SAFX (XCF Global, Inc.) FY 2025: revenue 20.8M, net income 74.0M — **real**: 2025: profit includes non-operating gains around its business combination; as filed (not yet checked against the 10-K text). Revenue is the reported top line. (2026-11-24)
- SAGAB.ST (AB Sagax) FY 2021: revenue 3.10bn, net income 9.81bn — **real**: 2021: property revaluation gains. Revenue is the reported top line. (2026-11-24)
- SENS (Senseonics Holdings, Inc.) FY 2022: revenue 16.4M, net income 142.1M — **real**: 2022: fair-value gains on convertible notes and derivative liabilities. Revenue is the reported top line. (2026-11-24)
- SGRO.L (Segro) FY 2020: revenue 432.0M, net income 1.43bn — **real**: 2020–21: property revaluation gains. Revenue is the reported top line. (2026-11-24)
- SGRO.L (Segro) FY 2021: revenue 546.0M, net income 4.06bn — **real**: 2020–21: property revaluation gains. Revenue is the reported top line. (2026-11-24)
- SHEN (Shenandoah Telecommunications Co/Va/) FY 2021: revenue 245.2M, net income 998.8M — **real**: 2021: gain on selling its wireless business to T-Mobile. Revenue is the reported top line. (2026-11-24)
- SOF.BR (Sofina) FY 2024: revenue 22.9M, net income 1.36bn — **real**: Investment company: profit is mainly gains on its portfolio. Revenue is the reported top line. (2026-11-24)
- SOF.BR (Sofina) FY 2025: revenue 17.9M, net income 113.0M — **real**: Investment company: profit is mainly gains on its portfolio. Revenue is the reported top line. (2026-11-24)
- TCI (Transcontinental Realty Investors Inc) FY 2022: revenue 36.7M, net income 468.3M — **real**: 2022: gain on selling its share of the VAA apartment joint venture. Revenue is the reported top line. (2026-11-24)
- TOBII.ST (Tobii AB) FY 2021: revenue 616.0M, net income 3.15bn — **real**: 2021: gain on distributing Tobii Dynavox to shareholders. Revenue is the reported top line. (2026-11-24)
- WDP.BR (Warehouses De Pauw) FY 2021: revenue 255.1M, net income 982.3M — **real**: 2021: property revaluation gains. Revenue is the reported top line. (2026-11-24)
- WITH.HE (WithSecure Oyj) FY 2022: revenue 134.7M, net income 430.3M — **real**: 2022: gain on demerging F-Secure's consumer business. Revenue is the reported top line. (2026-11-24)

### Financials · Revenue jumps 10× in a year (255)

- AAWH (Ascend Wellness Holdings, Inc.): FY 2019 12.0M → FY 2020 143.7M — **real**: Revenue rose with acquisitions and expansion; as filed (not yet checked against the filing text). (2026-11-24)
- ABCL (AbCellera Biologics Inc.): FY 2019 11.6M → FY 2020 233.2M — **real**: Covid-19 product or testing revenue rose and fell; as filed. (2026-11-24)
- ABCL (AbCellera Biologics Inc.): FY 2022 485.4M → FY 2023 38.0M — **real**: Covid-19 product or testing revenue rose and fell; as filed. (2026-11-24)
- ACTG (Acacia Research Corp): FY 2018 131.5M → FY 2019 11.2M — **real**: Patent licensing revenue is lumpy (large 2018 settlements); as filed. (2026-11-24)
- AD (Array Digital Infrastructure, Inc.): FY 2022 4.17bn → FY 2023 100.5M — **real**: The revenue measure changed between the years (restatement, discontinued operations or a new accounting standard); each year is as its latest report states it. (2026-11-24)
- AHR (American Healthcare REIT, Inc.): FY 2016 3.2M → FY 2017 33.3M — **real**: Predecessor figures: the 2018 year is a smaller predecessor's before the mergers that formed the company; as filed (not yet checked against the 10-K text). (2026-11-24)
- AHR (American Healthcare REIT, Inc.): FY 2018 84.5M → FY 2019 1.10bn — **real**: Predecessor figures: the 2018 year is a smaller predecessor's before the mergers that formed the company; as filed (not yet checked against the 10-K text). (2026-11-24)
- AICL.KA (Adamjee Insurance Company Limited): FY 2022 16.98bn → FY 2023 1.63bn — **source**: Pakistan stays at September's data; not yet checked (probably an insurer's revenue measure changing with IFRS 17). (2026-11-29)
- AIFF (Firefly Neuroscience, Inc.): FY 2022 12.0M → FY 2023 498,000 — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- AKBA (Akebia Therapeutics, Inc.): FY 2016 1.5M → FY 2017 181.2M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- ALLO (Allogene Therapeutics, Inc.): FY 2021 114.1M → FY 2022 156,000 — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- AMLX (Amylyx Pharmaceuticals, Inc.): FY 2021 285,000 → FY 2022 22.2M — **real**: Product launch or first full year of sales; as filed. (2026-11-24)
- AMLX (Amylyx Pharmaceuticals, Inc.): FY 2022 22.2M → FY 2023 380.8M — **real**: Product launch or first full year of sales; as filed. (2026-11-24)
- ANNA (AleAnna, Inc.): FY 2024 1.4M → FY 2025 25.0M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- ARCT (Arcturus Therapeutics Holdings Inc.): FY 2021 12.4M → FY 2022 206.0M — **real**: Collaboration, licence or milestone revenue is lumpy: a large one-off payment in one year; as filed. (2026-11-24)
- ARDX (Ardelyx, Inc.): FY 2017 42.0M → FY 2018 2.6M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- AREC (American Resources Corp): FY 2019 24.5M → FY 2020 1.1M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- AREC (American Resources Corp): FY 2023 11.8M → FY 2024 34,070 — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- ARQT (Arcutis Biotherapeutics, Inc.): FY 2022 3.7M → FY 2023 59.6M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- ARTV (Artiva Biotherapeutics, Inc.): FY 2023 33.5M → FY 2024 251,000 — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- ARWR (Arrowhead Pharmaceuticals, Inc.): FY 2018 16.1M → FY 2019 168.8M — **real**: Collaboration, licence or milestone revenue is lumpy: a large one-off payment in one year; as filed. (2026-11-24)
- ARWR (Arrowhead Pharmaceuticals, Inc.): FY 2023 240.7M → FY 2024 3.6M — **real**: Collaboration, licence or milestone revenue is lumpy: a large one-off payment in one year; as filed. (2026-11-24)
- ARWR (Arrowhead Pharmaceuticals, Inc.): FY 2024 3.6M → FY 2025 829.4M — **real**: Collaboration, licence or milestone revenue is lumpy: a large one-off payment in one year; as filed. (2026-11-24)
- ASMB (Assembly Biosciences, Inc.): FY 2020 79.1M → FY 2021 6.3M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- ASTS (AST SpaceMobile, Inc.): FY 2024 4.4M → FY 2025 70.9M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- ATRA (Atara Biotherapeutics, Inc.): FY 2023 8.6M → FY 2024 128.9M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- ATYR (aTYR PHARMA INC): FY 2019 422,000 → FY 2020 10.5M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- ATYR (aTYR PHARMA INC): FY 2022 10.4M → FY 2023 353,000 — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- AUPH (Aurinia Pharmaceuticals Inc.): FY 2019 318,000 → FY 2020 50.1M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- AVTX (Avalo Therapeutics, Inc.): FY 2016 1.2M → FY 2017 27.8M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- AXIL (Axil Brands, Inc.): FY 2022 2.3M → FY 2023 23.5M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- AZIO (Azio AI Holdings, Inc.): FY 2019 12.6M → FY 2020 88,735 — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- BANI.BR (Banimmo): FY 2020 3.3M → FY 2021 81.1M — **real**: Property sales in 2021; each year as its reports give it. (2026-11-29)
- BBIO (BridgeBio Pharma, Inc.): FY 2023 9.3M → FY 2024 221.9M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- BEAM (Beam Therapeutics Inc.): FY 2020 24,000 → FY 2021 51.8M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- BEVER.AS (N.V. Bever Holding): FY 2020 3.3M → FY 2021 55.2M — **real**: A shell whose 2021 revenue came with a one-off profit; each year as its reports give it. (2026-11-29)
- BINV.ST (BioInvent International Aktiebolag): FY 2021 19.4M → FY 2022 326.1M — **real**: Licence and milestone revenue in 2022; each year as its reports give it. (2026-11-29)
- BKKT (Bakkt, Inc.): FY 2022 1.7M → FY 2023 727.0M — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- BMNR (Bitmine Immersion Technologies, Inc.): FY 2025 6.1M → FY 2026 124.8M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- BNTC (Benitec Biopharma Inc.): FY 2019 12.2M → FY 2020 102,000 — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- BYRN (Byrna Technologies Inc.): FY 2019 924,419 → FY 2020 16.6M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- BZAI (Blaize Holdings, Inc.): FY 2024 1.6M → FY 2025 38.6M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- CANG (Cango Inc.): FY 2023 1.70bn → FY 2024 89.9M — **real**: The revenue measure changed between the years (restatement, discontinued operations or a new accounting standard); each year is as its latest report states it. (car business sold; bitcoin mining from late 2024) (2026-11-24)
- CBUS (Cibus, Inc.): FY 2021 26.0M → FY 2022 157,000 — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- CHRS (Coherus Oncology, Inc.): FY 2016 190.1M → FY 2017 1.6M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- CHRS (Coherus Oncology, Inc.): FY 2022 211.0M → FY 2023 1.2M — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- CHRS (Coherus Oncology, Inc.): FY 2023 1.2M → FY 2024 26.4M — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- CIFR (Cipher Digital Inc.): FY 2022 3.0M → FY 2023 126.8M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- CIRC (Circle8 Group Inc): FY 2022 78,659 → FY 2023 401.4M — **real**: The 2023 figure follows a reverse merger into the listed shell; both are as the company's 10-Ks tag them. Not yet checked beyond that. (2026-11-29)
- CNTB (Connect Biopharma Holdings Ltd): FY 2024 26.0M → FY 2025 64,000 — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- CODX (Co-Diagnostics, Inc.): FY 2019 214,974 → FY 2020 74.6M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- COLL (Collegium Pharmaceutical, Inc): FY 2016 1.7M → FY 2017 28.5M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- CSCIF (COSCIENS Biopharma Inc.): FY 2017 923,000 → FY 2018 26.9M — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- CSCIF (COSCIENS Biopharma Inc.): FY 2018 26.9M → FY 2019 532,000 — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- CSN.L (Chesnara): FY 2021 1.51bn → FY 2022 33.9M — **real**: The revenue measure changed between the years (restatement, discontinued operations or a new accounting standard); each year is as its latest report states it. (IFRS 17 from 2022) (2026-11-24)
- CTNT (Cheetah Net Supply Chain Service Inc.): FY 2023 38.3M → FY 2024 455,805 — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- CUE (Cue Biopharma, Inc.): FY 2021 14.9M → FY 2022 1.2M — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- CYTK (Cytokinetics Inc): FY 2022 94.6M → FY 2023 7.5M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- DBRHP (DigitalBridge Group, Inc.): FY 2018 1.17bn → FY 2019 61.0M — **real**: The revenue measure changed between the years (discontinued operations restated); as filed (not yet checked against the 10-K text). (2026-11-24)
- DCTH (Delcath Systems, Inc.): FY 2023 2.1M → FY 2024 37.2M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- DNLI (Denali Therapeutics Inc.): FY 2019 26.7M → FY 2020 335.7M — **real**: Collaboration, licence or milestone revenue is lumpy: a large one-off payment in one year; as filed. (2026-11-24)
- DOMH (Dominari Holdings Inc.): FY 2023 2.0M → FY 2024 21.0M — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- DTST (Data Storage Corp): FY 2023 25.0M → FY 2024 1.2M — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- DVLT (Datavault AI Inc.): FY 2024 2.7M → FY 2025 39.1M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- ECHO (EchoStar CORP): FY 2020 1.89bn → FY 2021 19.82bn — **real**: The revenue measure changed between the years (restatement, discontinued operations or a new accounting standard); each year is as its latest report states it. (DISH included from 2021 after the 2023 combination) (2026-11-24)
- EDVA (Endovia Health Sciences, Inc.): FY 2023 18.9M → FY 2024 801,273 — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- ELTX (Elicio Therapeutics, Inc.): FY 2021 28.3M → FY 2022 2.3M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- EMMA (Emmaus Life Sciences, Inc.): FY 2017 128,500 → FY 2018 16.5M — **real**: Its drug Endari launched in 2018; both years as its 10-Ks report them. (2026-11-29)
- ENGROH.KA (Engro Holdings Limited): FY 2024 14.47bn → FY 2025 549.0M — **source**: Pakistan stays at September's data; not yet checked (Engro's 2025 restructuring into Engro Holdings). (2026-11-29)
- ENOG.L (Energean): FY 2020 28.0M → FY 2021 497.0M — **real**: 2021: first full year after buying Edison's oil and gas business (completed December 2020); as filed. (2026-11-24)
- ETON (Eton Pharmaceuticals, Inc.): FY 2020 39,000 → FY 2021 21.8M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- ETST (Earth Science Tech, Inc.): FY 2023 48,537 → FY 2024 12.0M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- EZE.MC (Grupo Ezentis SA): FY 2021 216.3M → FY 2022 21.6M — **real**: 2022: businesses sold in its restructuring; as filed. (2026-11-24)
- FBIO (Fortress Biotech, Inc.): FY 2016 16.5M → FY 2017 187.6M — **real**: 2017: consolidation of acquired subsidiaries (Checkpoint, Journey); as filed. (2026-11-24)
- FDMT (4D Molecular Therapeutics, Inc.): FY 2023 20.7M → FY 2024 37,000 — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- FDMT (4D Molecular Therapeutics, Inc.): FY 2024 37,000 → FY 2025 85.2M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- FGC (FG Communities Holdings Inc.): FY 2017 38.1M → FY 2018 1.2M — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- FGC (FG Communities Holdings Inc.): FY 2023 17.1M → FY 2024 779,000 — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- FHTX (Foghorn Therapeutics Inc.): FY 2021 1.3M → FY 2022 19.2M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- FLGT (Fulgent Genetics, Inc.): FY 2019 32.5M → FY 2020 421.7M — **real**: Covid-19 product or testing revenue rose and fell; as filed. (2026-11-24)
- FOXX (Foxx Development Holdings Inc.): FY 2024 3.2M → FY 2025 65.9M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- FRGT (Freight Technologies, Inc.): FY 2018 14.4M → FY 2019 1.4M — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- FRGT (Freight Technologies, Inc.): FY 2020 618 → FY 2021 21.5M — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- FTFT (Future FinTech Group Inc.): FY 2017 10.5M → FY 2018 888,670 — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- FTFT (Future FinTech Group Inc.): FY 2020 368,726 → FY 2021 25.1M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- FTFT (Future FinTech Group Inc.): FY 2023 21.7M → FY 2024 2.1M — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- FUBO (FuboTV Inc.): FY 2019 4.3M → FY 2020 217.7M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- FULC (Fulcrum Slate Medicines, Inc.): FY 2023 2.8M → FY 2024 80.0M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- GDC (GD Culture Group Ltd): FY 2017 38.8M → FY 2018 1.5M — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- GDC (GD Culture Group Ltd): FY 2018 1.5M → FY 2019 19.6M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- GDC (GD Culture Group Ltd): FY 2019 19.6M → FY 2020 591,455 — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- GDC (GD Culture Group Ltd): FY 2020 591,455 → FY 2021 25.0M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- GDC (GD Culture Group Ltd): FY 2021 25.0M → FY 2022 153,304 — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- GERN (Geron Corp): FY 2023 237,000 → FY 2024 77.0M — **real**: Its first product, Rytelo, launched in 2024; 2024 revenue from the annual report's statement, which agrees with the SEC's net income. (2026-11-29)
- GEVO (Gevo, Inc.): FY 2022 1.2M → FY 2023 17.2M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- GIFT (Giftify, Inc.): FY 2021 3.3M → FY 2022 97.0M — **real**: Acquired CardCash in 2022; both years as its 10-Ks report them. (2026-11-29)
- GNFT.PA (SA Genfit): FY 2020 7.8M → FY 2021 85.6M — **real**: Licence revenue from its Ipsen deal in 2021; each year as its reports give it. (2026-11-29)
- GNLX (GENELUX Corp): FY 2022 11.1M → FY 2023 170,000 — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- GYRE (Gyre Therapeutics, Inc.): FY 2021 7.3M → FY 2022 102.3M — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- HKHC (Horizon Kinetics Holding Corp): FY 2022 3.0M → FY 2023 47.3M — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- HRMY (Harmony Biosciences Holdings, Inc.): FY 2019 6.0M → FY 2020 159.7M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- HRTX (Heron Therapeutics, Inc. /De/): FY 2016 1.3M → FY 2017 30.8M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- HYPRO.OL (Hydrogenpro Asa): FY 2022 56.4M → FY 2023 568.2M — **real**: Electrolyser deliveries began in 2023; each year as its reports give it. (2026-11-29)
- IBRX (ImmunityBio, Inc.): FY 2023 622,000 → FY 2024 14.7M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- IDYA (IDEAYA Biosciences, Inc.): FY 2024 7.0M → FY 2025 218.7M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- INO (Inovio Pharmaceuticals, Inc.): FY 2022 10.3M → FY 2023 832,010 — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- INSM (INSMED Inc): FY 2018 9.8M → FY 2019 136.5M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- INVU (Investview, Inc.): FY 2016 353,926 → FY 2017 12.9M — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- IOVA (Iovance Biotherapeutics, Inc.): FY 2023 1.2M → FY 2024 164.1M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- IPM (Intelligent Protection Management Corp.): FY 2022 11.0M → FY 2023 962,032 — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- IPM (Intelligent Protection Management Corp.): FY 2024 1.1M → FY 2025 23.6M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- IPSC (Century Therapeutics, Inc.): FY 2024 6.6M → FY 2025 109.2M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- IRD (Opus Genetics, Inc.): FY 2021 589,000 → FY 2022 39.9M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- JOBY (Joby Aviation, Inc.): FY 2024 136,000 → FY 2025 53.4M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- KARX (Karbon-X Corp.): FY 2025 3.2M → FY 2026 55.9M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- KPTIQ (Karyopharm Therapeutics Inc.): FY 2017 1.6M → FY 2018 30.3M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- KROS (Keros Therapeutics, Inc.): FY 2024 3.6M → FY 2025 244.1M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- KYMR (Kymera Therapeutics, Inc.): FY 2019 2.9M → FY 2020 34.0M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- LCID (Lucid Group, Inc.): FY 2021 27.1M → FY 2022 608.2M — **real**: Product launch or first full year of sales; as filed. (2026-11-24)
- LEHTO.HE (Lehto Group Oyj): FY 2022 344.8M → FY 2023 4.5M — **real**: Its construction business ended in 2023, steady at a few € million since; each year as its reports give it. (2026-11-29)
- LGEN.L (Legal & General): FY 2021 45.45bn → FY 2022 1.70bn — **real**: The revenue measure changed between the years (restatement, discontinued operations or a new accounting standard); each year is as its latest report states it. (IFRS 17 from 2022) (2026-11-24)
- LGL (Lgl Group Inc): FY 2020 31.2M → FY 2021 1.4M — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- LITS (Lite Strategy, Inc.): FY 2017 23.2M → FY 2018 1.6M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- LOCL (Local Bounti Corporation/DE): FY 2021 638,000 → FY 2022 19.5M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- LOOP (Loop Industries, Inc.): FY 2023 153,000 → FY 2024 10.9M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- LOOP (Loop Industries, Inc.): FY 2024 10.9M → FY 2025 514,000 — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- LQDA (Liquidia Corp): FY 2020 739,628 → FY 2021 12.9M — **real**: Product launch or first full year of sales; as filed. (2026-11-24)
- LQDA (Liquidia Corp): FY 2024 14.0M → FY 2025 158.3M — **real**: Product launch or first full year of sales; as filed. (2026-11-24)
- LXRX (Lexicon Pharmaceuticals, Inc.): FY 2019 322.1M → FY 2020 24.0M — **real**: Collaboration, licence or milestone revenue is lumpy: a large one-off payment in one year; as filed. (2026-11-24)
- LXRX (Lexicon Pharmaceuticals, Inc.): FY 2020 24.0M → FY 2021 298,000 — **real**: Collaboration, licence or milestone revenue is lumpy: a large one-off payment in one year; as filed. (2026-11-24)
- LXRX (Lexicon Pharmaceuticals, Inc.): FY 2023 1.2M → FY 2024 31.1M — **real**: Collaboration, licence or milestone revenue is lumpy: a large one-off payment in one year; as filed. (2026-11-24)
- LYEL (Lyell Immunopharma, Inc.): FY 2022 84.7M → FY 2023 130,000 — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- MARA (MARA Holdings, Inc.): FY 2016 36.6M → FY 2017 519,622 — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- MARA (MARA Holdings, Inc.): FY 2020 4.4M → FY 2021 159.2M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- MBI (Mbia Inc): FY 2022 154.0M → FY 2023 7.0M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- MCRB (Seres Therapeutics, Inc.): FY 2021 144.9M → FY 2022 7.1M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- METC (Ramaco Resources, Inc.): FY 2016 5.2M → FY 2017 61.0M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- MNKD (Mannkind Corp): FY 2016 174.8M → FY 2017 11.7M — **real**: Collaboration, licence or milestone revenue is lumpy: a large one-off payment in one year; as filed. (2026-11-24)
- MRNA (Moderna, Inc.): FY 2019 60.2M → FY 2020 803.0M — **real**: Covid-19 product or testing revenue rose and fell; as filed. (2026-11-24)
- MRNA (Moderna, Inc.): FY 2020 803.0M → FY 2021 18.47bn — **real**: Covid-19 product or testing revenue rose and fell; as filed. (2026-11-24)
- MWYN (Marwynn Holdings, Inc.): FY 2024 11.9M → FY 2025 804,333 — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- MYND (Mynd.ai, Inc.): FY 2020 26.0M → FY 2021 448.2M — **real**: Revenue rose with a business combination; as filed (not yet checked against the filing text). (2026-11-24)
- NBIX (Neurocrine Biosciences Inc): FY 2016 15.0M → FY 2017 161.6M — **real**: 2017: Ingrezza launched; as filed. (2026-11-24)
- NBP (NovaBridge Biosciences): FY 2019 4.3M → FY 2020 236.4M — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- NBP (NovaBridge Biosciences): FY 2020 236.4M → FY 2021 13.8M — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- NEGG (Newegg Commerce, Inc.): FY 2016 13.1M → FY 2017 882,011 — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- NEGG (Newegg Commerce, Inc.): FY 2018 559,386 → FY 2019 1.53bn — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- NEUP (Neuphoria Therapeutics Inc.): FY 2025 15.6M → FY 2026 1.2M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- NIXX (Nixxy, Inc.): FY 2024 6,000 → FY 2025 97.9M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- NKTR (Nektar Therapeutics): FY 2018 1.19bn → FY 2019 114.6M — **real**: 2018: $1.0bn upfront from Bristol-Myers Squibb recognised as revenue; as filed. (2026-11-24)
- NUTX (Nutex Health Inc.): FY 2019 1.4M → FY 2020 274.0M — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- NVAX (Novavax Inc): FY 2019 18.7M → FY 2020 475.6M — **real**: Covid-19 product or testing revenue rose and fell; as filed. (2026-11-24)
- OBIO (Orchestra BioMed Holdings, Inc.): FY 2024 2.6M → FY 2025 33.5M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- ONCO.ST (Oncopeptides AB): FY 2021 118.3M → FY 2022 8.4M — **real**: Sales fell after it withdrew its drug in the US in 2021; each year as its reports give it. (2026-11-29)
- OPNW (OpenWorld, Inc.): FY 2021 867,000 → FY 2022 19.6M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- ORX.ST (Orexo AB): FY 2023 638.8M → FY 2024 29.7M — **real**: The 2025 report restates 2024 for continuing operations (a 2025 profit of SEK 639M from a disposal); not yet checked further. (2026-11-29)
- OSE.PA (Ose Immunotherapeutics): FY 2023 2.2M → FY 2024 69.9M — **real**: Licence and milestone revenue in 2024; each year as its ESEF reports give it. (2026-11-29)
- OSE.PA (Ose Immunotherapeutics): FY 2024 69.9M → FY 2025 2.6M — **real**: Licence and milestone revenue in 2024; each year as its ESEF reports give it. (2026-11-29)
- OVID (Ovid Therapeutics Inc.): FY 2020 12.6M → FY 2021 208.4M — **real**: 2021: $196M from Takeda for soticlestat rights; as filed. (2026-11-24)
- OVID (Ovid Therapeutics Inc.): FY 2021 208.4M → FY 2022 1.5M — **real**: 2021: $196M from Takeda for soticlestat rights; as filed. (2026-11-24)
- PAVS (Paranovus Entertainment Technology Ltd.): FY 2025 71,542 → FY 2026 14.6M — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- PHAT (Phathom Pharmaceuticals, Inc.): FY 2023 682,000 → FY 2024 55.3M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- PKGP.KA (Pakgen Power Limited): FY 2024 11.32bn → FY 2025 925.4M — **source**: Pakistan stays at September's data; not yet checked. (2026-11-29)
- PLAG (Planet Green Holdings Corp.): FY 2016 79.7M → FY 2017 5.1M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- PLAG (Planet Green Holdings Corp.): FY 2020 3.6M → FY 2021 37.8M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- POXEL.PA (Poxel): FY 2021 13.4M → FY 2022 674,000 — **real**: Licence revenue that ended after 2021; each year as its reports give it. (2026-11-29)
- PROP (Prairie Operating Co.): FY 2019 10.6M → FY 2020 412,325 — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- PROP (Prairie Operating Co.): FY 2024 7.9M → FY 2025 241.6M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- PTGX (Protagonist Therapeutics, Inc): FY 2018 30.9M → FY 2019 231,000 — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- PTGX (Protagonist Therapeutics, Inc): FY 2019 231,000 → FY 2020 28.6M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- PTN (Palatin Technologies Inc): FY 2019 60.3M → FY 2020 117,989 — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- PXLW (Pixelworks, Inc): FY 2023 59.7M → FY 2024 690,000 — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- QTTB (Q32 Bio Inc.): FY 2020 2.7M → FY 2021 34.0M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- QTTB (Q32 Bio Inc.): FY 2021 34.0M → FY 2022 3.2M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- QXO (QXO, Inc.): FY 2024 56.9M → FY 2025 6.84bn — **real**: 2025: acquisition of Beacon Roofing Supply; as filed. (2026-11-24)
- RARE (Ultragenyx Pharmaceutical Inc.): FY 2017 2.6M → FY 2018 51.5M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- RDNW (RideNow Group, Inc.): FY 2017 7.3M → FY 2018 156.4M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- REPX (Riley Exploration Permian, Inc.): FY 2020 3.0M → FY 2021 151.0M — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- RF.PA (Eurazeo): FY 2022 4.64bn → FY 2023 343.7M — **real**: The revenue measure changed between the years (restatement, discontinued operations or a new accounting standard); each year is as its latest report states it. (investment entity from 2023: holdings no longer consolidated) (2026-11-24)
- RGNX (REGENXBIO Inc.): FY 2017 10.4M → FY 2018 218.5M — **real**: Collaboration, licence or milestone revenue is lumpy: a large one-off payment in one year; as filed. (2026-11-24)
- RIME (Algorhythm Holdings, Inc.): FY 2023 39.3M → FY 2024 297,000 — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- RIOT (Riot Platforms, Inc.): FY 2020 12.1M → FY 2021 213.2M — **real**: 2021: bitcoin mining scaled up; as filed. (2026-11-24)
- RIVN (Rivian Automotive, Inc. / DE): FY 2021 55.0M → FY 2022 1.66bn — **real**: Product launch or first full year of sales; as filed. (2026-11-24)
- RLAY (Relay Therapeutics, Inc.): FY 2020 82.7M → FY 2021 3.0M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- RLAY (Relay Therapeutics, Inc.): FY 2022 1.4M → FY 2023 25.5M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- RNAC (Cartesian Therapeutics, Inc.): FY 2024 38.9M → FY 2025 2.8M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- RTB (RTB Digital, Inc.): FY 2018 910,808 → FY 2019 10.0M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- RYM (RYTHM, Inc.): FY 2023 15.1M → FY 2024 18,000 — **real**: 2024 is revenue from continuing operations as restated in the 2025 10-K ($18 thousand); set by hand in financial-corrections.csv. (2026-11-25)
- RYM (RYTHM, Inc.): FY 2024 18,000 → FY 2025 17.3M — **real**: 2024 is revenue from continuing operations as restated in the 2025 10-K ($18 thousand); set by hand in financial-corrections.csv. (2026-11-25)
- SABS (SAB Biotherapeutics, Inc.): FY 2022 23.9M → FY 2023 2.2M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- SAFETYB.ST (mySafety Group AB): FY 2022 889,000 → FY 2023 311.9M — **real**: Revenue from 2023 on after a reverse acquisition, steady since; each year as its reports give it. (2026-11-29)
- SANION.ST (Saniona AB): FY 2023 16.8M → FY 2024 334.7M — **real**: Licence revenue from 2024, with a profit; each year as its reports give it. (2026-11-29)
- SBM.AX (St Barbara): FY 2024 197.7M → FY 2025 15.0M — **real**: The 2026 annual report restates 2025 for continuing operations after the sale it records that year (a gain of A$490M); not yet checked further. (2026-11-29)
- SCYX (Scynexis Inc): FY 2022 5.1M → FY 2023 140.1M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- SCYX (Scynexis Inc): FY 2023 140.1M → FY 2024 3.7M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- SDOT (Sadot Group Inc.): FY 2021 10.3M → FY 2022 161.7M — **real**: 2022: entered commodity trading; as filed. (2026-11-24)
- SEAT (Vivid Seats Inc.): FY 2019 403.6M → FY 2020 23.3M — **real**: 2020: live events cancelled (Covid-19); as filed. (2026-11-24)
- SEAT (Vivid Seats Inc.): FY 2020 23.3M → FY 2021 389.7M — **real**: 2020: live events cancelled (Covid-19); as filed. (2026-11-24)
- SEPN (Septerna, Inc.): FY 2024 1.1M → FY 2025 46.0M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- SES (SES AI Corp): FY 2024 2.0M → FY 2025 21.0M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- SIGA (Siga Technologies Inc): FY 2017 12.3M → FY 2018 477.1M — **real**: BARDA deliveries of TPOXX are lumpy (2018 large delivery); as filed. (2026-11-24)
- SIGA (Siga Technologies Inc): FY 2018 477.1M → FY 2019 26.7M — **real**: BARDA deliveries of TPOXX are lumpy (2018 large delivery); as filed. (2026-11-24)
- SINT (Sintx Technologies, Inc.): FY 2017 11.2M → FY 2018 95,000 — **real**: Sold its spine business in 2018, leaving little revenue; both years as its 10-Ks report them. (2026-11-29)
- SKYX (SKYX Platforms Corp.): FY 2022 32,022 → FY 2023 58.8M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- SLAIY (SOLAI Ltd): FY 2016 1.6M → FY 2017 20.2M — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- SLAIY (SOLAI Ltd): FY 2020 2.2M → FY 2021 53.8M — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- SLNH (Soluna Holdings, Inc): FY 2020 595,000 → FY 2021 14.3M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- SMMT (Summit Therapeutics Inc.): FY 2018 57.1M → FY 2019 743,000 — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- SNDX (Syndax Pharmaceuticals Inc): FY 2020 1.5M → FY 2021 139.7M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- SOWG (Sow Good Inc.): FY 2022 428,132 → FY 2023 16.1M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- SPRY (ARS Pharmaceuticals, Inc.): FY 2023 30,000 → FY 2024 89.1M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- SRPT (Sarepta Therapeutics, Inc.): FY 2016 5.4M → FY 2017 154.6M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- SRXH (SRX Global Inc.): FY 2017 1,734 → FY 2018 14.8M — **real**: Reverse merger in 2018; both years as its 10-Ks report them. (2026-11-29)
- STB.OL (Storebrand Asa): FY 2021 119.78bn → FY 2022 8.68bn — **real**: The revenue measure changed between the years (restatement, discontinued operations or a new accounting standard); each year is as its latest report states it. (IFRS 17 from 2022) (2026-11-24)
- STTK (Shattuck Labs, Inc.): FY 2021 30.0M → FY 2022 652,000 — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- SVOLA.ST (Svolder Aktiebolag): FY 2024 895.4M → FY 2025 31.8M — **real**: An investment company whose top line is investment results, which swing; each year as its reports give it. (2026-11-29)
- SVOLA.ST (Svolder Aktiebolag): FY 2025 31.8M → FY 2026 450.9M — **real**: An investment company whose top line is investment results, which swing; each year as its reports give it. (2026-11-29)
- TARS (Tarsus Pharmaceuticals, Inc.): FY 2023 17.4M → FY 2024 183.0M — **real**: Product launch or first full year of sales; as filed. (2026-11-24)
- TE (T1 Energy Inc.): FY 2024 2.9M → FY 2025 755.3M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- TGTX (Tg Therapeutics, Inc.): FY 2022 2.8M → FY 2023 233.7M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- TIPT (Tiptree Inc.): FY 2022 1.40bn → FY 2023 2.1M — **real**: 2023 on are restated with Fortegra (insurance) as discontinued (2025 10-K); 2022 is as first reported, with Fortegra. Set by hand in financial-corrections.csv. (2026-11-25)
- TONX (TON Strategy Co): FY 2024 895,000 → FY 2025 12.8M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- TVRD (Tvardi Therapeutics, Inc.): FY 2017 911,000 → FY 2018 13.5M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- TXMD (TherapeuticsMD, Inc.): FY 2020 64.9M → FY 2021 2.6M — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- TXMD (TherapeuticsMD, Inc.): FY 2021 2.6M → FY 2022 70.0M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- TXMD (TherapeuticsMD, Inc.): FY 2022 70.0M → FY 2023 1.3M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- UEC (Uranium Energy Corp): FY 2023 164.4M → FY 2024 224,000 — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- UEC (Uranium Energy Corp): FY 2024 224,000 → FY 2025 66.8M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- URG (Ur-Energy Inc): FY 2022 19,000 → FY 2023 17.7M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- UROY (Uranium Royalty Corp.): FY 2025 11.2M → FY 2026 186.8M — **real**: FY2026: uranium sales; royalty company revenue is lumpy; as filed. (2026-11-24)
- VGTK (Viking Global Technologies, Inc.): FY 2021 401,222 → FY 2022 24.0M — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- VHC (VirnetX Holding Corp): FY 2019 85,000 → FY 2020 302.6M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- VHC (VirnetX Holding Corp): FY 2020 302.6M → FY 2021 35,000 — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- VICO.ST (Vicore Pharma Holding AB): FY 2024 109.3M → FY 2025 3.8M — **real**: Licence revenue in 2024 only; each year as its reports give it. (2026-11-29)
- VIR (Vir Biotechnology, Inc.): FY 2020 76.4M → FY 2021 1.10bn — **real**: Covid-19 product or testing revenue rose and fell; as filed. (2026-11-24)
- VIR (Vir Biotechnology, Inc.): FY 2022 1.62bn → FY 2023 86.2M — **real**: Covid-19 product or testing revenue rose and fell; as filed. (2026-11-24)
- VIVK (Vivakor, Inc.): FY 2021 1.1M → FY 2022 28.1M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- VOIM.OL (Electromagnetic Geoservices Asa): FY 2022 13.6M → FY 2023 767,000 — **real**: A survey company whose sales come and go; each year as its reports give it. (2026-11-29)
- VOIM.OL (Electromagnetic Geoservices Asa): FY 2024 1.5M → FY 2025 19.7M — **real**: A survey company whose sales come and go; each year as its reports give it. (2026-11-29)
- VRDN (Viridian Therapeutics, Inc.\DE): FY 2024 302,000 → FY 2025 70.8M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- VSTM (Verastem, Inc.): FY 2020 88.5M → FY 2021 2.1M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- VTVT (vTv Therapeutics Inc.): FY 2017 291,000 → FY 2018 12.4M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- VYGR (Voyager Therapeutics, Inc.): FY 2018 7.6M → FY 2019 104.4M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- WKHS (Workhorse Group Inc.): FY 2017 10.8M → FY 2018 763,173 — **real**: Sales fell to under M in 2018 as it wound down its old vans; both years as its 10-Ks report them. (2026-11-29)
- WVE (Wave Life Sciences, Inc.): FY 2021 41.0M → FY 2022 3.6M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- WVE (Wave Life Sciences, Inc.): FY 2022 3.6M → FY 2023 113.3M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- XCUR (Exicure, Inc.): FY 2019 1.3M → FY 2020 16.6M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- XFOR (X4 Pharmaceuticals, Inc): FY 2024 2.6M → FY 2025 35.1M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- YARW (Yarrow Bioscience, Inc.): FY 2018 10.6M → FY 2019 443,000 — **real**: Licence and collaboration revenue that comes and goes; each year as its 10-Ks report it. (2026-11-29)
- YARW (Yarrow Bioscience, Inc.): FY 2019 443,000 → FY 2020 21.0M — **real**: Licence and collaboration revenue that comes and goes; each year as its 10-Ks report it. (2026-11-29)
- YARW (Yarrow Bioscience, Inc.): FY 2020 21.0M → FY 2021 931,000 — **real**: Licence and collaboration revenue that comes and goes; each year as its 10-Ks report it. (2026-11-29)
- YCBD (cbdMD, Inc.): FY 2018 459,091 → FY 2019 23.7M — **real**: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked. (2026-11-29)
- YDKG (Yueda Digital Holding): FY 2024 386,000 → FY 2025 28.2M — **real**: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked. (2026-11-29)
- ZEAL.CO (Zealand Pharma A/S): FY 2024 62.7M → FY 2025 9.21bn — **real**: Its 2025 Roche partnership's upfront payment; each year as its reports give it. (2026-11-29)
- ZYME (Zymeworks Inc.): FY 2021 26.7M → FY 2022 412.5M — **real**: Collaboration, licence or milestone revenue is lumpy: a large one-off payment in one year; as filed. (2026-11-24)

### Financials · Quarters don't add up to the year (65)

- ABTC (American Bitcoin Corp.) FY 2020: quarters 13.9M vs year 12.6M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- BRT (BRT Apartments Corp.) FY 2016: quarters 101.8M vs year 98.5M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- BRT (BRT Apartments Corp.) FY 2017: quarters 108.5M vs year 105.8M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- CLBK (Columbia Financial, Inc./MD/) FY 2016: quarters 147.3M vs year 143.9M — **source**: Columbia Financial's first 10-Ks restated these years; the quarters are as first reported. Not yet checked which change. (2026-11-29)
- CLBK (Columbia Financial, Inc./MD/) FY 2017: quarters 160.1M vs year 157.0M — **source**: Columbia Financial's first 10-Ks restated these years; the quarters are as first reported. Not yet checked which change. (2026-11-29)
- CSR (Centerspace) FY 2016: quarters 199.9M vs year 188.3M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- CZWI (Citizens Community Bancorp Inc.) FY 2016: quarters 25.3M vs year 24.0M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- CZWI (Citizens Community Bancorp Inc.) FY 2017: quarters 29.7M vs year 27.0M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- CZWI (Citizens Community Bancorp Inc.) FY 2018: quarters 40.8M vs year 37.7M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- FABC (Fabric.AI, Inc.) FY 2015: quarters 18.6M vs year 24.4M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- FABC (Fabric.AI, Inc.) FY 2016: quarters 15.5M vs year 14.6M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- FNWB (First Northwest Bancorp) FY 2016: quarters 35.2M vs year 33.6M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- FNWB (First Northwest Bancorp) FY 2017: quarters 40.1M vs year 37.8M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- HNVR (Hanover Bancorp, Inc. /MD) FY 2021: quarters 55.1M vs year 45.1M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- HTB (HomeTrust Bancshares, Inc.) FY 2017: quarters 116.4M vs year 107.3M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- HTB (HomeTrust Bancshares, Inc.) FY 2018: quarters 125.2M vs year 120.3M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- HTB (HomeTrust Bancshares, Inc.) FY 2019: quarters 136.5M vs year 129.8M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- HTB (HomeTrust Bancshares, Inc.) FY 2021: quarters 148.8M vs year 143.1M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- HTB (HomeTrust Bancshares, Inc.) FY 2022: quarters 162.5M vs year 149.9M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- HTB (HomeTrust Bancshares, Inc.) FY 2023: quarters 202.0M vs year 188.5M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- INSE (Inspired Entertainment, Inc.) FY 2016: quarters 116.0M vs year 119.8M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- INSE (Inspired Entertainment, Inc.) FY 2017: quarters 126.9M vs year 122.5M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- INVU (Investview, Inc.) FY 2017: quarters 13.2M vs year 12.9M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- INVU (Investview, Inc.) FY 2018: quarters 30.7M vs year 17.9M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- INVU (Investview, Inc.) FY 2019: quarters 26.0M vs year 29.7M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- INVU (Investview, Inc.) FY 2020: quarters 25.7M vs year 24.2M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- INVU (Investview, Inc.) FY 2021: quarters 89.3M vs year 38.3M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- MIR (Mirion Technologies, Inc.) FY 2021: quarters 644.6M vs year 611.6M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- MRDN (Meridian Holdings Inc./NV) FY 2022: quarters 37.9M vs year 36.0M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- MYGN (Myriad Genetics Inc) FY 2018: quarters 796.1M vs year 743.7M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- MYGN (Myriad Genetics Inc) FY 2019: quarters 813.4M vs year 851.1M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- OSK (Oshkosh Corp) FY 2017: quarters 7.20bn vs year 6.83bn — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- OSK (Oshkosh Corp) FY 2018: quarters 7.92bn vs year 7.71bn — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- OSK (Oshkosh Corp) FY 2021: quarters 7.95bn vs year 7.74bn — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- PBFS (Pioneer Bancorp, Inc./MD) FY 2019: quarters 68.5M vs year 64.1M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- PBFS (Pioneer Bancorp, Inc./MD) FY 2020: quarters 58.5M vs year 64.5M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- PBFS (Pioneer Bancorp, Inc./MD) FY 2021: quarters 56.2M vs year 57.6M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- PBFS (Pioneer Bancorp, Inc./MD) FY 2022: quarters 68.1M vs year 56.5M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- PBFS (Pioneer Bancorp, Inc./MD) FY 2024: quarters 86.7M vs year 82.8M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- RCEL (AVITA Medical, Inc.) FY 2020: quarters 17.9M vs year 14.3M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- RCEL (AVITA Medical, Inc.) FY 2021: quarters 33.0M vs year 29.2M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- REPX (Riley Exploration Permian, Inc.) FY 2021: quarters 185.3M vs year 151.0M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- RGLD (Royal Gold Inc) FY 2018: quarters 429.8M vs year 459.0M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- RGLD (Royal Gold Inc) FY 2019: quarters 467.9M vs year 423.1M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- RGLD (Royal Gold Inc) FY 2020: quarters 561.6M vs year 498.8M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- RIME (Algorhythm Holdings, Inc.) FY 2016: quarters 53.0M vs year 48.9M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- RIME (Algorhythm Holdings, Inc.) FY 2017: quarters 61.8M vs year 52.9M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- RIME (Algorhythm Holdings, Inc.) FY 2020: quarters 43.3M vs year 38.5M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- RIME (Algorhythm Holdings, Inc.) FY 2021: quarters 48.2M vs year 45.8M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- RIME (Algorhythm Holdings, Inc.) FY 2022: quarters 38.7M vs year 47.5M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- RIME (Algorhythm Holdings, Inc.) FY 2023: quarters 32.6M vs year 39.3M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- RJET (Republic Airways Holdings Inc.) FY 2020: quarters 511.4M vs year 545.1M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- SCND (Scientific Industries Inc) FY 2022: quarters 10.9M vs year 11.4M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- SEAT (Vivid Seats Inc.) FY 2023: quarters 597.4M vs year 712.9M — **source**: The SEC's quarterly figures carry only contract revenue; the years are total revenues set by hand from the 2025 10-K. (2026-11-25)
- SEAT (Vivid Seats Inc.) FY 2024: quarters 647.9M vs year 775.6M — **source**: The SEC's quarterly figures carry only contract revenue; the years are total revenues set by hand from the 2025 10-K. (2026-11-25)
- SEAT (Vivid Seats Inc.) FY 2025: quarters 450.5M vs year 570.8M — **source**: The SEC's quarterly figures carry only contract revenue; the years are total revenues set by hand from the 2025 10-K. (2026-11-25)
- SPHR (Sphere Entertainment Co.) FY 2020: quarters 1.20bn vs year 1.44bn — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- SPHR (Sphere Entertainment Co.) FY 2021: quarters 755.9M vs year 647.5M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- SPHR (Sphere Entertainment Co.) FY 2022: quarters 590.5M vs year 610.1M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- SPHR (Sphere Entertainment Co.) FY 2023: quarters 723.3M vs year 573.8M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- SPHR (Sphere Entertainment Co.) FY 2024: quarters 1.13bn vs year 1.03bn — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- SRTA (Strata Critical Medical, Inc.) FY 2021: quarters 67.2M vs year 50.5M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- TDW (Tidewater Inc) FY 2016: quarters 625.0M vs year 979.1M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- TDW (Tidewater Inc) FY 2017: quarters 490.9M vs year 601.6M — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)
- ZWS (Zurn Elkay Water Solutions Corp) FY 2017: quarters 1.99bn vs year 1.92bn — **real**: Its stored year end is 31 December (from its latest annual report), but earlier years ended in another month (a change of year end, or a predecessor's years), so their calendar-labelled quarters can't add up to them. Figures as filed; the year of the change not yet checked. (2026-11-24)

### Financials · Out of date (17)

- BEVER.AS (N.V. Bever Holding): latest FY 2023 — **real**: A shell with no revenue: its reports since 2024 tag only negative fair-value lines as revenue. (2026-11-29)
- BINT.OL (Kmc Properties Asa): latest FY 2023 — **source**: Its 2024 report on filings.xbrl.org has no figures in its data conversion. (2026-11-29)
- CTGO (Contango Silver & Gold Inc.): latest FY 2022 — **gap**: No annual revenue line since 2022; its income comes through its share of a joint venture. Not yet checked whether a revenue figure exists. (2026-11-29)
- ERC.AS (ER Capital N.V.): latest FY 2022 — **real**: Sold its business in 2023 (revenue €0 that year); its 2025 report tags no revenue. (2026-11-29)
- EXO.AS (Exor N.V.): latest FY 2023 — **real**: Exor has reported as an investment entity since 2024, with no revenue line; the import leaves out its €0 years. (2026-11-29)
- FCT.MI (Fincantieri S.p.A.): latest FY 2023 — **source**: Its 2024 annual report is listed on filings.xbrl.org under the same date as a misdated copy of its 2023 report, and the import reads only one filing per date; its 2025 report has no data conversion. (2026-11-29)
- GAB.MI (Gabetti Property Solutions S.p.A.): latest FY 2023 — **source**: Its 2024 and 2025 reports on filings.xbrl.org have no data conversion (no JSON), so their figures can't be read. (2026-11-29)
- GGROU (Golden Growers Cooperative): latest FY 2023 — **source**: The SEC's company facts carry no annual figures after 2023, though its 10-Ks continue; the annual report's figures can't be checked against them, so they aren't used. (2026-11-29)
- GROW.L (Molten Ventures): latest FY 2022 — **real**: An investment company whose reports since 2023 tag no revenue or portfolio return line. (2026-11-29)
- IPO.L (IP Group): latest FY 2021 — **real**: An investment company: since 2022 its top line is portfolio return, tagged under its own concept and often negative, so there is no revenue to show. (2026-11-29)
- MBOT (Microbot Medical Inc.): latest FY 2015 — **gap**: No revenue line and no operating-expenses total tagged for 2024–25 (first sales came in 2026), so those years can't be shown as years without sales. (2026-11-29)
- MGYR (Magyar Bancorp, Inc.): latest FY 2023 — **source**: A bank that stopped tagging its non-interest income total (and its non-interest expense total) after 2023, so neither revenue measure can be formed; its 10-Ks continue. (2026-11-29)
- NSARO (Nstar Electric Co): latest FY 2011 — **source**: NSTAR Electric is an Eversource subsidiary filing a combined 10-K; the SEC's company facts for its own CIK carry no recent annual figures. (2026-11-29)
- POLN.L (Pollen Street Group): latest FY 2023 — **source**: filings.xbrl.org has no report after 2023 for Pollen Street Group (not yet checked why). (2026-11-29)
- RWT (Redwood Trust Inc): latest FY 2023 — **source**: Stopped tagging its non-interest income total after 2023, so the lender revenue measure can't be formed; its 10-Ks continue. (2026-11-29)
- VISC.ST (Gruvaktiebolaget Viscaria): latest FY 2023 — **source**: Its 2024 and 2025 reports tag a profit but no revenue line. (2026-11-29)
- VRMK (Erp Operating Ltd Partnership): latest FY 2009 — **source**: ERP Operating LP is Equity Residential's operating partnership; it files a combined 10-K with its parent, and the SEC's company facts for its own CIK carry no recent annual figures. (2026-11-29)

### Financials · Annual figures missing, quarters only (93)

- AADX (Applied Aerospace & Defense, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- ADIG (Adi Global Distribution Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- ADRX (ADARx Pharmaceuticals, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- AIAI (AIAI Holdings Corp) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- AIB (AIB Data Centers Inc.) — **gap**: First annual report filed in 2026, but the SEC figures give no full year of revenue and net income for it. Not yet checked. (2026-11-28)
- AKTS (Aktis Oncology, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- ALMR (Alamar Biosciences, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- AMRO (Amaero Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- AMSS (Amass Brands) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- APC (ARKO Petroleum Corp.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- APMD (Apnimed, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- ATTO (Attovia Therapeutics, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- AVAT (Avalanche Treasury Corp) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- AVEX (AEVEX Corp.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- BOBS (Bob's Discount Furniture, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- BRUN (Boost Run Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- BTGO (Bitgo Holdings, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- BXBL (BOXABL Inc.) — **gap**: The 10-K facts on file are the listing shell's (no revenue, the year's result from trust interest); the merged company has filed quarterly reports only. Not yet checked filing by filing. (2026-11-28)
- BXDC (Blackstone Digital Infrastructure Trust Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- CBRS (Cerebras Systems Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- CMS-PB (Consumers Energy Co) — **source**: Files one combined 10-K with its parent; the SEC's figures for this filer have no annual-report facts (Southern California Edison's end with 2011). Not yet checked whether the combined report tags them under the parent. (2026-11-28)
- CSQR (Csquare, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- CTY (City Therapeutics, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- EAI (Entergy Arkansas, LLC) — **source**: Files one combined 10-K with its parent; the SEC's figures for this filer have no annual-report facts (Southern California Edison's end with 2011). Not yet checked whether the combined report tags them under the parent. (2026-11-28)
- EMAT (Evolution Metals & Technologies Corp.) — **gap**: The 10-K facts on file are the listing shell's (no revenue, the year's result from trust interest); the merged company has filed quarterly reports only. Not yet checked filing by filing. (2026-11-28)
- EROC (ERock, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- EROK (EagleRock Land, LLC) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- FAC (Factorial Energy Inc.) — **gap**: The 10-K facts on file are the listing shell's (no revenue, the year's result from trust interest); the merged company has filed quarterly reports only. Not yet checked filing by filing. (2026-11-28)
- FCBM (First Carolina Financial Services, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- FRBT (Forbright, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- FRNM (Freenome, Inc.) — **gap**: The 10-K facts on file are the listing shell's (no revenue, the year's result from trust interest); the merged company has filed quarterly reports only. Not yet checked filing by filing. (2026-11-28)
- FRVO (Fervo Energy Co) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- GENB (Generate Biomedicines, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- GIW (GigCapital8 Corp.) — **real**: Blank-check company (SPAC) formed in 2025: no operating year yet. (2026-11-28)
- GIX (GigCapital9 Corp.) — **real**: Blank-check company (SPAC) formed in 2025: no operating year yet. (2026-11-28)
- GMRS (GMR Solutions Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- HAWK (HawkEye 360, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- HMH (HMH Holding Inc) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- HONA (Honeywell Aerospace Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- IAM (Iambic Therapeutics, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- INKT (MiNK Therapeutics, Inc.) — **gap**: No revenue line in its 10-K, but it tags no total operating expenses either, so the import can't tell a year without sales from revenue left untagged; the year stays out rather than showing zero. Not yet checked. (2026-11-28)
- IOND (Ionic Digital Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- ITG (ITG, Inc./DE/) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- JMKE (Jersey Mike's Subs Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- LCLN (Lincoln International, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- LFTO (Liftoff Mobile, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- LIME (Neutron Holdings, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- LMRI (Lumexa Imaging Holdings, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- LYNX (Lyntris Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- MFP (Midera Food Processing, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- MOBI (Mobia Medical, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- MRLN (Merlin, Inc.) — **gap**: The 10-K facts on file are the listing shell's (no revenue, the year's result from trust interest); the merged company has filed quarterly reports only. Not yet checked filing by filing. (2026-11-28)
- MSGR (MSG Rangers Corp.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- MWH (SOLV Energy, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- NARA (Narragansett Bancorp, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- NRT (North European Oil Royalty Trust) — **source**: The SEC's figures for the trust carry its 10-Qs only; its 10-Ks are not in them. Not yet checked why. (2026-11-28)
- OCTV (Octave Intelligence plc) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- ODTX (Odyssey Therapeutics, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- OFRM (Once Upon a Farm, PBC) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- OIG (Orion180 Insurance Group Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- PARK (Park Dental Partners, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- PBAM (Private Bancorp of America, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- PBLS (Parabilis Medicines, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- PCG-PA (PACIFIC GAS & ELECTRIC Co) — **source**: Files one combined 10-K with its parent; the SEC's figures for this filer have no annual-report facts (Southern California Edison's end with 2011). Not yet checked whether the combined report tags them under the parent. (2026-11-28)
- PS (Pershing Square Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- QMLS (QumulusAI, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- RAIN (Rain Enhancement Technologies Holdco, Inc.) — **gap**: No revenue line in its 10-K, but it tags no total operating expenses either, so the import can't tell a year without sales from revenue left untagged; the year stays out rather than showing zero. Not yet checked. (2026-11-28)
- REAX (Real REMAX Group Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- REF (Reformation Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- RMIX (Suncrete, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- SCE-PG (SOUTHERN CALIFORNIA EDISON Co) — **source**: Files one combined 10-K with its parent; the SEC's figures for this filer have no annual-report facts (Southern California Edison's end with 2011). Not yet checked whether the combined report tags them under the parent. (2026-11-28)
- SCTX (Scribe Therapeutics, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- SECZ (Securitize Corp.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- SKT (Tanger Inc.) — **source**: Tanger's 10-Ks in the SEC's figures carry no revenue or net income lines, its 10-Qs do. Not yet checked why (it files jointly with its operating partnership). (2026-11-28)
- SKYQ (Sky Quarry Inc.) — **gap**: Its operating loss ($9.2M in 2025) exceeds its operating expenses ($6.1M), so it had sales, on a line the import doesn't read. Not yet checked. (2026-11-28)
- SPCX (Space Exploration Technologies Corp) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- SSMR (Sunshine Silver Mining & Refining Co) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- STDN (Standard Nuclear, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- SUJA (Suja Life, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- SVIA (Silvia, Inc.) — **gap**: First annual report filed in 2026, but the SEC figures give no full year of revenue and net income for it. Not yet checked. (2026-11-28)
- SWRD (Stewards, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- TMC (TMC the metals Co Inc.) — **gap**: No revenue line in its 10-K, but it tags no total operating expenses either, so the import can't tell a year without sales from revenue left untagged; the year stays out rather than showing zero. Not yet checked. (2026-11-28)
- TMS (Teamshares Inc) — **gap**: The 10-K facts on file are the listing shell's (no revenue, the year's result from trust interest); the merged company has filed quarterly reports only. Not yet checked filing by filing. (2026-11-28)
- TPVG (TriplePoint Venture Growth BDC Corp.) — **gap**: Business development company: its annual reports tag total investment income (GrossInvestmentIncomeOperating), which the import doesn't read as revenue. Not yet checked across other BDCs. (2026-11-28)
- USDE (StableCoinX Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- VIDA (VIDA Global Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- VWAV (VisionWave Holdings, Inc.) — **gap**: The 10-K facts on file are the listing shell's (no revenue, the year's result from trust interest); the merged company has filed quarterly reports only. Not yet checked filing by filing. (2026-11-28)
- VYLR (Vylor Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- WCCB (West Coast Community Bancorp) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- XE (X-Energy, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- XNDU (Xanadu Quantum Technologies Ltd) — **gap**: First annual report filed in 2026, but the SEC figures give no full year of revenue and net income for it. Not yet checked. (2026-11-28)
- XTND (Xtend AI Robotics, Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)
- YSS (York Space Systems Inc.) — **real**: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K. (2026-11-28)

### Pay · Record award checked by hand (1)

- TSLA (Tesla, Inc.) Elon Musk 2025: 158.36bn — **real**: Tesla's 2026 proxy reports Elon Musk's 2025 stock awards at $158,359,009,867 (checked in CP-45 against the proxy's own table). (2026-11-29)

### Pay · Very large total (65)

- TSLA (Tesla, Inc.) Elon Musk 2025: 158.36bn — **real**: Total $158,359,009,867 is the figure in the proxy statement's own pay table (accession 0001104659-26-116700), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- PLTR (Palantir Technologies Inc.) Alexander Karp 2020: 1.10bn — **real**: Total $1,098,513,297 is the figure in the proxy statement's own pay table (accession 0001321655-23-000033), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- FIG (Figma, Inc.) Dylan Field 2025: 864.4M — **real**: Total $864,358,634 is the figure in the proxy statement's own pay table (accession 0001628280-26-026641), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- WELL (Welltower Inc.) Shankh Mitra 2025: 821.1M — **real**: Total $821,090,355 is the figure in the proxy statement's own pay table (accession 0000766704-26-000014), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- HOOD (Robinhood Markets, Inc.) Vladimir Tenev 2021: 796.1M — **real**: Total $796,124,647 is the figure in the proxy statement's own pay table (accession 0001783879-24-000123), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- OPEN (Opendoor Technologies Inc.) Kaz Nejatian 2025: 741.1M — **real**: Total $741,137,105 is the figure in the proxy statement's own pay table (accession 0001140361-26-017460), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- OWL (Blue Owl Capital Inc.) Michael D. Rees 2021: 700.7M — **real**: Total $700,667,493 is the figure in the proxy statement's own pay table (accession 0001823945-24-000028), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- ORCL (Oracle Corp) Clayton M. Magouyrk 2026: 627.5M — **real**: Total $627,472,419 is the figure in the proxy statement's own pay table (accession 0001193125-26-402816), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- HOOD (Robinhood Markets, Inc.) Baiju Bhatt 2021: 594.0M — **real**: Total $593,955,026 is the figure in the proxy statement's own pay table (accession 0001783879-24-000123), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- LCID (Lucid Group, Inc.) Peter Rawlinson 2021: 565.6M — **real**: Total $565,591,512 is the figure in the proxy statement's own pay table (accession 0001104659-24-051463), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- AFRM (Affirm Holdings, Inc.) Max Levchin 2021: 451.2M — **real**: Total $451,207,726 is the figure in the proxy statement's own pay table (accession 0001628280-23-034817), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- APO (Apollo Global Management, Inc.) Scott Kleinman 2021: 437.0M — **real**: Total $436,987,111 is the figure in the proxy statement's own pay table (accession 0001193125-24-118090), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- RIVN (Rivian Automotive, Inc. / DE) Robert J. Scaringe 2021: 422.1M — **real**: Total $422,140,679 is the figure in the proxy statement's own pay table (accession 0001874178-24-000027), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- DASH (DoorDash, Inc.) Tony Xu 2020: 413.7M — **real**: Total $413,669,920 is the figure in the proxy statement's own pay table (accession 0001628280-23-014196), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- APO (Apollo Global Management, Inc.) James Zelter 2021: 403.6M — **real**: Total $403,586,352 is the figure in the proxy statement's own pay table (accession 0001193125-22-225440), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- RIVN (Rivian Automotive, Inc. / DE) Robert J. Scaringe 2025: 402.6M — **real**: Total $402,639,080 is the figure in the proxy statement's own pay table (accession 0001874178-26-000023), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- CLOV (Clover Health Investments, Corp. /De) Vivek Garipalli 2021: 389.6M — **real**: Total $389,569,439 is the figure in the proxy statement's own pay table (accession 0001801170-23-000031), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- DNA (Ginkgo Bioworks Holdings, Inc.) Jason Kelly 2021: 380.7M — **real**: Total $380,742,276 is the figure in the proxy statement's own pay table (accession 0001628280-24-018970), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- DNA (Ginkgo Bioworks Holdings, Inc.) Reshma Shetty 2021: 380.7M — **real**: Total $380,742,276 is the figure in the proxy statement's own pay table (accession 0001628280-24-018970), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- OPEN (Opendoor Technologies Inc.) Eric Wu 2020: 370.2M — **real**: Total $370,240,992 is the figure in the proxy statement's own pay table (accession 0001140361-23-021060), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- EXPE (Expedia Group, Inc.) Peter Kern 2021: 296.2M — **real**: Total $296,247,749 is the figure in the proxy statement's own pay table (accession 0001324424-24-000017), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- OWL (Blue Owl Capital Inc.) Marc Zahr 2021: 285.0M — **real**: Total $284,992,422 is the figure in the proxy statement's own pay table (accession 0001823945-22-000030), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- COTY (Coty Inc.) Sue Nabi 2021: 283.8M — **real**: Total $283,791,455 is the figure in the proxy statement's own pay table (accession 0001024305-23-000069), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- W (Wayfair Inc.) Niraj Shah 2025: 280.8M — **real**: Total $280,847,068 is the figure in the proxy statement's own pay table (accession 0001616707-26-000074), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- GOOGL (Alphabet Inc.) Sundar Pichai 2019: 280.6M — **real**: Total $280,621,552 is the figure in the proxy statement's own pay table (accession 0001308179-22-000262), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- GDRX (GoodRx Holdings, Inc.) Trevor Bezdek 2020: 267.7M — **real**: Total $267,652,442 is the figure in the proxy statement's own pay table (accession 0000950170-23-016311), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- GDRX (GoodRx Holdings, Inc.) Douglas Hirsch 2020: 267.7M — **real**: Total $267,650,186 is the figure in the proxy statement's own pay table (accession 0000950170-23-016311), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- ORCL (Oracle Corp) Michael D. Sicilia 2026: 256.6M — **real**: Total $256,606,752 is the figure in the proxy statement's own pay table (accession 0001193125-26-402816), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- SMMT (Summit Therapeutics Inc.) Manmeet Soni 2025: 249.1M — **real**: Total $249,127,782 is the figure in the proxy statement's own pay table (accession 0001599298-26-000029), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- CRWD (CrowdStrike Holdings, Inc.) George Kurtz 2026: 247.6M — **real**: Total $247,579,143 is the figure in the proxy statement's own pay table (accession 0001104659-26-055599), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- SMMT (Summit Therapeutics Inc.) Mahkam Zanganeh 2025: 246.0M — **real**: Total $246,047,279 is the figure in the proxy statement's own pay table (accession 0001599298-26-000029), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- DKNG (DraftKings Inc.) Jason D. Robins 2020: 236.8M — **real**: Total $236,833,375 is the figure in the proxy statement's own pay table (accession 0001104659-23-036644), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- NTSK (Netskope Inc) Sanjay Beri 2026: 234.5M — **real**: Total $234,528,107 is the figure in the proxy statement's own pay table (accession 0001193125-26-242108), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- FRSH (Freshworks Inc.) Rathna Girish Mathrubootham 2021: 234.0M — **real**: Total $234,027,721 is the figure in the proxy statement's own pay table (accession 0001544522-24-000025), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- RBLX (Roblox Corp) David Baszucki 2021: 232.8M — **real**: Total $232,786,391 is the figure in the proxy statement's own pay table (accession 0001558370-24-004974), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- GOOGL (Alphabet Inc.) Sundar Pichai 2022: 226.0M — **real**: Total $225,985,145 is the figure in the proxy statement's own pay table (accession 0001308179-25-000511), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- MQ (Marqeta, Inc.) Jason Gardner 2021: 224.4M — **real**: Total $224,387,431 is the figure in the proxy statement's own pay table (accession 0001522540-24-000003), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- ZETA (Zeta Global Holdings Corp.) David Steinberg 2021: 216.5M — **real**: Total $216,454,457 is the figure in the proxy statement's own pay table (accession 0000950170-24-049249), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- AMZN (Amazon Com Inc) Andrew R. Jassy 2021: 212.7M — **real**: Total $212,701,169 is the figure in the proxy statement's own pay table (accession 0001104659-24-045910), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- AVGO (Broadcom Inc.) Hock E. Tan 2025: 205.3M — **real**: Total $205,278,006 is the figure in the proxy statement's own pay table (accession 0001193125-26-085691), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- PPLI (People Inc) Joseph Levin 2020: 202.4M — **real**: Total $202,403,426 is the figure in the proxy statement's own pay table (accession 0001104659-23-053634), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- TPG (TPG Inc.) Jon Winkelried 2023: 198.7M — **real**: Total $198,685,926 is the figure in the proxy statement's own pay table (accession 0001193125-26-166834), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- DKNG (DraftKings Inc.) Matthew Kalish 2020: 197.2M — **real**: Total $197,220,479 is the figure in the proxy statement's own pay table (accession 0001104659-23-036644), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- DKNG (DraftKings Inc.) Paul Liberman 2020: 197.2M — **real**: Total $197,220,479 is the figure in the proxy statement's own pay table (accession 0001104659-23-036644), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- RDDT (Reddit, Inc.) Steven L. Huffman 2023: 193.2M — **real**: Total $193,249,486 is the figure in the proxy statement's own pay table (accession 0001713445-26-000060), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- PLTR (Palantir Technologies Inc.) Stephen Cohen 2020: 192.0M — **real**: Total $192,003,669 is the figure in the proxy statement's own pay table (accession 0001321655-23-000033), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- QXO (QXO, Inc.) Brad Jacobs 2024: 189.4M — **real**: Total $189,367,735 is the figure in the proxy statement's own pay table (accession 0001104659-26-033501), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- APLD (Applied Digital Corp.) Wes Cummins 2026: 189.2M — **real**: Total $189,217,520 is the figure in the proxy statement's own pay table (accession 0001493152-26-044325), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- CG (Carlyle Group Inc.) Harvey M. Schwartz 2023: 187.0M — **real**: Total $186,994,098 is the figure in the proxy statement's own pay table (accession 0001527166-26-000017), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- WELL (Welltower Inc.) Nikhil Chaudhri 2025: 185.8M — **real**: Total $185,810,445 is the figure in the proxy statement's own pay table (accession 0000766704-26-000014), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- HTZ (Hertz Global Holdings, Inc) Stephen Scherr 2022: 182.1M — **real**: Total $182,136,137 is the figure in the proxy statement's own pay table (accession 0001104659-24-044996), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- INTC (Intel Corp) Patrick P. Gelsinger 2021: 178.6M — **real**: Total $178,590,400 is the figure in the proxy statement's own pay table (accession 0000050863-24-000057), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- RH (Rh) Gary Friedman 2020: 178.0M — **real**: Total $178,007,868 is the figure in the proxy statement's own pay table (accession 0001558370-23-010410), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- FIG (Figma, Inc.) Kris Rasmussen 2025: 175.0M — **real**: Total $174,981,355 is the figure in the proxy statement's own pay table (accession 0001628280-26-026641), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- OWL (Blue Owl Capital Inc.) Sean Ward 2021: 174.8M — **real**: Total $174,755,979 is the figure in the proxy statement's own pay table (accession 0001823945-24-000028), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- VEEV (Veeva Systems Inc) Peter P. Gassner 2025: 172.4M — **real**: Total $172,436,133 is the figure in the proxy statement's own pay table (accession 0001140361-26-018796), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- PTON (Peloton Interactive, Inc.) Barry McCarthy 2022: 168.1M — **real**: Total $168,073,420 is the figure in the proxy statement's own pay table (accession 0001193125-24-241065), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- WELL (Welltower Inc.) Timothy G. McHugh 2025: 167.0M — **real**: Total $166,955,140 is the figure in the proxy statement's own pay table (accession 0000766704-26-000014), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- NOW (ServiceNow, Inc.) William R. McDermott 2021: 165.8M — **real**: Total $165,802,037 is the figure in the proxy statement's own pay table (accession 0001373715-24-000148), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- AXON (Axon Enterprise, Inc.) Patrick Smith 2024: 164.5M — **real**: Total $164,525,721 is the figure in the proxy statement's own pay table (accession 0001628280-26-025521), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- AVGO (Broadcom Inc.) Hock E. Tan 2023: 161.8M — **real**: Total $161,826,161 is the figure in the proxy statement's own pay table (accession 0001193125-26-085691), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- CORZ (Core Scientific, Inc./tx) Michael Levitt 2021: 160.7M — **real**: Total $160,695,727 is the figure in the proxy statement's own pay table (accession 0001193125-22-099109), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- DELL (Dell Technologies Inc.) Jeffrey W. Clarke 2026: 154.3M — **real**: Total $154,331,619 is the figure in the proxy statement's own pay table (accession 0001193125-26-226734), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- OWL (Blue Owl Capital Inc.) Michael Rees 2020: 152.5M — **real**: Total $152,520,200 is the figure in the proxy statement's own pay table (accession 0001823945-22-000030), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)
- PANW (Palo Alto Networks Inc) Nikesh Arora 2023: 151.4M — **real**: Total $151,425,203 is the figure in the proxy statement's own pay table (accession 0001308179-25-000624), read in dollars, so not a unit error; almost all of it is the grant-date value of equity awards. (2026-11-29)

### Pay · Name doesn't look like a person (1)

- JDMT.KA (Janana De Malucho Textile Mills Limited): "Lt. Gen. (Retd.) Ali Kuli Khan Khattak" — **real**: A real director's name with a military rank and "(Retd.)": Lt. Gen. (Retd.) Ali Kuli Khan Khattak. (2026-11-29)

### EdgarTools · Revenue differs from the annual report (373)

- FCNCA (First Citizens Bancshares Inc /De/) FY 2023: ours 18.79bn, 10-K 1.18bn — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FCNCA (First Citizens Bancshares Inc /De/) FY 2024: ours 9.76bn, 10-K 1.37bn — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FCNCA (First Citizens Bancshares Inc /De/) FY 2025: ours 9.54bn, 10-K 1.43bn — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- NTRS (Northern Trust Corp) FY 2024: ours 8.29bn, 10-K 4.73bn — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- NTRS (Northern Trust Corp) FY 2025: ours 8.09bn, 10-K 5.02bn — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- ZION (Zions Bancorporation, National Association /UT/) FY 2025: ours 3.39bn, 10-K 662.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BPOP (Popular, Inc.) FY 2025: ours 3.20bn, 10-K 558.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- ZION (Zions Bancorporation, National Association /UT/) FY 2023: ours 3.12bn, 10-K 616.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- ZION (Zions Bancorporation, National Association /UT/) FY 2024: ours 3.13bn, 10-K 639.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- NTRS (Northern Trust Corp) FY 2023: ours 6.77bn, 10-K 4.36bn — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BPOP (Popular, Inc.) FY 2024: ours 2.94bn, 10-K 540.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- SSB (SouthState Bank Corp) FY 2025: ours 2.68bn, 10-K 322.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BPOP (Popular, Inc.) FY 2023: ours 2.78bn, 10-K 521.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- COLB (Columbia Banking System, Inc.) FY 2025: ours 2.30bn, 10-K 177.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CFR (Cullen/Frost Bankers, Inc.) FY 2025: ours 2.24bn, 10-K 121.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- RJF (Raymond James Financial Inc) FY 2024: ours 12.82bn, 10-K 14.92bn — **real**: Broker-dealer: revenue is net revenues (net of interest expense), as the company reports its headline; EdgarTools took total revenues before interest expense. (2026-11-25)
- CFR (Cullen/Frost Bankers, Inc.) FY 2024: ours 2.06bn, 10-K 106.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- VLY (Valley National Bancorp) FY 2025: ours 2.03bn, 10-K 124.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CFR (Cullen/Frost Bankers, Inc.) FY 2023: ours 1.99bn, 10-K 93.5M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- COLB (Columbia Banking System, Inc.) FY 2023: ours 2.00bn, 10-K 134.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- RJF (Raymond James Financial Inc) FY 2025: ours 14.07bn, 10-K 15.91bn — **real**: Broker-dealer: revenue is net revenues (net of interest expense), as the company reports its headline; EdgarTools took total revenues before interest expense. (2026-11-25)
- VLY (Valley National Bancorp) FY 2023: ours 1.89bn, 10-K 85.5M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- COLB (Columbia Banking System, Inc.) FY 2024: ours 1.93bn, 10-K 149.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- VLY (Valley National Bancorp) FY 2024: ours 1.85bn, 10-K 110.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CPT (Camden Property Trust) FY 2025: ours 1.57bn, 10-K 13.0M — **real**: Landlord: revenue is property (rental) revenue; EdgarTools read the fee and asset management sub-line. (2026-11-25)
- CPT (Camden Property Trust) FY 2023: ours 1.54bn, 10-K 3.5M — **real**: Landlord: revenue is property (rental) revenue; EdgarTools read the fee and asset management sub-line. (2026-11-25)
- CPT (Camden Property Trust) FY 2024: ours 1.54bn, 10-K 7.1M — **real**: Landlord: revenue is property (rental) revenue; EdgarTools read the fee and asset management sub-line. (2026-11-25)
- SSB (SouthState Bank Corp) FY 2023: ours 1.74bn, 10-K 244.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- SSB (SouthState Bank Corp) FY 2024: ours 1.72bn, 10-K 250.5M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- ASB (Associated Banc-Corp) FY 2025: ours 1.49bn, 10-K 67.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BANC (Banc Of California, Inc.) FY 2023: ours 298.8M, 10-K 1.52bn — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- HWC (Hancock Whitney Corp) FY 2025: ours 1.52bn, 10-K 338.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- GBFH (GBank Financial Holdings Inc.) FY 2025: ours 76.0M, 10-K 1.24bn — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- HWC (Hancock Whitney Corp) FY 2024: ours 1.45bn, 10-K 304.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- UBSI (United Bankshares Inc/Wv) FY 2025: ours 1.24bn, 10-K 103.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- HWC (Hancock Whitney Corp) FY 2023: ours 1.39bn, 10-K 282.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BKU (BankUnited, Inc.) FY 2025: ours 1.09bn, 10-K 21.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- ASB (Associated Banc-Corp) FY 2023: ours 1.10bn, 10-K 62.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FULT (Fulton Financial Corp) FY 2025: ours 1.31bn, 10-K 276.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- HOMB (Home Bancshares Inc) FY 2025: ours 1.09bn, 10-K 86.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BKU (BankUnited, Inc.) FY 2024: ours 1.01bn, 10-K 20.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- ASB (Associated Banc-Corp) FY 2024: ours 1.04bn, 10-K 66.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- UBSI (United Bankshares Inc/Wv) FY 2023: ours 1.06bn, 10-K 109.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- LEGN (Legend Biotech Corp) FY 2025: ours 1.03bn, 20-F 84.1M — **real**: Total revenue; EdgarTools read the licence and other revenue sub-line. (2026-11-25)
- FULT (Fulton Financial Corp) FY 2024: ours 1.24bn, 10-K 296.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BKU (BankUnited, Inc.) FY 2023: ours 960.6M, 10-K 20.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- HOMB (Home Bancshares Inc) FY 2024: ours 1.02bn, 10-K 82.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- UBSI (United Bankshares Inc/Wv) FY 2024: ours 1.03bn, 10-K 103.5M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- HOMB (Home Bancshares Inc) FY 2023: ours 996.9M, 10-K 83.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BANC (Banc Of California, Inc.) FY 2024: ours 1.00bn, 10-K 1.89bn — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FULT (Fulton Financial Corp) FY 2023: ours 1.08bn, 10-K 228.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CBC (Central Bancompany, Inc.) FY 2025: ours 1.02bn, 10-K 205.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CATY (Cathay General Bancorp) FY 2025: ours 817.9M, 10-K 31.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CATY (Cathay General Bancorp) FY 2023: ours 810.0M, 10-K 23.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- WAFD (Wafd Inc) FY 2026: ours 814.7M, 10-K 31.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- MCHB (Mechanics Bancorp) FY 2025: ours 808.6M, 10-K 49.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- WSFS (Wsfs Financial Corp) FY 2023: ours 1.01bn, 10-K 274.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- LSPD (Lightspeed Commerce Inc.) FY 2025: ours 1.08bn, 40-F 344.8M — **real**: Revenue from contracts with customers is the reported total; EdgarTools read a sub-line. (2026-11-25)
- WSFS (Wsfs Financial Corp) FY 2025: ours 1.07bn, 10-K 335.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- WSFS (Wsfs Financial Corp) FY 2024: ours 1.05bn, 10-K 331.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CBC (Central Bancompany, Inc.) FY 2024: ours 897.7M, 10-K 195.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BANC (Banc Of California, Inc.) FY 2025: ours 1.12bn, 10-K 1.82bn — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CATY (Cathay General Bancorp) FY 2024: ours 729.7M, 10-K 30.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- IBOC (International Bancshares Corp) FY 2025: ours 842.2M, 10-K 143.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- WAFD (Wafd Inc) FY 2025: ours 725.5M, 10-K 29.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- WAFD (Wafd Inc) FY 2024: ours 721.5M, 10-K 27.5M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- IBOC (International Bancshares Corp) FY 2023: ours 833.4M, 10-K 141.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- IBOC (International Bancshares Corp) FY 2024: ours 833.6M, 10-K 142.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- SFNC (Simmons First National Corp) FY 2023: ours 805.7M, 10-K 129.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- SFNC (Simmons First National Corp) FY 2024: ours 775.6M, 10-K 132.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BANF (Bancfirst Corp /Ok/) FY 2025: ours 690.6M, 10-K 94.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BUSE (First Busey Corp /NV/) FY 2025: ours 719.6M, 10-K 131.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CASH (Pathward Financial, Inc.) FY 2025: ours 839.9M, 10-K 269.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FRME (First Merchants Corp) FY 2025: ours 662.9M, 10-K 94.5M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FRME (First Merchants Corp) FY 2023: ours 651.0M, 10-K 85.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BKV (BKV Corp) FY 2023: ours 1.30bn, 10-K 739.3M — **gap**: Latest 10-K restates revenue (derivative results moved); our years mix the old and new measures. Not yet checked line by line. (2026-11-25)
- TBBK (Bancorp, Inc.) FY 2025: ours 703.8M, 10-K 141.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FRME (First Merchants Corp) FY 2024: ours 646.7M, 10-K 90.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BANF (Bancfirst Corp /Ok/) FY 2024: ours 631.4M, 10-K 91.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CASH (Pathward Financial, Inc.) FY 2026: ours 822.2M, 10-K 284.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CASH (Pathward Financial, Inc.) FY 2024: ours 797.4M, 10-K 263.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BBT (Beacon Financial Corp) FY 2025: ours 553.0M, 10-K 33.5M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BANF (Bancfirst Corp /Ok/) FY 2023: ours 609.9M, 10-K 96.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CVBF (Cvb Financial Corp) FY 2023: ours 547.3M, 10-K 34.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- MLGO (MicroAlgo Inc.) FY 2023: ours 81.9M, 20-F 580.0M — **real**: Reports in yuan with a US-dollar translation; we show the dollar figures, EdgarTools compared the yuan. (2026-11-25)
- PRK (Park National Corp /Oh/) FY 2025: ours 557.2M, 10-K 70.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- LEGN (Legend Biotech Corp) FY 2024: ours 627.3M, 20-F 144.7M — **real**: Total revenue; EdgarTools read the licence and other revenue sub-line. (2026-11-25)
- CVBF (Cvb Financial Corp) FY 2025: ours 515.5M, 10-K 37.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- MLGO (MicroAlgo Inc.) FY 2024: ours 75.3M, 20-F 541.5M — **real**: Reports in yuan with a US-dollar translation; we show the dollar figures, EdgarTools compared the yuan. (2026-11-25)
- CVBF (Cvb Financial Corp) FY 2024: ours 501.8M, 10-K 35.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FBK (FB Financial Corp) FY 2025: ours 560.0M, 10-K 96.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- PRK (Park National Corp /Oh/) FY 2024: ours 520.6M, 10-K 63.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BKV (BKV Corp) FY 2024: ours 1.04bn, 10-K 604.5M — **gap**: Latest 10-K restates revenue (derivative results moved); our years mix the old and new measures. Not yet checked line by line. (2026-11-25)
- DCOM (Dime Commercial Bancshares, Inc. /NY/) FY 2025: ours 452.9M, 10-K 19.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- TBBK (Bancorp, Inc.) FY 2024: ours 533.8M, 10-K 116.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- PRK (Park National Corp /Oh/) FY 2023: ours 465.7M, 10-K 54.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FBK (FB Financial Corp) FY 2023: ours 477.8M, 10-K 78.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- PEBO (Peoples Bancorp Inc) FY 2025: ours 459.3M, 10-K 63.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- PEBO (Peoples Bancorp Inc) FY 2024: ours 448.1M, 10-K 62.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- OCFC (Oceanfirst Financial Corp) FY 2025: ours 404.9M, 10-K 19.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- OCFC (Oceanfirst Financial Corp) FY 2023: ours 403.4M, 10-K 23.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- NBHC (National Bank Holdings Corp) FY 2023: ours 425.9M, 10-K 46.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- TFIN (Triumph Financial, Inc.) FY 2025: ours 439.0M, 10-K 63.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- SRCE (1St Source Corp) FY 2025: ours 433.8M, 10-K 58.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- TFIN (Triumph Financial, Inc.) FY 2023: ours 418.3M, 10-K 45.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FBNC (First Bancorp /Nc/) FY 2023: ours 404.1M, 10-K 32.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FBK (FB Financial Corp) FY 2024: ours 455.6M, 10-K 85.5M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- NBHC (National Bank Holdings Corp) FY 2025: ours 416.1M, 10-K 47.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- TCBK (Trico Bancshares /) FY 2023: ours 418.1M, 10-K 50.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- PEBO (Peoples Bancorp Inc) FY 2023: ours 426.8M, 10-K 59.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- RBCAA (Republic Bancorp Inc /Ky/) FY 2025: ours 417.5M, 10-K 50.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- TBBK (Bancorp, Inc.) FY 2023: ours 466.1M, 10-K 99.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- TCBK (Trico Bancshares /) FY 2025: ours 419.2M, 10-K 53.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- TFIN (Triumph Financial, Inc.) FY 2024: ours 415.9M, 10-K 50.5M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- MLGO (MicroAlgo Inc.) FY 2025: ours 60.0M, 20-F 422.0M — **real**: Reports in yuan with a US-dollar translation; we show the dollar figures, EdgarTools compared the yuan. (2026-11-25)
- OCFC (Oceanfirst Financial Corp) FY 2024: ours 384.2M, 10-K 23.5M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- NBHC (National Bank Holdings Corp) FY 2024: ours 406.6M, 10-K 46.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- STBA (S&T Bancorp Inc) FY 2023: ours 407.0M, 10-K 46.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- STBA (S&T Bancorp Inc) FY 2025: ours 402.1M, 10-K 47.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BBT (Beacon Financial Corp) FY 2023: ours 371.6M, 10-K 18.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- HOLO (MicroCloud Hologram Inc.) FY 2025: ours 56.5M, 20-F 403.7M — **real**: Reports in yuan with a US-dollar translation; we show the dollar figures, EdgarTools compared the yuan. (2026-11-25)
- BUSE (First Busey Corp /NV/) FY 2024: ours 462.3M, 10-K 116.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- TCBK (Trico Bancshares /) FY 2024: ours 395.8M, 10-K 51.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- OBK (Origin Bancorp, Inc.) FY 2025: ours 390.8M, 10-K 46.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- NIC (Nicolet Bankshares Inc) FY 2025: ours 392.0M, 10-K 52.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- RBCAA (Republic Bancorp Inc /Ky/) FY 2024: ours 384.8M, 10-K 46.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- STBA (S&T Bancorp Inc) FY 2024: ours 383.9M, 10-K 46.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- DCOM (Dime Commercial Bancshares, Inc. /NY/) FY 2023: ours 352.8M, 10-K 16.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BBT (Beacon Financial Corp) FY 2024: ours 355.2M, 10-K 18.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BUSE (First Busey Corp /NV/) FY 2023: ours 441.8M, 10-K 108.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- MCHB (Mechanics Bancorp) FY 2024: ours 380.0M, 10-K 48.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- QCRH (Qcr Holdings Inc) FY 2025: ours 369.5M, 10-K 37.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- SRCE (1St Source Corp) FY 2024: ours 387.1M, 10-K 57.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FBNC (First Bancorp /Nc/) FY 2025: ours 390.3M, 10-K 67.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- QCRH (Qcr Holdings Inc) FY 2023: ours 353.7M, 10-K 31.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CCB (Coastal Financial Corp) FY 2025: ours 541.7M, 10-K 225.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- SRCE (1St Source Corp) FY 2023: ours 369.3M, 10-K 54.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- OBK (Origin Bancorp, Inc.) FY 2023: ours 357.9M, 10-K 43.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BFST (Business First Bancshares, Inc.) FY 2025: ours 324.7M, 10-K 10.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- QCRH (Qcr Holdings Inc) FY 2024: ours 347.3M, 10-K 34.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- OSBC (Old Second Bancorp Inc) FY 2025: ours 339.3M, 10-K 26.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- RBCAA (Republic Bancorp Inc /Ky/) FY 2023: ours 360.2M, 10-K 47.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- OBK (Origin Bancorp, Inc.) FY 2024: ours 355.7M, 10-K 45.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- GABC (German American Bancorp, Inc.) FY 2025: ours 361.4M, 10-K 51.5M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- MCB (Metropolitan Bank Holding Corp.) FY 2025: ours 315.1M, 10-K 11.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- SYBT (Stock Yards Bancorp, Inc.) FY 2025: ours 397.3M, 10-K 94.5M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- NIC (Nicolet Bankshares Inc) FY 2024: ours 350.3M, 10-K 48.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- ATLC (Atlanticus Holdings Corp) FY 2025: ours 1.67bn, 10-K 1.97bn — **real**: Consumer lender: revenue shown net of interest expense, as for banks; the company's 'total operating revenue' (EdgarTools) is before interest expense. (2026-11-25)
- DCOM (Dime Commercial Bancshares, Inc. /NY/) FY 2024: ours 314.1M, 10-K 16.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- WABC (Westamerica Bancorporation) FY 2023: ours 323.6M, 10-K 40.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FBNC (First Bancorp /Nc/) FY 2024: ours 350.2M, 10-K 70.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CCB (Coastal Financial Corp) FY 2024: ours 581.2M, 10-K 302.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- UVSP (UNIVEST FINANCIAL Corp) FY 2025: ours 328.1M, 10-K 51.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- OSBC (Old Second Bancorp Inc) FY 2023: ours 286.1M, 10-K 21.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- OSBC (Old Second Bancorp Inc) FY 2024: ours 285.5M, 10-K 23.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BFST (Business First Bancshares, Inc.) FY 2024: ours 271.6M, 10-K 10.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- SYBT (Stock Yards Bancorp, Inc.) FY 2024: ours 352.3M, 10-K 92.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- WABC (Westamerica Bancorporation) FY 2024: ours 293.8M, 10-K 38.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- MCB (Metropolitan Bank Holding Corp.) FY 2024: ours 276.9M, 10-K 23.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- UVSP (UNIVEST FINANCIAL Corp) FY 2023: ours 296.8M, 10-K 46.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- SYBT (Stock Yards Bancorp, Inc.) FY 2023: ours 339.6M, 10-K 89.5M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- LEGN (Legend Biotech Corp) FY 2023: ours 285.1M, 20-F 35.3M — **real**: Total revenue; EdgarTools read the licence and other revenue sub-line. (2026-11-25)
- HOLO (MicroCloud Hologram Inc.) FY 2024: ours 40.8M, 20-F 290.3M — **real**: Reports in yuan with a US-dollar translation; we show the dollar figures, EdgarTools compared the yuan. (2026-11-25)
- UVSP (UNIVEST FINANCIAL Corp) FY 2024: ours 299.2M, 10-K 52.5M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BFST (Business First Bancshares, Inc.) FY 2023: ours 251.8M, 10-K 9.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CPF (Central Pacific Financial Corp) FY 2025: ours 292.7M, 10-K 51.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CHCO (City Holding Co) FY 2025: ours 314.2M, 10-K 74.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CCB (Coastal Financial Corp) FY 2023: ours 435.7M, 10-K 198.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- DDC (DDC Enterprise Ltd) FY 2024: ours 37.4M, 20-F 273.3M — **real**: Reports in yuan with a US-dollar translation; we show the dollar figures, EdgarTools compared the yuan. (2026-11-25)
- BKV (BKV Corp) FY 2025: ours 1.14bn, 10-K 905.5M — **gap**: Latest 10-K restates revenue (derivative results moved); our years mix the old and new measures. Not yet checked line by line. (2026-11-25)
- DDC (DDC Enterprise Ltd) FY 2025: ours 39.2M, 20-F 274.0M — **real**: Reports in yuan with a US-dollar translation; we show the dollar figures, EdgarTools compared the yuan. (2026-11-25)
- NIC (Nicolet Bankshares Inc) FY 2023: ours 277.5M, 10-K 42.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- HFWA (Heritage Financial Corp /Wa/) FY 2025: ours 246.1M, 10-K 19.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- HFWA (Heritage Financial Corp /Wa/) FY 2023: ours 243.8M, 10-K 19.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CAC (Camden National Corp) FY 2025: ours 255.8M, 10-K 32.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- MCB (Metropolitan Bank Holding Corp.) FY 2023: ours 250.7M, 10-K 27.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CHCO (City Holding Co) FY 2024: ours 293.6M, 10-K 72.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CHCO (City Holding Co) FY 2023: ours 289.9M, 10-K 69.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- WABC (Westamerica Bancorporation) FY 2025: ours 258.1M, 10-K 37.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CFFN (Capitol Federal Financial, Inc.) FY 2026: ours 235.5M, 10-K 16.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- MBWM (Mercantile Bank Corp) FY 2025: ours 242.7M, 10-K 23.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CPF (Central Pacific Financial Corp) FY 2024: ours 250.5M, 10-K 38.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- MPB (Mid Penn Bancorp Inc) FY 2025: ours 225.9M, 10-K 14.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CPF (Central Pacific Financial Corp) FY 2023: ours 256.7M, 10-K 46.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- MBWM (Mercantile Bank Corp) FY 2024: ours 231.5M, 10-K 22.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- HBT (HBT Financial, Inc.) FY 2025: ours 237.1M, 10-K 31.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- NRIM (Northrim Bancorp Inc) FY 2025: ours 212.8M, 10-K 7.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- GABC (German American Bancorp, Inc.) FY 2024: ours 253.3M, 10-K 48.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- MBWM (Mercantile Bank Corp) FY 2023: ours 225.7M, 10-K 21.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- EQBK (Equity Bancshares Inc) FY 2024: ours 225.0M, 10-K 20.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- GABC (German American Bancorp, Inc.) FY 2023: ours 250.7M, 10-K 50.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CBNK (Capital Bancorp Inc) FY 2025: ours 245.2M, 10-K 45.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- HBT (HBT Financial, Inc.) FY 2023: ours 227.1M, 10-K 28.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- AHR (American Healthcare REIT, Inc.) FY 2023: ours 1.87bn, 10-K 1.67bn — **real**: Total revenues; EdgarTools read resident fees and services, one segment. (2026-11-25)
- HFWA (Heritage Financial Corp /Wa/) FY 2024: ours 216.8M, 10-K 19.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- HBT (HBT Financial, Inc.) FY 2024: ours 224.4M, 10-K 30.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- EQBK (Equity Bancshares Inc) FY 2025: ours 210.1M, 10-K 21.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CFFN (Capitol Federal Financial, Inc.) FY 2025: ours 201.0M, 10-K 16.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CCBG (Capital City Bank Group Inc) FY 2025: ours 254.0M, 10-K 74.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- DDC (DDC Enterprise Ltd) FY 2023: ours 28.9M, 20-F 205.5M — **real**: Reports in yuan with a US-dollar translation; we show the dollar figures, EdgarTools compared the yuan. (2026-11-25)
- BCAL (California BanCorp \ CA) FY 2025: ours 180.2M, 10-K 4.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- HOLO (MicroCloud Hologram Inc.) FY 2023: ours 28.9M, 20-F 203.5M — **real**: Reports in yuan with a US-dollar translation; we show the dollar figures, EdgarTools compared the yuan. (2026-11-25)
- CCBG (Capital City Bank Group Inc) FY 2023: ours 230.6M, 10-K 63.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- PFIS (Peoples Financial Services Corp.) FY 2025: ours 187.7M, 10-K 20.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- MPB (Mid Penn Bancorp Inc) FY 2024: ours 179.2M, 10-K 13.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CCBG (Capital City Bank Group Inc) FY 2024: ours 234.9M, 10-K 69.5M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- ATLC (Atlanticus Holdings Corp) FY 2024: ours 1.15bn, 10-K 1.31bn — **real**: Consumer lender: revenue shown net of interest expense, as for banks; the company's 'total operating revenue' (EdgarTools) is before interest expense. (2026-11-25)
- CBNK (Capital Bancorp Inc) FY 2024: ours 186.2M, 10-K 30.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- MPB (Mid Penn Bancorp Inc) FY 2023: ours 167.0M, 10-K 12.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CFFN (Capitol Federal Financial, Inc.) FY 2024: ours 167.3M, 10-K 15.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CAC (Camden National Corp) FY 2024: ours 177.0M, 10-K 28.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- NRIM (Northrim Bancorp Inc) FY 2024: ours 155.2M, 10-K 6.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FMNB (Farmers National Banc Corp /Oh/) FY 2025: ours 188.6M, 10-K 46.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FMNB (Farmers National Banc Corp /Oh/) FY 2023: ours 179.6M, 10-K 39.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- HBCP (Home Bancorp, Inc.) FY 2025: ours 148.7M, 10-K 12.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CAC (Camden National Corp) FY 2023: ours 163.3M, 10-K 27.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- ACNB (Acnb Corp) FY 2025: ours 151.7M, 10-K 18.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FCBC (First Community Bankshares Inc /Va/) FY 2023: ours 165.1M, 10-K 31.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FCBC (First Community Bankshares Inc /Va/) FY 2024: ours 165.9M, 10-K 32.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FCBC (First Community Bankshares Inc /Va/) FY 2025: ours 167.5M, 10-K 36.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- WBHC (Wilson Bank Holding Co) FY 2025: ours 226.8M, 10-K 357.5M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- INBK (First Internet Bancorp) FY 2024: ours 134.7M, 10-K 4.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FMNB (Farmers National Banc Corp /Oh/) FY 2024: ours 170.1M, 10-K 42.5M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- UNTY (Unity Bancorp Inc /Nj/) FY 2025: ours 131.8M, 10-K 4.5M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- WBHC (Wilson Bank Holding Co) FY 2024: ours 186.3M, 10-K 313.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BCAL (California BanCorp \ CA) FY 2024: ours 127.7M, 10-K 3.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- NRIM (Northrim Bancorp Inc) FY 2023: ours 129.6M, 10-K 5.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- HBCP (Home Bancorp, Inc.) FY 2023: ours 135.3M, 10-K 12.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- HBCP (Home Bancorp, Inc.) FY 2024: ours 134.9M, 10-K 11.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- MRBK (Meridian Corp) FY 2025: ours 126.9M, 10-K 6.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- ALRS (Alerus Financial Corp) FY 2024: ours 222.0M, 10-K 102.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- EQBK (Equity Bancshares Inc) FY 2023: ours 139.9M, 10-K 21.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- PFIS (Peoples Financial Services Corp.) FY 2024: ours 134.3M, 10-K 16.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- ALRS (Alerus Financial Corp) FY 2025: ours 224.4M, 10-K 108.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FMAO (Farmers & Merchants Bancorp Inc) FY 2025: ours 121.4M, 10-K 6.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- INBK (First Internet Bancorp) FY 2025: ours 116.5M, 10-K 4.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- SFST (Southern First Bancshares Inc) FY 2025: ours 118.1M, 10-K 6.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CZNC (Citizens & Northern Corp) FY 2025: ours 122.7M, 10-K 11.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- MRBK (Meridian Corp) FY 2024: ours 112.3M, 10-K 5.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CBAN (Colony Bankcorp Inc) FY 2025: ours 132.2M, 10-K 25.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BWFG (Bankwell Financial Group, Inc.) FY 2025: ours 108.3M, 10-K 2.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- UNTY (Unity Bancorp Inc /Nj/) FY 2024: ours 107.1M, 10-K 3.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BMRC (Bank of Marin Bancorp) FY 2023: ours 105.3M, 10-K 6.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- INBK (First Internet Bancorp) FY 2023: ours 101.0M, 10-K 3.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CZNC (Citizens & Northern Corp) FY 2024: ours 108.3M, 10-K 10.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- NRP (Natural Resource Partners LP) FY 2023: ours 278.7M, 10-K 181.5M — **real**: Revenue from contracts (coal royalties etc.); EdgarTools read a sub-line. The company's "total revenues and other income" also includes equity earnings from its soda ash investment. (2026-11-25)
- ACNB (Acnb Corp) FY 2024: ours 108.3M, 10-K 12.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- NRP (Natural Resource Partners LP) FY 2024: ours 232.4M, 10-K 136.4M — **real**: Revenue from contracts (coal royalties etc.); EdgarTools read a sub-line. The company's "total revenues and other income" also includes equity earnings from its soda ash investment. (2026-11-25)
- ACNB (Acnb Corp) FY 2023: ours 106.8M, 10-K 11.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FMAO (Farmers & Merchants Bancorp Inc) FY 2024: ours 101.5M, 10-K 5.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- PLBC (Plumas Bancorp) FY 2025: ours 98.3M, 10-K 3.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CZNC (Citizens & Northern Corp) FY 2023: ours 104.8M, 10-K 10.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CBAN (Colony Bankcorp Inc) FY 2024: ours 115.5M, 10-K 23.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FMAO (Farmers & Merchants Bancorp Inc) FY 2023: ours 97.3M, 10-K 5.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- OPBK (OP Bancorp) FY 2025: ours 94.7M, 10-K 3.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- PFIS (Peoples Financial Services Corp.) FY 2023: ours 100.9M, 10-K 12.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- WTBA (West Bancorporation Inc) FY 2025: ours 95.2M, 10-K 7.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- SFST (Southern First Bancshares Inc) FY 2024: ours 93.4M, 10-K 5.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BWFG (Bankwell Financial Group, Inc.) FY 2024: ours 87.0M, 10-K 2.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- WBHC (Wilson Bank Holding Co) FY 2023: ours 167.2M, 10-K 250.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- SFST (Southern First Bancshares Inc) FY 2023: ours 87.5M, 10-K 4.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FNLC (First Bancorp, Inc /ME/) FY 2025: ours 94.7M, 10-K 13.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- OPBK (OP Bancorp) FY 2023: ours 82.9M, 10-K 2.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- COSO (CoastalSouth Bancshares, Inc.) FY 2025: ours 82.0M, 10-K 2.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- NWFL (Norwood Financial Corp) FY 2025: ours 87.9M, 10-K 8.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- OPBK (OP Bancorp) FY 2024: ours 82.0M, 10-K 3.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- PLBC (Plumas Bancorp) FY 2024: ours 82.5M, 10-K 3.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- TSBK (Timberland Bancorp Inc) FY 2026: ours 87.3M, 10-K 9.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- OVLY (Oak Valley Bancorp) FY 2025: ours 81.7M, 10-K 3.5M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FCCO (First Community Corp /Sc/) FY 2025: ours 79.0M, 10-K 922,000 — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- MNSB (MainStreet Bancshares, Inc.) FY 2023: ours 80.1M, 10-K 2.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CHMG (Chemung Financial Corp) FY 2024: ours 97.3M, 10-K 20.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- PLBC (Plumas Bancorp) FY 2023: ours 80.5M, 10-K 3.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FXNC (First National Corp /Va/) FY 2025: ours 90.3M, 10-K 14.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- LCNB (Lcnb Corp) FY 2025: ours 92.0M, 10-K 16.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FDBC (Fidelity D & D Bancorp Inc) FY 2025: ours 93.2M, 10-K 18.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CHMG (Chemung Financial Corp) FY 2025: ours 95.1M, 10-K 20.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- TSBK (Timberland Bancorp Inc) FY 2025: ours 82.6M, 10-K 9.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- OVLY (Oak Valley Bancorp) FY 2024: ours 76.6M, 10-K 3.5M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- WTBA (West Bancorporation Inc) FY 2024: ours 79.8M, 10-K 7.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- HNVR (Hanover Bancorp, Inc. /MD) FY 2025: ours 73.3M, 10-K 750,000 — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- WTBA (West Bancorporation Inc) FY 2023: ours 79.1M, 10-K 6.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- MNSB (MainStreet Bancshares, Inc.) FY 2025: ours 73.6M, 10-K 2.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- ALRS (Alerus Financial Corp) FY 2023: ours 168.1M, 10-K 96.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- HWBK (Hawthorn Bancshares, Inc.) FY 2025: ours 80.2M, 10-K 9.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FNRN (First Northern Community Bancorp) FY 2025: ours 73.6M, 10-K 4.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- COSO (CoastalSouth Bancshares, Inc.) FY 2024: ours 69.8M, 10-K 1.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- HNVR (Hanover Bancorp, Inc. /MD) FY 2024: ours 68.4M, 10-K 469,000 — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FNLC (First Bancorp, Inc /ME/) FY 2023: ours 80.6M, 10-K 12.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FNLC (First Bancorp, Inc /ME/) FY 2024: ours 80.3M, 10-K 13.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- TSBK (Timberland Bancorp Inc) FY 2024: ours 75.3M, 10-K 9.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- LCNB (Lcnb Corp) FY 2024: ours 81.2M, 10-K 15.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FNRN (First Northern Community Bancorp) FY 2024: ours 70.4M, 10-K 4.5M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- COFS (Choiceone Financial Services Inc) FY 2025: ours 161.7M, 10-K 227.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FCCO (First Community Corp /Sc/) FY 2024: ours 66.0M, 10-K 952,000 — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FDBC (Fidelity D & D Bancorp Inc) FY 2024: ours 80.9M, 10-K 16.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- MNSB (MainStreet Bancshares, Inc.) FY 2024: ours 65.8M, 10-K 2.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- HWBK (Hawthorn Bancshares, Inc.) FY 2024: ours 72.9M, 10-K 9.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BMRC (Bank of Marin Bancorp) FY 2024: ours 70.2M, 10-K 6.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- LCNB (Lcnb Corp) FY 2023: ours 71.8M, 10-K 12.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FCCO (First Community Corp /Sc/) FY 2023: ours 59.3M, 10-K 963,000 — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- HWBK (Hawthorn Bancshares, Inc.) FY 2023: ours 66.7M, 10-K 8.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- ATLO (Ames National Corp) FY 2025: ours 66.8M, 10-K 9.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FXNC (First National Corp /Va/) FY 2024: ours 68.8M, 10-K 14.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- SFDL (Security Federal Corp) FY 2025: ours 58.7M, 10-K 4.5M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CBNA (Chain Bridge Bancorp Inc) FY 2025: ours 55.0M, 10-K 2.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- STLE (Steele Bancorp Inc) FY 2025: ours 54.5M, 10-K 3.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CBNA (Chain Bridge Bancorp Inc) FY 2024: ours 53.0M, 10-K 2.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- RBKB (Rhinebeck Bancorp, Inc.) FY 2025: ours 53.4M, 10-K 3.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- TYFG (Tri-County Financial Group, Inc.) FY 2025: ours 67.3M, 10-K 17.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CBFV (CB Financial Services, Inc.) FY 2024: ours 51.6M, 10-K 1.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- SLBK (Skyline Bankshares, Inc.) FY 2025: ours 58.2M, 10-K 9.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- SFDL (Security Federal Corp) FY 2024: ours 52.1M, 10-K 4.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- NKSH (National Bankshares Inc) FY 2025: ours 55.6M, 10-K 8.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- COFS (Choiceone Financial Services Inc) FY 2024: ours 92.4M, 10-K 139.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- ATLO (Ames National Corp) FY 2024: ours 54.8M, 10-K 8.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- PBHC (Pathfinder Bancorp, Inc.) FY 2024: ours 50.6M, 10-K 4.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- ASRV (Ameriserv Financial Inc /Pa/) FY 2025: ours 59.3M, 10-K 14.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CSBB (CSB Bancorp, Inc.) FY 2025: ours 49.7M, 10-K 5.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BOTJ (Bank Of The James Financial Group Inc) FY 2025: ours 48.7M, 10-K 4.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- NWFL (Norwood Financial Corp) FY 2024: ours 51.0M, 10-K 7.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FCAP (First Capital Inc) FY 2025: ours 50.6M, 10-K 7.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- PBHC (Pathfinder Bancorp, Inc.) FY 2025: ours 46.8M, 10-K 3.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- TYFG (Tri-County Financial Group, Inc.) FY 2024: ours 58.5M, 10-K 15.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FKYS (First Keystone Corp) FY 2025: ours 45.0M, 10-K 3.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CBFV (CB Financial Services, Inc.) FY 2025: ours 43.5M, 10-K 2.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CBKM (Consumers Bancorp Inc /Oh/) FY 2026: ours 45.8M, 10-K 4.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BOTJ (Bank Of The James Financial Group Inc) FY 2024: ours 44.4M, 10-K 4.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FUSB (First US Bancshares, Inc.) FY 2025: ours 41.0M, 10-K 1.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- NWPP (New Peoples Bankshares Inc) FY 2025: ours 43.1M, 10-K 3.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (Interest expense taken from the non-operating interest tag.) (2026-11-25)
- CSBB (CSB Bancorp, Inc.) FY 2024: ours 44.0M, 10-K 5.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- RVSB (Riverview Bancorp Inc) FY 2025: ours 50.6M, 10-K 11.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FUSB (First US Bancshares, Inc.) FY 2024: ours 39.7M, 10-K 1.2M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- ASRV (Ameriserv Financial Inc /Pa/) FY 2024: ours 54.0M, 10-K 15.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- SLBK (Skyline Bankshares, Inc.) FY 2024: ours 46.8M, 10-K 8.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- NKSH (National Bankshares Inc) FY 2024: ours 45.4M, 10-K 7.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- PROV (Provident Financial Holdings Inc) FY 2026: ours 40.1M, 10-K 2.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- RVSB (Riverview Bancorp Inc) FY 2024: ours 48.3M, 10-K 11.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- PROV (Provident Financial Holdings Inc) FY 2025: ours 39.0M, 10-K 2.4M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FCAP (First Capital Inc) FY 2024: ours 43.4M, 10-K 7.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- NWPP (New Peoples Bankshares Inc) FY 2024: ours 39.8M, 10-K 3.8M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (Interest expense taken from the non-operating interest tag.) (2026-11-25)
- FKYS (First Keystone Corp) FY 2024: ours 39.0M, 10-K 3.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FCAP (First Capital Inc) FY 2023: ours 42.2M, 10-K 7.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- SFNC (Simmons First National Corp) FY 2025: ours 103.2M, 10-K 138.3M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- CBKM (Consumers Bancorp Inc /Oh/) FY 2025: ours 39.6M, 10-K 4.6M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BYFC (Broadway Financial Corp \De\) FY 2025: ours 34.9M, 10-K 184,000 — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BYFC (Broadway Financial Corp \De\) FY 2024: ours 33.3M, 10-K 155,000 — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- COFS (Choiceone Financial Services Inc) FY 2023: ours 80.8M, 10-K 113.9M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- ECBK (ECB Bancorp, Inc. /MD/) FY 2025: ours 33.2M, 10-K 598,000 — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- SRBK (SR Bancorp, Inc.) FY 2026: ours 33.4M, 10-K 1.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- SRBK (SR Bancorp, Inc.) FY 2025: ours 33.3M, 10-K 1.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- AUBN (Auburn National Bancorporation, Inc) FY 2025: ours 32.8M, 10-K 619,000 — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- WETO (Wetour Robotics Ltd) FY 2025: ours 5.0M, 20-F 35.6M — **real**: Reports in yuan with a US-dollar translation; we show the dollar figures, EdgarTools compared the yuan. (2026-11-25)
- RVSB (Riverview Bancorp Inc) FY 2026: ours 43.1M, 10-K 12.5M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- AUBN (Auburn National Bancorporation, Inc) FY 2024: ours 30.6M, 10-K 614,000 — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- JUVF (Juniata Valley Financial Corp) FY 2025: ours 31.1M, 10-K 5.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- RBKB (Rhinebeck Bancorp, Inc.) FY 2024: ours 28.7M, 10-K 3.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- ECBK (ECB Bancorp, Inc. /MD/) FY 2024: ours 26.2M, 10-K 577,000 — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FMFG (Farmers & Merchants Bancshares, Inc.) FY 2025: ours 26.4M, 10-K 1.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- QNTO (Quaint Oak Bancorp, Inc.) FY 2024: ours 26.0M, 10-K 1.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- QNTO (Quaint Oak Bancorp, Inc.) FY 2025: ours 25.1M, 10-K 1.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- JUVF (Juniata Valley Financial Corp) FY 2024: ours 28.8M, 10-K 5.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- BMRC (Bank of Marin Bancorp) FY 2025: ours 29.4M, 10-K 6.5M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FMFG (Farmers & Merchants Bancshares, Inc.) FY 2024: ours 22.6M, 10-K 1.1M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- STLE (Steele Bancorp Inc) FY 2024: ours 18.6M, 10-K 1.5M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- FDSB (Fifth District Bancorp, Inc.) FY 2025: ours 17.3M, 10-K 605,000 — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- WETO (Wetour Robotics Ltd) FY 2026: ours 2.0M, 20-F 13.3M — **real**: Reports in yuan with a US-dollar translation; we show the dollar figures, EdgarTools compared the yuan. (2026-11-25)
- FDSB (Fifth District Bancorp, Inc.) FY 2024: ours 10.1M, 10-K 619,000 — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- SNNF (Seneca Bancorp, Inc.) FY 2025: ours 11.1M, 10-K 2.0M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- SNNF (Seneca Bancorp, Inc.) FY 2024: ours 10.0M, 10-K 1.7M — **real**: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line. (2026-11-25)
- NWGL (CL Workshop Group Ltd) FY 2023: ours 25.5M, 20-F 17.7M — **real**: Total revenue; EdgarTools read the at-a-point-in-time sub-line. (2026-11-25)
- NWGL (CL Workshop Group Ltd) FY 2024: ours 21.5M, 20-F 16.3M — **real**: Total revenue; EdgarTools read the at-a-point-in-time sub-line. (2026-11-25)
- NCRA (Nocera, Inc.) FY 2025: ours 11.0M, 10-K 13.6M — **gap**: Small company; 2024 is on contract revenue ($17.0M), the latest report says $12.1M. Not yet checked. (2026-11-25)

### EdgarTools · Net income differs from the annual report (92)

- IBKR (Interactive Brokers Group, Inc.) FY 2025: ours 984.0M, 10-K 4.36bn — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- IBKR (Interactive Brokers Group, Inc.) FY 2024: ours 755.0M, 10-K 3.41bn — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- FCX (Freeport-Mcmoran Inc) FY 2024: ours 1.89bn, 10-K 4.40bn — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- IBKR (Interactive Brokers Group, Inc.) FY 2023: ours 600.0M, 10-K 2.81bn — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- FCX (Freeport-Mcmoran Inc) FY 2025: ours 2.20bn, 10-K 4.15bn — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- FCX (Freeport-Mcmoran Inc) FY 2023: ours 1.85bn, 10-K 3.75bn — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- THC (Tenet Healthcare Corp) FY 2025: ours 1.41bn, 10-K 2.37bn — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- THC (Tenet Healthcare Corp) FY 2024: ours 3.20bn, 10-K 4.06bn — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- SPG (Simon Property Group Inc.) FY 2025: ours 4.63bn, 10-K 5.36bn — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- THC (Tenet Healthcare Corp) FY 2023: ours 611.0M, 10-K 1.31bn — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- SRE (Sempra) FY 2024: ours 2.86bn, 10-K 3.50bn — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- SDEV (Stablecoin Development Corp) FY 2025: ours -630.8M, 10-K -22.1M — **source**: Its 10-K/A of 29 April 2026 restated 2025 net loss from $22.1M to $630.8M; ours follows the amendment, EdgarTools the original 10-K. The restatement itself not yet checked line by line. (2026-11-28)
- SRE (Sempra) FY 2023: ours 3.08bn, 10-K 3.62bn — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- QSR (Restaurant Brands International Inc.) FY 2023: ours 1.19bn, 10-K 1.72bn — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- ETR (Entergy Corp /De/) FY 2023: ours 2.36bn, 10-K 1.86bn — **real**: Ours equals Entergy's filed net income attributable to Entergy Corporation; EdgarTools read another line. (2026-11-28)
- OPTU (Optimum Communications, Inc.) FY 2025: ours -1.44bn, 10-K -1.87bn — **real**: A later 10-K/A restated the year; ours follows the amendment, EdgarTools the original 10-K. The restatement itself not yet checked line by line. (2026-11-28)
- QSR (Restaurant Brands International Inc.) FY 2024: ours 1.02bn, 10-K 1.45bn — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- ETR (Entergy Corp /De/) FY 2024: ours 1.06bn, 10-K 1.47bn — **real**: Ours equals Entergy's filed net income attributable to Entergy Corporation; EdgarTools read another line. (2026-11-28)
- SPG (Simon Property Group Inc.) FY 2024: ours 2.37bn, 10-K 2.73bn — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- CF (CF Industries Holdings, Inc.) FY 2025: ours 1.46bn, 10-K 1.80bn — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- SPG (Simon Property Group Inc.) FY 2023: ours 2.28bn, 10-K 2.62bn — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- CF (CF Industries Holdings, Inc.) FY 2023: ours 1.53bn, 10-K 1.84bn — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- QSR (Restaurant Brands International Inc.) FY 2025: ours 776.0M, 10-K 1.08bn — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- DDC (DDC Enterprise Ltd) FY 2025: ours -51.0M, 20-F -338.0M — **real**: EdgarTools compared the yuan column; the filer tags yuan and dollars and we show dollars, equal to its USD figures. (2026-11-28)
- CF (CF Industries Holdings, Inc.) FY 2024: ours 1.22bn, 10-K 1.48bn — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- SRE (Sempra) FY 2025: ours 1.84bn, 10-K 2.07bn — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- MLGO (MicroAlgo Inc.) FY 2023: ours -37.6M, 20-F -266.2M — **real**: EdgarTools compared the yuan column; the filer tags yuan and dollars and we show dollars, equal to its USD figures. (2026-11-28)
- IVZ (Invesco Ltd.) FY 2024: ours 538.0M, 10-K 752.4M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- IVZ (Invesco Ltd.) FY 2023: ours -333.7M, 10-K -168.2M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- DDC (DDC Enterprise Ltd) FY 2023: ours -23.4M, 20-F -162.0M — **real**: EdgarTools compared the yuan column; the filer tags yuan and dollars and we show dollars, equal to its USD figures. (2026-11-28)
- DDC (DDC Enterprise Ltd) FY 2024: ours -23.3M, 20-F -157.0M — **real**: EdgarTools compared the yuan column; the filer tags yuan and dollars and we show dollars, equal to its USD figures. (2026-11-28)
- EE (Excelerate Energy, Inc.) FY 2025: ours 39.2M, 10-K 167.0M — **real**: Up-C structure: ours is the profit for Class A shareholders (filed $39.2M for 2025); EdgarTools read the consolidated figure including the LLC unit holders. (2026-11-28)
- FBYD (Falcon's Beyond Global, Inc.) FY 2024: ours 22.1M, 10-K 149.5M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- EE (Excelerate Energy, Inc.) FY 2024: ours 32.9M, 10-K 153.0M — **real**: Up-C structure: ours is the profit for Class A shareholders (filed $39.2M for 2025); EdgarTools read the consolidated figure including the LLC unit holders. (2026-11-28)
- MLGO (MicroAlgo Inc.) FY 2025: ours 18.1M, 20-F 127.6M — **real**: EdgarTools compared the yuan column; the filer tags yuan and dollars and we show dollars, equal to its USD figures. (2026-11-28)
- IVZ (Invesco Ltd.) FY 2025: ours -281.7M, 10-K -174.8M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- CMI (Cummins Inc) FY 2023: ours 735.0M, 10-K 840.0M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- HGTY (Hagerty, Inc.) FY 2025: ours 49.0M, 10-K 149.2M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- AR (ANTERO RESOURCES Corp) FY 2023: ours 198.4M, 10-K 297.3M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- EE (Excelerate Energy, Inc.) FY 2023: ours 30.4M, 10-K 126.8M — **real**: Up-C structure: ours is the profit for Class A shareholders (filed $39.2M for 2025); EdgarTools read the consolidated figure including the LLC unit holders. (2026-11-28)
- BALY (Bally's Corp) FY 2024: ours -567.8M, 10-K -650.1M — **real**: Every filing tags 2024 net loss as -$567.8M; EdgarTools read another line (-$650.1M). (2026-11-28)
- EVC (Entravision Communications Corp) FY 2024: ours -148.9M, 10-K -70.3M — **real**: EdgarTools read profit from continuing operations; ours is net income including discontinued operations, as filed. (2026-11-28)
- DOW (Dow Inc.) FY 2023: ours 589.0M, 10-K 660.0M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- HOLO (MicroCloud Hologram Inc.) FY 2023: ours -11.6M, 20-F -81.6M — **real**: EdgarTools compared the yuan column; the filer tags yuan and dollars and we show dollars, equal to its USD figures. (2026-11-28)
- SBDS (Solo Brands, Inc.) FY 2024: ours -113.4M, 10-K -180.2M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- POWW (Outdoor Holding Co) FY 2025: ours -130.8M, 10-K -65.2M — **real**: EdgarTools read profit from continuing operations; ours is net income including discontinued operations, as filed. (2026-11-28)
- HGTY (Hagerty, Inc.) FY 2024: ours 17.0M, 10-K 78.3M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- INFQ (Infleqtion, Inc.) FY 2024: ours -55.7M, 10-K -51,910 — **gap**: The 10-K for 2025 is the SPAC's own (Churchill Capital Corp X; 2024 from its inception, -$51,910); a 2026 10-Q gives Infleqtion's 2024 loss of $55.7M. Our years mix the two. Not yet checked. (2026-11-28)
- HOLO (MicroCloud Hologram Inc.) FY 2024: ours -9.0M, 20-F -64.2M — **real**: EdgarTools compared the yuan column; the filer tags yuan and dollars and we show dollars, equal to its USD figures. (2026-11-28)
- FLUT (Flutter Entertainment plc) FY 2024: ours 109.0M, 10-K 162.0M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- CLF (Cleveland-Cliffs Inc.) FY 2023: ours 385.0M, 10-K 436.0M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- MLGO (MicroAlgo Inc.) FY 2024: ours 7.3M, 20-F 52.4M — **real**: EdgarTools compared the yuan column; the filer tags yuan and dollars and we show dollars, equal to its USD figures. (2026-11-28)
- FIP (FTAI Infrastructure Inc.) FY 2025: ours -107.2M, 10-K -152.1M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- SBDS (Solo Brands, Inc.) FY 2025: ours -101.3M, 10-K -145.4M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- HOLO (MicroCloud Hologram Inc.) FY 2025: ours -7.0M, 20-F -50.2M — **real**: EdgarTools compared the yuan column; the filer tags yuan and dollars and we show dollars, equal to its USD figures. (2026-11-28)
- FIP (FTAI Infrastructure Inc.) FY 2024: ours -223.6M, 10-K -266.1M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- FIP (FTAI Infrastructure Inc.) FY 2023: ours -121.3M, 10-K -159.8M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- AR (ANTERO RESOURCES Corp) FY 2024: ours 57.2M, 10-K 93.7M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- RR (Richtech Robotics Inc.) FY 2025: ours -49.1M, 10-K -15.8M — **real**: A later 10-K/A restated the year; ours follows the amendment, EdgarTools the original 10-K. The restatement itself not yet checked line by line. (2026-11-28)
- TWFG (TWFG, Inc.) FY 2025: ours 8.0M, 10-K 41.2M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- CLPR (Clipper Realty Inc.) FY 2025: ours -19.9M, 10-K -52.3M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- VRTS (Virtus Investment Partners, Inc.) FY 2024: ours 121.7M, 10-K 152.5M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- ENHA (Enhanced Group Inc.) FY 2025: ours -26.7M, 10-K 2.6M — **source**: EdgarTools read the 10-K of the listing shell (2025 profit $2.6M from trust interest); ours is the combined company's 2025 from its S-1. Not yet checked line by line. (2026-11-28)
- WETO (Wetour Robotics Ltd) FY 2026: ours -4.6M, 20-F -31.1M — **real**: EdgarTools compared the yuan column; the filer tags yuan and dollars and we show dollars, equal to its USD figures. (2026-11-28)
- KRC (Kilroy Realty Corp) FY 2023: ours 212.2M, 10-K 238.3M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- TXNM (Txnm Energy Inc) FY 2023: ours 88.3M, 10-K 106.9M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- TXNM (Txnm Energy Inc) FY 2025: ours 151.9M, 10-K 169.8M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- EVC (Entravision Communications Corp) FY 2023: ours -15.4M, 10-K -33.1M — **real**: EdgarTools read profit from continuing operations; ours is net income including discontinued operations, as filed. (2026-11-28)
- KRP (Kimbell Royalty Partners, LP) FY 2023: ours 66.5M, 10-K 83.0M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- REX (REX AMERICAN RESOURCES Corp) FY 2023: ours 60.9M, 10-K 75.9M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- SMA (SmartStop Self Storage REIT, Inc.) FY 2023: ours -2.7M, 10-K 11.6M — **real**: Ours is the filed net loss attributable to common stockholders (NetIncomeLoss); EdgarTools read the operating partnership's consolidated figure. (2026-11-28)
- REX (REX AMERICAN RESOURCES Corp) FY 2024: ours 58.2M, 10-K 71.5M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- SMC (Summit Midstream Corp) FY 2023: ours -51.5M, 10-K -38.9M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- SMA (SmartStop Self Storage REIT, Inc.) FY 2024: ours -18.4M, 10-K -5.9M — **real**: Ours is the filed net loss attributable to common stockholders (NetIncomeLoss); EdgarTools read the operating partnership's consolidated figure. (2026-11-28)
- AMCX (AMC Global Media Inc.) FY 2025: ours 89.4M, 10-K 101.8M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- REX (REX AMERICAN RESOURCES Corp) FY 2025: ours 83.0M, 10-K 95.1M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- WETO (Wetour Robotics Ltd) FY 2025: ours -1.7M, 20-F -12.5M — **real**: EdgarTools compared the yuan column; the filer tags yuan and dollars and we show dollars, equal to its USD figures. (2026-11-28)
- VTR (Ventas, Inc.) FY 2023: ours -41.0M, 10-K -30.3M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- BTU (Peabody Energy Corp) FY 2025: ours -52.9M, 10-K -42.5M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- TTEC (TTEC Holdings, Inc.) FY 2023: ours 8.4M, 10-K 18.3M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- DCO (Ducommun Inc /De/) FY 2024: ours 21.7M, 10-K 31.5M — **real**: A later 10-K/A restated the year; ours follows the amendment, EdgarTools the original 10-K. The restatement itself not yet checked line by line. (2026-11-28)
- NXPL (NextPlat Corp) FY 2024: ours -14.0M, 10-K -22.5M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- GLTK (GlobalTech Corp) FY 2025: ours -11.6M, 10-K -3.1M — **real**: A later 10-K/A restated the year; ours follows the amendment, EdgarTools the original 10-K. The restatement itself not yet checked line by line. (2026-11-28)
- HGTY (Hagerty, Inc.) FY 2023: ours 20.2M, 10-K 28.2M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- GPUS (Hyperscale Data, Inc.) FY 2024: ours -56.2M, 10-K -62.5M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- DCO (Ducommun Inc /De/) FY 2025: ours -37.4M, 10-K -33.9M — **real**: A later 10-K/A restated the year; ours follows the amendment, EdgarTools the original 10-K. The restatement itself not yet checked line by line. (2026-11-28)
- MKZR (MacKenzie Realty Capital, Inc.) FY 2026: ours -17.5M, 10-K -14.1M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- BLGO (Biolargo, Inc.) FY 2025: ours -11.8M, 10-K -15.2M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- GEG (Great Elm Group, Inc.) FY 2025: ours 12.9M, 10-K 15.6M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)
- EONR (EON Resources Inc.) FY 2025: ours -7.5M, 10-K -10.1M — **real**: A later 10-K/A restated the year; ours follows the amendment, EdgarTools the original 10-K. The restatement itself not yet checked line by line. (2026-11-28)
- NABL (N-able, Inc.) FY 2025: ours -18.8M, 10-K -17.0M — **real**: A later 10-K/A restated the year; ours follows the amendment, EdgarTools the original 10-K. The restatement itself not yet checked line by line. (2026-11-28)
- STSR (Strategic Student & Senior Housing Trust, Inc.) FY 2023: ours -11.1M, 10-K -9.8M — **real**: EdgarTools read the group profit including minority holders (ProfitLoss); ours is the profit for the company's shareholders (NetIncomeLoss), as filed. (2026-11-28)

## Decisions that no longer match anything

The finding has gone (the data changed). Remove the line from the decisions file, or mark it `fixed`.

- Revenue differs from the annual report · SLF — real: IFRS 17 total revenue (ifrs-full:Revenue); EdgarTools read insurance revenue, one line of it.
- Revenue differs from the annual report · WWW — real: EdgarTools put the figures under the wrong years (2023 revenue $2.24bn, 2024 $1.76bn, 2025 $1.87bn as tagged).
- Revenue differs from the annual report · GEF — real: Fiscal-year change: EdgarTools paired a column with the wrong year end; ours is the tagged net sales for each year.
- Revenue differs from the annual report · NHC — real: EdgarTools put the figures under the wrong years; ours is the tagged total for each year.
- Revenue differs from the annual report · EBMT — real: Bank: revenue is net interest income + non-interest income, equal to the filed figures for that year; EdgarTools read only the non-interest income or fee line.
- Revenue differs from the annual report · ELMES — real: Total revenues as tagged; EdgarTools read a sub-line.
- Revenue differs from the annual report · NTWK — real: Total consolidated revenues as tagged for the year; EdgarTools paired another year's column.
- Net income differs from the annual report · CMP — real: EdgarTools read zero (2024-25) and a sub-line (2023); ours is the filed net income, 2023 as restated in the 10-K/A.
- Net income differs from the annual report · ELMES — real: EdgarTools put the figures under the wrong years; each of our years equals the filed figure for that year.
- Net income differs from the annual report · GEF — real: EdgarTools put the figures under the wrong years; each of our years equals the filed figure for that year.
- Net income differs from the annual report · LEVI — real: EdgarTools put the figures under the wrong years; each of our years equals the filed figure for that year.
- Net income differs from the annual report · NHC — real: EdgarTools put the figures under the wrong years; each of our years equals the filed figure for that year.
- Net income differs from the annual report · WWW — real: EdgarTools put the figures under the wrong years; each of our years equals the filed figure for that year.
- Annual figures missing, quarters only · ELMT — real: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K.
- Annual figures missing, quarters only · MAIR — real: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K.
- Annual figures missing, quarters only · QNT — real: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K.
- Annual figures missing, quarters only · RNA — real: No annual report yet under this SEC registration: listed, spun off or registered in 2025-26, or reorganised under a new holding company. Quarters only until its first 10-K.
- Out of date · ESOA — source: The SEC's company facts carry no annual figures after FY2022, though its 10-Ks continue; the annual report's figures can't be checked against them, so they aren't used.
- Out of date · FLUX.BR — gap: Since 2024 its revenue is tagged under its own concept (flux:OperatingRevenue), which the import doesn't read yet (CP-49).
- Revenue jumps 10× in a year · YYAI · FY 2020 686,179 → FY 2021 10.8M — real: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked.
- Revenue jumps 10× in a year · TCRT · FY 2017 15.9M → FY 2018 146,000 — real: Collaboration revenue ended after 2017 (the 10-Ks' own lines, before and after the ASC 606 change of concept).
- Revenue jumps 10× in a year · AWHL · FY 2022 8.2M → FY 2023 87.0M — real: Both figures are as the company tags them in its 10-Ks, on the same revenue line; the cause for this company not yet checked.
- Revenue jumps 10× in a year · FENC · FY 2022 1.8M → FY 2023 23.8M — real: Both figures are in the same 10-K on the same revenue line, so the change is the company's own (licence or milestone revenue, a first launch, a sale or an acquisition); the cause for this company not yet checked.

## Figures set by hand (7)

From `data/curated/financial-corrections.csv`; the site shows these instead of the imported figures.

- RYM FY 2024: revenue 18,000 — 2025 10-K: 2024 revenue from continuing operations as restated, $18 thousand (Revenues); kept as filed so the 1,000x cleanup leaves it.
- SEAT FY 2023: revenue 712,879,000 — 2025 10-K income statement: total revenues. The SEC's figures carry only contract revenue ($597.4M).
- SEAT FY 2024: revenue 775,586,000 — 2025 10-K income statement: total revenues. The SEC's figures carry only contract revenue ($647.9M).
- SEAT FY 2025: revenue 570,776,000 — 2025 10-K income statement: total revenues. The SEC's figures carry only contract revenue ($450.5M).
- TIPT FY 2023: revenue 2,118,000 — 2025 10-K, restated with Fortegra (insurance) as discontinued: revenues from continuing operations. The import had a sub-line ($341.4M).
- TIPT FY 2024: revenue 1,520,000 — 2025 10-K, restated with Fortegra (insurance) as discontinued: revenues from continuing operations. The import had a sub-line ($341.5M).
- TIPT FY 2025: revenue 488,000 — 2025 10-K: revenues from continuing operations $488 thousand (operating expenses $47.2M, operating loss $46.7M); kept so the 1,000x cleanup leaves it.

