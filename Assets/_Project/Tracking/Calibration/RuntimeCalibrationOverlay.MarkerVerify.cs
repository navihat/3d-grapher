using System;
using System.Globalization;
using UnityEngine;

namespace Grapher.Tracking.Calibration
{
    public partial class RuntimeCalibrationOverlay
    {
        /// <summary>Bật hoặc tắt lớp phủ đối chứng 1:1 theo mốc đặc trưng A1.5-Universal v2.</summary>
        public void SetMarkerReferenceOverlayVisible(bool visible)
        {
            _showMarkerReferenceOverlay = visible;
            UpdateMarkerReferenceOverlay();
        }

        /// <summary>Chọn preset mốc đặc trưng marker A1.5-Universal v2 và tự cập nhật L_thực.</summary>
        public void SelectMarkerFeaturePreset(int index)
        {
            var presets = MarkerFeatureSpec.StandardPresets;
            if (presets == null || presets.Length == 0)
            {
                return;
            }

            _selectedFeaturePresetIndex = Mathf.Clamp(index, 0, presets.Length - 1);
            _referenceRealMm = presets[_selectedFeaturePresetIndex].ExpectedMm;
        }

        /// <summary>
        /// Ghi kết quả đo raycast 2 điểm A→B hiện tại vào Bảng 3 theo preset mốc đang chọn.
        /// </summary>
        public bool RecordCurrentRulerMarkerVerification()
        {
            if (_cachedTarget == null || !TryGetCurrentRulerMeasurement(out var m))
            {
                _statusMessage = "Cần đủ 2 điểm A và B để lưu đo đối chứng 2 điểm vào Bảng 3.";
                return false;
            }

            var preset = GetSelectedFeaturePreset();
            var metrics = MarkerFeatureSpec.ComputeRaycastVerification(preset.ExpectedMm, m.DistanceMm);
            if (!metrics.IsValid)
            {
                _statusMessage = "Số đo A→B không hợp lệ để lưu Bảng 3.";
                return false;
            }

            SaveMarkerVerificationSample(preset, MarkerFeatureSpec.MethodRaycast2Point, metrics);
            return true;
        }

        /// <summary>
        /// Ghi kết quả đối chứng trực tiếp bằng mắt qua lớp phủ 1:1 vào Bảng 3 theo preset mốc đang chọn.
        /// </summary>
        public bool RecordVisualMarkerVerification(float observedDeviationMm)
        {
            if (_cachedTarget == null)
            {
                _statusMessage = "Chưa có TargetOrigin để lưu đối chứng mắt vào Bảng 3.";
                return false;
            }

            var preset = GetSelectedFeaturePreset();
            var metrics = MarkerFeatureSpec.ComputeVisualVerification(preset.ExpectedMm, observedDeviationMm);
            if (!metrics.IsValid)
            {
                _statusMessage = "Độ lệch quan sát không hợp lệ để lưu Bảng 3.";
                return false;
            }

            SaveMarkerVerificationSample(preset, MarkerFeatureSpec.MethodVisualOverlay, metrics);
            return true;
        }

