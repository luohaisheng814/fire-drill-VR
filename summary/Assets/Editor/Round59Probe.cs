// 第 59 轮玩家视角验收：双安全出口 + 南侧集合平台 / 双出口各两条走廊 / 路线牌弹窗化。
// 覆盖：
//   1 场景内存在 2 个出口（东侧主出口 exitIndex=0、南侧备用出口 exitIndex=1）
//   2 ExitHub 登记两个集合平台，UnlockAll 同时解锁
//   3 三情景的出口 B 备用走廊 C/D 锚点链与状态牌齐备
//   4 路线牌弹窗组件存在、文案非空；OpenNow 后面板展开，关闭后收起
//   5 玩家视角截图：东侧出口 / 南侧出口与平台 / 路线牌弹窗
// 截图 1600×900，玩家眼高 1.62 m，FOV 55；批处理前已关闭 ISDKEngineTelemetry。
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using FireSafety;

namespace FireSafety.EditorTools
{
    public static class Round59Probe
    {
        const string ScenePath = "Assets/Scenes/FireSafetyOffice.unity";
        const string ShotDir = @"D:\43763\VR\summary\Logs\shots";
        const string ReportPath = @"D:\43763\VR\summary\Logs\shots\_round59_probe.txt";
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

        static void Say(string s) { Debug.Log("[G59] " + s); Log.Add(s); }
        static void Fail(string s) { if (Fails.Contains(s)) return; Debug.LogError("[G59] × " + s); Log.Add("× " + s); Fails.Add(s); }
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
            if (!_entered) { _entered = true; _t0 = Time.realtimeSinceStartup; Say("进入 Play 模式（玩家视角 1.62 米）"); }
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
                    var exits = UnityEngine.Object.FindObjectsByType<ExitDoor>(
                        FindObjectsInactive.Include, FindObjectsSortMode.None);
                    Check("场景内存在 2 个安全出口", exits != null && exits.Length == 2,
                        "count=" + (exits == null ? -1 : exits.Length));

                    ExitDoor exitA = null, exitB = null;
                    foreach (var d in exits)
                    {
                        if (d.exitIndex == 0) exitA = d;
                        else if (d.exitIndex == 1) exitB = d;
                    }
                    Check("东侧主出口在 (5.25, 1.02)", exitA != null && Vector2.Distance(
                        new Vector2(exitA.transform.position.x, exitA.transform.position.z),
                        new Vector2(5.25f, 1.02f)) < 0.3f,
                        exitA != null ? exitA.transform.position.ToString("F2") : "null");
                    Check("南侧备用出口在 (-1.50, -7.85)", exitB != null && Vector2.Distance(
                        new Vector2(exitB.transform.position.x, exitB.transform.position.z),
                        new Vector2(-1.50f, -7.85f)) < 0.3f,
                        exitB != null ? exitB.transform.position.ToString("F2") : "null");

                    var hub = UnityEngine.Object.FindFirstObjectByType<ExitHub>(FindObjectsInactive.Include);
                    Check("ExitHub 已装配", hub != null);
                    if (hub != null)
                    {
                        Check("登记两个集合平台", hub.assemblyPoints != null && hub.assemblyPoints.Count == 2,
                            "count=" + (hub.assemblyPoints == null ? 0 : hub.assemblyPoints.Count));
                        hub.UnlockAll();
                        Check("UnlockAll 后两个出口均已解锁",
                            (exitA == null || exitA.IsUnlocked) && (exitB == null || exitB.IsUnlocked));
                        bool nearA = hub.IsNearAssembly(new Vector3(9.20f, 0f, 0f), out float dA);
                        bool nearB = hub.IsNearAssembly(new Vector3(-1.50f, 0f, -10.20f), out float dB);
                        Check("东侧圆盘判为集合点", nearA, dA.ToString("0.00"));
                        Check("南侧圆盘判为集合点", nearB, dB.ToString("0.00"));
                    }

                    var plazaB = GameObject.Find("OutdoorPlazaB");
                    Check("南侧集合平台已搭建", plazaB != null && plazaB.transform.Find("PlazaBRing") != null);

