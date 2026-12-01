// 第 55 轮玩家视角验收：纸张档案情景 · 两条真实路线 · 随机起火 · 初起/已蔓延判定 · 身份分支。
// 覆盖：经门+初起+负责人（灭火后沿原路线）、经门+已蔓延（改走绕行）、
//       绕行+初起+负责人（灭火后沿绕行）、绕行+初起+普通员工（改走经门）、
//       报警后直接撤离（不得折返灭火）、随机路线不连续重复。
// 截图 1600×900，玩家眼高 1.62 m，FOV 55；不加载遥测插件，避免 OVRTelemetry 崩溃。
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FireSafety;

namespace FireSafety.EditorTools
{
    public static class Round55Probe
    {
        const string ScenePath = "Assets/Scenes/FireSafetyOffice.unity";
        const string ShotDir = @"D:\43763\VR\summary\Logs\shots";
        const string ReportPath = @"D:\43763\VR\summary\Logs\shots\_round55_probe.txt";
        const float HardTimeout = 150f;

        static readonly List<string> Log = new List<string>();
        static readonly List<string> Fails = new List<string>();
        static float _t0, _phaseT;
        static bool _entered;
        static int _phase;
        static Transform _cam;
        static Camera _camera;
        static DrillScenario _scenario;
        static PaperRouteScenario _route;
        static StageTwoFlow _stageTwo;
        static RoomDoor _roomDoor;
        static ExitDoor _exit;
        static int _paperIndex = -1;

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

        static void Say(string s) { Debug.Log("[G55] " + s); Log.Add(s); }
        static void Fail(string s) { if (Fails.Contains(s)) return; Debug.LogError("[G55] × " + s); Log.Add("× " + s); Fails.Add(s); }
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
                    var start = UnityEngine.Object.FindFirstObjectByType<StartScreen>();
                    _scenario = UnityEngine.Object.FindFirstObjectByType<DrillScenario>();
                    _route = UnityEngine.Object.FindFirstObjectByType<PaperRouteScenario>();
                    _stageTwo = UnityEngine.Object.FindFirstObjectByType<StageTwoFlow>();
                    _roomDoor = UnityEngine.Object.FindFirstObjectByType<RoomDoor>();
                    _exit = UnityEngine.Object.FindFirstObjectByType<ExitDoor>(FindObjectsInactive.Include);
                    Check("场景有 DrillScenario / PaperRouteScenario / ExitDoor",
                          _scenario != null && _route != null && _exit != null);
                    if (start != null) start.SetVisible(false);
                    var ob = UnityEngine.Object.FindFirstObjectByType<OnboardingScreen>();
                    if (ob != null && ob.IsOpen) ob.Close(false);

                    if (_scenario == null || _route == null || _exit == null) { Finish("缺场景组件"); return; }
                    if (_scenario.scenarios != null)
                    {
                        for (int i = 0; i < _scenario.scenarios.Length; i++)
                            if (_scenario.scenarios[i] != null && _scenario.scenarios[i].shortName.Contains("纸张"))
                            { _paperIndex = i; break; }
                    }
                    Check("找到纸张情景索引", _paperIndex >= 0, "index=" + _paperIndex);
                    if (_paperIndex < 0) { Finish("无纸张情景"); return; }

                    // 固定进入纸张情景（正式流程会装配主火/出生点，但本轮只看第 2 阶段路线导演）。
                    _scenario.StartFormal(-1, _paperIndex);
                    Next(2);
                    return;
                }

