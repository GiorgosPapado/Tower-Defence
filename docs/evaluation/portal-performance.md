# Portal build performance

Browser build served from the local machine (`build/PortalPerf`, Chrome). Targets: wave 8 mean at least 55 fps and 1% low at least 30; cold load to first playable frame at most 10 s at about 20 Mbps; download at most 15 MB.

## How it is measured
`PortalBuilder.BuildPerf` adds the `PORTAL_PERF` define (never shipped). Open `http://localhost:8000/?perf=1` (add `&fast=1` to run at 4x until wave 8), press "Watch the AI play", and read the console lines starting with `PERF`: `page-start-to-first-frame-ms`, one `fps=` line per second during the 60 s window that starts at wave 8, and the final `mean ... 1% low ...` summary. `?dpr=<number>` sets the canvas pixel ratio (default 1) to test whether the frame rate depends on pixel count.

## Baseline: before the portal quality profile (build 12,865,608 bytes)
- Machine: Windows laptop, Chrome on the integrated GPU (ANGLE Intel UHD Graphics, D3D11); an RTX 3060 is present but Chrome does not use it. Integrated graphics is the reference.
- Canvas 1920x799 (viewport 1536x695 CSS pixels at pixel ratio 1.25).
- Load, files cached (no download time): 3914 / 3575 / 3141 ms. Estimated cold load at 20 Mbps: about 5.1 s for 12.86 MB added, so about 8.3 to 9.1 s; not measured with throttling.
- Wave 8, 1x, one run: mean 19.8 fps, 1% low 1.2 fps. Per-second values mostly 19 to 30, maximum 33.
- The 1 to 3 fps dips, about every 28 s, coincide with the tester's screenshot and script polling of the page and are not the game; the 1% low is therefore not usable from this run. The base rate of about 20 to 27 fps fails the target.

## Pass 1: portal quality profile (portal builds only)
Applied by `PortalBuilder` for the duration of a build and then restored, so the website and Windows builds and the committed assets are unchanged.

| Change | Where | Expected effect |
|---|---|---|
| Canvas pixel ratio 1 (was 1.25 here, 2 on many laptops) | Portal page | Fewer pixels: 1920x799 becomes 1536x695, about 36% less fill on this laptop |
| 3D render scale 0.8 (the HUD is not scaled) | URP asset | About 36% fewer scene pixels again; slightly softer 3D |
| Main light shadow map 2048 to 1024, soft shadow quality Medium to Low | URP asset | Cheaper shadow pass and filtering |
| Bloom: quarter-resolution downscale, 4 iterations (was half, 6) | Volume profile | Cheaper post-processing; bloom a little softer |

Not changed: HDR, tonemapping, color adjustments, vignette, FXAA, particles, grass, models, gameplay.

## Re-measurement after pass 1
Build size: see `docs/evaluation/portal-build-size.md`.

| Run | Load to first frame (ms) | Wave 8 mean fps | 1% low fps | Notes |
|---|---|---|---|---|
| 1 | 944 | 77.8 | 37.5 | Per-second 51.8 to 85.9, one second under 55; worst frame 35 ms |
| 2 | not recorded | 74.8 | 41.5 | Per-second minimum 55.6, none under 55 |
| 3 | 981 | 70.9 | 39.8 | Per-second minimum 46.1, four seconds under 55 |

Measured 2026-12-21, same laptop and GPU, canvas 1536x695 (pixel ratio 1), `?perf=1&fast=1` (4x until wave 8, then 1x for the 60 s window), "Watch the AI play". Load times are with files in the browser cache; a first load with a 3424 ms cached time was also seen. Cold load is still the estimate above (about 8 to 9 s at 20 Mbps), not measured with throttling.

Result: passes the wave 8 targets on all three runs (mean at least 55, 1% low at least 30). Download 12.86 MB, under 15 MB.

Checked in the same runs: the scene and HUD text render as before, the AI plays all 8 waves, the "Outpost held" end card shows, no console errors. Audio was not checked by ear.

Measurement note: Chrome slows a tab whose window is covered by another window. An earlier attempt advanced only three waves in 14 minutes while hidden, and the baseline's 1 to 3 fps dips are probably the same effect, so the baseline may understate the old build. Keep the Chrome window uncovered while measuring.

`?dpr=0.5` was not needed and not run.

If the frame rate does not change between `?dpr=1` and `?dpr=0.5`, the limit is the CPU (script and physics), not the GPU, and the next pass looks at the per-frame scripts instead of rendering.

## Phone, 2026-12-27
Samsung SM-S931B, Android 16, Chrome 159, landscape. `build/PortalPerf` of 2026-12-21 served from the laptop over USB, `?perf=1&fast=1&dpr=2`, "Watch the AI play", one run.

| Load to first frame (ms) | Wave 8 mean fps | 1% low fps | Canvas |
|---|---|---|---|
| 939 (partly cached) | 60.5 | 54.8 | 1403x436 |

- No crash and no console exception during the run. The run was much shorter than the 10 minutes asked for by the Phase 12 gate.
- This is a new flagship. The plan asks for a mid-range phone at least 3 years old, so that check stays open.
- At the default pixel ratio of 1 the menu text cannot be read on this phone; at 2 it can.
- The very first load, with the screen off, failed with a cut-off `PortalPerf.framework.js.unityweb` (`ERR_CONTENT_LENGTH_MISMATCH`). A reload worked; the cause is not known.
- Not a real download time, and touch controls were not tested beyond the menu button.
