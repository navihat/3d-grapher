# PROGRESS REPORT — Week 6

| Item | Content |
| --- | --- |
| Course | Augmented Reality – 20261 |
| Project code | 2615 |
| Project title | 3D Function Grapher on Paper – Plotting 2D/3D function graphs on printed worksheets with AR |
| Design thinking page | https://www.figma.com/board/eeyqr3DnJk9avPdyrD8QcS/Design-thinking---AR-app?node-id=44-218 |
| Members | 1. Trương Văn Thái – 20231627 · 2. Âu Mạnh Hùng – 20231593 · 3. Đào Khánh Duy – 20231583 |
| Reported working period | Week 6/8 (sprint 6) |

## 1. Summary of latest progress

Week 6 focused on joining the modules in `Main.unity` and designing the user flow of the lessons. The team merged 4 pull requests (#46–#49).

Done:
- **Integration (Duy):** `Main.unity` now holds the three worksheets WS-01..03 with their calibration, an automatic selector for the tracked worksheet and Hùng's AR UI. A two-point ruler was added to correct the origin and the scale on the phone.
- **UI and flow (Hùng):** step 3 of the AR UI was revised, and an 8-scene user flow was designed: choose a lesson, predict, scan, observe, review the answers, explore (Figures 1–2).
- **Project (Thái):** GitHub Projects board; team meeting of 13/12 recorded (coordinate axes, radii R and r, new flow, hotspots); sprints 7–8 replanned.

Cumulative progress: end of week 6/8. The product must be finished by 18/12, followed by a test with 10 people from 19/12 to 22/12.

## 2. Review of technical activities

**Activity 1: Task tracking (Thái, PR #46).** Added the issue numbers #31–#45 to the sprint 6 plan, linked the GitHub Projects board and updated the status of the sprint 5 tasks.

**Activity 2: Step 3 of the AR UI (Hùng, PR #47).** The screen is now titled "3 • Quan sát đồ thị 3D", the tab "Lát cắt / Đĩa" became "Đĩa", and the button that opened the integral was replaced by "Đổi trục quay", which goes back to the axis selection. EditMode tests were updated. The branch was rebased on the new folder layout before merging.

**Activity 3: User flow design (Hùng).** The flow is designed for WS-01 in 8 scenes.
- Scene 1 lists the lessons; scene 2 asks 3 prediction questions and moves on only when all are answered.
- Scene 3 scans the whole worksheet marker (4 corners and content, no QR code) and repeats until it is recognised.
- Scenes 4–5 show y = sin x on [0; 2π], let the student choose the Ox axis and show the 3D model.
- Scenes 6–7 go through the 3 questions one by one; a correct choice turns green and a wrong one red.
- Scene 8 returns to the AR model with a slider for the number of discs n.

![Figure 1 – Designed flow, scenes 1–3: choose a lesson, predict, scan (design by Hùng)](flow-scenes-1-3.png)

![Figure 2 – Designed flow, scenes 4–8: observe, check the answers, explore (design by Hùng)](flow-scenes-4-8.png)

**Activity 4: Team meeting and replanning (Thái, PR #48).**
- The app will draw the coordinate axes itself and show the radii R and r as translucent solid shapes.
- New flow: choose one of 3 lessons → answer its questions → scan the matching worksheet, with feedback when the wrong one is scanned.
- Hotspots: the student taps the graph to get the function, the bounds, R and r, then applies the formulas for S and V without help from the app.
- Sprint 6 was reviewed, and sprints 7 and 8 were planned.

**Activity 5: Multi-worksheet tracking (Duy, PR #49).** `ActiveTargetOriginRouter` picks the worksheet to use among WS-01..03. It prefers a `Tracked` target over an `ExtendedTracked` one and keeps the current target while it is still good enough, so the origin does not jump between sheets.

**Activity 6: On-phone calibration ruler (Duy, PR #49).** The calibration overlay now shows the distance from the camera to the paper. A new tab lets the user tap two points A and B on the paper and use the measured segment to correct the origin offset or the print scale.

**Activity 7: `Main.unity` integration (Duy, PR #49).** WS-01..03 carry their own `TargetOrigin` calibrated from `manifest.json`; a `TrackingRig` holds the router and the calibration overlay; `ARMathUI` is wired to the router and to the WS-01 graph. According to the pull request, the axis offset measured on a phone is within 3 mm.

## 3. Personal contribution

Fixed roles for the whole project: Duy – Tracking and marker; Thái – Graphing in AR + AI; Hùng – AR exercises and interaction.

| Member | Work in week 6 | Outputs | Contribution to overall progress |
| --- | --- | --- | --- |
| Member 1: Trương Văn Thái – 20231627 | Projects board and task status; merged Hùng's UI change; recorded the 13/12 meeting; reviewed sprint 6 and planned sprints 7–8; reviewed and merged pull requests; signed the team contract | PR #46, #48; merge of #47, #49; `Docs/sprints`, `Docs/decisions` | A dated plan for the last two weeks and a record of the new flow |
| Member 2: Âu Mạnh Hùng – 20231593 | Revised step 3 of the AR UI; designed the 8-scene user flow | PR #47; flow design (Figures 1–2) | A screen-by-screen design to build the POE flow from |
| Member 3: Đào Khánh Duy – 20231583 | Worksheet selector; calibration ruler; integration of the 3 worksheets and the UI in `Main.unity` | PR #49; `Assets/_Project/Tracking`, `Assets/Scenes/Main.unity` | The first scene that joins Tracking, Graphing and UI |

## 4. Developed code review

### Algorithmic development

- **Choosing the worksheet:** every frame the router takes, in this order: the current target if it is `Tracked`; any other `Tracked` target; the current target if `ExtendedTracked`; any other `ExtendedTracked` target; finally the current or first enabled target.
- **Two-point ruler:** a ray from the camera through the tapped pixel is intersected with the plane of the worksheet, giving A and B in the local coordinates of the target. The vector B − A corrects the origin offset; the ratio between the length measured in AR and the length measured with a real ruler corrects the metres per unit, clamped to a safe range.

### Source code enhanced and/or revised

- Repository: https://github.com/navihat/3d_grapher
- Merged: PR #46 – sprint status (Thái); PR #47 – AR UI step 3 (Hùng); PR #48 – meeting record and sprint 7–8 plan (Thái); PR #49 – multi-worksheet tracking, calibration ruler, `Main.unity` (Duy).
- Tracking: new `ActiveTargetOriginRouter`, `Calibration/PaperDistanceRuler`; extended `RuntimeCalibrationOverlay`, `TargetOrigin`, `CalibrationToolTests`.
- UI: `ARMathUIController`, `ARMathUI.uxml`, `.uss` and their tests.

### Testing result

- **EditMode, PR #47:** 161/161 passed.
- **EditMode, PR #49:** the author reports all tests passing.
- **On a phone:** axis offset within 3 mm after calibration (reported in PR #49).

## 5. TODO

### a) List of tasks to carry out in the next period (14/12 – 20/12, sprint 7)

**Duy – Tracking and marker**

- [ ] Improve the calibration ruler and `Main.unity`
- [ ] Reduce the similarity between WS-01..03; print the official worksheets
- [ ] Build the APK for the internal test, then the evaluation APK `v1.0-eval`

**Thái – Graphing**

- [ ] Draw the coordinate axes and the radii R and r
- [ ] Provide the hotspot data through an interface in Core
- [ ] Script for processing the evaluation data

**Hùng – Exercises and UI**

- [ ] Lesson selection, prediction questions and worksheet check
- [ ] Explanation step, answer grading, hotspot UI and interaction log
- [ ] Pre/post test, Vietnamese SUS and the Google Form

**Whole team**

- [ ] Finalise the content of exercise 1 and the lesson flow
- [ ] Internal test with 2 people; evaluation with 10 people

### b) Milestone

**Next milestone (18/12, finished product):** all 3 exercises run through the new flow on the 2 test phones. Features are complete by 16/12; 17–18/12 are for testing and polishing.

**8-week roadmap**

| Week | Goal | Gate |
| --- | --- | --- |
| 1 | Topic registration, analysis, plan, project setup, team conventions | |
| 2 | Lesson direction: volume of a solid of revolution; learning objectives, exercise flow, MVP scope | |
| 3 | Vuforia, marker v1, tracking module; learning objectives, POE exercises, wireframe |  |
| 4 | Full graphing module; origin calibration; running on Android; 3 exercise types |  |
| 5 | Gate 1 on printed worksheets; two graphs; AR UI flow | **Gate 1 passed** |
| 6 | 3 worksheets and the AR UI joined in `Main.unity`; lesson flow design; sprint 7–8 plan | |
| 7 | New flow, axes, hotspots; finished product on 18/12; start of the evaluation | |
| 8 | Finish the evaluation by noon 22/12; report, demo video, slides; submit before 13:30 on 23/12 | |
