using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Grapher.Tracking.Calibration
{
    /// <summary>
    /// Lớp phủ trực quan 1:1 vẽ bằng LineRenderer đè lên 4 cụm mốc chuẩn của marker A1.5-Universal v2
    /// (thước dọc trái 2 cm, thước đáy 4 cm 1:1, móc phải 2 cm, 4 góc khung L).
    /// Gắn trực tiếp dưới TargetOrigin.transform (không gian mét 1:1, KHÔNG bị nhân MetersPerUnit của GraphRoot)
    /// và bật/tắt bằng SetActive để tránh DefaultObserverEventHandler tự bật lại.
    /// </summary>
    public sealed class MarkerFeatureReferenceOverlay : IDisposable
    {
        public const string OverlayRootName = "_Marker1to1RefOverlay";
        private const float LineWidthMeters = 0.0009f;
        private const float SurfaceOffsetMeters = 0.0004f;

        private readonly List<Material> _materials = new List<Material>();
        private GameObject _root;
        private Transform _boundParent;
        private float _builtLiftMeters = -1f;

        /// <summary>Trạng thái hiển thị hiện tại của lớp phủ 1:1.</summary>
        public bool IsVisible => _root != null && _root.activeSelf;

        /// <summary>Node gốc của lớp phủ (phục vụ kiểm thử EditMode).</summary>
        public GameObject RootObject => _root;

        /// <summary>
        /// Cập nhật trạng thái hiển thị và đồng bộ cha theo TargetOrigin đang chọn.
        /// </summary>
        public void UpdateVisual(TargetOrigin target, bool visible)
        {
            if (target == null)
            {
                if (_root != null)
                {
                    _root.SetActive(false);
                }
                return;
            }

            if (!visible)
            {
                if (_root != null)
                {
                    _root.SetActive(false);
                }
                return;
            }

            var liftY = target.SurfaceLiftMeters + SurfaceOffsetMeters;
            EnsureBuilt(target.transform, liftY);
            _root.SetActive(true);
        }

        public void Dispose()
        {
            if (_root != null)
            {
                DestroyObject(_root);
                _root = null;
            }

            _boundParent = null;
            _builtLiftMeters = -1f;
            DestroyMaterials();
        }

        private void EnsureBuilt(Transform parent, float liftY)
        {
            if (_root != null && _boundParent == parent && Mathf.Abs(_builtLiftMeters - liftY) < 1e-5f)
            {
                return;
            }

            if (_root != null)
            {
                DestroyObject(_root);
                _root = null;
            }
            DestroyMaterials();

            var existing = parent.Find(OverlayRootName);
            if (existing != null)
            {
                DestroyObject(existing.gameObject);
            }

            _boundParent = parent;
            _builtLiftMeters = liftY;

            _root = new GameObject(OverlayRootName);
            _root.transform.SetParent(parent, false);
            _root.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            _root.transform.localScale = Vector3.one;

            var cyan = new Color(0.05f, 0.92f, 1f, 1f);
            var yellow = new Color(1f, 0.9f, 0.1f, 1f);
            var magenta = new Color(1f, 0.35f, 0.85f, 1f);

            var cyanMat = CreateUnlitMaterial(cyan);
            var yellowMat = CreateUnlitMaterial(yellow);
            var magentaMat = CreateUnlitMaterial(magenta);

            BuildLeftUnitRuler(liftY, cyan, cyanMat);
            BuildBottomScaleRuler(liftY, yellow, yellowMat);
            BuildRightBracket(liftY, cyan, cyanMat);
            BuildCornerCrosshairs(liftY, magenta, magentaMat);
        }

        private void BuildLeftUnitRuler(float y, Color color, Material mat)
        {
            var x = MarkerFeatureSpec.LeftRulerXMeters;
            CreateSegment(
                "LeftRuler_Axis",
                new Vector3(x, y, MarkerFeatureSpec.LeftRulerZMinMeters),
                new Vector3(x, y, MarkerFeatureSpec.LeftRulerZMaxMeters),
                color,
                mat);

            var majorTicks = MarkerFeatureSpec.LeftRulerMajorTicksZMeters;
            for (var i = 0; i < majorTicks.Length; i++)
            {
                var z = majorTicks[i];
                CreateSegment(
                    $"LeftRuler_Major_{i}",
                    new Vector3(x, y, z),
                    new Vector3(x + MarkerFeatureSpec.LeftRulerMajorTickLengthMeters, y, z),
                    color,
                    mat);
            }

            var minorTicks = MarkerFeatureSpec.LeftRulerMinorTicksZMeters;
            for (var i = 0; i < minorTicks.Length; i++)
            {
                var z = minorTicks[i];
                CreateSegment(
                    $"LeftRuler_Minor_{i}",
                    new Vector3(x, y, z),
                    new Vector3(x + MarkerFeatureSpec.LeftRulerMinorTickLengthMeters, y, z),
                    color,
                    mat);
            }
        }

        private void BuildBottomScaleRuler(float y, Color color, Material mat)
        {
            var z = MarkerFeatureSpec.BottomRulerZMeters;
            CreateSegment(
                "BottomRuler_Axis",
                new Vector3(MarkerFeatureSpec.BottomRulerXMinMeters, y, z),
                new Vector3(MarkerFeatureSpec.BottomRulerXMaxMeters, y, z),
                color,
                mat);

            var majorTicks = MarkerFeatureSpec.BottomRulerMajorTicksXMeters;
            for (var i = 0; i < majorTicks.Length; i++)
            {
                var x = majorTicks[i];
                CreateSegment(
                    $"BottomRuler_Major_{i}",
                    new Vector3(x, y, z),
                    new Vector3(x, y, z + MarkerFeatureSpec.BottomRulerMajorTickLengthMeters),
                    color,
                    mat);
            }

            CreateSegment(
                "BottomRuler_HalfCm",
                new Vector3(MarkerFeatureSpec.BottomRulerHalfCmTickXMeters, y, z),
                new Vector3(MarkerFeatureSpec.BottomRulerHalfCmTickXMeters, y, z + MarkerFeatureSpec.BottomRulerMediumTickLengthMeters),
                color,
                mat);
        }

        private void BuildRightBracket(float y, Color color, Material mat)
        {
            var x = MarkerFeatureSpec.RightBracketXMeters;
            CreateSegment(
                "RightBracket_Axis",
                new Vector3(x, y, MarkerFeatureSpec.RightBracketZMinMeters),
                new Vector3(x, y, MarkerFeatureSpec.RightBracketZMaxMeters),
                color,
                mat);

            var majorTicks = MarkerFeatureSpec.RightBracketMajorTicksZMeters;
            for (var i = 0; i < majorTicks.Length; i++)
            {
                var z = majorTicks[i];
                CreateSegment(
                    $"RightBracket_Major_{i}",
                    new Vector3(x, y, z),
                    new Vector3(x - MarkerFeatureSpec.RightBracketTickLengthMeters, y, z),
                    color,
                    mat);
            }
        }

        private void BuildCornerCrosshairs(float y, Color color, Material mat)
        {
            var hx = MarkerFeatureSpec.CornerFrameHalfXMeters;
            var hz = MarkerFeatureSpec.CornerFrameHalfZMeters;
            var arm = MarkerFeatureSpec.CornerCrossArmMeters;

            var corners = new[]
            {
                ("TL", new Vector2(-hx, hz)),
                ("TR", new Vector2(hx, hz)),
                ("BL", new Vector2(-hx, -hz)),
                ("BR", new Vector2(hx, -hz))
            };

            for (var i = 0; i < corners.Length; i++)
            {
                var (tag, c) = corners[i];
                CreateSegment(
                    $"Corner_{tag}_H",
                    new Vector3(c.x - arm, y, c.y),
                    new Vector3(c.x + arm, y, c.y),
                    color,
                    mat);
                CreateSegment(
                    $"Corner_{tag}_V",
                    new Vector3(c.x, y, c.y - arm),
                    new Vector3(c.x, y, c.y + arm),
                    color,
                    mat);
            }
        }

        private void CreateSegment(string objectName, Vector3 start, Vector3 end, Color color, Material mat)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(_root.transform, false);

            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = false;
            line.positionCount = 2;
            line.SetPosition(0, start);
            line.SetPosition(1, end);
            line.widthMultiplier = LineWidthMeters;
            line.startColor = color;
            line.endColor = color;
            line.alignment = LineAlignment.View;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.sharedMaterial = mat;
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

        private void DestroyMaterials()
        {
            for (var i = 0; i < _materials.Count; i++)
            {
                if (_materials[i] != null)
                {
                    DestroyObject(_materials[i]);
                }
            }
            _materials.Clear();
        }

        private static void DestroyObject(UnityEngine.Object obj)
        {
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(obj);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(obj);
            }
        }
    }
}
