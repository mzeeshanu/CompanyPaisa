# Tax on executive pay: cash and shares

The rules behind the tax example in the Executive pay chapter (CP-200, CP-201). Written 28 December 2026 for **tax year 2026**, a single person, US only.

**Not checked by a tax professional yet.** Someone with tax knowledge should read this before the chapter is switched on.

The figures are in [`data/curated/tax-rules-us.json`](../data/curated/tax-rules-us.json), each with its source. The calculator is `src/CompanyPaisa.Core/Features/ShareTax`.

## The rules in plain words

| Pay | When it is taxed | How |
|---|---|---|
| Salary, bonus, cash incentives | When paid | Federal income tax (10% to 37%), Social Security (6.2% up to $184,500), Medicare (1.45%, and 0.9% more above $200,000), state tax |
| Shares given as pay | When the person fully owns them, not when promised | On their value that day, exactly like cash. Due even if none are sold |
| Most stock options (nonstatutory) | When used | The share's value minus the price paid is taxed like cash |
| Incentive stock options | When the shares are sold | Can be taxed as a gain only, if held long enough. Using them can bring the alternative minimum tax |
| A later rise in the share price | When sold | Held over a year: 0%, 15% or 20%, plus 3.8% on investment income above $200,000 of income. Most states tax it like other income |

**What follows:** shares aren't taxed less than cash when they arrive. Only what they gain afterwards is taxed at a lower rate, and shares bought with taxed cash would get the same rate.

Two more facts, not used in the calculator:

- **Held back is not the same as owed.** Employers hold back 22% from bonuses and shares, and 37% on the part above $1 million in a year ([Publication 15 for 2026](https://www.irs.gov/pub/irs-prior/p15--2026.pdf)). Someone in the 37% bracket with less than that can owe more later.
- **The company's side.** A public company can't deduct pay above $1 million a year for its top executives, in cash or in shares ([IRS Notice 2018-68](https://www.irs.gov/pub/irs-drop/n-18-68.pdf)).

## What the example assumes

- One case only: married couples and stock options are not worked out.
- A single person with the standard deduction ($16,100), and no other income, deductions or credits.
- State deductions and exemptions, and city taxes such as New York City's, are left out.
- The amount comes on top of the year's cash pay, so it is taxed at the highest rates that person reaches.
- The tax on the shares is paid out of the shares. The rest is kept, then sold more than a year later, in a year with the same cash pay.
- A loss gives nothing back. In practice it can lower the tax on other gains.
- The state is the one where the company has its head office. Filings don't say where an executive lives or pays tax.
- The example starts from the typical executive of the place, or of the company's home state. It is never a named person's tax.

## States

| State | Tax on pay in 2026 | Notes |
|---|---|---|
| California | 1% to 13.3%, plus 1.3% disability insurance on all wages | Thresholds are those of the state's 2026 withholding tables |
| Colorado | 4.4% | A measure for graduated rates was on the November 2026 ballot: check before using this for 2027 |
| Florida, Texas | None | |
| Georgia | 4.99% | Lowered in May 2026 for the whole year |
| Illinois | 4.95% | |
| Massachusetts | 5%, and 9% above $1,107,750 | |
| New Jersey | 1.4% to 10.75% | |
| New York | 3.9% to 10.9% | Above $107,650 the benefit of the lower rates is taken back |
| North Carolina | 3.99% | |
| Pennsylvania | 3.07% | |
| Utah | 4.45% | |
| Virginia | 2% to 5.75% | |
| Washington | None | 7% on long-term gains above $290,000, and 9.9% above a further $1 million. A 9.9% income tax above $1 million starts in 2028 |

For any other state the page shows federal tax only, and says so.

Three sources refuse automated reading, so they were read another way:

- **California:** the Franchise Tax Board's site wasn't used. The rates come from the Legislative Analyst and the employment department's tables, which are printed at 1.1 times the rates.
- **Massachusetts:** the 2026 threshold was read from the revenue department's page through a web search. The rest is from the law itself.
- **Colorado:** the rate is from the legislature's 2026 ballot booklet, not the revenue department.

## Checked against

The tests in `ShareTaxTests.cs` use amounts the authorities print themselves: the IRS 2026 table, New York's worksheets, New Jersey's rate schedule and California's withholding table.

## A new tax year

1. Read every source again for the new year. The IRS publishes the new figures in October or November; states follow until January.
2. Change the figures, `taxYear` and `readOn` in the rates file. Keep the sources with them.
3. Update the test amounts from the new tables. They should fail until you do.

**Already known for 2027:** the Social Security limit rises to $192,300, and California's disability insurance to 1.4%. Check whether Colorado's rate changed.

## Other countries

None is worth doing now. Only the UK has some pay data, and its split between salary, bonus and shares adds up for only part of the rows.
