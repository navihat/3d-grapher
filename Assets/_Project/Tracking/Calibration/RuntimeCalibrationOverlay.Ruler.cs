using UnityEngine;

namespace Grapher.Tracking.Calibration
{
    public partial class RuntimeCalibrationOverlay
    {
        private void DrawMiniDistanceHud(float viewWidth)
        {
            var detectedCount = BuildMarkerSignalSnapshot(TargetOrigin.ActiveTargets, _cachedTarget, _signalSnapshot);
            var hasSignals = _signalSnapshot.Count > 0;
            var hudWidth = Mathf.Min(270f, viewWidth - 20f);
            var hasMeasurement = TryGetCurrentRulerMeasurement(out var m);
            var hudHeight = 86f + (hasSignals ? 22f : 0f) + (hasMeasurement ? 22f : 0f);
            var hudRect = new Rect(10f, 78f, hudWidth, hudHeight);
            _lastMiniHudRect = hudRect;

            GUILayout.BeginArea(hudRect, _boxStyle);
            GUILayout.BeginHorizontal();
            var targetLabel = _cachedTarget != null ? _cachedTarget.TargetId : "Chưa có Target";
            GUILayout.Label($"HUD · {targetLabel}", _headerStyle);
            if (GUILayout.Button("Mở", _buttonStyle, GUILayout.Width(38f), GUILayout.Height(22f)))
            {
                SetOverlayVisible(true);
            }
            if (GUILayout.Button("X", _buttonStyle, GUILayout.Width(24f), GUILayout.Height(22f)))
            {
                _showMiniDistanceHud = false;
                _lastMiniHudRect = Rect.zero;
            }
            GUILayout.EndHorizontal();

            if (hasSignals)
            {
                var prevSignalColor = GUI.color;
                GUI.color = detectedCount > 0 ? new Color(0.45f, 1f, 0.55f) : new Color(1f, 0.55f, 0.55f);
                GUILayout.Label($"Tín hiệu ({detectedCount}/{_signalSnapshot.Count}): {FormatCompactSignalLine(_signalSnapshot)}", _labelStyle);
                GUI.color = prevSignalColor;
            }

            var metrics = GetCurrentCameraPaperMetrics();
            if (metrics.IsValid)
            {
                var prevColor = GUI.color;
                GUI.color = (metrics.DistanceToOriginCm >= 20f && metrics.DistanceToOriginCm <= 40f)
                    ? new Color(0.45f, 1f, 0.55f)
                    : Color.white;
                GUILayout.Label($"Cách O: {metrics.DistanceToOriginCm:F1} cm · Cao H: {metrics.PerpendicularHeightCm:F1} cm", _labelStyle);
                GUI.color = metrics.TiltDegrees <= 60f ? new Color(0.45f, 1f, 0.55f) : new Color(1f, 0.65f, 0.4f);
                GUILayout.Label($"Lệch ngang: {metrics.HorizontalOffsetCm:F1} cm · Góc: {metrics.TiltDegrees:F1}°", _labelStyle);
                GUI.color = prevColor;
            }
            else
            {
                GUILayout.Label("Chưa xác định được camera / gốc O.", _labelStyle);
            }

            if (hasMeasurement)
            {
                GUILayout.Label($"Thước A→B: {m.DistanceMm:F1} mm ({m.DistanceCm:F2} cm)", _labelStyle);
            }

            GUILayout.EndArea();
        }

        private void DrawPaperRulerMidpointLabel(float scale, float viewWidth, float viewHeight)
        {
            var cam = GetActiveCamera();
            if (cam == null || !TryGetCurrentRulerMeasurement(out var m))
            {
                return;
            }

            var midLocalMeters = (_pointALocalMeters + _pointBLocalMeters) * 0.5f;
            var midWorld = _cachedTarget.transform.TransformPoint(
                new Vector3(midLocalMeters.x, _cachedTarget.SurfaceLiftMeters + 0.002f, midLocalMeters.y));
            var screenPt = cam.WorldToScreenPoint(midWorld);
            if (screenPt.z <= 0f)
            {
                return;
            }

            var guiX = screenPt.x / scale;
            var guiY = (Screen.height - screenPt.y) / scale;
            if (guiX < 0f || guiX > viewWidth || guiY < 0f || guiY > viewHeight)
            {
                return;
            }

            var text = $"{m.DistanceMm:F1} mm ({m.DistanceCm:F2} cm)";
            var size = _pillStyle.CalcSize(new GUIContent(text));
            var rect = new Rect(
                Mathf.Clamp(guiX - size.x * 0.5f, 4f, Mathf.Max(4f, viewWidth - size.x - 4f)),
                Mathf.Clamp(guiY - size.y - 6f, 4f, Mathf.Max(4f, viewHeight - size.y - 4f)),
                size.x + 8f,
                size.y + 4f);
            GUI.Box(rect, text, _pillStyle);
        }

