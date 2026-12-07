// 第 57 轮玩家视角验收：电气 / 纸张 / 茶水间 · 每个情景两条真实路线 · 随机起火 · 初起/已蔓延 · 改道。
// 覆盖：
//   0 装配总览：三情景路线表、六条地面线、四块新路线牌、两块韩国口径知识牌
//   1 电气 · 路线 1 北廊 + 初起 + 负责人：允许灭火 → 灭火后沿原路线 → 出口解锁
//   2 电气 · 路线 1 北廊 + 已蔓延：改走路线 2 中庭绕行
//   3 电气 · 路线 2 中庭 + 初起 + 负责人：灭火后沿中庭继续
//   4 茶水间 · 路线 1 经门 + 初起 + 负责人：灭火后 door_b 打开、沿门撤离
//   5 茶水间 · 路线 2 西侧 + 初起 + 普通员工：改走经门、door_b 自动打开
//   6 纸张 · 路线 1 经门 + 已蔓延：回归测试，改走绕行
//   7 随机：每个情景 20 次，两条都出现且不连续重复
// 截图 1600×900，玩家眼高 1.62 m，FOV 55；批处理前已关闭 ISDKEngineTelemetry，避免 OVRTelemetry 崩溃。
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FireSafety;

namespace FireSafety.EditorTools
{
    public static class Round57Probe
    {
        const string ScenePath = "Assets/Scenes/FireSafetyOffice.unity";
        const string ShotDir = @"D:\43763\VR\summary\Logs\shots";
        const string ReportPath = @"D:\43763\VR\summary\Logs\shots\_round57_probe.txt";
        const float HardTimeout = 210f;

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
        static int _elIndex = -1, _paperIndex = -1, _panIndex = -1;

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

        static void Say(string s) { Debug.Log("[G57] " + s); Log.Add(s); }
        static void Fail(string s) { if (Fails.Contains(s)) return; Debug.LogError("[G57] × " + s); Log.Add("× " + s); Fails.Add(s); }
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
                    Check("场景有 DrillScenario / 路线导演 / StageTwoFlow / ExitDoor",
                          _scenario != null && _route != null && _stageTwo != null && _exit != null);
                    if (start != null) start.SetVisible(false);
                    var ob = UnityEngine.Object.FindFirstObjectByType<OnboardingScreen>();
                    if (ob != null && ob.IsOpen) ob.Close(false);
                    if (_scenario == null || _route == null || _stageTwo == null || _exit == null) { Finish("缺场景组件"); return; }

                    if (_scenario.scenarios != null)
                    {
                        for (int i = 0; i < _scenario.scenarios.Length; i++)
                        {
                            var s = _scenario.scenarios[i];
                            if (s == null) continue;
                            if (s.shortName.Contains("电气")) _elIndex = i;
                            else if (s.shortName.Contains("纸张")) _paperIndex = i;
                            else if (s.shortName.Contains("茶水间")) _panIndex = i;
                        }
                    }
                    Check("三情景索引齐全", _elIndex >= 0 && _paperIndex >= 0 && _panIndex >= 0,
                          "电气=" + _elIndex + " 纸张=" + _paperIndex + " 茶水间=" + _panIndex);

                    Check("路线表覆盖三个情景", _route.routeSets != null && _route.routeSets.Length == 3,
                          _route.routeSets == null ? "null" : "count=" + _route.routeSets.Length);
                    Check("六条新路线地面线已生成",
                          GameObject.Find("Route57Line_Electrical_A") != null
                          && GameObject.Find("Route57Line_Electrical_B") != null
                          && GameObject.Find("Route57Line_Pantry_A") != null
                          && GameObject.Find("Route57Line_Pantry_B") != null
                          && GameObject.Find("PaperRouteLine_Door") != null
                          && GameObject.Find("PaperRouteLine_Bypass") != null);
                    Check("四块新路线牌 + 两块韩国口径知识牌已立起",
                          GameObject.Find("Route57Sign_Electrical_A") != null
                          && GameObject.Find("Route57Sign_Electrical_B") != null
                          && GameObject.Find("Route57Sign_Pantry_A") != null
                          && GameObject.Find("Route57Sign_Pantry_B") != null
                          && GameObject.Find("Route57Plaque_Electrical") != null
                          && GameObject.Find("Route57Plaque_Pantry") != null);

                    _scenario.StartFormal(-1, _elIndex);
                    Next(2);
                    return;
                }

