// 第 76 轮玩家视角探针：隔断门复位两侧 + 新区分隔墙面消闪烁复核 + 既有布置回归。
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
    public static class Round76Shot
    {
        const string ScenePath = "Assets/Scenes/FireSafetyOffice.unity";
        const string ShotDir = @"D:\43763\VR\summary\Logs\shots";
        const string ReportPath = @"D:\43763\VR\summary\Logs\shots\_round76_shot.txt";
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
                    DumpDividerDoor();
                    Next(1); return;
                }
                case 1:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.4f) return;
                    // 隔断门 (6.75,4.00)：从旧房间侧向新区看
                    PlacePlayer(new Vector3(5.00f, 0f, 4.00f), new Vector3(7.20f, 1.30f, 4.00f));
                    Next(2); return;
                }
                case 2:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g76_divider_west.png", 58f);
                    PlacePlayer(new Vector3(7.70f, 0f, 4.00f), new Vector3(6.20f, 1.30f, 4.00f));
                    Next(3); return;
                }
                case 3:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g76_divider_east.png", 58f);
                    // 新区内回望分隔墙（消闪烁面）
                    PlacePlayer(new Vector3(2.00f, 0f, 5.20f), new Vector3(4.13f, 1.30f, 4.00f));
                    Next(4); return;
                }
                case 4:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g76_wing_divider.png", 58f);
                    // 北门②
                    PlacePlayer(new Vector3(3.60f, 0f, 7.20f), new Vector3(3.60f, 1.30f, 10.00f));
                    Next(5); return;
                }
                case 5:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g76_north_door.png", 58f);
                    // 新区东北向（对齐第二张截图机位）
                    PlacePlayer(new Vector3(2.00f, 0f, 7.80f), new Vector3(6.50f, 1.30f, 9.00f));
                    Next(6); return;
                }
                case 6:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g76_wing_ne.png", 58f);
                    // 新区东墙 / 报警
                    PlacePlayer(new Vector3(5.60f, 0f, 6.50f), new Vector3(7.16f, 1.30f, 6.50f));
                    Next(7); return;
                }
                case 7:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g76_wing_east.png", 58f);
                    // 大厅全景回归
                    PlacePlayer(new Vector3(0.00f, 0f, 2.20f), new Vector3(0.00f, 1.30f, 4.20f));
                    Next(8); return;
                }
                case 8:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g76_lobby.png", 58f);
                    PlacePlayer(new Vector3(-3.00f, 0f, -1.50f), new Vector3(-6.00f, 1.30f, -3.00f));
                    Next(9); return;
                }
                case 9:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g76_old_office.png", 58f);
                    PlacePlayer(new Vector3(-3.00f, 0f, 7.40f), new Vector3(-6.56f, 1.30f, 7.40f));
                    Next(10); return;
                }
                case 10:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g76_west_lounge.png", 58f);
                    Finish("DONE"); return;
                }
            }
        }

        static void DumpDividerDoor()
        {
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                if (tr.name != "door_a_variant" && tr.name != "R76DividerDoorLintel") continue;
                var rend = tr.GetComponentInChildren<Renderer>(true);
                string rb = rend != null ? rend.bounds.center.ToString("F2") + " size=" + rend.bounds.size.ToString("F2") : "-";
                Log.Add(tr.name + " @(" + tr.position.x.ToString("F2") + "," + tr.position.y.ToString("F2") + "," + tr.position.z.ToString("F2") + ") active=" + tr.gameObject.activeInHierarchy + " rb=" + rb);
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
            catch (Exception e) { Debug.LogError("[G76] 报告写入失败：" + e.Message); }
            Debug.Log("[G76] " + tag);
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
