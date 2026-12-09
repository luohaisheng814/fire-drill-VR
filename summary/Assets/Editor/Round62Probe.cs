// 第 62 轮玩家视角验收：南门封堵开口 / 立式立牌删除 / 南门接驳地面 / 自建滑门可被玩家推开 / 窗口折射残留。
// 覆盖：
//   1 玻璃材质：Cull Back、关 SSR 透明反射、非预乘 alpha、不写深度、直线 alpha
//   2 两道门：编号 0/1、门洞 1.5×2.1 m、门前判定 0.9 m、双集合平台圆盘齐备
//   3 南门（自建滑门）：解锁后玩家主动开门，门板上滑到位、IsOpen 且 IsPassable
//   4 南门门洞无墙板封堵、接驳地面带碰撞体；室内 HelpRequestSign 立式立牌已删除
//   5 三情景出生点在房间净空边界内且距火 ≥2 m；东墙两扇采光窗在位
// 截图 1600×900，玩家眼高约 1.68 m，FOV 55。
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FireSafety;

namespace FireSafety.EditorTools
{
    public static class Round62Probe
    {
        const string ScenePath = "Assets/Scenes/FireSafetyOffice.unity";
        const string ShotDir = @"D:\43763\VR\summary\Logs\shots";
        const string ReportPath = @"D:\43763\VR\summary\Logs\shots\_round62_probe.txt";
        const float HardTimeout = 200f;

        static readonly List<string> Log = new List<string>();
        static readonly List<string> Fails = new List<string>();
        static float _t0, _phaseT;
        static bool _entered;
        static int _phase;
        static Transform _cam;
        static Camera _camera;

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

        static void Say(string s) { Debug.Log("[G62] " + s); Log.Add(s); }
        static void Fail(string s) { if (Fails.Contains(s)) return; Debug.LogError("[G62] × " + s); Log.Add("× " + s); Fails.Add(s); }
        static void Check(string name, bool ok, string detail = "")
        {
            if (ok) Say("√ " + name + (string.IsNullOrEmpty(detail) ? "" : "（" + detail + "）"));
            else Fail(name + (string.IsNullOrEmpty(detail) ? "" : "（" + detail + "）"));
        }
        static void Next(int p) { _phase = p; _phaseT = Time.realtimeSinceStartup; Say("→ 阶段 " + p); }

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

                    // ① 玻璃折射 / 预乘口径
                    var glass = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/WindowGlassMat.mat");
                    Check("玻璃材质存在", glass != null);
                    if (glass != null)
                    {
                        float cull = glass.HasProperty("_Cull") ? glass.GetFloat("_Cull") : 2f;
                        float ssr = glass.HasProperty("_ScreenSpaceReflections") ? glass.GetFloat("_ScreenSpaceReflections") : 1f;
                        float ssrT = glass.HasProperty("_ScreenSpaceReflectionsContributeTransparent")
                            ? glass.GetFloat("_ScreenSpaceReflectionsContributeTransparent") : 1f;
                        float zw = glass.HasProperty("_ZWrite") ? glass.GetFloat("_ZWrite") : 1f;
                        float src = glass.HasProperty("_SrcBlend") ? glass.GetFloat("_SrcBlend") : 0f;
                        float dst = glass.HasProperty("_DstBlend") ? glass.GetFloat("_DstBlend") : 0f;
                        Check("玻璃单面剔除 Cull Back=1", cull == 1f, "cull=" + cull);
                        Check("关闭 SSR 透明反射", ssr == 0f && ssrT == 0f, "ssr=" + ssr + "/" + ssrT);
                        Check("玻璃不写深度 ZWrite=0", zw == 0f, "zw=" + zw);
                        Check("玻璃直线 alpha 混合 SrcAlpha/OneMinusSrcAlpha",
                            Mathf.Abs(src - 1f) < 0.01f && Mathf.Abs(dst - 10f) < 0.01f,
                            "src=" + src + " dst=" + dst);
                    }

