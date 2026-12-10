// 第 74 轮玩家视角探针：复核地面路线虚线（横条）已清除、悬浮杯件已移除、锚点链保留；五视角截图。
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
    public static class Round74Shot
    {
        const string ScenePath = "Assets/Scenes/FireSafetyOffice.unity";
        const string ShotDir = @"D:\43763\VR\summary\Logs\shots";
        const string ReportPath = @"D:\43763\VR\summary\Logs\shots\_round74_shot.txt";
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
                    // 大厅中央：朝北看旧室 → 分隔门洞
                    PlacePlayer(new Vector3(0.00f, 0f, 2.20f), new Vector3(0.00f, 1.30f, 4.20f));
                    Next(2); return;
                }
                case 2:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g74_lobby.png", 58f);
                    // 新区全景
                    PlacePlayer(new Vector3(-0.50f, 0f, 5.20f), new Vector3(0.00f, 1.40f, 8.60f));
                    Next(3); return;
                }
                case 3:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g74_wing_overview.png", 60f);
                    // 西侧休闲区
                    PlacePlayer(new Vector3(-3.00f, 0f, 7.40f), new Vector3(-6.56f, 1.30f, 7.40f));
                    Next(4); return;
                }
                case 4:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g74_west_lounge.png", 55f);
                    // 东侧茶水间 / 休闲区
                    PlacePlayer(new Vector3(3.00f, 0f, 7.40f), new Vector3(7.00f, 1.30f, 7.40f));
                    Next(5); return;
                }
                case 5:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g74_east_lounge.png", 55f);
                    // 旧室工位区：复核地面与台面
                    PlacePlayer(new Vector3(-3.00f, 0f, -1.50f), new Vector3(-6.00f, 1.30f, -3.00f));
                    Next(6); return;
                }
                case 6:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g74_old_office.png", 55f);
                    Finish("DONE"); return;
                }
            }
        }

        static bool IsFurniture(string n)
        {
            return n.Contains("desk") || n.Contains("table") || n.Contains("counter")
                || n.Contains("cabinet") || n.Contains("cupboard") || n.Contains("workbench")
                || n.Contains("sideboard") || n.Contains("credenza") || n.Contains("lounge")
                || n.Contains("shelf") || n.Contains("microwave");
        }

        static void DumpLayout()
        {
            int dash = 0, anchor = 0, cup = 0, floating = 0;
            var floatingList = new List<string>();

            // 家具支撑面边界（与装配脚本 R74 口径一致：碰撞体边界优先，否则渲染器边界）。
            var surfaces = new List<Bounds>();
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (tr == null || !IsFurniture(tr.name.ToLowerInvariant())) continue;
                var col = tr.GetComponentInChildren<Collider>(true);
                if (col != null) { surfaces.Add(col.bounds); continue; }
                var rend = tr.GetComponentInChildren<Renderer>(true);
                if (rend != null) surfaces.Add(rend.bounds);
            }

            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                if (tr.name.EndsWith("_Dash")) dash++;
                if (tr.name.StartsWith("Route70") && tr.name.Contains("_")) anchor++;
                string n = tr.name.ToLowerInvariant();
                if (!n.Contains("cup") && !n.Contains("mug")) continue;
                cup++;
                var p = tr.position;
                bool supported = n.Contains("_copy");
                for (var up = tr.parent; up != null && !supported; up = up.parent)
                {
                    if (IsFurniture(up.name.ToLowerInvariant())) { supported = true; break; }
                }
                if (!supported)
                {
                    foreach (var b in surfaces)
                    {
                        float top = b.max.y;
                        if (top < p.y - 0.62f || top > p.y + 0.15f) continue;
                        float dx = Mathf.Max(b.min.x - p.x, 0f, p.x - b.max.x);
                        float dz = Mathf.Max(b.min.z - p.z, 0f, p.z - b.max.z);
                        if (Mathf.Sqrt(dx * dx + dz * dz) <= 0.45f) { supported = true; break; }
                    }
                }
                if (!supported) { floating++; floatingList.Add(tr.name + "@" + p.ToString("F2")); }
            }
            Log.Add("地面虚线横条=" + dash);
            Log.Add("逃生锚点链=" + anchor);
            Log.Add("杯件总数=" + cup + " 悬浮=" + floating);
            if (floatingList.Count > 0) Log.Add("悬浮杯件=" + string.Join("; ", floatingList));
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
            catch (Exception e) { Debug.LogError("[G74] 报告写入失败：" + e.Message); }
            Debug.Log("[G74] " + tag);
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
