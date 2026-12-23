# PROGRESS REPORT — Week 5

| Item | Content |
| --- | --- |
| Course | Augmented Reality – 20261 |
| Project code | 2615 |
| Project title | 3D Function Grapher on Paper – Plotting 2D/3D function graphs on printed worksheets with AR |
| Design thinking page | https://www.figma.com/board/eeyqr3DnJk9avPdyrD8QcS/Design-thinking---AR-app?node-id=44-218 |
| Members | 1. Trương Văn Thái – 20231627 · 2. Âu Mạnh Hùng – 20231593 · 3. Đào Khánh Duy – 20231583 |
| Reported working period | Week 5/8 (sprint 5) |

## 1. Progress summary

Week 5 aimed to pass Gate 1 on printed worksheets, add the two-graph case for exercise 3, and start the exercise and UI work in Unity, so that one POE exercise could run end to end on a phone (Gate 2). The team merged 5 pull requests (#15–#19); 2 more are open for review (#27, #28).

Done:
- **Tracking (Duy):** Gate 1 passed on printed sheets. A worksheet and marker pipeline builds WS-01..03 from one data file; all three targets rate 4/5 stars. Detailed measurements for WS-01 on a Pixel 4 XL; the app with NCalc also runs on a second phone (Huawei P40 Pro).
- **UI (Hùng):** the 3-step AR flow (scan worksheet → choose axis → area / solid / disk stack) as a controller that calls Tracking and Graphing only through the Core interfaces, with EditMode tests.
- **Graphing (Thái):** domain check before drawing (functions with a vertical asymptote now show a Vietnamese error instead of spikes); region between two graphs, solid with a hollow core and annulus cross-section for exercise 3 (Figures 1–2). Both are in open pull requests.

Not done: **Gate 2 is not passed.** No POE exercise runs end to end on a phone yet: `Main.unity` does not include the UI, still uses the old calibration of the worksheet, and the Exercises module has no code yet (exercise data, prediction step, grading). These tasks moved to sprint 6.

Cumulative progress: end of week 5/8. Tracking and Graphing are ready for integration; the critical path is now the Exercises module and the `Main.unity` integration before Gate 3 (13/12).

## 2. Technical activities

**Activity 1: Gate 1 measurement toolkit (Duy, PR #15).**
- `CalibrationMeasurementSession` and `CalibrationReport` record Table 1 (distance × angle × hand occlusion) and Table 2 (axis offset), check the Gate 1 thresholds automatically and export JSON, CSV and Markdown.
- The on-device calibration overlay has 3 tabs (calibrate, Table 1, Table 2), a HUD showing which marker is tracked, a warning when the tracked marker does not match, and a separate measurement session per target.
- Unit tests for WS-02/WS-03, the measurement session, file export and target ID sync.

**Activity 2: A1.5 worksheet and marker pipeline (Duy, PR #15).** `Worksheets/source/` builds the worksheet images, the printable PDFs and `manifest.json` (origin offset and scale for each sheet) from `exercises.json` with one command, with Python tests. A new Vuforia database `3D_Grapher` holds `ws-01`, `ws-02`, `ws-03`; all three rate **4/5 stars** on the Vuforia Target Manager.

**Activity 3: Gate 1 results (Duy, PR #15).** Measured on a Google Pixel 4 XL with printed WS-01:

| Criterion | Target | Result |
| --- | --- | --- |
| Marker rating | 4–5 stars | 4/5 stars (WS-01..03) |
| Detection at 20–40 cm, tilt up to 60° | tracked | 8/8 cells at 20–40 cm tracked (also all 4 cells at 60 cm) |
| Axis offset, looking straight | ≤ 2–3 mm | max 3.0 mm (point Ox2) |
| Hand covering a corner | graph stays | stays (Tracked) |

NCalc runs on Android (IL2CPP) without errors: first draw 5.79 ms, then 2.65–2.92 ms on the Pixel 4 XL. A second phone (Huawei P40 Pro, HarmonyOS 4.2) runs the APK and detects the marker.

Review notes: in several "60°" cells the measured angle was only 21–45°; in the hand-occlusion cells the target stayed `Tracked`, so Extended Tracking itself was not exercised; WS-02, WS-03 and the Huawei phone were checked qualitatively, without a full table.

**Activity 4: AR UI flow (Hùng, PR #16).** `ARMathUIController` (UI Toolkit) runs 3 steps: scan the worksheet, choose the rotation axis, then show the area, the solid or the disk stack with sliders for n and the slice position. The controller talks to Tracking and Graphing only through `ITargetOrigin` and `IGraphRenderer` in Core. It still draws a fixed y = x on [0; 2]; loading the function from the exercise data is task S6-08.

**Activity 5: Review fixes (Thái, PR #17, #18).** Moved the UI files into `Assets/_Project/UI/` with their `.meta` files (GUIDs kept); removed a duplicate prototype controller; UI tests now build the UI through a temporary `UIDocument` so that events reach the panel in batch mode (1/5 → 5/5). Fixed the WS-00 scale arrow (it measured π/2 → π instead of 0 → 1). Fixed a wrong expected value in a disk stack test (Graphing 114/114).

**Activity 6: Domain check before drawing (Thái, PR #27, open).** `GraphRenderer.Draw` and `UpdateRange` call `DomainValidator` first; on error they return a Vietnamese message and keep the current graph. The validator now also finds a vertical asymptote that falls **between** two samples (for tan x on [0; 2] no sample hits π/2 exactly): when two neighbouring samples differ by more than 1, f at the midpoint must lie between them, otherwise it reports "Hàm số không liên tục gần x = 1,57 …".

**Activity 7: Two graphs, hollow solid and annulus cross-section (Thái, PR #28, open).** For exercise 3 (y = √x above y = x² on [0; 1]):
- `IGraphRenderer.Draw(upper, lower, a, b, parent)` and `SliceInnerRadius` in Core.
- The region is filled between the two graphs; the lower graph is drawn in orange.
- The solid has an outer surface of radius R = f(x), an inner surface of radius r = g(x) with normals facing the axis (the hollow core), and annulus caps.
- The cross-section at x is an annulus between r and R. Without a lower graph r = 0 and every shape is the same as before, so exercises 1 and 2 are unaffected.
- `DomainValidator.ValidateBetween` requires 0 ≤ g(x) ≤ f(x); the disk stack is not yet supported for two graphs.

![Figure 1 – y = √x and y = x² on [0; 1]: solid with a hollow core (Unity Editor, half solid above the paper)](unity-hollow-solid.png)

![Figure 2 – Cross-section at x = 0.25: annulus with R = 0.5, r = 0.0625 (Unity Editor)](unity-annulus-slice.png)

At x = 0.25 the annulus has area π(R² − r²) ≈ 0.246π, while the formula π(R − r)² that students often write gives ≈ 0.191π. This is the misconception exercise 3 targets.

**Activity 8: Project management (Thái, PR #19).** Rewrote the root `README.md` (problem, module status, setup, running, tests, worksheet pipeline); wrote the sprint 5 review and the sprint 6 plan with the Gate 3 criteria and the critical path; created GitHub Issues #20–#26 for the open tasks; reviewed and merged PR #15–#19.

## 3. Individual contributions

| Member | Work in week 5 | Output | Contribution to overall progress |
| --- | --- | --- | --- |
| Member 1: Trương Văn Thái – 20231627 | Domain check before drawing; two graphs, hollow solid, annulus cross-section; review fixes for PR #15–#16; README, sprint 5 review, sprint 6 plan; Issues; review and merge | PR #17–#19 (merged), #27, #28 (open); `Assets/_Project/Graphing`, `Core/IGraphRenderer.cs`; `README.md`, `sprint-05.md`, `sprint-06.md` | Graphing module covers all 3 exercises; Gate 3 plan |
| Member 2: Âu Mạnh Hùng – 20231593 | 3-step AR UI flow through Core interfaces, with tests | PR #16; `Assets/_Project/UI` | First UI in Unity, base for the POE screens |
| Member 3: Đào Khánh Duy – 20231583 | Gate 1 measurement toolkit; A1.5 worksheet and marker pipeline; Gate 1 measurements on 2 phones; signed the team contract | PR #15; `Assets/_Project/Tracking/Calibration`, `Worksheets/source`, `research-notes.md` | Gate 1 passed; three 4-star worksheets ready to print |

## 4. Code review

### Algorithms

- **Asymptote between samples:** sample f at 401 points on [a; b]. For neighbouring samples (x₀, y₀), (x₁, y₁) with |y₁ − y₀| > 1, evaluate f(m) at m = (x₀ + x₁)/2. A continuous function on a short interval gives f(m) between y₀ and y₁; across a vertical asymptote or a jump f(m) falls outside or is undefined.
- **Hollow solid:** with N samples and M angle segments, outer ring i is (xᵢ, R·sin θⱼ, R·cos θⱼ) with R = |f(xᵢ)|, inner ring i the same with r = |g(xᵢ)|. Each quad between rings i and i + 1 is two triangles; the inner surface uses the opposite winding so its normal faces the axis. Caps at x = a and x = b join the inner and outer ring of the same x.
- **Annulus cross-section:** an inner ring of radius r and an outer ring of radius R at the same x, joined by quads (2 triangles per segment), written in both windings to be visible from both sides. r = 0 collapses the inner ring to the centre and gives the old filled disc.
- **Gate 1 measurement (Duy):** each cell is recorded after the tracking state has been stable for 1.5 s; the axis offset is the distance between the AR tick and the printed tick at O, Ox1, Ox2, Oy1, Oy2.

### Source code added / modified

- Repo: https://github.com/navihat/3d_grapher
- PR #15 – Gate 1 toolkit, A1.5 pipeline, Vuforia database, measurements (Duy). PR #16 – AR UI flow (Hùng). PR #17 – review fixes; PR #18 – disk stack test; PR #19 – README, sprint 5–6 (Thái). Open: PR #27 – domain check; PR #28 – two graphs (Thái).
- New code, Tracking: `Calibration/CalibrationMeasurementSession`, `CalibrationReport`; `RuntimeCalibrationOverlay`, `ManifestOriginSyncWindow`, `TargetOrigin` extended; `Worksheets/source/` (Python).
- New code, UI: `ARMathUIController`, `ARMathUIStep`, `Toolkit/ARMathUI.uxml`, `.uss`.
- Graphing: `DomainValidator` (asymptote between samples, `ValidateBetween`), `SolidGeometry` (inner surface, annulus caps), `CrossSectionGeometry` (annulus), `CurveGeometry` (area between two graphs), `GraphRenderer`, `Sandbox/GraphSandbox` (exercise 3 button).

### Test results

- **EditMode on `main`:** Graphing 114/114, Tracking 16/16, UI 5/5.
- **EditMode with PR #27 + #28:** 161/161 (Graphing 140, Tracking 16, UI 5). New tests check the √x outer ring and x² inner ring, inner normals, annulus caps, the cross-section area π(R² − r²) at x = 0.25, the area between two graphs, `ValidateBetween`, and errors from `Draw` for asymptotes and crossing graphs.
- **Unity Editor:** `GraphRenderer` with the `Graph` prefab draws exercise 3 (Figures 1–2); `SliceRadius` = 0.5 and `SliceInnerRadius` = 0.0625 at x = 0.25; a rebuild with two graphs takes 8.67 ms in the Editor. Not yet measured on a phone.
- **Android:** Gate 1 table on Pixel 4 XL (Activity 3); APK runs on Huawei P40 Pro.
- **Worksheet pipeline:** `pytest` 18/18.

## 5. TODO

### a) Open issues

1. Gate 2 not passed: no POE exercise runs end to end on a phone.
2. `Main.unity` uses `ws-01` but still has the old calibration (offset (−16.5; −18) mm, scale 0.01): the graph is about 12–13 mm off the origin and 10% off in scale. The correct values are in `DuyTest.unity`.
3. The pipeline QA reports 39–42% ORB similarity between WS-01..03 (threshold 15%), because all three share the A1.5 corner frame; one sheet may be detected as another.
4. Gate 1 gaps: real 60° tilt, true Extended Tracking (target leaves `Tracked`), and full tables for WS-02/03 and the second phone.
5. The UI draws a fixed y = x; no exercise data, prediction step, grading or interaction log yet.
6. Rebuild time while dragging the n and slice sliders not yet measured on a phone; the disk stack does not support two graphs.
7. No confirmation from the lecturer on the lesson direction; the GitHub Projects board is not set up (Issues are); Hùng has not signed the team contract.

### b) Next period (sprint 6, 07/12 – 13/12)

**Duy – Tracking and markers**

- [ ] Copy the `ws-01` calibration from `DuyTest.unity` to `Main.unity`; re-measure with Main
- [ ] Reduce the similarity between WS-01..03 below 15% while keeping 4–5 stars
- [ ] Add `ws-02`, `ws-03` and Hùng's UI prefab to `Main.unity`
- [ ] Print the official WS-01..03; build the APK for the internal test

**Thái – Graphing**

- [ ] Get PR #27 and #28 reviewed and merged
- [ ] Measure rebuild time while dragging the sliders on a phone
- [ ] Projects board; lecturer confirmation

**Hùng – Exercises and UI**

- [ ] UI prefab in `Sandbox/HungTest.unity`
- [ ] Exercise data (ScriptableObject) for 3 exercises; load the function of the tracked worksheet
- [ ] Prediction step (lock the AR model until submitted) and Explanation step
- [ ] Answer input and grading that points to the wrong step (three errors in LO5)
- [ ] Interaction log (anonymous); Vietnamese SUS and pre/post test

**Whole team**

- [ ] Internal test with 2 people outside the team
- [ ] Decide which features to cut after Gate 2 (math keyboard, Oy axis, free function input, OCR)

### c) Milestones

**Gate 1 (stable marker tracking):** passed in week 5 with the measurements in Activity 3; gaps listed in TODO a) 4.

**Gate 2 (core features frozen):** not passed. Graph, area, solid, disk stack and cross-section work; no POE exercise runs end to end on a phone. Unfinished features are cut rather than delayed (see sprint 6).

**Gate 3 (13/12, ready for testing):** an APK built from `Main.unity` runs all 3 printed worksheets WS-01..03, each through Predict → Observe → Explain → submit, and 2 people outside the team finish at least one exercise without help.

**8-week roadmap**

| Week | Goal | Gate |
| --- | --- | --- |
| 1 | Topic registration, analysis, plan, project setup, team conventions | |
| 2 | Lesson direction: volume of solids of revolution; learning objectives, exercise flow, MVP scope | |
| 3 | Vuforia, marker v1, tracking module; learning objectives, POE exercises, wireframe | Gate 1 missed |
| 4 | Full graphing module; origin calibration; runs on Android; 3-type exercise set | Gate 1 not measured |
| 5 | Gate 1 on printed sheets; two graphs; AR UI flow | **Gate 1 passed**, Gate 2 not passed |
| 6 | 3 POE exercises on `Main.unity`; official worksheets; internal test | **Gate 3:** ready for testing |
| 7 | Evaluation with 5–10 classmates: pre-test → learn with the app → post-test + SUS | |
| 8 | Data analysis, report, demo video, slides; submit before 13:30 on 23/12 | |