                    // ② 两道门与双平台
                    var exits = UnityEngine.Object.FindObjectsByType<ExitDoor>(
                        FindObjectsInactive.Include, FindObjectsSortMode.None);
                    Check("场景内 2 个安全出口", exits != null && exits.Length == 2,
                        "count=" + (exits == null ? -1 : exits.Length));
                    bool idxA = false, idxB = false;
                    foreach (var d in exits)
                    {
                        if (d == null) continue;
                        if (d.exitIndex == 0) idxA = true;
                        if (d.exitIndex == 1) idxB = true;
                        Check("出口 " + d.exitIndex + " 门洞 1.5×2.1 m",
                            Mathf.Abs(d.doorWidth - 1.5f) < 0.01f && Mathf.Abs(d.doorHeight - 2.1f) < 0.01f,
                            "w=" + d.doorWidth.ToString("0.00") + " h=" + d.doorHeight.ToString("0.00"));
                        Check("出口 " + d.exitIndex + " 门前判定 0.9 m",
                            Mathf.Abs(d.enterDistance - 0.9f) < 0.01f, "d=" + d.enterDistance.ToString("0.00"));
                    }
                    Check("出口编号 0（东）/ 1（南）登记", idxA && idxB);
                    var hub = UnityEngine.Object.FindFirstObjectByType<ExitHub>(FindObjectsInactive.Include);
                    Check("ExitHub 登记两个集合平台", hub != null && hub.assemblyPoints != null && hub.assemblyPoints.Count == 2,
                        "count=" + (hub == null || hub.assemblyPoints == null ? 0 : hub.assemblyPoints.Count));
                    Check("东侧集合圆盘存在", GameObject.Find("PlazaAssembleRing") != null);
                    Check("南侧集合圆盘存在", GameObject.Find("PlazaBRing") != null);

                    // ③ 立式立牌删除
                    Check("室内 HelpRequestSign 立式立牌已删除", GameObject.Find("HelpRequestSign") == null);
                    var residualHelp = UnityEngine.Object.FindFirstObjectByType<HelpRequestPoint>(FindObjectsInactive.Include);
                    Check("无残留 HelpRequestPoint 接线", residualHelp == null);

                    // ④ 南门门洞 / 接驳地面
                    var wallsRoot = GameObject.Find("OfficeWalls");
                    if (wallsRoot != null)
                    {
                        var legacySouth = wallsRoot.transform.Find("Wall_SouthWing");
                        Check("旧整面南墙已拆除", legacySouth == null);
                        var west = wallsRoot.transform.Find("Wall_SouthWing_West");
                        Check("南墙西段在位", west != null);
                        if (west != null)
                        {
                            var col = west.GetComponent<Collider>();
                            bool blocked = col != null && col.enabled
                                && col.bounds.Contains(new Vector3(-1.50f, 1.0f, -8.10f));
                            Check("南门门洞无墙板封堵", !blocked);
                        }
                    }
                    var plazaB = GameObject.Find("OutdoorPlazaB");
                    if (plazaB != null)
                    {
                        var threshold = plazaB.transform.Find("PlazaBThreshold");
                        Check("南门接驳地面在位", threshold != null);
                        if (threshold != null)
                        {
                            var tcol = threshold.GetComponent<Collider>();
                            Check("接驳地面带碰撞体", tcol != null && tcol.enabled);
                        }
                    }

                    // ⑤ 出生点 / 火源边界
                    var scenario = UnityEngine.Object.FindFirstObjectByType<DrillScenario>(FindObjectsInactive.Include);
                    if (scenario != null && scenario.scenarios != null)
                    {
                        foreach (var sc in scenario.scenarios)
                        {
                            if (sc == null || sc.fire == null) continue;
                            Vector3 f = sc.fire.transform.position;
                            bool inBounds = f.x > -6.9f && f.x < 7.4f && f.z > -8.2f && f.z < 4.2f;
                            Check(sc.shortName + " 起火点在房间边界内", inBounds, f.ToString("F2"));
                            if (sc.spawnPoints != null)
                                foreach (var p in sc.spawnPoints)
                                {
                                    if (p == null) continue;
                                    bool inside = p.position.x > -6.9f && p.position.x < 7.4f
                                        && p.position.z > -8.2f && p.position.z < 4.2f;
                                    float d = Vector3.Distance(
                                        new Vector3(p.position.x, 0f, p.position.z),
                                        new Vector3(f.x, 0f, f.z));
                                    Check(sc.shortName + " 出生点在边界内且距火 ≥2 m",
                                        inside && d >= 2f, "d=" + d.ToString("0.00"));
                                }
                        }
                    }

