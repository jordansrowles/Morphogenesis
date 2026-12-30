# Comparison with Artistoo

[Artistoo](https://artistoo.net/) is an independent Cellular Potts simulator written in JavaScript. This comparison runs both programs from the same starting tissues and checks whether they produce the same results.

With the same rules, they do. Across both conditions, 32 differences were tested over 200 pairs of runs each. The largest was 2.1 standard errors, and one difference above 2 is what chance alone would give.

## Method

- The two conditions are the E02 control and E02 sorting experiments, with 200 replicates each.
- Every Artistoo run starts from the lattice of one Morphogenesis replicate. The random numbers differ, so runs are compared statistically and not step by step.
- Before comparing runs, the script loads 800 lattices from Morphogenesis into Artistoo (400 per condition) and checks that both programs report exactly the same contacts, areas and perimeters.
- Artistoo supplies the adhesion, volume and perimeter energies, the acceptance rule and the time step.
- The ratio column is the mean difference divided by its standard error. Values between about -2 and 2 are expected when there is no real difference.

Morphogenesis and Artistoo differ in two rules by default. Morphogenesis copies from four neighbours, Artistoo from eight. Morphogenesis requires each cell to stay in one piece joined by edges, while Artistoo also accepts corners. The "same rules" runs use the Morphogenesis versions in Artistoo.

Artistoo is version 1.2.0 at commit `e997d81213a5dcdfc40ad976a18958f412f00cc9`, run with Node.js 22.22.3.

## Same rules

### Control

| Measurement | MCS | Morphogenesis | Artistoo | Difference | Standard error | Ratio |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Unlike-cell contact fraction | 10 | 0.5384 | 0.5330 | 0.005414 | 0.004157 | 1.3 |
| Unlike-cell contact fraction | 40 | 0.5373 | 0.5420 | -0.004668 | 0.005920 | -0.8 |
| Unlike-cell contact fraction | 80 | 0.5359 | 0.5386 | -0.002637 | 0.007053 | -0.4 |
| Cell-cell contacts | 10 | 293.7 | 292.0 | 1.700 | 1.036 | 1.6 |
| Cell-cell contacts | 40 | 289.2 | 288.6 | 0.6200 | 1.012 | 0.6 |
| Cell-cell contacts | 80 | 286.7 | 286.1 | 0.6350 | 1.088 | 0.6 |
| Cell-medium contacts | 10 | 184.2 | 184.3 | -0.08000 | 0.5956 | -0.1 |
| Cell-medium contacts | 40 | 171.9 | 171.6 | 0.3600 | 0.5802 | 0.6 |
| Cell-medium contacts | 80 | 170.0 | 170.1 | -0.1200 | 0.6034 | -0.2 |
| Mean cell area | 10 | 14.55 | 14.60 | -0.05563 | 0.04917 | -1.1 |
| Mean cell area | 40 | 13.27 | 13.23 | 0.03313 | 0.05828 | 0.6 |
| Mean cell area | 80 | 13.00 | 13.04 | -0.03719 | 0.05689 | -0.7 |
| Mean cell perimeter | 10 | 48.23 | 48.02 | 0.2075 | 0.1346 | 1.5 |
| Mean cell perimeter | 40 | 46.89 | 46.79 | 0.1000 | 0.1363 | 0.7 |
| Mean cell perimeter | 80 | 46.46 | 46.39 | 0.07187 | 0.1477 | 0.5 |
| Accepted copies | 80 | 3817.6 | 3822.3 | -4.655 | 7.431 | -0.6 |

### Sorting

| Measurement | MCS | Morphogenesis | Artistoo | Difference | Standard error | Ratio |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Unlike-cell contact fraction | 10 | 0.3242 | 0.3185 | 0.005659 | 0.002917 | 1.9 |
| Unlike-cell contact fraction | 40 | 0.2106 | 0.2091 | 0.001537 | 0.002854 | 0.5 |
| Unlike-cell contact fraction | 80 | 0.1683 | 0.1677 | 0.0005460 | 0.002981 | 0.2 |
| Cell-cell contacts | 10 | 254.0 | 255.5 | -1.445 | 1.168 | -1.2 |
| Cell-cell contacts | 40 | 237.4 | 236.5 | 0.9650 | 1.323 | 0.7 |
| Cell-cell contacts | 80 | 234.4 | 235.3 | -0.8950 | 1.495 | -0.6 |
| Cell-medium contacts | 10 | 201.8 | 203.2 | -1.410 | 1.196 | -1.2 |
| Cell-medium contacts | 40 | 201.8 | 204.1 | -2.250 | 1.522 | -1.5 |
| Cell-medium contacts | 80 | 211.1 | 211.5 | -0.4500 | 1.684 | -0.3 |
| Mean cell area | 10 | 13.08 | 13.10 | -0.02156 | 0.05394 | -0.4 |
| Mean cell area | 40 | 11.28 | 11.26 | 0.01406 | 0.05676 | 0.2 |
| Mean cell area | 80 | 11.34 | 11.36 | -0.01344 | 0.06247 | -0.2 |
| Mean cell perimeter | 10 | 44.37 | 44.63 | -0.2687 | 0.1293 | -2.1 |
| Mean cell perimeter | 40 | 42.29 | 42.31 | -0.02000 | 0.1585 | -0.1 |
| Mean cell perimeter | 80 | 42.49 | 42.63 | -0.1400 | 0.1664 | -0.8 |
| Accepted copies | 80 | 3434.8 | 3439.8 | -5.000 | 8.486 | -0.6 |

## Artistoo's own rules

With its own copy and connectivity rules, Artistoo's cells have longer perimeters and touch each other more throughout. The sorting result is the same. At 80 MCS the unlike-cell contact fraction does not differ measurably in either condition.

### Control

| Measurement | MCS | Morphogenesis | Artistoo | Difference | Standard error | Ratio |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Unlike-cell contact fraction | 10 | 0.5384 | 0.5400 | -0.001675 | 0.004566 | -0.4 |
| Unlike-cell contact fraction | 40 | 0.5373 | 0.5275 | 0.009751 | 0.006354 | 1.5 |
| Unlike-cell contact fraction | 80 | 0.5359 | 0.5355 | 0.0003960 | 0.007347 | 0.1 |
| Cell-cell contacts | 10 | 293.7 | 303.0 | -9.260 | 1.084 | -8.5 |
| Cell-cell contacts | 40 | 289.2 | 305.3 | -16.08 | 1.059 | -15.2 |
| Cell-cell contacts | 80 | 286.7 | 303.1 | -16.38 | 1.139 | -14.4 |
| Cell-medium contacts | 10 | 184.2 | 192.0 | -7.800 | 0.6980 | -11.2 |
| Cell-medium contacts | 40 | 171.9 | 174.4 | -2.450 | 0.6542 | -3.7 |
| Cell-medium contacts | 80 | 170.0 | 169.9 | 0.01000 | 0.6046 | 0.0 |
| Mean cell area | 10 | 14.55 | 14.81 | -0.2662 | 0.04909 | -5.4 |
| Mean cell area | 40 | 13.27 | 13.31 | -0.04625 | 0.05746 | -0.8 |
| Mean cell area | 80 | 13.00 | 12.91 | 0.09375 | 0.05558 | 1.7 |
| Mean cell perimeter | 10 | 48.23 | 49.87 | -1.645 | 0.1365 | -12.1 |
| Mean cell perimeter | 40 | 46.89 | 49.05 | -2.163 | 0.1350 | -16.0 |
| Mean cell perimeter | 80 | 46.46 | 48.51 | -2.047 | 0.1500 | -13.6 |
| Accepted copies | 80 | 3817.6 | 3870.7 | -53.07 | 7.766 | -6.8 |

### Sorting

| Measurement | MCS | Morphogenesis | Artistoo | Difference | Standard error | Ratio |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Unlike-cell contact fraction | 10 | 0.3242 | 0.3398 | -0.01562 | 0.003182 | -4.9 |
| Unlike-cell contact fraction | 40 | 0.2106 | 0.2047 | 0.005874 | 0.003384 | 1.7 |
| Unlike-cell contact fraction | 80 | 0.1683 | 0.1622 | 0.006045 | 0.003488 | 1.7 |
| Cell-cell contacts | 10 | 254.0 | 267.7 | -13.69 | 1.064 | -12.9 |
| Cell-cell contacts | 40 | 237.4 | 258.4 | -20.94 | 1.395 | -15.0 |
| Cell-cell contacts | 80 | 234.4 | 255.5 | -21.13 | 1.658 | -12.7 |
| Cell-medium contacts | 10 | 201.8 | 208.9 | -7.140 | 1.179 | -6.1 |
| Cell-medium contacts | 40 | 201.8 | 206.3 | -4.480 | 1.569 | -2.9 |
| Cell-medium contacts | 80 | 211.1 | 209.5 | 1.520 | 1.806 | 0.8 |
| Mean cell area | 10 | 13.08 | 13.65 | -0.5750 | 0.05920 | -9.7 |
| Mean cell area | 40 | 11.28 | 11.56 | -0.2869 | 0.05767 | -5.0 |
| Mean cell area | 80 | 11.34 | 11.31 | 0.03704 | 0.06148 | 0.6 |
| Mean cell perimeter | 10 | 44.37 | 46.52 | -2.157 | 0.1241 | -17.4 |
| Mean cell perimeter | 40 | 42.29 | 45.38 | -3.084 | 0.1616 | -19.1 |
| Mean cell perimeter | 80 | 42.49 | 45.37 | -2.879 | 0.1745 | -16.5 |
| Accepted copies | 80 | 3434.8 | 3412.5 | 22.32 | 8.950 | 2.5 |

## Limits

This covers one tissue size, one set of mechanics, two contact matrices, periodic boundaries and 80 MCS. It tests the model as implemented and says nothing about real tissue.

## Repeating it

Artistoo is not on npm under its own name, so clone it from GitHub:

```sh
dotnet run --project tools/Rowles.Morphogenesis.Experiments -c Release -- run experiments/comparison/sorting.json
git clone https://github.com/ingewortel/artistoo artifacts/artistoo
git -C artifacts/artistoo checkout e997d81213a5dcdfc40ad976a18958f412f00cc9
npm install --prefix artifacts/artistoo --no-save --ignore-scripts mersenne-twister@1.1.0
node experiments/comparison/compare.mjs artifacts/artistoo/build/artistoo-cjs.js artifacts/experiments/artistoo-sorting.json
```

Use `control.json` for the other condition.
