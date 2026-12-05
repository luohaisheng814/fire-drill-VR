// 第 56 轮玩家视角验收：请求支援呼叫牌 · 分级危险反馈 · 操作步骤指引 · 出口→集合点→报告。
// 对应教授第 1/2/4/5 部分：请求帮助（原稿未实现）、危险反馈要按等级可见、操作顺序指引、
// 出口不再是终点（终点＝到达集合点并报告）。
// 截图 1600×900，玩家眼高 1.62 m，FOV 55；不加载遥测插件，避免 OVRTelemetry 崩溃。
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FireSafety;

namespace FireSafety.EditorTools
{
    public static class Round56Probe
    {
        const string ScenePath = "Assets/Scenes/FireSafetyOffice.unity";
        const string ShotDir = @"D:\43763\VR\summary\Logs\shots";
        const string ReportPath = @"D:\43763\VR\summary\Logs\shots\_round56_probe.txt";
        const float HardTimeout = 120f;

        static readonly List<string> Log = new List<string>();
        static readonly List<string> Fails = new List<string>();
        static float _t0, _phaseT;
        static bool _entered;
        static int _phase;
        static Transform _cam;
        static Camera _camera;
        static DrillScenario _scenario;
        static DrillFlowDirector _flow;
        static StageTwoFlow _stageTwo;
        static ExitDoor _exit;
        static GuidanceArrows _arrows;
        static EndingScreen _ending;
        static DrillEndPanel _endPanel;
        static DangerFeedback _danger;
        static HelpRequestPoint _help;
        static Extinguisher _ext;
        static ExtinguisherCoach _coach;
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

        static void Say(string s) { Debug.Log("[G56] " + s); Log.Add(s); }
        static void Fail(string s) { if (Fails.Contains(s)) return; Debug.LogError("[G56] × " + s); Log.Add("× " + s); Fails.Add(s); }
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

                // ---------------- 0. 进入纸张情景并抓齐组件 ----------------
                case 1:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 1.0f) return;
                    var start = UnityEngine.Object.FindFirstObjectByType<StartScreen>();
                    _scenario = UnityEngine.Object.FindFirstObjectByType<DrillScenario>();
                    _flow = UnityEngine.Object.FindFirstObjectByType<DrillFlowDirector>();
                    _stageTwo = UnityEngine.Object.FindFirstObjectByType<StageTwoFlow>();
                    _exit = UnityEngine.Object.FindFirstObjectByType<ExitDoor>(FindObjectsInactive.Include);
                    _arrows = UnityEngine.Object.FindFirstObjectByType<GuidanceArrows>(FindObjectsInactive.Include);
                    _ending = UnityEngine.Object.FindFirstObjectByType<EndingScreen>(FindObjectsInactive.Include);
                    _endPanel = UnityEngine.Object.FindFirstObjectByType<DrillEndPanel>(FindObjectsInactive.Include);
                    _danger = UnityEngine.Object.FindFirstObjectByType<DangerFeedback>(FindObjectsInactive.Include);
                    _help = UnityEngine.Object.FindFirstObjectByType<HelpRequestPoint>(FindObjectsInactive.Include);
                    if (start != null) start.SetVisible(false);
                    var ob = UnityEngine.Object.FindFirstObjectByType<OnboardingScreen>();
                    if (ob != null && ob.IsOpen) ob.Close(false);

                    // 桌面坐着玩的默认相机在身体后方约 2.25 m（座位视角）。玩家视角验收要按「站着看」，
                    // 这里把 Camera Offset 归零到眼睛高度：相机正落在身体正上方 1.62 m，距离判定才有意义。
                    var offset = GameObject.Find("Camera Offset");
                    if (offset != null)
                    {
                        offset.transform.localPosition = new Vector3(0f, 1.62f, 0f);
                        offset.transform.localRotation = Quaternion.identity;
                        Say("已把 Camera Offset 归零到眼高 1.62 m（站立玩家视角）");
                    }
                    DrillToast.HideNow();

