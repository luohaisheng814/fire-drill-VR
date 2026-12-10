// 第 78 轮诊断探针：情景一（电气）+ 初期应对负责人，走通 Stage1→Stage2，导出各门解锁/开门状态。
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FireSafety;
using Object = UnityEngine.Object;

namespace FireSafety.EditorTools
{
    public static class Round78DoorProbe
    {
        const string ScenePath = "Assets/Scenes/FireSafetyOffice.unity";
        const string ShotDir = @"D:\43763\VR\summary\Logs\shots";
        const string ReportPath = @"D:\43763\VR\summary\Logs\shots\_round78_door.txt";
        const float HardTimeout = 200f;

        static readonly List<string> Log = new List<string>();
        static float _t0, _phaseT;
        static bool _entered;
        static int _phase;
        static Transform _cam;
        static Camera _camera;
        static RenderTexture _shotRT;
        static int _tick;

        public static void Run() => Start();

        static void Start()
        {
            Directory.CreateDirectory(ShotDir);
            Log.Clear();
            _phase = 0; _phaseT = 0; _entered = false; _t0 = 0; _tick = 0;
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        static void Tick()
        {
            if (!Application.isPlaying)
            {
                if (_t0 > 0f && Time.realtimeSinceStartup - _t0 > HardTimeout) EditorApplication.Exit(2);
                return;
            }
            if (!_entered) { _entered = true; _t0 = Time.realtimeSinceStartup; }
            if (Time.realtimeSinceStartup - _t0 > HardTimeout) { Finish("TIMEOUT"); return; }

            var cam = Camera.main;
            if (cam == null) return;
            if (_cam == null) { _cam = cam.transform; _camera = cam; }

            var sc = Object.FindObjectOfType<DrillScenario>();
            var dir = Object.FindObjectOfType<DrillFlowDirector>();
            if (sc == null) { Log.Add("找不到 DrillScenario"); Finish("NODRIL"); return; }

            if (_phase == 0)
            {
                if (Time.realtimeSinceStartup - _t0 < 3f) return;
                var lang = Object.FindFirstObjectByType<LanguageSelectScreen>();
                if (lang != null) lang.Choose(DrillLocale.Lang.Chinese);
                var start = Object.FindFirstObjectByType<StartScreen>();
                if (start != null) start.SetVisible(false);
                if (dir != null) dir.SetRole(DrillFlowDirector.DrillRole.ResponseLead);
                sc.StartFormal(-1, 0);   // 固定情景一（电气）
                Log.Add($"开始：情景={sc.CurrentDisplayTitle} 身份={(dir != null ? dir.RoleName : "-")} 模式={sc.CurrentMode} 阶段={sc.CurrentPhase}");
                _phase = 1; _phaseT = Time.realtimeSinceStartup;
                return;
            }

            if (_phase == 1)
            {
                // 每 0.5 秒推进一步：报警 → 断电 → 灭火，直到进入 Stage2。
                if (Time.realtimeSinceStartup - _phaseT < 0.5f) return;
                _phaseT = Time.realtimeSinceStartup;
                _tick++;

                if (!sc.AlarmPressed) sc.OnAlarmPressed();
                if (sc.powerSwitch != null && !sc.PowerCut) sc.powerSwitch.CutByInput(null);
                if (sc.deviceFire != null)
                {
                    sc.deviceFire.SetExtinguishLocked(false);
                    if (sc.deviceFire.IsBurning) sc.deviceFire.Extinguish();
                }

                Log.Add($"tick {_tick}: phase={sc.CurrentPhase} 模式={sc.CurrentMode} 断电={sc.PowerCut} 火灭={sc.deviceFire != null && sc.deviceFire.IsExtinguished} 导演阶段={(dir != null ? dir.CurrentStage.ToString() : "-")}");

                if (sc.CurrentPhase == DrillScenario.Phase.Stage2)
                {
                    _phase = 2; _phaseT = Time.realtimeSinceStartup;
                    DumpState("进入 Stage2");
                }
                else if (_tick >= 40) { DumpState("超时未进 Stage2"); Finish("STUCK"); }
                return;
            }

            if (_phase == 2)
            {
                if (Time.realtimeSinceStartup - _phaseT < 1.0f) return;
                DumpState("Stage2 稳定后");
                RaycastCheck();
                ShotHere("g78_door_stage2.png", 55f);
                _phase = 3; _phaseT = Time.realtimeSinceStartup;
                return;
            }

            if (_phase == 3)
            {
                // 等门扇动画走完 1.3 秒，再复核门是否真的转开
                if (Time.realtimeSinceStartup - _phaseT < 1.3f) return;
                foreach (var d in Object.FindObjectsByType<ExitDoor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    var root = d.existingDoorRoot;
                    string rot = root != null ? root.localRotation.eulerAngles.ToString("F1") : "-";
                    Log.Add($"动画复核 [{d.gameObject.name}] IsOpen={d.IsOpen} 解锁={d.IsUnlocked} 局部旋转={rot}");
                }
                Finish("DONE");
            }
        }

        static void DumpState(string tag)
        {
            var sc = Object.FindObjectOfType<DrillScenario>();
            var dir = Object.FindObjectOfType<DrillFlowDirector>();
            var st = Object.FindObjectOfType<StageTwoFlow>();
            Log.Add($"---- {tag} ----");
            Log.Add($"导演阶段={(dir != null ? dir.CurrentStage.ToString() : "-")} CanAttemptInitial={(dir != null ? dir.CanAttemptInitial.ToString() : "-")} 火灭={(dir != null ? dir.FireExtinguished.ToString() : "-")}");
            if (st != null) Log.Add($"StageTwo stage={st.CurrentStage} exitFirePresent={st.exitFirePresent} skipEvacuation={st.skipEvacuation}");
            foreach (var d in Object.FindObjectsByType<ExitDoor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                Log.Add($"门 [{d.gameObject.name}] exitIndex={d.exitIndex} unlocked={d.IsUnlocked} open={d.IsOpen} entered={d.PlayerEntered} pos=({d.transform.position.x:0.00},{d.transform.position.z:0.00})");
            }
            var hub = Object.FindObjectOfType<ExitHub>();
            if (hub != null) Log.Add($"Hub AnyUnlocked={hub.AnyUnlocked}");
        }

        static void TryOpenDoors()
        {
            foreach (var d in Object.FindObjectsByType<ExitDoor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                var root = d.existingDoorRoot;
                int colliders = 0;
                if (root != null) colliders = root.GetComponentsInChildren<Collider>(true).Length;
                string before = d.IsOpen ? "open" : "closed";
                bool ok = d.TryOpenByPlayer(6f);
                Log.Add($"尝试开门 [{d.gameObject.name}] 命中={ok} 解锁={d.IsUnlocked} 开门前={before} 开门后={d.IsOpen} 真实门={root != null} 碰撞体数={colliders}");
            }
        }

        static void RaycastCheck()
        {
            var cam = Camera.main;
            if (cam == null) return;
            var doors = Object.FindObjectsByType<ExitDoor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var d in doors)
            {
                // 把玩家放到门前 1.2 米并朝向门
                Vector3 feet = d.transform.position + d.transform.forward * -1.2f;
                feet.y = 0f;
                var rig = FindPlayerRig();
                if (rig != null)
                {
                    Vector3 dir = d.transform.position - new Vector3(feet.x, 1.68f, feet.z);
                    dir.Normalize();
                    float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                    rig.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                    rig.transform.position = feet;
                    Physics.SyncTransforms();
                }
                Ray ray = new Ray(cam.transform.position, cam.transform.forward);
                var hits = Physics.RaycastAll(ray, 30f, ~0, QueryTriggerInteraction.Collide);
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                string hitInfo = "未命中";
                foreach (var h in hits)
                {
                    if (h.collider == null) continue;
                    bool part = d.IsDoorPart(h.collider);
                    if (part) { hitInfo = $"命中门 [{h.collider.transform.name}] 距离={h.distance:0.00}"; break; }
                    if (!h.collider.isTrigger) { hitInfo = $"被遮挡 [{h.collider.transform.name}] 距离={h.distance:0.00} 非门"; break; }
                }
                Log.Add($"射线检查 [{d.gameObject.name}] {hitInfo}");
                string before = d.IsOpen ? "open" : "closed";
                bool ok = d.TryOpenByPlayer(2.0f);
                Log.Add($"近距开门 [{d.gameObject.name}] 返回={ok} 解锁={d.IsUnlocked} 开门前={before} 开门后={d.IsOpen}");
            }
        }

