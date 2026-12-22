using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Grapher.Tracking.Calibration
{
    public partial class RuntimeCalibrationOverlay
    {
        private void DrawHeader()
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("Hiệu chuẩn & Đo Gate 1", _headerStyle);
            if (GUILayout.Button(_showMiniDistanceHud ? "[HUD]" : "HUD", _buttonStyle, GUILayout.Width(48f)))
            {
                _showMiniDistanceHud = !_showMiniDistanceHud;
            }
            if (GUILayout.Button("X", _buttonStyle, GUILayout.Width(34f)))
            {
                SetOverlayVisible(false);
            }
            GUILayout.EndHorizontal();
        }

        private void DrawTargetSelector()
        {
            var targets = TargetOrigin.ActiveTargets;
            var vuforiaName = _cachedTarget.GetVuforiaTargetName();
            var labelText = string.IsNullOrEmpty(vuforiaName) ||
                string.Equals(vuforiaName, _cachedTarget.TargetId, StringComparison.OrdinalIgnoreCase)
                ? $"Hiệu chuẩn {_cachedTarget.TargetId}"
                : $"Hiệu chuẩn {_cachedTarget.TargetId} ({vuforiaName})";

            GUILayout.BeginHorizontal();
            GUILayout.Label(labelText, _labelStyle);
            if (targets.Count > 1)
            {
                if (GUILayout.Button("<", _buttonStyle, GUILayout.Width(28f)))
                {
                    _autoFollowTrackedMarker = false;
                    _selectedTargetIndex = (_selectedTargetIndex - 1 + targets.Count) % targets.Count;
                    BindTarget(targets[_selectedTargetIndex]);
                }
                if (GUILayout.Button(">", _buttonStyle, GUILayout.Width(28f)))
                {
                    _autoFollowTrackedMarker = false;
                    _selectedTargetIndex = (_selectedTargetIndex + 1) % targets.Count;
                    BindTarget(targets[_selectedTargetIndex]);
                }
            }

            if (GUILayout.Button(_autoFollowTrackedMarker ? "Auto: BẬT" : "Auto: TẮT", _buttonStyle, GUILayout.Width(76f)))
            {
                _autoFollowTrackedMarker = !_autoFollowTrackedMarker;
            }
            GUILayout.EndHorizontal();
        }

        private void DrawGate1Hud()
        {
            var prevColor = GUI.color;
            DrawSignalSummary();

            var state = _cachedTarget.CurrentState;
            switch (state)
            {
                case TrackingState.Tracked:
                    GUI.color = new Color(0.45f, 1f, 0.55f);
                    GUILayout.Label($"Trạng thái: Tracked · Ổn định 1,5s: {ComputeStabilityPercent():F0}%", _labelStyle);
                    break;
                case TrackingState.ExtendedTracked:
                    GUI.color = new Color(1f, 0.85f, 0.35f);
                    GUILayout.Label($"Trạng thái: Extended Tracking · Ổn định: {ComputeStabilityPercent():F0}%", _labelStyle);
                    break;
                default:
                    GUI.color = new Color(1f, 0.45f, 0.45f);
                    GUILayout.Label($"Trạng thái: Mất marker ({state}) · Ổn định: {ComputeStabilityPercent():F0}%", _labelStyle);
                    break;
            }
            GUI.color = prevColor;

            var camMetrics = GetCurrentCameraPaperMetrics();
            if (camMetrics.IsValid)
            {
                GUI.color = (camMetrics.DistanceToOriginCm >= 20f && camMetrics.DistanceToOriginCm <= 40f)
                    ? new Color(0.45f, 1f, 0.55f)
                    : Color.white;
                GUILayout.Label(
                    $"Cách O: {camMetrics.DistanceToOriginCm:F1} cm · Cao H: {camMetrics.PerpendicularHeightCm:F1} cm (chuẩn 20–40)",
                    _labelStyle);

                GUI.color = camMetrics.TiltDegrees <= 60f ? new Color(0.45f, 1f, 0.55f) : new Color(1f, 0.65f, 0.4f);
                GUILayout.Label(
                    $"Lệch ngang: {camMetrics.HorizontalOffsetCm:F1} cm · Góc: {camMetrics.TiltDegrees:F1}° (chuẩn <= 60°)",
                    _labelStyle);
                GUI.color = prevColor;
            }
        }

        private void DrawTabSelector()
        {
            var session = Session;
            GUILayout.BeginHorizontal();
            DrawTabButton(OverlayTab.Calibration, "Hiệu chuẩn");
            DrawTabButton(OverlayTab.DistanceRuler, _isRulerPickMode ? "Thước*" : "Thước đo");
            DrawTabButton(OverlayTab.TrackingMeasure, $"B1 ({session.TrackingSampleCount}/12)");
            DrawTabButton(OverlayTab.AlignmentMeasure, $"B2 ({session.AlignmentSampleCount}/15)");
            GUILayout.EndHorizontal();
        }

        private void DrawTabButton(OverlayTab tab, string title)
        {
            var label = _activeTab == tab ? "[" + title + "]" : title;
            if (GUILayout.Button(label, _buttonStyle, GUILayout.Height(28f)))
            {
                _activeTab = tab;
                _statusMessage = null;
            }
        }

        private void DrawSignalSummary()
        {
            var router = ResolveRouter();
            if (router != null)
            {
                var rootId = router.ActiveTarget != null ? router.TargetId : "—";
                GUILayout.Label($"Bài {router.RequestedId ?? "—"} · Gốc {rootId} · Khóa {router.LockedTarget?.TargetId ?? "tắt"}", _labelStyle);
            }
            var counts = BuildMarkerSignalSnapshot(TargetOrigin.ActiveTargets, _cachedTarget, _signalSnapshot);
            var prevColor = GUI.color;
            GUI.color = counts.Direct > 0 ? new Color(0.45f, 1f, 0.55f) : new Color(1f, 0.78f, 0.3f);
            GUILayout.Label($"Trực tiếp {counts.Direct}/{_signalSnapshot.Count} · Giữ bám {counts.Extended}/{_signalSnapshot.Count}", _labelStyle);
            GUI.color = prevColor;
        }

        private void DrawMarkerSignalBoard()
        {
            var prevColor = GUI.color;
            for (var i = 0; i < _signalSnapshot.Count; i++)
            {
                var sig = _signalSnapshot[i];
                string icon;
                string stateText;
                switch (sig.State)
                {
                    case TrackingState.Tracked:
                        GUI.color = new Color(0.45f, 1f, 0.55f);
                        icon = "●";
                        stateText = "Đang nhận";
                        break;
                    case TrackingState.ExtendedTracked:
                        GUI.color = new Color(1f, 0.85f, 0.35f);
                        icon = "◐";
                        stateText = "Giữ bám";
                        break;
                    default:
                        GUI.color = new Color(0.8f, 0.8f, 0.8f);
                        icon = "○";
                        stateText = "Chưa thấy";
                        break;
                }

                var selectedPrefix = sig.IsSelected ? "[★] " : string.Empty;
                var vuforiaSuffix = string.IsNullOrEmpty(sig.VuforiaName)
                    || string.Equals(sig.VuforiaName, sig.TargetId, StringComparison.OrdinalIgnoreCase)
                    ? string.Empty
                    : $" ({sig.VuforiaName})";
                var rowLabel = $"{selectedPrefix}{icon} {sig.TargetId}{vuforiaSuffix} · {stateText}";

                if (GUILayout.Button(rowLabel, _buttonStyle, GUILayout.Height(24f)))
                {
                    SelectTarget(sig.Target, disableAutoFollow: true);
                }
            }

            GUI.color = prevColor;

            var router = ResolveRouter();
            if (router != null && router.RequestedId != null)
            {
                GUILayout.Label("Chỉ khóa tay được khi đã rời bài.", _labelStyle);
            }
            else if (router != null && _cachedTarget != null)
            {
                var isLockedToAny = router.LockedTarget != null;
                var lockBtnText = isLockedToAny
                    ? $"Đang khóa đồ thị: {router.LockedTarget.TargetId} (Bấm để mở tự động)"
                    : $"Khóa đồ thị theo {_cachedTarget.TargetId}";
                if (GUILayout.Button(lockBtnText, _buttonStyle, GUILayout.Height(26f)))
                {
                    router.SetLockedTarget(isLockedToAny ? null : _cachedTarget);
                    _statusMessage = isLockedToAny
                        ? "Đã mở lại chọn marker tự động theo tâm camera."
                        : $"Đã khóa cứng đồ thị theo {_cachedTarget.TargetId}.";
                }
            }
        }

        /// <summary>
        /// Thu thập trạng thái tín hiệu nhận diện hiện tại của toàn bộ TargetOrigin đang bật.
        /// Tách số marker nhìn thấy trực tiếp khỏi số chỉ còn giữ bám.
        /// </summary>
        public static (int Direct, int Extended) BuildMarkerSignalSnapshot(
            IReadOnlyList<TargetOrigin> targets,
            TargetOrigin selectedTarget,
            List<MarkerSignalInfo> output)
        {
            if (output == null)
            {
                return default;
            }

            output.Clear();
            if (targets == null)
            {
                return default;
            }

            var direct = 0;
            var extended = 0;
            for (var i = 0; i < targets.Count; i++)
            {
                var target = targets[i];
                if (target == null || !target.isActiveAndEnabled)
                {
                    continue;
                }

                var state = target.CurrentState;
                if (state == TrackingState.Tracked)
                {
                    direct++;
                }
                else if (state == TrackingState.ExtendedTracked)
                {
                    extended++;
                }

                output.Add(new MarkerSignalInfo(
                    target: target,
                    targetId: target.TargetId,
                    vuforiaName: target.GetVuforiaTargetName(),
                    state: state,
                    isSelected: target == selectedTarget));
            }

            return (direct, extended);
        }

        /// <summary>
        /// Định dạng chuỗi tóm tắt tín hiệu các marker (ví dụ: "●WS-01 · ◐WS-02 · ○WS-03").
        /// </summary>
        public static string FormatCompactSignalLine(IReadOnlyList<MarkerSignalInfo> signals)
        {
            if (signals == null || signals.Count == 0)
            {
                return "Chưa có marker";
            }

            var sb = new StringBuilder(64);
            for (var i = 0; i < signals.Count; i++)
            {
                if (i > 0)
                {
                    sb.Append(" · ");
                }

                var sig = signals[i];
                var icon = sig.State == TrackingState.Tracked
                    ? '●'
                    : (sig.State == TrackingState.ExtendedTracked ? '◐' : '○');
                sb.Append(icon).Append(string.IsNullOrEmpty(sig.TargetId) ? "-" : sig.TargetId);
            }

            return sb.ToString();
        }

        private void DrawOffsetControls()
        {
            var offset = _cachedTarget.ActiveOriginOffsetMeters;
            var sourceTag = _cachedTarget.HasSavedOverride ? "[Đã lưu]" : "[Mặc định]";
            GUILayout.Label($"Độ lệch O {sourceTag}: X = {offset.x * 1000f:F1} mm, Z = {offset.y * 1000f:F1} mm", _labelStyle);

            GUILayout.BeginHorizontal();
            GUILayout.Label("Bước dịch:", _labelStyle, GUILayout.Width(82f));
            var isHalfMm = Mathf.Abs(_stepMeters - 0.0005f) < 1e-5f;
            if (GUILayout.Button(isHalfMm ? "[0,5 mm]" : "0,5 mm", _buttonStyle))
            {
                _stepMeters = 0.0005f;
            }
            if (GUILayout.Button(!isHalfMm ? "[1,0 mm]" : "1,0 mm", _buttonStyle))
            {
                _stepMeters = 0.001f;
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("↑ (+Z)", _buttonStyle, GUILayout.Width(90f), GUILayout.Height(32f)))
            {
                NudgeOffset(new Vector2(0f, _stepMeters));
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("← (-X)", _buttonStyle, GUILayout.Height(32f)))
            {
                NudgeOffset(new Vector2(-_stepMeters, 0f));
            }
            if (GUILayout.Button("→ (+X)", _buttonStyle, GUILayout.Height(32f)))
            {
                NudgeOffset(new Vector2(_stepMeters, 0f));
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("↓ (-Z)", _buttonStyle, GUILayout.Width(90f), GUILayout.Height(32f)))
            {
                NudgeOffset(new Vector2(0f, -_stepMeters));
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        private void DrawScaleControls()
        {
            var defaultScale = _cachedTarget.DefaultMetersPerUnit > 0f ? _cachedTarget.DefaultMetersPerUnit : 0.01f;
            var activeScale = _cachedTarget.ActiveMetersPerUnit;
            var percent = (activeScale / defaultScale) * 100f;
            var step = Mathf.Max(0.00005f, defaultScale * RelativeScaleStep);

            GUILayout.Label(
                $"Bù tỉ lệ in: {percent:F1}% ({activeScale:F4} m/đv = {activeScale * 100f:F2} cm/đv)",
                _labelStyle);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("- 1%", _buttonStyle, GUILayout.Height(30f)))
            {
                NudgeScale(-step, defaultScale);
            }
            if (GUILayout.Button("+ 1%", _buttonStyle, GUILayout.Height(30f)))
            {
                NudgeScale(step, defaultScale);
            }
            GUILayout.EndHorizontal();
        }

        private void DrawActionButtons()
        {
            var rigVisible = _cachedRig != null && _cachedRig.IsRigVisible;
            if (GUILayout.Button(rigVisible ? "Tắt Rig kiểm chuẩn" : "Bật Rig kiểm chuẩn", _buttonStyle, GUILayout.Height(30f)))
            {
                EnsureRigComponent();
                if (_cachedRig != null)
                {
                    _cachedRig.SetRigVisible(!rigVisible);
                }
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Lưu", _buttonStyle, GUILayout.Height(32f)))
            {
                _cachedTarget.SaveRuntimeCalibration();
                _statusMessage = "Đã lưu cấu hình cho " + _cachedTarget.TargetId + ".";
            }
            if (GUILayout.Button("Mặc định", _buttonStyle, GUILayout.Height(32f)))
            {
                _cachedTarget.ResetRuntimeCalibration(true);
                _statusMessage = "Đã khôi phục mặc định và xóa bản lưu.";
            }
            if (GUILayout.Button("Copy Snapshot", _buttonStyle, GUILayout.Height(32f)))
            {
                CopyQuickSnapshot();
            }
            GUILayout.EndHorizontal();
        }

        private void NudgeOffset(Vector2 deltaMeters)
        {
            var next = _cachedTarget.ActiveOriginOffsetMeters + deltaMeters;
            _cachedTarget.ApplyRuntimeCalibration(next, _cachedTarget.ActiveMetersPerUnit);
            _statusMessage = null;
        }

        private void NudgeScale(float deltaScale, float defaultScale)
        {
            var minAllowed = Mathf.Max(TargetOrigin.MinMetersPerUnit, defaultScale * (1f - RelativeScaleRange));
            var maxAllowed = Mathf.Min(TargetOrigin.MaxMetersPerUnit, defaultScale * (1f + RelativeScaleRange));
            var clamped = Mathf.Clamp(_cachedTarget.ActiveMetersPerUnit + deltaScale, minAllowed, maxAllowed);
            _cachedTarget.ApplyRuntimeCalibration(_cachedTarget.ActiveOriginOffsetMeters, clamped);
            _statusMessage = null;
        }

        // Gate 1 đo khả năng giữ vị trí, bao gồm cả Extended. Không dùng để xác nhận quét mới.
        private string BuildTrackedMarkersSummary(out bool anyTracked, out bool selectedIsActivelyTracked)
        {
            _markerSummaryBuilder.Length = 0;
            anyTracked = false;
            selectedIsActivelyTracked = false;

            var targets = TargetOrigin.ActiveTargets;
            for (var i = 0; i < targets.Count; i++)
            {
                var target = targets[i];
                if (target == null || !target.IsTracked)
                {
                    continue;
                }

                if (anyTracked)
                {
                    _markerSummaryBuilder.Append(", ");
                }

                anyTracked = true;
                var stateTag = target.CurrentState == TrackingState.ExtendedTracked ? "Extended" : "Tracked";
                _markerSummaryBuilder.Append(FormatTargetMarkerName(target))
                    .Append(" [").Append(stateTag).Append(']');

                if (target == _cachedTarget)
                {
                    selectedIsActivelyTracked = true;
                }
            }

            return _markerSummaryBuilder.ToString();
        }

        private static string FormatTargetMarkerName(TargetOrigin target)
        {
            if (target == null)
            {
                return "-";
            }

            var vuforiaName = target.GetVuforiaTargetName();
            if (string.IsNullOrEmpty(vuforiaName) || string.Equals(vuforiaName, target.TargetId, StringComparison.OrdinalIgnoreCase))
            {
                return target.TargetId;
            }

            return $"{target.TargetId}/{vuforiaName}";
        }
    }
}
