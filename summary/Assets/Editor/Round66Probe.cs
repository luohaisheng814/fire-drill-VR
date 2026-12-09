// 第 66 轮玩家视角验收：清除截图中挡道的访客椅 / 新区遗留椅，保障两条逃生路线净空。
// 校验：
//   1 场景内不再存在 modern_chair / simple_chair_1 / WingNChair_1/2/3 等散椅；
//   2 工位配套滚轮办公椅（office_chair / simple_office_chair_variant / standard_office_chair_1 / stool_2）保留；
//   3 玩家在出生点、东侧走道、北侧新区过道三个视角截图，目视确认无障碍通行。
// 截图 1600×900，玩家眼高 1.68 m，FOV 55。
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FireSafety;

namespace FireSafety.EditorTools
{
    public static class Round66Probe
    {
        const string ScenePath = "Assets/Scenes/FireSafetyOffice.unity";
        const string ShotDir = @"D:\43763\VR\summary\Logs\shots";
        const string ReportPath = @"D:\43763\VR\summary\Logs\shots\_round66_probe.txt";
        const float HardTimeout = 200f;

        static readonly List<string> Log = new List<string>();
        static readonly List<string> Fails = new List<string>();
        static float _t0, _phaseT;
        static bool _entered;
        static int _phase;
        static Transform _cam;
        static Camera _camera;
        static RenderTexture _shotRT;

        public static void Run() => Start();

        static void Start()
        {
            Directory.CreateDirectory(ShotDir);
            Log.Clear(); Fails.Clear();
            _phase = 0; _phaseT = 0; _entered = false; _t0 = 0;
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        static void Say(string s) { Debug.Log("[G66] " + s); Log.Add(s); }
        static void Fail(string s) { if (Fails.Contains(s)) return; Debug.LogError("[G66] × " + s); Log.Add("× " + s); Fails.Add(s); }
        static void Check(string name, bool ok, string detail = "")
        {
            if (ok) Say("√ " + name + (string.IsNullOrEmpty(detail) ? "" : "（" + detail + "）"));
            else Fail(name + (string.IsNullOrEmpty(detail) ? "" : "（" + detail + "）"));
        }
        static void Next(int p) { _phase = p; _phaseT = Time.realtimeSinceStartup; Say("→ 阶段 " + p); }

        static bool IsVisitorOrLegacy(string n)
        {
            return n == "WingNChair_1" || n == "WingNChair_2" || n == "WingNChair_3"
                || n.StartsWith("modern_chair") || n.StartsWith("simple_chair_1");
        }

        static void Tick()
        {
            if (!Application.isPlaying)
            {
                if (_t0 > 0f && Time.realtimeSinceStartup - _t0 > HardTimeout) EditorApplication.Exit(2);
                return;
            }
            if (!_entered) { _entered = true; _t0 = Time.realtimeSinceStartup; Say("进入 Play 模式（玩家视角 1.68 米）"); }
            if (Time.realtimeSinceStartup - _t0 > HardTimeout) { Finish("TIMEOUT"); return; }

            var cam = Camera.main;
            if (cam == null) return;
            if (_cam == null) { _cam = cam.transform; _camera = cam; }

            switch (_phase)
            {
                case 0:
                {
                    if (Time.realtimeSinceStartup - _t0 < 3f) return;
                    var lang = UnityEngine.Object.FindFirstObjectByType<LanguageSelectScreen>();
                    if (lang != null) lang.Choose(DrillLocale.Lang.Chinese);
                    var start = UnityEngine.Object.FindFirstObjectByType<StartScreen>();
                    if (start != null) start.SetVisible(false);
                    Next(1);
                    return;
                }

                case 1:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 1.0f) return;

                    var sb = new StringBuilder();
                    int visitorLeft = 0;
                    var kept = new List<string>();
                    var transforms = UnityEngine.Object.FindObjectsByType<Transform>(
                        FindObjectsInactive.Include, FindObjectsSortMode.None);
                    foreach (var t in transforms)
                    {
                        if (t == null || t.gameObject == null) continue;
                        string n = t.name;
                        if (IsVisitorOrLegacy(n))
                        {
                            visitorLeft++;
                            sb.AppendLine($"残留散椅 {n} @({t.position.x:0.00},{t.position.z:0.00})");
                        }
                        else if (n.ToLowerInvariant().Contains("chair") || n.StartsWith("stool"))
                        {
                            kept.Add($"{n}@({t.position.x:0.00},{t.position.z:0.00})");
                        }
                    }

                    Check("散落在走道/大厅的访客椅已清除", visitorLeft == 0, "残留=" + visitorLeft);
                    Say("保留工位配套座椅 " + kept.Count + " 把：" + string.Join("；", kept));

                    Next(2);
                    return;
                }

                // 出生点视角：对应用户截图站位，目视前景挡道椅已移除
                case 2:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.3f) return;
                    PlacePlayer(new Vector3(-4.30f, 0f, 0.56f), new Vector3(-4.30f, 1.40f, 3.00f));
                    Next(3);
                    return;
                }

                case 3:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.7f) return;
                    ShotHere("g66_spawn.png", 55f);
                    Next(4);
                    return;
                }

                // 东侧主出口走道：确认向东撤离路线净空
                case 4:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.3f) return;
                    PlacePlayer(new Vector3(0.00f, 0f, 1.20f), new Vector3(8.60f, 1.30f, 1.20f));
                    Next(5);
                    return;
                }

                case 5:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.7f) return;
                    ShotHere("g66_east_aisle.png", 55f);
                    Next(6);
                    return;
                }

                // 北侧新区过道：确认向北撤离路线净空
                case 6:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.3f) return;
                    PlacePlayer(new Vector3(0.00f, 0f, 4.60f), new Vector3(0.00f, 1.30f, 9.20f));
                    Next(7);
                    return;
                }

                case 7:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.7f) return;
                    ShotHere("g66_north_aisle.png", 55f);
                    Finish("DONE");
                    return;
                }
            }
        }

        static void PlacePlayer(Vector3 feet, Vector3 lookAt)
        {
            var rig = FindPlayerRig();
            if (rig == null) { Fail("找不到玩家 XR Origin"); return; }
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
            try
            {
                File.WriteAllText(ReportPath,
                    string.Join("\n", Log.ToArray()) + "\n\nFAIL_COUNT=" + Fails.Count
                    + "\nPROBE_EXIT=" + (Fails.Count == 0 ? 0 : 1) + "\n");
            }
            catch (Exception e) { Debug.LogError("[G66] 报告写入失败：" + e.Message); }
            Debug.Log("[G66] " + tag + "，失败数=" + Fails.Count);
            EditorApplication.update -= Tick;
            EditorApplication.Exit(Fails.Count == 0 ? 0 : 1);
        }

        static void ShotHere(string name, float fov = 0f)
        {
            try
            {
                var cam = _camera != null ? _camera : (_cam != null ? _cam.GetComponent<Camera>() : null);
                if (cam == null) { Fail("截图找不到相机：" + name); return; }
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
                Say("截图 " + name);
                UnityEngine.Object.Destroy(tex);
                cam.targetTexture = oldTarget; cam.stereoTargetEye = oldEye;
                if (fov > 1f) cam.fieldOfView = oldFov;
                RenderTexture.active = null;
            }
            catch (Exception e) { Fail("截图失败 " + name + "：" + e.Message); }
        }
    }
}
