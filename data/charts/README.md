# Chart datasets (Figs 1-40, 1-42, 1-43)

The application ships with NO chart values, because the PDF charts are scanned graphs and values must not be invented.
Choose one of:

1. **Manual mode (default)** - read the chart yourself and type the value in the Efficiency Calculator.
2. **Digitize** - use any plot digitizer on the PDF figure, then create `fig-1-40.json`, `fig-1-42.json`, `fig-1-43.json`
   in this folder (copied next to the exe in `data/charts/`). Format:

```json
{
  "id": "fig-1-42",
  "title": "Completion skin Sc, one-side phasing",
  "source": "PDF Fig 1-42 p.45",
  "xName": "Formation penetration, in",
  "keyName": "shots/ft",
  "verified": false,
  "interpolateBetweenCurves": false,
  "readingUncertaintyFraction": 0.05,
  "curves": [
    { "key": 4, "points": [[0, 0.0], [5, 0.0]] }
  ]
}
```
(The numbers above are placeholders for the schema only - replace with your digitized points; x ascending, signed skin values.)
Set `"verified": true` only after an independent second reading. Lookups never extrapolate.
