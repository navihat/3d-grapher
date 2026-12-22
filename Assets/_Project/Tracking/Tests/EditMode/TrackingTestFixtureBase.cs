using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Vuforia;
using Grapher.Tracking.Calibration;
using Object = UnityEngine.Object;

namespace Grapher.Tracking.Tests
{
    public abstract class TrackingTestFixtureBase
    {
        protected const string SampleManifestJson = @"{
  ""schema_version"": ""1.0"",
  ""target_width_meters"": 0.18,
  ""target_height_meters"": 0.135,
  ""unit_scale_meters"": 0.01,
  ""targets"": [
    {
      ""target_id"": ""WS-01"",
      ""seed_code_final"": 101,
      ""corner_code_16bit"": ""0xA3F1"",
      ""image_file"": ""targets/WS-01.png"",
      ""origin_mm"": { ""x"": 57.0, ""y"": 91.5 },
      ""origin_offset_meters"": { ""x"": -0.033, ""z"": -0.024 },
      ""math"": {
        ""expr"": ""sqrt(x)"",
        ""domain"": [0.0, 4.0],
        ""x_axis_range"": [-0.5, 5.5],
        ""y_axis_range"": [-0.5, 3.2]
      }
    }
  ]
}";

        protected const string GenMakerManifestJson = @"{
  ""schemaVersion"": ""1.0"",
  ""cornerStyle"": ""A1.5"",
  ""vuforiaTargetWidthMeters"": 0.18,
  ""worksheets"": [
    {
      ""ws_id"": ""WS-01"",
      ""code16_hex"": ""0x45D1"",
      ""targetWidthMeters"": 0.18,
      ""targetHeightMeters"": 0.135,
      ""unitScaleMeters"": 0.01,
      ""originTargetMm"": [73.5, 49.5],
      ""originOffsetMeters"": { ""x"": -0.0165, ""y"": 0.0, ""z"": -0.018 },
      ""expression"": ""sqrt(x)"",
      ""domain"": [0.0, 4.0],
      ""exactVolume"": 25.132741,
      ""curveSamples"": [[0.0, 0.00032], [4.0, 2.0]]
    },
    {
      ""ws_id"": ""WS-02"",
      ""code16_hex"": ""0x9CB7"",
      ""targetWidthMeters"": 0.18,
      ""targetHeightMeters"": 0.135,
      ""unitScaleMeters"": 0.01,
      ""originTargetMm"": [78.5, 50.5],
      ""originOffsetMeters"": { ""x"": -0.0115, ""y"": 0.0, ""z"": -0.017 },
      ""expression"": ""2*sin(x)""
    }
  ]
}";

        protected readonly List<GameObject> _createdObjects = new List<GameObject>();
        protected readonly List<string> _usedTargetIds = new List<string>();
        protected readonly List<string> _tempDirectories = new List<string>();

        [TearDown]
        public void TearDown()
        {
            for (var i = 0; i < _createdObjects.Count; i++)
            {
                if (_createdObjects[i] != null)
                {
                    Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();

            for (var i = 0; i < _usedTargetIds.Count; i++)
            {
                CalibrationPersistence.Clear(_usedTargetIds[i]);
            }
            _usedTargetIds.Clear();

            for (var i = 0; i < _tempDirectories.Count; i++)
            {
                if (Directory.Exists(_tempDirectories[i]))
                {
                    Directory.Delete(_tempDirectories[i], true);
                }
            }
            _tempDirectories.Clear();
        }

        protected string NewTestTargetId(string suffix)
        {
            var id = "test_calib_" + suffix + "_" + Guid.NewGuid().ToString("N");
            _usedTargetIds.Add(id);
            return id;
        }

        protected TargetOrigin CreateTargetOrigin(string targetId, bool withGraphRoot)
        {
            var go = new GameObject("TestTarget_" + targetId);
            _createdObjects.Add(go);

            go.AddComponent<ImageTargetBehaviour>();
            var origin = go.AddComponent<TargetOrigin>();

            var serialized = new SerializedObject(origin);
            serialized.FindProperty("_targetId").stringValue = targetId;

            if (withGraphRoot)
            {
                var rootGo = new GameObject("GraphRoot");
                rootGo.transform.SetParent(go.transform, false);
                serialized.FindProperty("_graphRoot").objectReferenceValue = rootGo.transform;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return origin;
        }

        protected Camera CreateTopDownTestCamera()
        {
            var camGo = new GameObject("TestTopDownCamera");
            _createdObjects.Add(camGo);
            camGo.transform.position = new Vector3(0f, 0.5f, 0f);
            camGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 60f;
            cam.aspect = 1f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 100f;
            return cam;
        }

        protected ActiveTargetOriginRouter CreateWorksheetRouter(params TargetOrigin[] targets)
        {
            var go = new GameObject("WorksheetRouter");
            _createdObjects.Add(go);
            var router = go.AddComponent<ActiveTargetOriginRouter>();
            router.SetCameraForTest(CreateTopDownTestCamera());
            router.SetExplicitTargets(targets);
            return router;
        }
    }
}