                    Check("场景组件齐全（流程/二阶段/出口/箭头/结束页/结束面板/危险反馈/呼叫牌）",
                        _scenario != null && _flow != null && _stageTwo != null && _exit != null
                        && _arrows != null && _ending != null && _endPanel != null
                        && _danger != null && _help != null);
                    if (_scenario == null || _flow == null || _help == null) { Finish("缺场景组件"); return; }

                    if (_scenario.scenarios != null)
                        for (int i = 0; i < _scenario.scenarios.Length; i++)
                            if (_scenario.scenarios[i] != null && _scenario.scenarios[i].shortName.Contains("纸张"))
                            { _paperIndex = i; break; }
                    Check("找到纸张情景索引", _paperIndex >= 0, "index=" + _paperIndex);
                    if (_paperIndex < 0) { Finish("无纸张情景"); return; }
                    _scenario.StartFormal(-1, _paperIndex);
                    _flow.AssignRoleForRun();
                    Next(2);
                    return;
                }

                // ---------------- A. 请求支援呼叫牌：玩家视角注视 0.9 s 触发 ----------------
                case 2:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 1.2f) return;
                    PlacePlayer(new Vector3(-3.10f, 0f, -3.30f), new Vector3(-3.10f, 1.62f, -2.30f));
                    Next(3);
                    return;
                }

                case 3:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.7f) return;
                    DrillToast.HideNow();
                    Say("诊断：相机=" + _cam.position.ToString("F2") + " 相机名=" + _cam.name + " 父链=" + Hierarchy(_cam)
                        + " 牌位=" + (_help.plate != null ? _help.plate.position.ToString("F2") : "null")
                        + " 牌对象=" + _help.transform.position.ToString("F2")
                        + " 判定距离=" + _help.PlayerDistance.ToString("F2"));
                    Check("A 呼叫牌在玩家 1.8 m 内", _help.PlayerDistance <= 1.8f, _help.PlayerDistance.ToString("F2") + " m");
                    Check("A 注视前未触发", !_help.Triggered);
                    Shot("g56_help_sign_idle.png", new Vector3(-3.10f, 1.62f, -3.30f),
                         new Vector3(-3.10f, 1.62f, -2.30f), 55f);
                    Next(4);
                    return;
                }

                case 4:
                {
                    // 真实注视：靠 Update 的 dwell 计时，不用脚本直呼
                    if (!_help.Triggered)
                    {
                        if (Time.realtimeSinceStartup - _phaseT > 2.5f)
                        { Fail("A 注视 2.5 s 仍未触发请求支援"); Next(6); }
                        return;
                    }
                    Check("A 注视 0.9 s 后自动触发请求支援", _help.Triggered);
                    Check("A 流程记下已请求支援", _flow.HelpRequested);
                    Check("A 请求记录含支援说明", !string.IsNullOrEmpty(_help.LastRequest) && _help.LastRequest.Contains("支援"),
                          _help.LastRequest);
                    Check("A 行为日志已写入支援请求", _flow.BehaviorLog.Exists(x => x.Contains("支援")));
                    Next(5);
                    return;
                }

                case 5:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.5f) return;
                    Shot("g56_help_sign_pressed.png", new Vector3(-3.10f, 1.62f, -3.30f),
                         new Vector3(-3.10f, 1.62f, -2.30f), 55f);
                    Next(6);
                    return;
                }

                // ---------------- B. 分级危险反馈：注意 / 危险 / 危急 三级都要看得见 ----------------
                case 6:
                {
                    PlacePlayer(new Vector3(0.60f, 0f, -3.60f), new Vector3(2.20f, 1.10f, -0.55f));
                    Next(7);
                    return;
                }

                case 7:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.9f) return;
                    DrillToast.HideNow();
                    // 关掉逐帧评估，让三级画面各自稳定一帧；EvaluateSignals 与 Evaluate 同一条判定链
                    _danger.enabled = false;

                    var t1 = _danger.EvaluateSignals(true, false, 6f, 20, 20);        // 烟气中
                    Check("B 烟气中 → 注意级", t1 == DangerFeedback.Tier.Caution, t1.ToString());
                    Check("B 注意级有可见横幅", !string.IsNullOrEmpty(_danger.CurrentMessage), _danger.CurrentMessage);
                    Next(8);
                    return;
                }

                case 8:
                {
                    Shot("g56_danger_caution.png", new Vector3(0.60f, 1.62f, -3.60f),
                         new Vector3(2.20f, 1.10f, -0.55f), 55f);
                    var t2 = _danger.EvaluateSignals(false, true, 1.2f, 20, 20);      // 贴近火源
                    Check("B 贴近火源 → 危险级", t2 == DangerFeedback.Tier.Warning, t2.ToString());
                    Next(9);
                    return;
                }

                case 9:
                {
                    Shot("g56_danger_warning.png", new Vector3(0.60f, 1.62f, -3.60f),
                         new Vector3(2.20f, 1.10f, -0.55f), 55f);
                    var t3 = _danger.EvaluateSignals(false, false, 8f, 5, 20);        // 生命值 25%
                    Check("B 生命值 25% → 危急级", t3 == DangerFeedback.Tier.Critical, t3.ToString());
                    Next(10);
                    return;
                }

                case 10:
                {
                    Shot("g56_danger_critical.png", new Vector3(0.60f, 1.62f, -3.60f),
                         new Vector3(2.20f, 1.10f, -0.55f), 55f);
                    // 恢复逐帧评估：真实路径读 PlayerVitals
                    var vitals = PlayerVitals.Instance;
                    Check("B 场景存在 PlayerVitals 供逐帧评估", vitals != null && _danger.vitals == vitals);
                    if (vitals != null)
                    {
                        int oldHp = vitals.currentHp;
                        vitals.currentHp = 11;
                        _danger.enabled = true;
                        _danger.Evaluate(0.016f);
                        Check("B 逐帧评估读到生命值 55% → 危险级",
                            _danger.CurrentTier == DangerFeedback.Tier.Warning, _danger.CurrentTier.ToString());
                        vitals.currentHp = oldHp;
                        _danger.Evaluate(0.016f);
                        Check("B 生命值恢复后不再按血量判危险（≤注意级）",
                            _danger.CurrentTier != DangerFeedback.Tier.Warning
                            && _danger.CurrentTier != DangerFeedback.Tier.Critical,
                            _danger.CurrentTier + "（站位仍在烟区，Caution 属正常）");
                    }
                    Next(11);
                    return;
                }

                // ---------------- C. 操作步骤指引：拿起 → 拔销 → 对准 → 压把 ----------------
                case 11:
                {
                    // 用纸张情景自己的灭火器（Extinguisher04，第 55 轮起在路线架上），不要按坐标猜，
                    // 否则可能抓到贴在墙外、地面之外的那台（玩家视角实测会掉出世界）。
                    _ext = _scenario.CurrentScenario.extinguisher;
                    Check("C 纸张情景的灭火器可用", _ext != null && _ext.grab != null,
                          _ext != null ? _ext.name : "null");
                    if (_ext == null) { Next(17); return; }

                    _coach = _ext.GetComponent<ExtinguisherCoach>();
                    Check("C 灭火器挂了操作指引组件", _coach != null);

                    // 站在已确认有地面的安全点（纸张区分叉旁），只把镜头对向灭火器；
                    // 不要贴着墙/家具落位，避免 CharacterController 卡进墙体后坠落（玩家视角实测的坑）。
                    PlacePlayer(new Vector3(-3.10f, 0f, -3.30f), _ext.transform.position + Vector3.up * 0.3f);
                    Next(12);
                    return;
                }

                case 12:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    Say("诊断C：相机=" + _cam.position.ToString("F2")
                        + " 原点=" + (GameObject.Find("XR Origin (Drill)") != null ? GameObject.Find("XR Origin (Drill)").transform.position.ToString("F2") : "null"));
                    DrillToast.HideNow();
                    Shot("g56_extinguisher_before_grab.png",
                         new Vector3(-3.10f, 1.62f, -3.30f),
                         _ext.transform.position + Vector3.up * 0.3f, 55f);
                    _ext.grab.GrabExternal(_cam, HandSide.Right);
                    Next(13);
                    return;
                }

                case 13:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 1.0f) return;
                    Check("C 已握住灭火器", _ext.grab.IsHeld);
                    Check("C 未拔销时步骤停在 2/4", _coach.CurrentStep == 2, "step=" + _coach.CurrentStep);
                    Check("C 指引写清「现在做什么」", _coach.StepGuidance.Contains("步骤 2/4")
                          && _coach.StepGuidance.Contains("现在"), _coach.StepGuidance);
                    Next(14);
                    return;
                }

                case 14:
                {
                    _ext.PullPin();
                    Next(15);
                    return;
                }

                case 15:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.9f) return;
                    Check("C 拔销后步骤推进到 3/4", _coach != null && _coach.CurrentStep == 3, "step=" + (_coach != null ? _coach.CurrentStep : -1));
                    Check("C 指引提示对准火焰根部", _coach != null && _coach.StepGuidance.Contains("对准"), _coach != null ? _coach.StepGuidance : "");
                    if (_coach != null)
                        DrillToast.ShowRaw("操作指引（玩家视角）：\n" + _coach.StepGuidance, 6f);
                    Next(16);
                    return;
                }

                case 16:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.4f) return;
                    Shot("g56_step_guidance.png",
                         new Vector3(-3.10f, 1.62f, -3.30f),
                         new Vector3(-3.10f, 1.18f, -1.20f), 55f);
                    _ext.grab.ForceRelease();
                    Next(17);
                    return;
                }

                // ---------------- D. 穿过出口不再直接通关：改为指向集合点 ----------------
                case 17:
                {
                    DrillToast.HideNow();
                    if (_stageTwo != null) _stageTwo.ResetStageForProbe();
                    _exit.Unlock();
                    Check("D 出口已解锁（可以直接走出去）", _exit.IsUnlocked);
                    PlacePlayer(new Vector3(5.60f, 0f, 1.00f), new Vector3(5.25f, 1.20f, 1.02f));
                    // 走 StageTwoFlow 真实的收尾分支（私有 Complete，等同于穿过出口那一下）
                    var mi = typeof(StageTwoFlow).GetMethod("Complete", BindingFlags.Instance | BindingFlags.NonPublic);
                    Check("D 找到 StageTwoFlow.Complete 收尾分支", mi != null);
                    if (mi != null) mi.Invoke(_stageTwo, null);
                    Next(18);
                    return;
                }

                case 18:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.8f) return;
                    Say("诊断D：相机=" + _cam.position.ToString("F2"));
                    Check("D 穿出口不再直接弹结束页", _ending == null || !_ending.IsOpen);
                    Check("D 流程进入疏散段（Evacuating）",
                        _flow.CurrentStage == DrillFlowDirector.Stage.Evacuating, _flow.CurrentStage.ToString());
                    Check("D 箭头改指向集合点（引导目标＝集合点，箭头朝外）",
                        _arrows != null && _flow.assemblyTarget != null && _arrows.Active
                        && _arrows.FirstArrowPosition.x > 5.0f
                        && Vector3.Dot(_arrows.FirstArrowForward,
                               (_flow.assemblyTarget.position - _arrows.FirstArrowPosition).normalized) > 0.5f,
                        _arrows != null ? _arrows.FirstArrowPosition.ToString("F2") : "null");
                    Check("D 提示明确「前往集合点报到」",
                        _stageTwo.CurrentHint != null && _stageTwo.CurrentHint.Contains("集合点"), _stageTwo.CurrentHint);

                    var ap = _flow.assemblyPoint;
                    PlacePlayer(new Vector3(6.30f, 0f, 1.00f), new Vector3(ap.x, 1.10f, ap.z));
                    Next(19);
                    return;
                }

                case 19:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.8f) return;
                    DrillToast.HideNow();
                    Shot("g56_exit_to_assembly_arrows.png", new Vector3(6.30f, 1.62f, 1.00f),
                         new Vector3(_flow.assemblyPoint.x, 1.10f, _flow.assemblyPoint.z), 62f);
                    Next(20);
                    return;
                }

                // ---------------- E. 集合点报到 + 事后反馈 ----------------
                case 20:
                {
                    var ap = _flow.assemblyPoint;
                    PlacePlayer(new Vector3(ap.x, 0f, ap.z), new Vector3(ap.x, 1.40f, ap.z + 0.60f));
                    Next(21);
                    return;
                }

                case 21:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 1.4f) return;
                    Say("诊断：集合点相机=" + _cam.position.ToString("F2")
                        + " 出口解锁=" + _exit.IsUnlocked
                        + " 流程阶段=" + _flow.CurrentStage);
                    Check("E 走到集合点没有掉出世界（相机仍在 1 m 以上）", _cam.position.y > 1.0f,
                        _cam.position.y.ToString("F2") + " m");
                    Check("E 到达集合点即记为已报告", _flow.ReportedAtAssembly);
                    Check("E 流程进入事后反馈（Debriefed）",
                        _flow.CurrentStage == DrillFlowDirector.Stage.Debriefed, _flow.CurrentStage.ToString());
                    Check("E 报告记录含集合/报告口径", _flow.ReportRecord.Contains("集合") || _flow.ReportRecord.Contains("报告"));
                    Check("E 事后反馈含「支援」一行", _flow.DebriefRecord.Contains("支援"), _flow.DebriefRecord.Replace("\n", " / "));
                    Check("E 结束面板已弹出（终点是集合点而不是门口）", _endPanel == null || _endPanel.IsOpen);
                    // 结算面板与提示条都是「跟着相机」的世界空间画布，人已经站在集合点上，
                    // 这里就按玩家的真实站位取景（不再把人挪到旁边），否则面板会偏到画面一侧。
                    var camPos = _cam.position;
                    Shot("g56_assembly_report.png", camPos, camPos + _cam.forward * 4f, 62f);
                    Next(22);
                    return;
                }

                case 22:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    // 收尾：把演练状态复位，避免留档场景残留
                    if (_endPanel != null && _endPanel.IsOpen) _endPanel.Hide();
                    if (_help != null) _help.ResetPoint();
                    if (_danger != null) { _danger.enabled = true; _danger.ResetFeedback(); }
                    Finish("DONE");
                    return;
                }
            }
        }

        static void PlacePlayer(Vector3 feet, Vector3 lookAt)
        {
            var origin = GameObject.Find("XR Origin (Drill)");
            if (origin != null)
            {
                var t = origin.transform;
                // 与 DrillScenario.TeleportTo 一致：先关 CharacterController 再瞬移，避免控制器把位移当成穿透
                var cc = t.GetComponent<CharacterController>();
                bool ccOn = cc != null && cc.enabled;
                if (ccOn) cc.enabled = false;
                t.position = new Vector3(feet.x, 0f, feet.z);
                t.rotation = Quaternion.identity;
                Physics.SyncTransforms();
                if (ccOn) cc.enabled = true;
            }
            if (_cam != null)
            {
                var eye = new Vector3(feet.x, _cam.position.y, feet.z);
                _cam.rotation = Quaternion.LookRotation((lookAt - eye).normalized, Vector3.up);
            }
        }

        static string Hierarchy(Transform t)
        {
            var sb = new System.Text.StringBuilder();
            var cur = t;
            for (int i = 0; i < 6 && cur != null; i++)
            {
                sb.Insert(0, cur.name + (i == 0 ? "" : " ← "));
                cur = cur.parent;
            }
            return sb.ToString();
        }

        static void Finish(string tag)
        {
            try
            {
                File.WriteAllText(ReportPath,
                    string.Join("\n", Log.ToArray()) + "\n\nFAIL_COUNT=" + Fails.Count
                    + "\nPROBE_EXIT=" + (Fails.Count == 0 ? 0 : 1) + "\n");
            }
            catch (Exception e) { Debug.LogError("[G56] 报告写入失败：" + e.Message); }
            Debug.Log("[G56] " + tag + "，失败数=" + Fails.Count);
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
                // 危险反馈的描边与横幅是「跟随相机」的世界空间画布，平时靠 LateUpdate 贴到镜头前。
                // 这里同一帧里先挪相机再手动渲染，必须等 FOV / 宽高比都设置好之后主动贴一次，
                // 否则画布还停在上一帧的位置和尺寸，截图里要么看不到、要么描边缩在画面中间。
                var dangerHud = UnityEngine.Object.FindFirstObjectByType<DangerFeedback>();
                if (dangerHud != null) dangerHud.LayoutHudNow();
                DrillToast.LayoutNow();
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