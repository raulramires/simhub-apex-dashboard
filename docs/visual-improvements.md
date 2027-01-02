# Phase 3 visual improvements

Audit baseline [8d12aa4](https://github.com/raulramires/simhub-apex-dashboard/commit/8d12aa4). This is the visual plan, separate from the general improvement backlog. Numbers are stable audit IDs. Both displays are in scope unless specified. Measurements use the Apex Display font and static colors. Hardware validation remains separate.

## 3A — Readability and warnings

Phase 3A test builds included Road DT8 1.39.2 and Waykron 1.22.2, Oval DT8 1.1.5 and Waykron 1.1.6, Rally Waykron 1.3.2. Rally DT8 already fits GO in the center. Local package checks passed.

- 03 Road — Neutral gray for unavailable live delta. Preserve valid positive, negative and zero colors.
- 04 Road — Dim missing setting values while preserving active zeroes, assigned colors and alternate controls.
- 05 Road Waykron — Fit long alternative values such as 100.25 (197 px at size 60 in 184 and 192 px fields).
- 09 Oval — White PIT BOX caption on red STOP. Original and Carbon were 2.5 to 1. White gives 4.76 to 1.
- 10 Oval — White FUEL (L) caption during low fuel. Preserve theme colors otherwise.
- 11 Oval Waykron — Reduce three-digit pit speeds. 100.0 previously used 219 of 221 px.
- 12 Oval Waykron — Enlarge pit access badges without covering the dial, flags or incident count.
- 16 Oval Waykron — Compact long lap counts including 1000 / 1000 and estimated totals.
- 18 Rally Waykron — Fit GO in the 340 px Original center at launch RPM. Keep countdown digits large.

## 3B — Visual consistency • implemented

Road DT8 1.39.3, Road Waykron 1.22.3, Oval DT8 1.1.6 and Oval Waykron 1.1.7. Plugin 1.3.10 refreshes DT8 Oval thumbnails and supports inline strip alignment and non-text geometry in Road previews. The revised Road popup retains the full original width.

- [x] 01 Road — Review brightness of AIR, TRACK and SURFACE captions.
- [x] 02 Road Waykron — Redistribute condition readings vertically.
- [x] 06 Road DT8 — Balance label and value spacing in the settings strip. Keep the wider BB cell.
- [x] 07 Road and Oval — Preview a shared low-fuel warning style.
- [x] 08 Road — Improve the clarity of M.DRY, V.WET and X.WET.
- [x] 13 Oval — Center and enlarge PIT EXIT when distance clears.
- [x] 14 Road and Oval — Harmonize BB and BRAKE BIAS popups.
- [x] 15 Oval DT8 — Compare secondary captions at 17 and 19 px.

## 3C — Rally refinement • implemented

- [x] 17 Check Center Out shadow on both devices, especially Forest and Apex Lime. White over Apex Lime at 85% measures 1.2 to 1 before shadow. Benchmark any stronger shadow.
- [x] 19 Try a compact split backdrop that leaves RPM bands visible.
- [x] 20 Review countdown, GO, STAGE COMPLETE and STOP BY MARSHAL as a set.

Rally DT8 1.3.2 and Waykron 7 1.3.3 use a native centered shadow instead of a hard outline. A local WPF RenderTargetBitmap comparison of three text fields (48 timed frames per case, median) measured DT8 2.46 to 2.86 ms and Waykron 4.77 to 5.43 ms. These are synthetic software rendering times, not SimHub frame rates. Verify readability and speed on hardware before release.

## Device validation

Check both native resolutions, five Road and Oval themes and six Rally layouts with six palettes. Use replay and live telemetry for motion, real shadow rendering, rapid transitions, pit guidance and simultaneous alerts. Preserve subtle panel contrast, gauge artwork, shift thresholds and default layouts. Compare overhead using the same telemetry before and after changes.