                // ---------------- 电气：分叉 / 两块路线牌 / 知识牌 ----------------
                case 2:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 1.2f) return;
                    Check("电气情景已进入正式演练", _scenario.CurrentScenario != null
                          && _scenario.CurrentScenario.shortName.Contains("电气"));
                    Check("电气情景解析到自己的路线表",
                          _route.IsRouteScenario && _route.CurrentScenarioName.Contains("电气"));
                    var set = _route.FindSet();
                    Check("电气路线表两条路线为「北廊直行 / 中庭绕行」",
                          set != null && set.labelA.Contains("北廊直行") && set.labelB.Contains("中庭绕行"));

                    PlacePlayer(new Vector3(-3.25f, 0f, 1.45f), new Vector3(2.20f, 1.15f, 2.05f));
                    Next(3);
                    return;
                }

                case 3:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.7f) return;
                    DrillToast.HideNow();
                    Shot("g57_electrical_split_overview.png", new Vector3(-3.25f, 1.62f, 1.45f),
                         new Vector3(2.20f, 1.15f, 2.05f), 62f);
                    Shot("g57_electrical_plaque.png", new Vector3(-2.10f, 1.62f, 1.15f),
                         new Vector3(-3.30f, 1.46f, 1.15f), 55f);
                    Next(4);
                    return;
                }

                // ---------------- 电气 A：北廊 + 初起 + 负责人 ----------------
                case 4:
                {
                    ResetRun();
                    _route.ConfigureForTest(0, 0, true, false);
                    var set = _route.FindSet();
                    Check("电气A 允许初期灭火", _route.AttackAuthorized);
                    Check("电气A 起火路线为北廊（0）", _route.BurningRouteIndex == 0);
                    Check("电气A 只有北廊火被点燃", set.fires[0].IsBurning && !set.fires[1].IsBurning);
                    Check("电气A 北廊阻挡启用、中庭阻挡关闭", set.blockers[0].enabled && !set.blockers[1].enabled);
                    Check("电气A 灭火点位显示在火源西侧 1.8 m",
                          set.points[0].gameObject.activeSelf
                          && Mathf.Abs(set.points[0].transform.position.x - (-0.20f)) < 0.05f);
                    Check("电气A 灭火器为 CO₂ 瓶且已就位",
                          set.extinguisher != null && set.extinguisher.name == "Extinguisher01"
                          && set.extinguisher.kind == ExtinguisherKind.CO2);
                    Check("电气A 判定文案为火势初起", _route.DecisionText.Contains("火势初起"), _route.DecisionText);
                    Check("电气A 建议文案提到 22 型 CO₂/灭火器与北廊",
                          _route.AdviceText.Contains("北廊") && _route.AdviceText.Contains("灭火"), _route.AdviceText);
                    Check("电气A 出口未提前解锁", !_exit.IsUnlocked);
                    PlacePlayer(new Vector3(-0.95f, 0f, 2.30f), new Vector3(1.60f, 0.70f, 2.30f));
                    Next(5);
                    return;
                }

                case 5:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.8f) return;
                    DrillToast.HideNow();
                    Shot("g57_electrical_northfire.png", new Vector3(-0.95f, 1.62f, 2.30f),
                         new Vector3(1.60f, 0.70f, 2.30f), 55f);
                    _route.ExtinguishActiveFireForTest();
                    Next(6);
                    return;
                }

                case 6:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 1.4f) return;
                    var set = _route.FindSet();
                    Check("电气A 路线火已扑灭", _route.RouteFireCleared && set.fires[0].IsExtinguished);
                    Check("电气A 阻挡解除、灭火点隐藏", !set.blockers[0].enabled && !set.points[0].gameObject.activeSelf);
                    Check("电气A 出口已解锁", _exit.IsUnlocked);
                    Check("电气A 沿原路线撤离（文案含「原路线」）", _route.AdviceText.Contains("原路线"), _route.AdviceText);
                    Check("电气A 状态牌更新为「已扑灭 · 可通行」",
                          set.signA != null && set.signA.text.Contains("已扑灭") && set.signA.text.Contains("可通行"),
                          set.signA != null ? set.signA.text.Replace("\n", " / ") : "null");
                    PlacePlayer(new Vector3(-0.60f, 0f, 2.05f), new Vector3(3.10f, 1.10f, 1.60f));
                    Next(7);
                    return;
                }

                case 7:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.7f) return;
                    DrillToast.HideNow();
                    Shot("g57_electrical_after_extinguish.png", new Vector3(-0.60f, 1.62f, 2.05f),
                         new Vector3(3.10f, 1.10f, 1.60f), 55f);
                    Next(8);
                    return;
                }

                // ---------------- 电气 B：北廊 + 已蔓延 → 改走中庭 ----------------
                case 8:
                {
                    ResetRun();
                    _route.ConfigureForTest(0, 1, true, false);
                    var set = _route.FindSet();
                    Check("电气B 已蔓延：禁止灭火", !_route.AttackAuthorized);
                    Check("电气B 改走中庭绕行（安全路线=1）", _route.RedirectedToSafeRoute && _route.SafeRouteIndex == 1);
                    Check("电气B 北廊火继续燃烧", set.fires[0].IsBurning);
                    Check("电气B 文案要求改走中庭", _route.AdviceText.Contains("中庭绕行"), _route.AdviceText);
                    Check("电气B 两块状态牌：北廊禁止进入 / 中庭撤离此线",
                          set.signA.text.Contains("禁止进入") && set.signB.text.Contains("撤离此线"));
                    Check("电气B 出口已解锁", _exit.IsUnlocked);
                    PlacePlayer(new Vector3(-0.60f, 0f, 1.15f), new Vector3(2.20f, 0.95f, 1.15f));
                    Next(9);
                    return;
                }

                case 9:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.8f) return;
                    DrillToast.HideNow();
                    Shot("g57_electrical_developed_redirect.png", new Vector3(-0.60f, 1.62f, 1.15f),
                         new Vector3(2.20f, 0.95f, 1.15f), 55f);
                    Next(10);
                    return;
                }

                // ---------------- 电气 C：中庭 + 初起 + 负责人 → 灭火后沿中庭 ----------------
                case 10:
                {
                    ResetRun();
                    _route.ConfigureForTest(1, 0, true, false);
                    var set = _route.FindSet();
                    Check("电气C 中庭起火 + 负责人：允许灭火", _route.AttackAuthorized && _route.BurningRouteIndex == 1);
                    Check("电气C 中庭火点燃、北廊未点燃", set.fires[1].IsBurning && !set.fires[0].IsBurning);
                    Check("电气C 中庭阻挡启用、北廊关闭", set.blockers[1].enabled && !set.blockers[0].enabled);
                    _route.ExtinguishActiveFireForTest();
                    Next(11);
                    return;
                }

                case 11:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 1.3f) return;
                    var set = _route.FindSet();
                    Check("电气C 中庭火已灭、阻挡解除", set.fires[1].IsExtinguished && !set.blockers[1].enabled);
                    Check("电气C 沿原中庭路线撤离", !_route.RedirectedToSafeRoute && _route.AdviceText.Contains("原路线"));
                    Check("电气C 出口已解锁", _exit.IsUnlocked);
                    Next(12);
                    return;
                }

                // ---------------- 茶水间：进入情景 ----------------
                case 12:
                {
                    // 正式演练一旦开始，StartFormal 会直接提示「已在进行中」并返回，探针就切不到茶水间。
                    // 这里改用 ApplyScenario 直接换情景（等价玩家回开始界面另开一场），并把阶段与路线状态复位。
                    _scenario.ApplyScenario(_panIndex);
                    var panScenario = _scenario.CurrentScenario;
                    if (panScenario != null && panScenario.extinguishPoint != null)
                        panScenario.extinguishPoint.gameObject.SetActive(false);
                    if (_stageTwo != null) _stageTwo.ResetStageForProbe();
                    if (_route != null) _route.PrepareForFormalRun();
                    Next(13);
                    return;
                }

                case 13:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 1.2f) return;
                    Check("茶水间情景已进入正式演练", _scenario.CurrentScenario != null
                          && _scenario.CurrentScenario.shortName.Contains("茶水间"));
                    var set = _route.FindSet();
                    Check("茶水间解析到自己的路线表（经门 / 西侧绕行）",
                          set != null && set.labelA.Contains("经门直达") && set.labelB.Contains("西侧绕行"));
                    PlacePlayer(new Vector3(4.35f, 0f, -1.30f), new Vector3(-0.60f, 1.15f, -1.55f));
                    Next(14);
                    return;
                }

                case 14:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.7f) return;
                    DrillToast.HideNow();
                    Shot("g57_pantry_split_overview.png", new Vector3(4.35f, 1.62f, -1.30f),
                         new Vector3(-0.60f, 1.15f, -1.55f), 62f);
                    Shot("g57_pantry_plaque.png", new Vector3(4.35f, 1.62f, -1.15f),
                         new Vector3(3.95f, 1.40f, -2.45f), 55f);
                    Next(15);
                    return;
                }

                // ---------------- 茶水间 A：经门 + 初起 + 负责人 ----------------
                case 15:
                {
                    ResetRun();
                    _route.ConfigureForTest(0, 0, true, false);
                    var set = _route.FindSet();
                    Check("茶水间A 允许初期灭火", _route.AttackAuthorized && _route.BurningRouteIndex == 0);
                    Check("茶水间A 门洞火点燃、西侧火未点燃", set.fires[0].IsBurning && !set.fires[1].IsBurning);
                    Check("茶水间A 门洞阻挡启用", set.blockers[0].enabled && !set.blockers[1].enabled);
                    Check("茶水间A 灭火器为水基/湿化学瓶",
                          set.extinguisher != null && set.extinguisher.name == "Extinguisher03"
                          && set.extinguisher.kind == ExtinguisherKind.WetChemical);
                    PlacePlayer(new Vector3(2.20f, 0f, -1.85f), new Vector3(2.20f, 0.70f, -0.45f));
                    Next(16);
                    return;
                }

                case 16:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.8f) return;
                    DrillToast.HideNow();
                    Shot("g57_pantry_doorfire.png", new Vector3(2.20f, 1.62f, -1.85f),
                         new Vector3(2.20f, 0.70f, -0.45f), 55f);
                    _route.ExtinguishActiveFireForTest();
                    Next(17);
                    return;
                }

                case 17:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 1.4f) return;
                    var set = _route.FindSet();
                    Check("茶水间A 火已灭、阻挡解除", _route.RouteFireCleared && set.fires[0].IsExtinguished && !set.blockers[0].enabled);
                    Check("茶水间A door_b 已打开（沿经门路线撤离）", _roomDoor != null && _roomDoor.IsOpen);
                    Check("茶水间A 出口已解锁", _exit.IsUnlocked);
                    PlacePlayer(new Vector3(2.20f, 0f, -1.30f), new Vector3(2.80f, 1.30f, 1.10f));
                    Next(18);
                    return;
                }

                case 18:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.7f) return;
                    DrillToast.HideNow();
                    Shot("g57_pantry_after_extinguish.png", new Vector3(2.20f, 1.62f, -1.30f),
                         new Vector3(2.80f, 1.30f, 1.10f), 55f);
                    Next(19);
                    return;
                }

                // ---------------- 茶水间 B：西侧 + 初起 + 普通员工 → 改走经门 ----------------
                case 19:
                {
                    ResetRun();
                    _route.ConfigureForTest(1, 0, false, false);
                    var set = _route.FindSet();
                    Check("茶水间B 普通员工无灭火权限", !_route.AttackAuthorized);
                    Check("茶水间B 改走经门路线（安全路线=0）", _route.RedirectedToSafeRoute && _route.SafeRouteIndex == 0);
                    Check("茶水间B 西侧火继续燃烧", set.fires[1].IsBurning);
                    Check("茶水间B 文案强调普通员工不灭火", _route.AdviceText.Contains("普通员工"), _route.AdviceText);
                    PlacePlayer(new Vector3(-1.55f, 0f, -1.70f), new Vector3(-2.40f, 0.80f, 0.30f));
                    Next(20);
                    return;
                }

                case 20:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 1.3f) return;
                    Check("茶水间B door_b 已打开（改走经门）", _roomDoor != null && _roomDoor.IsOpen);
                    DrillToast.HideNow();
                    Shot("g57_pantry_westfire_redirect.png", new Vector3(-1.55f, 1.62f, -1.70f),
                         new Vector3(-2.40f, 0.80f, 0.30f), 55f);
                    Next(21);
                    return;
                }

                // ---------------- 纸张回归：经门 + 已蔓延 → 绕行 ----------------
                case 21:
                {
                    _scenario.ApplyScenario(_paperIndex);
                    var paperScenario = _scenario.CurrentScenario;
                    if (paperScenario != null && paperScenario.extinguishPoint != null)
                        paperScenario.extinguishPoint.gameObject.SetActive(false);
                    if (_stageTwo != null) _stageTwo.ResetStageForProbe();
                    if (_route != null) _route.PrepareForFormalRun();
                    Next(22);
                    return;
                }

                case 22:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 1.2f) return;
                    ResetRun();
                    _route.ConfigureForTest(0, 1, true, false);
                    Check("纸张回归：已蔓延改走绕行", _route.RedirectedToSafeRoute && _route.SafeRouteIndex == 1
                          && _route.CurrentScenarioName.Contains("纸张"));
                    Check("纸张回归：文案仍指向「绕行通道」", _route.AdviceText.Contains("绕行通道"), _route.AdviceText);
                    Next(23);
                    return;
                }

                case 23:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.8f) return;
                    Check("纸张回归：状态牌仍是纸箱火口径",
                          _route.FindSet().signA != null && _route.FindSet().signA.text.Contains("禁止进入"));
                    Next(24);
                    return;
                }

                // ---------------- 真实流程入口：报警后 / 一阶段结束都进双路线判定 ----------------
                case 24:
                {
                    _scenario.ApplyScenario(_elIndex);
                    _route.PrepareForFormalRun();
                    if (_stageTwo != null) _stageTwo.Begin();
                    Next(25);
                    return;
                }

                case 25:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 1.0f) return;
                    Check("真实流程：电气一阶段结束后进入双路线判定",
                        _route.CurrentScenarioName.Contains("电气") && _route.RouteFireStarted
                        && _route.BurningRouteIndex >= 0,
                        _route.CurrentScenarioName + "/route=" + _route.BurningRouteIndex);
                    Check("真实流程：电气两块路线牌已亮起",
                        _route.FindSet().signA.gameObject.activeSelf && _route.FindSet().signB.gameObject.activeSelf);

                    _route.PrepareForFormalRun();
                    _scenario.ApplyScenario(_panIndex);
                    _route.PrepareForFormalRun();
                    if (_stageTwo != null) _stageTwo.Begin();
                    Next(26);
                    return;
                }

                case 26:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 1.0f) return;
                    Check("真实流程：茶水间一阶段结束后进入双路线判定",
                        _route.CurrentScenarioName.Contains("茶水间") && _route.RouteFireStarted
                        && _route.BurningRouteIndex >= 0,
                        _route.CurrentScenarioName + "/route=" + _route.BurningRouteIndex);
                    Next(27);
                    return;
                }

                // ---------------- 随机：三情景各 20 次 ----------------
                case 27:
                {
                    _route.ClearTestOverrides();
                    int[] idx = { _elIndex, _paperIndex, _panIndex };
                    string[] names = { "电气", "纸张", "茶水间" };
                    for (int s = 0; s < idx.Length; s++)
                    {
                        _scenario.ApplyScenario(idx[s]);
                        int a = 0, b = 0, consecutive = 0, last = -1;
                        for (int i = 0; i < 20; i++)
                        {
                            _route.PrepareForFormalRun();
                            int r = _route.BurningRouteIndex;
                            if (r == 0) a++; else b++;
                            if (r == last) consecutive++;
                            last = r;
                        }
                        Check(names[s] + " 随机 20 次两条路线都出现", a > 0 && b > 0, "路线1=" + a + " 路线2=" + b);
                        Check(names[s] + " 随机不连续重复同一条路线", consecutive == 0, "连续重复=" + consecutive);
                    }
                    Next(28);
                    return;
                }

                case 28:
                {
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
            if (_stageTwo != null) _stageTwo.ResetStageForProbe();
            if (_roomDoor != null) _roomDoor.ResetDoor();
            if (_exit != null) _exit.Lock();
            if (_route != null)
            {
                var set = _route.FindSet();
                if (set != null)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        var f = set.fires[i];
                        if (f != null) { f.PrepareAsUnlit(); f.gameObject.SetActive(false); }
                        if (set.blockers[i] != null) set.blockers[i].enabled = false;
                        if (set.points[i] != null) set.points[i].gameObject.SetActive(false);
                    }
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
            catch (Exception e) { Debug.LogError("[G57] 报告写入失败：" + e.Message); }
            Debug.Log("[G57] " + tag + "，失败数=" + Fails.Count);
            EditorApplication.update -= Tick;
            EditorApplication.Exit(Fails.Count == 0 ? 0 : 1);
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