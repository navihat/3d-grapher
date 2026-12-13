using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Grapher.Tracking.Calibration
{
    /// <summary>
    /// Tiện ích tính toán khoảng cách từ camera tới mặt phẳng phiếu (O, độ cao H, lệch ngang, góc nghiêng),
    /// raycast chấm 2 điểm A -> B trên mặt phẳng TargetOrigin và quy đổi bù lệch O / bù tỉ lệ in thực tế.
    /// </summary>
    public static class PaperDistanceRuler
    {
        public readonly struct CameraPaperMetrics
        {
            public readonly bool IsValid;
            public readonly float DistanceToOriginCm;
            public readonly float PerpendicularHeightCm;
            public readonly float HorizontalOffsetCm;
            public readonly float TiltDegrees;

            public CameraPaperMetrics(
                bool isValid,
                float distanceToOriginCm,
                float perpendicularHeightCm,
                float horizontalOffsetCm,
                float tiltDegrees)
            {
                IsValid = isValid;
                DistanceToOriginCm = distanceToOriginCm;
                PerpendicularHeightCm = perpendicularHeightCm;
                HorizontalOffsetCm = horizontalOffsetCm;
                TiltDegrees = tiltDegrees;
            }
        }

        public readonly struct PaperMeasurement
        {
            public readonly Vector2 PointALocalMeters;
            public readonly Vector2 PointBLocalMeters;
            public readonly Vector2 DeltaMeters;
            public readonly float DeltaXMm;
            public readonly float DeltaZMm;
            public readonly float DistanceMm;
            public readonly float DistanceCm;
            public readonly float DistanceUnits;
            public readonly Vector2 PointAFromOriginMm;
            public readonly Vector2 PointBFromOriginMm;

            public PaperMeasurement(
                Vector2 pointALocalMeters,
                Vector2 pointBLocalMeters,
                Vector2 deltaMeters,
                float deltaXMm,
                float deltaZMm,
                float distanceMm,
                float distanceCm,
                float distanceUnits,
                Vector2 pointAFromOriginMm,
                Vector2 pointBFromOriginMm)
            {
                PointALocalMeters = pointALocalMeters;
                PointBLocalMeters = pointBLocalMeters;
                DeltaMeters = deltaMeters;
                DeltaXMm = deltaXMm;
                DeltaZMm = deltaZMm;
                DistanceMm = distanceMm;
                DistanceCm = distanceCm;
                DistanceUnits = distanceUnits;
                PointAFromOriginMm = pointAFromOriginMm;
                PointBFromOriginMm = pointBFromOriginMm;
            }
        }

        public readonly struct ScaleCalibrationResult
        {
            public readonly bool IsValid;
            public readonly float MeasuredMm;
            public readonly float ReferenceRealMm;
            public readonly float ErrorMm;
            public readonly float ErrorPercent;
            public readonly float ScaleRatio;
            public readonly float CurrentMetersPerUnit;
            public readonly float SuggestedMetersPerUnit;
            public readonly float ClampedMetersPerUnit;

            public ScaleCalibrationResult(
                bool isValid,
                float measuredMm,
                float referenceRealMm,
                float errorMm,
                float errorPercent,
                float scaleRatio,
                float currentMetersPerUnit,
                float suggestedMetersPerUnit,
                float clampedMetersPerUnit)
            {
                IsValid = isValid;
                MeasuredMm = measuredMm;
                ReferenceRealMm = referenceRealMm;
                ErrorMm = errorMm;
                ErrorPercent = errorPercent;
                ScaleRatio = scaleRatio;
                CurrentMetersPerUnit = currentMetersPerUnit;
                SuggestedMetersPerUnit = suggestedMetersPerUnit;
                ClampedMetersPerUnit = clampedMetersPerUnit;
            }
        }

        /// <summary>
        /// Tính khoảng cách 3D tới gốc O, độ cao vuông góc H tới mặt giấy, độ lệch ngang và góc nghiêng camera.
        /// </summary>
        public static CameraPaperMetrics ComputeCameraToPaperMetrics(Vector3 cameraWorldPos, Transform originTransform)
        {
            if (originTransform == null)
            {
                return default;
            }

            var toCam = cameraWorldPos - originTransform.position;
            var distanceM = toCam.magnitude;
            var normal = originTransform.up;
            var normalMag = normal.magnitude;
            if (normalMag < 1e-6f)
            {
                return default;
            }

            normal /= normalMag;
            var heightM = Mathf.Abs(Vector3.Dot(toCam, normal));
            var horizSqM = Mathf.Max(0f, distanceM * distanceM - heightM * heightM);
            var horizM = Mathf.Sqrt(horizSqM);
            var tiltDeg = distanceM > 1e-5f ? Vector3.Angle(toCam, normal) : 0f;

            return new CameraPaperMetrics(
                isValid: true,
                distanceToOriginCm: distanceM * 100f,
                perpendicularHeightCm: heightM * 100f,
                horizontalOffsetCm: horizM * 100f,
                tiltDegrees: tiltDeg);
        }

        /// <summary>
        /// Tìm giao điểm giữa tia từ camera và mặt phẳng phiếu (XZ cục bộ của TargetOrigin, nâng theo surfaceLiftMeters).
        /// Trả về tọa độ cục bộ (X, Z) tính bằng mét trên targetTransform.
        /// </summary>
        public static bool TryIntersectPaperPlane(
            Ray worldRay,
            Transform targetTransform,
            float surfaceLiftMeters,
            out Vector2 localPaperPointMeters,
            out Vector3 worldHit)
        {
            localPaperPointMeters = Vector2.zero;
            worldHit = Vector3.zero;

            if (targetTransform == null)
            {
                return false;
            }

            var normal = targetTransform.up;
            if (normal.sqrMagnitude < 1e-8f)
            {
                return false;
            }

            normal.Normalize();
            var planePoint = targetTransform.position + normal * surfaceLiftMeters;
            var paperPlane = new Plane(normal, planePoint);

            if (!paperPlane.Raycast(worldRay, out var enter) || enter <= 0.001f || float.IsNaN(enter) || float.IsInfinity(enter))
            {
                return false;
            }

            worldHit = worldRay.GetPoint(enter);
            var localHit = targetTransform.InverseTransformPoint(worldHit);
            if (float.IsNaN(localHit.x) || float.IsNaN(localHit.z) || float.IsInfinity(localHit.x) || float.IsInfinity(localHit.z))
            {
                return false;
            }

            localPaperPointMeters = new Vector2(localHit.x, localHit.z);
            return true;
        }

        /// <summary>
        /// Tính khoảng cách mm/cm/đơn vị đồ thị và hiệu ΔX, ΔZ giữa 2 điểm A -> B trên mặt giấy.
        /// </summary>
        public static PaperMeasurement ComputeMeasurement(
            Vector2 pointALocalMeters,
            Vector2 pointBLocalMeters,
            Vector2 activeOriginOffsetMeters,
            float activeMetersPerUnit)
        {
            var deltaMeters = pointBLocalMeters - pointALocalMeters;
            var distanceMeters = deltaMeters.magnitude;
            var distanceMm = distanceMeters * 1000f;
            var distanceCm = distanceMeters * 100f;
            var safeUnitMeters = activeMetersPerUnit > 1e-6f ? activeMetersPerUnit : 0.01f;
            var distanceUnits = distanceMeters / safeUnitMeters;

            var aFromOriginMm = (pointALocalMeters - activeOriginOffsetMeters) * 1000f;
            var bFromOriginMm = (pointBLocalMeters - activeOriginOffsetMeters) * 1000f;

            return new PaperMeasurement(
                pointALocalMeters: pointALocalMeters,
                pointBLocalMeters: pointBLocalMeters,
                deltaMeters: deltaMeters,
                deltaXMm: deltaMeters.x * 1000f,
                deltaZMm: deltaMeters.y * 1000f,
                distanceMm: distanceMm,
                distanceCm: distanceCm,
                distanceUnits: distanceUnits,
                pointAFromOriginMm: aFromOriginMm,
                pointBFromOriginMm: bFromOriginMm);
        }

        /// <summary>
        /// Tính sai lệch giữa số đo AR (measuredMm) trên đoạn mẫu và độ dài đo bằng thước thật ngoài giấy (referenceRealMm),
        /// đồng thời đề xuất activeMetersPerUnit mới đã kẹp trong vùng an toàn.
        /// </summary>
        public static ScaleCalibrationResult ComputeScaleCalibration(
            float measuredMm,
            float referenceRealMm,
            float currentMetersPerUnit,
            float defaultMetersPerUnit,
            float relativeScaleRange = 0.10f)
        {
            if (float.IsNaN(measuredMm) || float.IsNaN(referenceRealMm) || float.IsNaN(currentMetersPerUnit)
                || measuredMm <= 0.1f || referenceRealMm <= 0.1f || currentMetersPerUnit <= 0f)
            {
                return default;
            }

            var errorMm = measuredMm - referenceRealMm;
            var errorPercent = (errorMm / referenceRealMm) * 100f;
            var ratio = measuredMm / referenceRealMm;
            var suggested = currentMetersPerUnit * ratio;

            var minAllowed = TargetOrigin.MinMetersPerUnit;
            var maxAllowed = TargetOrigin.MaxMetersPerUnit;
            if (defaultMetersPerUnit > 0f && relativeScaleRange > 0f)
            {
                minAllowed = Mathf.Max(TargetOrigin.MinMetersPerUnit, defaultMetersPerUnit * (1f - relativeScaleRange));
                maxAllowed = Mathf.Min(TargetOrigin.MaxMetersPerUnit, defaultMetersPerUnit * (1f + relativeScaleRange));
            }

            var clamped = Mathf.Clamp(suggested, minAllowed, maxAllowed);

            return new ScaleCalibrationResult(
                isValid: true,
                measuredMm: measuredMm,
                referenceRealMm: referenceRealMm,
                errorMm: errorMm,
                errorPercent: errorPercent,
                scaleRatio: ratio,
                currentMetersPerUnit: currentMetersPerUnit,
                suggestedMetersPerUnit: suggested,
                clampedMetersPerUnit: clamped);
        }
    }

    /// <summary>
    /// Vẽ trực quan 2 điểm chấm A, B và đoạn nối A -> B trên mặt phẳng TargetOrigin trong AR.
    /// </summary>
    internal sealed class PaperRulerVisual
    {
        private const string VisualRootName = "_PaperRulerVisual";
        private const float MarkerRadiusMeters = 0.0022f;
        private const float LineWidthMeters = 0.0014f;
        private const float ExtraLiftMeters = 0.0008f;

        private readonly List<Material> _materials = new List<Material>();
        private GameObject _root;
        private Transform _pointATransform;
        private Transform _pointBTransform;
        private LineRenderer _line;

        public void UpdateVisual(
            TargetOrigin target,
            bool hasA,
            Vector2 pointALocalMeters,
            bool hasB,
            Vector2 pointBLocalMeters,
            bool visible)
        {
            if (target == null || !visible || (!hasA && !hasB))
            {
                if (_root != null)
                {
                    _root.SetActive(false);
                }
                return;
            }

            EnsureBuilt(target.transform);
            if (_root == null)
            {
                return;
            }

            _root.SetActive(true);
            var lift = target.SurfaceLiftMeters + ExtraLiftMeters;

            if (_pointATransform != null)
            {
                _pointATransform.gameObject.SetActive(hasA);
                if (hasA)
                {
                    _pointATransform.localPosition = new Vector3(pointALocalMeters.x, lift, pointALocalMeters.y);
                }
            }

            if (_pointBTransform != null)
            {
                _pointBTransform.gameObject.SetActive(hasB);
                if (hasB)
                {
                    _pointBTransform.localPosition = new Vector3(pointBLocalMeters.x, lift, pointBLocalMeters.y);
                }
            }

            if (_line != null)
            {
                var showLine = hasA && hasB;
                _line.enabled = showLine;
                if (showLine)
                {
                    _line.SetPosition(0, new Vector3(pointALocalMeters.x, lift, pointALocalMeters.y));
                    _line.SetPosition(1, new Vector3(pointBLocalMeters.x, lift, pointBLocalMeters.y));
                }
            }
        }

        public void Dispose()
        {
            if (_root != null)
            {
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(_root);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(_root);
                }
                _root = null;
                _pointATransform = null;
                _pointBTransform = null;
                _line = null;
            }

            for (var i = 0; i < _materials.Count; i++)
            {
                var mat = _materials[i];
                if (mat == null)
                {
                    continue;
                }

                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(mat);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(mat);
                }
            }
            _materials.Clear();
        }

        private void EnsureBuilt(Transform parent)
        {
            if (_root != null)
            {
                if (_root.transform.parent != parent)
                {
                    _root.transform.SetParent(parent, false);
                    _root.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    _root.transform.localScale = Vector3.one;
                }
                return;
            }

            var existing = parent.Find(VisualRootName);
            if (existing != null)
            {
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(existing.gameObject);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(existing.gameObject);
                }
            }

            _root = new GameObject(VisualRootName);
            _root.transform.SetParent(parent, false);
            _root.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            _root.transform.localScale = Vector3.one;

            _pointATransform = CreateMarkerSphere("PointA", new Color(0.15f, 0.9f, 1f, 1f));
            _pointBTransform = CreateMarkerSphere("PointB", new Color(1f, 0.82f, 0.15f, 1f));

            var lineGo = new GameObject("SegmentAB");
            lineGo.transform.SetParent(_root.transform, false);
            _line = lineGo.AddComponent<LineRenderer>();
            _line.useWorldSpace = false;
            _line.loop = false;
            _line.positionCount = 2;
            _line.widthMultiplier = LineWidthMeters;
            _line.alignment = LineAlignment.View;
            _line.shadowCastingMode = ShadowCastingMode.Off;
            _line.receiveShadows = false;
            var lineMat = CreateUnlitMaterial(new Color(1f, 0.92f, 0.25f, 1f));
            _line.sharedMaterial = lineMat;
            _line.startColor = new Color(0.15f, 0.9f, 1f, 1f);
            _line.endColor = new Color(1f, 0.82f, 0.15f, 1f);
        }

        private Transform CreateMarkerSphere(string name, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(_root.transform, false);
            go.transform.localScale = Vector3.one * (MarkerRadiusMeters * 2f);

            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(col);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(col);
                }
            }

            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.sharedMaterial = CreateUnlitMaterial(color);
            }

            return go.transform;
        }

        private Material CreateUnlitMaterial(Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }

            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor"))
            {
                mat.SetColor("_BaseColor", color);
            }
            if (mat.HasProperty("_Color"))
            {
                mat.SetColor("_Color", color);
            }

            _materials.Add(mat);
            return mat;
        }
    }
}
