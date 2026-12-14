# Audit of "CH2 - Well Completion Operations" (technical findings)

## Worked example pp.48-49 (k=100, h=25, mu=0.5, Bo=1.4, re=660, rw=0.375, dP=1000, hp=15; Spp=1.7, Sc chart=4.25 as printed)
| Item | Printed | Recomputed | Note |
|---|---|---|---|
| ln(re/rw) | - | 7.4731 | |
| Q ideal | 3383.5 | 3383.6 | agrees |
| (Sc)cor = 4.25 x 25/15 | 6.88 | 7.083 | printed value is an arithmetic error |
| St = 0 + Sc + Spp | 8.58 | 8.783 | propagated |
| Q actual | 1555.4 | 1555.4 | the printed rate corresponds to the CORRECT St = 8.783 (St = 8.58 would give 1575.1) |
| dPskin | 528.74 | 540.1 | inconsistent with either St |
| FE | 0.47 | 0.46 | = ln(re/rw)/(ln(re/rw)+St) = 0.4597 |

The constants 7.08e-3 and 141.2 are not exact reciprocals (1/141.2 = 7.082e-3); the two FE forms therefore differ by ~0.0002.

## Other inconsistencies
* p.41 says Spp depends on hp/rw; the example and the chart label use ht/rw. The software uses ht/rw.
* Fig 1-42/1-43 assume 1/2-in perforations and a 9 7/8-in wellbore; the example states 2-in perforations.
* p.39 second outcome: "kskin < k and s = -" should be kskin > k.
* p.35 states perforating with formation pressure larger than hydrostatic; Fig 1-23 labels (well pressure > / < formation pressure) suggest the text is reversed. Not encoded as a rule.
* Figure captions: p.18 second drawing captioned "(1-12) Gas lift well" is the alternate completion (1-13); the permanent-completion figure (1-19) has no caption; Figs 1-26 to 1-36 are absent; Fig 1-41 duplicates Fig 1-25; p.9 caption "(1-4)" sits under Fig 1-5.
* p.9 heading groups screen-and-liner under "Perforated Completion" although it has no perforations.
* p.10 perforated-liner advantage list skips item 4; p.35 perforating-fluid item 2 ends mid-sentence.
* No criteria exist for sand-retention sizing, equipment ratings, lift design, cost, or deviated/horizontal wells.
