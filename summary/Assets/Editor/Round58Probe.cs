// 第 58 轮玩家视角验收：저자세 대피（연기층 아래 맑은 공기）+ 소화기 배치 적합성（NFTC 101 보행거리 20 m）。
// 覆盖：
//   1 组件齐全：生命值 / 烟雾区 / 적합성 HUD / 流程
//   2 站立在烟层里：HUD 显示「烟层中 · 站立」，扣血间隔 10 s
//   3 蹲下（C）：视线降到 1.15 m 以下，HUD 转「烟层下方 · 低姿」，间隔 25 s
//   4 起身复位
//   5 적합성 HUD 近处读数（站在 01 号瓶旁）
//   6 적합성 HUD 远处读数（出口通道）
//   7 真实情景：电气双路线起火 → 烟 + 两块 HUD 同屏不重叠
//   8 教学面板时 HUD 隐藏 / 恢复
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
    public static class Round58Probe
    {
        const string ScenePath = "Assets/Scenes/FireSafetyOffice.unity";
        const string ShotDir = @"D:\43763\VR\summary\Logs\shots";
        const string ReportPath = @"D:\43763\VR\summary\Logs\shots\_round58_probe.txt";
        const float HardTimeout = 200f;

        static readonly List<string> Log = new List<string>();
        static readonly List<string> Fails = new List<string>();
        static float _t0, _phaseT;
        static bool _entered;
        static int _phase;
        static Transform _cam;
        static Camera _camera;
        static DrillScenario _scenario;
        static StageTwoFlow _stageTwo;
        static PaperRouteScenario _route;
        static PlayerVitals _vitals;
        static ExtinguisherCompliance _comp;
        static SmokeZone _zone;
        static int _elIndex = -1;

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

        static void Say(string s) { Debug.Log("[G58] " + s); Log.Add(s); }
        static void Fail(string s) { if (Fails.Contains(s)) return; Debug.LogError("[G58] × " + s); Log.Add("× " + s); Fails.Add(s); }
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
                    Next(1);
                    return;
                }

                case 1:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 1.0f) return;
                    _scenario = UnityEngine.Object.FindFirstObjectByType<DrillScenario>();
                    _stageTwo = UnityEngine.Object.FindFirstObjectByType<StageTwoFlow>();
                    _vitals = UnityEngine.Object.FindFirstObjectByType<PlayerVitals>();
                    _comp = UnityEngine.Object.FindFirstObjectByType<ExtinguisherCompliance>();
                    _route = UnityEngine.Object.FindFirstObjectByType<PaperRouteScenario>();

                    var start = UnityEngine.Object.FindFirstObjectByType<StartScreen>();
                    if (start != null) start.SetVisible(false);
                    var ob = UnityEngine.Object.FindFirstObjectByType<OnboardingScreen>();
                    if (ob != null && ob.IsOpen) ob.Close(false);

                    Check("生命值 / 적합성 HUD / 流程 / 路线导演 都在场景里",
                        _vitals != null && _comp != null && _stageTwo != null && _route != null && _scenario != null);

                    if (_scenario != null && _scenario.scenarios != null)
                        for (int i = 0; i < _scenario.scenarios.Length; i++)
                            if (_scenario.scenarios[i] != null && _scenario.scenarios[i].shortName.Contains("电气")) _elIndex = i;

                    // 选一个参与伤害判定的烟区（走廊那条）
                    var zones = SmokeZone.All;
                    for (int i = 0; i < zones.Count; i++)
                    {
                        var z = zones[i];
                        if (z == null || !z.countsForDamage) continue;
                        if (_zone == null || z.emitterCount > _zone.emitterCount) _zone = z;
                    }
                    Check("找到参与掉血判定的走廊烟区", _zone != null,
                        _zone == null ? "none" : _zone.name + " emitters=" + _zone.emitterCount);
                    if (_zone != null) { _zone.autoFollow = false; _zone.Begin(); }

                    Next(2);
                    return;
                }

                // ---------------- 站立在烟层里 ----------------
                case 2:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.4f) return;
                    Vector3 mid = Vector3.Lerp(_zone.start, _zone.end, 0.5f);
                    PlacePlayer(new Vector3(mid.x, 0f, mid.z), _zone.end);
                    if (_zone != null) _zone.Begin();
                    Say("瞬移到烟区中点 " + mid.ToString("F2") + "，相机 " + _cam.position.ToString("F2"));
                    Next(3);
                    return;
                }

                case 3:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 1.0f) return;
                    Check("站在烟区里被判定为「浸在烟层」",
                        _vitals.InSmoke && !_vitals.LowPosture,
                        "InSmoke=" + _vitals.InSmoke + " low=" + _vitals.LowPosture + " eye=" + _cam.position.y.ToString("0.00"));
                    Check("站立扣血间隔 10 s", Mathf.Abs(_vitals.SmokeIntervalNow - 10f) < 0.05f,
                        _vitals.SmokeIntervalNow.ToString("0.0"));
                    Check("HUD 状态行写明「烟层中 · 站立」", HudTexts("Canvas_PlayerVitals").Contains("烟层中"),
                        HudLine("Canvas_PlayerVitals"));
                    ShotHere("g58_smoke_standing.png", 55f);
                    Next(4);
                    return;
                }

                // ---------------- 蹲下 ----------------
                case 4:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.3f) return;
                    _stageTwo.SetDesktopCrouch(true);
                    Next(5);
                    return;
                }

                case 5:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.9f) return;
                    Check("蹲下后视线降到烟层底面以下",
                        _cam.position.y < 1.15f, "eye=" + _cam.position.y.ToString("0.00"));
                    Check("低姿被判为烟层下方的清洁空气层", _vitals.LowPosture && _vitals.InSmoke,
                        "low=" + _vitals.LowPosture + " InSmoke=" + _vitals.InSmoke);
                    Check("低姿扣血间隔放宽到 25 s", Mathf.Abs(_vitals.SmokeIntervalNow - 25f) < 0.05f,
                        _vitals.SmokeIntervalNow.ToString("0.0"));
                    Check("HUD 状态行写明「烟层下方 · 低姿」", HudTexts("Canvas_PlayerVitals").Contains("烟层下方"),
                        HudLine("Canvas_PlayerVitals"));
                    ShotHere("g58_smoke_crouched.png", 55f);
                    Next(6);
                    return;
                }

                case 6:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.3f) return;
                    _stageTwo.SetDesktopCrouch(false);
                    Next(7);
                    return;
                }

                case 7:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.8f) return;
                    Check("起身后恢复站立判定", !_vitals.LowPosture && _vitals.InSmoke,
                        "low=" + _vitals.LowPosture + " eye=" + _cam.position.y.ToString("0.00"));
                    Next(8);
                    return;
                }

                // ---------------- 적합성 HUD：近处 ----------------
                case 8:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.3f) return;
                    PlacePlayer(new Vector3(-4.85f, 0f, 2.20f), new Vector3(-4.90f, 1.05f, 3.42f));
                    Next(9);
                    return;
                }

                case 9:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.8f) return;
                    _comp.Recompute();
                    Check("瞬移后仍是玩家站立眼高（1.55–1.80 m）",
                        _cam.position.y > 1.55f && _cam.position.y < 1.80f,
                        "eye=" + _cam.position.y.ToString("0.00") + " euler=" + _cam.eulerAngles.ToString("0.0"));
                    Check("近处读数指向 01 号瓶（CO₂ 瓶）", _comp.Nearest != null && _comp.Nearest.name.Contains("01"),
                        _comp.Nearest != null ? _comp.Nearest.name : "null");
                    Check("近处读数在 1.0–2.5 m 之间",
                        _comp.NearestWalkDistance > 1.0f && _comp.NearestWalkDistance < 2.5f,
                        _comp.NearestWalkDistance.ToString("0.0") + " m");
                    Check("读数与相机到该瓶的几何距离一致",
                        _comp.Nearest != null
                        && Mathf.Abs(_comp.NearestWalkDistance - ExtinguisherCompliance.WalkDistance(
                            _cam.position, _comp.Nearest.transform.position, _comp.detourFactor)) < 0.05f,
                        "cam=" + _cam.position.ToString("F2"));
                    Check("近处状态为「基准以内」", _comp.WithinStandard);
                    Check("HUD 写明 NFTC 101 与 20 m 基准",
                        HudTexts("Canvas_ExtinguisherCompliance").Contains("NFTC 101")
                        && HudTexts("Canvas_ExtinguisherCompliance").Contains("20 m"),
                        HudLine("Canvas_ExtinguisherCompliance"));
                    ShotHere("g58_compliance_near.png", 55f);
                    Next(10);
                    return;
                }

                // ---------------- 적합성 HUD：出口通道 ----------------
                case 10:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.3f) return;
                    PlacePlayer(new Vector3(4.90f, 0f, 1.05f), new Vector3(8.60f, 1.30f, 1.05f));
                    Next(11);
                    return;
                }

                case 11:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.8f) return;
                    _comp.Recompute();
                    Check("出口通道处最近瓶为 03（茶水间东墙）", _comp.Nearest != null && _comp.Nearest.name.Contains("03"),
                        _comp.Nearest != null ? _comp.Nearest.name : "null");
                    Check("出口通道处步行距离约 6 m 且仍在基准内",
                        _comp.NearestWalkDistance > 5.0f && _comp.NearestWalkDistance < 8f && _comp.WithinStandard,
                        _comp.NearestWalkDistance.ToString("0.0") + " m");
                    ShotHere("g58_compliance_far.png", 55f);
                    Next(12);
                    return;
                }

                // ---------------- 真实情景：电气双路线起火 + 两块 HUD 同屏 ----------------
                case 12:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.3f) return;
                    if (_elIndex >= 0)
                    {
                        _scenario.ApplyScenario(_elIndex);
                        _route.ConfigureForTest(0, 0, true, false);
                    }
                    PlacePlayer(new Vector3(-3.20f, 0f, 1.60f), new Vector3(2.60f, 1.20f, 2.10f));
                    Next(13);
                    return;
                }

                case 13:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 1.2f) return;
                    Check("电气情景路线火已点燃", _route.RouteFireStarted && _route.BurningRouteIndex >= 0,
                        "route=" + _route.BurningRouteIndex);
                    Check("两块 HUD 同时可见（生命值 + 적합성）",
                        IsCanvasOn("Canvas_PlayerVitals") && IsCanvasOn("Canvas_ExtinguisherCompliance"));
                    Check("两块 HUD 垂直间距 ≥ 0.10 m（不重叠）",
                        CanvasGap() >= 0.10f, CanvasGap().ToString("0.00") + " m");
                    ShotHere("g58_electrical_hud.png", 55f);
                    Next(14);
                    return;
                }

                // ---------------- 教学面板：HUD 隐藏 / 恢复 ----------------
                case 14:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.3f) return;
                    _comp.SetHudVisible(false);
                    Check("隐藏接口生效", !IsCanvasOn("Canvas_ExtinguisherCompliance"));
                    _comp.SetHudVisible(true);
                    Check("恢复接口生效", IsCanvasOn("Canvas_ExtinguisherCompliance"));
                    Next(15);
                    return;
                }

                case 15:
                {
                    if (_zone != null) _zone.Stop();
                    Finish("DONE");
                    return;
                }
            }
        }

        // ---------------- 工具 ----------------

        static void PlacePlayer(Vector3 feet, Vector3 lookAt)
        {
            // 场景里有两套 XROrigin（操作演练用的 XR Origin (XR Rig) 和正式流程的 XR Origin (Drill)），
            // 不能按名字猜：以「哪套的 Camera 就是 Camera.main」为准，否则瞬移会落在另一套上，玩家原地不动。
            var rig = FindPlayerRig();
            if (rig == null) { Fail("找不到玩家 XR Origin"); return; }
            var t = rig.transform;
            // 强制落回地面：只改 XZ 时若目标点压在家具/柜子上，CharacterController 会把整个 rig 顶起来，
            // 相机世界高度会从 1.68 升到 2.6 以上，出图变成「趴在天花板往下看」，不是玩家视角。
            Vector3 dir = lookAt - new Vector3(feet.x, 1.68f, feet.z);
            if (dir.sqrMagnitude < 1e-6f) dir = t.forward;
            dir.Normalize();

            // 朝向走「rig 转 yaw、相机只加俯仰」，跟玩家真实操作同一套：直接写相机的世界旋转会因为
            // 相机带 XR 姿态驱动、父级 Camera Offset 又非等比，出图会带 5° 左右的横滚。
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

        static GameObject FindCanvas(string name)
        {
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name == name) return t.gameObject;
            return null;
        }

        static bool IsCanvasOn(string canvasName)
        {
            var go = FindCanvas(canvasName);
            return go != null && go.activeInHierarchy;
        }

        static string HudTexts(string canvasName)
        {
            var go = FindCanvas(canvasName);
            if (go == null) return "";
            var sb = new System.Text.StringBuilder();
            foreach (var t in go.GetComponentsInChildren<Text>(true)) sb.Append(t.text).Append(" | ");
            return sb.ToString();
        }

        static string HudLine(string canvasName)
        {
            var s = HudTexts(canvasName);
            return s.Length > 90 ? s.Substring(0, 90) + "…" : s;
        }

        /// <summary>两块 HUD 画布的世界高度差（米）。</summary>
        static float CanvasGap()
        {
            var a = FindCanvas("Canvas_PlayerVitals");
            var b = FindCanvas("Canvas_ExtinguisherCompliance");
            if (a == null || b == null) return 0f;
            return Mathf.Abs(a.transform.position.y - b.transform.position.y);
        }

        static void Finish(string tag)
        {
            try
            {
                File.WriteAllText(ReportPath,
                    string.Join("\n", Log.ToArray()) + "\n\nFAIL_COUNT=" + Fails.Count
                    + "\nPROBE_EXIT=" + (Fails.Count == 0 ? 0 : 1) + "\n");
            }
            catch (Exception e) { Debug.LogError("[G58] 报告写入失败：" + e.Message); }
            Debug.Log("[G58] " + tag + "，失败数=" + Fails.Count);
            EditorApplication.update -= Tick;
            EditorApplication.Exit(Fails.Count == 0 ? 0 : 1);
        }

        /// <summary>原地截图：不动相机，让跟随头部的 HUD 保持正确位置。</summary>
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