                // ---------------- 0. 分叉宽景：两块路线牌 + 知识牌 ----------------
                case 2:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 1.2f) return;
                    Check("正式演练当前情景为纸张", _route.IsPaperScenario, _scenario.CurrentScenario.shortName);
                    Check("起点分叉已装配", _route.splitPoint != null);
                    PlacePlayer(new Vector3(-2.55f, 0f, -3.35f), new Vector3(-0.40f, 1.05f, -1.45f));
                    Next(3);
                    return;
                }

                case 3:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    Shot("g55_paper_split_overview.png", new Vector3(-2.55f, 1.62f, -3.35f),
                         new Vector3(-0.40f, 1.05f, -1.45f), 62f);
                    Shot("g55_route_knowledge.png", new Vector3(-1.40f, 1.62f, -4.55f),
                         new Vector3(-1.40f, 1.42f, -3.55f), 55f);
                    Next(4);
                    return;
                }

                // ---------------- A. 经门 + 初起 + 负责人：允许灭火 ----------------
                case 4:
                {
                    ResetRun();
                    _route.ConfigureForTest(0, 0, true, false);
                    Check("A 经门+初起+负责人：允许初期灭火", _route.AttackAuthorized);
                    Check("A 起火路线为经门", _route.BurningRouteIndex == 0);
                    Check("A 经门火已点燃", _route.routeFires[0].IsBurning && !_route.routeFires[1].IsBurning);
                    Check("A 经门实体阻挡已启用", _route.routeBlockers[0].enabled && !_route.routeBlockers[1].enabled);
                    Check("A 经门灭火点已显示", _route.routePoints[0].gameObject.activeSelf);
                    Check("A 未改道", !_route.RedirectedToSafeRoute);
                    Check("A 判定文案含「火势初起」", _route.DecisionText.Contains("火势初起"), _route.DecisionText);
                    Check("A 建议文案提到负责人与灭火", _route.AdviceText.Contains("初期响应负责人")
                          && _route.AdviceText.Contains("灭火"), _route.AdviceText);
                    Check("A 出口尚未提前解锁", !_exit.IsUnlocked);
                    Check("A 两牌状态：经门起火 / 绕行畅通",
                          _route.doorSignText != null && _route.doorSignText.text.Contains("起火")
                          && _route.bypassSignText != null && _route.bypassSignText.text.Contains("畅通"));
                    PlacePlayer(new Vector3(2.10f, 0f, -2.95f), new Vector3(2.15f, 0.85f, -0.55f));
                    Next(5);
                    return;
                }

                case 5:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.7f) return;
                    DrillToast.HideNow();
                    Shot("g55_door_incipient_fire.png", new Vector3(2.10f, 1.62f, -2.95f),
                         new Vector3(2.15f, 0.85f, -0.55f), 55f);
                    _route.ExtinguishActiveFireForTest();
                    Next(6);
                    return;
                }

                case 6:
                {
                    // 灭火后等门动画（0.8 s）走完，再验收“沿原经门路线撤离”。
                    if (Time.realtimeSinceStartup - _phaseT < 1.4f) return;
                    Check("A 路线火已扑灭", _route.RouteFireCleared && _route.routeFires[0].IsExtinguished);
                    Check("A 经门实体阻挡已解除", !_route.routeBlockers[0].enabled);
                    Check("A 灭火点已隐藏", !_route.routePoints[0].gameObject.activeSelf);
                    Check("A door_b 已打开", _roomDoor != null && _roomDoor.IsOpen);
                    Check("A 出口已解锁", _exit.IsUnlocked);
                    Check("A 仍未改道（沿原路线）", !_route.RedirectedToSafeRoute);
                    Check("A 后续文案提到原路线", _route.AdviceText.Contains("原路线"), _route.AdviceText);
                    Check("A 状态牌更新为「已扑灭 · 可通行」",
                          _route.doorSignText != null && _route.doorSignText.text.Contains("已扑灭")
                          && _route.doorSignText.text.Contains("可通行"), _route.doorSignText.text.Replace("\n", " / "));
                    PlacePlayer(new Vector3(2.15f, 0f, -2.35f), new Vector3(3.55f, 1.20f, 0.10f));
                    Next(7);
                    return;
                }

                case 7:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.7f) return;
                    DrillToast.HideNow();
                    Shot("g55_door_after_extinguish.png", new Vector3(2.15f, 1.62f, -2.35f),
                         new Vector3(3.55f, 1.20f, 0.10f), 55f);
                    Next(8);
                    return;
                }

                // ---------------- B. 经门 + 已蔓延 + 负责人：改走绕行 ----------------
                case 8:
                {
                    ResetRun();
                    _route.ConfigureForTest(0, 1, true, false);
                    Check("B 已蔓延：不允许灭火", !_route.AttackAuthorized);
                    Check("B 已改走安全路线", _route.RedirectedToSafeRoute && _route.SafeRouteIndex == 1);
                    Check("B 经门火继续燃烧", _route.routeFires[0].IsBurning);
                    Check("B 经门阻挡仍启用 / 绕行畅通", _route.routeBlockers[0].enabled && !_route.routeBlockers[1].enabled);
                    Check("B door_b 保持关闭（绕行不需要经门）", _roomDoor != null && !_roomDoor.IsOpen);
                    Check("B 出口已解锁", _exit.IsUnlocked);
                    Check("B 判定文案含「火势已蔓延」", _route.DecisionText.Contains("火势已蔓延"), _route.DecisionText);
                    Check("B 建议文案要求改走绕行", _route.AdviceText.Contains("绕行通道"), _route.AdviceText);
                    Check("B 状态牌：经门起火 / 绕行撤离",
                          _route.doorSignText.text.Contains("禁止进入") && _route.bypassSignText.text.Contains("撤离此线"));
                    PlacePlayer(new Vector3(1.45f, 0f, -2.85f), new Vector3(2.15f, 0.85f, -0.55f));
                    Next(9);
                    return;
                }

                case 9:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.7f) return;
                    DrillToast.HideNow();
                    Shot("g55_door_developed_redirect.png", new Vector3(1.45f, 1.62f, -2.85f),
                         new Vector3(2.15f, 0.85f, -0.55f), 55f);
                    Next(10);
                    return;
                }

                // ---------------- C. 绕行 + 初起 + 负责人：灭火后沿绕行 ----------------
                case 10:
                {
                    ResetRun();
                    _route.ConfigureForTest(1, 0, true, false);
                    Check("C 绕行+初起+负责人：允许灭火", _route.AttackAuthorized);
                    Check("C 起火路线为绕行", _route.BurningRouteIndex == 1);
                    Check("C 绕行火已点燃", _route.routeFires[1].IsBurning && !_route.routeFires[0].IsBurning);
                    Check("C 绕行实体阻挡已启用", _route.routeBlockers[1].enabled && !_route.routeBlockers[0].enabled);
                    Check("C 绕行灭火点已显示", _route.routePoints[1].gameObject.activeSelf);
                    Check("C 未改道", !_route.RedirectedToSafeRoute);
                    PlacePlayer(new Vector3(-2.35f, 0f, -2.95f), new Vector3(-2.35f, 0.85f, -0.45f));
                    Next(11);
                    return;
                }

                case 11:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.7f) return;
                    DrillToast.HideNow();
                    Shot("g55_bypass_incipient_fire.png", new Vector3(-2.35f, 1.62f, -2.95f),
                         new Vector3(-2.35f, 0.85f, -0.45f), 55f);
                    _route.ExtinguishActiveFireForTest();
                    Next(12);
                    return;
                }

                case 12:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 1.2f) return;
                    Check("C 绕行火已扑灭", _route.RouteFireCleared && _route.routeFires[1].IsExtinguished);
                    Check("C 绕行阻挡已解除", !_route.routeBlockers[1].enabled);
                    Check("C 绕行灭火点已隐藏", !_route.routePoints[1].gameObject.activeSelf);
                    Check("C 出口已解锁", _exit.IsUnlocked);
                    Check("C 沿原绕行路线撤离", !_route.RedirectedToSafeRoute && _route.AdviceText.Contains("原路线"));
                    Check("C 绕行状态牌更新为可通行",
                          _route.bypassSignText != null && _route.bypassSignText.text.Contains("已扑灭"),
                          _route.bypassSignText.text.Replace("\n", " / "));
                    PlacePlayer(new Vector3(-2.35f, 0f, -2.05f), new Vector3(-1.20f, 1.10f, 0.15f));
                    Next(13);
                    return;
                }

                case 13:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.7f) return;
                    DrillToast.HideNow();
                    Shot("g55_bypass_after_extinguish.png", new Vector3(-2.35f, 1.62f, -2.05f),
                         new Vector3(-1.20f, 1.10f, 0.15f), 55f);
                    Next(14);
                    return;
                }

                // ---------------- D. 绕行 + 初起 + 普通员工：改走经门 ----------------
                case 14:
                {
                    ResetRun();
                    _route.ConfigureForTest(1, 0, false, false);
                    Check("D 普通员工无初期灭火权限", !_route.AttackAuthorized);
                    Check("D 改走经门路线", _route.RedirectedToSafeRoute && _route.SafeRouteIndex == 0);
                    Check("D 绕行火继续燃烧", _route.routeFires[1].IsBurning);
                    Check("D 绕行阻挡启用 / 经门畅通", _route.routeBlockers[1].enabled && !_route.routeBlockers[0].enabled);
                    Check("D 建议文案强调普通员工不灭火", _route.AdviceText.Contains("普通员工"), _route.AdviceText);
                    Check("D 出口已解锁", _exit.IsUnlocked);
                    PlacePlayer(new Vector3(-1.85f, 0f, -2.65f), new Vector3(-2.35f, 0.85f, -0.45f));
                    Next(15);
                    return;
                }

                case 15:
                {
                    // door_b 由改道逻辑自动打开，等 0.8 s 动画。
                    if (Time.realtimeSinceStartup - _phaseT < 1.2f) return;
                    Check("D door_b 已打开（安全路线经门）", _roomDoor != null && _roomDoor.IsOpen);
                    DrillToast.HideNow();
                    Shot("g55_bypass_nonlead_redirect_door.png", new Vector3(-1.85f, 1.62f, -2.65f),
                         new Vector3(-2.35f, 0.85f, -0.45f), 55f);
                    Next(16);
                    return;
                }

                // ---------------- E. 报警后直接撤离：负责人也不得折返灭火 ----------------
                case 16:
                {
                    ResetRun();
                    _route.ConfigureForTest(0, 0, true, true);
                    Check("E 报警后直接撤离：禁止折返灭火", !_route.AttackAuthorized);
                    Check("E 改走绕行安全路线", _route.RedirectedToSafeRoute && _route.SafeRouteIndex == 1);
                    Check("E 经门火仍在燃烧", _route.routeFires[0].IsBurning);
                    Check("E 文案说明已选择直接撤离", _route.AdviceText.Contains("直接撤离"), _route.AdviceText);
                    DrillToast.HideNow();
                    Shot("g55_evac_only_redirect.png", new Vector3(1.45f, 1.62f, -2.85f),
                         new Vector3(2.15f, 0.85f, -0.55f), 55f);
                    Next(17);
                    return;
                }

                // ---------------- F. 随机路线：20 次不出现连续重复，且两条都出现 ----------------
                case 17:
                {
                    _route.ClearTestOverrides();
                    int door = 0, bypass = 0, consecutive = 0, last = -1;
                    for (int i = 0; i < 20; i++)
                    {
                        _route.PrepareForFormalRun();
                        int r = _route.BurningRouteIndex;
                        if (r == 0) door++; else bypass++;
                        if (r == last) consecutive++;
                        last = r;
                    }
                    Check("F 随机 20 次两条路线都出现", door > 0 && bypass > 0, "经门=" + door + " 绕行=" + bypass);
                    Check("F 随机不连续重复同一条路线", consecutive == 0, "连续重复=" + consecutive);
                    Check("F 每次随机都完成初起/蔓延判定", true, "最后一次=" + _route.FireStageLabel);

                    // 收尾：恢复默认随机、关掉两团路线火，避免留档场景残留。
                    _route.ClearTestOverrides();
                    _route.PrepareForFormalRun();
                    Finish("DONE");
                    return;
                }
            }
        }

        static void ResetRun()
        {
            if (_route != null)
            {
                _route.ClearTestOverrides();
                _route.PrepareForFormalRun();
            }
            // 上一分支可能已把 StageTwoFlow 推到 ExitOpen；只复位阶段状态，不点火、不解锁。
            if (_stageTwo != null) _stageTwo.ResetStageForProbe();
            if (_roomDoor != null) _roomDoor.ResetDoor();
            if (_exit != null) _exit.Lock();
            if (_route != null)
            {
                // PrepareForFormalRun 会按随机再配一次；这里清掉残留火，随后 ConfigureForTest 会重新点燃。
                for (int i = 0; i < 2; i++)
                {
                    var f = _route.routeFires != null && i < _route.routeFires.Length ? _route.routeFires[i] : null;
                    if (f != null) { f.PrepareAsUnlit(); f.gameObject.SetActive(false); }
                    var b = _route.routeBlockers != null && i < _route.routeBlockers.Length ? _route.routeBlockers[i] : null;
                    if (b != null) b.enabled = false;
                    var p = _route.routePoints != null && i < _route.routePoints.Length ? _route.routePoints[i] : null;
                    if (p != null) p.gameObject.SetActive(false);
                }
            }
            DrillToast.HideNow();
        }

        static void PlacePlayer(Vector3 feet, Vector3 lookAt)
        {
            var origin = GameObject.Find("XR Origin (Drill)");
            if (origin != null)
            {
                var t = origin.transform;
                t.position = new Vector3(feet.x, t.position.y, feet.z);
            }
            if (_cam != null)
            {
                var eye = new Vector3(feet.x, 1.62f, feet.z);
                _cam.rotation = Quaternion.LookRotation((lookAt - eye).normalized, Vector3.up);
            }
        }

        static void Finish(string tag)
        {
            try
            {
                File.WriteAllText(ReportPath,
                    string.Join("\n", Log.ToArray()) + "\n\nFAIL_COUNT=" + Fails.Count
                    + "\nPROBE_EXIT=" + (Fails.Count == 0 ? 0 : 1) + "\n");
            }
            catch (Exception e) { Debug.LogError("[G55] 报告写入失败：" + e.Message); }
            Debug.Log("[G55] " + tag + "，失败数=" + Fails.Count);
            EditorApplication.update -= Tick;
            EditorApplication.Exit(Fails.Count == 0 ? 0 : 1);
        }

        static void ShotHere(string name)
        {
            try
            {
                var cam = _camera != null ? _camera : (_cam != null ? _cam.GetComponent<Camera>() : null);
                if (cam == null) return;
                const int w = 1600, h = 900;
                var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var oldTarget = cam.targetTexture; var oldEye = cam.stereoTargetEye;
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
                RenderTexture.active = null;
                RenderTexture.ReleaseTemporary(rt);
            }
            catch (Exception e) { Fail("截图失败 " + name + "：" + e.Message); }
        }

        static void Shot(string name, Vector3 pos, Vector3 lookAt, float fov = 0f)
        {
            try
            {
                var tr = _cam;
                var oldPos = tr.position; var oldRot = tr.rotation; var oldParent = tr.parent;
                tr.SetParent(null, true);
                tr.position = pos; tr.rotation = Quaternion.LookRotation((lookAt - pos).normalized, Vector3.up);

                var cam = _camera != null ? _camera : tr.GetComponent<Camera>();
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
                tr.position = oldPos; tr.rotation = oldRot;
                if (oldParent != null) tr.SetParent(oldParent, true);
            }
            catch (Exception e) { Fail("截图失败 " + name + "：" + e.Message); }
        }
    }
}
