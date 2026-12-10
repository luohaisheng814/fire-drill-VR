// 第 75 轮玩家视角探针：先在候选门位周围多角度截图定位，再复核改动与通道净空。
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
    public static class Round75Shot
    {
        const string ScenePath = "Assets/Scenes/FireSafetyOffice.unity";
        const string ShotDir = @"D:\43763\VR\summary\Logs\shots";
        const string ReportPath = @"D:\43763\VR\summary\Logs\shots\_round75_shot.txt";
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
                    DumpDoors();
                    Next(1); return;
                }
                case 1:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.4f) return;
                    // 东门 ExitDoor 附近：从房间内向东看
                    PlacePlayer(new Vector3(3.20f, 0f, 1.02f), new Vector3(7.00f, 1.30f, 1.02f));
                    Next(2); return;
                }
                case 2:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g75_east_door.png", 58f);
                    // 北门 ExitDoorB 附近：从新区内向北看
                    PlacePlayer(new Vector3(3.60f, 0f, 7.20f), new Vector3(3.60f, 1.30f, 10.00f));
                    Next(3); return;
                }
                case 3:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g75_north_door.png", 58f);
                    // 隔断门 door_a_variant @(6.75,4.00)，从西侧看
                    PlacePlayer(new Vector3(5.00f, 0f, 4.00f), new Vector3(7.20f, 1.30f, 4.00f));
                    Next(31); return;
                }
                case 31:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g75_divider_west.png", 58f);
                    // 从东侧看
                    PlacePlayer(new Vector3(7.60f, 0f, 4.00f), new Vector3(6.30f, 1.30f, 4.00f));
                    Next(32); return;
                }
                case 32:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g75_divider_east.png", 58f);
                    // R71 封板位置（x≈2.52,z=0）
                    PlacePlayer(new Vector3(0.00f, 0f, 0.00f), new Vector3(3.20f, 1.30f, 0.00f));
                    Next(4); return;
                }
                case 4:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g75_seal_wall.png", 58f);
                    // 大厅全景
                    PlacePlayer(new Vector3(0.00f, 0f, 2.20f), new Vector3(0.00f, 1.30f, 4.20f));
                    Next(5); return;
                }
                case 5:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g75_lobby.png", 58f);
                    // 旧室工位区
                    PlacePlayer(new Vector3(-3.00f, 0f, -1.50f), new Vector3(-6.00f, 1.30f, -3.00f));
                    Next(6); return;
                }
                case 6:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g75_old_office.png", 58f);
                    // 西侧休闲区
                    PlacePlayer(new Vector3(-3.00f, 0f, 7.40f), new Vector3(-6.56f, 1.30f, 7.40f));
                    Next(7); return;
                }
                case 7:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g75_west_lounge.png", 58f);
                    Finish("DONE"); return;
                }
            }
        }

        static void DumpDoors()
        {
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                string n = tr.name;
                if (n != "ExitDoor" && n != "ExitDoorB" && n != "ExitDoorBLeaf"
                    && n != "R71RoomDoorSeal" && !n.Contains("Door Frame")) continue;
                var p = tr.position;
                var rend = tr.GetComponentInChildren<Renderer>(true);
                string rb = rend != null ? rend.bounds.center.ToString("F2") + " size=" + rend.bounds.size.ToString("F2") : "-";
                Log.Add(n + " @(" + p.x.ToString("F2") + "," + p.y.ToString("F2") + "," + p.z.ToString("F2") + ") parent=" + (tr.parent != null ? tr.parent.name : "-") + " rb=" + rb);
            }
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
            catch (Exception e) { Debug.LogError("[G75] 报告写入失败：" + e.Message); }
            Debug.Log("[G75] " + tag);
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
