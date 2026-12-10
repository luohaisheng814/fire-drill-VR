// 第 71 轮前置探针：北门顶部、室内旧门、东侧玻璃、新区休闲区/茶水间实况，供改动定位。
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FireSafety;

namespace FireSafety.EditorTools
{
    public static class Round71Shot
    {
        const string ScenePath = "Assets/Scenes/FireSafetyOffice.unity";
        const string ShotDir = @"D:\43763\VR\summary\Logs\shots";
        const string ReportPath = @"D:\43763\VR\summary\Logs\shots\_round71_shot.txt";
        const float HardTimeout = 200f;

        static readonly List<string> Log = new List<string>();
        static float _t0, _phaseT;
        static bool _entered;
        static int _phase;
        static Transform _cam;
        static Camera _camera;
        static RenderTexture _shotRT;

        public static void Run() => Start();

        static void Start()
        {
            Directory.CreateDirectory(ShotDir);
            Log.Clear();
            _phase = 0; _phaseT = 0; _entered = false; _t0 = 0;
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        static void Next(int p) { _phase = p; _phaseT = Time.realtimeSinceStartup; Log.Add("→ 阶段 " + p); }

        static void Tick()
        {
            if (!Application.isPlaying)
            {
                if (_t0 > 0f && Time.realtimeSinceStartup - _t0 > HardTimeout) EditorApplication.Exit(2);
                return;
            }
            if (!_entered) { _entered = true; _t0 = Time.realtimeSinceStartup; Log.Add("进入 Play 模式"); }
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
                    DumpScene();
                    Next(1);
                    return;
                }
                case 1:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.4f) return;
                    PlacePlayer(new Vector3(3.60f, 0f, 8.55f), new Vector3(3.60f, 1.30f, 9.60f));
                    Next(2); return;
                }
                case 2:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g71_north.png", 55f);
                    PlacePlayer(new Vector3(2.75f, 0f, 1.80f), new Vector3(2.52f, 1.20f, 0.00f));
                    Next(3); return;
                }
                case 3:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g71_seal.png", 55f);
                    PlacePlayer(new Vector3(5.30f, 0f, 0.20f), new Vector3(7.15f, 1.60f, -2.20f));
                    Next(4); return;
                }
                case 4:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g71_glass.png", 55f);
                    PlacePlayer(new Vector3(-2.00f, 0f, 5.80f), new Vector3(-5.00f, 1.20f, 8.60f));
                    Next(5); return;
                }
                case 5:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g71_lounge.png", 55f);
                    PlacePlayer(new Vector3(3.50f, 0f, 5.20f), new Vector3(5.90f, 1.10f, 5.40f));
                    Next(6); return;
                }
                case 6:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g71_decor.png", 55f);
                    PlacePlayer(new Vector3(3.00f, 0f, 6.00f), new Vector3(6.50f, 1.30f, 8.30f));
                    Next(7); return;
                }
                case 7:
                {
                    if (Time.realtimeSinceStartup - _phaseT < 0.6f) return;
                    ShotHere("g71_pantry.png", 55f);
                    Finish("DONE"); return;
                }
            }
        }

        static void DumpScene()
        {
            // 室内旧门层级（R71 已拆除；封板存在性）
            var room = UnityEngine.Object.FindFirstObjectByType<RoomDoor>(FindObjectsInactive.Include);
            if (room != null)
            {
                sb2.AppendLine($"RoomDoor '{room.name}' pos={room.transform.position.ToString("F2")}");
                DumpChildren(room.transform, "  ", sb2);
            }
            else Log.Add("RoomDoor 已拆除（R71）");
            var seal = GameObject.Find("R71RoomDoorSeal");
            Log.Add("旧门洞封板 R71RoomDoorSeal：" + (seal != null ? seal.transform.position.ToString("F2") : "未找到"));

            // 玻璃面板父级链
            foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r == null || r.name != "Glass") continue;
                var t = r.transform; var chain = new List<string>();
                while (t != null) { chain.Add(t.name); t = t.parent; }
                Log.Add($"Glass pos={r.transform.position.ToString("F2")} scale={r.transform.localScale.ToString("F2")} 父级链={string.Join("/", chain)}");
            }

            // 电气总闸 / 配电柜距离
            var power = UnityEngine.Object.FindFirstObjectByType<PowerSwitch>(FindObjectsInactive.Include);
            var device = GameObject.Find("DeviceCabinet");
            if (power != null) Log.Add($"PowerBox pos={power.transform.position.ToString("F2")}");
            if (device != null) Log.Add($"DeviceCabinet pos={device.transform.position.ToString("F2")}");
            if (power != null && device != null)
            {
                float d = Vector3.Distance(
                    new Vector3(power.transform.position.x, 0, power.transform.position.z),
                    new Vector3(device.transform.position.x, 0, device.transform.position.z));
                Log.Add($"总闸-配电柜水平距离={d.ToString("F2")} m");
            }

            // 03 号灭火器位置
            var ext03 = GameObject.Find("Extinguisher03");
            if (ext03 != null) Log.Add($"Extinguisher03 pos={ext03.transform.position.ToString("F2")}");

            // 茶水间火源
            foreach (var f in UnityEngine.Object.FindObjectsByType<FireSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (f.name.Contains("Pantry") || f.name == "PantryFire")
                    Log.Add($"火源 '{f.name}' pos={f.transform.position.ToString("F2")} active={f.gameObject.activeInHierarchy}");
            }

            // 路线表
            var route = UnityEngine.Object.FindFirstObjectByType<PaperRouteScenario>();
            if (route != null && route.routeSets != null)
            {
                foreach (var s in route.routeSets)
                {
                    if (s == null) continue;
                    Log.Add($"[{s.scenarioKey}] exitA={s.exitIndexA} exitB={s.exitIndexB}");
                }
            }
        }

        static readonly StringBuilder sb2 = new StringBuilder();
        static void DumpChildren(Transform t, string indent, StringBuilder sb)
        {
            foreach (Transform c in t)
            {
                sb.AppendLine($"{indent}{c.name} pos={c.localPosition.ToString("F2")} scale={c.localScale.ToString("F2")}");
                DumpChildren(c, indent + "  ", sb);
            }
        }

        static void PlacePlayer(Vector3 feet, Vector3 lookAt)
        {
            var rig = FindPlayerRig();
            if (rig == null) { Log.Add("找不到玩家 XR Origin"); return; }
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
                File.WriteAllText(ReportPath, string.Join("\n", Log.ToArray()) + "\n" + sb2.ToString() + "\n" + tag + "\n");
            }
            catch (Exception e) { Debug.LogError("[G71] 报告写入失败：" + e.Message); }
            Debug.Log("[G71] " + tag);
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
                Log.Add("截图 " + name);
                UnityEngine.Object.Destroy(tex);
                cam.targetTexture = oldTarget; cam.stereoTargetEye = oldEye;
                if (fov > 1f) cam.fieldOfView = oldFov;
                RenderTexture.active = null;
            }
            catch (Exception e) { Log.Add("截图失败 " + name + "：" + e.Message); }
        }
    }
}
