# Openings feed, version 1

Company Paisa's job ads as files other systems can read. First reader: AnyJobHere, which reads this instead of the same boards again.

```bash
dotnet run --project tools/CompanyPaisa.Importer -- --postings feed      # read the boards, write openings and companies
dotnet run --project tools/CompanyPaisa.Importer -- --postings history   # write every ad ever seen (no reading)
```

The files go to `Importer:Postings:FeedPath` (`data/cache/postings/feed`, not in git). Each is gzipped JSON Lines: one JSON
object a line, told apart by `type`. A field without a value is left out. A file appears when it is finished, and its last line is
`end`; one without it was cut short and must not be trusted. A change that breaks a reader gets a new version in the file name;
new fields may appear at any time.

To read only some hiring systems: `Importer__Postings__Systems__0=greenhouse`.

## openings-v1.jsonl.gz

| Line | Fields |
|---|---|
| `run` | `startedAt` |
| `board` | `system`, `board`, `host` (Workday), `companyId`, `company`, `readAt`, `problem`, `listed`, `openings` |
| `end` | `finishedAt`, `boardCount`, `incompleteBoardCount`, `openingCount` |

- **`problem`** is there when the read didn't get everything: `unreachable` or `cutShort`. Then a missing ad may well still be open.
  Only a board without a problem says which ads are gone.
- **`listed`** has the ids of all US ads on the board.
- **`openings`** has details of the ads read in this run: `id`, `title`, `places`, `url`, `payFrom`, `payTo` (US dollars a year),
  `postedAt`, `workMode` (`remote`, `hybrid`, `onSite`), `text` (plain text, "- " before list items). Greenhouse, Lever and Ashby
  give every ad every time. Workday and SmartRecruiters ads are read once, so an ad seen in an earlier run is in `listed` only.

## companies-v1.jsonl.gz

First a `salarySource` line for each kind of `salaries`: `source` (`h1b` or `postings`), `from` and `to` (the first and last day of
the filings or ads), and `name`, who published them.

Then a `company` line for each US-listed company: `companyId`, `name`, `ticker`, `exchange`, `website`, `careersUrl`, `sector`, `industry`,
`employees`, `jobBoard` (`system`, `board`, `host`), `headquarters`, `currency`, `years` (revenue and net income), `medianEmployeePay` by year, and `salaries` by job title
(`source` is `h1b` for visa filings, `postings` for job ads). Then `end`.

## history-v1.jsonl.gz

A `seen` line for each ad ever seen: `system`, `board`, `companyId`, `id`, `title`, `places`, `url`, `payFrom`, `payTo`, `firstSeen`,
`lastSeen` (days). It has no text and no posted date: they weren't kept. Then `end`.
