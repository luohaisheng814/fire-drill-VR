// 第 77 轮玩家视角探针：复核空地知识板 / 情景展板「出门前隐藏、穿出安全出口后再显示」。
// 阶段：进 Play → 选中文 → 记录揭示前隐藏状态 → 触发 RevealPlaza（等价玩家走出出口）→ 空地机位截图。
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FireSafety;

namespace FireSafety.EditorTools
{
    public static class Round77Shot
    {
        const string ScenePath = "Assets/Scenes/FireSafetyOffice.unity";
        const string ShotDir = @"D:\43763\VR\summary\Logs\shots";
        const string ReportPath = @"D:\43763\VR\summary\Logs\shots\_round77_shot.txt";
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
                    LogPlazaState("揭示前");
                    Next(1); return;
                }
                case 1:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.4f) return;
                    // 模拟玩家穿出安全出口：触发全部空地知识板揭示。
                    RevealAllPlaza();
                    LogPlazaState("揭示后");
                    // 东侧广场：通用知识墙（朝西对着从出口走出来的玩家）
                    PlacePlayer(new Vector3(9.60f, 0f, 0.20f), new Vector3(13.40f, 1.30f, 0f));
                    Next(2); return;
                }
                case 2:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g77_plaza_east_wall.png", 58f);
                    // 东侧广场：三情景展板
                    PlacePlayer(new Vector3(11.90f, 0f, 0.10f), new Vector3(10.60f, 1.30f, 0.05f));
                    Next(3); return;
                }
                case 3:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g77_plaza_east_scenarios.png", 58f);
                    // 北侧备用出口广场
                    PlacePlayer(new Vector3(3.60f, 0f, 11.80f), new Vector3(3.60f, 1.30f, 13.10f));
                    Next(4); return;
                }
                case 4:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g77_plaza_north.png", 58f);
                    Finish("DONE"); return;
                }
            }
        }

        static void RevealAllPlaza()
        {
            foreach (var w in UnityEngine.Object.FindObjectsByType<PlazaKnowledgeBoard>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (w != null) w.RevealPlaza();
            }
            foreach (var s in UnityEngine.Object.FindObjectsByType<ScenarioKnowledgeBoards>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (s != null) s.RevealPlaza();
            }
        }

        static void LogPlazaState(string tag)
        {
            foreach (var w in UnityEngine.Object.FindObjectsByType<PlazaKnowledgeBoard>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (w == null) continue;
                var wall = w.transform.Find("PlazaKnowledgeWall");
                var floor = w.transform.Find("KnowledgeFloorText");
                bool wallOn = wall != null && wall.gameObject.activeInHierarchy;
                bool floorOn = floor != null && floor.gameObject.activeInHierarchy;
                Log.Add($"{tag} 通用知识墙 [{w.name}] 展板活动={wallOn} 地面字活动={floorOn} TextCount={w.TextCount}");
            }
            foreach (var s in UnityEngine.Object.FindObjectsByType<ScenarioKnowledgeBoards>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (s == null) continue;
                var root = s.transform.Find("ScenarioKnowledgeBoards");
                bool on = root != null && root.gameObject.activeInHierarchy;
                Log.Add($"{tag} 情景展板 [{s.name}] 活动={on} 板块数={s.BoardCount}");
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
            catch (Exception e) { Debug.LogError("[G77] 报告写入失败：" + e.Message); }
            Debug.Log("[G77] " + tag);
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
