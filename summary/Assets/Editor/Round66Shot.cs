// 第 66 轮侦查：逐把椅子在玩家视角下拍照，配合坐标 / 材质清单识别截图中挡道的椅子。
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FireSafety.EditorTools
{
    public static class Round66Shot
    {
        const string ScenePath = "Assets/Scenes/FireSafetyOffice.unity";
        const string ShotDir = @"D:\43763\VR\summary\Logs\shots";
        const string ReportPath = @"D:\43763\VR\summary\Logs\shots\_round66_chair.txt";

        static readonly List<Transform> _roots = new List<Transform>();
        static readonly Regex _rx = new Regex("chair|stool|WingNChair", RegexOptions.IgnoreCase);
        static bool _entered;
        static int _idx;
        static Transform _cam;
        static Camera _camera;
        static RenderTexture _rt;

        public static void Run()
        {
            Directory.CreateDirectory(ShotDir);
            _entered = false; _idx = 0; _roots.Clear();
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        static void Tick()
        {
            if (!Application.isPlaying) return;
            if (!_entered)
            {
                _entered = true;
                var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var t in all)
                {
                    if (t == null || !_rx.IsMatch(t.name)) continue;
                    // 只取预制体根：父级为 Floor 0 / FireSafety / <root>
                    var p = t.parent != null ? t.parent.name : "";
                    if (p == "Floor 0" || p == "FireSafety" || p == "") _roots.Add(t);
                }
            }

            var cam = Camera.main;
            if (cam == null) return;
            if (_cam == null) { _cam = cam.transform; _camera = cam; }

            if (_idx >= _roots.Count) { Finish(); return; }

            var root = _roots[_idx];
            if (root == null) { _idx++; return; }

            var rig = FindRig();
            if (rig != null)
            {
                var t = rig.transform;
                // 站到椅子正前方 1.2 m，视线对齐椅背中部
                Vector3 fwd = root.forward; fwd.y = 0; fwd.Normalize();
                Vector3 feet = root.position - fwd * 1.2f;
                Vector3 dir = root.position + new Vector3(0f, 1.0f, 0f) - new Vector3(feet.x, 1.68f, feet.z);
                float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                t.rotation = Quaternion.Euler(0f, yaw, 0f);
                t.position = new Vector3(feet.x, 0f, feet.z);
                Physics.SyncTransforms();
                if (_cam != null) _cam.localRotation = Quaternion.Euler(0f, 0f, 0f);
            }

            Shot(_idx);
            _idx++;
        }

        static Unity.XR.CoreUtils.XROrigin FindRig()
        {
            var all = Object.FindObjectsByType<Unity.XR.CoreUtils.XROrigin>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var cam = Camera.main;
            for (int i = 0; i < all.Length; i++)
                if (all[i] != null && cam != null && all[i].Camera == cam) return all[i];
            return all.Length > 0 ? all[0] : null;
        }

        static void Shot(int i)
        {
            try
            {
                const int w = 640, h = 480;
                if (_rt == null)
                    _rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var oldT = _camera.targetTexture; var oldEye = _camera.stereoTargetEye;
                _camera.stereoTargetEye = StereoTargetEyeMask.None;
                _camera.targetTexture = _rt;
                _camera.Render();
                RenderTexture.active = _rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(ShotDir, $"r66_chair_{i:00}.png"), tex.EncodeToPNG());
                Object.Destroy(tex);
                _camera.targetTexture = oldT; _camera.stereoTargetEye = oldEye;
                RenderTexture.active = null;
            }
            catch (System.Exception e) { Debug.LogError("[R66] shot fail: " + e.Message); }
        }

        static void Finish()
        {
            var sb = new StringBuilder();
            for (int i = 0; i < _roots.Count; i++)
            {
                var t = _roots[i];
                if (t == null) continue;
                var rs = t.GetComponentsInChildren<Renderer>(true);
                string m = "";
                foreach (var r in rs) m += (r.sharedMaterial == null ? "<null>" : r.sharedMaterial.name) + " ";
                sb.AppendLine($"[R66] #{i:00} {t.name} | pos={t.position.ToString("F2")} | mats={m}");
            }
            File.WriteAllText(ReportPath, sb.ToString());
            EditorApplication.update -= Tick;
            EditorApplication.Exit(0);
        }
    }
}
