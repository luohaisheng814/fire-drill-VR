// 第 60 轮玩家视角验收：竖排牌删除 / 双出口封堵闸 / 双广场知识板 / 两出生点两出口路线 / 纸张避火。
// 覆盖：
//   1 场景内 2 个安全出口，各挂 ExitGate，可封堵 / 解封
//   2 南侧平台复制通用知识墙与三情景展板；竖排路线牌 / 走廊知识牌已删除
//   3 电气 / 茶水间路线 2 指向南侧出口；三情景各 2 个出生点；纸张火焰已西移
//   4 玩家视角截图：南侧出口、东侧出口、被封堵出口（火/烟）
// 截图 1600×900，玩家眼高约 1.68 m，FOV 55；批处理前已关闭 ISDKEngineTelemetry。
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FireSafety;

namespace FireSafety.EditorTools
{
    public static class Round60Probe
    {
        const string ScenePath = "Assets/Scenes/FireSafetyOffice.unity";
        const string ShotDir = @"D:\43763\VR\summary\Logs\shots";
        const string ReportPath = @"D:\43763\VR\summary\Logs\shots\_round60_probe.txt";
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

        static void Say(string s) { Debug.Log("[G60] " + s); Log.Add(s); }
        static void Fail(string s) { if (Fails.Contains(s)) return; Debug.LogError("[G60] × " + s); Log.Add("× " + s); Fails.Add(s); }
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

                    // 2 个出口，各挂封堵闸
                    var exits = UnityEngine.Object.FindObjectsByType<ExitDoor>(
                        FindObjectsInactive.Include, FindObjectsSortMode.None);
                    Check("场景内存在 2 个安全出口", exits != null && exits.Length == 2,
                        "count=" + (exits == null ? -1 : exits.Length));
                    int gateCount = 0;
                    foreach (var d in exits)
                    {
                        if (d == null) continue;
                        var gate = d.GetComponent<ExitGate>();
                        if (gate == null) continue;
                        gateCount++;
                        gate.SetBlocked(true);
                        Check("出口 " + d.exitIndex + " 封堵生效", gate.IsBlocked && gate.BlockerRoot != null && gate.BlockerRoot.activeSelf);
                        gate.SetBlocked(false);
                        Check("出口 " + d.exitIndex + " 解封生效", !gate.IsBlocked);
                    }
                    Check("两个出口均装配封堵闸", gateCount == 2, "gates=" + gateCount);

                    // 竖排牌 / 走廊知识牌已删除
                    string[] deadPrefixes = { "Route57Sign_", "Route59Sign_", "PaperRouteSign_Door", "PaperRouteSign_Bypass" };
                    string[] deadNames = { "PaperRouteKnowledgePlaque", "Route57Plaque_Electrical", "Route57Plaque_Pantry" };
                    int leftover = 0;
                    foreach (var go in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                    {
                        if (go == null) continue;
                        bool dead = false;
                        foreach (var p in deadPrefixes) if (go.name.StartsWith(p)) { dead = true; break; }
                        foreach (var n in deadNames) if (go.name == n) { dead = true; break; }
                        if (dead) leftover++;
                    }
                    Check("竖排路线牌 / 走廊知识牌已删除", leftover == 0, "leftover=" + leftover);

                    // 双广场知识板
                    var eastWall = UnityEngine.Object.FindFirstObjectByType<PlazaKnowledgeBoard>(FindObjectsInactive.Include);
                    Check("东侧广场通用知识墙存在", eastWall != null);
                    var southWall = GameObject.Find("SouthPlazaKnowledgeWall");
                    Check("南侧平台通用知识墙已复制", southWall != null && southWall.GetComponent<PlazaKnowledgeBoard>() != null);
                    var southKb = GameObject.Find("SouthScenarioKnowledgeBoards");
                    Check("南侧平台三情景展板已复制", southKb != null && southKb.GetComponent<ScenarioKnowledgeBoards>() != null);

                    // 路线出口映射 + 出生点 + 纸张避火
                    var route = UnityEngine.Object.FindFirstObjectByType<PaperRouteScenario>(FindObjectsInactive.Include);
                    if (route != null && route.routeSets != null)
                    {
                        foreach (var s in route.routeSets)
                        {
                            if (s == null) continue;
                            if (s.scenarioKey.Contains("电气") || s.scenarioKey.Contains("茶水间"))
                                Check(s.scenarioKey + " 路线 1→出口 A / 路线 2→出口 B",
                                    s.exitIndexA == 0 && s.exitIndexB == 1,
                                    "A=" + s.exitIndexA + " B=" + s.exitIndexB);
                        }
                    }
                    var scenario = route != null ? route.scenario : null;
                    if (scenario != null && scenario.scenarios != null)
                    {
                        foreach (var sc in scenario.scenarios)
                        {
                            if (sc == null) continue;
                            int n = sc.spawnPoints != null ? sc.spawnPoints.Length : 0;
                            Check(sc.shortName + " 出生点为 2 个", n == 2, "n=" + n);
                        }
                    }
                    var paperFire = GameObject.Find("PaperFire");
                    Check("纸张火焰已西移（x ≤ -5.9）",
                        paperFire != null && paperFire.transform.position.x <= -5.9f,
                        paperFire != null ? paperFire.transform.position.ToString("F2") : "null");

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
                    ShotHere("g60_south_exit.png", 55f);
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
                    ShotHere("g60_east_exit.png", 55f);
                    Next(6);
                    return;
                }

                // 封堵出口视角：把南侧出口封上，截图门洞火/烟
                case 6:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.3f) return;
                    ExitDoor exitB = null;
                    var exits = UnityEngine.Object.FindObjectsByType<ExitDoor>(
                        FindObjectsInactive.Include, FindObjectsSortMode.None);
                    foreach (var d in exits) if (d != null && d.exitIndex == 1) exitB = d;
                    if (exitB != null)
                    {
                        var gate = exitB.GetComponent<ExitGate>();
                        if (gate != null) gate.SetBlocked(true);
                        PlacePlayer(new Vector3(-1.20f, 0f, -5.00f), new Vector3(-1.50f, 1.20f, -7.85f));
                        Next(7);
                    }
                    else Next(8);
                    return;
                }

                case 7:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.9f) return;
                    ShotHere("g60_blocked_exit.png", 55f);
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
            catch (Exception e) { Debug.LogError("[G60] 报告写入失败：" + e.Message); }
            Debug.Log("[G60] " + tag + "，失败数=" + Fails.Count);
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