        private void DrawMarkerVerificationSection()
        {
            var presets = MarkerFeatureSpec.StandardPresets;
            var preset = GetSelectedFeaturePreset();
            var session = Session;

            GUILayout.Label("Đối chứng mốc chuẩn A1.5-Universal v2 (tỉ lệ 1:1):", _labelStyle);
            if (GUILayout.Button(
                    _showMarkerReferenceOverlay ? "Lớp phủ 1:1: BẬT" : "Lớp phủ 1:1: TẮT",
                    _buttonStyle,
                    GUILayout.Height(30f)))
            {
                SetMarkerReferenceOverlayVisible(!_showMarkerReferenceOverlay);
                _statusMessage = _showMarkerReferenceOverlay
                    ? "Đã bật lớp phủ AR 1:1 (trái 2 cm, đáy 4 cm, phải 2 cm, 4 góc L)."
                    : "Đã tắt lớp phủ AR 1:1.";
            }

            GUILayout.BeginHorizontal();
            for (var i = 0; i < presets.Length; i++)
            {
                var p = presets[i];
                var label = _selectedFeaturePresetIndex == i ? $"[{p.ShortLabel}]" : p.ShortLabel;
                if (GUILayout.Button(label, _buttonStyle, GUILayout.Height(26f)))
                {
                    SelectMarkerFeaturePreset(i);
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Label($"Mốc đang chọn: {preset.Label} (chuẩn {preset.ExpectedMm:F1} mm)", _labelStyle);

            if (TryGetCurrentRulerMeasurement(out var m))
            {
                var rayMetrics = MarkerFeatureSpec.ComputeRaycastVerification(preset.ExpectedMm, m.DistanceMm);
                if (rayMetrics.IsValid)
                {
                    GUILayout.Label(
                        $"Đo 2 điểm: AR {rayMetrics.MeasuredArMm:F1} vs {rayMetrics.ExpectedMm:F1} mm · Sai số {rayMetrics.SignedErrorMm:+0.0;-0.0;0.0} mm ({rayMetrics.ErrorPercent:+0.0;-0.0;0.0}%) · Tỉ lệ {rayMetrics.ScaleRatio:F4}",
                        _labelStyle);
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Lưu đo 2 điểm vào Bảng 3", _buttonStyle, GUILayout.Height(30f)))
                    {
                        RecordCurrentRulerMarkerVerification();
                    }
                    if (GUILayout.Button("Áp bù tỉ lệ", _buttonStyle, GUILayout.Height(30f), GUILayout.Width(86f)))
                    {
                        TryApplyRulerScaleCalibration(preset.ExpectedMm);
                    }
                    GUILayout.EndHorizontal();
                }
            }

            GUILayout.Space(4f);
            var visualPreview = MarkerFeatureSpec.ComputeVisualVerification(preset.ExpectedMm, _selectedVisualErrorMm);
            GUILayout.Label($"Đối chứng mắt qua lớp phủ 1:1: {_selectedVisualErrorMm:F1} mm → {visualPreview.Verdict}", _labelStyle);
            GUILayout.BeginHorizontal();
            for (var i = 0; i < DeviationPresetsMm.Length; i++)
            {
                var presetErr = DeviationPresetsMm[i];
                var label = Mathf.Abs(_selectedVisualErrorMm - presetErr) < 0.01f
                    ? $"[{presetErr:F1}]"
                    : presetErr.ToString("F1", CultureInfo.InvariantCulture);
                if (GUILayout.Button(label, _buttonStyle, GUILayout.Height(26f)))
                {
                    _selectedVisualErrorMm = presetErr;
                }
            }
            GUILayout.EndHorizontal();

            if (GUILayout.Button($"Lưu đối chứng mắt ({_selectedVisualErrorMm:F1} mm) vào Bảng 3", _buttonStyle, GUILayout.Height(30f)))
            {
                RecordVisualMarkerVerification(_selectedVisualErrorMm);
            }

            GUILayout.Space(4f);
            var samples = session.MarkerVerificationSamples;
            GUILayout.Label($"Bảng 3 đã lưu: {samples.Count} mẫu (mốc chuẩn: {presets.Length})", _labelStyle);
            for (var i = 0; i < samples.Count; i++)
            {
                var s = samples[i];
                GUILayout.Label(
                    $"• {s.featureId} · {MarkerFeatureSpec.FormatMethodLabel(s.method)} · {s.signedErrorMm:+0.0;-0.0;0.0} mm · {s.verdict}",
                    _labelStyle);
            }

            GUILayout.Space(4f);
            DrawExportBar();
        }

        private MarkerFeatureSpec.FeaturePreset GetSelectedFeaturePreset()
        {
            var presets = MarkerFeatureSpec.StandardPresets;
            _selectedFeaturePresetIndex = Mathf.Clamp(_selectedFeaturePresetIndex, 0, presets.Length - 1);
            return presets[_selectedFeaturePresetIndex];
        }

        private void SaveMarkerVerificationSample(
            MarkerFeatureSpec.FeaturePreset preset,
            string method,
            MarkerFeatureSpec.VerificationMetrics metrics)
        {
            TryGetCameraMetrics(out var measuredDistCm, out var measuredTiltDeg, out _);
            var trackedMarkers = BuildTrackedMarkersSummary(out var anyTracked, out var selectedMatched);
            var selectedName = FormatTargetMarkerName(_cachedTarget);

            Session.RecordMarkerVerificationSample(new CalibrationReport.MarkerVerificationSample
            {
                featureId = preset.Id,
                featureLabel = preset.Label,
                method = method,
                expectedMm = metrics.ExpectedMm,
                measuredArMm = metrics.MeasuredArMm,
                signedErrorMm = metrics.SignedErrorMm,
                errorMm = metrics.AbsoluteErrorMm,
                errorPercent = metrics.ErrorPercent,
                scaleRatio = metrics.ScaleRatio,
                verdict = metrics.Verdict,
                trackingState = _cachedTarget.CurrentState.ToString(),
                measuredDistanceCm = measuredDistCm,
                measuredTiltDeg = measuredTiltDeg,
                selectedMarker = selectedName,
                trackedMarkers = anyTracked ? trackedMarkers : "None",
                markerMatch = selectedMatched,
                recordedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
            });

            var methodLabel = MarkerFeatureSpec.FormatMethodLabel(method);
            _statusMessage = selectedMatched
                ? $"Đã lưu Bảng 3: {preset.ShortLabel} · {methodLabel} · sai số {metrics.SignedErrorMm:+0.0;-0.0;0.0} mm ({metrics.Verdict})."
                : $"Đã lưu Bảng 3 (CẢNH BÁO LỆCH MARKER: chọn {selectedName}, đang track {trackedMarkers}).";
        }

        private void UpdateMarkerReferenceOverlay()
        {
            var show = _showMarkerReferenceOverlay
                && _cachedTarget != null
                && (_cachedTarget.IsTracked || _isVisible);
            _markerRefOverlay.UpdateVisual(_cachedTarget, show);
        }
    }
}
