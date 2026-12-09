// 第 69 轮截图：北门关闭（遮挡台面已拆除、门洞暴露）/ 东侧复制茶水间 / 西侧休闲区 / 北侧知识板与地面字翻正 / 北门开门。
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FireSafety;

namespace FireSafety.EditorTools
{
    public static class Round69Shot
    {
        const string ScenePath = "Assets/Scenes/FireSafetyOffice.unity";
        const string ShotDir = @"D:\43763\VR\summary\Logs\shots";
        const string ReportPath = @"D:\43763\VR\summary\Logs\shots\_round69_shot.txt";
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
                    ReportSceneState();
                    Next(1);
                    return;
                }
                case 1:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.5f) return;
                    // 北门（出口②）关闭状态，室内朝北看：门前遮挡台面已拆除，门洞暴露
                    PlacePlayer(new Vector3(3.60f, 0f, 8.55f), new Vector3(3.60f, 1.30f, 9.60f));
                    Next(2);
                    return;
                }
                case 2:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.7f) return;
                    ShotHere("g69_doorB.png", 55f);
                    Next(3);
                    return;
                }
                case 3:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.3f) return;
                    // 新区东侧：复制过来的茶水间
                    PlacePlayer(new Vector3(3.40f, 0f, 8.10f), new Vector3(6.55f, 1.00f, 7.90f));
                    Next(4);
                    return;
                }
                case 4:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.7f) return;
                    ShotHere("g69_pantry.png", 55f);
                    Next(5);
                    return;
                }
                case 5:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.3f) return;
                    // 新区西侧：休闲区
                    PlacePlayer(new Vector3(-3.90f, 0f, 8.50f), new Vector3(-5.20f, 1.00f, 8.50f));
                    Next(6);
                    return;
                }
                case 6:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.7f) return;
                    ShotHere("g69_lounge.png", 55f);
                    Next(7);
                    return;
                }
                case 7:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.3f) return;
                    // 北侧广场知识板 + 地面字：文字是否翻正
                    PlacePlayer(new Vector3(3.60f, 0f, 10.40f), new Vector3(3.60f, 1.30f, 13.30f));
                    Next(8);
                    return;
                }
                case 8:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.7f) return;
                    ShotHere("g69_boards.png", 55f);
                    Next(9);
                    return;
                }
                case 9:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.3f) return;
                    CheckNorthDoor();
                    Next(10);
                    return;
                }
                case 10:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 1.4f) return;
                    var exits = UnityEngine.Object.FindObjectsByType<ExitDoor>(
                        FindObjectsInactive.Include, FindObjectsSortMode.None);
                    foreach (var d in exits)
                    {
                        if (d == null || d.exitIndex != 1) continue;
                        Log.Add($"北门(开到位)：IsOpen={d.IsOpen} 可通行={d.IsPassable}");
                        if (d.existingDoorRoot != null)
                            Log.Add($"北门(开到位)门扇转角={d.existingDoorRoot.localRotation.eulerAngles.ToString("F1")}");
                    }
                    PlacePlayer(new Vector3(3.60f, 0f, 8.55f), new Vector3(3.60f, 1.30f, 9.60f));
                    Next(11);
                    return;
                }
                case 11:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.7f) return;
                    ShotHere("g69_doorB_open.png", 55f);
                    PlacePlayer(new Vector3(-5.60f, 0f, 4.70f), new Vector3(4.20f, 1.60f, 9.00f));
                    Next(12);
                    return;
                }
                case 12:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.7f) return;
                    ShotHere("g69_wing.png", 55f);
                    Finish("DONE");
                    return;
                }
            }
        }

        static void ReportSceneState()
        {
            int pantry = 0, lounge = 0, loungeChair = 0, leftoverDebris = 0;
            bool counterGone = true, coffeeGone = true, stoolGone = true, lintelPresent = false;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                if (tr.name == "PantryCopy") pantry = tr.childCount;
                if (tr.name == "WingLounge") lounge = tr.childCount;
                if (tr.name.StartsWith("LoungeChair_")) loungeChair++;
                if (tr.name == "WingNNorthLintel") lintelPresent = true;
                if (tr.name == "WingNCounter") counterGone = false;
                if (tr.name == "WingNCoffeeTable") coffeeGone = false;
                if (tr.name == "WingNStool") stoolGone = false;
                if (tr.position.z > 4.0f && tr.position.z < 9.6f &&
                    (tr.name.StartsWith("RouteBox_") || tr.name.StartsWith("RoutePaper_")))
                    leftoverDebris++;
            }
            Log.Add($"场景：PantryCopy 子件={pantry}，WingLounge 子件={lounge}（休闲椅 {loungeChair}），新区残留杂物={leftoverDebris}");
            Log.Add($"遮挡拆除：台面={counterGone} 茶几={coffeeGone} 凳={stoolGone}；门楣封板={lintelPresent}");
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
            catch (Exception e) { Debug.LogError("[G69] 报告写入失败：" + e.Message); }
            Debug.Log("[G69] " + tag);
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