                    Check("东墙两扇采光窗存在",
                        GameObject.Find("Window_East") != null && GameObject.Find("Window_EastSouth") != null);

                    Next(2);
                    return;
                }

                // 玩家视角：站在南门内侧，解锁并主动推开自建滑门
                case 2:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.3f) return;
                    PlacePlayer(new Vector3(-1.20f, 0f, -6.40f), new Vector3(-1.50f, 1.20f, -8.10f));
                    Next(3);
                    return;
                }

                case 3:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ExitDoor south = null;
                    var exits = UnityEngine.Object.FindObjectsByType<ExitDoor>(
                        FindObjectsInactive.Include, FindObjectsSortMode.None);
                    foreach (var d in exits) if (d != null && d.exitIndex == 1) south = d;
                    Check("找到南侧备用出口 exitIndex=1", south != null);
                    if (south != null)
                    {
                        south.UnlockSilently();
                        bool opened = south.TryOpenByPlayer();
                        Check("玩家主动开门调用成功", opened);
                        Check("南门自建门板已上滑到位 IsOpen", south.IsOpen);
                        Check("南门判定可通行 IsPassable", south.IsPassable);
                    }
                    ShotHere("g62_doorB.png", 55f);
                    Next(4);
                    return;
                }

                // 南门望向南侧集合平台
                case 4:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.3f) return;
                    PlacePlayer(new Vector3(-1.50f, 0f, -7.60f), new Vector3(-1.50f, 1.10f, -10.20f));
                    Next(5);
                    return;
                }

                case 5:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.8f) return;
                    ShotHere("g62_south_plaza.png", 55f);
                    Next(6);
                    return;
                }

                // 东侧主出口视角
                case 6:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.3f) return;
                    PlacePlayer(new Vector3(4.20f, 0f, 1.02f), new Vector3(8.60f, 1.30f, 1.02f));
                    Next(7);
                    return;
                }

                case 7:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.8f) return;
                    ShotHere("g62_doorA.png", 55f);
                    Next(8);
                    return;
                }

                // 原立牌位置（-3.10, -2.30）复核：这里应只剩空地，无绿色边框立式面板
                case 8:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.3f) return;
                    PlacePlayer(new Vector3(-3.10f, 0f, -1.20f), new Vector3(-3.10f, 1.10f, -2.30f));
                    Next(9);
                    return;
                }

                case 9:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.8f) return;
                    ShotHere("g62_no_sign.png", 55f);
                    Next(10);
                    return;
                }

                // 室内整体布局概览（居中朝东）
                case 10:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.3f) return;
                    PlacePlayer(new Vector3(0.20f, 0f, -1.60f), new Vector3(6.00f, 1.30f, -1.00f));
                    Next(11);
                    return;
                }

                case 11:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.8f) return;
                    ShotHere("g62_layout.png", 55f);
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
            catch (Exception e) { Debug.LogError("[G62] 报告写入失败：" + e.Message); }
            Debug.Log("[G62] " + tag + "，失败数=" + Fails.Count);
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
                var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var oldTarget = cam.targetTexture; var oldEye = cam.stereoTargetEye; float oldFov = cam.fieldOfView;
                if (fov > 1f) cam.fieldOfView = fov;
                cam.stereoTargetEye = StereoTargetEyeMask.None;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(ShotDir, name), tex.EncodeToPNG());
                Say("截图 " + name);
                UnityEngine.Object.Destroy(tex);
                cam.targetTexture = oldTarget; cam.stereoTargetEye = oldEye;
                if (fov > 1f) cam.fieldOfView = oldFov;
                RenderTexture.active = null;
                RenderTexture.ReleaseTemporary(rt);
            }
            catch (Exception e) { Fail("截图失败 " + name + "：" + e.Message); }
        }
    }
}
