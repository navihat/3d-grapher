# PROGRESS REPORT

| Field | Content |
| --- | --- |
| Course | Augmented Reality – 20261 |
| Project code | 2615 |
| Project title | 3D Function Grapher on Paper |
| Design thinking page (Figma) | https://www.figma.com/board/eeyqr3DnJk9avPdyrD8QcS/Design-thinking---AR-app?node-id=44-218 |
| Members | 1. Trương Văn Thái – 20231627 · 2. Âu Mạnh Hùng – 20231593 · 3. Đào Khánh Duy – 20231583 |
| Reported working period | Week 4 of 8 (sprint 4) |

## 1. Summary of latest progress

Week 4 focused on recovering the delay from week 3: the graphing module went from no code to running on a phone. The team merged 9 pull requests (#4–#7, #10, #12–#14).

What was delivered:
- **Graphing (Thái):** a textbook-style expression parser built on NCalc; the curve y = f(x), the shaded region and the solid of revolution around Ox; domain checking; splitting the curve at discontinuities; a stack of n disks (n = 4…32) and a cross-section at x; the `Graph` prefab and the `ThaiTest` sandbox scene.
- **Tracking (Duy):** a new target `ws-01`; a toolkit for calibrating the origin O (in the Editor and on the device); the `Graph` prefab placed in the Main scene; an APK running on a Pixel 4 XL.
- **Lesson (Hùng):** the POE exercise set was rewritten as 3 exercises, one per problem type, and recorded in `DECISIONS.md`.

For the first time, the region and the solid of revolution appear on the worksheet through a phone camera (Figure 2).

What is not done: Gate 1 has not been formally assessed. The marker star rating is not recorded, the tracking and axis-offset tables have not been measured again, and the phone test scanned the worksheet shown on a laptop screen rather than a printed sheet. The exercise and UI part in Unity (exercise data, POE screens, math keyboard, grading) has not started.

Cumulative progress: end of week 4 of 8. The graphing module has caught up with the plan. Tracking still needs the Gate 1 measurements. The exercise and UI module is now the main delay before Gate 2.

## 2. Review of technical activities

**Activity 1: Module structure and graphing interface (Thái, PR #4).** Added the `Grapher.Graphing`, `Grapher.Exercises` and `Grapher.UI` assemblies following the dependency direction Core ← Tracking, Graphing ← Exercises, UI. Fixed the `IGraphRenderer` interface in `Core` with `Draw`, `UpdateRange`, `SetParameter`, `SetLayerVisible` and `Clear`. Each call returns `null` on success, or an error message in Vietnamese to show to the student. The exercise module calls graphing only through this interface, so it does not depend on the drawing code.

**Activity 2: Textbook-style expression parser (Thái, PR #5).** Uses NCalc 1.3.8 (a single DLL with no dependencies, stored through Git LFS). Students write expressions the way the textbook does, so a preprocessing step (a recursive-descent parser) translates them into fully parenthesised NCalc syntax. Supported forms: `2x`, `sin x`, `sin 2x`, `sin²x`, `x²`, `|x|`, `√x`, `0,5x`, π, e, and the characters `− × ÷`; `-2^2 = -4` and `2^3^2 = 512` follow mathematical precedence (in NCalc 1.3.8, `^` is XOR). Syntax errors return a message in Vietnamese.

**Activity 3: Curve, shaded region and solid of revolution (Thái, PR #5).** The paper lies on the XZ plane of `GraphRoot`; a point (x, y) is placed at (x, small lift, y) in centimetres. The curve uses 200 samples. The region is a triangle strip between the curve and Ox. The solid rotates |f(x)| around Ox and has two end caps; the sweep angle is 180° to show only the half above the paper, or 360° for the full solid. Vertex arrays and meshes are allocated once, so changing the bounds or a coefficient only overwrites vertices and never creates a new mesh.

**Activity 4: Domain check and discontinuities (Thái, PR #6).** `DomainValidator` samples f on [a; b] and reports the first failing point, e.g. "Hàm số không xác định tại x = -0,5 thuộc đoạn [-0,5; 4]" ("the function is undefined at x = −0.5 in [−0.5; 4]"). The f ≥ 0 condition is only enforced for the solid, so the area of sin x on [0; 2π] stays valid. The curve is split at NaN/∞ and at jumps (a midpoint check when |Δy| is large); each piece is drawn with one of 8 pre-created LineRenderers. The sandbox scene has buttons to pick sample functions, sliders for the coefficient k and the bounds a, b, and shows the rebuild time for measuring on a real device.

**Activity 5: Graph prefab and sandbox scene (Thái, PR #10).** The `Graph` prefab has three layers, Curve / Area / Solid, with 3 URP materials (red line; transparent region and solid). In the `Sandbox/ThaiTest` scene the ImageTarget width is set to 0.297 m, `GraphRoot` is scaled by 0.01 (1 unit = 1 cm), and the origin O is taken from the coordinates in the marker generator script.

**Activity 6: Stack of n disks and cross-section at x (Thái, PR #12).** These two views help students move from a Riemann sum to the integral V = π∫f(x)²dx:
- **Disk stack:** [a; b] is split into n thin disks; disk i has the radius of f at its midpoint (midpoint rule). A slider sets n from 4 to 32. The mesh is preallocated for 32 disks and unused disks become degenerate triangles, so moving the slider allocates no new memory.
- **Cross-section:** a disc perpendicular to Ox at x with radius f(x); a slider moves the slice and shows the radius value.

![Figure 1 – y = √x on [0; 4]: a stack of 16 disks approximating the solid of revolution (Unity, ThaiTest scene)](unity-disk-stack-sqrt.png)

Figure 1: y = √x on [0; 4], with 16 disks over the transparent solid of revolution. The steps of the disk stack follow the surface of the solid and get smaller as n increases.

**Activity 7: Origin calibration toolkit and Main scene integration (Duy, PR #13).**
- `TargetOrigin` gains a default origin offset and scale, plus a runtime calibration API (apply, save, reset).
- `CalibrationManifest` reads a `manifest.json` describing the worksheets; `CalibrationPersistence` saves calibration per target in `PlayerPrefs` and clears it when the default configuration in the APK changes.
- `CalibrationTestRig` builds the Gate 1 check: a cross at O, Ox/Oy axes with 1 cm ticks, and a 1×1×1 cm cube at (1, 1).
- `RuntimeCalibrationOverlay`: a hidden tuning panel on the device (triple tap in the top-right corner, or F9 in the Editor).
- In the Editor: a window that syncs origins in bulk from the manifest, and picking O directly in the Scene view with a 1 cm grid.
- Main scene: switched to the `ws-01` target (0.18 m wide), origin O at (−1.65 cm; −1.8 cm) from the target centre, `Graph` prefab under `GraphRoot`, plus an occlusion object.
- The Vuforia licence key was removed from `VuforiaConfiguration.asset` in the repository; each developer keeps their own key locally.

**Activity 8: First test on a phone (Duy).** An APK built from the Main scene runs on a Pixel 4 XL. The phone recognises worksheet ws-01 and builds the region and the solid of revolution anchored at the origin O of the printed axes (Figure 2). This also confirms that NCalc works on Android (IL2CPP). Two notes:
- The worksheet was shown on a laptop screen, not printed.
- The app draws the prefab's default expression (y = x, hence a cone), not the y = √x of worksheet ws-01. The Main scene does not yet set the expression per worksheet; the exercise data will take over this.

![Figure 2 – Test on a Pixel 4 XL: solid of revolution anchored on worksheet ws-01](android-ws01.png)

**Activity 9: Revised POE exercise set (Hùng, PR #14).** The 4 exercises from week 3 were reduced to 3, one per problem type in Lesson 13 (Grade 12, Kết nối tri thức textbook), and recorded in `DECISIONS.md`:

| # | Type | Function, bounds | Textbook source | Answer |
| --- | --- | --- | --- | --- |
| 1 | Area, one graph and Ox | y = sin x, [0; 2π] | Example 2 | S = 4 (∫f = 0) |
| 2 | Volume of a solid of revolution | y = 2x − x², [0; 2] | Exercise 4.17 | V = 16π/15 |
| 3 | Area and volume, two graphs | y = √x and y = x², [0; 1] | Exercise 4.15d | S = 1/3; V = 3π/10 |

The learning objectives now also cover the area between two graphs and hollow solids (washer-shaped cross-sections). MT5 lists three common mistakes for grading: dropping the absolute value, forgetting to square the radius, and writing π(f − g)² instead of π(f² − g²). Each exercise has 3 prediction questions; the AR model unlocks only after the student submits the predictions.

**Activity 10: Learning-theory justification (Thái, PR #7).** Added a section to `learning_design.md` linking each feature to theory:
- Multiple representations (Ainsworth): the printed sheet and the AR solid share the same axes; the disk stack links the Riemann sum to the integral.
- Multimedia learning (Mayer): 5 principles — spatial/temporal contiguity, signalling, coherence, segmenting.
- POE (White & Gunstone): the model stays locked until predictions are submitted.

It includes a feature → theory → objective table and 8 references.

**Activity 11: Project management (Thái).** Wrote the sprint 4 plan; submitted the week 3 report; added CODEOWNERS per module; reviewed and merged the pull requests of the week.

## 3. Personal contribution

Fixed roles for the whole project: Duy – Tracking and marker; Thái – Graphing in AR + AI; Hùng – AR exercises and interaction.

| Member | Work in week 4 | Output | Contribution to overall progress |
| --- | --- | --- | --- |
| Member 1: Trương Văn Thái – 20231627 | Graphing module: interface, parser, curve, region, solid of revolution, domain check, discontinuities, disk stack, cross-section; prefab and sandbox scene; learning-theory justification; sprint 4 plan, week 3 report, reviews and merges | PR #4–#7, #10, #12; `Assets/_Project/Graphing`, `Core/IGraphRenderer.cs`; `learning_design.md` (theory section); `sprint-04.md` | Recovered the week 3 delay; the graphing module is ready for Tracking and Exercises to use |
| Member 2: Âu Mạnh Hùng – 20231593 | Rewrote the exercise set as 3 problem types; updated learning objectives and common mistakes; recorded the set in `DECISIONS.md` | PR #14; `learning_design.md`, `DECISIONS.md` | Fixed the exercise content that exercise data, grading and UI will be built on |
| Member 3: Đào Khánh Duy – 20231583 | Target ws-01; origin calibration toolkit (Editor + device) with tests; `Graph` prefab integrated into the Main scene; licence key removed from the repository; APK built and tested on a Pixel 4 XL | PR #13; `Assets/_Project/Tracking/Calibration`, `Tracking/Editor`; `Main.unity` | First graph shown on the worksheet through a phone; tools to measure and correct the offset for Gate 1 |

## 4. Developed code review

### Algorithmic development

- **Expression preprocessing:** recursive-descent parser by precedence: addition/subtraction → multiplication/division (including implicit products `2x`, `x(x+1)`) → unary minus → power (right-associative) → ², ³ → number/variable/function/parentheses/absolute value. A function written without parentheses takes the following product as its argument: `sin 2x` = sin(2x), `sin x cos x` = sin(x)·cos(x). The output is fully parenthesised NCalc, so it does not depend on NCalc's operator precedence. Conventions: `1/2x` = (1/2)·x, `√2x` = √(2x).
- **Solid of revolution:** with N samples x₀…x_N and M angle segments, ring i has vertices (xᵢ, r·sin θⱼ, r·cos θⱼ) with r = |f(xᵢ)| and θⱼ = j·sweep/M. Strips containing a NaN/∞ sample are skipped.
- **Disk stack (midpoint rule):** for n disks on [a; b], Δx = (b − a)/n, disk i spans [a + iΔx; a + (i+1)Δx] with radius rᵢ = |f(a + (i + ½)Δx)|. The total Σ π rᵢ² Δx tends to V = π∫f² as n grows.
- **Curve splitting:** a piece ends at NaN/∞, when |y| > yMax (the end point is interpolated at ±yMax), or when |Δy| is large and the midpoint does not lie between the two ends (a jump).
- **Origin calibration:** the origin of `GraphRoot` = default offset from the manifest + runtime correction saved per `targetId`. Saved corrections are cleared when the signature of the default configuration in the APK changes, so a new build never uses old values.

### Source code enhanced and/or revised

- Repository: https://github.com/navihat/3d_grapher
- PR #4 – asmdefs and `IGraphRenderer`; PR #5 – NCalc, parser, curve, region, solid; PR #6 – domain check, discontinuities; PR #7 – learning-theory justification; PR #10 – `Graph` prefab, `ThaiTest` scene; PR #12 – disk stack, cross-section (Thái). PR #13 – origin calibration, Main integration (Duy). PR #14 – revised POE exercise set (Hùng).
- New code, Graphing: `ExpressionPreprocessor`, `CompiledFunction`, `DomainValidator`, `CurveGeometry`, `SolidGeometry`, `DiskStackGeometry`, `CrossSectionGeometry`, `GraphRenderer`, `Sandbox/GraphSandbox`.
- New code, Tracking: `Calibration/CalibrationManifest`, `CalibrationPersistence`, `CalibrationTestRig`, `RuntimeCalibrationOverlay`; `Editor/ManifestOriginSyncWindow`, `TargetOriginEditor`; extended `TargetOrigin`.

### Testing result

- **EditMode, Graphing:** 113/114 tests pass (NCalc smoke tests, 59 parser expressions including the 4 functions of the exercise set, curve, solid, domain check, disk stack). The failing test is `DiskStackGeometryTests.Fill_MidpointRadii_PlacesFourDisksAcrossInterval`: the error is in the test's expected value (the right edge of the 3rd disk is written as 4 but should be 3); the disk-building code is correct. The test will be fixed in week 5.
- **EditMode, Tracking:** 10/10 tests pass.
- **Editor:** the curve, region, solid and disk stack are built correctly for √x on [0; 4] (Figure 1).
- **Android:** runs on a Pixel 4 XL, recognises worksheet ws-01 and builds the solid anchored at O (Figure 2). Not yet done: numeric offset measurement, a test on a printed sheet, a second device, and rebuild timing while dragging sliders on the device.

## 5. TODO

### a) List of remaining issues

1. Gate 1 not formally assessed: no star rating for marker ws-01, the tracking table (distance × angle × hand occlusion) and the axis offset have not been measured again with the 1 cm test rig, and no test on a printed sheet yet.
2. The Main scene draws the prefab's default expression (y = x) instead of the function of worksheet ws-01 (y = √x).
3. Exercise 3 of the new set needs two graphs and a washer-shaped cross-section; the graphing module currently supports a single function f.
4. `DomainValidator` is not yet called from `GraphRenderer.Draw`, so the region and solid of functions with asymptotes still show spikes.
5. One disk-stack test has a wrong expected value (see section 4).
6. The exercise and UI part in Unity has not started: exercise data, loading an exercise, POE flow, math keyboard, grading, interaction log. The wireframe is not updated for the 3-type exercise set.
7. Not done: GitHub Projects board; Vietnamese SUS and pre/post test forms; lecturer confirmation of the lesson direction; finalising team conventions and signing the team contract.

### b) List of tasks to carry out in the next period (sprint 5)

**Thái – Graphing**

- [ ] Support two graphs: region between f and g, hollow solid, washer cross-section (for Exercise 3)
- [ ] Call `DomainValidator` in `Draw`; fix the disk-stack test
- [ ] Measure rebuild time while dragging the n and slice sliders on a real device
- [ ] GitHub Projects board

**Duy – Tracking and marker**

- [ ] Record the star rating of ws-01 in Vuforia Target Manager
- [ ] Print the worksheet; measure the tracking table and axis offset again with the 1 cm test rig; confirm Extended Tracking under hand occlusion
- [ ] Set the expression per worksheet in the Main scene (temporary, until exercise data exists)
- [ ] Test the APK on a second Android device

**Hùng – Exercises and UI**

- [ ] Exercise data (ScriptableObject) for the 3 exercises; load an exercise and draw it through `IGraphRenderer`
- [ ] POE flow screens: predictions must be submitted before the solid is shown
- [ ] Update the wireframe for the 3-type exercise set
- [ ] Math keyboard and grading that points out the wrong step (the three mistakes in MT5)
- [ ] Vietnamese SUS and pre/post test forms

**Whole team**

- [ ] Assess Gate 1 on a printed worksheet
- [ ] Gate 2: freeze core features; cut whatever is not finished
- [ ] Get lecturer confirmation; sign the team contract

### c) Milestone

**Gate 1 (stable marker tracking):** passed when all 4 conditions hold on a real Android phone with a printed worksheet:

1. The marker scores 4–5 stars in Vuforia Target Manager.
2. The worksheet is recognised at 20–40 cm with up to 60° tilt.
3. The origin O and axes of the AR graph match the printed axes (offset at most 2–3 mm when viewed head-on).
4. With a hand covering one corner of the sheet, the graph stays visible.

This week the integration is in place (the graph appears on the worksheet through a phone) together with the 1 cm test rig for measuring; the measurements for all 4 conditions are still missing.

**Gate 2 (freeze core features):** the graph, region, solid, disk stack, cross-section and at least one POE exercise run end to end on a phone. Unfinished features are cut.

**8-week roadmap**

| Week | Goal | Gate |
| --- | --- | --- |
| 1 | Topic registration, analysis, plan, project setup, team conventions | |
| 2 | Lesson direction: volume of solids of revolution; learning objectives, exercise flow, MVP scope | |
| 3 | Vuforia, marker v1, tracking module; learning objectives, POE exercises, wireframe | Gate 1 missed |
| 4 | Full graphing module (curve, region, solid, disk stack, cross-section); origin calibration; running on Android; 3-type exercise set | Gate 1 not yet measured |
| 5 | Measure Gate 1; two graphs; exercise data and POE screens; integrate the 3 modules | **Gate 2:** freeze core features |
| 6 | All 3 POE exercises; final printed worksheets; internal testing | **Gate 3:** ready for user testing |
| 7 | Evaluation with 5–10 classmates: pre-test → learning with the app → post-test + SUS | |
| 8 | Data analysis, report, demo video, slides; submit before 13:30 on 23/12 | |