        private void DrawDistanceRulerTab()
        {
            GUILayout.Label("Thước đo 2 điểm trên mặt giấy (A → B):", _labelStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(_isRulerPickMode ? "Chấm A→B: BẬT" : "Chấm A→B: TẮT", _buttonStyle, GUILayout.Height(30f)))
            {
                _isRulerPickMode = !_isRulerPickMode;
                _statusMessage = _isRulerPickMode
                    ? "Đã bật chấm điểm: chạm 2 điểm bất kỳ ngoài bảng trên mặt giấy."
                    : "Đã tắt chế độ chấm điểm.";
            }
            if (GUILayout.Button("A = O ảo", _buttonStyle, GUILayout.Height(30f), GUILayout.Width(82f)))
            {
                SnapPointAToVirtualOrigin();
            }
            if (GUILayout.Button("Xoá A–B", _buttonStyle, GUILayout.Height(30f), GUILayout.Width(76f)))
            {
                ClearRulerPoints();
                _statusMessage = "Đã xoá hai điểm đo A–B.";
            }
            GUILayout.EndHorizontal();

            var offset = _cachedTarget.ActiveOriginOffsetMeters;
            if (_hasPointA)
            {
                var aFromO = (_pointALocalMeters - offset) * 1000f;
                GUILayout.Label($"Điểm A (so với O): ({aFromO.x:+0.0;-0.0;0.0}; {aFromO.y:+0.0;-0.0;0.0}) mm", _labelStyle);
            }
            else
            {
                GUILayout.Label("Điểm A: chưa chấm (bật Chấm A→B hoặc nhấn A = O ảo).", _labelStyle);
            }

            if (_hasPointB)
            {
                var bFromO = (_pointBLocalMeters - offset) * 1000f;
                GUILayout.Label($"Điểm B (so với O): ({bFromO.x:+0.0;-0.0;0.0}; {bFromO.y:+0.0;-0.0;0.0}) mm", _labelStyle);
            }
            else if (_hasPointA)
            {
                GUILayout.Label("Điểm B: chạm lên mặt giấy để đo tới B.", _labelStyle);
            }

            if (TryGetCurrentRulerMeasurement(out var m))
            {
                GUILayout.Space(4f);
                var prevColor = GUI.color;
                GUI.color = new Color(0.55f, 1f, 0.75f);
                GUILayout.Label($"Khoảng cách A→B: {m.DistanceMm:F1} mm ({m.DistanceCm:F2} cm | {m.DistanceUnits:F2} đv)", _labelStyle);
                GUI.color = prevColor;
                GUILayout.Label($"Thành phần: ΔX = {m.DeltaXMm:+0.0;-0.0;0.0} mm · ΔZ = {m.DeltaZMm:+0.0;-0.0;0.0} mm", _labelStyle);

                if (GUILayout.Button("Bù lệch O theo A→B (+ΔX, +ΔZ)", _buttonStyle, GUILayout.Height(30f)))
                {
                    TryApplyRulerOffsetCompensation();
                }

                GUILayout.Space(6f);
                GUILayout.Label($"So với thước thật ngoài giấy (L_thực): {_referenceRealMm:F1} mm", _labelStyle);

                GUILayout.BeginHorizontal();
                for (var i = 0; i < RealRulerPresetsMm.Length; i++)
                {
                    var preset = RealRulerPresetsMm[i];
                    var label = Mathf.Abs(_referenceRealMm - preset) < 0.05f ? $"[{preset:F0}]" : $"{preset:F0}";
                    if (GUILayout.Button(label, _buttonStyle, GUILayout.Height(26f)))
                    {
                        _referenceRealMm = preset;
                    }
                }
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("-1 mm", _buttonStyle, GUILayout.Height(26f)))
                {
                    _referenceRealMm = Mathf.Max(1f, _referenceRealMm - 1f);
                }
                if (GUILayout.Button("-0,5", _buttonStyle, GUILayout.Height(26f)))
                {
                    _referenceRealMm = Mathf.Max(1f, _referenceRealMm - 0.5f);
                }
                if (GUILayout.Button("+0,5", _buttonStyle, GUILayout.Height(26f)))
                {
                    _referenceRealMm = Mathf.Min(300f, _referenceRealMm + 0.5f);
                }
                if (GUILayout.Button("+1 mm", _buttonStyle, GUILayout.Height(26f)))
                {
                    _referenceRealMm = Mathf.Min(300f, _referenceRealMm + 1f);
                }
                GUILayout.EndHorizontal();

                var scalePreview = PaperDistanceRuler.ComputeScaleCalibration(
                    m.DistanceMm,
                    _referenceRealMm,
                    _cachedTarget.ActiveMetersPerUnit,
                    _cachedTarget.DefaultMetersPerUnit,
                    RelativeScaleRange);
                if (scalePreview.IsValid)
                {
                    var defaultScale = _cachedTarget.DefaultMetersPerUnit > 0f ? _cachedTarget.DefaultMetersPerUnit : 0.01f;
                    var suggestedPercent = (scalePreview.ClampedMetersPerUnit / defaultScale) * 100f;
                    GUILayout.Label(
                        $"Sai số AR - thật: {scalePreview.ErrorMm:+0.0;-0.0;0.0} mm ({scalePreview.ErrorPercent:+0.0;-0.0;0.0}%) · Tỉ lệ đề xuất: {suggestedPercent:F1}%",
                        _labelStyle);
                }

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Áp bù tỉ lệ theo L_thực", _buttonStyle, GUILayout.Height(30f)))
                {
                    TryApplyRulerScaleCalibration(_referenceRealMm);
                }
                if (GUILayout.Button("Copy số đo", _buttonStyle, GUILayout.Height(30f), GUILayout.Width(96f)))
                {
                    CopyRulerMeasurement(m);
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(8f);
            DrawMarkerVerificationSection();
        }

        /// <summary>Đặt trực tiếp hai điểm đo A và B (tọa độ cục bộ XZ tính bằng mét trên TargetOrigin).</summary>
        public void SetRulerPoints(Vector2 pointALocalMeters, Vector2 pointBLocalMeters)
        {
            RefreshSelectedTarget();
            _pointALocalMeters = pointALocalMeters;
            _pointBLocalMeters = pointBLocalMeters;
            _hasPointA = true;
            _hasPointB = true;
            UpdateRulerVisual();
        }

        /// <summary>Ghim điểm A trùng với gốc O ảo hiện tại để đo trực tiếp độ lệch tới gốc O in trên giấy.</summary>
        public void SnapPointAToVirtualOrigin()
        {
            RefreshSelectedTarget();
            if (_cachedTarget == null)
            {
                _statusMessage = "Chưa có TargetOrigin để ghim điểm A.";
                return;
            }

            _pointALocalMeters = _cachedTarget.ActiveOriginOffsetMeters;
            _hasPointA = true;
            _hasPointB = false;
            _isRulerPickMode = true;
            UpdateRulerVisual();
            _statusMessage = "Đã đặt A = O ảo. Chạm vào O in trên giấy để đo độ lệch B.";
        }

        /// <summary>Xoá cả hai điểm đo A và B.</summary>
        public void ClearRulerPoints()
        {
            _hasPointA = false;
            _hasPointB = false;
            _pointALocalMeters = Vector2.zero;
            _pointBLocalMeters = Vector2.zero;
            UpdateRulerVisual();
        }

        /// <summary>Lấy kết quả đo A → B hiện tại trên target đang chọn.</summary>
        public bool TryGetCurrentRulerMeasurement(out PaperDistanceRuler.PaperMeasurement measurement)
        {
            if (_cachedTarget == null || !_hasPointA || !_hasPointB)
            {
                measurement = default;
                return false;
            }

            measurement = PaperDistanceRuler.ComputeMeasurement(
                _pointALocalMeters,
                _pointBLocalMeters,
                _cachedTarget.ActiveOriginOffsetMeters,
                _cachedTarget.ActiveMetersPerUnit);
            return true;
        }

        /// <summary>Dịch gốc O hiện tại thêm vector (B - A) để bù sai lệch vị trí sau khi đo.</summary>
        public bool TryApplyRulerOffsetCompensation()
        {
            if (!TryGetCurrentRulerMeasurement(out var m) || _cachedTarget == null)
            {
                _statusMessage = "Cần đủ 2 điểm A và B để bù lệch gốc O.";
                return false;
            }

            var nextOffset = _cachedTarget.ActiveOriginOffsetMeters + m.DeltaMeters;
            _cachedTarget.ApplyRuntimeCalibration(nextOffset, _cachedTarget.ActiveMetersPerUnit);
            _statusMessage = $"Đã dịch O thêm ΔX={m.DeltaXMm:+0.0;-0.0;0.0} mm, ΔZ={m.DeltaZMm:+0.0;-0.0;0.0} mm.";
            return true;
        }

        /// <summary>Áp dụng tỉ lệ bù dựa theo chiều dài thước thật ngoài giấy L_thực (mm).</summary>
        public bool TryApplyRulerScaleCalibration(float referenceRealMm)
        {
            if (!TryGetCurrentRulerMeasurement(out var m) || _cachedTarget == null)
            {
                _statusMessage = "Cần đủ 2 điểm A và B để bù tỉ lệ.";
                return false;
            }

            var result = PaperDistanceRuler.ComputeScaleCalibration(
                m.DistanceMm,
                referenceRealMm,
                _cachedTarget.ActiveMetersPerUnit,
                _cachedTarget.DefaultMetersPerUnit,
                RelativeScaleRange);

            if (!result.IsValid)
            {
                _statusMessage = "Số đo A→B hoặc L_thực không hợp lệ để tính bù tỉ lệ.";
                return false;
            }

            _cachedTarget.ApplyRuntimeCalibration(_cachedTarget.ActiveOriginOffsetMeters, result.ClampedMetersPerUnit);
            _statusMessage = $"Đã áp bù tỉ lệ: {result.ClampedMetersPerUnit * 100f:F3} cm/đv (tỉ số {result.ScaleRatio:F4}).";
            return true;
        }

        private void CopyRulerMeasurement(PaperDistanceRuler.PaperMeasurement m)
        {
            var cam = GetCurrentCameraPaperMetrics();
            var targetId = _cachedTarget != null ? _cachedTarget.TargetId : "-";
            GUIUtility.systemCopyBuffer =
                $"Target={targetId} | d_AR={m.DistanceMm:F1}mm ({m.DistanceCm:F2}cm, {m.DistanceUnits:F2}dv) | " +
                $"dX={m.DeltaXMm:+0.0;-0.0;0.0}mm, dZ={m.DeltaZMm:+0.0;-0.0;0.0}mm | L_thuc={_referenceRealMm:F1}mm | " +
                $"CamO={cam.DistanceToOriginCm:F1}cm, CaoH={cam.PerpendicularHeightCm:F1}cm, Goc={cam.TiltDegrees:F1}deg";
            _statusMessage = "Đã copy số đo khoảng cách vào clipboard.";
        }

        private void HandleRulerPickInputThisFrame()
        {
            if (!_isRulerPickMode || _cachedTarget == null || !_cachedTarget.IsTracked)
            {
                return;
            }

            if (!TryGetPrimaryPressPositionThisFrame(out var screenPos))
            {
                return;
            }

            var scale = Screen.dpi > 0 ? Mathf.Max(1f, Screen.dpi / 160f) : 1f;
            var guiPos = new Vector2(screenPos.x / scale, (Screen.height - screenPos.y) / scale);
            if (_isVisible && _lastOverlayPanelRect.Contains(guiPos))
            {
                return;
            }
            if (!_isVisible && _showMiniDistanceHud && _lastMiniHudRect.Contains(guiPos))
            {
                return;
            }

            var cam = GetActiveCamera();
            if (cam == null)
            {
                _statusMessage = "Không tìm thấy Camera đang bật để chấm điểm.";
                return;
            }

            var ray = cam.ScreenPointToRay(screenPos);
            if (!PaperDistanceRuler.TryIntersectPaperPlane(
                    ray,
                    _cachedTarget.transform,
                    _cachedTarget.SurfaceLiftMeters,
                    out var localPointMeters,
                    out _))
            {
                _statusMessage = "Tia chạm không cắt mặt phẳng phiếu; hãy hướng camera về mặt giấy.";
                return;
            }

            if (!_hasPointA || _hasPointB)
            {
                _pointALocalMeters = localPointMeters;
                _hasPointA = true;
                _hasPointB = false;
                _statusMessage = "Đã chấm điểm A. Chạm tiếp điểm B trên mặt giấy.";
            }
            else
            {
                _pointBLocalMeters = localPointMeters;
                _hasPointB = true;
                if (TryGetCurrentRulerMeasurement(out var m))
                {
                    _statusMessage = $"Đo A→B: {m.DistanceMm:F1} mm ({m.DistanceCm:F2} cm).";
                }
            }
        }

        private void UpdateRulerVisual()
        {
            var show = _cachedTarget != null
                && (_hasPointA || _hasPointB)
                && (_cachedTarget.IsTracked || _isVisible);
            _rulerVisual.UpdateVisual(_cachedTarget, _hasPointA, _pointALocalMeters, _hasPointB, _pointBLocalMeters, show);
        }
    }
}
