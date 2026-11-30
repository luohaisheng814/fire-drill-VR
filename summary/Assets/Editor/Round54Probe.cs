// 第 54 轮玩家视角验收：五个手动报警点、茶水间不再有悬浮大牌、
// 面板字样为简体中文且朝向玩家、纸张档案区新增报警点、注视 0.8 秒可主动报警。
// 统一 1600×900 截图，相机高度 1.62 米（玩家眼高），FOV 55。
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
    public static class Round54Probe
    {
        const string ScenePath = "Assets/Scenes/FireSafetyOffice.unity";
        const string ShotDir = @"D:\43763\VR\summary\Logs\shots";
        const float HardTimeout = 120f;

        static readonly List<string> Log = new List<string>();
        static readonly List<string> Fails = new List<string>();
        static float _t0, _phaseT;
        static bool _entered;
        static int _phase;
        static Transform _cam;
        static Camera _camera;
        static StartScreen _start;
        static DrillScenario _scenario;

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

        static void Say(string s) { Debug.Log("[G54] " + s); Log.Add(s); }
        static void Fail(string s) { if (Fails.Contains(s)) return; Debug.LogError("[G54] × " + s); Log.Add("× " + s); Fails.Add(s); }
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
                    _start = UnityEngine.Object.FindFirstObjectByType<StartScreen>();
                    _scenario = UnityEngine.Object.FindFirstObjectByType<DrillScenario>();
                    Check("场景有 StartScreen / DrillScenario", _start != null && _scenario != null);
                    if (_start != null) _start.SetVisible(false);
                    var ob = UnityEngine.Object.FindFirstObjectByType<OnboardingScreen>();
                    if (ob != null && ob.IsOpen) ob.Close(false);

                    var names = new[] { "AlarmCallButton_North", "AlarmCallButton_West", "AlarmCallButton_South", "AlarmCallButton_East", "AlarmCallButton_Paper" };
                    foreach (var n in names)
                    {
                        var go = GameObject.Find(n);
                        Check(n + " 存在", go != null);
                        if (go == null) continue;
                        Check(n + " 没有悬空 AlarmLabel", go.transform.Find("AlarmLabel") == null);
                        var wt = go.transform.Find("AlarmWallText");
                        Check(n + " 有贴面板字样", wt != null);
                        if (wt != null)
                        {
                            var txt = wt.GetComponentInChildren<Text>(true);
                            Check(n + " 中文为简体「手动火灾报警按钮」",
                                  txt != null && txt.text != null && txt.text.Contains("手动火灾报警按钮"),
                                  txt != null ? txt.text.Replace("\n", " / ") : "null");
                            Check(n + " 不含繁体「火災/報警/按鈕」",
                                  txt != null && txt.text != null
                                  && !txt.text.Contains("火災") && !txt.text.Contains("報警") && !txt.text.Contains("按鈕"));
                            Check(n + " 字样字号 ≥72（1.5 m 内可读）",
                                  txt != null && txt.fontSize >= 72,
                                  txt != null ? txt.fontSize.ToString() : "null");
                            Check(n + " 画布朝房间（本地 Y≈180°）",
                                  Mathf.Abs(Mathf.DeltaAngle(wt.localRotation.eulerAngles.y, 180f)) < 2f,
                                  wt.localRotation.eulerAngles.y.ToString("F1"));
                            Check(n + " 字样贴面板 z≤0.10 m", wt.localPosition.z <= 0.10f,
                                  wt.localPosition.z.ToString("F3"));
                            Check(n + " 字样离地 0.8~1.5 m（NFTC 203）",
                                  wt.position.y >= 0.8f && wt.position.y <= 1.5f,
                                  wt.position.y.ToString("F2"));
                        }
                    }
                    Check("DrillScenario 收集 5 个报警点",
                          _scenario != null && _scenario.alarmButtons != null && _scenario.alarmButtons.Length == 5,
                          _scenario != null && _scenario.alarmButtons != null ? _scenario.alarmButtons.Length.ToString() : "null");

                    var legacy = GameObject.Find("AlarmCallButton");
                    Check("旧重复根对象 AlarmCallButton 已删除", legacy == null);
                    var east = GameObject.Find("AlarmCallButton_East");
                    var south = GameObject.Find("AlarmCallButton_South");
                    Check("茶水间南墙中段/大厅南墙各一个报警点", east != null && south != null);

                    PlacePlayer(new Vector3(3.80f, 0f, -2.60f), new Vector3(5.95f, 1.35f, -3.85f));
                    Next(2);
                    return;
                }

                // ---------------- 茶水间：宽景（确认无悬浮大牌） ----------------
                case 2:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.55f) return;
                    Shot("g54v_tea_overview.png", new Vector3(3.80f, 1.62f, -2.60f), new Vector3(5.95f, 1.35f, -3.85f), 62f);
                    PlacePlayer(new Vector3(5.95f, 0f, -2.75f), new Vector3(5.95f, 1.36f, -3.96f));
                    Next(3);
                    return;
                }

                // ---------------- 茶水间南墙中段：贴面字样近景 ----------------
                case 3:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.55f) return;
                    Shot("g54v_tea_alarm_east.png", new Vector3(5.95f, 1.62f, -2.75f), new Vector3(5.95f, 1.36f, -3.96f), 55f);
                    PlacePlayer(new Vector3(2.55f, 0f, -2.55f), new Vector3(2.55f, 1.36f, -3.96f));
                    Next(4);
                    return;
                }

                // ---------------- 茶水间南墙：贴面字样近景 ----------------
                case 4:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.55f) return;
                    Shot("g54v_tea_alarm_south.png", new Vector3(2.55f, 1.62f, -2.55f), new Vector3(2.55f, 1.36f, -3.96f), 55f);
                    PlacePlayer(new Vector3(-5.00f, 0f, -4.95f), new Vector3(-6.35f, 1.20f, -5.35f));
                    Next(5);
                    return;
                }

                // ---------------- 纸张档案区：火源 + 西墙报警点同框 ----------------
                case 5:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.55f) return;
                    Shot("g54v_paper_room.png", new Vector3(-5.00f, 1.62f, -4.95f), new Vector3(-6.35f, 1.20f, -5.35f), 62f);
                    PlacePlayer(new Vector3(-5.18f, 0f, -5.52f), new Vector3(-6.54f, 1.36f, -5.52f));
                    Next(6);
                    return;
                }

                // ---------------- 纸张报警点近景 + 玩家注视触发 ----------------
                case 6:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.55f) return;
                    Shot("g54v_paper_alarm.png", new Vector3(-5.18f, 1.62f, -5.52f), new Vector3(-6.54f, 1.36f, -5.52f), 55f);
                    var go = GameObject.Find("AlarmCallButton_Paper");
                    var b = go != null ? go.GetComponent<AlarmCallButton>() : null;
                    Check("纸张报警点可交互", b != null);
                    if (b != null)
                    {
                        Check("玩家在 1.6 m 判定范围内", b.PlayerDistance <= 1.6f,
                              b.PlayerDistance.ToString("F2") + " m");
                        Next(7);
                    }
                    else Finish("纸张报警点缺组件");
                    return;
                }

                case 7:
                {
                    // 保持注视 1.2 秒，让 Update 的 0.8 秒注视判定自然触发，而不是脚本硬按。
                    if (Time.realtimeSinceStartup - _phaseT < 1.2f) return;
                    var go = GameObject.Find("AlarmCallButton_Paper");
                    var b = go != null ? go.GetComponent<AlarmCallButton>() : null;
                    var fireAlarm = UnityEngine.Object.FindFirstObjectByType<FireAlarm>();
                    Check("注视 0.8 秒后纸张报警点被按下", b != null && b.Triggered);
                    Check("按下后火警警报响起", fireAlarm != null && fireAlarm.IsRinging);
                    Check("DrillScenario 记录已报警", _scenario != null && _scenario.AnyAlarmPressed);
                    ShotHere("g54v_paper_alarm_pressed.png");
                    PlacePlayer(new Vector3(5.95f, 0f, -2.75f), new Vector3(5.95f, 1.36f, -3.96f));
                    Next(8);
                    return;
                }

                // ---------------- 其余三个墙点：留档 ----------------
                case 8:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.55f) return;
                    Shot("g54v_alarm_east_pressed.png", new Vector3(5.95f, 1.62f, -2.75f), new Vector3(5.95f, 1.36f, -3.96f), 55f);
                    Shot("g54v_alarm_north.png", new Vector3(2.40f, 1.62f, 2.20f), new Vector3(2.40f, 1.36f, 3.76f), 55f);
                    Shot("g54v_alarm_west.png", new Vector3(-5.10f, 1.62f, 2.20f), new Vector3(-6.54f, 1.36f, 2.20f), 55f);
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
                File.WriteAllText(Path.Combine(ShotDir, "_round54_probe.txt"),
                    string.Join("\n", Log.ToArray()) + "\n\nFAIL_COUNT=" + Fails.Count
                    + "\nPROBE_EXIT=" + (Fails.Count == 0 ? 0 : 1) + "\n");
            }
            catch (Exception e) { Debug.LogError("[G54] 报告写入失败：" + e.Message); }
            Debug.Log("[G54] " + tag + "，失败数=" + Fails.Count);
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