        static void PlaceAtExit()
        {
            var exit = Object.FindObjectOfType<ExitDoor>();
            if (exit == null) return;
            var rig = FindPlayerRig();
            if (rig == null) return;
            Vector3 feet = exit.transform.position + exit.transform.forward * -1.4f;
            feet.y = 0f;
            Vector3 dir = exit.transform.position - new Vector3(feet.x, 1.68f, feet.z);
            if (dir.sqrMagnitude < 1e-6f) dir = rig.transform.forward;
            dir.Normalize();
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            rig.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            rig.transform.position = feet;
            Physics.SyncTransforms();
        }

        static Unity.XR.CoreUtils.XROrigin FindPlayerRig()
        {
            var all = Object.FindObjectsByType<Unity.XR.CoreUtils.XROrigin>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var cam = Camera.main;
            for (int i = 0; i < all.Length; i++)
                if (all[i] != null && cam != null && all[i].Camera == cam) return all[i];
            return all.Length > 0 ? all[0] : null;
        }

        static void Finish(string tag)
        {
            try { File.WriteAllText(ReportPath, string.Join("\n", Log.ToArray()) + "\n" + tag + "\n"); }
            catch (Exception e) { Debug.LogError("[G78Door] 报告写入失败：" + e.Message); }
            Debug.Log("[G78Door] " + tag);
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
                UnityEngine.Object.Destroy(tex);
                cam.targetTexture = oldTarget; cam.stereoTargetEye = oldEye;
                if (fov > 1f) cam.fieldOfView = oldFov;
                RenderTexture.active = null;
            }
            catch (Exception e) { Log.Add("截图失败 " + name + "：" + e.Message); }
        }
    }
}
