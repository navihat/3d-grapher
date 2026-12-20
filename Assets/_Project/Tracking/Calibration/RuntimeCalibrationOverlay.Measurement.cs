using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Grapher.Tracking.Calibration
{
    public partial class RuntimeCalibrationOverlay
    {
        private void DrawTrackingMeasureTab()
        {
            var session = Session;
            var distances = CalibrationMeasurementSession.StandardDistancesCm;
            var conditions = CalibrationMeasurementSession.StandardConditions;

            GUILayout.Label("1. Chọn cự ly (cm):", _labelStyle);
            GUILayout.BeginHorizontal();
            for (var i = 0; i < distances.Length; i++)
            {
                var dist = distances[i];
                var doneAtDist = CountRecordedAtDistance(session, dist);
                var text = $"{dist}cm ({doneAtDist}/{conditions.Length})";
                if (_selectedDistanceIndex == i)
                {
                    text = "[" + text + "]";
                }
                if (GUILayout.Button(text, _buttonStyle, GUILayout.Height(28f)))
                {
                    _selectedDistanceIndex = i;
                }
            }
            GUILayout.EndHorizontal();

            var activeDistance = distances[_selectedDistanceIndex];
            GUILayout.Label("2. Chọn góc nghiêng / che tay:", _labelStyle);
            GUILayout.BeginHorizontal();
            for (var i = 0; i < conditions.Length; i++)
            {
                var cond = conditions[i];
                var recorded = session.FindTrackingSample(activeDistance, cond) != null;
                var shortLabel = cond == CalibrationMeasurementSession.ConditionHandCover ? "Che tay" : cond;
                var label = (recorded ? "✓ " : string.Empty) + shortLabel;
                if (_selectedConditionIndex == i)
                {
                    label = "[" + label + "]";
                }
                if (GUILayout.Button(label, _buttonStyle, GUILayout.Height(28f)))
                {
                    _selectedConditionIndex = i;
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Label("3. Ghi chú nhanh:", _labelStyle);
            GUILayout.BeginHorizontal();
            for (var i = 0; i < QuickNotes.Length; i++)
            {
                var label = string.IsNullOrEmpty(QuickNotes[i]) ? "Trống" : QuickNotes[i];
                if (_selectedNoteIndex == i)
                {
                    label = "[" + label + "]";
                }
                if (GUILayout.Button(label, _buttonStyle, GUILayout.Height(26f)))
                {
                    _selectedNoteIndex = i;
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            var existing = session.FindTrackingSample(activeDistance, conditions[_selectedConditionIndex]);
            if (existing != null)
            {
                GUILayout.Label(
                    $"Đã lưu ô này: {existing.trackingState} ({existing.stabilityPercent:F0}%, {existing.measuredDistanceCm:F1}cm / {existing.measuredTiltDeg:F0}°) [{existing.trackedMarkers}]",
                    _labelStyle);
            }

            if (GUILayout.Button($"Ghi mốc B1 ({activeDistance} cm · {conditions[_selectedConditionIndex]})", _buttonStyle, GUILayout.Height(34f)))
            {
                RecordCurrentTrackingSample(activeDistance, conditions[_selectedConditionIndex], QuickNotes[_selectedNoteIndex]);
            }

            GUILayout.Space(4f);
            DrawExportBar();
        }

        private void DrawAlignmentMeasureTab()
        {
            var session = Session;
            var angles = CalibrationMeasurementSession.StandardViewAngles;
            var points = CalibrationMeasurementSession.StandardCheckPoints;

            GUILayout.Label("1. Góc nhìn:", _labelStyle);
            GUILayout.BeginHorizontal();
            for (var i = 0; i < angles.Length; i++)
            {
                var angle = angles[i];
                var count = CountRecordedAtAngle(session, angle);
                var label = $"{angle} ({count}/{points.Length})";
                if (_selectedViewAngleIndex == i)
                {
                    label = "[" + label + "]";
                }
                if (GUILayout.Button(label, _buttonStyle, GUILayout.Height(28f)))
                {
                    _selectedViewAngleIndex = i;
                }
            }
            GUILayout.EndHorizontal();

            var activeAngle = angles[_selectedViewAngleIndex];
            GUILayout.Label("2. Điểm kiểm tra trên phiếu:", _labelStyle);
            GUILayout.BeginHorizontal();
            for (var i = 0; i < points.Length; i++)
            {
                var pt = points[i];
                var recorded = session.FindAlignmentSample(activeAngle, pt.Name) != null;
                var label = (recorded ? "✓ " : string.Empty) + pt.Name;
                if (_selectedPointIndex == i)
                {
                    label = "[" + label + "]";
                }
                if (GUILayout.Button(label, _buttonStyle, GUILayout.Height(28f)))
                {
                    _selectedPointIndex = i;
                }
            }
            GUILayout.EndHorizontal();

            var activePoint = points[_selectedPointIndex];
            var scaleCm = (_cachedTarget.ActiveMetersPerUnit > 0f ? _cachedTarget.ActiveMetersPerUnit : 0.01f) * 100f;
            GUILayout.Label(
                $"Điểm {activePoint.Name}: đơn vị ({activePoint.XUnits:F0}; {activePoint.YUnits:F0}) = ({activePoint.XUnits * scaleCm:F2}; {activePoint.YUnits * scaleCm:F2}) cm trên giấy",
                _labelStyle);

            var verdictPreview = CalibrationMeasurementSession.EvaluateDeviation(_selectedDeviationMm);
            GUILayout.Label($"3. Độ lệch nhìn trên thước: {_selectedDeviationMm:F1} mm → {verdictPreview}", _labelStyle);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("- 0,5 mm", _buttonStyle, GUILayout.Height(28f)))
            {
                _selectedDeviationMm = Mathf.Max(0f, _selectedDeviationMm - 0.5f);
            }
            if (GUILayout.Button("+ 0,5 mm", _buttonStyle, GUILayout.Height(28f)))
            {
                _selectedDeviationMm = Mathf.Min(20f, _selectedDeviationMm + 0.5f);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            for (var i = 0; i < DeviationPresetsMm.Length; i++)
            {
                var preset = DeviationPresetsMm[i];
                var label = Mathf.Abs(_selectedDeviationMm - preset) < 0.01f
                    ? $"[{preset:F1}]"
                    : preset.ToString("F1", CultureInfo.InvariantCulture);
                if (GUILayout.Button(label, _buttonStyle, GUILayout.Height(26f)))
                {
                    _selectedDeviationMm = preset;
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            var existing = session.FindAlignmentSample(activeAngle, activePoint.Name);
            if (existing != null)
            {
                GUILayout.Label(
                    $"Đã lưu điểm này: {existing.deviationMm:F1} mm ({existing.verdict}) [{existing.trackedMarkers}]",
                    _labelStyle);
            }

            if (GUILayout.Button($"Ghi điểm B2 ({activeAngle} · {activePoint.Name} = {_selectedDeviationMm:F1} mm)", _buttonStyle, GUILayout.Height(34f)))
            {
                RecordCurrentAlignmentSample(activeAngle, activePoint, _selectedDeviationMm);
            }

            GUILayout.Space(4f);
            DrawExportBar();
        }

        private void DrawExportBar()
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Xuất JSON/CSV/MD", _buttonStyle, GUILayout.Height(32f)))
            {
                ExportSessionFiles();
            }
            if (GUILayout.Button("Copy MD", _buttonStyle, GUILayout.Height(32f), GUILayout.Width(80f)))
            {
                CopyMarkdownReport();
            }
            if (GUILayout.Button("Xoá phiên", _buttonStyle, GUILayout.Height(32f), GUILayout.Width(82f)))
            {
                Session.Clear();
                _statusMessage = $"Đã xoá dữ liệu đo phiên của {_cachedTarget.TargetId}.";
            }
            GUILayout.EndHorizontal();
        }

        private void RecordCurrentTrackingSample(int distanceCm, string condition, string note)
        {
            TryGetCameraMetrics(out var measuredDistCm, out var measuredTiltDeg, out _);
            var trackedMarkers = BuildTrackedMarkersSummary(out var anyTracked, out var selectedMatched);
            var selectedName = FormatTargetMarkerName(_cachedTarget);

            Session.RecordTrackingSample(new CalibrationReport.TrackingSample
            {
                distanceCm = distanceCm,
                condition = condition,
                trackingState = _cachedTarget.CurrentState.ToString(),
                stabilityPercent = ComputeStabilityPercent(),
                measuredDistanceCm = measuredDistCm,
                measuredTiltDeg = measuredTiltDeg,
                selectedMarker = selectedName,
                trackedMarkers = anyTracked ? trackedMarkers : "None",
                markerMatch = selectedMatched,
                note = note ?? string.Empty,
                recordedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
            });

            _statusMessage = selectedMatched
                ? $"Đã ghi B1: {distanceCm} cm · {condition} → {_cachedTarget.CurrentState} ({selectedName})."
                : $"Đã ghi B1 (CẢNH BÁO LỆCH MARKER: chọn {selectedName}, đang track {trackedMarkers}).";
        }

        private void RecordCurrentAlignmentSample(
            string viewAngle,
            CalibrationMeasurementSession.CheckPointSpec point,
            float deviationMm)
        {
            TryGetCameraMetrics(out var measuredDistCm, out var measuredTiltDeg, out _);
            var trackedMarkers = BuildTrackedMarkersSummary(out var anyTracked, out var selectedMatched);
            var selectedName = FormatTargetMarkerName(_cachedTarget);
            var offset = _cachedTarget.ActiveOriginOffsetMeters;
            var scale = _cachedTarget.ActiveMetersPerUnit;
            var scaleCm = (scale > 0f ? scale : 0.01f) * 100f;

            Session.RecordAlignmentSample(new CalibrationReport.AlignmentSample
            {
                viewAngle = viewAngle,
                point = point.Name,
                xUnits = point.XUnits,
                yUnits = point.YUnits,
                paperXCm = point.XUnits * scaleCm,
                paperYCm = point.YUnits * scaleCm,
                deviationMm = deviationMm,
                trackingState = _cachedTarget.CurrentState.ToString(),
                measuredDistanceCm = measuredDistCm,
                measuredTiltDeg = measuredTiltDeg,
                offsetXMm = offset.x * 1000f,
                offsetZMm = offset.y * 1000f,
                metersPerUnit = scale,
                selectedMarker = selectedName,
                trackedMarkers = anyTracked ? trackedMarkers : "None",
                markerMatch = selectedMatched,
                recordedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
            });

            _statusMessage = selectedMatched
                ? $"Đã ghi B2: {viewAngle} · {point.Name} = {deviationMm:F1} mm ({selectedName})."
                : $"Đã ghi B2 (CẢNH BÁO LỆCH MARKER: chọn {selectedName}, đang track {trackedMarkers}).";
        }

        private void ExportSessionFiles()
        {
            try
            {
                var report = Session.BuildReport(BuildSessionInfo());
                var exportDir = Path.Combine(Application.persistentDataPath, "CalibrationReports");
                var result = CalibrationMeasurementSession.ExportToDirectory(report, exportDir);
                GUIUtility.systemCopyBuffer = result.MarkdownContent;
                _statusMessage = $"Đã xuất 3 file & copy MD:\n{result.MarkdownPath}";
                Debug.Log($"[CalibrationOverlay] Exported Gate 1 reports:\nJSON: {result.JsonPath}\nCSV: {result.CsvPath}\nMD: {result.MarkdownPath}", this);
            }
            catch (Exception ex)
            {
                _statusMessage = "Lỗi xuất báo cáo: " + ex.Message;
                Debug.LogError("[CalibrationOverlay] " + ex, this);
            }
        }

        private void CopyMarkdownReport()
        {
            var report = Session.BuildReport(BuildSessionInfo());
            var md = CalibrationMeasurementSession.ToMarkdown(report);
            GUIUtility.systemCopyBuffer = md;
            _statusMessage = "Đã copy bảng Markdown Gate 1 vào clipboard.";
        }

        private void CopyQuickSnapshot()
        {
            TryGetCameraMetrics(out var distCm, out var tiltDeg, out _);
            var trackedMarkers = BuildTrackedMarkersSummary(out var anyTracked, out _);
            var snapshot = CalibrationMeasurementSession.FormatQuickSnapshot(
                BuildSessionInfo(),
                _cachedTarget.CurrentState.ToString(),
                distCm,
                tiltDeg,
                anyTracked ? trackedMarkers : "None");
            GUIUtility.systemCopyBuffer = snapshot;
            _statusMessage = "Đã copy snapshot thông số hiệu chuẩn vào clipboard.";
        }

        private CalibrationReport.SessionInfo BuildSessionInfo()
        {
            var defaultOffset = _cachedTarget.DefaultOriginOffsetMeters;
            var activeOffset = _cachedTarget.ActiveOriginOffsetMeters;

            return new CalibrationReport.SessionInfo
            {
                exportedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                targetId = _cachedTarget.TargetId,
                vuforiaTargetName = _cachedTarget.GetVuforiaTargetName(),
                targetWidthMeters = _cachedTarget.GetVuforiaTargetWidthMeters(),
                deviceModel = SystemInfo.deviceModel,
                operatingSystem = SystemInfo.operatingSystem,
                appVersion = Application.version,
                unityVersion = Application.unityVersion,
                defaultOffsetXMm = defaultOffset.x * 1000f,
                defaultOffsetZMm = defaultOffset.y * 1000f,
                activeOffsetXMm = activeOffset.x * 1000f,
                activeOffsetZMm = activeOffset.y * 1000f,
                defaultMetersPerUnit = _cachedTarget.DefaultMetersPerUnit,
                activeMetersPerUnit = _cachedTarget.ActiveMetersPerUnit,
                hasSavedOverride = _cachedTarget.HasSavedOverride
            };
        }

        private static int CountRecordedAtDistance(CalibrationMeasurementSession session, int distanceCm)
        {
            var count = 0;
            var conditions = CalibrationMeasurementSession.StandardConditions;
            for (var i = 0; i < conditions.Length; i++)
            {
                if (session.FindTrackingSample(distanceCm, conditions[i]) != null)
                {
                    count++;
                }
            }
            return count;
        }

        private static int CountRecordedAtAngle(CalibrationMeasurementSession session, string viewAngle)
        {
            var count = 0;
            var points = CalibrationMeasurementSession.StandardCheckPoints;
            for (var i = 0; i < points.Length; i++)
            {
                if (session.FindAlignmentSample(viewAngle, points[i].Name) != null)
                {
                    count++;
                }
            }
            return count;
        }

        private PaperDistanceRuler.CameraPaperMetrics GetCurrentCameraPaperMetrics()
        {
            var cam = GetActiveCamera();
            var root = _cachedTarget != null ? _cachedTarget.OriginTransform : null;
            if (cam == null || root == null)
            {
                return default;
            }

            return PaperDistanceRuler.ComputeCameraToPaperMetrics(cam.transform.position, root);
        }

        private void TryGetCameraMetrics(out float distanceCm, out float tiltDeg, out bool hasCamera)
        {
            var metrics = GetCurrentCameraPaperMetrics();
            distanceCm = metrics.DistanceToOriginCm;
            tiltDeg = metrics.TiltDegrees;
            hasCamera = metrics.IsValid;
        }

        private void SampleStabilityIfDue()
        {
            if (_cachedTarget == null || Time.unscaledTime < _nextStabilitySampleTime)
            {
                return;
            }

            _nextStabilitySampleTime = Time.unscaledTime + StabilitySampleIntervalSeconds;
            _stabilityBuffer[_stabilityWriteIndex] = _cachedTarget.CurrentState;
            _stabilityWriteIndex = (_stabilityWriteIndex + 1) % StabilityBufferCapacity;
            if (_stabilityCount < StabilityBufferCapacity)
            {
                _stabilityCount++;
            }
        }

        private float ComputeStabilityPercent()
        {
            if (_stabilityCount == 0)
            {
                return _cachedTarget != null && _cachedTarget.IsTracked ? 100f : 0f;
            }

            var ok = 0;
            for (var i = 0; i < _stabilityCount; i++)
            {
                if (_stabilityBuffer[i] == TrackingState.Tracked
                    || _stabilityBuffer[i] == TrackingState.ExtendedTracked)
                {
                    ok++;
                }
            }

            return (ok * 100f) / _stabilityCount;
        }

        private void ResetStabilityBuffer()
        {
            _stabilityWriteIndex = 0;
            _stabilityCount = 0;
            _nextStabilitySampleTime = Time.unscaledTime;
        }
    }
}
