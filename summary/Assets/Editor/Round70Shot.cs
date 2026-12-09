// 第 70 轮探针：北门右侧封板是否落位、三情景路线 2 是否指向北侧备用出口且锚点链贴近北门、北门可开门通行。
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
    public static class Round70Shot
    {
        const string ScenePath = "Assets/Scenes/FireSafetyOffice.unity";
        const string ShotDir = @"D:\43763\VR\summary\Logs\shots";
        const string ReportPath = @"D:\43763\VR\summary\Logs\shots\_round70_shot.txt";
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
                    ReportGapAndRoutes();
                    Next(1);
                    return;
                }
                case 1:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.5f) return;
                    // 室内朝北看北门：右侧封板到位，缝隙不再透光
                    PlacePlayer(new Vector3(3.60f, 0f, 8.55f), new Vector3(3.60f, 1.30f, 9.60f));
                    Next(2);
                    return;
                }
                case 2:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.7f) return;
                    ShotHere("g70_doorB_closed.png", 55f);
                    Next(3);
                    return;
                }
                case 3:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.3f) return;
                    CheckNorthDoor();
                    Next(4);
                    return;
                }
                case 4:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 1.4f) return;
                    // 等待门扇转到位后再复核开 / 可通行状态
                    CheckNorthDoor();
                    PlacePlayer(new Vector3(3.60f, 0f, 8.55f), new Vector3(3.60f, 1.30f, 9.60f));
                    Next(5);
                    return;
                }
                case 5:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.7f) return;
                    ShotHere("g70_doorB_open.png", 55f);
                    PlacePlayer(new Vector3(-5.60f, 0f, 4.70f), new Vector3(4.20f, 1.60f, 9.00f));
                    Next(6);
                    return;
                }
                case 6:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.7f) return;
                    ShotHere("g70_wing.png", 55f);
                    Finish("DONE");
                    return;
                }
            }
        }

        static void ReportGapAndRoutes()
        {
            // ① 右侧封板包围盒 / 碰撞体
            var jamb = FindTransformExact("WingNNorthJambRight");
            if (jamb == null)
            {
                Log.Add("封板 WingNNorthJambRight：未找到 ✘");
            }
            else
            {
                Bounds b = new Bounds(jamb.position, Vector3.zero);
                bool has = false;
                foreach (var r in jamb.GetComponentsInChildren<Renderer>(true))
                {
                    if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
                }
                var col = jamb.GetComponent<Collider>();
                Log.Add($"封板 WingNNorthJambRight：pos={jamb.position.ToString("F2")} " +
                    $"bounds min={b.min.ToString("F2")} max={b.max.ToString("F2")} 碰撞={(col != null && col.enabled)}");
                bool xCover = b.min.x <= 3.83f && b.max.x >= 4.34f;
                bool yCover = b.min.y <= 0.02f && b.max.y >= 2.08f;
                Log.Add($"封板覆盖右侧缝隙：X={xCover} Y={yCover}");
            }

            // ② 三情景路线出口指向与 B 锚点链
            var route = UnityEngine.Object.FindFirstObjectByType<PaperRouteScenario>();
            if (route == null || route.routeSets == null) { Log.Add("PaperRouteScenario 未找到 ✘"); return; }
            foreach (var s in route.routeSets)
            {
                if (s == null) continue;
                var sb = new StringBuilder();
                sb.Append($"情景[{s.scenarioKey}] exitA={s.exitIndexA} exitB={s.exitIndexB}");
                DumpAnchors(s.routeAAnchors, "A", sb);
                DumpAnchors(s.routeBAnchors, "B", sb);
                Log.Add(sb.ToString());
            }
        }

        static void DumpAnchors(Transform[] anchors, string tag, StringBuilder sb)
        {
            if (anchors == null || anchors.Length == 0) { sb.Append($"  {tag}: <null>"); return; }
            var last = anchors[anchors.Length - 1].position;
            sb.Append($"  {tag}: 锚点 {anchors.Length} 个，末点={last.ToString("F2")}");
        }

        static void CheckNorthDoor()
        {
            var exits = UnityEngine.Object.FindObjectsByType<ExitDoor>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var d in exits)
            {
                if (d == null || d.exitIndex != 1) continue;
                d.UnlockSilently();
                bool opened = d.TryOpenByPlayer();
                Log.Add($"北门：IsUnlocked={d.IsUnlocked} TryOpen={opened} IsOpen={d.IsOpen} 可通行={d.IsPassable}");
                if (d.existingDoorRoot != null)
                    Log.Add($"北门门扇转角={d.existingDoorRoot.localRotation.eulerAngles.ToString("F1")}");
            }
        }

        static Transform FindTransformExact(string exact)
        {
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (tr != null && tr.name == exact) return tr;
            return null;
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
            catch (Exception e) { Debug.LogError("[G70] 报告写入失败：" + e.Message); }
            Debug.Log("[G70] " + tag);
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
