// 第 73 轮玩家视角探针：重开语言确认弹窗在位、两条分支文案齐全；新区/门洞/过道净空复核；四视角截图。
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
    public static class Round73Shot
    {
        const string ScenePath = "Assets/Scenes/FireSafetyOffice.unity";
        const string ShotDir = @"D:\43763\VR\summary\Logs\shots";
        const string ReportPath = @"D:\43763\VR\summary\Logs\shots\_round73_shot.txt";
        const float HardTimeout = 200f;

        static readonly List<string> Log = new List<string>();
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
            Log.Clear();
            _phase = 0; _phaseT = 0; _entered = false; _t0 = 0;
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        static void Next(int p) { _phase = p; _phaseT = Time.realtimeSinceStartup; Log.Add("→ 阶段 " + p); }

        static void Tick()
        {
            if (!Application.isPlaying)
            {
                if (_t0 > 0f && Time.realtimeSinceStartup - _t0 > HardTimeout) EditorApplication.Exit(2);
                return;
            }
            if (!_entered) { _entered = true; _t0 = Time.realtimeSinceStartup; Log.Add("进入 Play 模式"); }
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
                    DumpLayout();
                    Next(1);
                    return;
                }
                case 1:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.4f) return;
                    // 分隔门洞（旧室 → 新区）：站在旧室中部朝北看
                    PlacePlayer(new Vector3(0.00f, 0f, 2.20f), new Vector3(0.00f, 1.30f, 4.20f));
                    Next(2); return;
                }
                case 2:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g73_divider_door.png", 58f);
                    // 新区全景
                    PlacePlayer(new Vector3(-0.50f, 0f, 5.20f), new Vector3(0.00f, 1.40f, 8.60f));
                    Next(3); return;
                }
                case 3:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g73_wing_overview.png", 60f);
                    // 西侧休闲区
                    PlacePlayer(new Vector3(-3.00f, 0f, 7.40f), new Vector3(-6.56f, 1.30f, 7.40f));
                    Next(4); return;
                }
                case 4:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g73_west_lounge.png", 55f);
                    // 东侧茶水间 / 休闲区
                    PlacePlayer(new Vector3(3.00f, 0f, 7.40f), new Vector3(7.00f, 1.30f, 7.40f));
                    Next(5); return;
                }
                case 5:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g73_east_lounge.png", 55f);
                    // 弹出重开语言确认弹窗，验证两个分支按钮
                    RestartLocaleDialog.Open();
                    Next(6); return;
                }
                case 6:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    var dialog = UnityEngine.Object.FindFirstObjectByType<RestartLocaleDialog>();
                    if (dialog != null)
                    {
                        dialog.ForcePlace();
                        Log.Add($"重开弹窗 IsOpen={dialog.IsOpen} ButtonCount={dialog.ButtonCount}");
                        var buttons = dialog.GetComponentsInChildren<UnityEngine.UI.Button>(true);
                        foreach (var b in buttons)
                        {
                            var t = b.GetComponentInChildren<UnityEngine.UI.Text>();
                            Log.Add("  按钮文案=" + (t != null ? t.text : "null"));
                        }
                    }
                    else Log.Add("重开弹窗未找到");
                    ShotHere("g73_restart_dialog.png", 55f);
                    Finish("DONE"); return;
                }
            }
        }

        static void DumpLayout()
        {
            // 中央过道静态遮挡
            var aisle = new List<string>();
            foreach (var col in UnityEngine.Object.FindObjectsByType<Collider>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (col == null || col.isTrigger) continue;
                var c = col.bounds.center;
                if (c.x < -1.0f || c.x > 1.0f || c.z < 4.0f || c.z > 9.6f) continue;
                if (c.y > 1.8f) continue;
                string n = col.gameObject.name;
                bool route = n.StartsWith("Route") || n.Contains("Blocker") || n.Contains("Floor")
                    || n.Contains("floor") || n.Contains("Wall") || n.Contains("Divider")
                    || n.Contains("Lintel") || n.Contains("Jamb");
                if (route) continue;
                aisle.Add(n + "@" + c.ToString("F2"));
            }
            Log.Add("中央过道静态遮挡=" + (aisle.Count > 0 ? string.Join("; ", aisle) : "无"));

            // 北门门洞碰撞遮挡（门槛台阶除外）
            var door = new List<string>();
            foreach (var col in UnityEngine.Object.FindObjectsByType<Collider>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (col == null || col.isTrigger) continue;
                var c = col.bounds.center;
                if (c.x < 2.85f || c.x > 4.35f || c.z < 9.35f || c.z > 9.85f) continue;
                if (c.y > 2.10f) continue;
                string n = col.gameObject.name;
                if (n.Contains("Door") || n.Contains("Leaf") || n.Contains("Wall")
                    || n.Contains("Jamb") || n.Contains("Lintel") || n.Contains("Threshold")) continue;
                door.Add(n + "@" + c.ToString("F2"));
            }
            Log.Add("北门门洞碰撞遮挡=" + (door.Count > 0 ? string.Join("; ", door) : "无"));

            // 分隔门洞 approach（x[-1.2,1.2]、z[2.8,4.2]）静态遮挡
            var mid = new List<string>();
            foreach (var col in UnityEngine.Object.FindObjectsByType<Collider>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (col == null || col.isTrigger) continue;
                var c = col.bounds.center;
                if (c.x < -1.2f || c.x > 1.2f || c.z < 2.8f || c.z > 4.2f) continue;
                if (c.y > 1.8f) continue;
                string n = col.gameObject.name;
                bool route = n.StartsWith("Route") || n.Contains("Blocker") || n.Contains("Floor")
                    || n.Contains("floor") || n.Contains("Wall") || n.Contains("Divider");
                if (route) continue;
                mid.Add(n + "@" + c.ToString("F2"));
            }
            Log.Add("分隔门洞 approach 遮挡=" + (mid.Count > 0 ? string.Join("; ", mid) : "无"));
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
            try
            {
                File.WriteAllText(ReportPath, string.Join("\n", Log.ToArray()) + "\n" + tag + "\n");
            }
            catch (Exception e) { Debug.LogError("[G73] 报告写入失败：" + e.Message); }
            Debug.Log("[G73] " + tag);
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
                Log.Add("截图 " + name);
                UnityEngine.Object.Destroy(tex);
                cam.targetTexture = oldTarget; cam.stereoTargetEye = oldEye;
                if (fov > 1f) cam.fieldOfView = oldFov;
                RenderTexture.active = null;
            }
            catch (Exception e) { Log.Add("截图失败 " + name + "：" + e.Message); }
        }
    }
}