                    // 三情景备用走廊 C/D
                    var route = UnityEngine.Object.FindFirstObjectByType<PaperRouteScenario>(FindObjectsInactive.Include);
                    Check("路线导演存在", route != null && route.routeSets != null);
                    if (route != null && route.routeSets != null)
                    {
                        int okSets = 0;
                        foreach (var s in route.routeSets)
                        {
                            if (s == null) continue;
                            bool cOk = s.routeCAnchors != null && s.routeCAnchors.Length >= 3;
                            bool dOk = s.routeDAnchors != null && s.routeDAnchors.Length >= 3;
                            bool signOk = s.signC != null && s.signD != null;
                            bool exitOk = s.exitIndexB == 1;
                            if (cOk && dOk && signOk && exitOk) okSets++;
                            Check(s.scenarioKey + " 备用走廊 C/D 已装配", cOk && dOk && signOk && exitOk,
                                "C=" + (s.routeCAnchors == null ? 0 : s.routeCAnchors.Length)
                                + " D=" + (s.routeDAnchors == null ? 0 : s.routeDAnchors.Length));
                        }
                        Check("三个情景都配齐备用走廊", okSets == 3, "ok=" + okSets);

                        int popupTotal = 0, popupOk = 0;
                        foreach (var s in route.routeSets)
                        {
                            if (s == null) continue;
                            foreach (var sign in new[] { s.signA, s.signB, s.signC, s.signD })
                            {
                                if (sign == null) continue;
                                popupTotal++;
                                var pop = sign.GetComponent<SignPopup>();
                                if (pop != null && !string.IsNullOrEmpty(pop.title) && !string.IsNullOrEmpty(pop.body)) popupOk++;
                            }
                        }
                        Check("路线牌弹窗组件齐备且文案非空", popupTotal > 0 && popupOk == popupTotal, popupOk + "/" + popupTotal);
                    }
                    Next(2);
                    return;
                }

                // 玩家视角：南侧备用出口与平台
                case 2:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.3f) return;
                    PlacePlayer(new Vector3(-1.20f, 0f, -5.00f), new Vector3(-1.50f, 1.20f, -10.20f));
                    Next(3);
                    return;
                }

                case 3:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.8f) return;
                    Check("玩家站在南侧走廊内（眼高 1.5–2.35 m）",
                        _cam.position.y > 1.5f && _cam.position.y < 2.35f,
                        "eye=" + _cam.position.y.ToString("0.00"));
                    ShotHere("g59_south_exit.png", 55f);
                    Next(4);
                    return;
                }

                // 玩家视角：东侧主出口
                case 4:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.3f) return;
                    PlacePlayer(new Vector3(4.20f, 0f, 1.02f), new Vector3(8.60f, 1.30f, 1.02f));
                    Next(5);
                    return;
                }

                case 5:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.8f) return;
                    ShotHere("g59_east_exit.png", 55f);
                    Next(6);
                    return;
                }

                // 路线牌弹窗：打开 → 截图 → 关闭
                case 6:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.3f) return;
                    var pops = UnityEngine.Object.FindObjectsByType<SignPopup>(
                        FindObjectsInactive.Include, FindObjectsSortMode.None);
                    Check("场景内存在路线牌弹窗组件", pops != null && pops.Length > 0, "count=" + (pops == null ? 0 : pops.Length));
                    if (pops != null && pops.Length > 0)
                    {
                        var pop = pops[0];
                        PlacePlayer(pop.transform.position, pop.transform.position + Vector3.forward);
                        pop.OpenNow();
                        Next(7);
                    }
                    else Next(8);
                    return;
                }

                case 7:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.8f) return;
                    var dbgActive = SignPopup.Active;
                    var dbgCanvas = GameObject.Find("Canvas_SignPopup");
                    Say("诊断：Active=" + (dbgActive != null ? dbgActive.name : "null")
                        + " PanelOpen=" + SignPopup.PanelOpen
                        + " canvas=" + (dbgCanvas != null ? (dbgCanvas.activeInHierarchy ? "on" : "off") : "missing")
                        + " canvasPos=" + (dbgCanvas != null ? dbgCanvas.transform.position.ToString("F2") : "-")
                        + " children=" + (dbgCanvas != null ? dbgCanvas.transform.childCount : -1));
                    Check("弹窗已展开", SignPopup.PanelOpen);
                    ShotHere("g59_sign_popup.png", 55f);
                    var active = SignPopup.Active;
                    if (active != null) active.Close();
                    Check("弹窗关闭接口生效", !SignPopup.PanelOpen);
                    Next(8);
                    return;
                }

                case 8:
                {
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
            catch (Exception e) { Debug.LogError("[G59] 报告写入失败：" + e.Message); }
            Debug.Log("[G59] " + tag + "，失败数=" + Fails.Count);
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
