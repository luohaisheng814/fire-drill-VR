// 第 72 轮玩家视角探针：新翼区西墙 / 东墙两个壁挂手动报警按钮在位、贴墙、字样正确，中央过道净空。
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
    public static class Round72Shot
    {
        const string ScenePath = "Assets/Scenes/FireSafetyOffice.unity";
        const string ShotDir = @"D:\43763\VR\summary\Logs\shots";
        const string ReportPath = @"D:\43763\VR\summary\Logs\shots\_round72_shot.txt";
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
                    DumpScene();
                    Next(1);
                    return;
                }
                case 1:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.4f) return;
                    // 西墙报警点：玩家站在房间中部朝西看
                    PlacePlayer(new Vector3(-3.00f, 0f, 7.40f), new Vector3(-6.56f, 1.30f, 7.40f));
                    Next(2); return;
                }
                case 2:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g72_alarm_west.png", 55f);
                    // 东墙报警点：玩家站在房间中部朝东看
                    PlacePlayer(new Vector3(3.00f, 0f, 7.40f), new Vector3(7.00f, 1.30f, 7.40f));
                    Next(3); return;
                }
                case 3:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g72_alarm_east.png", 55f);
                    // 新区整体：两侧报警点与中央过道一览
                    PlacePlayer(new Vector3(-0.50f, 0f, 5.20f), new Vector3(0.00f, 1.40f, 8.60f));
                    Next(4); return;
                }
                case 4:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g72_wing_overview.png", 60f);
                    Finish("DONE"); return;
                }
            }
        }

        static void DumpScene()
        {
            // 全部壁挂手动报警按钮：位置 / 壁挂构件 / 面板高度 / 字样
            var buttons = UnityEngine.Object.FindObjectsByType<AlarmCallButton>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            Log.Add($"报警点总数={buttons.Length}");
            foreach (var b in buttons)
            {
                if (b == null) continue;
                var plate = b.transform.Find("AlarmPlate");
                var wall = b.transform.Find("AlarmWallText");
                var text = wall != null ? wall.GetComponentInChildren<UnityEngine.UI.Text>(true) : null;
                float plateY = plate != null ? plate.localPosition.y : -1f;
                float wallY = wall != null ? wall.position.y : -1f;
                string label = text != null && text.text != null ? text.text.Replace("\n", " / ") : "null";
                Log.Add($"  {b.name} pos={b.transform.position.ToString("F2")} WallBase={b.transform.Find("WallBase") != null} "
                    + $"面板Y={plateY.ToString("F2")} 字样高度={wallY.ToString("F2")} 字样=[{label}]");
            }

            // DrillScenario 收集的报警点数量
            var sc = UnityEngine.Object.FindFirstObjectByType<DrillScenario>();
            if (sc != null)
            {
                int alarmCount = sc.alarmButtons != null ? sc.alarmButtons.Length : 0;
                Log.Add($"DrillScenario.alarmButtons 数量={alarmCount}");
            }

            // 中央逃生过道净空：x∈[-1.0,1.0]、z∈[4.0,9.6]、0.05~1.8 m 内不应有静态碰撞体遮挡
            var aisleBlockers = new List<string>();
            foreach (var col in UnityEngine.Object.FindObjectsByType<Collider>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (col == null || col.isTrigger) continue;
                var c = col.bounds.center;
                if (c.x < -1.0f || c.x > 1.0f || c.z < 4.0f || c.z > 9.6f) continue;
                if (c.y > 1.8f) continue;
                string n = col.gameObject.name;
                // 剧情隔断（Blocker）、路线标记（Route*）、地板板件不计入过道净空遮挡
                bool scenario = n.StartsWith("Route") || n.Contains("Blocker")
                    || n.Contains("Floor") || n.Contains("floor");
                if (scenario) continue;
                aisleBlockers.Add(n + "@" + c.ToString("F2"));
            }
            string aisleTail = aisleBlockers.Count > 0 ? "：" + string.Join("; ", aisleBlockers) : "";
            Log.Add($"中央过道静态遮挡物数量={aisleBlockers.Count}{aisleTail}");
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
            catch (Exception e) { Debug.LogError("[G72] 报告写入失败：" + e.Message); }
            Debug.Log("[G72] " + tag);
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
