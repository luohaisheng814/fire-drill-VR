// 第 78 轮侦查探针：逐台活动垃圾桶就近截图，用于对照红框定位。
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FireSafety;

namespace FireSafety.EditorTools
{
    public static class Round78BinShot
    {
        const string ScenePath = "Assets/Scenes/FireSafetyOffice.unity";
        const string ShotDir = @"D:\43763\VR\summary\Logs\shots";
        const string ReportPath = @"D:\43763\VR\summary\Logs\shots\_round78_bin.txt";
        const float HardTimeout = 200f;

        static readonly List<string> Log = new List<string>();
        static float _t0, _phaseT;
        static bool _entered;
        static int _phase;
        static Transform _cam;
        static Camera _camera;
        static RenderTexture _shotRT;
        static List<Transform> _bins;
        static int _bi;

        public static void Run() => Start();

        static void Start()
        {
            Directory.CreateDirectory(ShotDir);
            Log.Clear();
            _phase = 0; _phaseT = 0; _entered = false; _t0 = 0; _bi = 0;
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        static void Tick()
        {
            if (!Application.isPlaying)
            {
                if (_t0 > 0f && Time.realtimeSinceStartup - _t0 > HardTimeout) EditorApplication.Exit(2);
                return;
            }
            if (!_entered) { _entered = true; _t0 = Time.realtimeSinceStartup; }
            if (Time.realtimeSinceStartup - _t0 > HardTimeout) { Finish("TIMEOUT"); return; }

            var cam = Camera.main;
            if (cam == null) return;
            if (_cam == null) { _cam = cam.transform; _camera = cam; }

            if (_phase == 0)
            {
                if (Time.realtimeSinceStartup - _t0 < 3f) return;
                var lang = UnityEngine.Object.FindFirstObjectByType<LanguageSelectScreen>();
                if (lang != null) lang.Choose(DrillLocale.Lang.Chinese);
                var start = UnityEngine.Object.FindFirstObjectByType<StartScreen>();
                if (start != null) start.SetVisible(false);

                _bins = new List<Transform>();
                foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    if (tr.name.ToLower().Contains("trash") && tr.gameObject.activeInHierarchy)
                        _bins.Add(tr);
                }
                Log.Add("活动垃圾桶 " + _bins.Count + " 个");
                foreach (var b in _bins)
                    Log.Add($"{b.name} pos=({b.position.x:0.00},{b.position.y:0.00},{b.position.z:0.00}) parent={b.parent?.name ?? "-"}");
                _phase = 1; _phaseT = Time.realtimeSinceStartup;
                return;
            }

            if (_bi >= _bins.Count) { Finish("DONE"); return; }

            if (Time.realtimeSinceStartup - _phaseT < 0.5f) return;
            var bin = _bins[_bi];
            var feet = bin.position + new Vector3(0f, 0f, 0.9f);
            feet.y = 0f;
            PlacePlayer(feet, bin.position);
            ShotHere($"g78_bin_{_bi}.png", 55f);
            Log.Add($"截图 g78_bin_{_bi}.png [{bin.name}] @{bin.position.ToString("F2")}");
            _bi++; _phaseT = Time.realtimeSinceStartup;
        }

        static void PlacePlayer(Vector3 feet, Vector3 lookAt)
        {
            var rig = FindPlayerRig();
            if (rig == null) { Log.Add("找不到玩家 XR Origin"); return; }
            var t = rig.transform;
            Vector3 dir = lookAt - new Vector3(feet.x, 1.68f, feet.z);
            if (dir.sqrMagnitude < 1e-6f) dir = t.forward;
            dir.Normalize();
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg;
            t.rotation = Quaternion.Euler(0f, yaw, 0f);
            t.position = new Vector3(feet.x, 0f, feet.z);
            Physics.SyncTransforms();
            if (_cam != null) _cam.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        static Unity.XR.CoreUtils.XROrigin FindPlayerRig()
        {
            var all = UnityEngine.Object.FindObjectsByType<Unity.XR.CoreUtils.XROrigin>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var cam = Camera.main;
            for (int i = 0; i < all.Length; i++)
                if (all[i] != null && cam != null && all[i].Camera == cam) return all[i];
            return all.Length > 0 ? all[0] : null;
        }

        static void Finish(string tag)
        {
            try { File.WriteAllText(ReportPath, string.Join("\n", Log.ToArray()) + "\n" + tag + "\n"); }
            catch (Exception e) { Debug.LogError("[G78Bin] 报告写入失败：" + e.Message); }
            Debug.Log("[G78Bin] " + tag);
            EditorApplication.update -= Tick;
            EditorApplication.Exit(0);
        }

        static void ShotHere(string name, float fov = 0f)
        {
            try
            {
                var cam = _camera != null ? _camera : (_cam != null ? _cam.GetComponent<Camera>() : null);
                if (cam == null) { Log.Add("截图找不到相机：" + name); return; }
                const int w = 1600, h = 900;
                if (_shotRT == null)
                    _shotRT = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var oldTarget = cam.targetTexture; var oldEye = cam.stereoTargetEye; float oldFov = cam.fieldOfView;
                if (fov > 1f) cam.fieldOfView = fov;
                cam.stereoTargetEye = StereoTargetEyeMask.None;
                cam.targetTexture = _shotRT;
                cam.Render();
                RenderTexture.active = _shotRT;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(ShotDir, name), tex.EncodeToPNG());
                UnityEngine.Object.Destroy(tex);
                cam.targetTexture = oldTarget; cam.stereoTargetEye = oldEye;
                if (fov > 1f) cam.fieldOfView = oldFov;
                RenderTexture.active = null;
            }
            catch (Exception e) { Log.Add("截图失败 " + name + "：" + e.Message); }
        }
    }
}
