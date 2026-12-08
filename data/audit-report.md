# Audit report

Every published SEC annual figure checked against the archived filings by four readers that share no code (ADR 0002; CP-108). Run 2026-12-08 on published data anz-2026.12.02+eu-2026.12.02+pk-2026.09.19+sec-2026.12.08+uk-2026.12.02. Report only: nothing is blocked.

Readers: **A** company facts as filed, **B** the income statement as printed, **C** EdgarTools, **D** the SEC's Financial Statement Data Sets. A filing's figure counts when B shows it or two readers agree on it (within 0.5%); ours is judged against every filing for the year, so a restated year is still verified.

| Verdict | Revenue | of which by design | Net income | of which by design |
|---|---:|---:|---:|---:|
| Verified | 30,331 |  | 33,057 |  |
| OtherLine | 170 |  | 14 |  |
| Differs | 699 | 643 | 239 | 210 |
| Ballooned | 1,351 | 1,329 | 44 | 25 |
| Shrunk | 801 | 750 | 118 | 84 |
| Disputed | 101 | 82 | 5 |  |
| Missing | 146 |  | 416 |  |
| Unsupported | 24 |  | 2 |  |
| NotCovered | 91 |  | 89 |  |

Revenue: 30,331 of 33,477 published years inside the archive verified (90.6%).
Net income: 33,057 of 33,479 published years inside the archive verified (98.7%).

Stage 4: for 129 company-years the site shows the filing's own figure, where the readers agreed on it and the import differed (the `filing_figures` table; the auditor's publish command). They count as verified above.

## Years gone since the last audit

None.

## Our own figures: rules

Verified figures that a rule about our own data flags (revenue below net income). Quarters that don't add up to the year are the validator's check, which matches each off-calendar year's quarters properly.

| Company | Measure | Year | Ours | Rule |
|---|---|---:|---:|---|
| AAMI | Revenue | 2021 | 523.8M | revenue below net income |
| ABEO | Revenue | 2025 | 5.8M | revenue below net income |
| ACB | Revenue | 2018 | 55.2M | revenue below net income |
| ACIC | Revenue | 2023 | 264.4M | revenue below net income |
| ACTG | Revenue | 2020 | 29.8M | revenue below net income |
| ACTG | Revenue | 2021 | 88.0M | revenue below net income |
| ADVB | Revenue | 2026 | 127,637 | revenue below net income |
| AGIO | Revenue | 2024 | 36.5M | revenue below net income |
| AIFA | Revenue | 2021 | 5.0M | revenue below net income |
| AISP | Revenue | 2023 | 12.3M | revenue below net income |
| AISP | Revenue | 2025 | 15.3M | revenue below net income |
| AITX | Revenue | 2018 | 114,671 | revenue below net income |
| AIV | Revenue | 2025 | 138.5M | revenue below net income |
| AMPY | Revenue | 2023 | 307.6M | revenue below net income |
| ANG-PD | Revenue | 2022 | 1.4bn | revenue below net income |
| APYX | Revenue | 2018 | 16.7M | revenue below net income |
| ARL | Revenue | 2018 | 149.9M | revenue below net income |
| ARL | Revenue | 2022 | 37.5M | revenue below net income |
| ARQ | Revenue | 2016 | 50.6M | revenue below net income |
| ARQ | Revenue | 2018 | 23.9M | revenue below net income |
| ASTI | Revenue | 2020 | 66,613 | revenue below net income |
| ATEX | Revenue | 2026 | 6.5M | revenue below net income |
| AUPH | Revenue | 2025 | 283.1M | revenue below net income |
| AZTA | Revenue | 2019 | 334.2M | revenue below net income |
| AZTA | Revenue | 2022 | 555.5M | revenue below net income |
| BATL | Revenue | 2017 | 378.0M | revenue below net income |
| BHM | Revenue | 2021 | 14.6M | revenue below net income |
| BIO | Revenue | 2020 | 2.5bn | revenue below net income |
| BIO | Revenue | 2021 | 2.9bn | revenue below net income |
| BLMH | Revenue | 2024 | 13.0M | revenue below net income |
| BRT | Revenue | 2018 | 23.4M | revenue below net income |
| BTE | Revenue | 2021 | 1.5bn | revenue below net income |
| CCOI | Revenue | 2023 | 940.9M | revenue below net income |
| CDR-PB | Revenue | 2022 | 34.3M | revenue below net income |
| CELZ | Revenue | 2021 | 87,754 | revenue below net income |
| CHRS | Revenue | 2024 | 26.4M | revenue below net income |
| CHRS | Revenue | 2025 | 42.2M | revenue below net income |
| CKX | Revenue | 2021 | 744,545 | revenue below net income |
| CKX | Revenue | 2025 | 838,543 | revenue below net income |
| CMCT | Revenue | 2017 | 236.1M | revenue below net income |
| CMCT | Revenue | 2019 | 140.0M | revenue below net income |
| CME | Revenue | 2017 | 3.6bn | revenue below net income |
| COO | Revenue | 2021 | 2.9bn | revenue below net income |
| CRON | Revenue | 2019 | 23.8M | revenue below net income |
| CTO | Revenue | 2017 | 38.7M | revenue below net income |
| CTO | Revenue | 2019 | 44.9M | revenue below net income |
| CTO | Revenue | 2020 | 56.4M | revenue below net income |
| DBRHP | Revenue | 2025 | 94.0M | revenue below net income |
| DHTI | Revenue | 2019 | 72,155 | revenue below net income |
| DJCO | Revenue | 2021 | 49.9M | revenue below net income |
| DJCO | Revenue | 2024 | 69.9M | revenue below net income |
| DJCO | Revenue | 2025 | 87.7M | revenue below net income |
| DJT | Revenue | 2022 | 1.5M | revenue below net income |
| DNN | Revenue | 2023 | 1.9M | revenue below net income |
| DOMH | Revenue | 2018 | 28,000 | revenue below net income |
| DTST | Revenue | 2025 | 1.4M | revenue below net income |
| EBAY | Revenue | 2021 | 10.4bn | revenue below net income |
| ELUT | Revenue | 2025 | 12.3M | revenue below net income |
| ENSC | Revenue | 2020 | 3.9M | revenue below net income |
| ETST | Revenue | 2022 | 14,123 | revenue below net income |
| EVFM | Revenue | 2023 | 18.2M | revenue below net income |
| FBYD | Revenue | 2024 | 6.7M | revenue below net income |
| FCPT | Revenue | 2016 | 124.0M | revenue below net income |
| FIG | Revenue | 2023 | 504.9M | revenue below net income |
| FPI | Revenue | 2024 | 58.2M | revenue below net income |
| FREVS | Revenue | 2022 | 31.3M | revenue below net income |
| FRPH | Revenue | 2017 | 15.6M | revenue below net income |
| FRPH | Revenue | 2018 | 22.0M | revenue below net income |
| FUBO | Revenue | 2017 | 41,000 | revenue below net income |
| GAIA | Revenue | 2016 | 17.2M | revenue below net income |
| GBR | Revenue | 2020 | 101,000 | revenue below net income |
| GDC | Revenue | 2020 | 591,455 | revenue below net income |
| GEG | Revenue | 2023 | 8.7M | revenue below net income |
| GEN | Revenue | 2020 | 2.5bn | revenue below net income |
| GROW | Revenue | 2021 | 21.7M | revenue below net income |
| HKHC | Revenue | 2024 | 55.8M | revenue below net income |
| ILLR | Revenue | 2021 | 11.5M | revenue below net income |
| IMMR | Revenue | 2023 | 33.9M | revenue below net income |
| INBX | Revenue | 2024 | 200,000 | revenue below net income |
| INVE | Revenue | 2024 | 26.6M | revenue below net income |
| IRWD | Revenue | 2021 | 413.8M | revenue below net income |
| IVT | Revenue | 2016 | 242.7M | revenue below net income |
| KUST | Revenue | 2021 | 21.4M | revenue below net income |
| KYNB | Revenue | 2025 | 6.4M | revenue below net income |
| LAWIL | Revenue | 2022 | 2.5bn | revenue below net income |
| LBRA | Revenue | 2025 | 48.3M | revenue below net income |
| LCTX | Revenue | 2016 | 5.9M | revenue below net income |
| LGL | Revenue | 2021 | 1.4M | revenue below net income |
| LGND | Revenue | 2019 | 120.3M | revenue below net income |
| LODE | Revenue | 2020 | 201,700 | revenue below net income |
| LODE | Revenue | 2023 | 1.3M | revenue below net income |
| MCRB | Revenue | 2025 | 789,000 | revenue below net income |
| MCUJF | Revenue | 2017 | 27.1M | revenue below net income |
| MNTS | Revenue | 2021 | 330,000 | revenue below net income |
| MPT | Revenue | 2018 | 784.5M | revenue below net income |
| MRDN | Revenue | 2017 | 120,000 | revenue below net income |
| MRDN | Revenue | 2019 | 452,771 | revenue below net income |
| NCMI | Revenue | 2023 | 165.2M | revenue below net income |
| NL | Revenue | 2017 | 112.0M | revenue below net income |
| NORD | Revenue | 2019 | 3,346 | revenue below net income |
| NUTX | Revenue | 2017 | 23,166 | revenue below net income |
| NVTS | Revenue | 2022 | 37.9M | revenue below net income |
| OBE | Revenue | 2022 | 771.0M | revenue below net income |
| OGI | Revenue | 2018 | 12.4M | revenue below net income |
| OMEX | Revenue | 2023 | 803,799 | revenue below net income |
| OMEX | Revenue | 2024 | 768,677 | revenue below net income |
| ORMP | Revenue | 2023 | 1.3M | revenue below net income |
| ORMP | Revenue | 2025 | 2.0M | revenue below net income |
| OSG | Revenue | 2022 | 53.6M | revenue below net income |
| PAVM | Revenue | 2024 | 3.0M | revenue below net income |
| PAVM | Revenue | 2025 | 71,000 | revenue below net income |
| PCYO | Revenue | 2021 | 17.1M | revenue below net income |
| PDYN | Revenue | 2025 | 5.2M | revenue below net income |
| PGEN | Revenue | 2022 | 26.9M | revenue below net income |
| PKE | Revenue | 2018 | 51.1M | revenue below net income |
| PLAG | Revenue | 2018 | 6.8M | revenue below net income |
| PLAG | Revenue | 2019 | 1.1M | revenue below net income |
| PPSI | Revenue | 2024 | 22.9M | revenue below net income |
| PRSU | Revenue | 2024 | 366.5M | revenue below net income |
| PSA | Revenue | 2022 | 4.2bn | revenue below net income |
| RCAT | Revenue | 2017 | 933 | revenue below net income |
| RIGL | Revenue | 2025 | 294.3M | revenue below net income |
| RPRX | Revenue | 2019 | 1.8bn | revenue below net income |
| RXST | Revenue | 2020 | 14.7M | revenue below net income |
| SAFE | Revenue | 2019 | 273.7M | revenue below net income |
| SAFX | Revenue | 2025 | 20.8M | revenue below net income |
| SCNX | Revenue | 2024 | 136,643 | revenue below net income |
| SENS | Revenue | 2022 | 16.4M | revenue below net income |
| SEPN | Revenue | 2023 | 151,000 | revenue below net income |
| SER | Revenue | 2023 | 3.2M | revenue below net income |
| SHEN | Revenue | 2021 | 245.2M | revenue below net income |
| SITC | Revenue | 2024 | 277.5M | revenue below net income |
| SITC | Revenue | 2025 | 123.6M | revenue below net income |
| SLAB | Revenue | 2021 | 720.9M | revenue below net income |
| SLDP | Revenue | 2021 | 2.7M | revenue below net income |
| SOWG | Revenue | 2016 | 1.0M | revenue below net income |
| SOWG | Revenue | 2019 | 466,595 | revenue below net income |
| STLY | Revenue | 2021 | 2.4M | revenue below net income |
| STRS | Revenue | 2021 | 28.2M | revenue below net income |
| STRS | Revenue | 2022 | 37.5M | revenue below net income |
| TCI | Revenue | 2018 | 149.1M | revenue below net income |
| TCI | Revenue | 2022 | 36.7M | revenue below net income |
| TIPT | Revenue | 2023 | 2.1M | revenue below net income |
| TIPT | Revenue | 2024 | 1.5M | revenue below net income |
| TIPT | Revenue | 2025 | 488,000 | revenue below net income |
| TRAW | Revenue | 2025 | 2.8M | revenue below net income |
| TXMD | Revenue | 2022 | 70.0M | revenue below net income |
| UHT | Revenue | 2021 | 84.2M | revenue below net income |
| UUUU | Revenue | 2023 | 37.9M | revenue below net income |
| VISN | Revenue | 2025 | 1.9bn | revenue below net income |
| VNO | Revenue | 2019 | 1.9bn | revenue below net income |
| WKHS | Revenue | 2020 | 1.4M | revenue below net income |
| XOS | Revenue | 2021 | 5.0M | revenue below net income |

## Ballooned (1,395)

Ours is more than 10% above what two or more readers agree the filing says.

Causes the rules recognised: a lender (1,329); ours is the filing's us-gaap:Revenues, not the readers' headline (44); between the group's profit and the common shareholders' line (25); ours is the filing's us-gaap:RevenuesNetOfInterestExpense, not the readers' headline (10); ours is the filing's us-gaap:ProfitLoss, not the readers' headline (8); ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline (6); ours is the filing's us-gaap:InterestAndDividendIncomeOperating, not the readers' headline (6); ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline (5); ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline (4); ours comes from 0001193125-26-364151, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (2); ours is the filing's us-gaap:SalesRevenueServicesNet, not the readers' headline (1); ours comes from 0001493152-26-035630, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001679688-20-000007, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001628280-23-037944, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001628280-21-011732, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0000798941-24-000042, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours is the filing's ifrs-full:ProfitLossAttributableToOwnersOfParent, not the readers' headline (1); the filing's figure with the opposite sign (1); ours comes from 0001628280-26-057508, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline (1); ours comes from 0001193125-25-060339, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001193125-24-002445, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0000950170-25-067188, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0000092230-24-000029, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001193125-24-174152, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001423902-19-000046, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1).

| Company | Measure | Year | Ours | Filing | Gap | Readers | Line | Filing | Cause |
|---|---|---:|---:|---:|---:|---|---|---|---|
| CFFN | Revenue | 2023 | -18.2M | 17.6M | -203.3% | ABCD | Revenue from contracts with customers | [10-K 2023-11-29](https://www.sec.gov/Archives/edgar/data/1490906/000149090623000028/) |  |
| ENHA | Net income | 2025 | -26.7M | 2.6M | -1138.0% | ABCD | Net income (loss) | [10-K 2026-02-09](https://www.sec.gov/Archives/edgar/data/1956439/000121390026013706/) | ours comes from 0001193125-26-364151, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| SGRP | Net income | 2021 | 2.0M | -1.8M | -212.4% | ABCD | Net (loss) income attributable to SPAR Group, Inc. | [10-K 2022-04-15](https://www.sec.gov/Archives/edgar/data/1004989/000143774922009005/) | ours is the filing's us-gaap:ProfitLoss, not the readers' headline |
| SPWR | Net income | 2021 | -9.3M | 5.1M | -281.0% | ABCD | Net income (loss) | [10-K 2022-04-13](https://www.sec.gov/Archives/edgar/data/1838987/000121390022019483/) | ours comes from 0001193125-24-002445, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| INFQ | Net income | 2024 | -55.7M | -51,910 | +107282.0% | ABCD | NET LOSS | [10-K 2026-03-31](https://www.sec.gov/Archives/edgar/data/2007825/000119312526134544/) | ours comes from 0001628280-26-057508, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| AERA | Revenue | 2016 | 2.8M | 28,200 | +9900.0% | ABCD | REVENUE | [10-K 2016-12-16](https://www.sec.gov/Archives/edgar/data/1605331/000164033416002243/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| ENHA | Net income | 2024 | -4.7M | -75,562 | +6119.4% | ABCD | Net income (loss) | [10-K 2026-02-09](https://www.sec.gov/Archives/edgar/data/1956439/000121390026013706/) | ours comes from 0001193125-26-364151, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| VRM | Revenue | 2025 | 157.5M | 6.9M | +2178.7% | BD | CarStory revenue | [10-K 2026-03-26](https://www.sec.gov/Archives/edgar/data/1580864/000119312526126253/) |  |
| VRM | Revenue | 2024 | 168.8M | 11.6M | +1354.1% | BD | CarStory revenue | [10-K 2025-03-11](https://www.sec.gov/Archives/edgar/data/1580864/000095017025037265/) |  |
| AWHL | Revenue | 2023 | 87.0M | 9.2M | +850.4% | ABCD | Revenue | [10-K 2024-04-01](https://www.sec.gov/Archives/edgar/data/926617/000092661724000015/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| AUC | Revenue | 2020 | 6.3M | 685,999 | +818.4% | ABCD | Total Revenue | [20-F 2020-12-31](https://www.sec.gov/Archives/edgar/data/1755058/000110465920140671/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| UMH | Net income | 2024 | 21.6M | 2.5M | +775.2% | AB | Net Income (Loss) Attributable to Common Shareholders | [10-K 2025-02-26](https://www.sec.gov/Archives/edgar/data/752642/000149315225008351/) |  |
| SUNE | Revenue | 2021 | 38.2M | 7.0M | +444.4% | ABCD | Sales | [10-K 2022-03-14](https://www.sec.gov/Archives/edgar/data/22701/000002270122000004/) |  |
| CNNE | Revenue | 2020 | 3.0bn | 585.7M | +406.2% | BCD | Total operating revenues | [10-K 2021-02-26](https://www.sec.gov/Archives/edgar/data/1704720/000170472021000024/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| UMH | Net income | 2025 | 26.5M | 6.0M | +344.2% | AB | Net Income (Loss) Attributable to Common Shareholders | [10-K 2026-02-25](https://www.sec.gov/Archives/edgar/data/752642/000149315226008042/) |  |
| SPHR | Revenue | 2021 | 789.9M | 180.4M | +337.9% | ABCD | Revenues | [10-K/A 2022-02-09](https://www.sec.gov/Archives/edgar/data/1795250/000119312522032688/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| TCRT | Revenue | 2017 | 15.9M | 6.4M | +148.9% | BCD | Collaboration revenue | [10-K 2018-03-01](https://www.sec.gov/Archives/edgar/data/1107421/000119312518067077/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| VAI | Revenue | 2022 | 11.7M | 4.9M | +139.0% | BCD | Revenues | [10-K 2022-07-15](https://www.sec.gov/Archives/edgar/data/1711012/000141057822001945/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| TKO | Revenue | 2022 | 2.7bn | 1.1bn | +134.5% | ABCD | Revenue | [10-K 2025-02-26](https://www.sec.gov/Archives/edgar/data/1973266/000095017025027778/) | ours comes from 0000950170-25-067188, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| KWY | Net income | 2016 | 803,000 | 405,000 | +98.3% | AB | Net income (loss) attributable to common shareholders | [10-K 2017-03-13](https://www.sec.gov/Archives/edgar/data/1072627/000107262717000030/) |  |
| CAPN | Net income | 2025 | 3.0M | 1.6M | +85.0% | ABCD | Net Income | [10-K 2026-03-24](https://www.sec.gov/Archives/edgar/data/2024203/000149315226012409/) | ours comes from 0001493152-26-035630, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| DBRHP | Revenue | 2016 | 642.5M | 398.5M | +61.2% | ABCD | Total revenues | [10-K 2017-02-28](https://www.sec.gov/Archives/edgar/data/1679688/000167968817000017/) | ours comes from 0001679688-20-000007, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| BIAF | Revenue | 2022 | 6,900 | 4,803 | +43.7% | ABCD | Revenue | [10-K 2023-03-31](https://www.sec.gov/Archives/edgar/data/1712762/000149315223010186/) |  |
| HPP | Net income | 2017 | 94.6M | 67.6M | +39.9% | AB | Net income (loss) attributable to Hudson Pacific Properties, Inc. common stockholders | [10-K 2018-02-16](https://www.sec.gov/Archives/edgar/data/1482512/000148251218000031/) | ours is the filing's us-gaap:ProfitLoss, not the readers' headline |
| NMRK | Net income | 2020 | 109.3M | 80.1M | +36.5% | ABCD | Net income available to common stockholders | [10-K 2021-03-01](https://www.sec.gov/Archives/edgar/data/1690680/000169068021000013/) | ours is the filing's us-gaap:ProfitLoss, not the readers' headline |
| NMRK | Net income | 2022 | 112.5M | 83.3M | +35.1% | ABCD | Net income available to common stockholders | [10-K 2023-03-16](https://www.sec.gov/Archives/edgar/data/1690680/000169068023000018/) | ours is the filing's us-gaap:ProfitLoss, not the readers' headline |
| CNNE | Revenue | 2019 | 1.4bn | 1.1bn | +34.9% | BCD | Total operating revenues | [10-K 2020-03-02](https://www.sec.gov/Archives/edgar/data/1704720/000170472020000017/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| BYRN | Revenue | 2016 | 203,662 | 154,015 | +32.2% | ABCD | SALES | [10-K 2017-03-13](https://www.sec.gov/Archives/edgar/data/1354866/000106299317001346/) | ours is the filing's us-gaap:SalesRevenueServicesNet, not the readers' headline |
| NMRK | Net income | 2021 | 978.1M | 750.7M | +30.3% | ABCD | Net income available to common stockholders | [10-K 2022-03-01](https://www.sec.gov/Archives/edgar/data/1690680/000169068022000011/) | ours is the filing's us-gaap:ProfitLoss, not the readers' headline |
| ARES | Revenue | 2018 | 1.2bn | 958.5M | +27.1% | BCD | Revenues | [10-K 2019-02-26](https://www.sec.gov/Archives/edgar/data/1176948/000162828019001988/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| BGC | Net income | 2021 | 153.5M | 124.0M | +23.8% | ABCD | Net income (loss) available to common stockholders | [10-K 2022-02-28](https://www.sec.gov/Archives/edgar/data/1094831/000162828022004275/) | ours is the filing's us-gaap:ProfitLoss, not the readers' headline |
| BGC | Net income | 2022 | 58.9M | 48.7M | +20.8% | ABCD | Net income available to common stockholders | [10-K 2023-03-01](https://www.sec.gov/Archives/edgar/data/1094831/000162828023005839/) | ours is the filing's us-gaap:ProfitLoss, not the readers' headline |
| PALI | Revenue | 2023 | 300,000 | 250,000 | +20.0% | BCD | License revenue | [10-K 2024-03-26](https://www.sec.gov/Archives/edgar/data/1357459/000095017024036402/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| WES | Net income | 2016 | 407.1M | 345.8M | +17.7% | ABCD | Net income (loss) attributable to Western Gas Equity Partners, LP | [10-K 2017-02-23](https://www.sec.gov/Archives/edgar/data/1423902/000142390217000012/) | ours comes from 0001423902-19-000046, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| ACB | Revenue | 2021 | 288.6M | 245.3M | +17.7% | ACD | ifrs-full:Revenue | [40-F 2021-09-27](https://www.sec.gov/Archives/edgar/data/1683541/000168354121000003/) |  |
| ERII | Revenue | 2016 | 57.8M | 49.7M | +16.2% | ABCD | Product revenue | [10-K 2017-03-10](https://www.sec.gov/Archives/edgar/data/1421517/000143774917004189/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| MHH | Revenue | 2020 | 222.0M | 194.1M | +14.4% | ABCD | Revenues | [10-K 2021-03-16](https://www.sec.gov/Archives/edgar/data/1437226/000119312521082076/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| HPP | Net income | 2018 | 111.8M | 98.1M | +14.0% | AB | Net income (loss) attributable to Hudson Pacific Properties, Inc. common stockholders | [10-K 2019-02-19](https://www.sec.gov/Archives/edgar/data/1482512/000148251219000031/) | ours is the filing's us-gaap:ProfitLoss, not the readers' headline |
| JEF | Net income | 2025 | 710.5M | 630.8M | +12.6% | AB | Net earnings attributable to common shareholders | [10-K 2026-01-28](https://www.sec.gov/Archives/edgar/data/96223/000009622326000009/) |  |
| ACB | Revenue | 2020 | 313.0M | 278.9M | +12.2% | ACD | ifrs-full:Revenue | [40-F 2020-09-25](https://www.sec.gov/Archives/edgar/data/1683541/000162828020013898/) |  |
| KRP | Net income | 2024 | 12.3M | 11.1M | +11.3% | ACD | us-gaap:ProfitLoss | [10-K 2025-02-27](https://www.sec.gov/Archives/edgar/data/1657788/000155837025001800/) |  |

By design (1,354): the gap is one of our own decisions about how the figure is shown. One line per company.

| Company | Measure | Years | Gap | Line | Cause |
|---|---|---|---|---|---|
| ABCB | Revenue | 2016–2018, 2020–2022 | +12% to +49% | Total interest income | a lender |
| ABR | Revenue | 2016–2025 | +35% to +171% | Total other revenue | a lender |
| ABR | Net income | 2016–2017, 2022–2025 | +11% to +39% | Net income attributable to common stockholders | between the group's profit and the common shareholders' line |
| ACNB | Revenue | 2016–2019, 2021–2022 | +12% to +23% | Total Interest Income | a lender |
| AIV | Net income | 2021 | +19% | Net (loss) income | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| ALRS | Revenue | 2017–2022 | +83% to +153% | Total interest income | a lender |
| AMAL | Revenue | 2020–2021 | +12% to +16% | Total interest and dividend income | a lender |
| AMTB | Revenue | 2021 | +31% | Total interest income | a lender |
| AR | Net income | 2016, 2019, 2021 | +13% to +21% | Net income (loss) and comprehensive income (loss) including noncontrolling interest | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| ASB | Revenue | 2020–2021 | +33% to +40% | Total interest income | ours is the filing's us-gaap:Revenues, not the readers' headline |
| ASRV | Revenue | 2016–2025 | +13% to +311% | Non-interest income | a lender |
| ATLC | Revenue | 2017–2019 | +1672% to +2899% | Servicing income | a lender |
| AUB | Revenue | 2021 | +14% | Total interest and dividend income | a lender |
| AUBN | Revenue | 2017–2025 | +3649% to +5531% | Service charge on deposit accounts | a lender |
| BANC | Revenue | 2021–2022 | +266% to +345% | Total interest and dividend income | a lender |
| BANF | Revenue | 2016–2022 | +25% to +49% | Total interest income | a lender |
| BFC | Revenue | 2021 | +15% | Total interest income | a lender |
| BFST | Revenue | 2016–2025 | +2016% to +2933% | Service Charges on Deposit Accounts | a lender |
| BHB | Revenue | 2020–2022 | +13% to +24% | Total interest and dividend income | a lender |
| BHRB | Revenue | 2023–2025 | +2170% to +2689% | Bank debit and other card revenue | a lender |
| BKU | Revenue | 2017–2025 | +4133% to +8308% | Deposit service charges and fees | a lender |
| BOH | Revenue | 2016–2022 | +16% to +34% | Total Interest Income | a lender |
| BOKF | Revenue | 2016–2022 | +18% to +71% | us-gaap:InterestAndDividendIncomeOperating | a lender |
| BOTJ | Revenue | 2016, 2018–2025 | +11% to +1678% | Service charges, fees and commissions | a lender |
| BPOP | Revenue | 2017–2018, 2020–2022 | +11% to +24% | Total interest income | a lender |
| BRBS | Revenue | 2018–2022 | +22% to +84% | Total interest income | a lender |
| BSRR | Revenue | 2016–2018, 2020–2022 | +12% to +23% | Total interest income | a lender |
| BUSE | Revenue | 2016–2022 | +13% to +39% | us-gaap:InterestAndDividendIncomeOperating | a lender |
| BWFG | Revenue | 2018–2025 | +3733% to +9022% | Service charges and fees | a lender |
| BXMT | Revenue | 2024–2025 | +66% to +96% | Total net revenues | a lender |
| BY | Revenue | 2016–2017, 2020–2025 | +16% to +3540% | Loan servicing revenue | a lender |
| BYFC | Revenue | 2017–2025 | +2245% to +23386% | Service charges | a lender |
| CAC | Revenue | 2016–2017, 2020–2021 | +13% to +26% | Total interest income | a lender |
| CANG | Revenue | 2023 | +610% | Total Revenues | ours is the filing's us-gaap:Revenues, not the readers' headline |
| CARE | Revenue | 2019–2021 | +604% to +911% | In-Scope Revenue Streams | a lender |
| CARV | Revenue | 2018, 2022 | +22% to +37% | Total interest income | a lender |
| CASH | Revenue | 2017–2025 | +49% to +2169% | Total interest and dividend income | a lender |
| CAT | Net income | 2016 | +14% | Profit (loss) of consolidated and affiliated companies | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| CATY | Revenue | 2016–2019 | +1671% to +2035% | Depository service fees | a lender |
| CBAN | Revenue | 2020–2022 | +26% to +45% | Total interest income | a lender |
| CBC | Revenue | 2024–2025 | +2033% to +2481% | Mortgage banking revenue | a lender |
| CBFV | Revenue | 2016–2017, 2021 | +14% to +30% | TOTAL INTEREST AND DIVIDEND INCOME | a lender |
| CBKM | Revenue | 2017–2026 | +14% to +870% | Noninterest income (in scope of Topic 606) | a lender |
| CBNK | Revenue | 2017, 2020–2022 | +13% to +38% | Total interest income | a lender |
| CBSH | Revenue | 2016–2025 | +4597% to +13972% | Loan fees and sales | a lender |
| CBU | Revenue | 2016–2025 | +152% to +5645% | Total noninterest revenues | a lender |
| CCB | Revenue | 2021–2025 | +26% to +53% | Total interest income | a lender |
| CCBG | Revenue | 2016–2025 | +21% to +100% | Total Interest Income | a lender |
| CFBK | Revenue | 2020 | +107% | Total interest and dividend income | a lender |
| CFFI | Revenue | 2016–2018 | +17% to +20% | Total interest income | a lender |
| CFFN | Revenue | 2017–2022, 2024–2026 | +993% to +1345% | Revenue from contracts with customers | a lender |
| CFR | Revenue | 2020–2025 | +1547% to +2025% | Service charges on deposit accounts | ours is the filing's us-gaap:Revenues, not the readers' headline |
| CHCO | Revenue | 2016–2025 | +246% to +1008% | Revenue | a lender |
| CHGA | Revenue | 2022 | +197% | Total Revenues | ours is the filing's us-gaap:RevenuesNetOfInterestExpense, not the readers' headline |
| CHMG | Revenue | 2016–2022 | +17% to +31% | Total interest and dividend income | a lender |
| CHMI | Net income | 2019 | +15% | Net Income (Loss) | between the group's profit and the common shareholders' line |
| CIVB | Revenue | 2016–2018, 2020–2025 | +14% to +5929% | Total interest and dividend income | a lender |
| CLST | Revenue | 2021 | +24% | Total interest income | a lender |
| CMTV | Revenue | 2016 | +12% | Total interest income | a lender |
| COFS | Revenue | 2016–2021 | +14% to +34% | Total interest income | a lender |
| COLB | Revenue | 2016–2019, 2021–2025 | +1196% to +3786% | Card revenue | a lender |
| COSO | Revenue | 2024–2025 | +3645% to +4029% | Noninterest income | a lender |
| CPF | Revenue | 2016–2022 | +12% to +772% | Total interest income | a lender |
| CSBB | Revenue | 2016, 2020–2022 | +12% to +18% | Total interest and dividend income | a lender |
| CTBI | Revenue | 2016–2025 | +6236% to +15567% | Brokerage revenue | a lender |
| CUBI | Revenue | 2017–2025 | +519% to +3515% | us-gaap:OperatingLeaseLeaseIncome | a lender |
| CVBF | Revenue | 2017 | +12% | Total interest income | a lender |
| CWBC | Revenue | 2016–2020 | +14% to +18% | Total interest income | a lender |
| CZFS | Revenue | 2018–2020 | +742% to +1005% | Revenue from customers | a lender |
| CZNC | Revenue | 2016–2025 | +981% to +6756% | Trust revenue | a lender |
| DCOM | Revenue | 2016–2025 | +1406% to +2479% | Service charges and other fees | a lender |
| EBC | Revenue | 2018–2021 | +17% to +37% | Total interest and dividend income | a lender |
| EBMT | Revenue | 2016–2022 | +20% to +86% | Total interest and dividend income | a lender |
| ECBK | Revenue | 2024–2025 | +4443% to +5459% | Customer service fees | a lender |
| EFSC | Revenue | 2016, 2021 | +12% to +2345% | Wealth management revenue | a lender |
| EFSI | Revenue | 2016–2018, 2020–2022 | +14% to +23% | Total interest and dividend income | a lender |
| ENBP | Revenue | 2016–2022 | +15% to +34% | Total interest and dividend income | a lender |
| EQBK | Revenue | 2021 | +11% | Total interest and dividend income | a lender |
| ESQ | Revenue | 2016–2023 | +22% to +45% | Total interest income | a lender |
| EWBC | Revenue | 2021 | +12% | Total interest and dividend income | a lender |
| FBIZ | Revenue | 2021 | +17% | Total interest income | a lender |
| FBK | Revenue | 2016–2021 | +28% to +112% | Total interest income | a lender |
| FBNC | Revenue | 2016–2018, 2020–2022 | +14% to +26% | Total interest income | a lender |
| FCAP | Revenue | 2016–2025 | +464% to +606% | Noninterest income | a lender |
| FCBC | Revenue | 2016–2025 | +13% to +31% | Total interest income | a lender |
| FCCO | Revenue | 2016–2025 | +2420% to +8465% | Deposit service charges | a lender |
| FCF | Revenue | 2016–2018, 2020–2022 | +17% to +31% | Total interest income | a lender |
| FCNCA | Revenue | 2016–2023 | +23% to +1835% | Total interest income | a lender |
| FDBC | Revenue | 2016–2018, 2020–2022 | +12% to +22% | Total interest income | a lender |
| FDSB | Revenue | 2023–2025 | +1526% to +2756% | Non-Interest Income (In-Scope of Topic 606) | a lender |
| FFBC | Revenue | 2016, 2020–2025 | +12% to +2145% | us-gaap:OperatingLeaseLeaseIncome | a lender |
| FFIN | Revenue | 2016–2022 | +23% to +36% | Total interest income | a lender |
| FGC | Net income | 2021 | +18% | Net loss | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| FHB | Revenue | 2016–2017 | +29% to +38% | Total interest income | a lender |
| FHN | Revenue | 2016, 2019 | +15% to +57% | Total interest income | a lender |
| FIBK | Revenue | 2016–2025 | +15% to +1459% | Total interest income | a lender |
| FINW | Revenue | 2021–2023, 2025 | +18% to +69% | Total interest income | a lender |
| FISI | Revenue | 2016–2017, 2020–2021 | +13% to +21% | Total interest income | a lender |
| FITB | Revenue | 2016–2025 | +1031% to +1409% | Service charges on deposits | a lender |
| FLG | Revenue | 2016–2022 | +3453% to +5985% | Fee income | a lender |
| FLUT | Net income | 2025 | +23% | Net (loss) income attributable to Flutter shareholders - basic | between the group's profit and the common shareholders' line |
| FMAO | Revenue | 2016–2017, 2021 | +13% to +19% | Total interest income | a lender |
| FMBH | Revenue | 2018–2025 | +1051% to +1639% | Wealth management revenues | a lender |
| FMBM | Revenue | 2017, 2020–2021 | +12% to +20% | Total interest and dividend income | a lender |
| FMCB | Revenue | 2016 | +11% | Total Interest Income | a lender |
| FMNB | Revenue | 2016–2018, 2020–2022 | +13% to +26% | TOTAL INTEREST AND DIVIDEND INCOME | a lender |
| FNB | Revenue | 2016–2017, 2021–2022 | +12% to +23% | Total Interest Income | a lender |
| FNLC | Revenue | 2021 | +11% | Total interest and dividend income | a lender |
| FNRN | Revenue | 2016–2018, 2020–2021 | +13% to +18% | Total interest and dividend income | a lender |
| FNWB | Revenue | 2020–2021 | +16% to +16% | Total interest income | a lender |
| FNWD | Revenue | 2016–2017, 2020–2021 | +15% to +27% | Total interest income | a lender |
| FRAF | Revenue | 2016–2022 | +17% to +35% | Total interest income | a lender |
| FRME | Revenue | 2016, 2021 | +15% to +16% | Total Interest Income | a lender |
| FRST | Revenue | 2025 | +12% | Total interest and dividend income | a lender |
| FSBW | Revenue | 2016–2022 | +51% to +5356% | Service charges and fee income | a lender |
| FSUN | Revenue | 2019–2022 | +24% to +81% | Total interest income | a lender |
| FULT | Revenue | 2016–2018, 2020–2022 | +16% to +323% | Total Interest Income | a lender |
| FUNC | Revenue | 2016–2018, 2020–2022 | +13% to +26% | Total interest income | a lender |
| FUSB | Revenue | 2022–2025 | +3125% to +3500% | Revenue from Contract with Customer, Including Assessed Tax | a lender |
| FXNC | Revenue | 2016–2025 | +21% to +532% | Noninterest income | a lender |
| GABC | Revenue | 2016–2018, 2020–2022 | +13% to +29% | TOTAL INTEREST INCOME | a lender |
| GBCI | Revenue | 2016–2021 | +16% to +23% | Total interest income | a lender |
| GLPI | Revenue | 2024 | +15% | Rental income | ours is the filing's us-gaap:Revenues, not the readers' headline |
| GOVB | Revenue | 2022 | +56% | Total interest income | a lender |
| HBAN | Revenue | 2016–2018, 2020–2024 | +14% to +450% | Total interest income | a lender |
| HBIA | Revenue | 2016–2017 |  | Rental revenue on tax credit real estate | a lender |
| HBNC | Revenue | 2016–2017, 2021 | +13% to +17% | Total interest income | a lender |
| HBT | Revenue | 2017–2022 | +16% to +25% | Total interest and dividend income | a lender |
| HFWA | Revenue | 2016–2017, 2020–2021 | +11% to +18% | Total interest income | a lender |
| HOMB | Revenue | 2016, 2021 | +13% to +14% | Total interest income | a lender |
| HTB | Revenue | 2021–2025 | +2245% to +3345% | us-gaap:OperatingLeaseLeaseIncome | a lender |
| HTH | Revenue | 2016–2025 | +42% to +287% | Total interest income | a lender |
| HWBK | Revenue | 2021 | +17% | Total interest income | a lender |
| HWC | Revenue | 2016–2017, 2020–2022 | +18% to +32% | Total interest income | a lender |
| IBCP | Revenue | 2016–2022 | +14% to +49% | Total Interest Income | a lender |
| IBOC | Revenue | 2016–2022 | +20% to +49% | Total interest income | a lender |
| INBK | Revenue | 2017–2019 | +591% to +1142% | Noninterest income | a lender |
| INDB | Revenue | 2016–2022 | +13% to +26% | Total interest and dividend income | a lender |
| ISBA | Revenue | 2022 | +13% | Total interest income | a lender |
| JUVF | Revenue | 2016–2017 | +11% to +15% | Total interest income | a lender |
| KEY | Revenue | 2016–2017 | +42% to +50% | Total interest income | a lender |
| KRNY | Revenue | 2020–2022 | +8060% to +10931% | Fees and service charges | a lender |
| LARK | Revenue | 2016–2022 | +22% to +63% | Total interest income | a lender |
| LCNB | Revenue | 2016–2017, 2020–2022 | +13% to +20% | TOTAL INTEREST INCOME | a lender |
| LKFN | Revenue | 2021 | +15% | Total interest income | a lender |
| LOB | Revenue | 2016–2025 | +537% to +2130% | Loan servicing revenue | a lender |
| MBBC | Revenue | 2021 | +12% | Total interest income | a lender |
| MBIN | Revenue | 2016–2017, 2020–2021 | +13% to +40% | Total interest income | a lender |
| MBWM | Revenue | 2020–2021 | +13% to +26% | Total interest income | a lender |
| MCB | Revenue | 2020–2025 | +681% to +2751% | Non-interest income | a lender |
| MCHB | Revenue | 2016, 2020–2021, 2024–2025 | +42% to +1526% | Total interest income | a lender |
| MEGR | Net income | 2023 | -526% | Net Loss | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| MFIN | Revenue | 2018 | +14% | Total interest income /total investment income | a lender |
| MNSB | Revenue | 2021–2025 | +2359% to +3626% | Deposit account service charges | a lender |
| MRBK | Revenue | 2017–2025 | +31% to +2263% | Total interest income | a lender |
| MSBB | Revenue | 2022 | +12% | Total interest income | a lender |
| MSBI | Revenue | 2016–2025 | +704% to +1481% | Wealth management revenue | a lender |
| MTB | Revenue | 2018–2023 | +1062% to +1219% | Other revenues from operations | ours is the filing's us-gaap:Revenues, not the readers' headline |
| MVBF | Revenue | 2016–2021 | +30% to +100% | Total interest income | a lender |
| MYFW | Revenue | 2019–2021 | +43% to +82% | Total interest and dividend income | a lender |
| NAVI | Revenue | 2023–2025 | +296% to +1096% | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | a lender |
| NBHC | Revenue | 2016–2025 | +13% to +930% | Total interest and dividend income | a lender |
| NBTB | Revenue | 2016–2022 | +33% to +1722% | Insurance and other financial services revenue | a lender |
| NEGG | Net income | 2019–2020 | -482% to +839% | Net loss attributable to Lianluo Smart Limited | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| NIC | Revenue | 2016–2021 | +16% to +31% | Total interest income | a lender |
| NKSH | Revenue | 2016–2025 | +507% to +750% | Noninterest Income | a lender |
| NRIM | Revenue | 2016–2022, 2024–2025 | +19% to +43393% | Commercial servicing revenue | a lender |
| NTRS | Revenue | 2018–2025 | +48% to +75% | Trust, Investment and Other Servicing Fees | ours is the filing's us-gaap:Revenues, not the readers' headline |
| NWBI | Revenue | 2016–2018, 2020–2022 | +14% to +28% | Total interest income | a lender |
| NWFL | Revenue | 2018–2025 | +590% to +999% | Other Income | a lender |
| NWPP | Revenue | 2016–2025 | +19% to +1089% | Service charges and fees | a lender |
| OBK | Revenue | 2016–2025 | +765% to +10564% | Mortgage banking revenue | a lender |
| OBT | Revenue | 2020–2021 | +13% to +13% | TOTAL INTEREST INCOME | a lender |
| OCFC | Revenue | 2016–2025 | +2574% to +6723% | Bankcard services revenue | a lender |
| OFG | Revenue | 2016–2025 | +318% to +503% | Total banking and financial service revenues | a lender |
| OMF | Revenue | 2016–2025 | +292% to +645% | Total other revenues | a lender |
| ONB | Revenue | 2016–2025 | +1231% to +11154% | Mortgage banking revenue | a lender |
| OPBK | Revenue | 2016–2025 | +2416% to +5544% | Service charges on deposits | a lender |
| ORIO | Revenue | 2019 | +14% | Total revenue | a lender |
| ORRF | Revenue | 2016–2018, 2020–2022 | +12% to +34% | Total interest income | a lender |
| OSBC | Revenue | 2016–2022 | +14% to +29% | Total interest and dividend income | a lender |
| OVBC | Revenue | 2016–2017, 2020–2022 | +11% to +15% | Total interest and dividend income | a lender |
| OVLY | Revenue | 2016–2017 | +11% to +14% | Total interest income | a lender |
| PB | Revenue | 2016 | +11% | Total interest income | a lender |
| PBFS | Revenue | 2018–2023 | +12% to +31% | Total interest and dividend income | a lender |
| PBHC | Revenue | 2018–2025 | +3283% to +4611% | Insurance agency revenue | a lender |
| PCB | Revenue | 2016–2023 | +2565% to +3934% | Service charges and fees on deposits | a lender |
| PDLB | Revenue | 2021 | +39% | Total interest and dividend income | a lender |
| PEBK | Revenue | 2016–2022 | +28% to +46% | Total interest income | a lender |
| PEBO | Revenue | 2020–2022 | +23% to +31% | Total interest income | a lender |
| PFIS | Revenue | 2016–2017, 2021 | +11% to +17% | Total interest income | a lender |
| PFS | Revenue | 2021 | +13% | Total interest income | a lender |
| PGC | Revenue | 2022 | +22% | Total interest income | a lender |
| PLBC | Revenue | 2016–2025 | +26% to +2912% | Interchange revenue | a lender |
| PNBK | Revenue | 2021–2025 | +5367% to +9317% | us-gaap:OperatingLeaseLeaseIncome | a lender |
| PRK | Revenue | 2016–2018, 2020–2022 | +15% to +33% | Total interest and dividend income | a lender |
| PROV | Revenue | 2017–2019 | +14% to +57% | Total interest income | a lender |
| QCRH | Revenue | 2024–2025 | +389% to +471% | Capital markets revenue | a lender |
| QNTO | Revenue | 2021–2022 | +30% to +33% | us-gaap:InterestAndDividendIncomeOperating | a lender |
| QSR | Net income | 2016 | +78% | Net income (loss) attributable to common shareholders | between the group's profit and the common shareholders' line |
| RBCAA | Revenue | 2016–2017, 2020–2022 | +17% to +37% | Total interest income | a lender |
| RBKB | Revenue | 2017–2025 | +856% to +1863% | Service charges on deposit accounts | a lender |
| RC | Revenue | 2017–2018, 2020 | +23% to +62% | Interest income | a lender |
| RF | Revenue | 2016–2022 | +26% to +58% | Total interest income, including other financing income | a lender |
| RNST | Revenue | 2016–2025 | +2723% to +4036% | Wealth management revenue | a lender |
| RRBI | Revenue | 2020–2022 | +12% to +24% | Total Interest and Dividend Income | a lender |
| RVRF | Revenue | 2016–2025 | +10206% to +61726% | Investment brokerage revenue | a lender |
| RVSB | Revenue | 2017–2023 | +15% to +23% | Total interest and dividend income | a lender |
| SBCF | Revenue | 2016–2017, 2020–2022 | +13% to +23% | Total Interest Income | a lender |
| SBFG | Revenue | 2016–2022 | +22% to +64% | Total interest income | a lender |
| SFDL | Revenue | 2016–2018, 2020–2021 | +13% to +14400% | Revenue from Grants | a lender |
| SFNC | Revenue | 2016–2017, 2020–2021 | +16% to +39% | TOTAL INTEREST INCOME | a lender |
| SFST | Revenue | 2017–2025 | +442% to +2454% | Mortgage banking income | a lender |
| SHBI | Revenue | 2016–2017, 2021–2025 | +13% to +8089% | Mortgage-banking revenue | a lender |
| SIM | Net income | 2019 | -200% | Controlling interest | ours is the filing's ifrs-full:ProfitLossAttributableToOwnersOfParent, not the readers' headline |
| SLBK | Revenue | 2016–2017, 2021–2022 | +12% to +16% | Interest and Dividend Income, Operating, Total | a lender |
| SLM | Revenue | 2021 | +14% | Total interest income | a lender |
| SMA | Net income | 2022 | +198% | Net income (loss) attributable to SmartStop Self Storage REIT, Inc. common stockholders | between the group's profit and the common shareholders' line |
| SMC | Net income | 2025 | +212% | Net loss | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| SNUS-PH | Revenue | 2016–2022 | +17% to +46% | TOTAL INTEREST INCOME | a lender |
| SPFI | Revenue | 2018–2022 | +21% to +62% | Total interest income | a lender |
| SRCE | Revenue | 2016–2022 | +15% to +35% | Total interest income | a lender |
| SSB | Revenue | 2016–2018, 2020–2022 | +16% to +34% | Total interest income | a lender |
| STBA | Revenue | 2016, 2021 | +13% to +18% | Total Interest Income | a lender |
| STLE | Revenue | 2025 | +16% | Total Interest and Dividend Income | a lender |
| SYBT | Revenue | 2016–2022 | +28% to +702% | Non-interest income | a lender |
| SYF | Revenue | 2016–2025 | +1530% to +2244% | Interchange revenue | a lender |
| TBBK | Revenue | 2016–2025 | +30% to +4094% | Total interest income | a lender |
| TCBK | Revenue | 2016–2025 | +499% to +735% | Service charges and fees | a lender |
| TFC | Revenue | 2016–2022 | +20% to +53% | Total interest income | a lender |
| TFIN | Revenue | 2022 | +16% | Total interest and dividend income | a lender |
| THFF | Revenue | 2016–2022 | +16% to +3278% | TOTAL INTEREST AND DIVIDEND INCOME | a lender |
| TMP | Revenue | 2016–2018, 2020–2022, 2025 | +15% to +25% | Total Interest and Dividend Income | a lender |
| TRMK | Revenue | 2016–2022 | +19% to +50% | Total Interest Income | a lender |
| TRTX | Revenue | 2016–2025 | +242% to +32856% | Total Other Revenue | a lender |
| TSBK | Revenue | 2016–2022 | +17% to +26% | Total interest and dividend income | a lender |
| TYFG | Revenue | 2024–2025 | +274% to +291% | Other | a lender |
| UBCP | Revenue | 2016, 2021 | +11% to +13% | Total interest and dividend income | a lender |
| UBSI | Revenue | 2020–2021 | +28% to +31% | Total interest income | a lender |
| UCB | Revenue | 2020 | +14% | Total revenue | a lender |
| UMBF | Revenue | 2016–2022 | +27% to +72% | Total interest income | a lender |
| UNB | Revenue | 2016–2022 | +11% to +30% | Total interest and dividend income | a lender |
| USB | Revenue | 2016–2019, 2021 | +1408% to +1680% | Credit and debit card revenue | a lender |
| USCB | Revenue | 2021 | +11% | Total interest income | a lender |
| UVSP | Revenue | 2016–2018, 2020–2022 | +15% to +34% | Total interest income | a lender |
| UWHR | Revenue | 2016–2022 | +20% to +77% | Total interest income | a lender |
| VABK | Revenue | 2016–2022 | +12% to +19651% | Fees on mortgage sales | a lender |
| VTOL | Revenue | 2019 | +486% | Revenues | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| WABC | Revenue | 2016–2023, 2025 | +12% to +44% | Total Interest and Loan Fee Income | a lender |
| WAFD | Revenue | 2018–2026 | +1893% to +2750% | Deposit fee income | a lender |
| WAL | Revenue | 2021, 2024–2025 | +18% to +4454% | Net loan servicing revenue | a lender |
| WBHC | Revenue | 2016–2017, 2021 | +15% to +16% | Total interest income | a lender |
| WELL | Net income | 2017 | +13% | Net income attributable to common stockholders | between the group's profit and the common shareholders' line |
| WSBC | Revenue | 2016–2025 | +5092% to +9718% | Net securities brokerage revenue | a lender |
| WSBF | Revenue | 2016–2025 | +20% to +279% | Total interest income | a lender |
| WSFS | Revenue | 2016–2022 | +21% to +40% | Total interest income | a lender |
| WTFC | Revenue | 2016–2022 | +29% to +866% | Revenue from contracts with customers | a lender |
| XRN | Net income | 2022–2024 | +39% to +718% | Net income (loss) attributable to common stockholders | between the group's profit and the common shareholders' line |
| ZION | Revenue | 2016–2018, 2020–2022 | +12% to +28% | us-gaap:InterestAndDividendIncomeOperating | a lender |

## Shrunk (919)

Ours is more than 10% below it.

Causes the rules recognised: a lender (750); the readers' line is the group's profit including minority holders; the site shows the shareholders' share (decided 2026-11-28) (67); ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline (35); ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline (22); between the group's profit and the common shareholders' line (17); ours is the filing's us-gaap:RevenuesNetOfInterestExpense, not the readers' headline (14); ours is the filing's ifrs-full:ProfitLossAttributableToOwnersOfParent, not the readers' headline (12); the filing's figure with the opposite sign (10); ours is the filing's us-gaap:SalesRevenueGoodsNet, not the readers' headline (8); ours is the filing's us-gaap:Revenues, not the readers' headline (6); ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline (4); ours is the filing's ifrs-full:Revenue, not the readers' headline (3); ours comes from 0001193125-26-371874, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (3); ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline (2); ours is the filing's us-gaap:ProfitLoss, not the readers' headline (2); ours comes from 0001104659-23-073738, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (2); ours comes from 0001493152-26-052967, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (2); ours comes from 0000950170-24-104428, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours is the filing's ifrs-full:RevenueFromContractsWithCustomers, not the readers' headline (1); ours comes from 0001171843-25-004558, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001628280-25-056295, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001558370-19-006119, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0000950170-25-084281, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001130310-20-000049, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001104659-25-111484, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001193125-23-301206, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0000950170-23-061206, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001666700-21-000050, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001193125-21-331206, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0000059478-19-000274, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001558370-23-019243, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001109357-22-000076, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0000895126-19-000146, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001828937-23-000105, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0000037785-19-000101, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001683168-25-007036, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0000040545-23-000137, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001123360-25-000080, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); 1/1,000 of the filing's figure: a units slip (1); ours comes from 0001628280-25-055209, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001564708-25-000266, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001140361-25-000344, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001800227-25-000031, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0000052827-25-000192, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001596961-23-000039, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001047469-16-014916, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours is the filing's us-gaap:SalesRevenueServicesNet, not the readers' headline (1); ours comes from 0001558370-22-018349, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001437749-23-021281, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0000950170-25-067188, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001213900-19-009915, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0000106640-21-000070, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001193125-22-178777, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1).

| Company | Measure | Year | Ours | Filing | Gap | Readers | Line | Filing | Cause |
|---|---|---:|---:|---:|---:|---|---|---|---|
| AARD | Revenue | 2024 | 0 | 2.4M | -100.0% | ABD | Interest and dividend income | [10-K 2026-03-23](https://www.sec.gov/Archives/edgar/data/1774857/000119312526119770/) |  |
| AARD | Revenue | 2025 | 0 | 5.1M | -100.0% | BD | Interest and dividend income | [10-K 2026-03-23](https://www.sec.gov/Archives/edgar/data/1774857/000119312526119770/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| GYRE | Net income | 2022 | 4.3M | -8.2M | -152.3% | ABCD | Net loss | [10-K 2023-03-30](https://www.sec.gov/Archives/edgar/data/1124105/000156459023004830/) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| HBNC | Revenue | 2025 | -27.0M | 362.8M | -107.4% | ABD | Total interest income | [10-K 2026-03-13](https://www.sec.gov/Archives/edgar/data/706129/000070612926000024/) |  |
| HURA | Net income | 2017 | -8.1M | 8.1M | -200.0% | AD | us-gaap:NetIncomeLoss | [10-K 2017-09-27](https://www.sec.gov/Archives/edgar/data/1498382/000121390017010055/) | ours is the filing's us-gaap:ProfitLoss, not the readers' headline; the filing's figure with the opposite sign; ours comes from 0001213900-19-009915, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| INN | Net income | 2022 | 1.5M | -16.9M | -108.7% | ABCD | Net loss attributable to common stockholders, basic | [10-K 2023-02-27](https://www.sec.gov/Archives/edgar/data/1497645/000149764523000006/) |  |
| INOD | Net income | 2019 | 617,000 | -1.6M | -138.5% | ABCD | Net loss attributable to Innodata Inc. and Subsidiaries | [10-K 2020-03-16](https://www.sec.gov/Archives/edgar/data/903651/000110465920034167/) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| LFST | Net income | 2019 | 5.7M | -58.9M | -109.6% | BCD | NET LOSS AVAILABLE TO COMMON STOCKHOLDERS/MEMBERS | [10-K 2022-03-17](https://www.sec.gov/Archives/edgar/data/1845257/000095017022004096/) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| LUVU | Net income | 2020 | -221 | 860,000 | -100.0% | BC | Net income (loss) | [10-K 2020-10-01](https://www.sec.gov/Archives/edgar/data/1374567/000101738620000391/) | ours is the filing's us-gaap:ProfitLoss, not the readers' headline |
| MYND | Net income | 2020 | 1.9M | -37.3M | -105.0% | AB | Net loss attributable to ordinary shareholders of RYB Education, Inc. | [20-F 2021-05-14](https://www.sec.gov/Archives/edgar/data/1708441/000110465921066849/) | ours comes from 0001104659-23-073738, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| QETA | Net income | 2024 | -56,011 | 2.1M | -102.7% | ABCD | Net income | [10-K 2025-04-07](https://www.sec.gov/Archives/edgar/data/1978528/000164117225002974/) | ours comes from 0001493152-26-052967, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| QETA | Net income | 2025 | 323,454 | -780,924 | -141.4% | ABCD | Net income (loss) | [10-K 2026-04-23](https://www.sec.gov/Archives/edgar/data/1978528/000149315226018655/) | ours comes from 0001493152-26-052967, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| RWT | Revenue | 2020 | -351.4M | 571.9M | -161.5% | ABD | Total interest income | [10-K 2021-02-26](https://www.sec.gov/Archives/edgar/data/930236/000093023621000007/) |  |
| RWT | Revenue | 2022 | -7.2M | 707.9M | -101.0% | ABD | Total interest income | [10-K 2023-03-01](https://www.sec.gov/Archives/edgar/data/930236/000093023623000008/) |  |
| TIL | Revenue | 2024 | 0 | 4.3M | -100.0% | AD | us-gaap:OperatingLeaseLeaseIncome | [10-K 2025-03-04](https://www.sec.gov/Archives/edgar/data/1789769/000178976925000017/) |  |
| TIL | Revenue | 2025 | 0 | 9.0M | -100.0% | AD | us-gaap:OperatingLeaseLeaseIncome | [10-K 2026-03-27](https://www.sec.gov/Archives/edgar/data/1789769/000178976926000019/) |  |
| UMH | Net income | 2023 | 8.0M | -8.7M | -191.9% | AB | Net Income (Loss) Attributable to Common Shareholders | [10-K 2024-02-28](https://www.sec.gov/Archives/edgar/data/752642/000149315224008183/) |  |
| CHRS | Revenue | 2023 | 1.2M | 257.2M | -99.5% | ABCD | Net revenue | [10-K 2024-03-15](https://www.sec.gov/Archives/edgar/data/1512762/000155837024003436/) | ours comes from 0001104659-25-111484, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| ANNA | Net income | 2024 | -12.3M | -167.8M | -92.6% | AB | Net loss attributable to Class A Common stockholders or holders of Common Member Units | [10-K 2025-03-31](https://www.sec.gov/Archives/edgar/data/1845123/000121390025026222/) |  |
| UMH | Net income | 2022 | -4.9M | -36.3M | -86.6% | AB | Net Income (Loss) Attributable to Common Shareholders | [10-K 2023-02-28](https://www.sec.gov/Archives/edgar/data/752642/000149315223006265/) |  |
| TLPH | Revenue | 2021 | 378,000 | 2.8M | -86.6% | ABCD | Revenue | [10-K 2022-03-10](https://www.sec.gov/Archives/edgar/data/1427925/000143774922005888/) | ours comes from 0001437749-23-021281, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| TRCK | Net income | 2016 | -1.5M | -8.5M | -82.0% | ABCD | Net loss attributable to common stockholders | [10-K 2016-12-20](https://www.sec.gov/Archives/edgar/data/1045942/000165495416005033/) |  |
| DNTH | Net income | 2021 | -13.1M | -71.1M | -81.6% | ABCD | Net loss | [10-K 2022-03-08](https://www.sec.gov/Archives/edgar/data/1690585/000119312522068759/) | ours comes from 0001193125-23-301206, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| DD | Revenue | 2018 | 16.4bn | 86.0bn | -81.0% | ABCD | Net sales | [10-K 2019-02-11](https://www.sec.gov/Archives/edgar/data/1666700/000166670019000006/) | ours comes from 0001666700-21-000050, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| RTB | Revenue | 2017 | 431,018 | 2.1M | -79.8% | ABCD | Total revenues | [10-K 2018-04-20](https://www.sec.gov/Archives/edgar/data/1419275/000118518518000726/) | ours is the filing's us-gaap:SalesRevenueServicesNet, not the readers' headline |
| MYND | Revenue | 2020 | 26.0M | 109.7M | -76.3% | ABCD | Net revenues | [20-F 2021-05-14](https://www.sec.gov/Archives/edgar/data/1708441/000110465921066849/) | ours comes from 0001104659-23-073738, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| MFC | Revenue | 2023 | 6.7bn | 24.0bn | -71.9% | BD | Insurance revenue (note 7) | [40-F 2024-02-14](https://www.sec.gov/Archives/edgar/data/1086888/000119312524036601/) | ours is the filing's ifrs-full:Revenue, not the readers' headline |
| MFC | Revenue | 2024 | 7.6bn | 26.6bn | -71.5% | BD | Insurance revenue (note 6) | [40-F 2025-02-19](https://www.sec.gov/Archives/edgar/data/1086888/000108688825000054/) | ours is the filing's ifrs-full:Revenue, not the readers' headline |
| ECVT | Revenue | 2018 | 527.7M | 1.6bn | -67.2% | ABCD | Sales | [10-K 2019-03-01](https://www.sec.gov/Archives/edgar/data/1708035/000170803519000005/) | ours comes from 0001193125-21-331206, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| INN | Net income | 2023 | -9.5M | -28.0M | -66.1% | ABCD | Net loss attributable to common stockholders, basic | [10-K 2024-02-29](https://www.sec.gov/Archives/edgar/data/1497645/000149764524000013/) |  |
| MFC | Revenue | 2022 | 6.2bn | 17.1bn | -63.9% | ABCD | Total revenue | [40-F 2023-02-15](https://www.sec.gov/Archives/edgar/data/1086888/000119312523040346/) | ours is the filing's ifrs-full:Revenue, not the readers' headline |
| CNX | Revenue | 2016 | 793.2M | 2.0bn | -60.9% | ABCD | Total Revenue and Other Income | [10-K 2017-02-08](https://www.sec.gov/Archives/edgar/data/1070412/000107041217000017/) |  |
| ELUT | Revenue | 2021 | 20.5M | 47.4M | -56.8% | ABCD | Net sales | [10-K 2022-03-08](https://www.sec.gov/Archives/edgar/data/1708527/000155837022003073/) | ours comes from 0001558370-23-019243, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| FGC | Net income | 2024 | -1.2M | -2.6M | -55.0% | AB | Net loss attributable to common shareholders | [10-K 2025-03-31](https://www.sec.gov/Archives/edgar/data/1591890/000164117225001679/) |  |
| XRN | Net income | 2025 | -5.8M | -12.1M | -51.8% | AB | Net (loss) income attributable to common stockholders | [10-K 2026-03-02](https://www.sec.gov/Archives/edgar/data/1533615/000110465926021956/) |  |
| EXC | Revenue | 2019 | 16.7bn | 34.4bn | -51.4% | ABCD | Total operating revenues | [10-K 2020-02-11](https://www.sec.gov/Archives/edgar/data/1109357/000110935720000053/) | ours comes from 0001109357-22-000076, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| RDNW | Revenue | 2021 | 463.3M | 938.4M | -50.6% | ABCD | Total revenue | [10-K 2022-04-08](https://www.sec.gov/Archives/edgar/data/1596961/000159696122000008/) | ours comes from 0001596961-23-000039, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| BENF | Revenue | 2023 | -54.0M | -104.9M | -48.5% | ABCD | Total revenues | [10-K 2023-07-13](https://www.sec.gov/Archives/edgar/data/1775734/000177573423000008/) |  |
| POWW | Net income | 2026 | -3.5M | -6.6M | -46.3% | BD | Net loss attributable to common stock shareholders | [10-K 2026-06-22](https://www.sec.gov/Archives/edgar/data/1015383/000119312526276653/) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| SMA | Net income | 2021 | -16.9M | -29.4M | -42.5% | AB | Net loss attributable to SmartStop Self Storage REIT, Inc. common stockholders | [10-K 2022-03-23](https://www.sec.gov/Archives/edgar/data/1585389/000095017022004427/) |  |
| FCX | Net income | 2019 | -139.0M | -239.0M | -41.8% | AB | Net (loss) income attributable to common stockholders | [10-K 2020-02-14](https://www.sec.gov/Archives/edgar/data/831259/000083125920000004/) |  |
| JEF | Revenue | 2017 | 7.4bn | 12.4bn | -40.7% | ABCD | Total revenues | [10-K 2018-02-27](https://www.sec.gov/Archives/edgar/data/96223/000009622318000009/) | ours is the filing's us-gaap:SalesRevenueGoodsNet, not the readers' headline |
| CNP | Revenue | 2017 | 5.7bn | 9.6bn | -40.7% | AD | us-gaap:Revenues | [10-K 2018-02-22](https://www.sec.gov/Archives/edgar/data/1130310/000113031018000003/) | ours comes from 0001130310-20-000049, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| RYN | Revenue | 2022 | 577.2M | 909.1M | -36.5% | ABCD | SALES (NOTE 3) | [10-K 2023-02-24](https://www.sec.gov/Archives/edgar/data/52827/000005282723000035/) | ours comes from 0000052827-25-000192, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| NORD | Revenue | 2018 | 1.9M | 2.9M | -36.3% | ABCD | Total revenues | [10-K 2018-07-16](https://www.sec.gov/Archives/edgar/data/1011060/000155624418000089/) | ours is the filing's us-gaap:SalesRevenueGoodsNet, not the readers' headline |
| PPLI | Revenue | 2022 | 3.3bn | 5.2bn | -36.1% | ABCD | Revenue | [10-K 2023-03-01](https://www.sec.gov/Archives/edgar/data/1800227/000180022723000009/) | ours comes from 0001800227-25-000031, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| SGST | Net income | 2025 | -23.5M | -36.6M | -35.7% | AB | Net loss attributable to Strategic Storage Trust VI, Inc. common stockholders | [10-K 2026-03-24](https://www.sec.gov/Archives/edgar/data/1852575/000119312526121831/) | ours comes from 0001193125-26-371874, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| JEF | Revenue | 2016 | 7.0bn | 10.9bn | -35.4% | ABCD | Total revenues | [10-K 2017-02-27](https://www.sec.gov/Archives/edgar/data/96223/000009622317000009/) | ours is the filing's us-gaap:SalesRevenueGoodsNet, not the readers' headline |
| FIP | Net income | 2023 | -121.3M | -183.7M | -34.0% | AB | Net loss attributable to stockholders and Former Parent | [10-K 2024-03-27](https://www.sec.gov/Archives/edgar/data/1899883/000189988324000012/) |  |
| FMC | Revenue | 2016 | 2.3bn | 3.3bn | -30.7% | ABCD | Revenue | [10-K 2017-02-28](https://www.sec.gov/Archives/edgar/data/37785/000003778517000011/) | ours comes from 0000037785-19-000101, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| MUR | Revenue | 2018 | 1.8bn | 2.6bn | -29.7% | ABCD | Total revenues | [10-K/A 2019-02-28](https://www.sec.gov/Archives/edgar/data/717423/000071742319000020/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| SKIL | Revenue | 2019 | 365.6M | 514.0M | -28.9% | ABCD | Total revenues | [10-K 2022-04-18](https://www.sec.gov/Archives/edgar/data/1774675/000155837022005527/) | ours comes from 0001558370-22-018349, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| GE | Revenue | 2020 | 58.0bn | 79.6bn | -27.1% | ABCD | Total revenues (Note 25) | [10-K 2021-02-12](https://www.sec.gov/Archives/edgar/data/40545/000004054521000011/) | ours comes from 0000040545-23-000137, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| SGST | Net income | 2024 | -34.7M | -47.3M | -26.5% | AB | Net loss attributable to Strategic Storage Trust V1, Inc. common stockholders | [10-K 2025-03-31](https://www.sec.gov/Archives/edgar/data/1852575/000095017025047586/) | ours comes from 0001193125-26-371874, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| AKTX | Net income | 2022 | -13.1M | -17.7M | -26.3% | ABCD | Net loss | [20-F 2023-05-01](https://www.sec.gov/Archives/edgar/data/1541157/000141057823000848/) | ours comes from 0000950170-24-104428, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| JACK | Revenue | 2017 | 1.2bn | 1.6bn | -25.8% | ABCD | Total revenue | [10-K 2017-11-30](https://www.sec.gov/Archives/edgar/data/807882/000080788217000020/) | ours is the filing's us-gaap:SalesRevenueGoodsNet, not the readers' headline |
| PAR | Revenue | 2021 | 210.4M | 282.9M | -25.6% | ABCD | Revenue | [10-K 2022-03-01](https://www.sec.gov/Archives/edgar/data/708821/000070882122000012/) | ours comes from 0001140361-25-000344, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| BKV | Revenue | 2025 | 1.1bn | 1.5bn | -25.5% | BD | Total revenues and other operating income | [10-K/A 2026-08-19](https://www.sec.gov/Archives/edgar/data/1838406/000110465926098821/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| ESRT | Net income | 2020 | -12.5M | -16.7M | -25.1% | AB | Net income (loss) attributable to common stockholders | [10-K 2021-02-26](https://www.sec.gov/Archives/edgar/data/1541401/000162828021003417/) |  |
| XTIA | Revenue | 2017 | 33.9M | 45.1M | -24.8% | ABD | Total Revenues | [10-K 2018-03-27](https://www.sec.gov/Archives/edgar/data/1529113/000121390018003538/) | ours is the filing's us-gaap:SalesRevenueGoodsNet, not the readers' headline |
| JACK | Revenue | 2016 | 1.2bn | 1.6bn | -24.7% | ABCD | Total revenue | [10-K 2017-11-30](https://www.sec.gov/Archives/edgar/data/807882/000080788217000020/) | ours is the filing's us-gaap:SalesRevenueGoodsNet, not the readers' headline |
| FIP | Net income | 2024 | -223.6M | -294.5M | -24.0% | AB | Net loss attributable to stockholders/Former Parent | [10-K 2025-03-13](https://www.sec.gov/Archives/edgar/data/1899883/000189988325000007/) |  |
| GPN | Revenue | 2022 | 6.8bn | 9.0bn | -23.9% | ABCD | Revenues | [10-K 2023-02-17](https://www.sec.gov/Archives/edgar/data/1123360/000112336023000009/) | ours comes from 0001123360-25-000080, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| SGST | Net income | 2023 | -32.0M | -40.8M | -21.6% | AB | Net loss attributable to Strategic Storage Trust V1, Inc. common stockholders | [10-K 2024-03-29](https://www.sec.gov/Archives/edgar/data/1852575/000095017024038556/) | ours comes from 0001193125-26-371874, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| EXE | Net income | 2016 | -3.5bn | -4.4bn | -20.6% | ABCD | NET INCOME (LOSS) ATTRIBUTABLE TO CHESAPEAKE | [10-K 2017-03-03](https://www.sec.gov/Archives/edgar/data/895126/000089512617000068/) | ours comes from 0000895126-19-000146, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| RGLD | Revenue | 2016 | 288.8M | 359.8M | -19.7% | BCD | Revenue | [10-K 2018-08-09](https://www.sec.gov/Archives/edgar/data/85535/000155837018006805/) | ours comes from 0001047469-16-014916, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| ARES | Revenue | 2016 | 964.8M | 1.2bn | -19.5% | ABCD | Total revenues | [10-K 2017-02-27](https://www.sec.gov/Archives/edgar/data/1176948/000162828017001756/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| NWSA | Revenue | 2022 | 8.4bn | 10.4bn | -18.8% | ABCD | Total Revenues | [10-K 2022-08-12](https://www.sec.gov/Archives/edgar/data/1564708/000156470822000265/) | ours comes from 0001564708-25-000266, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| WHR | Net income | 2018 | -149.0M | -183.0M | -18.6% | ABCD | Net earnings (loss) available to Whirlpool | [10-K 2019-02-12](https://www.sec.gov/Archives/edgar/data/106640/000010664019000016/) | ours comes from 0000106640-21-000070, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| SMA | Net income | 2020 | -44.3M | -54.4M | -18.5% | AB | Net loss attributable to SmartStop Self Storage REIT, Inc. common stockholders | [10-K 2021-03-26](https://www.sec.gov/Archives/edgar/data/1585389/000156459021015769/) |  |
| BENF | Revenue | 2025 | -6.5M | -7.9M | -18.2% | ABCD | Total revenues | [10-K 2025-09-29](https://www.sec.gov/Archives/edgar/data/1775734/000177573425000022/) |  |
| D | Revenue | 2021 | 11.7bn | 14.0bn | -16.5% | ABCD | Operating Revenue | [10-K 2022-02-24](https://www.sec.gov/Archives/edgar/data/715957/000156459022006589/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| SHEN | Net income | 2025 | -32.9M | -39.4M | -16.4% | BD | Net (loss) income attributable to common shareholders | [10-K 2026-02-26](https://www.sec.gov/Archives/edgar/data/354963/000035496326000125/) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| KMB | Revenue | 2022 | 17.0bn | 20.2bn | -16.0% | ABCD | Net Sales | [10-K 2023-02-09](https://www.sec.gov/Archives/edgar/data/55785/000005578523000012/) | ours comes from 0001628280-25-055209, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| D | Revenue | 2020 | 11.9bn | 14.2bn | -15.9% | ABCD | Operating Revenue | [10-K 2021-02-25](https://www.sec.gov/Archives/edgar/data/715957/000156459021008442/) | ours comes from 0000950170-23-061206, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| D | Revenue | 2022 | 14.6bn | 17.2bn | -15.3% | ABCD | Operating Revenue | [10-K 2023-02-21](https://www.sec.gov/Archives/edgar/data/715957/000095017023003287/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| BTSG | Revenue | 2022 | 6.6bn | 7.7bn | -14.0% | ABCD | Total revenues | [10-K 2025-03-06](https://www.sec.gov/Archives/edgar/data/1865782/000095017025034196/) | ours comes from 0000950170-25-084281, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| LLY | Revenue | 2016 | 18.3bn | 21.2bn | -13.7% | ABCD | Revenue | [10-K 2017-02-21](https://www.sec.gov/Archives/edgar/data/59478/000005947817000098/) | ours comes from 0000059478-19-000274, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| FIP | Net income | 2022 | -153.6M | -177.2M | -13.3% | AB | Net loss attributable to stockholders and Former Parent | [10-K 2023-03-09](https://www.sec.gov/Archives/edgar/data/1899883/000189988323000002/) |  |
| ZBH | Revenue | 2019 | 7.0bn | 8.0bn | -12.8% | ABCD | Net Sales | [10-K 2020-02-21](https://www.sec.gov/Archives/edgar/data/1136869/000156459020005657/) | ours comes from 0001193125-22-178777, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| AIFC | Revenue | 2022 | 35.0M | 39.6M | -11.6% | ABCD | Revenues | [10-K 2023-04-17](https://www.sec.gov/Archives/edgar/data/862861/000095017023013095/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| EVC | Net income | 2022 | 16.1M | 18.1M | -11.3% | ABD | Net income (loss) attributable to common stockholders | [10-K 2023-03-16](https://www.sec.gov/Archives/edgar/data/1109116/000095017023008445/) |  |
| CLF | Revenue | 2017 | 2.1bn | 2.3bn | -10.3% | ABCD | TOTAL REVENUES | [10-K 2018-02-14](https://www.sec.gov/Archives/edgar/data/764065/000076406518000035/) | ours is the filing's us-gaap:SalesRevenueGoodsNet, not the readers' headline |
| FCX | Net income | 2016 | -3.7bn | -4.2bn | -10.1% | AB | Net loss attributable to common stockholders | [10-K 2017-02-24](https://www.sec.gov/Archives/edgar/data/831259/000083125917000012/) |  |
| ACB | Revenue | 2024 | 269.6M | 299.8M | -10.1% | BCD | Revenue | [40-F 2024-06-20](https://www.sec.gov/Archives/edgar/data/1683541/000168354124000009/) | ours is the filing's ifrs-full:RevenueFromContractsWithCustomers, not the readers' headline |

By design (834): the gap is one of our own decisions about how the figure is shown. One line per company.

| Company | Measure | Years | Gap | Line | Cause |
|---|---|---|---|---|---|
| ABCB | Revenue | 2023–2025 | -17% to -13% | Total interest income | a lender |
| AGM | Revenue | 2016–2025 | -77% to -42% | Total interest income | a lender |
| AGPU | Revenue | 2023 | -72% | Revenue | a lender |
| AIFC | Net income | 2017 | -107% | Net income | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| AIV | Net income | 2022 | -19% | Net income (loss) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| AKR | Net income | 2016, 2020, 2022 | -86% to -37% | Net (loss) income | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| ALRS | Revenue | 2025 | -20% | Total interest income | a lender |
| AMAL | Revenue | 2023–2025 | -22% to -19% | Total interest and dividend income | a lender |
| AMTB | Revenue | 2018–2019, 2023–2025 | -44% to -12% | Total interest income | a lender |
| AR | Net income | 2017, 2023–2024 | -42% to -22% | Net income (loss) and comprehensive income (loss) including noncontrolling interest | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| ASB | Revenue | 2023–2025 | -51% to -32% | Interest and Dividend Income, Operating, Total | ours is the filing's us-gaap:Revenues, not the readers' headline |
| ATHE | Net income | 2019–2023 | -200% | Loss for the year | ours is the filing's ifrs-full:ProfitLossAttributableToOwnersOfParent, not the readers' headline |
| ATLC | Revenue | 2016, 2024–2025 | -15% to -12% | Total revenue and other income | a lender |
| ATLO | Revenue | 2023–2025 | -34% to -23% | Total interest and dividend income | a lender |
| AUB | Revenue | 2023–2025 | -33% to -25% | Total interest and dividend income | a lender |
| AVAV | Net income | 2018 | -10% | Net income | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| AVBC | Revenue | 2024–2025 | -27% to -21% | Total interest and dividend income | a lender |
| AVBH | Revenue | 2024–2025 | -79% to -43% | Total interest income | a lender |
| AX | Revenue | 2019, 2023–2026 | -31% to -13% | Total interest and dividend income | a lender |
| BANC | Revenue | 2017–2020, 2023–2025 | -80% to -10% | Total interest and dividend income | a lender |
| BANF | Revenue | 2024 | -13% | Total interest income | a lender |
| BBT | Revenue | 2024–2025 | -34% to -11% | Total net revenue | a lender |
| BBUC | Net income | 2016–2018 | -100% to -83% | Net income (loss) | ours is the filing's ifrs-full:ProfitLossAttributableToOwnersOfParent, not the readers' headline |
| BCAL | Revenue | 2023–2025 | -29% to -20% | Total interest and dividend income | a lender |
| BCBP | Revenue | 2016–2020, 2022–2025 | -51% to -11% | Total interest and dividend income | a lender |
| BCML | Revenue | 2023–2025 | -26% to -17% | Total interest and dividend income | a lender |
| BENF | Revenue | 2024 | -105% | Total revenues | a lender |
| BENF | Net income | 2021 | -40% | Net loss | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| BFC | Revenue | 2024–2025 | -24% to -22% | Total interest income | a lender |
| BFH | Revenue | 2016 | -30% | Total revenue | a lender |
| BHB | Revenue | 2019, 2023–2025 | -20% to -12% | Total interest and dividend income | a lender |
| BKKT | Revenue | 2022 | -97% | Net revenues (includes related party net revenues and affiliate net revenues) | a lender |
| BMRC | Revenue | 2023–2025 | -81% to -24% | Total interest income | a lender |
| BOH | Revenue | 2023–2025 | -26% to -17% | Total Interest Income | a lender |
| BOKF | Revenue | 2023–2025 | -22% to -12% | us-gaap:InterestAndDividendIncomeOperating | a lender |
| BPOP | Revenue | 2023–2025 | -20% to -14% | Total interest income | a lender |
| BPRN | Revenue | 2023–2025 | -39% to -16% | TOTAL INTEREST AND DIVIDEND INCOME | a lender |
| BRBS | Revenue | 2023–2025 | -42% to -28% | Total interest income | a lender |
| BSBK | Revenue | 2018–2020, 2022–2025 | -71% to -20% | Total interest income | a lender |
| BSRR | Revenue | 2023–2024 | -12% to -12% | Total interest income | a lender |
| BSVN | Revenue | 2018–2019, 2023–2025 | -26% to -12% | us-gaap:InterestAndDividendIncomeOperating | a lender |
| BWB | Revenue | 2016–2025 | -55% to -11% | Total Interest Income | a lender |
| BWFG | Revenue | 2016–2017 | -17% to -15% | Total interest and dividend income | a lender |
| BXMT | Revenue | 2023 | -34% | Interest and related income | a lender |
| BYFC | Revenue | 2016 | -19% | Total interest income | a lender |
| CAC | Revenue | 2023–2025 | -29% to -20% | Total interest income | a lender |
| CARE | Revenue | 2023–2025 | -39% to -28% | Total Interest Income | a lender |
| CARV | Revenue | 2024–2025 | -35% to -14% | Total interest income | a lender |
| CATY | Revenue | 2020, 2023–2025 | -45% to -15% | Total interest and dividend income | a lender |
| CBAN | Revenue | 2024–2025 | -16% to -12% | Total interest income | a lender |
| CBFV | Revenue | 2024–2025 | -43% to -32% | TOTAL INTEREST AND DIVIDEND INCOME | a lender |
| CBK | Revenue | 2024–2025 | -28% to -26% | Total interest and dividend income | a lender |
| CBNK | Revenue | 2024 | -13% | Total interest income | a lender |
| CCFN | Revenue | 2023–2025 | -26% to -19% | TOTAL INTEREST AND DIVIDEND INCOME | a lender |
| CCNE | Revenue | 2023–2025 | -30% to -24% | Total interest and dividend income | a lender |
| CFBK | Revenue | 2016–2018, 2022–2025 | -56% to -13% | Total interest and dividend income | a lender |
| CHMG | Revenue | 2023–2025 | -28% to -12% | Total interest and dividend income | a lender |
| CHMI | Net income | 2018 | -10% | Net Income | the readers' line is the group's profit including minority holders; the site shows the shareholders' share (decided 2026-11-28) |
| CLBK | Revenue | 2016–2020, 2023–2025 | -60% to -14% | Total interest income | a lender |
| CLST | Revenue | 2024–2025 | -59% to -20% | Total interest income | a lender |
| CMI | Net income | 2023 | -13% | CONSOLIDATED NET INCOME | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| CMTV | Revenue | 2023–2025 | -24% to -12% | Total interest income | a lender |
| CNOB | Revenue | 2016–2020, 2022–2025 | -49% to -13% | Total interest income | a lender |
| COFS | Revenue | 2023–2025 | -24% to -18% | Total interest income | a lender |
| CPBI | Revenue | 2024–2026 | -23% to -17% | Total interest and dividend income | a lender |
| CPF | Revenue | 2024 | -18% | Total interest income | a lender |
| CSBB | Revenue | 2024–2025 | -15% to -13% | Total interest and dividend income | a lender |
| CVBF | Revenue | 2024–2025 | -20% to -13% | Total interest income | a lender |
| CWBC | Revenue | 2023–2025 | -27% to -13% | Total interest income | a lender |
| CZFS | Revenue | 2023–2025 | -34% to -28% | TOTAL INTEREST AND DIVIDEND INCOME | a lender |
| CZWI | Revenue | 2023–2025 | -37% to -29% | Total interest and dividend income | a lender |
| DOW | Net income | 2017, 2023 | -22% to -11% | Net income (loss) | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| EBC | Revenue | 2023–2025 | -61% to -23% | Total interest and dividend income | a lender |
| EBMT | Revenue | 2024–2025 | -22% to -16% | Total interest and dividend income | a lender |
| ECBK | Revenue | 2021–2023 | -53% to -11% | Total interest and dividend income | a lender |
| EFSC | Revenue | 2023–2025 | -25% to -17% | Interest and Dividend Income, Operating, Total | a lender |
| EFSI | Revenue | 2023–2025 | -30% to -20% | Total interest and dividend income | a lender |
| EGBN | Revenue | 2018–2019, 2022–2025 | -55% to -14% | Total interest income | a lender |
| EMYB | Revenue | 2018–2019, 2023–2025 | -39% to -11% | Total Interest Income | a lender |
| ENBP | Revenue | 2023–2025 | -19% to -14% | Total interest and dividend income | a lender |
| EQBK | Revenue | 2018–2019, 2023–2025 | -43% to -11% | Total interest and dividend income | a lender |
| EWBC | Revenue | 2019, 2023–2025 | -38% to -10% | Total interest and dividend income | a lender |
| EWSB | Revenue | 2024–2025 | -48% to -43% | Total interest income | a lender |
| FBIZ | Revenue | 2023–2025 | -34% to -26% | Total interest income | a lender |
| FBK | Revenue | 2023–2025 | -37% to -30% | us-gaap:InterestAndDividendIncomeOperating | a lender |
| FBLA | Revenue | 2025 | -21% | Total interest and dividend income | a lender |
| FBNC | Revenue | 2023–2025 | -33% to -17% | Total interest income | a lender |
| FCF | Revenue | 2024–2025 | -20% to -17% | Total interest income | a lender |
| FDBC | Revenue | 2023–2025 | -24% to -22% | Total interest income | a lender |
| FFIN | Revenue | 2024–2025 | -12% to -10% | Total interest income | a lender |
| FGBI | Revenue | 2018–2019, 2021–2025 | -55% to -10% | Total Interest Income | a lender |
| FIP | Net income | 2025 | -30% | Net loss | the readers' line is the group's profit including minority holders; the site shows the shareholders' share (decided 2026-11-28) |
| FISI | Revenue | 2023–2025 | -63% to -25% | Total interest income | a lender |
| FKYS | Revenue | 2023–2025 | -45% to -38% | Total interest income | a lender |
| FLG | Revenue | 2024 | -57% | Total interest income | a lender |
| FLUT | Net income | 2024 | -33% | Net income (loss) | the readers' line is the group's profit including minority holders; the site shows the shareholders' share (decided 2026-11-28) |
| FMAO | Revenue | 2023–2025 | -38% to -30% | Total interest income | a lender |
| FMBM | Revenue | 2023–2025 | -31% to -22% | Total interest and dividend income | a lender |
| FMCB | Revenue | 2024–2025 | -16% to -13% | Total interest income | a lender |
| FMCC | Revenue | 2016 | -77% | Total interest income | a lender |
| FMFG | Revenue | 2019, 2023–2025 | -41% to -12% | Total interest income | a lender |
| FMNB | Revenue | 2023–2025 | -25% to -16% | TOTAL INTEREST AND DIVIDEND INCOME | a lender |
| FNB | Revenue | 2023–2025 | -29% to -20% | Total Interest Income | a lender |
| FNLC | Revenue | 2018–2019, 2023–2025 | -46% to -11% | Total interest and dividend income | a lender |
| FNMA | Revenue | 2016–2025 | -82% to -70% | Total interest income | ours is the filing's us-gaap:RevenuesNetOfInterestExpense, not the readers' headline |
| FNRN | Revenue | 2024–2025 | -11% to -11% | Total interest and dividend income | a lender |
| FNWB | Revenue | 2023–2025 | -39% to -35% | Total interest income | a lender |
| FNWD | Revenue | 2023–2025 | -28% to -20% | Total interest income | a lender |
| FOA | Revenue | 2020 | -86% | TOTAL REVENUES | a lender |
| FRAF | Revenue | 2023–2025 | -30% to -11% | Total interest income | a lender |
| FRME | Revenue | 2023–2025 | -32% to -27% | Total Interest Income | a lender |
| FRST | Revenue | 2016–2019, 2023–2024 | -30% to -12% | Total interest and dividend income | a lender |
| FSBC | Revenue | 2023–2025 | -39% to -32% | Total interest and fee income | a lender |
| FSBW | Revenue | 2023–2025 | -23% to -14% | Total interest and dividend income | a lender |
| FSUN | Revenue | 2024–2025 | -16% to -10% | Total interest income | a lender |
| FTFT | Net income | 2020 | -200% | Net Income (Loss) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| FULT | Revenue | 2023–2025 | -22% to -15% | Total Interest Income | a lender |
| FUNC | Revenue | 2023–2024 | -13% to -12% | Total interest income | a lender |
| FVCB | Revenue | 2017–2020, 2022–2025 | -62% to -13% | Total interest and dividend income | a lender |
| FWDI | Revenue | 2023 | -38% | Revenues, net | a lender |
| GABC | Revenue | 2024–2025 | -14% to -13% | TOTAL INTEREST INCOME | a lender |
| GBCI | Revenue | 2023–2025 | -27% to -20% | Total interest income | a lender |
| GBFH | Revenue | 2024 | -17% | Total interest income | a lender |
| GCBC | Revenue | 2023–2026 | -37% to -13% | Total interest income | a lender |
| GLBZ | Revenue | 2024 | -20% | Total Interest Income | a lender |
| GPUS | Net income | 2024 | -10% | Net loss | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| GSBC | Revenue | 2019, 2023–2025 | -32% to -10% | Total Interest Income | a lender |
| HAFC | Revenue | 2018–2019 | -18% to -12% | Total interest and dividend income | a lender |
| HBAN | Revenue | 2025 | -21% | Total interest income | a lender |
| HBCP | Revenue | 2023–2025 | -27% to -17% | Total interest income | a lender |
| HBNC | Revenue | 2023–2024 | -46% to -40% | Total interest income | a lender |
| HBT | Revenue | 2024 | -11% | Total interest and dividend income | a lender |
| HFBL | Revenue | 2019, 2023–2026 | -36% to -11% | Total interest income | a lender |
| HFWA | Revenue | 2023–2025 | -30% to -14% | Total interest income | a lender |
| HGTY | Net income | 2023–2025 | -78% to -28% | us-gaap:ProfitLoss | the readers' line is the group's profit including minority holders; the site shows the shareholders' share (decided 2026-11-28) |
| HNVR | Revenue | 2020, 2023–2025 | -49% to -29% | Total interest income | a lender |
| HOMB | Revenue | 2023–2025 | -22% to -15% | Total interest income | a lender |
| HOPE | Revenue | 2018–2020, 2022–2025 | -50% to -12% | Total interest income | a lender |
| HWBK | Revenue | 2023–2025 | -27% to -18% | Total interest income | a lender |
| HWC | Revenue | 2023–2024 | -15% to -14% | Total interest income | a lender |
| HYNE | Revenue | 2024–2025 | -36% to -25% | Total interest income | a lender |
| HZN | Net income | 2016 | -12% | Net income (loss) | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| IBCP | Revenue | 2023–2025 | -17% to -14% | Total Interest Income | a lender |
| IBKR | Net income | 2016–2025 | -90% to -77% | Net income | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| IE | Net income | 2021 | -13% | Net loss | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| IEP | Revenue | 2017 | -20% | Total revenues | ours is the filing's us-gaap:SalesRevenueGoodsNet, not the readers' headline |
| INBK | Revenue | 2020–2025 | -64% to -11% | Total interest income | a lender |
| INDB | Revenue | 2024–2025 | -19% to -16% | Total interest and dividend income | a lender |
| ISBA | Revenue | 2019, 2024–2025 | -22% to -15% | Total interest income | a lender |
| ISTR | Revenue | 2017–2018 | -17% to -13% | Total interest income | a lender |
| IVZ | Net income | 2025 | -61% | Net income/(loss) attributable to Invesco Ltd. | between the group's profit and the common shareholders' line |
| JAGX | Net income | 2021–2023 | -100% to -100% | Net loss attributable to common stockholders | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| JMSB | Revenue | 2022–2025 | -65% to -14% | Total interest and dividend income | a lender |
| JUVF | Revenue | 2023–2025 | -23% to -16% | Total interest income | a lender |
| KEY | Revenue | 2024 | -46% | Total interest income | a lender |
| KFFB | Revenue | 2018–2023 | -28% to -11% | Total interest income | a lender |
| KRC | Net income | 2022–2023 | -11% to -10% | NET INCOME | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| KRNY | Revenue | 2017–2019, 2023–2026 | -57% to -18% | Total Interest Income | a lender |
| KRP | Net income | 2019–2021, 2023 | -56% to -20% | us-gaap:ProfitLoss | the readers' line is the group's profit including minority holders; the site shows the shareholders' share (decided 2026-11-28) |
| KWY | Net income | 2021–2022 | -124% to -32% | Net loss attributable to common shareholders | between the group's profit and the common shareholders' line |
| LARK | Revenue | 2023–2025 | -18% to -13% | Total interest income | a lender |
| LCNB | Revenue | 2024–2025 | -23% to -10% | TOTAL INTEREST INCOME | a lender |
| LKFN | Revenue | 2023–2025 | -32% to -28% | Total interest income | a lender |
| LSBK | Revenue | 2024–2025 | -30% to -23% | Total Interest Income | a lender |
| MBBC | Revenue | 2023–2026 | -30% to -11% | Total interest income | a lender |
| MBIN | Revenue | 2019, 2023–2025 | -49% to -20% | Total interest income | a lender |
| MBWM | Revenue | 2023–2025 | -28% to -17% | Total interest income | a lender |
| MCB | Revenue | 2019 | -17% | Total interest income | a lender |
| MCHB | Revenue | 2018, 2023 | -48% to -16% | Total interest income | a lender |
| MEGR | Net income | 2021 | -200% | Net Loss | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| MFIN | Revenue | 2019–2020, 2022–2025 | -28% to -11% | Total interest income | a lender |
| MGYR | Revenue | 2018–2020, 2023 | -20% to -10% | Total interest and dividend income | a lender |
| MKZR | Net income | 2023 | -15% | Net income (loss) attributable to common stockholders | between the group's profit and the common shareholders' line |
| MNSB | Revenue | 2018–2020 | -25% to -14% | Total Interest Income | a lender |
| MPB | Revenue | 2019, 2023–2025 | -37% to -13% | Total Interest Income | a lender |
| MSBB | Revenue | 2024–2025 | -23% to -20% | Total interest income | a lender |
| MSS | Net income | 2022 | -200% | Net Income (Loss) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| MVBF | Revenue | 2023–2024 | -25% to -18% | Total interest income | a lender |
| MYFW | Revenue | 2023–2025 | -40% to -36% | Total interest and dividend income | a lender |
| NBBK | Revenue | 2023–2025 | -41% to -33% | Total interest and dividend income | a lender |
| NECB | Revenue | 2020, 2023–2025 | -34% to -15% | Total Interest Income | a lender |
| NIC | Revenue | 2023–2025 | -28% to -17% | Total interest income | a lender |
| NWBI | Revenue | 2024–2025 | -22% to -13% | Total interest income | a lender |
| OBT | Revenue | 2023–2024 | -15% to -14% | TOTAL INTEREST INCOME | a lender |
| OPHC | Revenue | 2016–2020, 2023–2025 | -36% to -21% | Total interest income | a lender |
| ORRF | Revenue | 2023–2025 | -23% to -13% | Total interest income | a lender |
| OVBC | Revenue | 2024–2025 | -22% to -18% | Total interest and dividend income | a lender |
| PB | Revenue | 2023–2025 | -27% to -20% | Total interest income | a lender |
| PBA | Net income | 2017–2019 | -87% to -68% | Earnings attributable to shareholders | ours is the filing's ifrs-full:ProfitLossAttributableToOwnersOfParent, not the readers' headline |
| PBFS | Revenue | 2025 | -12% | Total interest and dividend income | a lender |
| PCB | Revenue | 2024–2025 | -45% to -41% | Total interest income | a lender |
| PDLB | Revenue | 2019, 2022–2025 | -49% to -12% | Total interest and dividend income | a lender |
| PEBO | Revenue | 2018–2019, 2024–2025 | -16% to -11% | Total interest income | a lender |
| PFIS | Revenue | 2023–2025 | -36% to -28% | Total interest income | a lender |
| PFS | Revenue | 2023–2025 | -34% to -22% | Total interest and dividend income | a lender |
| PFSB | Revenue | 2023–2025 | -26% to -18% | us-gaap:InterestAndDividendIncomeOperating | a lender |
| PKBK | Revenue | 2017–2020, 2023–2025 | -50% to -14% | Total interest income | a lender |
| PNBK | Revenue | 2017–2020 | -36% to -17% | Total interest and dividend income | a lender |
| PNFP | Revenue | 2023–2025 | -36% to -26% | Total interest income | a lender |
| PROV | Revenue | 2023–2026 | -31% to -11% | Total interest income | a lender |
| QCRH | Revenue | 2017–2020, 2022–2023 | -35% to -10% | Revenue | a lender |
| QNBC | Revenue | 2023–2025 | -41% to -35% | Total interest income | a lender |
| QNTO | Revenue | 2023–2025 | -44% to -38% | Total Interest and Dividend Income | a lender |
| RBB | Revenue | 2018–2020, 2022–2025 | -47% to -11% | Total interest income | a lender |
| RBCAA | Revenue | 2024 | -11% | Total interest income | ours is the filing's us-gaap:Revenues, not the readers' headline |
| RC | Revenue | 2021–2025 | -89% to -20% | Interest income | a lender |
| RJF | Revenue | 2023–2025 | -14% to -11% | Total revenues | ours is the filing's us-gaap:RevenuesNetOfInterestExpense, not the readers' headline |
| RMBI | Revenue | 2019, 2022–2025 | -46% to -10% | Total interest income | a lender |
| RRBI | Revenue | 2024–2025 | -20% to -16% | Total Interest and Dividend Income | a lender |
| RVSB | Revenue | 2024–2026 | -31% to -14% | Total interest and dividend income | a lender |
| RWT | Revenue | 2014–2016, 2018–2019, 2023 | -77% to -12% | Total interest income | a lender |
| SBCF | Revenue | 2023–2025 | -29% to -18% | Total Interest Income | a lender |
| SBDS | Net income | 2023–2025 | -43% to -30% | Net income (loss) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| SBSI | Revenue | 2019, 2023–2025 | -41% to -12% | Total interest income | a lender |
| SFBC | Revenue | 2019, 2023–2025 | -38% to -10% | Total interest income | a lender |
| SFBS | Revenue | 2018–2019, 2023–2025 | -49% to -14% | Total interest income | a lender |
| SFDL | Revenue | 2023–2025 | -33% to -25% | Total Interest Income | a lender |
| SFNC | Revenue | 2023–2025 | -92% to -33% | TOTAL INTEREST INCOME | a lender |
| SIM | Net income | 2020 | -200% | Controlling interest | ours is the filing's ifrs-full:ProfitLossAttributableToOwnersOfParent, not the readers' headline |
| SLBK | Revenue | 2024–2025 | -13% to -12% | Total Interest and Dividend Income | a lender |
| SLM | Revenue | 2016–2020, 2022–2025 | -30% to -10% | Total interest income | a lender |
| SMBC | Revenue | 2019–2020, 2023–2026 | -34% to -11% | TOTAL INTEREST INCOME | a lender |
| SNNF | Revenue | 2024–2025 | -25% to -24% | Total interest income | a lender |
| SNUS-PH | Revenue | 2023–2025 | -32% to -24% | TOTAL INTEREST INCOME | a lender |
| SPFI | Revenue | 2024–2025 | -19% to -16% | Total interest income | a lender |
| SRBK | Revenue | 2025–2026 | -33% to -28% | Total interest income | a lender |
| SRCE | Revenue | 2023–2025 | -20% to -11% | Total interest income | a lender |
| SRE | Net income | 2023–2025 | -18% to -11% | Net income | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| SSB | Revenue | 2023–2025 | -21% to -11% | Total interest income | a lender |
| SSP | Net income | 2016–2017 | -20% to -12% | Net income (loss) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| STBA | Revenue | 2023–2025 | -26% to -15% | Total Interest and Dividend Income | a lender |
| STLE | Revenue | 2024 | -30% | Total Interest and Dividend Income | a lender |
| STRS | Net income | 2023 | -10% | Net (loss) income and total comprehensive (loss) income | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| SYBT | Revenue | 2024–2025 | -15% to -15% | Total interest income | a lender |
| TCBS | Revenue | 2023–2025 | -53% to -27% | Total interest income | a lender |
| TFC | Revenue | 2023–2025 | -47% to -17% | Total interest income | a lender |
| TFSL | Revenue | 2017–2026 | -59% to -26% | Total interest and dividend income | a lender |
| THC | Net income | 2018, 2020–2025 | -78% to -21% | Net income | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| THFF | Revenue | 2024–2025 | -18% to -14% | TOTAL INTEREST INCOME | a lender |
| TKO | Net income | 2022 | -100% | us-gaap:ProfitLoss | the readers' line is the group's profit including minority holders; the site shows the shareholders' share (decided 2026-11-28) |
| TMP | Revenue | 2023–2024 | -26% to -14% | Total Interest and Dividend Income | a lender |
| TONX | Revenue | 2022 | -15% | Total revenue | a lender |
| TRMK | Revenue | 2023–2025 | -42% to -16% | Total Interest Income | a lender |
| TRST | Revenue | 2023–2025 | -29% to -16% | Total interest and dividend income | a lender |
| TSBK | Revenue | 2024–2025 | -21% to -19% | Total interest and dividend income | a lender |
| TWFG | Net income | 2025 | -81% | Net income | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| TXCP | Revenue | 2018–2019, 2023–2025 | -46% to -15% | Total interest income | a lender |
| TXNM | Net income | 2018–2019, 2023, 2025 | -17% to -11% | Net Earnings | the readers' line is the group's profit including minority holders; the site shows the shareholders' share (decided 2026-11-28) |
| UBCP | Revenue | 2023–2025 | -26% to -19% | Total interest and dividend income | a lender |
| UBSI | Revenue | 2023–2025 | -31% to -25% | Total interest income | a lender |
| UMBF | Revenue | 2023–2025 | -25% to -20% | Total interest income | a lender |
| UNB | Revenue | 2023–2025 | -29% to -16% | Total interest and dividend income | a lender |
| UNTY | Revenue | 2019, 2023–2025 | -31% to -11% | Total interest income | a lender |
| USCB | Revenue | 2023–2025 | -38% to -35% | Total interest income | a lender |
| UVSP | Revenue | 2023–2025 | -27% to -20% | Total interest income | ours is the filing's us-gaap:Revenues, not the readers' headline |
| UWHR | Revenue | 2024–2025 | -17% to -13% | Total interest income | a lender |
| VABK | Revenue | 2023–2025 | -29% to -17% | Total interest and dividend income | a lender |
| VLY | Revenue | 2018–2019, 2023–2025 | -45% to -14% | Total interest income | a lender |
| VRTS | Net income | 2024 | -20% | Net Income (Loss) | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| WAFD | Revenue | 2017 | -12% | Total Income | a lender |
| WAL | Revenue | 2023 | -35% | Total interest income | a lender |
| WBHC | Revenue | 2023–2025 | -34% to -25% | Total interest income | a lender |
| WNEB | Revenue | 2016, 2018–2020, 2023–2025 | -34% to -11% | Total interest and dividend income | a lender |
| WPM | Net income | 2020 | -71% | Net earnings | the readers' line is the group's profit including minority holders; the site shows the shareholders' share (decided 2026-11-28) |
| WSBK | Revenue | 2024–2026 | -55% to -48% | Total interest and dividend income | a lender |
| WTBA | Revenue | 2018–2019, 2022–2025 | -58% to -17% | Total interest income | a lender |
| ZION | Revenue | 2023–2025 | -27% to -19% | Total interest income | ours is the filing's us-gaap:RevenuesNetOfInterestExpense, not the readers' headline |

## Missing (562)

Two or more readers agree on a figure for a year we don't publish.

| Company | Measure | Year | Ours | Filing | Gap | Readers | Line | Filing | Cause |
|---|---|---:|---:|---:|---:|---|---|---|---|
| ABAT | Net income | 2017 |  | -2.7M |  | AD | us-gaap:NetIncomeLoss | [10-K/A 2018-01-18](https://www.sec.gov/Archives/edgar/data/1576873/000107878218000049/) |  |
| ABVC | Net income | 2016 |  | -11.0M |  | ABCD | Net loss | [10-K/A 2017-09-22](https://www.sec.gov/Archives/edgar/data/1173313/000121390017009907/) |  |
| ABVC | Net income | 2017 |  | -4.1M |  | ABCD | Net loss | [10-KT 2018-04-13](https://www.sec.gov/Archives/edgar/data/1173313/000121390018004408/) |  |
| ABX | Net income | 2021 |  | 15.8M |  | ABCD | Net Income (Loss) | [10-K 2022-06-22](https://www.sec.gov/Archives/edgar/data/1814287/000156459022023957/) |  |
| ACB | Revenue | 2026 |  | 342.4M |  | BCD | Revenue | [40-F 2026-06-11](https://www.sec.gov/Archives/edgar/data/1683541/000162828026042364/) |  |
| ACB | Net income | 2026 |  | -136.0M |  | BCD | Net income (loss) | [40-F 2026-06-11](https://www.sec.gov/Archives/edgar/data/1683541/000162828026042364/) |  |
| ACTG | Revenue | 2016 |  | 152.7M |  | BCD | Revenues | [10-K 2017-03-10](https://www.sec.gov/Archives/edgar/data/934549/000093454917000006/) |  |
| ACTG | Net income | 2016 |  | -54.1M |  | ABCD | Net loss attributable to Acacia Research Corporation | [10-K 2017-03-10](https://www.sec.gov/Archives/edgar/data/934549/000093454917000006/) |  |
| AEMD | Net income | 2025 |  | -13.4M |  | ABCD | NET LOSS ATTRIBUTABLE TO COMMON STOCKHOLDERS | [10-K 2025-06-26](https://www.sec.gov/Archives/edgar/data/882291/000168316825004780/) |  |
| AEMD | Net income | 2026 |  | -7.2M |  | ABCD | NET LOSS ATTRIBUTABLE TO COMMON STOCKHOLDERS | [10-K 2026-06-10](https://www.sec.gov/Archives/edgar/data/882291/000168316826004710/) |  |
| AENT | Net income | 2021 |  | 3.2M |  | ABCD | Net income (loss) | [10-K 2022-03-28](https://www.sec.gov/Archives/edgar/data/1823584/000141057822000574/) |  |
| AFCG | Net income | 2021 |  | 21.0M |  | ABCD | Net income | [10-K 2022-03-10](https://www.sec.gov/Archives/edgar/data/1822523/000114036122008768/) |  |
| AGIG | Revenue | 2016 |  | 165,910 |  | BCD | OIL AND GAS REVENUE | [10-K 2017-03-16](https://www.sec.gov/Archives/edgar/data/1156041/000149315217002481/) |  |
| AGIG | Net income | 2016 |  | -2.6M |  | ABCD | Net loss | [10-K 2017-03-16](https://www.sec.gov/Archives/edgar/data/1156041/000149315217002481/) |  |
| AIMD | Net income | 2016 |  | -669,982 |  | ABCD | Net loss | [10-K 2017-04-17](https://www.sec.gov/Archives/edgar/data/1014763/000101476317000003/) |  |
| AISP | Net income | 2021 |  | 5.0M |  | ABCD | Net income | [10-K 2022-04-06](https://www.sec.gov/Archives/edgar/data/1842566/000121390022018458/) |  |
| AITX | Net income | 2016 |  | 33.8M |  | ABCD | NET INCOME (LOSS) | [10-K/A 2017-06-19](https://www.sec.gov/Archives/edgar/data/1498148/000155335017000770/) |  |
| ALIT | Revenue | 2020 |  | 2.7bn |  | ABCD | Revenue | [10-K 2022-03-10](https://www.sec.gov/Archives/edgar/data/1809104/000095017022003360/) |  |
| ALIT | Net income | 2021 |  | -35.0M |  | AD | us-gaap:NetIncomeLoss | [10-K 2024-02-29](https://www.sec.gov/Archives/edgar/data/1809104/000095017024022978/) |  |
| ALLR | Net income | 2021 |  | -26.6M |  | ABCD | Net loss | [10-K 2022-05-17](https://www.sec.gov/Archives/edgar/data/1860657/000121390022027311/) |  |
| ALLR | Net income | 2022 |  | -16.1M |  | ABCD | Net loss | [10-K 2023-03-13](https://www.sec.gov/Archives/edgar/data/1860657/000121390023019295/) |  |
| AMBO | Revenue | 2016 |  | 59.3M |  | BD | - Educational program and services | [20-F 2017-03-23](https://www.sec.gov/Archives/edgar/data/1494558/000114420417016256/) |  |
| AMBO | Net income | 2016 |  | -5.1M |  | ABD | NET (LOSS) INCOME ATTRIBUTABLE TO AMBOW EDUCATION HOLDING LTD. | [20-F 2017-03-23](https://www.sec.gov/Archives/edgar/data/1494558/000114420417016256/) |  |
| AMCI | Net income | 2022 |  | -42,578 |  | ABCD | Net loss | [10-K 2023-03-31](https://www.sec.gov/Archives/edgar/data/1937891/000149315223010328/) |  |
| AMCI | Net income | 2023 |  | 2.9M |  | ABCD | Net income (loss) | [10-K 2024-04-16](https://www.sec.gov/Archives/edgar/data/1937891/000149315224014881/) |  |
| AMOD | Net income | 2022 |  | 11.9M |  | ABCD | Net income | [10-K 2023-04-19](https://www.sec.gov/Archives/edgar/data/1862463/000119312523105424/) |  |
| ANGX | Net income | 2022 |  | 18.1M |  | ABCD | Net income | [10-K 2023-05-30](https://www.sec.gov/Archives/edgar/data/1865200/000110465923066186/) |  |
| ANIX | Net income | 2022 |  | -13.6M |  | ABCD | Net loss attributable to common stockholders | [10-K 2023-01-04](https://www.sec.gov/Archives/edgar/data/715446/000149315223000346/) |  |
| ANNA | Net income | 2021 |  | -482,997 |  | BD | Net loss | [10-K 2022-04-08](https://www.sec.gov/Archives/edgar/data/1845123/000119312522100441/) |  |
| ANNA | Net income | 2022 |  | 1.5M |  | ABCD | Net income (loss) | [10-K/A 2023-09-13](https://www.sec.gov/Archives/edgar/data/1845123/000119312523233650/) |  |
| APLM | Revenue | 2025 |  | 8.5M |  | BCD | Revenue | [20-F 2026-04-24](https://www.sec.gov/Archives/edgar/data/1944885/000119312526177357/) |  |
| APLM | Net income | 2025 |  | -10.9M |  | CD | Loss and total comprehensive loss for the period, net of taxation, attributable to owners of the Company | [20-F 2026-04-24](https://www.sec.gov/Archives/edgar/data/1944885/000119312526177357/) |  |
| AQB | Net income | 2024 |  | -149.2M |  | ABCD | us-gaap:NetIncomeLoss | [10-K 2025-03-27](https://www.sec.gov/Archives/edgar/data/1603978/000160397825000014/) |  |
| ASBP | Net income | 2022 |  | 3.3M |  | ABCD | Net income (loss) | [10-K 2023-03-21](https://www.sec.gov/Archives/edgar/data/1847345/000141057823000316/) |  |
| ASBP | Net income | 2023 |  | 4.5M |  | ABCD | Net income | [10-K 2024-03-11](https://www.sec.gov/Archives/edgar/data/1847345/000149315224009602/) |  |
| ATHE | Net income | 2026 |  | -23.4M |  | BCD | Loss for the year | [20-F 2026-08-28](https://www.sec.gov/Archives/edgar/data/1131343/000143774926029135/) |  |
| ATRA | Revenue | 2021 |  | 20.3M |  | BCD | License and collaboration revenue | [10-K 2022-02-28](https://www.sec.gov/Archives/edgar/data/1604464/000156459022007633/) |  |
| ATRA | Net income | 2021 |  | -340.1M |  | ABCD | Net loss | [10-K 2022-02-28](https://www.sec.gov/Archives/edgar/data/1604464/000156459022007633/) |  |
| AUC | Net income | 2026 |  | -421,021 |  | AC | us-gaap:NetIncomeLoss | [20-F 2026-11-25](https://www.sec.gov/Archives/edgar/data/1755058/000121390026124013/) |  |
| AUPH | Revenue | 2017 |  | 418,000 |  | ABCD | Licensing revenue | [40-F 2018-03-15](https://www.sec.gov/Archives/edgar/data/1600620/000162828018003228/) |  |
| AUPH | Net income | 2017 |  | -70.8M |  | ABCD | Net loss for the year | [40-F 2018-03-15](https://www.sec.gov/Archives/edgar/data/1600620/000162828018003228/) |  |
| AVX | Net income | 2021 |  | -6.6M |  | ABCD | us-gaap:NetIncomeLoss | [10-K 2022-03-30](https://www.sec.gov/Archives/edgar/data/1826397/000149315222008083/) |  |
| BESS | Net income | 2024 |  | -2.8M |  | ABCD | NET LOSS | [10-K 2025-05-30](https://www.sec.gov/Archives/edgar/data/1066764/000164117225013018/) |  |
| BETR | Net income | 2021 |  | -6.5M |  | ABCD | Net loss | [10-K/A 2023-04-17](https://www.sec.gov/Archives/edgar/data/1835856/000110465923045826/) |  |
| BGDE | Net income | 2016 |  | -916,000 |  | AD | us-gaap:NetIncomeLoss | [10-K 2017-03-23](https://www.sec.gov/Archives/edgar/data/1218683/000121390017002745/) |  |
| BKSY | Net income | 2019 |  | 350,893 |  | ABCD | Net income (loss) | [10-K 2020-03-06](https://www.sec.gov/Archives/edgar/data/1753539/000119312520065257/) |  |
| BMO | Revenue | 2026 |  | 39.0bn |  | BC | Total Revenue | [40-F 2026-12-02](https://www.sec.gov/Archives/edgar/data/927971/000119312526485117/) |  |
| BMO | Net income | 2026 |  | 9.4bn |  | BC | Bank shareholders | [40-F 2026-12-02](https://www.sec.gov/Archives/edgar/data/927971/000119312526485117/) |  |
| BNAI | Net income | 2021 |  | 5.1M |  | ABCD | Net income (loss) | [10-K 2022-03-11](https://www.sec.gov/Archives/edgar/data/1838163/000119312522073440/) |  |
| BNAI | Net income | 2022 |  | 7.2M |  | ABCD | Net income | [10-K 2023-03-30](https://www.sec.gov/Archives/edgar/data/1838163/000119312523085720/) |  |
| BNS | Revenue | 2026 |  | 40.2bn |  | BC | Total revenue | [40-F 2026-12-02](https://www.sec.gov/Archives/edgar/data/9631/000119312526484375/) |  |
| BRLS | Net income | 2021 |  | -407,624 |  | BD | Net loss | [10-K 2022-03-31](https://www.sec.gov/Archives/edgar/data/1852973/000121390022016349/) |  |
| BRLS | Net income | 2022 |  | -302,544 |  | ABCD | Net loss | [10-K 2023-03-31](https://www.sec.gov/Archives/edgar/data/1852973/000121390023025396/) |  |
| BSIN | Revenue | 2016 |  | 5.7M |  | BD | Total revenue | [10-K 2017-04-17](https://www.sec.gov/Archives/edgar/data/101594/000161577417001735/) |  |
| BSIN | Net income | 2016 |  | -14.1M |  | ABCD | Net loss | [10-K 2017-04-17](https://www.sec.gov/Archives/edgar/data/101594/000161577417001735/) |  |
| BURU | Net income | 2021 |  | 17.8M |  | ABCD | Net income (loss) | [10-K 2022-03-31](https://www.sec.gov/Archives/edgar/data/1814215/000110465922041015/) |  |
| BWIN | Net income | 2018 |  | -624,000 |  | ABCD | Net loss attributable to BRP Group, Inc. | [10-K 2020-03-24](https://www.sec.gov/Archives/edgar/data/1781755/000178175520000022/) |  |
| BWIN | Net income | 2019 |  | -8.7M |  | ABCD | us-gaap:NetIncomeLoss | [10-K 2020-03-24](https://www.sec.gov/Archives/edgar/data/1781755/000178175520000022/) |  |
| BWIN | Net income | 2020 |  | -15.7M |  | ABCD | Net loss attributable to BRP Group, Inc. | [10-K 2021-03-11](https://www.sec.gov/Archives/edgar/data/1781755/000178175521000015/) |  |
| BXMT | Revenue | 2016 |  | 498.0M |  | ABD | Interest and related income | [10-K 2017-02-14](https://www.sec.gov/Archives/edgar/data/1061630/000119312517043457/) |  |
| BXMT | Net income | 2016 |  | 238.3M |  | ABCD | Net income attributable to Blackstone Mortgage Trust, Inc. | [10-K 2017-02-14](https://www.sec.gov/Archives/edgar/data/1061630/000119312517043457/) |  |
| BXMT | Revenue | 2017 |  | 537.9M |  | ABD | Interest and related income | [10-K 2018-02-13](https://www.sec.gov/Archives/edgar/data/1061630/000119312518042819/) |  |
| BXMT | Net income | 2017 |  | 217.6M |  | ABCD | Net income attributable to Blackstone Mortgage Trust, Inc. | [10-K 2018-02-13](https://www.sec.gov/Archives/edgar/data/1061630/000119312518042819/) |  |
| BXMT | Revenue | 2018 |  | 756.1M |  | ABD | Interest and related income | [10-K 2019-02-12](https://www.sec.gov/Archives/edgar/data/1061630/000119312519035956/) |  |
| BXMT | Net income | 2018 |  | 285.1M |  | ABCD | Net income attributable to Blackstone Mortgage Trust, Inc. | [10-K 2019-02-12](https://www.sec.gov/Archives/edgar/data/1061630/000119312519035956/) |  |
| BXMT | Revenue | 2019 |  | 882.7M |  | ABD | Interest and related income | [10-K 2020-02-11](https://www.sec.gov/Archives/edgar/data/1061630/000119312520031332/) |  |
| BXMT | Net income | 2019 |  | 305.6M |  | ABCD | Net income attributable to Blackstone Mortgage Trust, Inc. | [10-K 2020-02-11](https://www.sec.gov/Archives/edgar/data/1061630/000119312520031332/) |  |
| BXMT | Revenue | 2020 |  | 779.6M |  | ABD | Interest and related income | [10-K 2021-02-10](https://www.sec.gov/Archives/edgar/data/1061630/000119312521035299/) |  |
| BXMT | Net income | 2020 |  | 137.7M |  | ABCD | Net income attributable to Blackstone Mortgage Trust, Inc. | [10-K 2021-02-10](https://www.sec.gov/Archives/edgar/data/1061630/000119312521035299/) |  |
| BXMT | Revenue | 2021 |  | 854.7M |  | ABD | Interest and related income | [10-K 2022-02-09](https://www.sec.gov/Archives/edgar/data/1061630/000106163022000016/) |  |
| BXMT | Net income | 2021 |  | 419.2M |  | ABCD | Net income attributable to Blackstone Mortgage Trust, Inc. | [10-K 2022-02-09](https://www.sec.gov/Archives/edgar/data/1061630/000106163022000016/) |  |
| BZAI | Net income | 2022 |  | 1.7M |  | ABCD | Net income (loss) | [10-K 2023-04-21](https://www.sec.gov/Archives/edgar/data/1871638/000141057823000752/) |  |
| BZAI | Net income | 2023 |  | 1.3M |  | ABCD | Net income | [10-K 2024-05-07](https://www.sec.gov/Archives/edgar/data/1871638/000141057824000607/) |  |
| CAPS | Net income | 2016 |  | -663,000 |  | ACD | us-gaap:NetIncomeLoss | [10-K/A 2017-10-30](https://www.sec.gov/Archives/edgar/data/887151/000117184317006393/) |  |
| CCCC | Revenue | 2020 |  | 33.2M |  | BCD | Revenue from collaboration agreements | [10-K 2021-03-11](https://www.sec.gov/Archives/edgar/data/1662579/000156459021012531/) |  |
| CCCC | Net income | 2020 |  | -66.3M |  | ABCD | Net loss | [10-K 2021-03-11](https://www.sec.gov/Archives/edgar/data/1662579/000156459021012531/) |  |
| CELU | Net income | 2019 |  | 2.5M |  | ABCD | Net income (loss) | [10-K 2020-03-24](https://www.sec.gov/Archives/edgar/data/1752828/000121390020007185/) |  |
| CHAI | Revenue | 2020 |  | 6.0M |  | ABCD | Revenue (Note 27) | [20-F 2021-06-30](https://www.sec.gov/Archives/edgar/data/1649009/000121390021035102/) |  |
| CHAI | Net income | 2020 |  | -13.6M |  | ABCD | Net Income (loss) for the year | [20-F 2021-06-30](https://www.sec.gov/Archives/edgar/data/1649009/000121390021035102/) |  |
| CHAI | Revenue | 2021 |  | 7.5M |  | ABCD | Revenue | [20-F 2022-04-28](https://www.sec.gov/Archives/edgar/data/1649009/000157587222000349/) |  |
| CHAI | Net income | 2021 |  | -23.6M |  | ABCD | Net loss for the year | [20-F 2022-04-28](https://www.sec.gov/Archives/edgar/data/1649009/000157587222000349/) |  |
| CHAI | Revenue | 2022 |  | 6.5M |  | ABCD | Revenue | [20-F/A 2023-05-18](https://www.sec.gov/Archives/edgar/data/1649009/000121390023041221/) |  |
| CHAI | Net income | 2022 |  | -15.3M |  | ABCD | Net loss for the year | [20-F/A 2023-05-18](https://www.sec.gov/Archives/edgar/data/1649009/000121390023041221/) |  |
| CHAI | Revenue | 2023 |  | 8.2M |  | ABCD | Revenue | [20-F 2024-04-08](https://www.sec.gov/Archives/edgar/data/1649009/000121390024031251/) |  |
| CHAI | Net income | 2023 |  | -12.9M |  | ABCD | Net loss for the year | [20-F 2024-04-08](https://www.sec.gov/Archives/edgar/data/1649009/000121390024031251/) |  |
| CHGA | Net income | 2025 |  | -18.3M |  | ACD | us-gaap:NetIncomeLoss | [10-K 2026-03-30](https://www.sec.gov/Archives/edgar/data/1630212/000121390026036474/) |  |
| CIFR | Net income | 2020 |  | -107,031 |  | AD | us-gaap:NetIncomeLoss | [10-K/A 2021-06-14](https://www.sec.gov/Archives/edgar/data/1819989/000121390021032312/) |  |
| CIFR | Net income | 2021 |  | -72.2M |  | BD | Net loss | [10-K 2022-03-04](https://www.sec.gov/Archives/edgar/data/1819989/000095017022002861/) |  |
| CLS | Revenue | 2017 |  | 6.1bn |  | ABCD | Revenue | [20-F 2018-03-12](https://www.sec.gov/Archives/edgar/data/1030894/000162828018003056/) |  |
| CLS | Net income | 2017 |  | 105.0M |  | ABCD | Net earnings | [20-F 2018-03-12](https://www.sec.gov/Archives/edgar/data/1030894/000162828018003056/) |  |
| CLS | Revenue | 2018 |  | 6.6bn |  | ABCD | Revenue | [20-F 2019-03-11](https://www.sec.gov/Archives/edgar/data/1030894/000162828019002735/) |  |
| CLS | Net income | 2018 |  | 98.9M |  | ABCD | Net earnings | [20-F 2019-03-11](https://www.sec.gov/Archives/edgar/data/1030894/000162828019002735/) |  |
| CLS | Revenue | 2019 |  | 5.9bn |  | ABCD | Revenue | [20-F 2020-03-16](https://www.sec.gov/Archives/edgar/data/1030894/000103089420000010/) |  |
| CLS | Net income | 2019 |  | 70.3M |  | ABCD | Net earnings | [20-F 2020-03-16](https://www.sec.gov/Archives/edgar/data/1030894/000103089420000010/) |  |
| CLS | Revenue | 2020 |  | 5.7bn |  | ABCD | ifrs-full:RevenueFromContractsWithCustomers | [20-F 2021-03-15](https://www.sec.gov/Archives/edgar/data/1030894/000103089421000013/) |  |
| CLS | Net income | 2020 |  | 60.6M |  | ABCD | Net earnings | [20-F 2021-03-15](https://www.sec.gov/Archives/edgar/data/1030894/000103089421000013/) |  |
| CLS | Revenue | 2021 |  | 5.6bn |  | ABCD | Revenue | [20-F 2022-03-14](https://www.sec.gov/Archives/edgar/data/1030894/000103089422000008/) |  |
| CLS | Net income | 2021 |  | 103.9M |  | ABCD | Net earnings | [20-F 2022-03-14](https://www.sec.gov/Archives/edgar/data/1030894/000103089422000008/) |  |
| CM | Revenue | 2026 |  | 33.0bn |  | BC | Total revenue | [40-F 2026-12-03](https://www.sec.gov/Archives/edgar/data/1045520/000119312526485997/) |  |
| CM | Net income | 2026 |  | 10.3bn |  | BC | Net income attributable to equity shareholders | [40-F 2026-12-03](https://www.sec.gov/Archives/edgar/data/1045520/000119312526485997/) |  |
| CNSY | Revenue | 2019 |  | 7.0M |  | BD | Total development revenues | [10-K 2020-03-30](https://www.sec.gov/Archives/edgar/data/1095981/000156459020014165/) |  |
| CNSY | Net income | 2019 |  | -10.9M |  | ABCD | Net loss | [10-K 2020-03-30](https://www.sec.gov/Archives/edgar/data/1095981/000156459020014165/) |  |
| CNSY | Revenue | 2020 |  | 303,000 |  | BD | Total development revenues | [10-K 2021-02-22](https://www.sec.gov/Archives/edgar/data/1095981/000156459021007165/) |  |
| CNSY | Net income | 2020 |  | -8.2M |  | ABCD | Net loss | [10-K 2021-02-22](https://www.sec.gov/Archives/edgar/data/1095981/000156459021007165/) |  |
| CNSY | Net income | 2022 |  | -20.3M |  | ABCD | Net loss | [10-K 2023-02-23](https://www.sec.gov/Archives/edgar/data/1095981/000095017023004099/) |  |
| CNTB | Net income | 2021 |  | -202.3M |  | ABCD | Owners of the Company | [20-F 2024-04-16](https://www.sec.gov/Archives/edgar/data/1835268/000183526824000014/) |  |
| CNTB | Net income | 2022 |  | -118.1M |  | ABCD | Owners of the Company | [20-F 2024-04-16](https://www.sec.gov/Archives/edgar/data/1835268/000183526824000014/) |  |
| CNTM | Net income | 2022 |  | -3.8M |  | ABCD | us-gaap:NetIncomeLoss | [10-K 2023-04-20](https://www.sec.gov/Archives/edgar/data/1895249/000110465923047768/) |  |
| COCH | Net income | 2021 |  | -251,633 |  | ABCD | Net Loss | [10-K 2022-03-31](https://www.sec.gov/Archives/edgar/data/1840877/000110465922041094/) |  |
| COOT | Revenue | 2026 |  | 1.2M |  | BC | Sales revenue | [20-F 2026-11-03](https://www.sec.gov/Archives/edgar/data/1959994/000121390026115169/) |  |
| CRK | Revenue | 2016 |  | 175.7M |  | BD | Total oil and gas sales | [10-K 2017-02-24](https://www.sec.gov/Archives/edgar/data/23194/000156459017002442/) |  |
| CRK | Net income | 2016 |  | -135.1M |  | ABCD | Net loss | [10-K 2017-02-24](https://www.sec.gov/Archives/edgar/data/23194/000156459017002442/) |  |
| CRLBF | Revenue | 2020 |  | 476.3M |  | ABCD | Revenue, net | [40-F/A 2021-04-29](https://www.sec.gov/Archives/edgar/data/1832928/000119312521140825/) |  |
| CRLBF | Net income | 2020 |  | -81.9M |  | ABD | Net loss attributable to Cresco Labs Inc. | [40-F/A 2021-04-29](https://www.sec.gov/Archives/edgar/data/1832928/000119312521140825/) |  |
| CRLBF | Revenue | 2021 |  | 821.7M |  | ABCD | Revenue, net | [40-F 2022-04-05](https://www.sec.gov/Archives/edgar/data/1832928/000119312522096315/) |  |
| CRLBF | Net income | 2021 |  | -319.6M |  | ABD | Net (loss) attributable to Cresco Labs Inc. | [40-F 2022-04-05](https://www.sec.gov/Archives/edgar/data/1832928/000119312522096315/) |  |
| CRLBF | Revenue | 2022 |  | 842.7M |  | ABCD | Revenues, net | [40-F 2023-03-22](https://www.sec.gov/Archives/edgar/data/1832928/000183292823000003/) |  |
| CRLBF | Net income | 2022 |  | -212.0M |  | ABD | Net loss attributable to Cresco Labs Inc. | [40-F 2023-03-22](https://www.sec.gov/Archives/edgar/data/1832928/000183292823000003/) |  |
| CRVO | Net income | 2016 |  | -18.0M |  | ABCD | Net loss | [10-K 2017-03-31](https://www.sec.gov/Archives/edgar/data/1053691/000143774917005713/) |  |
| CRVO | Net income | 2017 |  | -1.4M |  | ABCD | Net loss | [10-K 2018-04-02](https://www.sec.gov/Archives/edgar/data/1053691/000143774918006050/) |  |
| CRVO | Net income | 2018 |  | -18.4M |  | ABCD | Net loss | [10-K 2019-03-19](https://www.sec.gov/Archives/edgar/data/1053691/000143774919005256/) |  |
| CRVO | Net income | 2019 |  | -11.8M |  | ABCD | Net loss | [10-K 2020-03-17](https://www.sec.gov/Archives/edgar/data/1053691/000143774920005469/) |  |
| CRVO | Net income | 2020 |  | -14.2M |  | ABCD | Net loss | [10-K 2021-03-17](https://www.sec.gov/Archives/edgar/data/1053691/000143774921006236/) |  |
| CRVO | Net income | 2021 |  | -24.1M |  | ABCD | Net loss | [10-K 2022-03-18](https://www.sec.gov/Archives/edgar/data/1053691/000143774922006737/) |  |
| CTGO | Net income | 2021 |  | 23.9M |  | ABCD | NET INCOME/(LOSS) | [10-K 2021-08-31](https://www.sec.gov/Archives/edgar/data/1502377/000143774921021206/) |  |
| CTGO | Net income | 2023 |  | -39.7M |  | ABCD | NET LOSS | [10-KT 2024-03-14](https://www.sec.gov/Archives/edgar/data/1502377/000095017024031469/) |  |
| CTGO | Net income | 2024 |  | -38.0M |  | ABCD | NET LOSS | [10-K 2025-03-17](https://www.sec.gov/Archives/edgar/data/1502377/000095017025039841/) |  |
| CTGO | Net income | 2025 |  | -36.1M |  | ABCD | NET LOSS | [10-K 2026-03-16](https://www.sec.gov/Archives/edgar/data/1502377/000119312526107141/) |  |
| CTOR | Net income | 2022 |  | 380,811 |  | ABCD | Net income (loss) | [10-K 2023-04-17](https://www.sec.gov/Archives/edgar/data/1851484/000149315223012545/) |  |
| CTXR | Net income | 2016 |  | -8.3M |  | ABCD | Net Loss | [10-K 2016-12-23](https://www.sec.gov/Archives/edgar/data/1506251/000147793216014315/) |  |
| CURLF | Revenue | 2020 |  | 626.6M |  | ABCD | Total revenues | [40-F 2021-04-29](https://www.sec.gov/Archives/edgar/data/1756770/000155837021005147/) |  |
| CURLF | Net income | 2020 |  | -61.7M |  | ABD | Net loss attributable to Curaleaf Holdings, Inc. | [40-F 2021-04-29](https://www.sec.gov/Archives/edgar/data/1756770/000155837021005147/) |  |
| CVM | Net income | 2016 |  | -11.5M |  | ABCD | NET LOSS | [10-K/A 2017-12-11](https://www.sec.gov/Archives/edgar/data/725363/000165495417011495/) |  |
| CVM | Net income | 2017 |  | -14.4M |  | ABCD | Net loss | [10-K 2017-12-29](https://www.sec.gov/Archives/edgar/data/725363/000165495417011928/) |  |
| CVM | Net income | 2018 |  | -31.8M |  | ABCD | Net loss | [10-K 2018-12-19](https://www.sec.gov/Archives/edgar/data/725363/000165495418014104/) |  |
| CVM | Net income | 2019 |  | -22.1M |  | ABCD | Net loss | [10-K/A 2019-12-23](https://www.sec.gov/Archives/edgar/data/725363/000165495419014164/) |  |
| CVM | Net income | 2020 |  | -30.3M |  | ABCD | Net loss | [10-K 2020-12-29](https://www.sec.gov/Archives/edgar/data/725363/000165495420013975/) |  |
| CVM | Net income | 2021 |  | -36.4M |  | ABCD | Net loss | [10-K 2021-12-21](https://www.sec.gov/Archives/edgar/data/725363/000165495421013417/) |  |
| CVM | Net income | 2022 |  | -36.7M |  | ABCD | Net loss | [10-K 2022-12-27](https://www.sec.gov/Archives/edgar/data/725363/000165495422016959/) |  |
| CWLXF | Revenue | 2018 |  | 2.6M |  | ABCD | Revenue | [40-F/A 2019-06-28](https://www.sec.gov/Archives/edgar/data/831609/000106299319002748/) |  |
| CWLXF | Net income | 2018 |  | -23.6M |  | ABCD | NET LOSS | [40-F/A 2019-06-28](https://www.sec.gov/Archives/edgar/data/831609/000106299319002748/) |  |
| CWLXF | Revenue | 2019 |  | 37.7M |  | ABCD | Revenue | [20-F 2020-07-14](https://www.sec.gov/Archives/edgar/data/831609/000106299320003303/) |  |
| CWLXF | Net income | 2019 |  | -32.6M |  | ABCD | NET LOSS | [20-F 2020-07-14](https://www.sec.gov/Archives/edgar/data/831609/000106299320003303/) |  |
| CXAI | Net income | 2021 |  | 9.2M |  | ABCD | Net income (loss) | [10-K 2022-03-30](https://www.sec.gov/Archives/edgar/data/1820875/000155837022004779/) |  |
| CXAI | Net income | 2022 |  | 8.3M |  | ABCD | Net income | [10-K/A 2023-04-21](https://www.sec.gov/Archives/edgar/data/1820875/000141057823000755/) |  |
| CYCU | Net income | 2022 |  | -700,925 |  | ABCD | NET LOSS | [10-K 2023-03-31](https://www.sec.gov/Archives/edgar/data/1868419/000141057823000570/) |  |
| DARE | Net income | 2017 |  | -11.5M |  | ABCD | Net loss | [10-K 2018-03-28](https://www.sec.gov/Archives/edgar/data/1401914/000156459018006989/) |  |
| DBHL | Net income | 2022 |  | -53,329 |  | ABCD | Net loss | [10-K 2023-03-31](https://www.sec.gov/Archives/edgar/data/1918080/000121390023025583/) |  |
| DBHL | Net income | 2023 |  | -41,850 |  | ABCD | Net loss | [10-K 2024-04-01](https://www.sec.gov/Archives/edgar/data/1918080/000121390024028664/) |  |
| DCTH | Net income | 2018 |  | -19.2M |  | ABCD | Net loss | [10-K 2019-06-14](https://www.sec.gov/Archives/edgar/data/872912/000156459019022587/) |  |
| DCTH | Net income | 2019 |  | -8.9M |  | ABCD | Net loss | [10-K 2020-03-25](https://www.sec.gov/Archives/edgar/data/872912/000156459020012846/) |  |
| DCTH | Net income | 2020 |  | -24.2M |  | ABCD | Net loss | [10-K 2021-03-31](https://www.sec.gov/Archives/edgar/data/872912/000156459021016962/) |  |
| DFNS | Net income | 2020 |  | -317,737 |  | ABCD | Net loss | [10-K 2021-10-13](https://www.sec.gov/Archives/edgar/data/1787518/000121390021052513/) |  |
| DFNS | Net income | 2021 |  | -599,127 |  | ABCD | Net loss | [10-K 2022-03-31](https://www.sec.gov/Archives/edgar/data/1787518/000121390022016768/) |  |
| DGXX | Revenue | 2021 |  | 25.0M |  | ABCD | Revenue from digital currency mining (note 5) | [40-F 2022-03-28](https://www.sec.gov/Archives/edgar/data/1854368/000121390022015327/) |  |
| DGXX | Net income | 2021 |  | -3.1M |  | ABCD | Net income (loss) for the year | [20-F/A 2025-03-05](https://www.sec.gov/Archives/edgar/data/1854368/000121390025020774/) |  |
| DGXX | Revenue | 2022 |  | 24.2M |  | ABCD | Revenue from digital currency mining (note 3) | [20-F 2023-07-14](https://www.sec.gov/Archives/edgar/data/1854368/000121390023057157/) |  |
| DGXX | Net income | 2022 |  | 4.3M |  | ABCD | Net income (loss) for the year | [20-F 2023-07-14](https://www.sec.gov/Archives/edgar/data/1854368/000121390023057157/) |  |
| DGXX | Revenue | 2023 |  | 26.1M |  | ABCD | Total revenue | [20-F/A 2025-03-05](https://www.sec.gov/Archives/edgar/data/1854368/000121390025020774/) |  |
| DGXX | Net income | 2023 |  | -21.9M |  | ABCD | Net income (loss) for the year | [20-F/A 2025-03-05](https://www.sec.gov/Archives/edgar/data/1854368/000121390025020774/) |  |
| DJT | Net income | 2021 |  | -1.4M |  | ABCD | Net loss | [10-K 2022-04-13](https://www.sec.gov/Archives/edgar/data/1849635/000119312522103731/) |  |
| DLHC | Revenue | 2016 |  | 85.6M |  | BCD | Revenue | [10-K 2016-12-09](https://www.sec.gov/Archives/edgar/data/785557/000078555716000151/) |  |
| DLHC | Net income | 2016 |  | 3.4M |  | ABCD | Net income | [10-K 2016-12-09](https://www.sec.gov/Archives/edgar/data/785557/000078555716000151/) |  |
| DRMA | Net income | 2021 |  | -7.9M |  | ABCD | Net loss | [10-K 2022-03-28](https://www.sec.gov/Archives/edgar/data/1853816/000165495422003869/) |  |
| EFC | Net income | 2016 |  | -16.0M |  | ABCD | Net Income (Loss) Attributable to Parent | [10-K 2017-03-16](https://www.sec.gov/Archives/edgar/data/1411342/000141134217000019/) |  |
| EFC | Net income | 2017 |  | 34.0M |  | ABCD | Net Income (Loss) Attributable to Parent | [10-K 2018-03-15](https://www.sec.gov/Archives/edgar/data/1411342/000141134218000020/) |  |
| EFC | Net income | 2018 |  | 46.7M |  | ABCD | Net Income (Loss) Attributable to Common Stockholders | [10-K 2021-03-16](https://www.sec.gov/Archives/edgar/data/1411342/000141134221000021/) |  |
| ELAB | Net income | 2024 |  | -6.2M |  | ABCD | Total net loss | [10-K 2025-03-28](https://www.sec.gov/Archives/edgar/data/1840563/000101376225003553/) |  |
| ENSC | Net income | 2018 |  | 2.1M |  | ABCD | Net income (loss) | [10-K/A 2019-03-12](https://www.sec.gov/Archives/edgar/data/1716947/000161577419003970/) |  |
| EONR | Net income | 2021 |  | -13,782 |  | ABCD | Net Loss | [10-K 2022-04-15](https://www.sec.gov/Archives/edgar/data/1842556/000121390022020181/) |  |
| EP | Revenue | 2016 |  | 0 |  | BCD | Petroleum Sales | [10-K 2017-03-31](https://www.sec.gov/Archives/edgar/data/887396/000107261317000226/) |  |
| EP | Net income | 2016 |  | -381,915 |  | ABCD | Net loss | [10-K 2017-03-31](https://www.sec.gov/Archives/edgar/data/887396/000107261317000226/) |  |
| ESOA | Revenue | 2023 |  | 304.1M |  | ABCD | Revenue | [10-K 2024-01-16](https://www.sec.gov/Archives/edgar/data/1357971/000141057824000014/) |  |
| ESOA | Net income | 2023 |  | 7.4M |  | BC | Net income | [10-K 2024-01-16](https://www.sec.gov/Archives/edgar/data/1357971/000141057824000014/) |  |
| ESOA | Revenue | 2024 |  | 351.9M |  | ABCD | Revenue | [10-K 2024-12-19](https://www.sec.gov/Archives/edgar/data/1357971/000141057824002104/) |  |
| ESOA | Net income | 2024 |  | 25.1M |  | BC | Net income | [10-K 2024-12-19](https://www.sec.gov/Archives/edgar/data/1357971/000141057824002104/) |  |
| ESOA | Revenue | 2025 |  | 411.0M |  | ABCD | Revenue | [10-K 2025-12-15](https://www.sec.gov/Archives/edgar/data/1357971/000110465925121185/) |  |
| ESOA | Net income | 2025 |  | 379,708 |  | BC | Net income | [10-K 2025-12-15](https://www.sec.gov/Archives/edgar/data/1357971/000110465925121185/) |  |
| ESYN | Net income | 2022 |  | 113,541 |  | ABCD | Net income (loss) | [10-K 2023-02-24](https://www.sec.gov/Archives/edgar/data/1897245/000149315223006018/) |  |
| EVFM | Net income | 2016 |  | -13.0M |  | ABCD | Net loss | [10-K 2017-03-23](https://www.sec.gov/Archives/edgar/data/1618835/000156459017005093/) |  |
| FABC | Net income | 2025 |  | -21.1M |  | ABCD | Net income (loss) | [10-K 2026-03-30](https://www.sec.gov/Archives/edgar/data/1086745/000149315226013650/) |  |
| FFR | Net income | 2019 |  | -10.1M |  | ABCD | Net loss | [10-K 2020-03-31](https://www.sec.gov/Archives/edgar/data/1460702/000149315220005503/) |  |
| FFR | Net income | 2023 |  | -13.4M |  | ABCD | Net loss attributable to Qualigen Therapeutics, Inc. | [10-K 2024-04-08](https://www.sec.gov/Archives/edgar/data/1460702/000149315224013400/) |  |
| FLD | Net income | 2022 |  | 1.1M |  | ABCD | Net income (loss) | [10-K 2023-03-29](https://www.sec.gov/Archives/edgar/data/1889123/000121390023024158/) |  |
| FLD | Net income | 2023 |  | 4.4M |  | ABCD | Net income | [10-K 2024-03-26](https://www.sec.gov/Archives/edgar/data/1889123/000121390024025648/) |  |
| FLNA | Net income | 2016 |  | -14.9M |  | ABCD | Net loss | [10-K 2017-03-07](https://www.sec.gov/Archives/edgar/data/1069530/000106953017000008/) |  |
| FLUT | Revenue | 2017 |  | 1.3bn |  | ABCD | Revenues | [40-F 2018-03-14](https://www.sec.gov/Archives/edgar/data/1635327/000156459018005535/) |  |
| FLUT | Net income | 2017 |  | 259.2M |  | ABCD | Shareholders of The Stars Group Inc. | [40-F 2018-03-14](https://www.sec.gov/Archives/edgar/data/1635327/000156459018005535/) |  |
| FLUT | Revenue | 2018 |  | 2.0bn |  | ABCD | Revenue | [40-F 2019-03-06](https://www.sec.gov/Archives/edgar/data/1635327/000156459019006408/) |  |
| FLUT | Net income | 2018 |  | -102.5M |  | ABD | Shareholders of The Stars Group Inc. | [40-F 2019-03-06](https://www.sec.gov/Archives/edgar/data/1635327/000156459019006408/) |  |
| FLUT | Revenue | 2019 |  | 2.5bn |  | ABCD | Revenue | [40-F 2020-02-27](https://www.sec.gov/Archives/edgar/data/1635327/000163532720000014/) |  |
| FLUT | Net income | 2019 |  | 62.8M |  | ABD | Shareholders of The Stars Group Inc. | [40-F 2020-02-27](https://www.sec.gov/Archives/edgar/data/1635327/000163532720000014/) |  |
| FLYX | Net income | 2021 |  | 2.1M |  | BD | Net income | [10-K 2022-04-15](https://www.sec.gov/Archives/edgar/data/1843973/000119312522106732/) |  |
| FRMM | Net income | 2017 |  | 123,764 |  | ABCD | Net income (loss) | [10-K 2018-03-29](https://www.sec.gov/Archives/edgar/data/1690080/000121390018003632/) |  |
| FRMM | Net income | 2018 |  | 1.0M |  | ABCD | Net income | [10-K 2019-04-01](https://www.sec.gov/Archives/edgar/data/1690080/000121390019005536/) |  |
| GAME | Revenue | 2021 |  | 37.2M |  | ABCD | Net revenue | [40-F/A 2021-12-23](https://www.sec.gov/Archives/edgar/data/1714562/000149315221032432/) |  |
| GAME | Net income | 2021 |  | -40.7M |  | ABCD | Net loss attributable to owners of the Company | [40-F/A 2021-12-23](https://www.sec.gov/Archives/edgar/data/1714562/000149315221032432/) |  |
| GAU | Net income | 2019 |  | -167.9M |  | ABCD | Common shareholders of the Company | [40-F 2020-03-18](https://www.sec.gov/Archives/edgar/data/1377757/000106299320001385/) |  |
| GAU | Net income | 2020 |  | 57.4M |  | ACD | ifrs-full:ProfitLossAttributableToOwnersOfParent | [40-F 2021-03-26](https://www.sec.gov/Archives/edgar/data/1377757/000106299321003077/) |  |
| GAU | Net income | 2021 |  | -68.9M |  | ACD | ifrs-full:ProfitLossAttributableToOwnersOfParent | [40-F 2022-03-30](https://www.sec.gov/Archives/edgar/data/1377757/000106299322008897/) |  |
| GAU | Net income | 2022 |  | 40.8M |  | ACD | ifrs-full:ProfitLossAttributableToOwnersOfParent | [40-F 2023-03-29](https://www.sec.gov/Archives/edgar/data/1377757/000106299323007899/) |  |
| GCTS | Net income | 2022 |  | 24.3M |  | ABCD | Net Income | [10-K 2023-02-27](https://www.sec.gov/Archives/edgar/data/1851961/000141057823000172/) |  |
| GDC | Net income | 2023 |  | -12.5M |  | ABCD | Net loss attributable to shareholders of common stock | [10-K/A 2024-07-22](https://www.sec.gov/Archives/edgar/data/1641398/000101376224000473/) |  |
| GGROU | Revenue | 2016 |  | 52.1M |  | ABCD | Corn Revenue | [10-K 2017-03-07](https://www.sec.gov/Archives/edgar/data/1489874/000155837017001413/) |  |
| GGROU | Revenue | 2017 |  | 49.9M |  | ABCD | Corn Revenue | [10-K/A 2018-03-13](https://www.sec.gov/Archives/edgar/data/1489874/000155837018001961/) |  |
| GGROU | Revenue | 2018 |  | 50.1M |  | ABCD | Corn Revenue | [10-K 2019-03-08](https://www.sec.gov/Archives/edgar/data/1489874/000155837019001724/) |  |
| GGROU | Revenue | 2024 |  | 62.0M |  | ABCD | Corn Revenue | [10-K/A 2025-09-17](https://www.sec.gov/Archives/edgar/data/1489874/000182646625000092/) |  |
| GGROU | Revenue | 2025 |  | 62.3M |  | ABCD | Corn revenue | [10-K/A 2026-04-01](https://www.sec.gov/Archives/edgar/data/1489874/000182646626000031/) |  |
| GP | Revenue | 2025 |  | 19.8M |  | BCD | Revenue | [20-F 2026-08-18](https://www.sec.gov/Archives/edgar/data/1584547/000106299326004458/) |  |
| GP | Net income | 2025 |  | -18.7M |  | BCD | Loss for the year | [20-F 2026-08-18](https://www.sec.gov/Archives/edgar/data/1584547/000106299326004458/) |  |
| GP | Revenue | 2026 |  | 16.4M |  | BCD | Revenue | [20-F 2026-08-18](https://www.sec.gov/Archives/edgar/data/1584547/000106299326004458/) |  |
| GP | Net income | 2026 |  | -5.5M |  | BCD | Loss for the year | [20-F 2026-08-18](https://www.sec.gov/Archives/edgar/data/1584547/000106299326004458/) |  |
| GRDX | Net income | 2016 |  | -14.6M |  | ABCD | Net loss | [10-K 2017-03-31](https://www.sec.gov/Archives/edgar/data/1604191/000165495417002925/) |  |
| GRDX | Net income | 2017 |  | -11.1M |  | ABCD | Net loss | [10-K 2018-03-16](https://www.sec.gov/Archives/edgar/data/1604191/000165495418002715/) |  |
| GRUSF | Revenue | 2019 |  | 3.9M |  | ABCD | Revenue | [20-F 2022-11-04](https://www.sec.gov/Archives/edgar/data/1463000/000182912622018863/) |  |
| GRUSF | Net income | 2019 |  | -9.5M |  | ABCD | Net Loss | [20-F 2022-11-04](https://www.sec.gov/Archives/edgar/data/1463000/000182912622018863/) |  |
| GRUSF | Revenue | 2020 |  | 4.2M |  | ABCD | Total revenue | [20-F 2022-11-04](https://www.sec.gov/Archives/edgar/data/1463000/000182912622018866/) |  |
| GRUSF | Net income | 2020 |  | -2.4M |  | ABCD | Net loss | [20-F 2022-11-04](https://www.sec.gov/Archives/edgar/data/1463000/000182912622018866/) |  |
| GRUSF | Revenue | 2021 |  | 9.4M |  | ABCD | Total revenue | [20-F 2022-11-04](https://www.sec.gov/Archives/edgar/data/1463000/000182912622018870/) |  |
| GRUSF | Net income | 2021 |  | -1.0M |  | ABCD | Net loss | [20-F 2022-11-04](https://www.sec.gov/Archives/edgar/data/1463000/000182912622018870/) |  |
| GRUSF | Revenue | 2022 |  | 17.8M |  | ABCD | Total revenue | [20-F 2023-03-16](https://www.sec.gov/Archives/edgar/data/1463000/000182912623002072/) |  |
| GRUSF | Net income | 2022 |  | 419,951 |  | ABCD | Net income (loss) | [20-F 2023-03-16](https://www.sec.gov/Archives/edgar/data/1463000/000182912623002072/) |  |
| GRUSF | Revenue | 2023 |  | 23.4M |  | ABCD | Total revenue | [20-F 2024-04-30](https://www.sec.gov/Archives/edgar/data/1463000/000182912624002918/) |  |
| GRUSF | Net income | 2023 |  | -662,320 |  | ABCD | Net income (loss) | [20-F 2024-04-30](https://www.sec.gov/Archives/edgar/data/1463000/000182912624002918/) |  |
| GTE | Revenue | 2016 |  | 289.3M |  | BCD | OIL AND NATURAL GAS SALES (NOTE 5) | [10-K 2017-03-01](https://www.sec.gov/Archives/edgar/data/1273441/000127344117000011/) |  |
| GTE | Net income | 2016 |  | -465.6M |  | ACD | us-gaap:NetIncomeLoss | [10-K 2017-03-01](https://www.sec.gov/Archives/edgar/data/1273441/000127344117000011/) |  |
| GWAV | Revenue | 2016 |  | 701,581 |  | BCD | REVENUES | [10-K 2017-03-31](https://www.sec.gov/Archives/edgar/data/1589149/000072174817000211/) |  |
| GWAV | Net income | 2016 |  | -18.0M |  | ABCD | NET LOSS | [10-K 2017-03-31](https://www.sec.gov/Archives/edgar/data/1589149/000072174817000211/) |  |
| GYRE | Revenue | 2016 |  | 399,000 |  | BCD | Contract revenue | [10-K 2017-03-08](https://www.sec.gov/Archives/edgar/data/1124105/000156459017003722/) |  |
| GYRE | Net income | 2016 |  | -16.9M |  | ABCD | Net loss | [10-K 2017-03-08](https://www.sec.gov/Archives/edgar/data/1124105/000156459017003722/) |  |
| HIVE | Revenue | 2021 |  | 66.7M |  | ABCD | Income from digital currency mining | [40-F/A 2021-10-22](https://www.sec.gov/Archives/edgar/data/1720424/000106299321009809/) |  |
| HIVE | Net income | 2021 |  | 42.5M |  | ABCD | Net income (loss) for the year | [40-F/A 2021-10-22](https://www.sec.gov/Archives/edgar/data/1720424/000106299321009809/) |  |
| HIVE | Revenue | 2022 |  | 211.2M |  | ABCD | Total revenue | [40-F 2022-07-22](https://www.sec.gov/Archives/edgar/data/1720424/000106299322016645/) |  |
| HIVE | Net income | 2022 |  | 79.6M |  | ABCD | Net income for the year | [40-F 2022-07-22](https://www.sec.gov/Archives/edgar/data/1720424/000106299322016645/) |  |
| HIVE | Revenue | 2023 |  | 106.3M |  | ABCD | Total revenue | [40-F 2023-06-30](https://www.sec.gov/Archives/edgar/data/1720424/000106299323014191/) |  |
| HIVE | Net income | 2023 |  | -236.4M |  | ABCD | Net (loss) income for the year | [40-F 2023-06-30](https://www.sec.gov/Archives/edgar/data/1720424/000106299323014191/) |  |
| HUMA | Revenue | 2021 |  | 1.3M |  | BCD | Grant Revenue | [10-K 2022-03-29](https://www.sec.gov/Archives/edgar/data/1818382/000181838222000011/) |  |
| HUMA | Net income | 2021 |  | -26.5M |  | ABCD | Net loss | [10-K 2022-03-29](https://www.sec.gov/Archives/edgar/data/1818382/000181838222000011/) |  |
| HUMA | Revenue | 2022 |  | 1.6M |  | BCD | Grant revenue | [10-K 2023-03-24](https://www.sec.gov/Archives/edgar/data/1818382/000181838223000016/) |  |
| HUMA | Net income | 2022 |  | -12.0M |  | ABCD | Net loss | [10-K 2023-03-24](https://www.sec.gov/Archives/edgar/data/1818382/000181838223000016/) |  |
| HURA | Net income | 2018 |  | 11.1M |  | ACD | us-gaap:NetIncomeLoss | [10-K 2018-09-24](https://www.sec.gov/Archives/edgar/data/1498382/000121390018012876/) |  |
| HURA | Net income | 2020 |  | -9.1M |  | ABCD | us-gaap:NetIncomeLoss | [10-K 2020-09-18](https://www.sec.gov/Archives/edgar/data/1498382/000156459020044019/) |  |
| IAUX | Revenue | 2022 |  | 37.0M |  | ABCD | Revenue | [40-F 2023-03-31](https://www.sec.gov/Archives/edgar/data/1853962/000162828023010095/) |  |
| IAUX | Net income | 2022 |  | -79.2M |  | ABCD | Income / (loss) for the year | [40-F 2023-03-31](https://www.sec.gov/Archives/edgar/data/1853962/000162828023010095/) |  |
| IBEX | Revenue | 2020 |  | 405.1M |  | ABCD | Revenue | [20-F 2020-10-23](https://www.sec.gov/Archives/edgar/data/1720420/000114036120023623/) |  |
| IBEX | Net income | 2020 |  | 7.8M |  | ABCD | Net income / (loss) for the year | [20-F 2020-10-23](https://www.sec.gov/Archives/edgar/data/1720420/000114036120023623/) |  |
| ICR-PA | Net income | 2017 |  | 80,673 |  | ABCD | Net Income (loss) | [10-K 2018-03-14](https://www.sec.gov/Archives/edgar/data/1690012/000156459018005663/) |  |
| ILLR | Net income | 2019 |  | 167,472 |  | ABCD | NET INCOME (LOSS) | [10-K 2020-03-31](https://www.sec.gov/Archives/edgar/data/1769624/000121390020008207/) |  |
| ILLR | Net income | 2020 |  | -37,426 |  | ABCD | NET (LOSS) INCOME | [10-K/A 2021-12-13](https://www.sec.gov/Archives/edgar/data/1769624/000121390021064769/) |  |
| IMMP | Revenue | 2026 |  | 24.2M |  | BC | Total revenue and other income | [20-F 2026-10-23](https://www.sec.gov/Archives/edgar/data/1506184/000119312526429413/) |  |
| IMMP | Net income | 2026 |  | -79.3M |  | BC | Owners of Immutep Limited | [20-F 2026-10-23](https://www.sec.gov/Archives/edgar/data/1506184/000119312526429413/) |  |
| IMNN | Revenue | 2016 |  | 500,000 |  | BCD | Licensing revenue | [10-K 2017-03-24](https://www.sec.gov/Archives/edgar/data/749647/000143774917005235/) |  |
| IMNN | Net income | 2016 |  | -22.1M |  | ABCD | Net loss | [10-K 2017-03-24](https://www.sec.gov/Archives/edgar/data/749647/000143774917005235/) |  |
| IMO | Revenue | 2016 |  | 27.4bn |  | BCD | Total revenues and other income | [10-K 2017-02-23](https://www.sec.gov/Archives/edgar/data/49938/000119312517052422/) |  |
| IMO | Net income | 2016 |  | 2.2bn |  | ABCD | us-gaap:NetIncomeLoss | [10-K 2017-02-23](https://www.sec.gov/Archives/edgar/data/49938/000119312517052422/) |  |
| IMO | Revenue | 2017 |  | 29.4bn |  | BCD | Total revenues and other income | [10-K 2018-03-01](https://www.sec.gov/Archives/edgar/data/49938/000119312518064765/) |  |
| IMO | Net income | 2017 |  | 490.0M |  | ABCD | us-gaap:NetIncomeLoss | [10-K 2018-03-01](https://www.sec.gov/Archives/edgar/data/49938/000119312518064765/) |  |
| IMO | Revenue | 2018 |  | 35.1bn |  | BCD | Total revenues and other income | [10-K 2019-02-27](https://www.sec.gov/Archives/edgar/data/49938/000119312519054202/) |  |
| IMO | Net income | 2018 |  | 2.3bn |  | ABCD | Net income (loss) | [10-K 2019-02-27](https://www.sec.gov/Archives/edgar/data/49938/000119312519054202/) |  |
| IMO | Revenue | 2019 |  | 34.1bn |  | BCD | Total revenues and other income | [10-K 2020-02-26](https://www.sec.gov/Archives/edgar/data/49938/000119312520050268/) |  |
| IMO | Net income | 2019 |  | 2.2bn |  | ABCD | Net income (loss) | [10-K 2020-02-26](https://www.sec.gov/Archives/edgar/data/49938/000119312520050268/) |  |
| IMRN | Revenue | 2026 |  | 7.7M |  | BCD | Revenue from contracts with customers | [20-F 2026-09-24](https://www.sec.gov/Archives/edgar/data/1660046/000121390026102838/) |  |
| IMRN | Net income | 2026 |  | -3.7M |  | BCD | Loss for the Period | [20-F 2026-09-24](https://www.sec.gov/Archives/edgar/data/1660046/000121390026102838/) |  |
| IMXI | Net income | 2016 |  | -1,621 |  | ABCD | Net loss | [10-K 2017-04-19](https://www.sec.gov/Archives/edgar/data/1683695/000121390017003999/) |  |
| IPI | Net income | 2018 |  | 11.8M |  | ABCD | Net Income (Loss) | [10-K 2019-03-12](https://www.sec.gov/Archives/edgar/data/1421461/000142146119000006/) |  |
| IPI | Net income | 2019 |  | 13.6M |  | ABCD | Net Income (Loss) | [10-K 2020-03-03](https://www.sec.gov/Archives/edgar/data/1421461/000142146120000007/) |  |
| IPI | Net income | 2020 |  | -27.2M |  | ABCD | Net (Loss) Income | [10-K 2021-03-02](https://www.sec.gov/Archives/edgar/data/1421461/000142146121000011/) |  |
| IPI | Net income | 2021 |  | 249.8M |  | ABCD | Net Income (Loss) | [10-K 2022-03-08](https://www.sec.gov/Archives/edgar/data/1421461/000142146122000007/) |  |
| IPI | Net income | 2022 |  | 72.2M |  | ABCD | Net Income (Loss) | [10-K 2023-03-07](https://www.sec.gov/Archives/edgar/data/1421461/000142146123000010/) |  |
| IREN | Revenue | 2022 |  | 59.0M |  | ABCD | Bitcoin mining revenue | [20-F 2022-09-13](https://www.sec.gov/Archives/edgar/data/1878848/000114036122033208/) |  |
| IREN | Net income | 2022 |  | -419.8M |  | ABCD | Loss after income tax expense for the year | [20-F 2022-09-13](https://www.sec.gov/Archives/edgar/data/1878848/000114036122033208/) |  |
| ITRG | Net income | 2020 |  | -20.2M |  | ABCD | Net Loss | [40-F 2022-03-30](https://www.sec.gov/Archives/edgar/data/1722387/000106299322008982/) |  |
| ITRG | Net income | 2021 |  | -32.9M |  | ABCD | Net Loss | [40-F 2022-03-30](https://www.sec.gov/Archives/edgar/data/1722387/000106299322008982/) |  |
| ITRG | Net income | 2022 |  | -19.8M |  | ABCD | Net Loss | [20-F 2023-03-17](https://www.sec.gov/Archives/edgar/data/1722387/000106299323007163/) |  |
| JSPR | Net income | 2021 |  | -30.6M |  | ACD | us-gaap:NetIncomeLoss | [10-K 2022-03-18](https://www.sec.gov/Archives/edgar/data/1788028/000121390022013592/) |  |
| JSPR | Net income | 2022 |  | -37.7M |  | ACD | us-gaap:NetIncomeLoss | [10-K 2023-03-08](https://www.sec.gov/Archives/edgar/data/1788028/000121390023018542/) |  |
| JSPR | Net income | 2023 |  | -64.5M |  | ACD | us-gaap:NetIncomeLoss | [10-K 2024-03-05](https://www.sec.gov/Archives/edgar/data/1788028/000121390024020114/) |  |
| JSPR | Net income | 2024 |  | -71.3M |  | ACD | us-gaap:NetIncomeLoss | [10-K 2025-02-28](https://www.sec.gov/Archives/edgar/data/1788028/000121390025018384/) |  |
| KALA | Net income | 2018 |  | -66.7M |  | ABCD | Net loss | [10-K 2019-03-12](https://www.sec.gov/Archives/edgar/data/1479419/000155837019001825/) |  |
| KEEL | Revenue | 2021 |  | 169.5M |  | ABCD | Revenues | [40-F 2022-03-28](https://www.sec.gov/Archives/edgar/data/1812477/000121390022015279/) |  |
| KEEL | Revenue | 2022 |  | 142.4M |  | ABCD | Revenues | [40-F 2023-03-21](https://www.sec.gov/Archives/edgar/data/1812477/000121390023021559/) |  |
| KEEL | Net income | 2022 |  | -175.6M |  | ABCD | Net loss | [40-F/A 2024-12-10](https://www.sec.gov/Archives/edgar/data/1812477/000121390024107072/) |  |
| KFFB | Net income | 2026 |  | 1.9M |  | BCD | NET INCOME | [10-K 2026-09-28](https://www.sec.gov/Archives/edgar/data/1297341/000121390026103633/) |  |
| KZIA | Net income | 2019 |  | -10.3M |  | ABCD | Owners of Kazia Therapeutics Limited | [20-F 2019-10-21](https://www.sec.gov/Archives/edgar/data/1075880/000119312519270437/) |  |
| KZIA | Net income | 2020 |  | -12.5M |  | ABCD | Owners of Kazia Therapeutics Limited | [20-F 2020-10-22](https://www.sec.gov/Archives/edgar/data/1075880/000119312520274018/) |  |
| LIFD | Net income | 2016 |  | -181,727 |  | ABCD | Net Loss | [10-K 2018-09-06](https://www.sec.gov/Archives/edgar/data/1391135/000144586618000905/) |  |
| LIFD | Net income | 2017 |  | -80,033 |  | ABCD | Net Loss | [10-K 2018-09-26](https://www.sec.gov/Archives/edgar/data/1391135/000144586618000980/) |  |
| LIFD | Net income | 2018 |  | -220,621 |  | ABCD | Net Loss | [10-K 2019-03-13](https://www.sec.gov/Archives/edgar/data/1391135/000144586619000245/) |  |
| LNZA | Net income | 2021 |  | 46,738 |  | BD | Net income | [10-K 2022-03-25](https://www.sec.gov/Archives/edgar/data/1843724/000141057822000520/) |  |
| LSPD | Revenue | 2026 |  | 1.2bn |  | BD | Revenues | [40-F 2026-05-21](https://www.sec.gov/Archives/edgar/data/1823306/000182330626000025/) |  |
| LSPD | Net income | 2026 |  | -144.4M |  | BCD | Net loss | [40-F 2026-05-21](https://www.sec.gov/Archives/edgar/data/1823306/000182330626000025/) |  |
| LSTA | Net income | 2017 |  | 23.0M |  | ABCD | Net income (loss) attributable to Caladrius Biosciences, Inc. common shareholders | [10-K 2018-03-22](https://www.sec.gov/Archives/edgar/data/320017/000032001718000021/) |  |
| LSTA | Net income | 2018 |  | -16.2M |  | ABCD | Net income (loss) attributable to Caladrius Biosciences, Inc. common shareholders | [10-K 2019-03-14](https://www.sec.gov/Archives/edgar/data/320017/000032001719000024/) |  |
| LTBR | Net income | 2018 |  | -15.7M |  | ABCD | Net loss | [10-K 2019-03-29](https://www.sec.gov/Archives/edgar/data/1084554/000147793219001284/) |  |
| LTSV | Net income | 2016 |  | 1.5M |  | ABCD | Net income/(loss) | [10-K 2017-03-28](https://www.sec.gov/Archives/edgar/data/1619312/000114420417016909/) |  |
| LTSV | Net income | 2018 |  | -187,781 |  | ABCD | Net (loss)/income | [10-K 2019-03-25](https://www.sec.gov/Archives/edgar/data/1619312/000114420419015817/) |  |
| LTSV | Net income | 2019 |  | -3.5M |  | ABCD | Net loss | [10-K 2020-03-26](https://www.sec.gov/Archives/edgar/data/1619312/000110465920038650/) |  |
| LTSV | Net income | 2020 |  | 4.8M |  | ABCD | Net income/(loss) | [10-K 2021-03-19](https://www.sec.gov/Archives/edgar/data/1619312/000182912621001648/) |  |
| LTSV | Net income | 2021 |  | -1.3M |  | ABCD | Net (loss)/income | [10-K 2022-03-23](https://www.sec.gov/Archives/edgar/data/1619312/000182912622006634/) |  |
| LTSV | Net income | 2022 |  | -2.2M |  | ABCD | Net loss attributable to Company’s common shares | [10-K 2023-03-30](https://www.sec.gov/Archives/edgar/data/1619312/000182912623002389/) |  |
| LUNR | Net income | 2021 |  | -315,511 |  | BD | Net loss | [10-K 2022-04-14](https://www.sec.gov/Archives/edgar/data/1844452/000121390022019878/) |  |
| MAYS | Revenue | 2026 |  | 21.1M |  | BC | Total revenues | [10-K 2026-10-22](https://www.sec.gov/Archives/edgar/data/54187/000120677426000572/) |  |
| MAYS | Net income | 2026 |  | -1.4M |  | BC | Net loss | [10-K 2026-10-22](https://www.sec.gov/Archives/edgar/data/54187/000120677426000572/) |  |
| MBIO | Net income | 2018 |  | -30.7M |  | ABCD | Net Loss | [10-K 2019-03-18](https://www.sec.gov/Archives/edgar/data/1680048/000114420419014624/) |  |
| MBOT | Net income | 2016 |  | -9.7M |  | ABCD | Net loss | [10-K 2017-03-21](https://www.sec.gov/Archives/edgar/data/883975/000149315217002678/) |  |
| MBOT | Net income | 2017 |  | -7.6M |  | ABCD | Net loss | [10-K 2018-04-02](https://www.sec.gov/Archives/edgar/data/883975/000149315218004562/) |  |
| MBOT | Net income | 2018 |  | -7.2M |  | ABCD | us-gaap:NetIncomeLoss | [10-K 2019-04-01](https://www.sec.gov/Archives/edgar/data/883975/000149315219004545/) |  |
| MBOT | Net income | 2019 |  | -7.2M |  | ABCD | Net loss | [10-K 2020-04-14](https://www.sec.gov/Archives/edgar/data/883975/000149315220006338/) |  |
| MBOT | Net income | 2020 |  | -9.2M |  | ABCD | Net loss | [10-K 2021-03-31](https://www.sec.gov/Archives/edgar/data/883975/000149315221007453/) |  |
| MBOT | Net income | 2021 |  | -11.3M |  | ABCD | Net loss | [10-K 2022-03-31](https://www.sec.gov/Archives/edgar/data/883975/000149315222008344/) |  |
| MBOT | Net income | 2022 |  | -13.2M |  | ABCD | Net loss | [10-K 2023-03-31](https://www.sec.gov/Archives/edgar/data/883975/000149315223010223/) |  |
| MBOT | Net income | 2023 |  | -10.7M |  | ABCD | Net loss | [10-K 2024-03-27](https://www.sec.gov/Archives/edgar/data/883975/000149315224011521/) |  |
| MBOT | Net income | 2024 |  | -11.4M |  | ABCD | Net loss | [10-K 2025-03-25](https://www.sec.gov/Archives/edgar/data/883975/000164117225000614/) |  |
| MBOT | Net income | 2025 |  | -13.1M |  | ABCD | Net loss | [10-K 2026-03-26](https://www.sec.gov/Archives/edgar/data/883975/000149315226012935/) |  |
| MDAI | Net income | 2021 |  | -2.1M |  | ABCD | Net loss | [10-K 2022-03-31](https://www.sec.gov/Archives/edgar/data/1833498/000121390022016396/) |  |
| MGTX | Net income | 2018 |  | -82.9M |  | ABCD | Net loss | [10-K 2019-03-26](https://www.sec.gov/Archives/edgar/data/1735438/000119312519086735/) |  |
| MGYR | Revenue | 2024 |  | 48.6M |  | ABD | Total interest and dividend income | [10-K 2024-12-19](https://www.sec.gov/Archives/edgar/data/1337068/000117494724001365/) |  |
| MGYR | Net income | 2024 |  | 7.8M |  | ABCD | Net income | [10-K 2024-12-19](https://www.sec.gov/Archives/edgar/data/1337068/000117494724001365/) |  |
| MGYR | Revenue | 2025 |  | 54.7M |  | ABD | Total interest and dividend income | [10-K 2025-12-19](https://www.sec.gov/Archives/edgar/data/1337068/000207709625000193/) |  |
| MGYR | Net income | 2025 |  | 9.8M |  | ABCD | Net income | [10-K 2025-12-19](https://www.sec.gov/Archives/edgar/data/1337068/000207709625000193/) |  |
| MIST | Net income | 2019 |  | -55.2M |  | ACD | us-gaap:NetIncomeLoss | [10-K/A 2020-10-23](https://www.sec.gov/Archives/edgar/data/1408443/000110465920117701/) |  |
| MIST | Net income | 2020 |  | -50.0M |  | ABCD | us-gaap:NetIncomeLoss | [10-K 2021-03-29](https://www.sec.gov/Archives/edgar/data/1408443/000155837021003631/) |  |
| MIST | Revenue | 2021 |  | 15.0M |  | BCD | Revenue | [10-K 2022-03-24](https://www.sec.gov/Archives/edgar/data/1408443/000155837022004205/) |  |
| MIST | Net income | 2021 |  | -42.9M |  | ABCD | Net loss | [10-K 2022-03-24](https://www.sec.gov/Archives/edgar/data/1408443/000155837022004205/) |  |
| MIST | Revenue | 2022 |  | 5.0M |  | BCD | Revenue | [10-K 2023-03-29](https://www.sec.gov/Archives/edgar/data/1408443/000155837023004871/) |  |
| MIST | Net income | 2022 |  | -58.4M |  | ACD | us-gaap:NetIncomeLoss | [10-K 2023-03-29](https://www.sec.gov/Archives/edgar/data/1408443/000155837023004871/) |  |
| MIST | Revenue | 2023 |  | 1.0M |  | BCD | Revenue | [10-K 2024-03-21](https://www.sec.gov/Archives/edgar/data/1408443/000155837024003666/) |  |
| MIST | Net income | 2023 |  | -59.7M |  | ACD | us-gaap:NetIncomeLoss | [10-K 2024-03-21](https://www.sec.gov/Archives/edgar/data/1408443/000155837024003666/) |  |
| MIST | Revenue | 2024 |  | 0 |  | BCD | Revenue | [10-K 2025-03-13](https://www.sec.gov/Archives/edgar/data/1408443/000155837025002849/) |  |
| MIST | Net income | 2024 |  | -41.5M |  | ACD | us-gaap:NetIncomeLoss | [10-K 2025-03-13](https://www.sec.gov/Archives/edgar/data/1408443/000155837025002849/) |  |
| MKZR | Net income | 2020 |  | -11.7M |  | ACD | us-gaap:ProfitLoss | [10-K/A 2021-11-23](https://www.sec.gov/Archives/edgar/data/1550913/000114036121038993/) |  |
| MOBX | Net income | 2022 |  | -776,129 |  | ABCD | Net (Loss) Income | [10-K 2023-03-31](https://www.sec.gov/Archives/edgar/data/1855467/000141057823000584/) |  |
| MRDN | Revenue | 2021 |  | 11.3M |  | ACD | us-gaap:Revenues | [10-K 2023-01-30](https://www.sec.gov/Archives/edgar/data/1437925/000147793223000591/) |  |
| MRKR | Net income | 2016 |  | -2.5M |  | ABCD | Net Loss | [10-K 2017-03-14](https://www.sec.gov/Archives/edgar/data/1094038/000114420417014490/) |  |
| MTRI | Net income | 2026 |  | -12.6M |  | ABCD | Net Loss | [10-K 2026-09-09](https://www.sec.gov/Archives/edgar/data/1728328/000121390026098419/) |  |
| NESR | Net income | 2017 |  | 28.4M |  | ABCD | Net income | [20-F 2019-03-12](https://www.sec.gov/Archives/edgar/data/1698514/000149315219003164/) |  |
| NESR | Net income | 2019 |  | 39.4M |  | ABCD | Net income / (loss) | [20-F 2020-03-18](https://www.sec.gov/Archives/edgar/data/1698514/000149315220004179/) |  |
| NFGC | Net income | 2021 |  | -50.6M |  | CD | Loss and comprehensive loss for the year | [40-F 2022-05-19](https://www.sec.gov/Archives/edgar/data/1840616/000110465922062927/) |  |
| NFGC | Net income | 2022 |  | -90.0M |  | CD | Loss and comprehensive loss for the year | [40-F 2023-03-30](https://www.sec.gov/Archives/edgar/data/1840616/000110465923039232/) |  |
| NFGC | Net income | 2023 |  | -79.9M |  | ACD | Loss and comprehensive loss for the year | [40-F 2024-03-21](https://www.sec.gov/Archives/edgar/data/1840616/000110465924037200/) |  |
| NFGC | Net income | 2024 |  | -50.3M |  | ACD | ifrs-full:ProfitLoss | [40-F 2025-03-21](https://www.sec.gov/Archives/edgar/data/1840616/000141057825000406/) |  |
| NGNE | Net income | 2020 |  | -33.3M |  | ABCD | Net loss | [10-K 2021-03-25](https://www.sec.gov/Archives/edgar/data/1404644/000162828021005630/) |  |
| NIKI | Net income | 2020 |  | 6.3M |  | ABCD | Net income (loss) attributable to Aptorum Group Limited | [20-F 2021-04-19](https://www.sec.gov/Archives/edgar/data/1734005/000121390021021984/) |  |
| NIKI | Net income | 2025 |  | -1.4M |  | ABCD | Net loss attributable to Aptorum Group Limited | [20-F 2026-03-27](https://www.sec.gov/Archives/edgar/data/1734005/000121390026035484/) |  |
| NMAD | Net income | 2025 |  | -6.1M |  | ABCD | Net loss attributable to common stockholders | [10-K 2026-03-31](https://www.sec.gov/Archives/edgar/data/1335105/000149315226014052/) |  |
| NMTC | Revenue | 2020 |  | 1.9M |  | BCD | Revenue from collaboration | [10-K 2020-12-09](https://www.sec.gov/Archives/edgar/data/1500198/000121390020041661/) |  |
| NMTC | Net income | 2020 |  | -13.6M |  | ABCD | Net loss | [10-K 2020-12-09](https://www.sec.gov/Archives/edgar/data/1500198/000121390020041661/) |  |
| NNDM | Revenue | 2017 |  | 861,000 |  | ABCD | Revenues | [20-F 2018-03-15](https://www.sec.gov/Archives/edgar/data/1643303/000121390018002983/) |  |
| NNDM | Revenue | 2018 |  | 5.1M |  | ABCD | Revenues | [20-F 2019-03-14](https://www.sec.gov/Archives/edgar/data/1643303/000121390019004074/) |  |
| NNDM | Revenue | 2019 |  | 7.1M |  | ABCD | Revenues | [20-F 2020-03-10](https://www.sec.gov/Archives/edgar/data/1643303/000121390020005813/) |  |
| NNDM | Net income | 2019 |  | -8.4M |  | ABCD | us-gaap:ProfitLoss | [20-F 2020-03-10](https://www.sec.gov/Archives/edgar/data/1643303/000121390020005813/) |  |
| NNDM | Revenue | 2020 |  | 3.4M |  | ABCD | Revenues | [20-F 2021-03-11](https://www.sec.gov/Archives/edgar/data/1643303/000121390021014712/) |  |
| NNDM | Net income | 2020 |  | -48.5M |  | ABCD | us-gaap:ProfitLoss | [20-F 2021-03-11](https://www.sec.gov/Archives/edgar/data/1643303/000121390021014712/) |  |
| NNDM | Revenue | 2021 |  | 10.5M |  | ABCD | Revenues | [20-F 2022-03-31](https://www.sec.gov/Archives/edgar/data/1643303/000121390022016405/) |  |
| NNDM | Net income | 2021 |  | -200.8M |  | BC | Loss for the year | [20-F 2022-03-31](https://www.sec.gov/Archives/edgar/data/1643303/000121390022016405/) |  |
| NORD | Net income | 2020 |  | 5.5M |  | ABCD | Net income | [10-K 2021-07-16](https://www.sec.gov/Archives/edgar/data/1011060/000149315221017036/) |  |
| NPWR | Net income | 2021 |  | -10.2M |  | BD | Net loss | [10-K 2022-03-30](https://www.sec.gov/Archives/edgar/data/1845437/000121390022016130/) |  |
| NRP | Net income | 2025 |  | 136.4M |  | ABCD | Net income attributable to common unitholders and the general partner | [10-K 2026-02-27](https://www.sec.gov/Archives/edgar/data/1171486/000143774926006147/) |  |
| NSARO | Revenue | 2016 |  | 7.6bn |  | BC | Operating Revenues | [10-K 2017-02-23](https://www.sec.gov/Archives/edgar/data/13372/000007274117000007/) |  |
| NSARO | Net income | 2016 |  | 949.8M |  | BC | Net Income | [10-K 2017-02-23](https://www.sec.gov/Archives/edgar/data/13372/000007274117000007/) |  |
| NSARO | Revenue | 2017 |  | 7.8bn |  | BC | Operating Revenues | [10-K 2018-02-26](https://www.sec.gov/Archives/edgar/data/13372/000007274118000028/) |  |
| NSARO | Net income | 2017 |  | 995.5M |  | BC | Net Income | [10-K 2018-02-26](https://www.sec.gov/Archives/edgar/data/13372/000007274118000028/) |  |
| NSARO | Revenue | 2018 |  | 8.4bn |  | BC | Operating Revenues | [10-K 2019-02-26](https://www.sec.gov/Archives/edgar/data/13372/000007274119000017/) |  |
| NSARO | Net income | 2018 |  | 1.0bn |  | BC | Net Income | [10-K 2019-02-26](https://www.sec.gov/Archives/edgar/data/13372/000007274119000017/) |  |
| NSARO | Revenue | 2019 |  | 8.5bn |  | BC | Operating Revenues | [10-K 2020-02-27](https://www.sec.gov/Archives/edgar/data/13372/000007274120000008/) |  |
| NSARO | Net income | 2019 |  | 916.6M |  | BC | Net Income | [10-K 2020-02-27](https://www.sec.gov/Archives/edgar/data/13372/000007274120000008/) |  |
| NSARO | Revenue | 2020 |  | 8.9bn |  | BC | Operating Revenues | [10-K 2021-02-17](https://www.sec.gov/Archives/edgar/data/13372/000007274121000005/) |  |
| NSARO | Net income | 2020 |  | 1.2bn |  | BC | Net Income | [10-K 2021-02-17](https://www.sec.gov/Archives/edgar/data/13372/000007274121000005/) |  |
| NSARO | Revenue | 2021 |  | 9.9bn |  | BC | Operating Revenues | [10-K 2022-02-17](https://www.sec.gov/Archives/edgar/data/13372/000007274122000015/) |  |
| NSARO | Net income | 2021 |  | 1.2bn |  | BC | Net Income | [10-K 2022-02-17](https://www.sec.gov/Archives/edgar/data/13372/000007274122000015/) |  |
| NSARO | Revenue | 2022 |  | 12.3bn |  | BC | Operating Revenues | [10-K 2023-02-15](https://www.sec.gov/Archives/edgar/data/13372/000007274123000004/) |  |
| NSARO | Revenue | 2023 |  | 11.9bn |  | BC | Operating Revenues | [10-K 2024-02-14](https://www.sec.gov/Archives/edgar/data/13372/000007274124000005/) |  |
| NSARO | Revenue | 2024 |  | 11.9bn |  | BC | Operating Revenues | [10-K 2025-02-14](https://www.sec.gov/Archives/edgar/data/13372/000007274125000007/) |  |
| NSARO | Revenue | 2025 |  | 13.5bn |  | BC | Operating Revenues | [10-K 2026-02-17](https://www.sec.gov/Archives/edgar/data/13372/000162828026008461/) |  |
| NSARO | Net income | 2025 |  | 1.7bn |  | BC | Net Income/(Loss) Attributable to Common Shareholders | [10-K 2026-02-17](https://www.sec.gov/Archives/edgar/data/13372/000162828026008461/) |  |
| NTIP | Revenue | 2016 |  | 65.1M |  | BCD | REVENUE | [10-K 2017-03-20](https://www.sec.gov/Archives/edgar/data/1065078/000107261317000192/) |  |
| NTIP | Net income | 2016 |  | 23.2M |  | ABCD | NET INCOME | [10-K 2017-03-20](https://www.sec.gov/Archives/edgar/data/1065078/000107261317000192/) |  |
| NWGL | Revenue | 2025 |  | 14.6M |  | BCD | Revenue | [20-F 2026-04-27](https://www.sec.gov/Archives/edgar/data/1948294/000149315226019023/) |  |
| NWGL | Net income | 2025 |  | -5.9M |  | BCD | Net loss for the year | [20-F 2026-04-27](https://www.sec.gov/Archives/edgar/data/1948294/000149315226019023/) |  |
| NXDT | Revenue | 2021 |  | 95.1M |  | ABD | Total income | [10-K 2024-03-14](https://www.sec.gov/Archives/edgar/data/1356115/000135611524000007/) |  |
| NXDT | Net income | 2021 |  | 245.5M |  | AC | us-gaap:NetIncomeLoss | [10-K 2023-03-31](https://www.sec.gov/Archives/edgar/data/1356115/000135611523000004/) |  |
| NXTS | Net income | 2025 |  | -4.0M |  | ABCD | Net loss attributable to the Company’s stockholders’ equity | [10-K 2026-03-31](https://www.sec.gov/Archives/edgar/data/1789192/000149315226014183/) |  |
| NYC | Revenue | 2019 |  | 70.5M |  | ABCD | Revenue from tenants | [10-K 2020-03-19](https://www.sec.gov/Archives/edgar/data/1595527/000159552720000004/) |  |
| NYC | Net income | 2019 |  | -21.9M |  | ABCD | Net loss | [10-K 2020-03-19](https://www.sec.gov/Archives/edgar/data/1595527/000159552720000004/) |  |
| NYC | Revenue | 2020 |  | 62.9M |  | ABCD | Revenue from tenants | [10-K 2021-03-29](https://www.sec.gov/Archives/edgar/data/1595527/000159552721000007/) |  |
| NYC | Net income | 2020 |  | -41.0M |  | ABCD | Net loss attributable to common stockholders | [10-K 2021-03-29](https://www.sec.gov/Archives/edgar/data/1595527/000159552721000007/) |  |
| NYC | Revenue | 2021 |  | 70.2M |  | ABCD | Revenue from tenants | [10-K 2022-03-18](https://www.sec.gov/Archives/edgar/data/1595527/000159552722000007/) |  |
| NYC | Net income | 2021 |  | -39.5M |  | ABCD | Net loss and Net loss attributable to common shareholders | [10-K 2022-03-18](https://www.sec.gov/Archives/edgar/data/1595527/000159552722000007/) |  |
| OBIO | Net income | 2021 |  | -378,753 |  | ABCD | Net loss | [10-K 2022-03-31](https://www.sec.gov/Archives/edgar/data/1814114/000121390022016849/) |  |
| ODYS | Net income | 2017 |  | 13,818 |  | ABCD | NET INCOME (LOSS) | [10-K 2017-06-29](https://www.sec.gov/Archives/edgar/data/1577445/000147793217003077/) |  |
| OKLO | Net income | 2021 |  | -1.1M |  | BD | Net loss | [10-K 2022-03-31](https://www.sec.gov/Archives/edgar/data/1849056/000141057822000756/) |  |
| OKLO | Net income | 2022 |  | 3.9M |  | ABCD | Net income (loss) | [10-K 2023-03-31](https://www.sec.gov/Archives/edgar/data/1849056/000141057823000545/) |  |
| OKLO | Net income | 2024 |  | -73.6M |  | ABCD | Net loss | [10-K 2025-03-24](https://www.sec.gov/Archives/edgar/data/1849056/000162828025014490/) |  |
| OMCC | Net income | 2017 |  | 5.4M |  | ABD | Net income | [10-K 2017-06-14](https://www.sec.gov/Archives/edgar/data/1000045/000119312517203193/) |  |
| OMCC | Net income | 2018 |  | -1.1M |  | ABCD | Net income (loss) | [10-K 2018-06-27](https://www.sec.gov/Archives/edgar/data/1000045/000119312518205637/) |  |
| OMCC | Net income | 2019 |  | -3.6M |  | ABCD | Net income (loss) | [10-K 2019-06-28](https://www.sec.gov/Archives/edgar/data/1000045/000156459019023956/) |  |
| OMER | Net income | 2021 |  | 194.2M |  | ABCD | Net income (loss) | [10-K 2022-03-01](https://www.sec.gov/Archives/edgar/data/1285819/000155837022002582/) |  |
| OMER | Net income | 2023 |  | -117.8M |  | ABCD | Net income (loss) | [10-K 2024-04-01](https://www.sec.gov/Archives/edgar/data/1285819/000143774924010416/) |  |
| OPI | Net income | 2020 |  | 6.7M |  | ABCD | Net income (loss) | [10-K 2021-02-19](https://www.sec.gov/Archives/edgar/data/1456772/000145677221000007/) |  |
| OPI | Net income | 2021 |  | -8.2M |  | ABCD | Net income (loss) | [10-K 2022-02-16](https://www.sec.gov/Archives/edgar/data/1456772/000145677222000009/) |  |
| OPI | Net income | 2022 |  | -6.1M |  | ABCD | Net income (loss) | [10-K 2023-02-15](https://www.sec.gov/Archives/edgar/data/1456772/000145677223000012/) |  |
| OPI | Net income | 2023 |  | -69.4M |  | ABCD | Net loss | [10-K 2024-02-15](https://www.sec.gov/Archives/edgar/data/1456772/000145677224000011/) |  |
| OPNW | Net income | 2017 |  | -3.4M |  | ABCD | NET LOSS | [10-K/A 2018-04-17](https://www.sec.gov/Archives/edgar/data/1104038/000121465918002854/) |  |
| ORIO | Revenue | 2018 |  | 61.3M |  | ABCD | Total revenue | [20-F 2019-04-29](https://www.sec.gov/Archives/edgar/data/1602842/000147793219002153/) |  |
| ORMP | Net income | 2024 |  | -19.1M |  | ABCD | NET INCOME (LOSS) | [10-K 2025-03-27](https://www.sec.gov/Archives/edgar/data/1176309/000101376225003450/) |  |
| ORN | Revenue | 2016 |  | 578.2M |  | BCD | Contract revenues | [10-K 2017-03-24](https://www.sec.gov/Archives/edgar/data/1402829/000140282917000009/) |  |
| ORN | Net income | 2016 |  | -3.6M |  | ABCD | Net (loss) income | [10-K 2017-03-24](https://www.sec.gov/Archives/edgar/data/1402829/000140282917000009/) |  |
| OTLK | Net income | 2022 |  | -66.1M |  | ABCD | Net loss | [10-K 2022-12-29](https://www.sec.gov/Archives/edgar/data/1649989/000155837022019036/) |  |
| OTLK | Net income | 2023 |  | -59.0M |  | ABCD | Net loss | [10-K 2023-12-22](https://www.sec.gov/Archives/edgar/data/1649989/000155837023020000/) |  |
| OTLK | Net income | 2024 |  | -75.4M |  | ABCD | Net income (loss) | [10-K 2024-12-27](https://www.sec.gov/Archives/edgar/data/1649989/000155837024016491/) |  |
| PARA | Net income | 2021 |  | 11.6M |  | ABCD | Net income (loss) | [10-K 2022-04-01](https://www.sec.gov/Archives/edgar/data/1826011/000121390022017486/) |  |
| PED | Revenue | 2016 |  | 4.0M |  | BCD | Oil and gas sales | [10-K 2017-03-27](https://www.sec.gov/Archives/edgar/data/1141197/000165495417002551/) |  |
| PED | Net income | 2016 |  | -19.6M |  | ABCD | Net loss | [10-K 2017-03-27](https://www.sec.gov/Archives/edgar/data/1141197/000165495417002551/) |  |
| PFSA | Net income | 2022 |  | 7.2M |  | ABCD | Net income | [10-K 2023-03-06](https://www.sec.gov/Archives/edgar/data/1859807/000121390023017591/) |  |
| PFSA | Net income | 2023 |  | 1.2M |  | ABCD | Net income | [10-K 2024-02-26](https://www.sec.gov/Archives/edgar/data/1859807/000121390024016600/) |  |
| PFSA | Net income | 2025 |  | -35.8M |  | ABCD | Net loss | [10-K 2026-04-15](https://www.sec.gov/Archives/edgar/data/1859807/000121390026044046/) |  |
| PHUN | Net income | 2016 |  | -90,189 |  | ABD | Net loss attributable to common shares | [10-K 2017-02-14](https://www.sec.gov/Archives/edgar/data/1665300/000121390017001358/) |  |
| PLSE | Net income | 2016 |  | -9.5M |  | ABCD | Net loss | [10-K 2017-03-20](https://www.sec.gov/Archives/edgar/data/1625101/000162510117000011/) |  |
| PLSE | Net income | 2017 |  | -25.6M |  | ABCD | Net loss | [10-K 2018-03-16](https://www.sec.gov/Archives/edgar/data/1625101/000162510118000012/) |  |
| PLSE | Net income | 2018 |  | -37.5M |  | ABCD | Net loss | [10-K 2019-03-14](https://www.sec.gov/Archives/edgar/data/1625101/000162510119000008/) |  |
| POET | Net income | 2019 |  | -6.0M |  | ABCD | Net loss | [20-F 2020-04-30](https://www.sec.gov/Archives/edgar/data/1437424/000117184320003048/) |  |
| POET | Net income | 2020 |  | -18.2M |  | ABCD | Net loss | [20-F 2021-04-09](https://www.sec.gov/Archives/edgar/data/1437424/000149315221008410/) |  |
| PREM | Revenue | 2017 |  | 560,000 |  | BD | Write off of Sales and Distrubtion Licenses | [10-K 2018-08-17](https://www.sec.gov/Archives/edgar/data/1570937/000155479518000235/) |  |
| PREM | Net income | 2017 |  | -736,774 |  | ABCD | Net loss | [10-K 2018-08-17](https://www.sec.gov/Archives/edgar/data/1570937/000155479518000235/) |  |
| PREM | Net income | 2018 |  | 167,319 |  | ACD | us-gaap:NetIncomeLoss | [10-K 2018-08-17](https://www.sec.gov/Archives/edgar/data/1570937/000155479518000243/) |  |
| PREM | Net income | 2019 |  | -70,064 |  | ACD | us-gaap:NetIncomeLoss | [10-K 2020-05-22](https://www.sec.gov/Archives/edgar/data/1570937/000155479520000146/) |  |
| PROF | Net income | 2019 |  | -15.2M |  | AD | ifrs-full:ProfitLoss | [40-F 2021-03-02](https://www.sec.gov/Archives/edgar/data/1628808/000110465921030782/) |  |
| PROF | Revenue | 2020 |  | 7.3M |  | ABCD | Total revenue | [40-F 2021-03-02](https://www.sec.gov/Archives/edgar/data/1628808/000110465921030782/) |  |
| PROF | Net income | 2020 |  | -21.6M |  | ABCD | Net loss attributed to shareholders for the year | [40-F 2021-03-02](https://www.sec.gov/Archives/edgar/data/1628808/000110465921030782/) |  |
| PROF | Revenue | 2021 |  | 6.9M |  | ABCD | Total revenue | [40-F 2022-03-03](https://www.sec.gov/Archives/edgar/data/1628808/000141057822000258/) |  |
| PROF | Net income | 2021 |  | -30.7M |  | ACD | ifrs-full:ProfitLoss | [40-F 2022-03-03](https://www.sec.gov/Archives/edgar/data/1628808/000141057822000258/) |  |
| PROF | Revenue | 2022 |  | 6.7M |  | ABCD | Total revenue | [40-F 2023-03-07](https://www.sec.gov/Archives/edgar/data/1628808/000141057823000212/) |  |
| PROF | Net income | 2022 |  | -28.7M |  | ACD | ifrs-full:ProfitLoss | [40-F 2023-03-07](https://www.sec.gov/Archives/edgar/data/1628808/000141057823000212/) |  |
| PRPL | Net income | 2016 |  | -2.3M |  | ABCD | Net loss attributable to common stock | [10-K 2017-03-14](https://www.sec.gov/Archives/edgar/data/1643953/000121390017002285/) |  |
| PVLA | Net income | 2024 |  | -17.4M |  | ABCD | Net (loss) income | [10-K 2025-03-31](https://www.sec.gov/Archives/edgar/data/1583648/000095017025047212/) |  |
| PZG | Net income | 2022 |  | -7.8M |  | ACD | us-gaap:NetIncomeLoss | [10-K 2022-10-13](https://www.sec.gov/Archives/edgar/data/1629210/000095017022019552/) |  |
| QIND | Net income | 2023 |  | -4.2M |  | ABCD | Net loss/ profit | [10-K 2024-04-08](https://www.sec.gov/Archives/edgar/data/1393781/000121390024030968/) |  |
| QMCI | Net income | 2016 |  | -1.7M |  | ABCD | NET LOSS | [10-K 2017-03-31](https://www.sec.gov/Archives/edgar/data/1101433/000147793217001444/) |  |
| QUIT | Revenue | 2016 |  | 5.1M |  | BD | COLLABORATION REVENUE [note 4] | [10-K 2017-02-23](https://www.sec.gov/Archives/edgar/data/949858/000156459017002109/) |  |
| QUIT | Net income | 2016 |  | -20.1M |  | ABCD | Net loss | [10-K 2017-02-23](https://www.sec.gov/Archives/edgar/data/949858/000156459017002109/) |  |
| RADX | Revenue | 2026 |  | 2.8M |  | BC | Revenue from contracts with customers | [20-F 2026-09-30](https://www.sec.gov/Archives/edgar/data/1949257/000121390026105181/) |  |
| RADX | Net income | 2026 |  | -57.0M |  | BCD | Loss for the year | [20-F 2026-09-30](https://www.sec.gov/Archives/edgar/data/1949257/000121390026105181/) |  |
| RCAT | Net income | 2019 |  | -751,332 |  | ABCD | Net loss | [10-K 2020-08-13](https://www.sec.gov/Archives/edgar/data/748268/000155479520000206/) |  |
| RDZN | Net income | 2022 |  | 983,439 |  | ABCD | Net income (loss) | [10-K/A 2023-04-27](https://www.sec.gov/Archives/edgar/data/1868640/000119312523121861/) |  |
| REBN | Net income | 2017 |  | -26,230 |  | ABCD | Net loss | [10-K 2017-11-30](https://www.sec.gov/Archives/edgar/data/1707910/000170791017000053/) |  |
| REG | Net income | 2016 |  | 167.0M |  | ABD | Net income | [10-K 2017-02-27](https://www.sec.gov/Archives/edgar/data/910606/000091060617000006/) |  |
| RITM | Revenue | 2016 |  | 118.2M |  | BD | Servicing revenue, net | [10-K 2017-02-22](https://www.sec.gov/Archives/edgar/data/1556593/000155659317000005/) |  |
| RITM | Net income | 2016 |  | 504.5M |  | AB | Net income (loss) attributable to common stockholders | [10-K 2017-02-22](https://www.sec.gov/Archives/edgar/data/1556593/000155659317000005/) |  |
| RITM | Revenue | 2017 |  | 424.3M |  | BD | Servicing revenue, net | [10-K 2018-02-15](https://www.sec.gov/Archives/edgar/data/1556593/000155659318000008/) |  |
| RITM | Net income | 2017 |  | 957.5M |  | AB | Net income (loss) attributable to common stockholders | [10-K 2018-02-15](https://www.sec.gov/Archives/edgar/data/1556593/000155659318000008/) |  |
| RKTO | Net income | 2024 |  | -8.2M |  | ABCD | NET LOSS | [10-K 2025-03-28](https://www.sec.gov/Archives/edgar/data/1711786/000101376225004108/) |  |
| RLGT | Revenue | 2017 |  | 777.6M |  | BCD | Revenues | [10-K 2017-09-12](https://www.sec.gov/Archives/edgar/data/1171155/000156459017018600/) |  |
| RLGT | Net income | 2017 |  | 4.9M |  | ABCD | Net income (loss) attributable to Radiant Logistics, Inc. | [10-K 2017-09-12](https://www.sec.gov/Archives/edgar/data/1171155/000156459017018600/) |  |
| RLMD | Net income | 2017 |  | -6.3M |  | ABCD | Net loss | [10-K 2017-09-28](https://www.sec.gov/Archives/edgar/data/1553643/000121390017010097/) |  |
| RMCO | Net income | 2021 |  | 2.3M |  | ABCD | Net Income | [10-K 2022-03-25](https://www.sec.gov/Archives/edgar/data/1843656/000147793222001642/) |  |
| RPAY | Revenue | 2019 |  | 104.6M |  | ACD | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K/A 2020-05-05](https://www.sec.gov/Archives/edgar/data/1720592/000156459020020954/) |  |
| RPT | Net income | 2025 |  | 1.5M |  | ABCD | Net Income (Loss) Attributable to Rithm Property Trust Inc. | [10-K 2026-02-18](https://www.sec.gov/Archives/edgar/data/1614806/000161480626000010/) |  |
| RSRV | Revenue | 2016 |  | 6.3M |  | BD | Total Operating Revenues | [10-K 2017-03-29](https://www.sec.gov/Archives/edgar/data/83350/000143774917005485/) |  |
| RSRV | Net income | 2016 |  | -84,225 |  | ABCD | Net Loss | [10-K 2017-03-29](https://www.sec.gov/Archives/edgar/data/83350/000143774917005485/) |  |
| RWT | Revenue | 2024 |  | 945.2M |  | ABD | Total interest income | [10-K 2025-03-03](https://www.sec.gov/Archives/edgar/data/930236/000093023625000007/) |  |
| RWT | Net income | 2024 |  | 54.0M |  | ABCD | Net Income (Loss) | [10-K 2025-03-03](https://www.sec.gov/Archives/edgar/data/930236/000093023625000007/) |  |
| RWT | Revenue | 2025 |  | 1.2bn |  | ABD | Total interest income | [10-K 2026-02-27](https://www.sec.gov/Archives/edgar/data/930236/000093023626000007/) |  |
| RWT | Net income | 2025 |  | -70.0M |  | ABCD | Net (Loss) Income | [10-K 2026-02-27](https://www.sec.gov/Archives/edgar/data/930236/000093023626000007/) |  |
| RY | Revenue | 2026 |  | 72.2bn |  | BC | Total revenue | [40-F 2026-12-03](https://www.sec.gov/Archives/edgar/data/1000275/000119312526485878/) |  |
| RY | Net income | 2026 |  | 23.1bn |  | BC | Shareholders | [40-F 2026-12-03](https://www.sec.gov/Archives/edgar/data/1000275/000119312526485878/) |  |
| SACH | Net income | 2025 |  | 6.3M |  | ABCD | Net income (loss) | [10-K 2026-03-13](https://www.sec.gov/Archives/edgar/data/1682220/000168222026000014/) |  |
| SERV | Net income | 2021 |  | -54,627 |  | ABCD | Net loss | [10-K 2022-03-31](https://www.sec.gov/Archives/edgar/data/1832483/000121390022016284/) |  |
| SEVN | Net income | 2021 |  | 24.7M |  | ABCD | Net income | [10-K 2022-02-17](https://www.sec.gov/Archives/edgar/data/1452477/000145247722000013/) |  |
| SILO | Revenue | 2021 |  | 71,264 |  | BD | LICENSE FEE REVENUES: | [10-K 2022-03-28](https://www.sec.gov/Archives/edgar/data/1514183/000121390022015521/) |  |
| SILO | Net income | 2021 |  | 3.9M |  | ABCD | NET INCOME (LOSS) | [10-K 2022-03-28](https://www.sec.gov/Archives/edgar/data/1514183/000121390022015521/) |  |
| SKIL | Net income | 2020 |  | -72.5M |  | ABCD | Net Loss | [10-K/A 2022-10-24](https://www.sec.gov/Archives/edgar/data/1774675/000110465922110703/) |  |
| SLS | Net income | 2016 |  | -23.5M |  | ABCD | Net loss | [10-K 2017-03-15](https://www.sec.gov/Archives/edgar/data/1390478/000139047817000020/) |  |
| SOC | Net income | 2021 |  | 4.3M |  | ABCD | Net Income | [10-K 2022-04-04](https://www.sec.gov/Archives/edgar/data/1831481/000119312522095122/) |  |
| SOC | Net income | 2022 |  | -2.6M |  | ABCD | Net (Loss) Income | [10-K 2023-03-31](https://www.sec.gov/Archives/edgar/data/1831481/000119312523088251/) |  |
| SONM | Net income | 2025 |  | -20.7M |  | ABCD | Net loss | [10-K 2026-04-15](https://www.sec.gov/Archives/edgar/data/1178697/000149315226016659/) |  |
| SR | Net income | 2026 |  | 493.8M |  | BC | Net Income | [10-K 2026-11-17](https://www.sec.gov/Archives/edgar/data/1126956/000119312526465248/) |  |
| SSRM | Revenue | 2017 |  | 448.8M |  | ABCD | Revenue | [40-F 2018-03-22](https://www.sec.gov/Archives/edgar/data/921638/000092163818000026/) |  |
| SSRM | Net income | 2017 |  | 69.3M |  | ABD | Equity holders of SSR Mining | [40-F 2018-03-22](https://www.sec.gov/Archives/edgar/data/921638/000092163818000026/) |  |
| SSRM | Revenue | 2018 |  | 420.7M |  | ABCD | Revenue | [40-F 2019-03-11](https://www.sec.gov/Archives/edgar/data/921638/000119312519069857/) |  |
| SSRM | Net income | 2018 |  | 6.4M |  | ABD | Equity holders of SSR Mining | [40-F 2019-03-11](https://www.sec.gov/Archives/edgar/data/921638/000119312519069857/) |  |
| STEX | Net income | 2025 |  | -462.8M |  | ABCD | Net loss attributable to Streamex Corp. | [10-K 2026-03-31](https://www.sec.gov/Archives/edgar/data/1530766/000149315226014376/) |  |
| STI | Net income | 2022 |  | 593,905 |  | ABCD | Net income (loss) | [10-K 2023-03-17](https://www.sec.gov/Archives/edgar/data/1881551/000121390023020725/) |  |
| STLY | Net income | 2018 |  | -1.4M |  | ABCD | Net loss | [10-K 2019-03-29](https://www.sec.gov/Archives/edgar/data/797465/000143774919006041/) |  |
| STLY | Net income | 2019 |  | 170,000 |  | ABCD | Net income (loss) | [10-K 2020-03-13](https://www.sec.gov/Archives/edgar/data/797465/000143774920005176/) |  |
| TAOX | Net income | 2022 |  | -5.6M |  | ABCD | Net loss | [10-K 2023-03-21](https://www.sec.gov/Archives/edgar/data/1571934/000141057823000319/) |  |
| TAOX | Net income | 2023 |  | -6.0M |  | ABCD | Net loss | [10-K 2024-04-01](https://www.sec.gov/Archives/edgar/data/1571934/000141057824000410/) |  |
| TD | Revenue | 2026 |  | 66.0bn |  | BC | Total revenue | [40-F 2026-12-03](https://www.sec.gov/Archives/edgar/data/947263/000094726326000100/) |  |
| TD | Net income | 2026 |  | 17.1bn |  | BC | Net income | [40-F 2026-12-03](https://www.sec.gov/Archives/edgar/data/947263/000094726326000100/) |  |
| TEAM | Revenue | 2018 |  | 874.0M |  | ABCD | Total revenues | [20-F 2018-08-30](https://www.sec.gov/Archives/edgar/data/1650372/000165037218000038/) |  |
| TEAM | Net income | 2018 |  | -119.3M |  | ABCD | Net income (loss) attributable to: Owners of Atlassian Corporation Plc | [20-F 2018-08-30](https://www.sec.gov/Archives/edgar/data/1650372/000165037218000038/) |  |
| TEAM | Revenue | 2019 |  | 1.2bn |  | ABCD | Total revenues | [20-F 2019-08-23](https://www.sec.gov/Archives/edgar/data/1650372/000165037219000020/) |  |
| TEAM | Net income | 2019 |  | -637.6M |  | ABCD | Net loss attributable to Owners of Atlassian Corporation Plc | [20-F 2019-08-23](https://www.sec.gov/Archives/edgar/data/1650372/000165037219000020/) |  |
| TEAM | Revenue | 2020 |  | 1.6bn |  | ABCD | Total revenues | [20-F 2020-08-14](https://www.sec.gov/Archives/edgar/data/1650372/000165037220000030/) |  |
| TEAM | Net income | 2020 |  | -350.7M |  | ABCD | Net loss | [20-F 2020-08-14](https://www.sec.gov/Archives/edgar/data/1650372/000165037220000030/) |  |
| TENX | Net income | 2020 |  | -9.9M |  | ABCD | us-gaap:NetIncomeLoss | [10-K/A 2021-04-16](https://www.sec.gov/Archives/edgar/data/34956/000165495421004297/) |  |
| TENX | Net income | 2022 |  | 11.0M |  | ABCD | Net loss | [10-K 2023-03-31](https://www.sec.gov/Archives/edgar/data/34956/000165495423003945/) |  |
| TLSI | Net income | 2021 |  | 4.8M |  | ABCD | Net income (loss) | [10-K 2022-03-03](https://www.sec.gov/Archives/edgar/data/1826667/000141057822000252/) |  |
| TOL | Revenue | 2016 |  | 5.2bn |  | BCD | Revenues | [10-K 2016-12-23](https://www.sec.gov/Archives/edgar/data/794170/000079417016000131/) |  |
| TOL | Net income | 2016 |  | 382.1M |  | ABCD | Net income | [10-K 2016-12-23](https://www.sec.gov/Archives/edgar/data/794170/000079417016000131/) |  |
| TONX | Net income | 2016 |  | -4.3M |  | ABCD | Net loss | [10-K 2017-03-31](https://www.sec.gov/Archives/edgar/data/1566610/000149315217003155/) |  |
| TRC | Net income | 2021 |  | 5.3M |  | ABCD | Net income (loss) attributable to common stockholders | [10-K 2022-03-03](https://www.sec.gov/Archives/edgar/data/96869/000009686922000005/) |  |
| TRX | Net income | 2021 |  | -5.3M |  | ABCD | Net loss and comprehensive loss | [20-F 2021-12-03](https://www.sec.gov/Archives/edgar/data/1173643/000117184321008308/) |  |
| TULP | Net income | 2023 |  | 2.4M |  | ABCD | Net Income | [10-K 2024-04-01](https://www.sec.gov/Archives/edgar/data/875355/000165495424004013/) |  |
| TVRD | Net income | 2025 |  | -18.2M |  | ABCD | Net loss | [10-K 2026-03-31](https://www.sec.gov/Archives/edgar/data/1346830/000110465926037729/) |  |
| TYGO | Net income | 2021 |  | -402,542 |  | ABCD | Net loss | [10-K 2022-04-07](https://www.sec.gov/Archives/edgar/data/1855447/000141057822000842/) |  |
| UAVS | Revenue | 2016 |  | 2.5M |  | BCD | Total revenues | [10-K 2017-03-31](https://www.sec.gov/Archives/edgar/data/8504/000114420417018156/) |  |
| UAVS | Net income | 2016 |  | -13.2M |  | ABCD | Net (loss) | [10-K 2017-03-31](https://www.sec.gov/Archives/edgar/data/8504/000114420417018156/) |  |
| UCFI | Net income | 2023 |  | -308,792 |  | ABCD | Net loss | [10-K 2024-04-01](https://www.sec.gov/Archives/edgar/data/1901203/000121390024028817/) |  |
| USAS | Revenue | 2017 |  | 54.3M |  | ABCD | Revenue | [40-F 2018-03-05](https://www.sec.gov/Archives/edgar/data/1286973/000115752318000493/) |  |
| USAS | Net income | 2017 |  | -3.5M |  | BC | Net loss | [40-F 2018-03-05](https://www.sec.gov/Archives/edgar/data/1286973/000115752318000493/) |  |
| USAU | Net income | 2018 |  | -13.7M |  | ABCD | Net loss | [10-K 2018-07-30](https://www.sec.gov/Archives/edgar/data/27093/000149315218010661/) |  |
| VANI | Net income | 2020 |  | -14.9M |  | ABCD | Net loss | [10-K 2021-03-16](https://www.sec.gov/Archives/edgar/data/1266806/000156459021013636/) |  |
| VBIO | Net income | 2025 |  | -8.9M |  | ABCD | Net loss | [10-K 2026-03-30](https://www.sec.gov/Archives/edgar/data/1787740/000143774926010343/) |  |
| VEEA | Net income | 2021 |  | 6.6M |  | ABCD | Net Income | [10-K 2022-04-22](https://www.sec.gov/Archives/edgar/data/1840317/000119312522113668/) |  |
| VERU | Net income | 2025 |  | -22.7M |  | ABCD | Net loss | [10-K 2025-12-17](https://www.sec.gov/Archives/edgar/data/863894/000143774925038089/) |  |
| VGTK | Net income | 2017 |  | -89.1M |  | ABCD | Net Loss | [10-K 2017-07-14](https://www.sec.gov/Archives/edgar/data/1309082/000158069517000318/) |  |
| VRMK | Revenue | 2016 |  | 2.4bn |  | BCD | Total revenues | [10-K 2017-02-23](https://www.sec.gov/Archives/edgar/data/931182/000090610717000007/) |  |
| VRMK | Net income | 2016 |  | 4.3bn |  | BCD | Net income attributable to controlling interests | [10-K 2017-02-23](https://www.sec.gov/Archives/edgar/data/931182/000090610717000007/) |  |
| VRMK | Revenue | 2017 |  | 2.5bn |  | BCD | Total revenues | [10-K 2018-02-22](https://www.sec.gov/Archives/edgar/data/931182/000156459018002873/) |  |
| VRMK | Net income | 2017 |  | 603.5M |  | BCD | Net income attributable to controlling interests | [10-K 2018-02-22](https://www.sec.gov/Archives/edgar/data/931182/000156459018002873/) |  |
| VRMK | Revenue | 2018 |  | 2.6bn |  | BCD | Total revenues | [10-K 2019-02-21](https://www.sec.gov/Archives/edgar/data/931182/000156459019003683/) |  |
| VRMK | Net income | 2018 |  | 657.5M |  | BCD | Net income attributable to controlling interests | [10-K 2019-02-21](https://www.sec.gov/Archives/edgar/data/931182/000156459019003683/) |  |
| VRMK | Revenue | 2019 |  | 2.7bn |  | BCD | Total revenues | [10-K 2020-02-20](https://www.sec.gov/Archives/edgar/data/931182/000156459020005562/) |  |
| VRMK | Net income | 2019 |  | 970.4M |  | BCD | Net income attributable to controlling interests | [10-K 2020-02-20](https://www.sec.gov/Archives/edgar/data/931182/000156459020005562/) |  |
| VRMK | Net income | 2020 |  | 913.6M |  | BCD | Net income attributable to controlling interests | [10-K 2021-02-18](https://www.sec.gov/Archives/edgar/data/931182/000156459021006679/) |  |
| VRMK | Net income | 2021 |  | 1.3bn |  | BCD | Net income attributable to controlling interests | [10-K 2022-02-17](https://www.sec.gov/Archives/edgar/data/931182/000156459022005566/) |  |
| VRMK | Net income | 2022 |  | 776.9M |  | BCD | Net income attributable to controlling interests | [10-K 2023-02-16](https://www.sec.gov/Archives/edgar/data/931182/000095017023003060/) |  |
| VRMK | Net income | 2023 |  | 835.4M |  | BCD | Net income attributable to controlling interests | [10-K 2024-02-15](https://www.sec.gov/Archives/edgar/data/931182/000095017024015907/) |  |
| VRMK | Net income | 2024 |  | 1.0bn |  | BCD | Net income attributable to controlling interests | [10-K 2025-02-13](https://www.sec.gov/Archives/edgar/data/931182/000095017025019894/) |  |
| VRMK | Net income | 2025 |  | 1.1bn |  | BCD | Net income attributable to controlling interests | [10-K 2026-02-13](https://www.sec.gov/Archives/edgar/data/931182/000119312526051433/) |  |
| VRRM | Net income | 2017 |  | 1.4M |  | ABCD | Net income attributable to common shares | [10-K 2018-03-14](https://www.sec.gov/Archives/edgar/data/1682745/000155837018002065/) |  |
| VSEE | Net income | 2022 |  | -3.2M |  | ABCD | Net loss | [10-K 2023-04-12](https://www.sec.gov/Archives/edgar/data/1864531/000110465923044299/) |  |
| WWR | Net income | 2017 |  | -19.3M |  | ABCD | Net Loss | [10-K 2018-03-01](https://www.sec.gov/Archives/edgar/data/839470/000149315218002788/) |  |
| WWR | Net income | 2023 |  | -7.8M |  | ABCD | Net Loss | [10-K 2024-03-19](https://www.sec.gov/Archives/edgar/data/839470/000155837024003570/) |  |
| XAIR | Net income | 2017 |  | -18.0M |  | ABCD | us-gaap:NetIncomeLoss | [10-KT 2018-06-15](https://www.sec.gov/Archives/edgar/data/1641631/000149315218008764/) |  |
| XAIR | Net income | 2018 |  | -10.7M |  | ACD | us-gaap:NetIncomeLoss | [10-K 2019-06-28](https://www.sec.gov/Archives/edgar/data/1641631/000149315219009826/) |  |
| XAIR | Net income | 2023 |  | -55.8M |  | ABCD | Net loss attributable to Beyond Air, Inc. | [10-K 2023-06-22](https://www.sec.gov/Archives/edgar/data/1641631/000149315223022150/) |  |
| XBIT | Net income | 2025 |  | -45.5M |  | ABCD | Net loss | [10-K 2026-03-13](https://www.sec.gov/Archives/edgar/data/1626878/000117184326001561/) |  |
| XBP | Net income | 2021 |  | -1.7M |  | ABCD | Net loss | [10-K 2022-03-31](https://www.sec.gov/Archives/edgar/data/1839530/000121390022016819/) |  |
| XBP | Net income | 2022 |  | 2.4M |  | ABCD | Net income (loss) | [10-K 2023-03-29](https://www.sec.gov/Archives/edgar/data/1839530/000121390023024115/) |  |
| XBP | Net income | 2023 |  | -11.0M |  | ABCD | Net loss | [10-K 2024-04-01](https://www.sec.gov/Archives/edgar/data/1839530/000155837024004558/) |  |
| XPL | Net income | 2016 |  | -1.7M |  | ABCD | Net income (loss) | [10-K 2017-03-13](https://www.sec.gov/Archives/edgar/data/917225/000091722517000005/) |  |
| XPL | Net income | 2017 |  | -942,000 |  | ABCD | Net income (loss) | [10-K 2018-03-14](https://www.sec.gov/Archives/edgar/data/917225/000091722518000006/) |  |
| XTLB | Net income | 2017 |  | -781,000 |  | ABCD | Total loss | [20-F 2018-03-15](https://www.sec.gov/Archives/edgar/data/1023549/000121390018003028/) |  |
| XTLB | Net income | 2018 |  | 3.0M |  | ABCD | Total income (loss) | [20-F 2019-03-11](https://www.sec.gov/Archives/edgar/data/1023549/000121390019003911/) |  |
| XTLB | Net income | 2019 |  | -1.3M |  | ABCD | Total income (loss) | [20-F 2020-03-12](https://www.sec.gov/Archives/edgar/data/1023549/000121390020006104/) |  |
| XTLB | Net income | 2020 |  | -3.0M |  | ACD | ifrs-full:ProfitLoss | [20-F/A 2021-05-19](https://www.sec.gov/Archives/edgar/data/1023549/000121390021027792/) |  |
| XTLB | Net income | 2021 |  | 435,000 |  | AC | ifrs-full:ProfitLoss | [20-F 2022-03-30](https://www.sec.gov/Archives/edgar/data/1023549/000121390022016244/) |  |
| XTLB | Net income | 2022 |  | -1.3M |  | AC | ifrs-full:ProfitLoss | [20-F 2023-03-22](https://www.sec.gov/Archives/edgar/data/1023549/000121390023021869/) |  |
| XTLB | Net income | 2023 |  | -1.8M |  | ABCD | Income (loss) for the year | [20-F 2024-04-30](https://www.sec.gov/Archives/edgar/data/1023549/000121390024037717/) |  |
| XTLB | Net income | 2025 |  | -7.0M |  | BCD | Net loss for the year | [20-F 2026-06-30](https://www.sec.gov/Archives/edgar/data/1023549/000121390026073831/) |  |
| YORW | Revenue | 2016 |  | 47.6M |  | BD | Operating revenues | [10-K 2017-03-07](https://www.sec.gov/Archives/edgar/data/108985/000010898517000024/) |  |
| YORW | Net income | 2016 |  | 11.8M |  | ABCD | Net Income | [10-K 2017-03-07](https://www.sec.gov/Archives/edgar/data/108985/000010898517000024/) |  |
| ZENA | Revenue | 2025 |  | 12.9M |  | BCD | Total Revenue | [20-F/A 2026-05-04](https://www.sec.gov/Archives/edgar/data/1997403/000137647426000330/) |  |
| ZENA | Net income | 2025 |  | -45.2M |  | ACD | us-gaap:NetIncomeLoss | [20-F/A 2026-05-04](https://www.sec.gov/Archives/edgar/data/1997403/000137647426000330/) |  |
| ZEO | Net income | 2022 |  | 14.3M |  | ABCD | Net income | [10-K 2023-03-31](https://www.sec.gov/Archives/edgar/data/1865506/000119312523088011/) |  |
| ZNB | Net income | 2020 |  | -11.6M |  | ABCD | NET LOSS | [20-F/A 2021-02-26](https://www.sec.gov/Archives/edgar/data/1747661/000121390021012161/) |  |
| ZNB | Net income | 2023 |  | -37.8M |  | ABCD | NET LOSS | [20-F 2023-11-14](https://www.sec.gov/Archives/edgar/data/1747661/000121390023086925/) |  |
| ZOMDF | Net income | 2017 |  | -8.1M |  | ACD | us-gaap:NetIncomeLoss | [10-K 2018-02-28](https://www.sec.gov/Archives/edgar/data/1684144/000117184318001549/) |  |
| ZOMDF | Net income | 2018 |  | -16.6M |  | ACD | us-gaap:NetIncomeLoss | [10-K/A 2019-03-14](https://www.sec.gov/Archives/edgar/data/1684144/000117184319001710/) |  |
| ZOMDF | Net income | 2019 |  | -19.8M |  | ACD | us-gaap:NetIncomeLoss | [10-K 2020-02-26](https://www.sec.gov/Archives/edgar/data/1684144/000117184320001304/) |  |
| ZSQR | Net income | 2020 |  | -17.3M |  | ABCD | Net loss | [10-K/A 2022-02-02](https://www.sec.gov/Archives/edgar/data/1759186/000121390022005048/) |  |

## Unsupported (26)

We publish a year inside the archived years that no reading supports.

Causes the rules recognised: revenue below net income (5); ours comes from 0000950170-24-104428, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (2); ours comes from 0001140361-20-014075, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (2); ours comes from 0001410578-25-000279, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (2); ours comes from 0001493152-26-035630, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001193125-23-301206, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001628280-26-057508, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001493152-26-052967, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001193125-24-002445, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1).

| Company | Measure | Year | Ours | Filing | Gap | Readers | Line | Filing | Cause |
|---|---|---:|---:|---:|---:|---|---|---|---|
| AKTX | Revenue | 2022 | 607,681 |  |  |  |  |  | ours comes from 0000950170-24-104428, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| AKTX | Revenue | 2023 | 367,877 |  |  |  |  |  | ours comes from 0000950170-24-104428, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| ATHE | Revenue | 2019 | 5.1M |  |  |  |  |  | revenue below net income |
| ATHE | Revenue | 2020 | 139,846 |  |  |  |  |  | revenue below net income |
| ATHE | Revenue | 2021 | 4.5M |  |  |  |  |  | revenue below net income |
| ATHE | Revenue | 2022 | 5.1M |  |  |  |  |  | revenue below net income |
| ATHE | Revenue | 2023 | 3.9M |  |  |  |  |  | revenue below net income |
| ATHE | Revenue | 2024 | 4.3M |  |  |  |  |  |  |
| ATHE | Revenue | 2025 | 8.1M |  |  |  |  |  |  |
| CAPN | Revenue | 2025 | 4.9M |  |  |  |  |  | ours comes from 0001493152-26-035630, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| DNTH | Revenue | 2021 | 1.5M |  |  |  |  |  | ours comes from 0001193125-23-301206, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| DSGX | Revenue | 2022 | 486.0M |  |  |  |  |  | ours comes from 0001410578-25-000279, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| DSGX | Net income | 2022 | 102.2M |  |  |  |  |  | ours comes from 0001410578-25-000279, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| EFC | Revenue | 2019 | 93.3M |  |  |  |  |  |  |
| EFC | Revenue | 2020 | 46.7M |  |  |  |  |  |  |
| EFC | Revenue | 2021 | 151.0M |  |  |  |  |  |  |
| EFC | Revenue | 2022 | 60.0M |  |  |  |  |  |  |
| EFC | Revenue | 2023 | 276.9M |  |  |  |  |  |  |
| EFC | Revenue | 2024 | 305.6M |  |  |  |  |  |  |
| EFC | Revenue | 2025 | 336.4M |  |  |  |  |  |  |
| INFQ | Revenue | 2025 | 31.1M |  |  |  |  |  | ours comes from 0001628280-26-057508, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| LHX | Revenue | 2025 | 21.9bn |  |  |  |  |  |  |
| QETA | Revenue | 2025 | 5.0M |  |  |  |  |  | ours comes from 0001493152-26-052967, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| SPWR | Revenue | 2021 | 68.8M |  |  |  |  |  | ours comes from 0001193125-24-002445, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| VTOL | Revenue | 2020 | 200.9M |  |  |  |  |  | ours comes from 0001140361-20-014075, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| VTOL | Net income | 2020 | -152.5M |  |  |  |  |  | ours comes from 0001140361-20-014075, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |

## Disputed (106)

The readers disagree with each other and none of them backs ours.

Causes the rules recognised: a lender (82); ours comes from 0001599298-20-000039, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (2).

| Company | Measure | Year | Ours | Filing | Gap | Readers | Line | Filing | Cause |
|---|---|---:|---:|---:|---:|---|---|---|---|
| AVX | Revenue | 2022 | 0 | 3.9M | -100.0% | C | Cost of Revenue | [10-K 2023-03-14](https://www.sec.gov/Archives/edgar/data/1826397/000149315223007486/) |  |
| BIVI | Revenue | 2017 | 0 | 285,392 | -100.0% | C | Cost of Revenue | [10-K 2017-08-24](https://www.sec.gov/Archives/edgar/data/1580149/000152013817000286/) |  |
| BIVI | Revenue | 2018 | 0 | 311,525 | -100.0% | C | Cost of Revenue | [10-K 2018-10-05](https://www.sec.gov/Archives/edgar/data/1580149/000152013818000269/) |  |
| FFR | Revenue | 2016 | 0 | 272,514 | -100.0% | C | Cost of Revenue | [10-K 2017-02-27](https://www.sec.gov/Archives/edgar/data/1460702/000149315217001929/) |  |
| FFR | Revenue | 2017 | 0 | 250,372 | -100.0% | C | Cost of Revenue | [10-K 2018-03-19](https://www.sec.gov/Archives/edgar/data/1460702/000149315218003532/) |  |
| LITS | Revenue | 2026 | 0 | 267,000 | -100.0% | A | us-gaap:InterestAndDividendIncomeOperating | [10-K 2026-09-28](https://www.sec.gov/Archives/edgar/data/1262104/000119312526405328/) |  |
| MOVE | Revenue | 2022 | 0 | 11.5M | -100.0% | B | Sales, general and administrative | [10-K 2024-04-16](https://www.sec.gov/Archives/edgar/data/1734750/000121390024033365/) |  |
| MOVE | Revenue | 2023 | 0 | 12.8M | -100.0% | B | Sales, general and administrative | [10-K 2024-04-16](https://www.sec.gov/Archives/edgar/data/1734750/000121390024033365/) |  |
| PREM | Revenue | 2021 | 0 | 6.8M | -100.0% | C | Cost of Revenue | [10-K/A 2021-08-23](https://www.sec.gov/Archives/edgar/data/1570937/000155479521000312/) |  |
| PREM | Revenue | 2022 | 0 | 138,000 | -100.0% | C | Cost of Revenue | [10-K 2022-07-12](https://www.sec.gov/Archives/edgar/data/1570937/000155479522000246/) |  |
| PZG | Revenue | 2023 | 0 | 5,975 | -100.0% | A | us-gaap:OperatingLeaseLeaseIncome | [10-K 2023-09-26](https://www.sec.gov/Archives/edgar/data/1629210/000095017023049730/) |  |
| PZG | Revenue | 2024 | 0 | 6,095 | -100.0% | A | us-gaap:OperatingLeaseLeaseIncome | [10-K 2024-09-26](https://www.sec.gov/Archives/edgar/data/1629210/000095017024109633/) |  |
| PZG | Revenue | 2025 | 0 | 6,217 | -100.0% | A | us-gaap:OperatingLeaseLeaseIncome | [10-K 2025-09-25](https://www.sec.gov/Archives/edgar/data/1629210/000119312525217759/) |  |
| PZG | Revenue | 2026 | 0 | 6,341 | -100.0% | A | us-gaap:OperatingLeaseLeaseIncome | [10-K 2026-09-17](https://www.sec.gov/Archives/edgar/data/1629210/000119312526394400/) |  |
| QIND | Revenue | 2021 | 0 | 65.6M | -100.0% | C |  | [10-KT 2023-08-21](https://www.sec.gov/Archives/edgar/data/1393781/000166357723000431/) |  |
| QUBT | Revenue | 2018 | 0 | 520,327 | -100.0% | C | Cost of Revenue | [10-K/A 2019-06-07](https://www.sec.gov/Archives/edgar/data/1758009/000121390019010269/) |  |
| QUBT | Revenue | 2019 | 0 | 495,143 | -100.0% | C | Cost of Revenue | [10-K 2020-03-27](https://www.sec.gov/Archives/edgar/data/1758009/000121390020007719/) |  |
| QUBT | Revenue | 2020 | 0 | 642,676 | -100.0% | C | Cost of Revenue | [10-K 2021-03-18](https://www.sec.gov/Archives/edgar/data/1758009/000121390021016296/) |  |
| SMMT | Net income | 2017 | -26.4M | 7.5M | -451.8% | C |  | [20-F 2020-04-30](https://www.sec.gov/Archives/edgar/data/1599298/000159929820000005/) | ours comes from 0001599298-20-000039, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| INN | Net income | 2025 | -5.1M | -23.6M | -78.5% | B | Net (loss) income attributable to common stockholders | [10-K 2026-02-25](https://www.sec.gov/Archives/edgar/data/1497645/000149764526000015/) |  |
| SMMT | Revenue | 2017 | 16.1M | 43.0M | -62.6% | C |  | [20-F 2020-04-30](https://www.sec.gov/Archives/edgar/data/1599298/000159929820000005/) | ours comes from 0001599298-20-000039, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| INN | Net income | 2024 | 43.6M | 25.1M | +73.6% | B | Net income (loss) attributable to common stockholders | [10-K 2025-02-24](https://www.sec.gov/Archives/edgar/data/1497645/000149764525000013/) |  |
| DDC | Net income | 2023 | -23.4M | -38.3M | -38.9% | B | Net loss attributable to ordinary shareholders | [20-F 2025-01-28](https://www.sec.gov/Archives/edgar/data/1808110/000121390025007160/) |  |
| DDC | Net income | 2025 | -51.0M | -48.3M | +5.5% | B | Net loss attributable to ordinary shareholders | [20-F 2026-04-21](https://www.sec.gov/Archives/edgar/data/1808110/000121390026045881/) |  |

By design (82): the gap is one of our own decisions about how the figure is shown. One line per company.

| Company | Measure | Years | Gap | Line | Cause |
|---|---|---|---|---|---|
| BAFN | Revenue | 2020–2025 | -26% to +200% | Total interest income | a lender |
| BHRB | Revenue | 2021–2022 | +7% to +13% | Total interest income | a lender |
| BVFL | Revenue | 2022–2025 | -20% to +7% | Total interest income | a lender |
| COLB | Revenue | 2020 | +4241% | Card revenue | a lender |
| EWSB | Revenue | 2023 | -32% | Total interest income | a lender |
| FHN | Revenue | 2020–2021 | +42% to +66% | Total interest income | a lender |
| FLG | Revenue | 2025 | -54% | us-gaap:InterestAndDividendIncomeOperating | a lender |
| FMBH | Revenue | 2016–2017 | +2690% to +3196% | Trust revenues | a lender |
| FUNC | Revenue | 2025 | -12% | Total interest income | a lender |
| HBIA | Revenue | 2018–2025 | -30% to +13% | Total interest income | a lender |
| KFFB | Revenue | 2024–2025 | -55% to -54% | Total interest income | a lender |
| MCBS | Revenue | 2017–2025 | -38% to +39% | Total interest income | a lender |
| MTB | Revenue | 2024–2025 | +1662% to +2028% | Mortgage banking revenues | a lender |
| NAVI | Revenue | 2016–2022 | +609% to +2156% | Servicing revenue | a lender |
| NEWT | Revenue | 2021–2025 | +80% to +172% | Total interest income | a lender |
| NPB | Revenue | 2023–2025 | -41% to -27% | Total interest income | a lender |
| SBFG | Revenue | 2023–2025 | -12% to -2% | Total interest income | a lender |
| SMBK | Revenue | 2017–2025 | -32% to +10% | Total interest income | a lender |
| SRBK | Revenue | 2022–2024 | -34% to -1% | Total interest income | a lender |
| TCBX | Revenue | 2019–2025 | -48% to -5% | Total interest income | a lender |
| USB | Revenue | 2020 | +1636% | Credit and debit card revenue | a lender |
| WTFC | Revenue | 2023–2025 | -30% to -21% | Total interest income | a lender |

## Differs by 0.5–10% (938)

Ours is close to the filing's figure but not equal to it.

Causes the rules recognised: a lender (643); the readers' line is the group's profit including minority holders; the site shows the shareholders' share (decided 2026-11-28) (142); ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline (104); between the group's profit and the common shareholders' line (68); ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline (27); ours is the filing's us-gaap:Revenues, not the readers' headline (23); ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline (12); ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline (9); ours is the filing's us-gaap:RevenuesNetOfInterestExpense, not the readers' headline (8); ours is the filing's ifrs-full:ProfitLossAttributableToOwnersOfParent, not the readers' headline (5); ours is the filing's us-gaap:SalesRevenueNet, not the readers' headline (5); another line of the filing (4); ours is the filing's us-gaap:SalesRevenueGoodsNet, not the readers' headline (3); ours is the filing's us-gaap:ProfitLoss, not the readers' headline (3); ours comes from 0001140361-20-027099, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (2); ours comes from 0001104659-26-130675, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (2); ours comes from 0000713676-20-000117, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (2); ours comes from 0000899051-19-000031, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001734342-19-000034, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours is the filing's ifrs-full:RevenueFromContractsWithCustomers, not the readers' headline (1); ours comes from 0001213900-21-034209, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0000790051-21-000226, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours is the filing's us-gaap:OperatingLeasesIncomeStatementLeaseRevenue, not the readers' headline (1); ours comes from 0001475260-21-000038, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001140361-26-002378, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0000895126-19-000146, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours is the filing's us-gaap:SalesRevenueServicesNet, not the readers' headline (1); ours comes from 0000891103-21-000033, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0000356309-21-000059, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001800227-21-000014, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0000093751-19-000390, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours comes from 0001423902-19-000046, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1).

| Company | Measure | Year | Ours | Filing | Gap | Readers | Line | Filing | Cause |
|---|---|---:|---:|---:|---:|---|---|---|---|
| JEF | Net income | 2024 | 740.4M | 669.3M | +10.6% | AB | Net earnings attributable to common shareholders | [10-K 2025-01-28](https://www.sec.gov/Archives/edgar/data/96223/000162828025002833/) |  |
| NTWK | Revenue | 2025 | 73.1M | 66.1M | +10.6% | BCD | Total net revenues | [10-K 2025-09-29](https://www.sec.gov/Archives/edgar/data/1039280/000149315225015950/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| EXE | Revenue | 2016 | 8.7bn | 7.9bn | +10.6% | ABCD | Total Revenues | [10-K 2017-03-03](https://www.sec.gov/Archives/edgar/data/895126/000089512617000068/) | ours comes from 0000895126-19-000146, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| MYND | Net income | 2018 | -1.6M | -1.8M | -9.4% | AB | Net income (loss) attributable to ordinary shareholders of RYB Education, Inc. | [20-F 2019-04-26](https://www.sec.gov/Archives/edgar/data/1708441/000110465919023854/) |  |
| CLF | Revenue | 2016 | 1.9bn | 2.1bn | -9.3% | ABCD | TOTAL REVENUES | [10-K 2017-02-09](https://www.sec.gov/Archives/edgar/data/764065/000076406517000021/) | ours is the filing's us-gaap:SalesRevenueGoodsNet, not the readers' headline |
| NEE | Revenue | 2021 | 18.8bn | 17.1bn | +10.1% | BD | OPERATING REVENUES | [10-K 2022-02-18](https://www.sec.gov/Archives/edgar/data/753308/000075330822000014/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| NEE | Revenue | 2022 | 23.0bn | 21.0bn | +9.8% | BD | OPERATING REVENUES | [10-K 2023-02-17](https://www.sec.gov/Archives/edgar/data/753308/000075330823000019/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| CNNE | Revenue | 2018 | 1.3bn | 1.2bn | +9.6% | BCD | Total operating revenues | [10-K 2019-03-18](https://www.sec.gov/Archives/edgar/data/1704720/000170472019000012/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| ACB | Revenue | 2019 | 271.1M | 247.9M | +9.3% | ACD | ifrs-full:Revenue | [40-F 2019-09-11](https://www.sec.gov/Archives/edgar/data/1683541/000168354119000008/) |  |
| CVE | Net income | 2018 | -2.9bn | -2.7bn | +9.3% | ABCD | Net Earnings (Loss) | [40-F 2019-02-13](https://www.sec.gov/Archives/edgar/data/1475260/000156459019002871/) | ours comes from 0001475260-21-000038, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| CSL | Revenue | 2018 | 4.1bn | 4.5bn | -8.3% | ABCD | Revenues | [10-K 2019-02-14](https://www.sec.gov/Archives/edgar/data/790051/000079005119000070/) | ours comes from 0000790051-21-000226, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| ACB | Revenue | 2025 | 343.3M | 374.2M | -8.3% | BCD | Revenue | [40-F 2025-06-18](https://www.sec.gov/Archives/edgar/data/1683541/000168354125000008/) | ours is the filing's ifrs-full:RevenueFromContractsWithCustomers, not the readers' headline |
| DDC | Net income | 2024 | -23.3M | -21.5M | +8.4% | BD | Net loss attributable to ordinary shareholders | [20-F 2025-05-15](https://www.sec.gov/Archives/edgar/data/1808110/000121390025043916/) |  |
| CNTM | Revenue | 2025 | 33.1M | 35.8M | -7.7% | ABCD | Revenues | [10-K 2026-04-16](https://www.sec.gov/Archives/edgar/data/1895249/000110465926044467/) | ours comes from 0001104659-26-130675, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| HE | Revenue | 2022 | 3.5bn | 3.7bn | -7.4% | ABCD | Total revenues | [10-K 2023-02-27](https://www.sec.gov/Archives/edgar/data/354707/000035470723000032/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| GE | Revenue | 2017 | 113.2bn | 122.1bn | -7.3% | ABCD | Total revenues and other income | [10-K 2018-02-23](https://www.sec.gov/Archives/edgar/data/40545/000004054518000014/) | ours is the filing's us-gaap:SalesRevenueNet, not the readers' headline |
| IDR | Revenue | 2019 | 5.7M | 6.1M | -7.3% | ABD | Revenue-gold sales | [10-K 2020-03-23](https://www.sec.gov/Archives/edgar/data/1030192/000105291820000059/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| HBM | Revenue | 2017 | 1.5bn | 1.4bn | +7.8% | ABCD | Revenue | [40-F 2018-03-30](https://www.sec.gov/Archives/edgar/data/1322422/000106299318001423/) |  |
| WES | Revenue | 2016 | 1.9bn | 1.8bn | +7.6% | ABCD | Total revenues and other | [10-K 2017-02-23](https://www.sec.gov/Archives/edgar/data/1423902/000142390217000012/) | ours comes from 0001423902-19-000046, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| CNTM | Revenue | 2024 | 21.1M | 22.7M | -6.9% | ABCD | Revenues | [10-K 2025-08-04](https://www.sec.gov/Archives/edgar/data/1895249/000155837025010044/) | ours comes from 0001104659-26-130675, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| SMA | Net income | 2019 | -23.1M | -24.8M | -6.7% | AB | Net loss attributable to SmartStop Self Storage REIT, Inc. common stockholders | [10-K 2020-03-27](https://www.sec.gov/Archives/edgar/data/1585389/000156459020013638/) |  |
| MRKR | Revenue | 2020 | 500,000 | 466,785 | +7.1% | ABCD | Total revenues | [10-K 2021-03-09](https://www.sec.gov/Archives/edgar/data/1094038/000110465921033855/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| GE | Revenue | 2018 | 113.5bn | 121.6bn | -6.6% | ABCD | Total revenues (Note 9) | [10-K 2019-02-26](https://www.sec.gov/Archives/edgar/data/40545/000004054519000014/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| VOYA | Revenue | 2017 | 8.0bn | 8.6bn | -6.6% | ABCD | Total revenues | [10-K 2018-02-23](https://www.sec.gov/Archives/edgar/data/1535929/000153592918000006/) | ours is the filing's us-gaap:SalesRevenueNet, not the readers' headline |
| RSRV | Revenue | 2023 | 12.5M | 13.4M | -6.6% | BD | Total Operating Revenues | [10-K 2024-03-28](https://www.sec.gov/Archives/edgar/data/83350/000008335024000005/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| PPLI | Revenue | 2018 | 2.4bn | 2.5bn | -6.3% | ABCD | Revenue | [10-K 2021-02-17](https://www.sec.gov/Archives/edgar/data/1800227/000180022721000004/) | ours comes from 0001800227-21-000014, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| FCUV | Revenue | 2023 | 986,655 | 1.1M | -6.2% | ABCD | Total Revenue | [10-K 2024-04-01](https://www.sec.gov/Archives/edgar/data/1590418/000168316824001995/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| CDR-PB | Revenue | 2020 | 127.2M | 135.5M | -6.2% | ABCD | Total revenues | [10-K 2021-02-11](https://www.sec.gov/Archives/edgar/data/761648/000156459021005533/) | ours is the filing's us-gaap:OperatingLeasesIncomeStatementLeaseRevenue, not the readers' headline |
| MUR | Revenue | 2017 | 2.1bn | 2.2bn | -5.7% | ABCD | Total revenues | [10-K 2018-02-26](https://www.sec.gov/Archives/edgar/data/717423/000071742318000011/) | ours is the filing's us-gaap:SalesRevenueNet, not the readers' headline |
| MYND | Net income | 2019 | -2.6M | -2.4M | +5.9% | AB | Net income (loss) attributable to ordinary shareholders of RYB Education, Inc. | [20-F 2020-04-30](https://www.sec.gov/Archives/edgar/data/1708441/000110465920053868/) |  |
| JEF | Net income | 2023 | 277.7M | 262.4M | +5.8% | BCD | Net earnings | [10-K 2024-01-26](https://www.sec.gov/Archives/edgar/data/96223/000009622324000006/) |  |
| RSRV | Revenue | 2024 | 15.1M | 16.0M | -5.4% | BD | Total Operating Revenues | [10-K 2025-03-31](https://www.sec.gov/Archives/edgar/data/83350/000008335025000004/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| STSR | Net income | 2017 | -5.9M | -6.2M | -4.9% | AB | Net loss attributable to Strategic Student & Senior Housing Trust, Inc. common stockholders | [10-K 2020-03-20](https://www.sec.gov/Archives/edgar/data/1698538/000156459020012027/) |  |
| NTWK | Revenue | 2024 | 64.5M | 61.4M | +5.0% | ABCD | Total net revenues | [10-K 2024-09-30](https://www.sec.gov/Archives/edgar/data/1039280/000149315224038751/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| STCB | Revenue | 2016 | 426,154 | 445,965 | -4.4% | BCD | Revenues | [10-K 2017-03-31](https://www.sec.gov/Archives/edgar/data/1539850/000109181817000059/) | ours is the filing's us-gaap:SalesRevenueGoodsNet, not the readers' headline |
| IHT | Revenue | 2021 | 6.7M | 6.4M | +4.5% | ABCD | TOTAL REVENUE | [10-K 2022-05-27](https://www.sec.gov/Archives/edgar/data/82473/000149315222015364/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| SO | Net income | 2021 | 2.4bn | 2.3bn | +4.3% | BCD | Net Income (Loss) | [10-K 2022-02-17](https://www.sec.gov/Archives/edgar/data/92122/000009212222000003/) |  |
| PLXS | Revenue | 2019 | 3.3bn | 3.2bn | +4.2% | BCD | Net sales | [10-K 2019-11-15](https://www.sec.gov/Archives/edgar/data/785786/000078578619000059/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| BGC | Net income | 2020 | 50.9M | 48.9M | +4.1% | ABCD | Net income (loss) available to common stockholders | [10-K 2021-03-01](https://www.sec.gov/Archives/edgar/data/1094831/000156459021009638/) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| SHO | Net income | 2021 | 34.3M | 33.0M | +3.9% | BCD | NET INCOME (LOSS) | [10-K 2022-02-23](https://www.sec.gov/Archives/edgar/data/1295810/000155837022001708/) |  |
| ALL | Net income | 2016 | 1.8bn | 1.9bn | -3.7% | ABCD | Net income | [10-K 2017-02-17](https://www.sec.gov/Archives/edgar/data/899051/000089905117000005/) | ours comes from 0000899051-19-000031, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| MAMA | Revenue | 2021 | 48.8M | 47.1M | +3.6% | ABCD | Sales-net of slotting fees and discounts | [10-K 2022-05-27](https://www.sec.gov/Archives/edgar/data/1520358/000149315222015305/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| PLXS | Revenue | 2021 | 3.5bn | 3.4bn | +3.3% | BCD | Net sales | [10-K 2021-11-19](https://www.sec.gov/Archives/edgar/data/785786/000078578621000082/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| PLXS | Revenue | 2020 | 3.5bn | 3.4bn | +3.3% | BCD | Net sales | [10-K 2020-11-20](https://www.sec.gov/Archives/edgar/data/785786/000078578620000102/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| SO | Net income | 2022 | 3.5bn | 3.4bn | +3.1% | BCD | Net Income | [10-K 2023-02-16](https://www.sec.gov/Archives/edgar/data/92122/000009212223000012/) | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| PLXS | Revenue | 2022 | 3.9bn | 3.8bn | +3.1% | BCD | Net sales | [10-K 2022-11-18](https://www.sec.gov/Archives/edgar/data/785786/000078578622000085/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| SON | Revenue | 2017 | 5.2bn | 5.0bn | +3.0% | BCD | Net Sales | [10-K 2018-02-28](https://www.sec.gov/Archives/edgar/data/91767/000119312518063468/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| BHM | Net income | 2023 | -4.4M | -4.5M | -2.9% | AB | Net loss attributable to common stockholders | [10-K 2024-03-12](https://www.sec.gov/Archives/edgar/data/1903382/000141057824000183/) |  |
| AAMI | Revenue | 2020 | 697.9M | 718.5M | -2.9% | ABCD | Total revenue | [10-K 2021-03-01](https://www.sec.gov/Archives/edgar/data/1748824/000174882421000012/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| SXT | Revenue | 2016 | 1.4bn | 1.4bn | +2.7% | ABCD | Revenue | [10-K 2017-02-23](https://www.sec.gov/Archives/edgar/data/310142/000114036117008738/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| EXC | Net income | 2017 | 3.9bn | 3.8bn | +2.6% | AB | Net income attributable to common shareholders | [10-K 2018-02-09](https://www.sec.gov/Archives/edgar/data/1109357/000162828018001324/) | ours is the filing's us-gaap:ProfitLoss, not the readers' headline |
| SON | Revenue | 2018 | 5.5bn | 5.4bn | +2.6% | BCD | Net sales | [10-K 2019-02-28](https://www.sec.gov/Archives/edgar/data/91767/000009176719000015/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| HE | Net income | 2025 | 126.3M | 123.1M | +2.6% | BCD | Net income (loss) for common stock | [10-K 2026-02-27](https://www.sec.gov/Archives/edgar/data/354707/000035470726000008/) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| PLUS | Revenue | 2023 | 2.0bn | 2.1bn | -2.5% | ABCD | Total | [10-K 2023-05-25](https://www.sec.gov/Archives/edgar/data/1022408/000114036123026454/) | ours comes from 0001140361-26-002378, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| POWW | Net income | 2025 | -130.8M | -133.9M | -2.3% | BD | Net loss attributable to common stock shareholders | [10-K 2025-06-16](https://www.sec.gov/Archives/edgar/data/1015383/000095017025086893/) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| SON | Revenue | 2019 | 5.5bn | 5.4bn | +2.4% | BCD | Net sales | [10-K 2020-02-28](https://www.sec.gov/Archives/edgar/data/91767/000009176720000033/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| SON | Revenue | 2021 | 5.7bn | 5.6bn | +2.3% | BCD | Net sales | [10-K 2022-02-28](https://www.sec.gov/Archives/edgar/data/91767/000009176722000014/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| SON | Revenue | 2016 | 4.9bn | 4.8bn | +2.3% | BCD | Net Sales | [10-K 2017-03-01](https://www.sec.gov/Archives/edgar/data/91767/000119312517064495/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| ASTC | Revenue | 2024 | 1.7M | 1.7M | +2.2% | BCD | Revenue | [10-K 2024-09-20](https://www.sec.gov/Archives/edgar/data/1001907/000143774924029650/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| SON | Revenue | 2020 | 5.3bn | 5.2bn | +2.1% | BCD | Net sales | [10-K 2021-02-26](https://www.sec.gov/Archives/edgar/data/91767/000009176721000011/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| ACR | Net income | 2022 | 10.6M | 10.4M | +1.9% | ABCD | NET INCOME (LOSS) | [10-K 2023-03-07](https://www.sec.gov/Archives/edgar/data/1332551/000095017023006479/) |  |
| HUN | Revenue | 2017 | 8.2bn | 8.4bn | -1.8% | ABCD | Total revenues | [10-K 2018-02-23](https://www.sec.gov/Archives/edgar/data/1307954/000155837018001028/) | ours is the filing's us-gaap:SalesRevenueNet, not the readers' headline |
| UFPI | Revenue | 2016 | 3.3bn | 3.2bn | +1.8% | ABCD | NET SALES | [10-K 2017-03-01](https://www.sec.gov/Archives/edgar/data/912767/000091276717000007/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| UFPI | Revenue | 2017 | 4.0bn | 3.9bn | +1.6% | ABCD | NET SALES | [10-K 2018-02-28](https://www.sec.gov/Archives/edgar/data/912767/000155837018001251/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| AAMI | Revenue | 2019 | 807.0M | 819.5M | -1.5% | ABCD | Total revenue | [10-K 2020-03-02](https://www.sec.gov/Archives/edgar/data/1748824/000174882420000008/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| EP | Revenue | 2021 | 27.5M | 27.9M | -1.4% | ABCD | Total Revenue | [10-K 2022-03-31](https://www.sec.gov/Archives/edgar/data/887396/000175392622000383/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| FNF | Revenue | 2016 | 9.4bn | 9.6bn | -1.3% | ABCD | Total revenues | [10-K 2017-02-27](https://www.sec.gov/Archives/edgar/data/1331875/000133187517000031/) | ours is the filing's us-gaap:SalesRevenueServicesNet, not the readers' headline |
| MKZR | Net income | 2022 | 4.6M | 4.5M | +1.3% | AB | Net income attributable to common stockholders | [10-K 2022-09-28](https://www.sec.gov/Archives/edgar/data/1550913/000114036122034979/) |  |
| NJR | Net income | 2018 | 231.0M | 233.4M | -1.0% | ABCD | NET INCOME | [10-K 2018-11-20](https://www.sec.gov/Archives/edgar/data/356309/000035630918000139/) | ours comes from 0000356309-21-000059, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| SO | Net income | 2020 | 3.1bn | 3.1bn | +1.0% | BCD | Net Income | [10-K 2021-02-18](https://www.sec.gov/Archives/edgar/data/92122/000009212221000006/) | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| AGEN | Net income | 2021 | -23.9M | -24.1M | -0.9% | AB | Net loss attributable to Agenus Inc. common stockholders | [10-K 2022-03-01](https://www.sec.gov/Archives/edgar/data/1098972/000156459022007867/) |  |
| ETR | Net income | 2025 | 1.8bn | 1.8bn | +0.9% | AB | Net Income (Loss) Available to Common Stockholders, Basic, Total | [10-K 2026-02-19](https://www.sec.gov/Archives/edgar/data/65984/000006598426000174/) | ours is the filing's us-gaap:ProfitLoss, not the readers' headline |
| LITS | Net income | 2022 | -54.0M | -54.5M | -0.8% | ABCD | Net loss | [10-K 2022-09-08](https://www.sec.gov/Archives/edgar/data/1262104/000095017022018236/) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| LITS | Net income | 2021 | -41.0M | -41.3M | -0.8% | ABCD | Net loss | [10-K/A 2022-05-23](https://www.sec.gov/Archives/edgar/data/1262104/000095017022010487/) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| TRMB | Revenue | 2018 | 3.1bn | 3.1bn | +0.8% | ABCD | Revenue | [10-K 2019-02-22](https://www.sec.gov/Archives/edgar/data/864749/000086474919000006/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| AERA | Net income | 2021 | -3.6M | -3.6M | -0.7% | ABCD | NET LOSS | [10-K 2022-01-12](https://www.sec.gov/Archives/edgar/data/1605331/000166357722000024/) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| VAI | Revenue | 2020 | 15.8M | 15.7M | +0.7% | BCD | Revenues | [10-K 2020-07-09](https://www.sec.gov/Archives/edgar/data/1711012/000110465920082265/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| KOS | Revenue | 2022 | 2.3bn | 2.2bn | +0.6% | ACD | us-gaap:Revenues | [10-K 2023-02-28](https://www.sec.gov/Archives/edgar/data/1509991/000150999123000021/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| VFC | Revenue | 2017 | 11.7bn | 11.8bn | -0.6% | ABCD | Total revenues | [10-K 2018-02-28](https://www.sec.gov/Archives/edgar/data/103379/000010337918000003/) | ours is the filing's us-gaap:SalesRevenueNet, not the readers' headline |
| CHMI | Revenue | 2017 | 57.1M | 56.8M | +0.6% | ABCD | Total Income (Loss) | [10-K 2020-02-27](https://www.sec.gov/Archives/edgar/data/1571776/000114036120004262/) | ours comes from 0001140361-20-027099, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| OTTR | Revenue | 2022 | 1.5bn | 1.5bn | +0.6% | BCD | Total Operating Revenues | [10-K 2023-02-15](https://www.sec.gov/Archives/edgar/data/1466593/000146659323000053/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| EIX | Net income | 2016 | 1.4bn | 1.4bn | +0.6% | BCD | Net income | [10-K 2017-02-21](https://www.sec.gov/Archives/edgar/data/827052/000082705217000033/) |  |
| MUR | Revenue | 2016 | 1.9bn | 1.9bn | -0.6% | ABCD | Total revenues | [10-K 2017-02-24](https://www.sec.gov/Archives/edgar/data/717423/000071742317000005/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| ETR | Net income | 2024 | 1.1bn | 1.1bn | +0.5% | AB | Net Income (Loss) Available to Common Stockholders, Basic, Total | [10-K 2025-02-18](https://www.sec.gov/Archives/edgar/data/65984/000006598425000012/) | ours is the filing's us-gaap:ProfitLoss, not the readers' headline |
| CLPR | Net income | 2016 | -3.7M | -3.8M | -0.5% | AB | Net loss attributable to common stockholders | [10-K 2019-03-07](https://www.sec.gov/Archives/edgar/data/1649096/000143774919004331/) |  |

By design (853): the gap is one of our own decisions about how the figure is shown. One line per company.

| Company | Measure | Years | Gap | Line | Cause |
|---|---|---|---|---|---|
| ABCB | Revenue | 2019 | +11% | Total interest income | a lender |
| ABR | Net income | 2018–2021 | +5% to +7% | Net income attributable to common stockholders | between the group's profit and the common shareholders' line |
| ACB | Net income | 2019–2020 | -1% to +1% | Aurora Cannabis Inc. | ours is the filing's ifrs-full:ProfitLossAttributableToOwnersOfParent, not the readers' headline |
| ACNB | Revenue | 2020, 2023–2025 | -7% to +10% | Total Interest and Dividend Income | a lender |
| AEP | Net income | 2016–2017, 2025 | -3% to -1% | NET INCOME (LOSS) | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| AIV | Net income | 2023–2025 | -8% to +8% | Net income (loss) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| AKR | Net income | 2017 | -4% | Net income | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| ALRS | Revenue | 2023 | +2% | Total interest income | a lender |
| AM | Net income | 2018 | -8% | Net income and comprehensive income | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| AMAL | Revenue | 2018–2019, 2022 | +2% to +9% | Total interest and dividend income | a lender |
| AMTB | Revenue | 2016–2017, 2020, 2022 | -1% to +6% | Total interest income | a lender |
| AR | Net income | 2020, 2022, 2025 | -8% to +1% | Net loss and comprehensive loss including noncontrolling interests | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| ASB | Revenue | 2018–2019, 2022 | +4% to +8% | Total interest income | ours is the filing's us-gaap:Revenues, not the readers' headline |
| ATLC | Revenue | 2020–2023 | -9% to -7% | Total revenue | a lender |
| ATLO | Revenue | 2016–2022 | -4% to +10% | Total interest and dividend income | a lender |
| AUB | Revenue | 2016–2017, 2019–2020, 2022 | -4% to +10% | Total interest and dividend income | a lender |
| AUBN | Revenue | 2016 | -3% | Total interest income | a lender |
| AUC | Net income | 2021 | -5% | Net income (loss) | the readers' line is the group's profit including minority holders; the site shows the shareholders' share (decided 2026-11-28) |
| AX | Revenue | 2017–2018, 2020–2022 | -8% to +9% | Total interest and dividend income | a lender |
| BANC | Revenue | 2016 | +11% | Total interest and dividend income | a lender |
| BANF | Revenue | 2023, 2025 | -9% to -2% | Total interest income | a lender |
| BBT | Revenue | 2023 | -10% | Total net revenue | a lender |
| BCAL | Revenue | 2022 | -2% | Total interest and dividend income | a lender |
| BCBP | Revenue | 2021 | -6% | Total interest and dividend income | a lender |
| BCML | Revenue | 2016–2019, 2021–2022 | -6% to +4% | Total interest and dividend income | a lender |
| BFC | Revenue | 2016–2020, 2022–2023 | -8% to +7% | Total interest income | a lender |
| BGC | Revenue | 2016–2017 | -2% to +10% | Total revenues | a lender |
| BHB | Revenue | 2017–2018 | -7% to +2% | Total interest and dividend income | a lender |
| BKU | Revenue | 2016 | -8% | Total interest income | a lender |
| BLDP | Net income | 2016 | -3% | Net loss | ours is the filing's ifrs-full:ProfitLossAttributableToOwnersOfParent, not the readers' headline |
| BMRC | Revenue | 2016–2022 | +4% to +9% | Total interest income | a lender |
| BOTJ | Revenue | 2017 | +7% | Total interest income | a lender |
| BPOP | Revenue | 2016, 2019 | +5% to +9% | Total interest income | a lender |
| BPRN | Revenue | 2021–2022 | -3% to -2% | TOTAL INTEREST AND DIVIDEND INCOME | a lender |
| BSBK | Revenue | 2021 | -5% | Total interest income | a lender |
| BSRR | Revenue | 2019, 2025 | -9% to +9% | Total interest income | a lender |
| BSVN | Revenue | 2016–2017, 2020–2022 | -8% to -1% | Total interest income | a lender |
| BUSE | Revenue | 2023 | -8% | us-gaap:InterestAndDividendIncomeOperating | ours is the filing's us-gaap:Revenues, not the readers' headline |
| BXMT | Revenue | 2022 | -6% | Interest and related income | a lender |
| BY | Revenue | 2018–2019 | +3% to +10% | Total interest and dividend income | a lender |
| CAC | Revenue | 2018–2019, 2022 | +1% to +9% | Total interest income | a lender |
| CARE | Revenue | 2022 | +1% | Total Interest Income | a lender |
| CARV | Revenue | 2016–2017, 2019–2021, 2023 | -9% to +9% | Total interest income | a lender |
| CASS | Revenue | 2016, 2020, 2022 | -1% to +1% | Total net revenue | a lender |
| CAT | Net income | 2017 | -1% | Profit (loss) of consolidated and affiliated companies | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| CATY | Revenue | 2021–2022 | -7% to -2% | Total interest and dividend income | a lender |
| CBAN | Revenue | 2016–2019, 2023 | -9% to +7% |  | a lender |
| CBFV | Revenue | 2018–2020, 2022–2023 | +1% to +11% | Noninterest income | a lender |
| CBNA | Revenue | 2023–2025 | -2% to +10% | Total interest and dividend income | a lender |
| CBNK | Revenue | 2018–2019, 2023, 2025 | -9% to +10% | Total interest income | a lender |
| CCB | Revenue | 2017–2020 | +3% to +4% | Total interest income | a lender |
| CCFN | Revenue | 2022 | +8% | TOTAL INTEREST AND DIVIDEND INCOME | a lender |
| CCNE | Revenue | 2016–2022 | -9% to +8% | Total interest and dividend income | a lender |
| CFBK | Revenue | 2019, 2021 | -5% to +3% | Total interest and dividend income | a lender |
| CHGA | Revenue | 2023 | +8% | RENTAL REVENUE | ours is the filing's us-gaap:RevenuesNetOfInterestExpense, not the readers' headline |
| CHMI | Net income | 2017, 2020–2025 | -5% to -2% | Net Income (Loss) | the readers' line is the group's profit including minority holders; the site shows the shareholders' share (decided 2026-11-28) |
| CI | Net income | 2016, 2021–2022 | -1% to +1% | Net income | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| CIVB | Revenue | 2019 | +10% | Total interest and dividend income | a lender |
| CLBK | Revenue | 2021–2022 | -4% to +1% | Total interest income | a lender |
| CLST | Revenue | 2020, 2022–2023 | -9% to +6% | Total interest income | a lender |
| CMI | Net income | 2022, 2024–2025 | -4% to -1% | CONSOLIDATED NET INCOME | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| CMTG | Net income | 2019–2021 | -6% to -5% | Net income | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| CMTV | Revenue | 2017–2022 | -1% to +10% | Total interest income | a lender |
| CNOB | Revenue | 2021 | -8% | Total interest income | a lender |
| COFS | Revenue | 2022 | +8% | Total interest income | a lender |
| CPBI | Revenue | 2023 | -3% | Total interest and dividend income | a lender |
| CPF | Revenue | 2023, 2025 | -9% to -7% | Total interest income | a lender |
| CSBB | Revenue | 2017–2019, 2023 | -7% to +9% | Total interest and dividend income | a lender |
| CTXR | Net income | 2024–2025 | -6% to -1% | Net Loss | the readers' line is the group's profit including minority holders; the site shows the shareholders' share (decided 2026-11-28) |
| CUBI | Revenue | 2016 | -5% | us-gaap:InterestAndDividendIncomeOperating | a lender |
| CUZ | Net income | 2017–2019 | -2% to -1% | Net income | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| CVBF | Revenue | 2016, 2018–2023 | -10% to +10% | Total interest income | a lender |
| CWBC | Revenue | 2021–2022 | +2% to +10% | Total interest income | a lender |
| CZFS | Revenue | 2016–2017, 2021–2022 | -2% to +7% | TOTAL INTEREST AND DIVIDEND INCOME | a lender |
| CZWI | Revenue | 2016–2022 | -4% to +9% | Total interest and dividend income | a lender |
| DOW | Net income | 2018–2022, 2024–2025 | -7% to +7% | Net income (loss) | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| EBC | Revenue | 2022 | +7% | Total interest and dividend income | a lender |
| EBMT | Revenue | 2023 | -7% | Total interest and dividend income | a lender |
| ECHO | Net income | 2021–2024 | -4% to +4% | Net income (loss) | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| EFSC | Revenue | 2017–2020, 2022 | -6% to +6% | Total interest income | a lender |
| EFSI | Revenue | 2019 | +10% | Total interest and dividend income | a lender |
| EGBN | Revenue | 2017, 2020 | -6% to -3% | Total interest income | a lender |
| EMYB | Revenue | 2016–2017, 2020–2022 | -9% to -2% | Total Interest Income | a lender |
| EQBK | Revenue | 2016–2017, 2020, 2022 | -1% to +6% | Total interest and dividend income | a lender |
| ESQ | Revenue | 2024–2025 | +5% to +10% | Total interest income | a lender |
| ESRT | Net income | 2016–2019 | +1% to +4% | Net income attributable to common stockholders | between the group's profit and the common shareholders' line |
| ESS | Net income | 2019–2025 | -9% to -5% | Net income | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| EWBC | Revenue | 2016–2018, 2020, 2022 | -3% to +9% | Total interest and dividend income | a lender |
| FBIZ | Revenue | 2016–2020, 2022 | -9% to +10% | Total interest income | a lender |
| FBK | Revenue | 2022 | +9% | Total interest income | a lender |
| FBNC | Revenue | 2019 | +10% | Total interest income | a lender |
| FCF | Revenue | 2019, 2023 | -9% to +9% | Total interest income | a lender |
| FDBC | Revenue | 2019 | +7% | Total interest income | a lender |
| FFBC | Revenue | 2017–2019 | +1% to +8% | Total interest income | a lender |
| FFIN | Revenue | 2023 | -7% | Total interest income | a lender |
| FGBI | Revenue | 2016–2017, 2020 | -9% to -1% | Total Interest Income | a lender |
| FINW | Revenue | 2024 | +9% | Total interest income | a lender |
| FISI | Revenue | 2018–2019, 2022 | +1% to +9% | Total interest income | a lender |
| FKYS | Revenue | 2016–2022 | -9% to +7% | Total interest income | a lender |
| FLG | Revenue | 2023 | +5% | Total interest income | a lender |
| FMAO | Revenue | 2018–2020, 2022 | -4% to +9% | Total interest income | a lender |
| FMBM | Revenue | 2016, 2018–2019, 2022 | +6% to +9% | Total interest and dividend income | a lender |
| FMCB | Revenue | 2017–2023 | -9% to +10% | Total Interest Income | a lender |
| FMFG | Revenue | 2016–2018, 2020–2022 | -7% to +1% | Total interest income | a lender |
| FMNB | Revenue | 2019 | +8% | TOTAL INTEREST AND DIVIDEND INCOME | a lender |
| FNB | Revenue | 2018–2020 | -3% to +8% | Total Interest Income | a lender |
| FNLC | Revenue | 2016–2017, 2020 | -2% to +3% | Total interest and dividend income | a lender |
| FNRN | Revenue | 2019, 2022 | +10% to +11% | Total interest and dividend income | a lender |
| FNWB | Revenue | 2016–2019 | -9% to +4% | Total interest income | a lender |
| FNWD | Revenue | 2018–2019, 2022 | +3% to +10% | Total interest income | a lender |
| FOSL | Net income | 2016–2017, 2019, 2021–2022, 2024–2025 | -8% to +5% | Net income (loss) | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| FRME | Revenue | 2017–2020, 2022 | -5% to +11% | Total Interest Income | a lender |
| FRST | Revenue | 2020–2022 | -10% to -3% | Total interest and dividend income | a lender |
| FSBC | Revenue | 2021–2022 | -7% to +4% | Interest and dividend income | a lender |
| FSUN | Revenue | 2023 | -10% | Total interest income | a lender |
| FTS | Net income | 2016–2025 | -9% to +5% | Net earnings | the readers' line is the group's profit including minority holders; the site shows the shareholders' share (decided 2026-11-28) |
| FULT | Revenue | 2019 | +5% | Total Interest Income | a lender |
| FUNC | Revenue | 2019 | +9% | Total interest income | a lender |
| FUSB | Revenue | 2016–2021 | -3% to +10% | Total interest income | a lender |
| FVCB | Revenue | 2021 | -9% | Total interest and dividend income | a lender |
| GABC | Revenue | 2019, 2023 | -2% to +8% | TOTAL INTEREST INCOME | a lender |
| GBCI | Revenue | 2022 | +10% | Total interest income | a lender |
| GBFH | Revenue | 2025 | -10% | Total interest income | a lender |
| GCBC | Revenue | 2017–2019, 2021–2022 | +4% to +11% | Total interest income | a lender |
| GETYQ | Net income | 2023 | -1% | NET INCOME (LOSS) | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| GLBZ | Revenue | 2015–2023 | -5% to +5% | Total Interest Income | a lender |
| GOVB | Revenue | 2023–2025 | -8% to -5% | Total interest income | a lender |
| GPUS | Net income | 2023, 2025 | -10% to +1% | Net loss | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| GSBC | Revenue | 2016–2018, 2020–2022 | -3% to +9% | Interest and Dividend Income, Operating | a lender |
| HAFC | Revenue | 2016, 2021 | +8% to +9% | Total interest and dividend income | a lender |
| HBAN | Revenue | 2019 | +11% | Total interest income | a lender |
| HBCP | Revenue | 2016–2022 | -2% to +10% | Total interest income | a lender |
| HBNC | Revenue | 2018–2020, 2022 | -2% to +10% | Total interest income | a lender |
| HBT | Revenue | 2023, 2025 | -7% to -1% | Total interest and dividend income | a lender |
| HFBL | Revenue | 2017–2018, 2020–2022 | -6% to +11% | Total Interest Income | a lender |
| HFWA | Revenue | 2018–2019, 2022 | +7% to +10% | Total interest income | a lender |
| HITI | Net income | 2020 | +10% | Net loss | ours is the filing's ifrs-full:ProfitLossAttributableToOwnersOfParent, not the readers' headline |
| HNVR | Revenue | 2021–2022 | -7% to +2% | Total interest income | a lender |
| HOMB | Revenue | 2017–2020, 2022 | -8% to +7% | Total interest income | a lender |
| HOPE | Revenue | 2016–2017, 2021 | -4% to -2% | Total interest income | a lender |
| HRNNF | Net income | 2022–2025 | -1% to -1% | Net income | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| HTB | Revenue | 2016–2020 | -5% to +9% | Total interest and dividend income | a lender |
| HWBK | Revenue | 2016–2020, 2022 | -10% to +8% | Total interest income | a lender |
| HWC | Revenue | 2018–2019, 2025 | -6% to +10% | Total interest income | a lender |
| IBOC | Revenue | 2023–2025 | -5% to +4% | Total interest income | a lender |
| IE | Net income | 2022 | -6% | Net loss | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| IEP | Revenue | 2016 | -5% | Total Revenues | ours is the filing's us-gaap:SalesRevenueGoodsNet, not the readers' headline |
| IFF | Net income | 2019–2021, 2024–2025 | -3% to +6% | Net income | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| III | Net income | 2016 | +2% | Net (loss) income | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| INBK | Revenue | 2016 | -9% | Total interest income | a lender |
| INDB | Revenue | 2023 | -8% | Total interest and dividend income | a lender |
| IOSP | Net income | 2024 | -7% | Net income | the readers' line is the group's profit including minority holders; the site shows the shareholders' share (decided 2026-11-28) |
| IRT | Net income | 2016 | +3% | Net income (loss): | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| ISBA | Revenue | 2017–2018, 2020–2021, 2023 | -10% to +11% | Total interest income | a lender |
| ISTR | Revenue | 2016 | -7% | Total interest income | a lender |
| JMSB | Revenue | 2021 | -9% | Total interest and dividend income | a lender |
| JUVF | Revenue | 2018, 2020–2022 | +5% to +8% | Total interest income | a lender |
| KARX | Net income | 2022 | -2% | Net loss | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| KFFB | Revenue | 2016–2017 | -10% to -8% | Total interest income | a lender |
| KRC | Net income | 2020–2021, 2024–2025 | -10% to -5% | NET INCOME | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| KRP | Net income | 2018, 2025 | -9% to -4% | Net (loss) income before Series A preferred unit distribution and accretion | the readers' line is the group's profit including minority holders; the site shows the shareholders' share (decided 2026-11-28) |
| KWY | Net income | 2024–2025 | -10% to -2% | Net (loss) income attributable to common shareholders | between the group's profit and the common shareholders' line |
| LCNB | Revenue | 2018–2019, 2023 | -10% to +8% | TOTAL INTEREST INCOME | a lender |
| LKFN | Revenue | 2016–2020, 2022 | -7% to +9% | Total interest income | a lender |
| MBBC | Revenue | 2020, 2022 | -6% to +2% | Total interest income | a lender |
| MBIN | Revenue | 2018, 2022 | -8% to -1% | Total interest income | a lender |
| MBWM | Revenue | 2016–2019, 2022 | -4% to +7% | Total interest income | a lender |
| MCB | Revenue | 2016–2018 | -2% to +4% | Total interest income | a lender |
| MCHB | Revenue | 2017, 2019, 2022 | -9% to -5% | Total interest income | a lender |
| MGYR | Revenue | 2015–2017, 2021–2022 | -8% to +2% | Total interest and dividend income | a lender |
| MKZR | Net income | 2024–2026 | -9% to -5% | Net loss attributable to common stockholders | between the group's profit and the common shareholders' line |
| MOB | Net income | 2022 | -2% | Net loss for the year attributable to the owners of Mobilicom Limited | ours is the filing's ifrs-full:ProfitLossAttributableToOwnersOfParent, not the readers' headline |
| MPB | Revenue | 2016–2018, 2020–2022 | -8% to +5% | Total Interest Income | a lender |
| MPLX | Net income | 2024–2025 | -1% to -1% | Net income | the readers' line is the group's profit including minority holders; the site shows the shareholders' share (decided 2026-11-28) |
| MSBB | Revenue | 2023 | +1% | Total interest income | a lender |
| MTCH | Net income | 2018 | +2% | Net earnings (loss) attributable to IAC shareholders | between the group's profit and the common shareholders' line |
| MVBF | Revenue | 2022, 2025 | -4% to +11% | Total interest income | a lender |
| MVBF | Net income | 2024 | -1% | Net income | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| MYFW | Revenue | 2017, 2022 | +1% to +11% | us-gaap:Revenues | a lender |
| NBBK | Revenue | 2022 | -5% | Total interest and dividend income | a lender |
| NBTB | Revenue | 2024–2025 | -6% to -2% | Total interest, fee and dividend income | a lender |
| NECB | Revenue | 2021–2022 | -9% to -6% | Total Interest Income | a lender |
| NFE | Net income | 2024 | -7% | Net (loss) income attributable to Class A common stock | between the group's profit and the common shareholders' line |
| NIC | Revenue | 2022 | +9% | Total interest income | a lender |
| NICE | Net income | 2023–2024 | -1% to -1% | Net income | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| NLCP | Net income | 2021 | +1% | NET INCOME (LOSS) ATTRIBUTABLE TO COMMON STOCKHOLDERS | between the group's profit and the common shareholders' line |
| NRIM | Revenue | 2023 | -2% | us-gaap:InterestAndDividendIncomeOperating | ours is the filing's us-gaap:RevenuesNetOfInterestExpense, not the readers' headline |
| NWBI | Revenue | 2019, 2023 | -7% to +10% | Total interest income | a lender |
| NWFL | Revenue | 2016–2017 | +5% to +7% | Total Interest Income | a lender |
| OBT | Revenue | 2022, 2025 | -6% to +7% | TOTAL INTEREST INCOME | a lender |
| OHI | Net income | 2018–2022 | -4% to -3% | Net income | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| ONDS | Net income | 2025 | -1% | Net loss | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| OPHC | Revenue | 2021–2022 | -5% to +8% | Total interest income | a lender |
| ORRF | Revenue | 2019 | +5% | Total interest income | a lender |
| OSBC | Revenue | 2023–2025 | -4% to -2% | Total interest and dividend income | a lender |
| OVBC | Revenue | 2018–2019, 2023 | -5% to +7% |  | a lender |
| OVLY | Revenue | 2018–2025 | -8% to +9% | Total interest income | a lender |
| OXY | Net income | 2024–2025 | -2% to -1% | NET INCOME | the readers' line is the group's profit including minority holders; the site shows the shareholders' share (decided 2026-11-28) |
| PB | Revenue | 2017–2022 | -2% to +8% | Total interest income | a lender |
| PBFS | Revenue | 2024 | -6% | Total interest and dividend income | a lender |
| PBHC | Revenue | 2016–2017 | -7% to +2% | Total interest income | a lender |
| PDLB | Revenue | 2020 | +4% | Total interest and dividend income | a lender |
| PEBK | Revenue | 2023–2025 | +1% to +8% | Total interest income | a lender |
| PEBO | Revenue | 2016–2017, 2023 | -9% to -3% | Total interest income | a lender |
| PED | Revenue | 2022 | +2% | Oil and gas sales | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| PFIS | Revenue | 2019–2020, 2022 | -3% to +2% | us-gaap:InterestAndDividendIncomeOperating | a lender |
| PFS | Revenue | 2016–2017, 2019–2020, 2022 | -3% to +8% | Total interest income | a lender |
| PFSB | Revenue | 2022 | -3% | us-gaap:InterestAndDividendIncomeOperating | a lender |
| PKBK | Revenue | 2016, 2021–2022 | -7% to +8% | Total interest income | a lender |
| PNBK | Revenue | 2016 | -6% | Total interest and dividend income | a lender |
| PNC | Revenue | 2017 | -7% | Total revenue | a lender |
| PNC | Net income | 2016–2025 | -2% to +5% | Net income attributable to common shareholders | the readers' line is the group's profit including minority holders; the site shows the shareholders' share (decided 2026-11-28) |
| PRK | Revenue | 2019, 2023, 2025 | -1% to +10% | Interest and Dividend Income, Operating, Total | a lender |
| PROV | Revenue | 2020, 2022 | -4% to +5% | Total interest income | a lender |
| Q | Net income | 2023–2025 | -5% to -4% | Net income | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| QCRH | Revenue | 2016, 2021 | -9% to -7% | us-gaap:Revenues | a lender |
| QNBC | Revenue | 2016–2022 | -8% to +11% | Total interest income | a lender |
| QNTO | Revenue | 2017–2020 | -3% to +7% | us-gaap:InterestAndDividendIncomeOperating | a lender |
| QSR | Net income | 2017 | +3% | Net income attributable to common shareholders | between the group's profit and the common shareholders' line |
| RBB | Revenue | 2016–2017, 2021 | -4% to -1% | Total interest income | a lender |
| RBCAA | Revenue | 2023, 2025 | -5% to +1% | Total interest income | ours is the filing's us-gaap:Revenues, not the readers' headline |
| RC | Revenue | 2016, 2019 | +6% to +10% | Total interest income | a lender |
| RC | Net income | 2021–2025 | -3% to +5% | Net income attributable to Ready Capital Corporation | between the group's profit and the common shareholders' line |
| RF | Revenue | 2023, 2025 | +6% to +10% | Total interest income | a lender |
| RILY | Net income | 2018 | +5% | Net income attributable to B. Riley Financial, Inc. | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| RITM | Net income | 2019–2022 | -4% to +10% | Net income (loss) attributable to common stockholders | between the group's profit and the common shareholders' line |
| RJF | Revenue | 2017–2020, 2026 | -10% to -2% | Total revenues | ours is the filing's us-gaap:RevenuesNetOfInterestExpense, not the readers' headline |
| RMBI | Revenue | 2018, 2020–2021 | -10% to -5% | Total interest income | a lender |
| RRBI | Revenue | 2018–2019, 2023 | -9% to +10% | Total Interest and Dividend Income | a lender |
| RS | Net income | 2016–2020 | -2% to -1% | Net income | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| RWT | Revenue | 2017, 2021 | -8% to -6% | Total interest income | a lender |
| SBCF | Revenue | 2018–2019 | +4% to +8% | Total Interest Income | a lender |
| SBMW | Revenue | 2024–2025 | -9% to -8% | Total interest income | a lender |
| SBSI | Revenue | 2016–2018, 2020–2021 | -7% to +11% | Total interest income | a lender |
| SCCO | Net income | 2017 | -1% | Net income | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| SEB | Net income | 2016, 2024–2025 | -2% to -1% | Net earnings | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| SFBC | Revenue | 2016–2018, 2021 | -3% to +10% | Total interest income | a lender |
| SFBS | Revenue | 2016–2017, 2020, 2022 | -10% to -4% | Total interest income | a lender |
| SFDL | Revenue | 2019, 2022 | +2% to +11% | us-gaap:InterestAndDividendIncomeOperating | a lender |
| SFNC | Revenue | 2018–2019, 2022 | +2% to +3% | TOTAL INTEREST INCOME | a lender |
| SFST | Revenue | 2016 | +5% | Total interest income | a lender |
| SHBI | Revenue | 2018–2020 | +1% to +7% | Total interest income | a lender |
| SHO | Net income | 2016–2020, 2022 | -5% to -1% | NET INCOME | the readers' line is the group's profit including minority holders; the site shows the shareholders' share (decided 2026-11-28) |
| SHOO | Net income | 2022–2025 | -9% to -1% | Net income | another line of the filing |
| SITE | Net income | 2025 | -4% | Net income | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| SLBK | Revenue | 2018–2020, 2023 | -2% to +10% | Interest and Dividend Income, Operating, Total | a lender |
| SMBC | Revenue | 2017–2018, 2021–2022 | -3% to +7% | TOTAL INTEREST INCOME | a lender |
| SO | Net income | 2016–2018 | -5% to -1% | Consolidated Net Income | the readers' line is the group's profit including minority holders; the site shows the shareholders' share (decided 2026-11-28) |
| SPFI | Revenue | 2023 | +3% | Total interest income | a lender |
| SRE | Net income | 2018–2022 | -10% to -4% | Net income | the readers' line is the group's profit including minority holders; the site shows the shareholders' share (decided 2026-11-28) |
| SSB | Revenue | 2019 | +10% | Total interest income | a lender |
| STBA | Revenue | 2017–2020, 2022 | -7% to +10% | Total Interest Income | a lender |
| STLD | Net income | 2016–2017, 2019–2020 | -4% to +6% | Net income | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| STRS | Net income | 2020–2022 | -9% to +1% | Net (loss) income and total comprehensive (loss) income | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| STT | Revenue | 2016, 2021, 2023–2024 | -1% to +2% | Total revenue | a lender |
| SUI | Net income | 2021–2025 | -3% to +8% | Net Income / (Loss) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| SYBT | Revenue | 2023 | -2% | Total interest income | a lender |
| TCBS | Revenue | 2020–2022 | -9% to -3% | Total interest income | a lender |
| TFC | Net income | 2016–2018, 2023 | -1% to +4% | Net income | the readers' line is the group's profit including minority holders; the site shows the shareholders' share (decided 2026-11-28) |
| TFIN | Revenue | 2016–2021, 2023–2025 | -8% to +11% | Total interest and dividend income | a lender |
| THFF | Revenue | 2023 | -8% | TOTAL INTEREST INCOME | a lender |
| TMP | Revenue | 2019 | +9% | Total Interest and Dividend Income | a lender |
| TRST | Revenue | 2016–2022 | -9% to +7% | Total interest and dividend income | a lender |
| TSBK | Revenue | 2023 | -1% | Total interest and dividend income | a lender |
| TXCP | Revenue | 2017, 2021–2022 | -5% to +7% | Total interest income | a lender |
| TXNM | Net income | 2020–2022, 2024 | -8% to -6% | Net Earnings | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| UBCP | Revenue | 2017–2020, 2022 | -8% to +10% | Total interest and dividend income | a lender |
| UBSI | Revenue | 2016–2017, 2019, 2022 | -4% to +9% | Total interest income | a lender |
| UCB | Revenue | 2017–2019, 2022 | +1% to +8% | Total revenue | a lender |
| UNTY | Revenue | 2016–2018, 2020–2022 | -7% to +5% | Total interest income | a lender |
| USCB | Revenue | 2020, 2022 | -6% to -3% | Total interest income | a lender |
| UVSP | Revenue | 2019 | +10% | Total interest income | a lender |
| UWHR | Revenue | 2023 | -8% | Total interest income | a lender |
| VLY | Revenue | 2016–2017, 2020–2022 | -8% to +2% | Total interest income | a lender |
| VMI | Net income | 2016–2020 | -8% to +1% | Net earnings | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| VRTS | Net income | 2022–2023, 2025 | -8% to +10% | Net Income (Loss) | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| VSAT | Net income | 2017–2019 | -1% to +9% | Net (loss) income | ours is the filing's us-gaap:NetIncomeLossAvailableToCommonStockholdersBasic, not the readers' headline |
| WABC | Revenue | 2024 | +10% | Total Interest and Loan Fee Income | a lender |
| WAL | Revenue | 2017–2020, 2022 | -10% to -2% | Total interest income | a lender |
| WBHC | Revenue | 2018–2020, 2022 | +5% to +11% | Total interest income | a lender |
| WELL | Net income | 2018 | +6% | Net income attributable to common stockholders | between the group's profit and the common shareholders' line |
| WNEB | Revenue | 2017, 2021–2022 | -8% to +8% | Total interest and dividend income | a lender |
| WSFS | Revenue | 2023–2025 | -2% to +5% | Total interest income | a lender |
| WTBA | Revenue | 2017, 2020–2021 | -8% to -2% | Total interest income | a lender |
| WTM | Revenue | 2018 | +9% | Total revenues | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| ZION | Revenue | 2019 | +6% | Interest and Dividend Income, Operating | ours is the filing's us-gaap:RevenuesNetOfInterestExpense, not the readers' headline |

## On another line of the filing (184)

Ours is in the filing, on another line than the readers' headline; usually a rule of ours (the cause says which).

Causes the rules recognised: ours is the filing's us-gaap:Revenues, not the readers' headline (63); ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline (41); ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline (27); another line of the filing (20); ours is the filing's ifrs-full:Revenue, not the readers' headline (15); ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline (10); ours is the filing's , not the readers' headline (5); ours is the filing's ifrs-full:ProfitLoss, not the readers' headline (2); ours comes from 0001062993-26-004648, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (2); ours comes from 0001193125-23-301206, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); ours is the filing's us-gaap:ProfitLoss, not the readers' headline (1); ours comes from 0001493152-26-055321, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1); revenue below net income (1); ours comes from 0001493152-26-039114, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review (1).

| Company | Measure | Year | Ours | Filing | Gap | Readers | Line | Filing | Cause |
|---|---|---:|---:|---:|---:|---|---|---|---|
| ABEO | Revenue | 2024 | 0 | 0 |  | C |  | [10-K 2025-03-20](https://www.sec.gov/Archives/edgar/data/318306/000149315225010978/) | ours is the filing's , not the readers' headline |
| ALGS | Revenue | 2020 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2021-03-23](https://www.sec.gov/Archives/edgar/data/1799448/000156459021014872/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| AMIX | Revenue | 2023 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2024-05-31](https://www.sec.gov/Archives/edgar/data/1617867/000143774924018932/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| AMIX | Revenue | 2024 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2024-05-31](https://www.sec.gov/Archives/edgar/data/1617867/000143774924018932/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| AMIX | Revenue | 2025 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2025-05-29](https://www.sec.gov/Archives/edgar/data/1617867/000143774925018831/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| AMIX | Revenue | 2026 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2026-05-27](https://www.sec.gov/Archives/edgar/data/1617867/000143774926018573/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| ANVS | Revenue | 2020 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2021-03-03](https://www.sec.gov/Archives/edgar/data/1477845/000155837021002303/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| ANVS | Revenue | 2021 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2022-03-02](https://www.sec.gov/Archives/edgar/data/1477845/000155837022002668/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| ANVS | Revenue | 2022 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2023-03-31](https://www.sec.gov/Archives/edgar/data/1477845/000110465923040275/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| ANVS | Revenue | 2023 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2024-03-29](https://www.sec.gov/Archives/edgar/data/1477845/000155837024004393/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| ANVS | Revenue | 2024 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2025-03-21](https://www.sec.gov/Archives/edgar/data/1477845/000155837025003482/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| ANVS | Revenue | 2025 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2026-03-13](https://www.sec.gov/Archives/edgar/data/1477845/000110465926027751/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| APLM | Revenue | 2020 | 0 | 0 |  | A | ifrs-full:Revenue | [20-F 2023-04-28](https://www.sec.gov/Archives/edgar/data/1944885/000119312523127602/) | ours is the filing's ifrs-full:Revenue, not the readers' headline |
| APLM | Revenue | 2021 | 0 | 0 |  | A | ifrs-full:Revenue | [20-F 2024-03-28](https://www.sec.gov/Archives/edgar/data/1944885/000095017024038107/) | ours is the filing's ifrs-full:Revenue, not the readers' headline |
| APLM | Revenue | 2022 | 0 | 0 |  | A | ifrs-full:Revenue | [20-F 2023-04-28](https://www.sec.gov/Archives/edgar/data/1944885/000119312523127602/) | ours is the filing's ifrs-full:Revenue, not the readers' headline |
| APLM | Revenue | 2023 | 0 | 0 |  | A | ifrs-full:Revenue | [20-F 2024-03-28](https://www.sec.gov/Archives/edgar/data/1944885/000095017024038107/) | ours is the filing's ifrs-full:Revenue, not the readers' headline |
| APLM | Revenue | 2024 | 0 | 0 |  | A | ifrs-full:Revenue | [20-F 2025-04-03](https://www.sec.gov/Archives/edgar/data/1944885/000095017025050531/) | ours is the filing's ifrs-full:Revenue, not the readers' headline |
| AVZO | Revenue | 2023 | 0 | 0 |  | C | Total revenue | [10-K 2025-03-13](https://www.sec.gov/Archives/edgar/data/1739410/000173941025000040/) | ours is the filing's line "Total revenue" (us-gaap:Revenues), not the readers' headline |
| BDTX | Revenue | 2018 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2020-03-24](https://www.sec.gov/Archives/edgar/data/1701541/000170154120000009/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| BDTX | Revenue | 2019 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2020-03-24](https://www.sec.gov/Archives/edgar/data/1701541/000170154120000009/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| BDTX | Revenue | 2020 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2021-03-25](https://www.sec.gov/Archives/edgar/data/1701541/000170154121000018/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| CITR | Revenue | 2020 | 0 | 0 |  | C | Cryptocurrency mining | [10-K 2022-04-12](https://www.sec.gov/Archives/edgar/data/894556/000164033422000739/) | ours is the filing's line "Cryptocurrency mining" (gevi:CryptocurrencyMiningNew), not the readers' headline |
| CLSK | Revenue | 2026 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2026-11-24](https://www.sec.gov/Archives/edgar/data/827876/000119312526476040/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| DSGN | Revenue | 2024 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2025-03-10](https://www.sec.gov/Archives/edgar/data/1807120/000095017025035910/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| DSGN | Revenue | 2025 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2026-03-09](https://www.sec.gov/Archives/edgar/data/1807120/000119312526098491/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| EPRX | Revenue | 2023 | 0 | 0 |  | A | us-gaap:Revenues | [40-F 2024-04-01](https://www.sec.gov/Archives/edgar/data/1581178/000119312524083584/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| EPRX | Revenue | 2024 | 0 | 0 |  | A | us-gaap:Revenues | [40-F 2025-03-20](https://www.sec.gov/Archives/edgar/data/1581178/000119312525059352/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| EPRX | Revenue | 2025 | 0 | 0 |  | A | us-gaap:Revenues | [40-F 2026-03-13](https://www.sec.gov/Archives/edgar/data/1581178/000119312526104765/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| FJET | Revenue | 2024 | 0 | 0 |  | A | us-gaap:Revenues | [10-K/A 2026-07-21](https://www.sec.gov/Archives/edgar/data/1947016/000106299326003746/) | ours is the filing's us-gaap:Revenues, not the readers' headline; ours comes from 0001062993-26-004648, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| FJET | Revenue | 2025 | 0 | 0 |  | A | us-gaap:Revenues | [10-K/A 2026-07-21](https://www.sec.gov/Archives/edgar/data/1947016/000106299326003746/) | ours is the filing's us-gaap:Revenues, not the readers' headline; ours comes from 0001062993-26-004648, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| FULC | Revenue | 2019 | 0 | 0 |  | C | Collaboration revenue | [10-K 2020-03-05](https://www.sec.gov/Archives/edgar/data/1680581/000156459020008951/) | ours is the filing's line "Collaboration revenue" (us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax), not the readers' headline |
| HURA | Revenue | 2023 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2025-03-31](https://www.sec.gov/Archives/edgar/data/1498382/000095017025047921/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| HURA | Revenue | 2024 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2025-03-31](https://www.sec.gov/Archives/edgar/data/1498382/000095017025047921/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| HURA | Revenue | 2025 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2026-03-31](https://www.sec.gov/Archives/edgar/data/1498382/000119312526134950/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| KALA | Revenue | 2024 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2025-03-31](https://www.sec.gov/Archives/edgar/data/1479419/000155837025004081/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| KALA | Revenue | 2025 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2026-04-15](https://www.sec.gov/Archives/edgar/data/1479419/000110465926043782/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| LSTA | Revenue | 2022 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2024-02-29](https://www.sec.gov/Archives/edgar/data/320017/000032001724000007/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| MAIA | Revenue | 2022 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2023-03-24](https://www.sec.gov/Archives/edgar/data/1878313/000095017023009766/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| MAIA | Revenue | 2023 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2024-03-21](https://www.sec.gov/Archives/edgar/data/1878313/000095017024034764/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| MAIA | Revenue | 2024 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2025-03-21](https://www.sec.gov/Archives/edgar/data/1878313/000095017025043190/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| MAZE | Revenue | 2025 | 0 | 0 |  | C | License revenue | [10-K 2026-03-25](https://www.sec.gov/Archives/edgar/data/1842295/000119312526122778/) | ours is the filing's line "License revenue" (us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax), not the readers' headline |
| MNPR | Revenue | 2024 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2025-03-31](https://www.sec.gov/Archives/edgar/data/1645469/000143774925009979/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| MNPR | Revenue | 2025 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2026-03-27](https://www.sec.gov/Archives/edgar/data/1645469/000143774926010025/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| NERV | Revenue | 2017 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2018-03-12](https://www.sec.gov/Archives/edgar/data/1598646/000156459018005224/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| NERV | Revenue | 2018 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2019-03-12](https://www.sec.gov/Archives/edgar/data/1598646/000156459019007246/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| NERV | Revenue | 2019 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2020-03-09](https://www.sec.gov/Archives/edgar/data/1598646/000156459020009243/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| NERV | Revenue | 2021 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2022-03-01](https://www.sec.gov/Archives/edgar/data/1598646/000156459022007853/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| NERV | Revenue | 2022 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2023-03-08](https://www.sec.gov/Archives/edgar/data/1598646/000095017023006577/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| NERV | Revenue | 2023 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2024-02-22](https://www.sec.gov/Archives/edgar/data/1598646/000095017024018392/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| NERV | Revenue | 2024 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2025-02-25](https://www.sec.gov/Archives/edgar/data/1598646/000095017025026055/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| NG | Revenue | 2016 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2017-01-25](https://www.sec.gov/Archives/edgar/data/1173420/000117184317000429/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| NG | Revenue | 2017 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2018-01-24](https://www.sec.gov/Archives/edgar/data/1173420/000117184318000607/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| NG | Revenue | 2018 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2019-01-23](https://www.sec.gov/Archives/edgar/data/1173420/000117184319000448/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| NG | Revenue | 2019 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2020-01-22](https://www.sec.gov/Archives/edgar/data/1173420/000117184320000396/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| NG | Revenue | 2020 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2021-01-27](https://www.sec.gov/Archives/edgar/data/1173420/000117184321000547/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| NG | Revenue | 2021 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2022-01-26](https://www.sec.gov/Archives/edgar/data/1173420/000117184322000514/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| NG | Revenue | 2024 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2025-01-23](https://www.sec.gov/Archives/edgar/data/1173420/000117184325000387/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| NG | Revenue | 2025 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2026-01-22](https://www.sec.gov/Archives/edgar/data/1173420/000117184326000374/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| NKTX | Revenue | 2024 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2025-03-26](https://www.sec.gov/Archives/edgar/data/1787400/000095017025045262/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| NKTX | Revenue | 2025 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2026-03-25](https://www.sec.gov/Archives/edgar/data/1787400/000178740026000006/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| NNVC | Revenue | 2023 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2023-10-13](https://www.sec.gov/Archives/edgar/data/1379006/000141057823002146/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| NNVC | Revenue | 2024 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2024-09-27](https://www.sec.gov/Archives/edgar/data/1379006/000141057824001650/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| NNVC | Revenue | 2025 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2025-09-29](https://www.sec.gov/Archives/edgar/data/1379006/000110465925094527/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| NNVC | Revenue | 2026 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2026-09-28](https://www.sec.gov/Archives/edgar/data/1379006/000110465926111390/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| NRXP | Revenue | 2023 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2025-03-14](https://www.sec.gov/Archives/edgar/data/1719406/000143774925007743/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| NXTC | Revenue | 2018 | 0 | 0 |  | C | Revenue | [10-K 2020-03-12](https://www.sec.gov/Archives/edgar/data/1661059/000155837020002566/) | ours is the filing's line "Revenue" (us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax), not the readers' headline |
| NXTC | Revenue | 2021 | 0 | 0 |  | C | Revenue from former research and development arrangement | [10-K 2022-03-03](https://www.sec.gov/Archives/edgar/data/1661059/000155837022002824/) | ours is the filing's line "Revenue from former research and development arrangement" (us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax), not the readers' headline |
| OKUR | Revenue | 2024 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2025-03-10](https://www.sec.gov/Archives/edgar/data/1637715/000095017025036252/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| ORKA | Revenue | 2016 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2017-03-21](https://www.sec.gov/Archives/edgar/data/907654/000156459017004897/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| ORKA | Revenue | 2017 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2018-03-22](https://www.sec.gov/Archives/edgar/data/907654/000156459018006566/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| ORKA | Revenue | 2018 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2019-02-27](https://www.sec.gov/Archives/edgar/data/907654/000156459019004882/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| ORKA | Revenue | 2019 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2020-02-18](https://www.sec.gov/Archives/edgar/data/907654/000156459020005032/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| ORKA | Revenue | 2020 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2021-03-18](https://www.sec.gov/Archives/edgar/data/907654/000156459021014148/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| ORKA | Revenue | 2021 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2022-03-14](https://www.sec.gov/Archives/edgar/data/907654/000156459022010075/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| ORKA | Revenue | 2022 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2023-02-24](https://www.sec.gov/Archives/edgar/data/907654/000095017023004379/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| ORKA | Revenue | 2023 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2024-02-01](https://www.sec.gov/Archives/edgar/data/907654/000095017024009809/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| PALI | Revenue | 2025 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2026-03-20](https://www.sec.gov/Archives/edgar/data/1357459/000135745926000004/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| QUIT | Revenue | 2018 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2019-03-14](https://www.sec.gov/Archives/edgar/data/949858/000156459019007838/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| QUIT | Revenue | 2019 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2020-03-13](https://www.sec.gov/Archives/edgar/data/949858/000156459020010642/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| RYTM | Revenue | 2016 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2019-03-08](https://www.sec.gov/Archives/edgar/data/1649904/000155837019001698/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| RYTM | Revenue | 2017 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2018-03-12](https://www.sec.gov/Archives/edgar/data/1649904/000155837018001923/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| RYTM | Revenue | 2018 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2019-03-08](https://www.sec.gov/Archives/edgar/data/1649904/000155837019001698/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| RYTM | Revenue | 2019 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2020-03-02](https://www.sec.gov/Archives/edgar/data/1649904/000155837020001896/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| RYTM | Revenue | 2020 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2021-03-01](https://www.sec.gov/Archives/edgar/data/1649904/000155837021002121/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| SAFX | Revenue | 2024 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2026-03-31](https://www.sec.gov/Archives/edgar/data/2019793/000149315226014280/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline; ours comes from 0001493152-26-039114, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| SRRK | Revenue | 2025 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2026-03-03](https://www.sec.gov/Archives/edgar/data/1727196/000110465926022551/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| SVRA | Revenue | 2019 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2020-03-12](https://www.sec.gov/Archives/edgar/data/1160308/000156459020010465/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| SVRA | Revenue | 2021 | 0 | 0 |  | C | Milestone revenue | [10-K 2022-03-30](https://www.sec.gov/Archives/edgar/data/1160308/000095017022005045/) | ours is the filing's line "Milestone revenue" (us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax), not the readers' headline |
| TENX | Revenue | 2024 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2025-03-25](https://www.sec.gov/Archives/edgar/data/34956/000095017025044398/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| TENX | Revenue | 2025 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2026-03-10](https://www.sec.gov/Archives/edgar/data/34956/000119312526099393/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| THM | Revenue | 2023 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2025-03-12](https://www.sec.gov/Archives/edgar/data/1134115/000141057825000319/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| THM | Revenue | 2024 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2025-03-12](https://www.sec.gov/Archives/edgar/data/1134115/000141057825000319/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| THM | Revenue | 2025 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2026-03-11](https://www.sec.gov/Archives/edgar/data/1134115/000110465926026416/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| TRDA | Revenue | 2022 | 0 | 0 |  | C | Collaboration revenue | [10-K 2024-03-13](https://www.sec.gov/Archives/edgar/data/1689375/000168937524000016/) | ours is the filing's line "Collaboration revenue" (us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax), not the readers' headline |
| UEC | Revenue | 2019 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2019-10-15](https://www.sec.gov/Archives/edgar/data/1334933/000143774919020004/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| VANI | Revenue | 2024 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2025-03-31](https://www.sec.gov/Archives/edgar/data/1266806/000175392625000527/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| VANI | Revenue | 2025 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2026-03-26](https://www.sec.gov/Archives/edgar/data/1266806/000175392626000548/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| VGZ | Revenue | 2019 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2020-02-27](https://www.sec.gov/Archives/edgar/data/783324/000078332420000009/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| VGZ | Revenue | 2020 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2021-02-26](https://www.sec.gov/Archives/edgar/data/783324/000078332421000005/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| VGZ | Revenue | 2021 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2022-02-24](https://www.sec.gov/Archives/edgar/data/783324/000078332422000005/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| VGZ | Revenue | 2022 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2023-02-23](https://www.sec.gov/Archives/edgar/data/783324/000078332423000009/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| VGZ | Revenue | 2023 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2024-03-14](https://www.sec.gov/Archives/edgar/data/783324/000078332424000026/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| VGZ | Revenue | 2024 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2025-02-28](https://www.sec.gov/Archives/edgar/data/783324/000078332425000008/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| VGZ | Revenue | 2025 | 0 | 0 |  | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2026-03-11](https://www.sec.gov/Archives/edgar/data/783324/000078332426000009/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| WWR | Revenue | 2018 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2020-02-14](https://www.sec.gov/Archives/edgar/data/839470/000155837020000849/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| WWR | Revenue | 2019 | 0 | 0 |  | A | us-gaap:Revenues | [10-K 2020-02-14](https://www.sec.gov/Archives/edgar/data/839470/000155837020000849/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| XAIR | Revenue | 2022 | 0 | 0 |  | C |  | [10-K 2022-06-29](https://www.sec.gov/Archives/edgar/data/1641631/000149315222018006/) | ours is the filing's , not the readers' headline |
| ABVC | Revenue | 2025 | 296,000 | 296,000 | +0.0% | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2026-03-03](https://www.sec.gov/Archives/edgar/data/1173313/000121390026023063/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| AMOD | Revenue | 2025 | 7,138 | 7,138 | +0.0% | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2026-03-31](https://www.sec.gov/Archives/edgar/data/1862463/000149315226014230/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| ANIX | Revenue | 2024 | 210,000 | 210,000 | +0.0% | A | us-gaap:Revenues | [10-K 2025-01-10](https://www.sec.gov/Archives/edgar/data/715446/000149315225001787/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| ASUR | Revenue | 2024 | 119.8M | 119.8M | +0.0% | C | Total revenue | [10-K 2025-03-06](https://www.sec.gov/Archives/edgar/data/884144/000088414425000012/) | ours is the filing's line "Total revenue" (us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax), not the readers' headline |
| ASUR | Revenue | 2025 | 140.5M | 140.5M | +0.0% | C | Total revenue | [10-K 2026-02-26](https://www.sec.gov/Archives/edgar/data/884144/000162828026012270/) | ours is the filing's line "Total revenue" (us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax), not the readers' headline |
| AVZO | Net income | 2020 | -26.4M | -26.4M | +0.0% | A | us-gaap:NetIncomeLoss | [10-K 2022-03-15](https://www.sec.gov/Archives/edgar/data/1739410/000095017022003767/) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| BBUC | Revenue | 2025 | 27.5bn | 27.5bn | +0.0% | C | Revenues | [20-F 2026-03-31](https://www.sec.gov/Archives/edgar/data/1654795/000162828026022148/) | ours is the filing's line "Revenues" (ifrs-full:Revenue), not the readers' headline |
| BGDE | Revenue | 2017 | 6,000 | 6,000 | +0.0% | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2019-04-01](https://www.sec.gov/Archives/edgar/data/1218683/000121390019005537/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| BGDE | Revenue | 2018 | -4,000 | -4,000 | +0.0% | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2020-03-30](https://www.sec.gov/Archives/edgar/data/1218683/000121390020008074/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| BGDE | Revenue | 2019 | 3,000 | 3,000 | +0.0% | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2021-03-01](https://www.sec.gov/Archives/edgar/data/1218683/000121390021012577/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| BRSP | Revenue | 2016 | 158.3M | 158.3M | +0.0% | A | us-gaap:Revenues | [10-K 2019-03-01](https://www.sec.gov/Archives/edgar/data/1717547/000171754719000003/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| BRSP | Revenue | 2017 | 189.5M | 189.5M | +0.0% | A | us-gaap:Revenues | [10-K 2020-02-28](https://www.sec.gov/Archives/edgar/data/1717547/000171754720000006/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| BRSP | Revenue | 2018 | 500.8M | 500.8M | +0.0% | A | us-gaap:Revenues | [10-K 2019-03-01](https://www.sec.gov/Archives/edgar/data/1717547/000171754719000003/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| BRSP | Revenue | 2019 | 588.6M | 588.6M | +0.0% | A | us-gaap:Revenues | [10-K 2020-02-28](https://www.sec.gov/Archives/edgar/data/1717547/000171754720000006/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| BRSP | Revenue | 2020 | 291.0M | 291.0M | +0.0% | A | us-gaap:Revenues | [10-K 2021-02-25](https://www.sec.gov/Archives/edgar/data/1717547/000171754721000010/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| BRSP | Revenue | 2021 | 194.3M | 194.3M | +0.0% | A | us-gaap:Revenues | [10-K 2022-02-22](https://www.sec.gov/Archives/edgar/data/1717547/000171754722000014/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| BRSP | Revenue | 2022 | 364.6M | 364.6M | +0.0% | A | us-gaap:Revenues | [10-K 2023-02-21](https://www.sec.gov/Archives/edgar/data/1717547/000171754723000009/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| BRSP | Revenue | 2023 | 415.1M | 415.1M | +0.0% | A | us-gaap:Revenues | [10-K 2024-02-21](https://www.sec.gov/Archives/edgar/data/1717547/000171754724000008/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| BRSP | Revenue | 2024 | 358.8M | 358.8M | +0.0% | A | us-gaap:Revenues | [10-K 2025-02-19](https://www.sec.gov/Archives/edgar/data/1717547/000171754725000008/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| BRSP | Revenue | 2025 | 330.6M | 330.6M | +0.0% | A | us-gaap:Revenues | [10-K 2026-02-18](https://www.sec.gov/Archives/edgar/data/1717547/000171754726000008/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| BUSE | Revenue | 2024 | 462.3M | 462.3M | +0.0% | A | us-gaap:Revenues | [10-K 2025-02-27](https://www.sec.gov/Archives/edgar/data/314489/000031448925000041/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| BUSE | Revenue | 2025 | 719.6M | 719.6M | +0.0% | A | us-gaap:Revenues | [10-K 2026-02-26](https://www.sec.gov/Archives/edgar/data/314489/000031448926000013/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| CASH | Revenue | 2026 | 822.2M | 822.2M | +0.0% | A | us-gaap:Revenues | [10-K 2026-11-27](https://www.sec.gov/Archives/edgar/data/907471/000090747126000063/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| CBIO | Net income | 2020 | -51.0M | -51.0M | +0.0% | A | us-gaap:NetIncomeLoss | [10-K 2021-03-02](https://www.sec.gov/Archives/edgar/data/1253689/000155837021002222/) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| CBIO | Net income | 2021 | -63.4M | -63.4M | +0.0% | A | us-gaap:NetIncomeLoss | [10-K 2022-03-03](https://www.sec.gov/Archives/edgar/data/1253689/000155837022002737/) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| CBIO | Net income | 2022 | -46.7M | -46.7M | +0.0% | A | us-gaap:NetIncomeLoss | [10-K 2023-03-29](https://www.sec.gov/Archives/edgar/data/1253689/000155837023004864/) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| CBIO | Net income | 2023 | -36.9M | -36.9M | +0.0% | A | us-gaap:NetIncomeLoss | [10-K 2024-03-27](https://www.sec.gov/Archives/edgar/data/1253689/000155837024004013/) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| CBIO | Net income | 2024 | -37.9M | -37.9M | +0.0% | A | us-gaap:NetIncomeLoss | [10-K 2025-02-13](https://www.sec.gov/Archives/edgar/data/1253689/000155837025000948/) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| CTXR | Revenue | 2017 | 50,000 | 50,000 | +0.0% | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2019-12-16](https://www.sec.gov/Archives/edgar/data/1506251/000121390019026259/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| CTXR | Revenue | 2018 | 75,000 | 75,000 | +0.0% | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2019-12-16](https://www.sec.gov/Archives/edgar/data/1506251/000121390019026259/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| CTXR | Revenue | 2019 | 90,000 | 90,000 | +0.0% | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2019-12-16](https://www.sec.gov/Archives/edgar/data/1506251/000121390019026259/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| CTXR | Revenue | 2020 | 90,000 | 90,000 | +0.0% | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2020-12-16](https://www.sec.gov/Archives/edgar/data/1506251/000121390020043004/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| CTXR | Revenue | 2021 | 90,000 | 90,000 | +0.0% | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2021-12-15](https://www.sec.gov/Archives/edgar/data/1506251/000121390021065464/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| CTXR | Revenue | 2022 | 90,000 | 90,000 | +0.0% | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2022-12-22](https://www.sec.gov/Archives/edgar/data/1506251/000121390022082217/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| DNTH | Revenue | 2022 | 6.4M | 6.4M | +0.0% | C |  | [10-K 2024-03-21](https://www.sec.gov/Archives/edgar/data/1690585/000095017024034681/) | ours is the filing's , not the readers' headline; ours comes from 0001193125-23-301206, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| FCNCA | Revenue | 2024 | 9.8bn | 9.8bn | +0.0% | A | us-gaap:Revenues | [10-K 2025-02-21](https://www.sec.gov/Archives/edgar/data/798941/000079894125000010/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| FCNCA | Revenue | 2025 | 9.5bn | 9.5bn | +0.0% | A | us-gaap:Revenues | [10-K 2026-02-24](https://www.sec.gov/Archives/edgar/data/798941/000079894126000015/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| GERN | Revenue | 2024 | 77.0M | 77.0M | +0.0% | C |  | [10-K 2025-02-27](https://www.sec.gov/Archives/edgar/data/886744/000095017025027982/) | ours is the filing's , not the readers' headline |
| GERN | Revenue | 2025 | 183.9M | 183.9M | +0.0% | C |  | [10-K 2026-03-02](https://www.sec.gov/Archives/edgar/data/886744/000088674426000008/) | ours is the filing's , not the readers' headline |
| GLPI | Revenue | 2025 | 1.6bn | 1.6bn | +0.0% | A | us-gaap:Revenues | [10-K 2026-02-19](https://www.sec.gov/Archives/edgar/data/1575965/000157596526000032/) | ours is the filing's us-gaap:Revenues, not the readers' headline |
| IRD | Revenue | 2019 | 3.0M | 3.0M | +0.0% | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2020-02-21](https://www.sec.gov/Archives/edgar/data/1228627/000114036120003785/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| KIQSF | Net income | 2024 | -4.6M | -4.6M | +0.0% | A | ifrs-full:ProfitLoss | [20-F 2025-04-09](https://www.sec.gov/Archives/edgar/data/1161814/000106299325007274/) | ours is the filing's ifrs-full:ProfitLoss, not the readers' headline |
| KIQSF | Net income | 2025 | 447,397 | 447,397 | +0.0% | A | ifrs-full:ProfitLoss | [20-F 2026-03-30](https://www.sec.gov/Archives/edgar/data/1161814/000106299326001683/) | ours is the filing's ifrs-full:ProfitLoss, not the readers' headline |
| LENZ | Net income | 2020 | -68.4M | -68.4M | +0.0% | A | us-gaap:NetIncomeLoss | [10-K 2022-03-21](https://www.sec.gov/Archives/edgar/data/1815776/000156459022011123/) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| LEXX | Net income | 2019 | -4.2M | -4.2M | +0.0% | A | us-gaap:NetIncomeLoss | [10-K 2019-11-14](https://www.sec.gov/Archives/edgar/data/1348362/000164033419002303/) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| LTSV | Revenue | 2017 | 573,750 | 573,750 | +0.0% | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2019-03-25](https://www.sec.gov/Archives/edgar/data/1619312/000114420419015817/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline |
| MDLN | Net income | 2024 | 1.2bn | 1.2bn | +0.0% | A | us-gaap:ProfitLoss | [10-K 2026-02-25](https://www.sec.gov/Archives/edgar/data/2046386/000204638626000009/) | ours is the filing's us-gaap:ProfitLoss, not the readers' headline |
| MTNB | Revenue | 2025 | 37,000 | 37,000 | +0.0% | C | Revenue | [10-K 2026-03-31](https://www.sec.gov/Archives/edgar/data/1582554/000149315226014132/) | ours is the filing's line "Revenue" (us-gaap:GainsLossesOnSalesOfAssets), not the readers' headline |
| MTRI | Revenue | 2021 | 1.9M | 1.9M | +0.0% | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2022-09-23](https://www.sec.gov/Archives/edgar/data/1728328/000121390022058355/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| NRP | Revenue | 2022 | 307.0M | 307.0M | +0.0% | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2023-03-03](https://www.sec.gov/Archives/edgar/data/1171486/000143774923005274/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| NRP | Revenue | 2023 | 278.7M | 278.7M | +0.0% | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2024-03-07](https://www.sec.gov/Archives/edgar/data/1171486/000143774924007008/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| NRP | Revenue | 2024 | 232.4M | 232.4M | +0.0% | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2025-02-28](https://www.sec.gov/Archives/edgar/data/1171486/000143774925005715/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| PAL | Revenue | 2024 | 240.9M | 240.9M | +0.0% | C | Total operating revenue | [10-K 2025-03-31](https://www.sec.gov/Archives/edgar/data/1998768/000101376225004352/) | ours is the filing's line "Total operating revenue" (us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax), not the readers' headline |
| PAL | Revenue | 2025 | 430.4M | 430.4M | +0.0% | C | Total operating revenue | [10-K 2026-03-31](https://www.sec.gov/Archives/edgar/data/1998768/000121390026036719/) | ours is the filing's line "Total operating revenue" (us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax), not the readers' headline |
| SEAT | Revenue | 2019 | 403.6M | 403.6M | +0.0% | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2022-03-15](https://www.sec.gov/Archives/edgar/data/1856031/000095017022003749/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| SEAT | Revenue | 2020 | 23.3M | 23.3M | +0.0% | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2023-03-07](https://www.sec.gov/Archives/edgar/data/1856031/000095017023006371/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| SEAT | Revenue | 2021 | 389.7M | 389.7M | +0.0% | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2022-03-15](https://www.sec.gov/Archives/edgar/data/1856031/000095017022003749/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| SEAT | Revenue | 2022 | 511.1M | 511.1M | +0.0% | A | us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax | [10-K 2023-03-07](https://www.sec.gov/Archives/edgar/data/1856031/000095017023006371/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerExcludingAssessedTax, not the readers' headline |
| SEAT | Revenue | 2023 | 712.9M | 712.9M | +0.0% | C | Revenues | [10-K 2024-03-08](https://www.sec.gov/Archives/edgar/data/1856031/000095017024028243/) | ours is the filing's line "Revenues" (us-gaap:Revenues), not the readers' headline |
| SEAT | Revenue | 2024 | 775.6M | 775.6M | +0.0% | C | Revenues | [10-K 2025-03-12](https://www.sec.gov/Archives/edgar/data/1856031/000095017025037612/) | ours is the filing's line "Revenues" (us-gaap:Revenues), not the readers' headline |
| SEAT | Revenue | 2025 | 570.8M | 570.8M | +0.0% | C | Revenues | [10-K 2026-03-12](https://www.sec.gov/Archives/edgar/data/1856031/000119312526103023/) | ours is the filing's line "Revenues" (us-gaap:Revenues), not the readers' headline; revenue below net income |
| STCB | Revenue | 2024 | 58.7M | 58.7M | +0.0% | C | Revenue | [10-K 2025-04-18](https://www.sec.gov/Archives/edgar/data/1539850/000164117225005354/) | ours is the filing's line "Revenue" (us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax), not the readers' headline |
| STCB | Revenue | 2025 | 40.5M | 40.5M | +0.0% | C | Revenue | [10-K 2026-04-14](https://www.sec.gov/Archives/edgar/data/1539850/000149315226016613/) | ours is the filing's line "Revenue" (us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax), not the readers' headline |
| TRON | Net income | 2025 | -16.8M | -16.8M | +0.0% | A | us-gaap:NetIncomeLoss | [10-K 2026-03-25](https://www.sec.gov/Archives/edgar/data/1956744/000149315226012723/) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| TRX | Net income | 2026 | 4.7M | 4.7M | +0.0% | C | Net income and comprehensive income | [40-F 2026-11-30](https://www.sec.gov/Archives/edgar/data/1173643/000117184326007750/) | ours is the filing's line "Net income and comprehensive income" (ifrs-full:ProfitLoss), not the readers' headline |
| UPXI | Net income | 2023 | -17.5M | -17.5M | +0.0% | A | us-gaap:NetIncomeLoss | [10-K 2023-10-03](https://www.sec.gov/Archives/edgar/data/1775194/000147793223007307/) | ours is the filing's us-gaap:NetIncomeLoss, not the readers' headline |
| UROY | Revenue | 2025 | 11.2M | 11.2M | +0.0% | A | us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax | [10-K 2026-07-28](https://www.sec.gov/Archives/edgar/data/2143673/000119312526321135/) | ours is the filing's us-gaap:RevenueFromContractWithCustomerIncludingAssessedTax, not the readers' headline; ours comes from 0001493152-26-055321, a later filing that is no annual report (a recast after a sale or spin-off?): kept, for review |
| WEBNF | Revenue | 2016 | 37.7bn | 37.7bn | +0.0% | A | ifrs-full:Revenue | [20-F/A 2018-12-06](https://www.sec.gov/Archives/edgar/data/719245/000110465918071533/) | ours is the filing's ifrs-full:Revenue, not the readers' headline |
| WEBNF | Revenue | 2017 | 37.4bn | 37.4bn | +0.0% | A | ifrs-full:Revenue | [20-F 2019-11-06](https://www.sec.gov/Archives/edgar/data/719245/000110465919060224/) | ours is the filing's ifrs-full:Revenue, not the readers' headline |
| WEBNF | Revenue | 2018 | 38.1bn | 38.1bn | +0.0% | A | ifrs-full:Revenue | [20-F/A 2018-12-06](https://www.sec.gov/Archives/edgar/data/719245/000110465918071533/) | ours is the filing's ifrs-full:Revenue, not the readers' headline |
| WEBNF | Revenue | 2019 | 37.0bn | 37.0bn | +0.0% | A | ifrs-full:Revenue | [20-F 2019-11-06](https://www.sec.gov/Archives/edgar/data/719245/000110465919060224/) | ours is the filing's ifrs-full:Revenue, not the readers' headline |
| WEBNF | Revenue | 2020 | 30.5bn | 30.5bn | +0.0% | A | ifrs-full:Revenue | [20-F 2020-11-04](https://www.sec.gov/Archives/edgar/data/719245/000110465920121166/) | ours is the filing's ifrs-full:Revenue, not the readers' headline |
| WEBNF | Revenue | 2021 | 26.6bn | 26.6bn | +0.0% | A | ifrs-full:Revenue | [20-F 2021-11-03](https://www.sec.gov/Archives/edgar/data/719245/000110465921133306/) | ours is the filing's ifrs-full:Revenue, not the readers' headline |
| WEBNF | Revenue | 2022 | 25.7bn | 25.7bn | +0.0% | A | ifrs-full:Revenue | [20-F 2022-11-08](https://www.sec.gov/Archives/edgar/data/719245/000110465922115615/) | ours is the filing's ifrs-full:Revenue, not the readers' headline |
| WEBNF | Revenue | 2023 | 47.1bn | 47.1bn | +0.0% | A | ifrs-full:Revenue | [20-F 2023-11-07](https://www.sec.gov/Archives/edgar/data/719245/000110465923115005/) | ours is the filing's ifrs-full:Revenue, not the readers' headline |
| WEBNF | Revenue | 2024 | 57.2bn | 57.2bn | +0.0% | A | ifrs-full:Revenue | [20-F 2024-11-05](https://www.sec.gov/Archives/edgar/data/719245/000110465924114298/) | ours is the filing's ifrs-full:Revenue, not the readers' headline |
| WEBNF | Revenue | 2025 | 58.0bn | 58.0bn | +0.0% | A | ifrs-full:Revenue | [20-F 2025-11-04](https://www.sec.gov/Archives/edgar/data/719245/000110465925105894/) | ours is the filing's ifrs-full:Revenue, not the readers' headline |

## Decided (0)

A reviewer ruled on these (data/curated/audit-decisions.csv).

None.

