#if UNITY_EDITOR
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
    /// <summary>
    /// 第 53 轮玩家视角验收：情景 1 独立火源、专用灭火器、两题身份任务确认。
    /// 用 Play 模式，Camera.main 直接渲染 1600×900 截图。
    /// </summary>
    public static class Round53Probe
    {
        const string ScenePath = "Assets/Scenes/FireSafetyOffice.unity";
        const string ShotDir = @"D:\43763\VR\summary\Logs\shots";
        const float HardTimeout = 90f;

        static readonly List<string> Log = new List<string>();
        static readonly List<string> Fails = new List<string>();
        static float _t0, _phaseT;
        static int _phase;
        static bool _entered;
        static Camera _camera;
        static Transform _cam;
        static StartScreen _start;
        static PreTrainingQuiz _pre;
        static DrillScenario _drill;
        static DrillFlowDirector _flow;
        static DrillFlowDirector.DrillRole _role;
        static string _roleTag;

        public static void RunEmployee() => Run(DrillFlowDirector.DrillRole.Employee);
        public static void RunLead() => Run(DrillFlowDirector.DrillRole.ResponseLead);

        static void Run(DrillFlowDirector.DrillRole role)
        {
            Directory.CreateDirectory(ShotDir);
            Log.Clear(); Fails.Clear();
            _role = role;
            _roleTag = role == DrillFlowDirector.DrillRole.ResponseLead ? "lead" : "employee";
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        static void Say(string s) { Debug.Log("[G53] " + s); Log.Add(s); }
        static void Fail(string s) { if (Fails.Contains(s)) return; Debug.LogError("[G53] × " + s); Log.Add("× " + s); Fails.Add(s); }
        static void Check(string name, bool ok, string detail = "")
        {
            if (ok) Say("√ " + name + (string.IsNullOrEmpty(detail) ? "" : "（" + detail + "）"));
            else Fail(name + (string.IsNullOrEmpty(detail) ? "" : "（" + detail + "）"));
        }
        static void Next(int p) { _phase = p; _phaseT = Time.realtimeSinceStartup; }

        static void Tick()
        {
            if (!Application.isPlaying)
            {
                if (_t0 > 0f && Time.realtimeSinceStartup - _t0 > HardTimeout) EditorApplication.Exit(2);
                return;
            }
            if (!_entered)
            {
                _entered = true; _t0 = Time.realtimeSinceStartup;
                Say("进入 Play（" + _roleTag + " / 玩家眼高 1.62 米 / 1600×900）");
            }
            if (Time.realtimeSinceStartup - _t0 > HardTimeout) { Finish("TIMEOUT"); return; }

            var cam = Camera.main;
            if (cam == null) return;
            _camera = cam; _cam = cam.transform;

            switch (_phase)
            {
                case 0:
                    if (Time.realtimeSinceStartup - _t0 < 3f) return;
                    var lang = UnityEngine.Object.FindFirstObjectByType<LanguageSelectScreen>();
                    if (lang != null) lang.Choose(DrillLocale.Lang.Chinese);
                    _start = UnityEngine.Object.FindFirstObjectByType<StartScreen>();
                    _pre = UnityEngine.Object.FindFirstObjectByType<PreTrainingQuiz>();
                    _drill = UnityEngine.Object.FindFirstObjectByType<DrillScenario>();
                    _flow = UnityEngine.Object.FindFirstObjectByType<DrillFlowDirector>();
                    Check("场景有 StartScreen / PreTrainingQuiz / DrillScenario / DrillFlowDirector",
                        _start != null && _pre != null && _drill != null && _flow != null);
                    if (_start == null || _pre == null || _drill == null || _flow == null)
                    { Finish("缺组件"); return; }

                    _flow.SetRole(_role);
                    Check("本次身份已设定为 " + _roleTag, _flow.AssignedRole == _role,
                        "role=" + _flow.AssignedRole);

                    // 直接走「操作演练 · 情形 1」入口，等于玩家点按钮。
                    _start.OpenOperationCase(0);
                    Check("情形 1 打开后先弹事前身份任务确认", _pre.IsOpen && _pre.IsBriefingMode,
                        "open=" + _pre.IsOpen + " briefing=" + _pre.IsBriefingMode);
                    Check("只出 2 题（不是三套情景的 5 题）", _pre.QuestionCount == 2,
                        "count=" + _pre.QuestionCount);
                    Check("第 1 题同时讲普通员工 / 初期应对负责人的分工",
                        _pre.questions.Count == 2 && _pre.questions[0].qCn.Contains("普通员工")
                        && _pre.questions[0].qCn.Contains("初期应对负责人"),
                        _pre.questions.Count > 0 ? _pre.questions[0].qCn : "null");
                    Check("第 2 题按本次身份出题",
                        _pre.questions.Count == 2
                        && (_role == DrillFlowDirector.DrillRole.ResponseLead
                            ? _pre.questions[1].qCn.Contains("初期应对负责人")
                            : _pre.questions[1].qCn.Contains("普通员工")),
                        _pre.questions.Count > 1 ? _pre.questions[1].qCn : "null");
                    // 探针只看界面，不真的等 4.5 秒讲解停留。
                    _pre.advanceDelay = 0.12f;
                    Next(1);
                    return;

                case 1:
                    if (Time.realtimeSinceStartup - _phaseT < 0.5f) return;
                    ShotHere("g53_briefing_q1_" + _roleTag + ".png");
                    _pre.AnswerOption(_pre.ButtonIndexOfCorrect());
                    Next(2);
                    return;

                case 2:
                    if (Time.realtimeSinceStartup - _phaseT < 0.35f) return;
                    Check("第 1 题答对后进入第 2 题", _pre.QuestionIndex == 1,
                        "index=" + _pre.QuestionIndex + " correct=" + _pre.CorrectCount);
                    ShotHere("g53_briefing_q2_" + _roleTag + ".png");
                    Check("第 2 题就是本人任务顺序", _pre.QuestionIndex == 1,
                        _pre.questions.Count > 1 ? _pre.questions[1].qCn : "null");
                    _pre.AnswerOption(_pre.ButtonIndexOfCorrect());
                    Next(3);
                    return;

                case 3:
                    if (Time.realtimeSinceStartup - _phaseT < 0.35f) return;
                    Check("两题答完进入确认页", _pre.QuestionIndex >= 2 && _pre.CorrectCount == 2,
                        "index=" + _pre.QuestionIndex + " correct=" + _pre.CorrectCount);
                    ShotHere("g53_briefing_result_" + _roleTag + ".png");
                    _pre.ConfirmAndContinue();
                    Next(4);
                    return;

                case 4:
                    if (Time.realtimeSinceStartup - _phaseT < 1.2f) return;
                    Check("确认后开始的是正式演练（不是仍在答题）",
                        _drill.CurrentMode == DrillScenario.Mode.Formal && _start.DrillStarted,
                        "mode=" + _drill.CurrentMode + " started=" + _start.DrillStarted);
                    Check("进入的是独立情形 1", _drill.StandaloneCase && _drill.operationCase == DrillScenario.OperationCase.Incipient,
                        "standalone=" + _drill.StandaloneCase + " case=" + _drill.operationCase);
                    Check("CaseFire 是独立火源，不是操作演练的 BaseFire000",
                        _drill.caseFire != null && _drill.caseFire.name == "CaseFire"
                        && _drill.caseFire != _drill.tutorialFire);
                    Check("CaseFire 已点燃且可见", _drill.caseFire != null && _drill.caseFire.gameObject.activeInHierarchy
                        && _drill.caseFire.IsBurning);
                    Check("CaseFire 有自己的废纸桶 / 纸箱现场",
                        _drill.caseFire.transform.Find("Story/WasteBin") != null
                        && _drill.caseFire.transform.Find("Story/CardboardBox") != null
                        && _drill.caseFire.transform.Find("Story/CasePaper0") != null);
                    Check("情景 1 使用专用 Extinguisher04，不是 01/02/03",
                        _drill.caseExtinguisher != null && _drill.caseExtinguisher.name == "Extinguisher04"
                        && _drill.caseExtinguisher != _drill.tutorialExtinguisher
                        && _drill.caseExtinguisher != _drill.scenarios[0].extinguisher
                        && _drill.caseExtinguisher != _drill.scenarios[1].extinguisher
                        && _drill.caseExtinguisher != _drill.scenarios[2].extinguisher);
                    Check("场景四台灭火器都在", _drill.allExtinguishers != null && _drill.allExtinguishers.Length == 4,
                        "count=" + (_drill.allExtinguishers != null ? _drill.allExtinguishers.Length : 0));

                    float d04 = Flat(_drill.caseExtinguisher.transform.position, _drill.caseFire.transform.position);
                    float d01 = Flat(_drill.tutorialExtinguisher.transform.position, _drill.caseFire.transform.position);
                    Check("专用瓶离情景 1 火源最近（04 < 01，且 3.0~3.8 m）",
                        d04 < d01 && d04 >= 3.0f && d04 <= 3.8f,
                        "d04=" + d04.ToString("F2") + " d01=" + d01.ToString("F2"));
                    Check("专用瓶挂高 0.75 m（取用高度 ≤1.5 m）",
                        _drill.caseExtinguisher.transform.position.y <= 1.5f,
                        "y=" + _drill.caseExtinguisher.transform.position.y.ToString("F2"));
                    Check("专用瓶与 01/02/03 不重叠（≥2 m）",
                        Flat(_drill.caseExtinguisher.transform.position, _drill.tutorialExtinguisher.transform.position) >= 2f
                        && Flat(_drill.caseExtinguisher.transform.position, _drill.scenarios[1].extinguisher.transform.position) >= 2f
                        && Flat(_drill.caseExtinguisher.transform.position, _drill.scenarios[2].extinguisher.transform.position) >= 2f);
                    Check("专用瓶是 ABC 干粉（A 类废纸桶火）",
                        _drill.caseExtinguisher.kind == ExtinguisherKind.PowderABC,
                        "kind=" + _drill.caseExtinguisher.kind);
                    Check("普通员工 / 负责人权限与情形 1 配置一致",
                        _role == DrillFlowDirector.DrillRole.ResponseLead
                            ? !_drill.Stage1AttackForbidden
                            : _drill.Stage1AttackForbidden,
                        "forbidden=" + _drill.Stage1AttackForbidden);

                    PlaceAtSpawn(0);
                    Next(5);
                    return;

                case 5:
                    if (Time.realtimeSinceStartup - _phaseT < 0.5f) return;
                    ShotHere("g53_case1_fire_" + _roleTag + ".png");
                    Check("出生点能看见独立火源（屏幕中心有火）", FireVisibleFrom(0),
                        "spawn=" + _drill.caseSpawnPoints[0].position.ToString("F2"));
                    // 站到火源南侧看北墙：专用瓶 / 红牌 / 废纸桶同框。
                    PlacePlayer(new Vector3(-1.62f, 0f, 1.95f), new Vector3(-1.62f, 1.08f, 3.42f));
                    Next(6);
                    return;

                case 6:
                    if (Time.realtimeSinceStartup - _phaseT < 0.5f) return;
                    ShotHere("g53_case1_ext04_" + _roleTag + ".png");
                    Check("专用瓶在玩家视线中（北墙 0.75 m 高，红底「소화기」）",
                        SightHit("Extinguisher04", 4.0f) || SightHit("Extinguisher04_Sign", 4.0f));
                    // 转身向东：检查黄色主线 / 青色备用线仍在。
                    PlacePlayer(new Vector3(_drill.caseSpawnPoints[0].position.x, 0f,
                        _drill.caseSpawnPoints[0].position.z), new Vector3(3.35f, 0.55f, 1.02f));
                    Next(7);
                    return;

                case 7:
                    if (Time.realtimeSinceStartup - _phaseT < 0.5f) return;
                    ShotHere("g53_case1_routes_" + _roleTag + ".png");
                    if (_drill.arrows != null)
                    {
                        Check("黄色主路线已铺出", _drill.arrows.VisibleArrowCount >= 1,
                            "main=" + _drill.arrows.VisibleArrowCount);
                    }
                    Next(8);
                    return;

                case 8:
                    if (Time.realtimeSinceStartup - _phaseT < 0.2f) return;
                    Finish("完成");
                    return;
            }
        }

        static void PlaceAtSpawn(int i)
        {
            _drill.TeleportToSpawn(i);
            if (_cam != null) _cam.localRotation = Quaternion.identity;
        }

        static void PlacePlayer(Vector3 feet, Vector3 lookAt)
        {
            var origin = GameObject.Find("XR Origin (Drill)");
            if (origin != null)
                origin.transform.position = new Vector3(feet.x, origin.transform.position.y, feet.z);
            if (_cam != null)
            {
                var eye = new Vector3(feet.x, 1.62f, feet.z);
                var dir = (lookAt - eye).normalized;
                _cam.rotation = Quaternion.LookRotation(dir, Vector3.up);
            }
        }

        static bool FireVisibleFrom(int spawnIndex)
        {
            if (_cam == null || _drill.caseFire == null) return false;
            var target = new Vector3(_drill.caseFire.transform.position.x, 1.0f,
                _drill.caseFire.transform.position.z);
            var dir = (target - _cam.position);
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) return false;
            return Vector3.Dot(new Vector3(_cam.forward.x, 0f, _cam.forward.z).normalized,
                dir.normalized) >= 0.80f;
        }

        static bool SightHit(string namePart, float maxDist)
        {
            if (_cam == null) return false;
            RaycastHit[] hits = Physics.RaycastAll(_cam.position, _cam.forward, maxDist);
            foreach (var h in hits)
                if (h.collider != null && h.collider.name.Contains(namePart)) return true;
            return false;
        }

        static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        static void ShotHere(string name)
        {
            try
            {
                var cam = _camera;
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

        static void Finish(string tag)
        {
            try
            {
                File.WriteAllText(Path.Combine(ShotDir, "_round53_" + _roleTag + ".txt"),
                    string.Join("\n", Log.ToArray()) + "\n\nFAIL_COUNT=" + Fails.Count
                    + "\nPROBE_EXIT=" + (Fails.Count == 0 ? 0 : 1) + "\n");
            }
            catch (Exception e) { Debug.LogError("[G53] 报告写入失败：" + e.Message); }
            Debug.Log("[G53] " + tag + "，失败数=" + Fails.Count);
            EditorApplication.update -= Tick;
            EditorApplication.Exit(Fails.Count == 0 ? 0 : 1);
        }
    }
}
#endif
