#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FireSafety;

namespace FireSafety.EditorTools
{
    /// <summary>
    /// 第 52 轮玩家视角探针：1.62 米眼高、1600×900。
    /// 逐页打开操作教学 6 页，验证翻页闸门、正文高度/字号与关键韩国消防知识，输出每页截图。
    /// 批处理执行：-executeMethod FireSafety.EditorTools.Round52Probe.Run（不要 -nographics / -quit）
    /// </summary>
    public static class Round52Probe
    {
        const string ScenePath = "Assets/Scenes/FireSafetyOffice.unity";
        const string ShotDir = @"D:\43763\VR\summary\Logs\shots";
        const float HardTimeout = 120f;

        static readonly List<string> Log = new List<string>();
        static readonly List<string> Fails = new List<string>();
        static float _t0, _phaseT;
        static int _phase;
        static bool _entered;
        static Camera _camera;
        static Transform _cam;
        static StartScreen _start;
        static OnboardingScreen _ob;

        public static void Run()
        {
            Directory.CreateDirectory(ShotDir);
            Log.Clear(); Fails.Clear();
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            EditorApplication.EnterPlaymode();
        }

        static void Say(string s) { Debug.Log("[G52] " + s); Log.Add(s); }
        static void Fail(string s) { if (Fails.Contains(s)) return; Debug.LogError("[G52] × " + s); Log.Add("× " + s); Fails.Add(s); }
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
                Say("进入 Play（玩家眼高 1.62 米 / 1600×900）");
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
                    _ob = UnityEngine.Object.FindFirstObjectByType<OnboardingScreen>();
                    Check("场景有开始界面与操作教学", _start != null && _ob != null);
                    if (_ob == null) { Finish("缺教学组件"); return; }
                    if (_start != null) _start.SetVisible(false);

                    Check("操作教学共 6 页", _ob.PageCount == 6, "pages=" + _ob.PageCount);
                    Check("场景配置第 2/4 页各 9 秒",
                        _ob.minReadSeconds != null && _ob.minReadSeconds.Length == 6
                        && _ob.minReadSeconds[1] >= 9f && _ob.minReadSeconds[3] >= 9f);
                    Check("场景配置第 5/6 页各 12 秒",
                        _ob.minReadSeconds != null && _ob.minReadSeconds.Length == 6
                        && _ob.minReadSeconds[4] >= 12f && _ob.minReadSeconds[5] >= 12f);

                    // 为探针缩短等待，但保留真实闸门逻辑：2 秒内不许翻页。
                    _ob.minReadSeconds = new float[] { 2f, 2f, 2f, 2f, 2f, 2f };
                    _ob.pageSwitchCooldown = 0.75f;
                    _ob.Show();
                    Check("教学面板已打开且停在第 1 页", _ob.IsOpen && _ob.PageIndex == 0,
                        "page=" + _ob.PageIndex);
                    _ob.NextPage();
                    Check("刚打开时闸门生效：不能一闪跳到第 2 页", _ob.PageIndex == 0,
                        "page=" + _ob.PageIndex + " left=" + _ob.PageRemainingSeconds.ToString("F1"));
                    Next(1);
                    return;

                case 1:
                    if (Time.realtimeSinceStartup - _phaseT < 2.2f) return;
                    _ob.NextPage();
                    Check("等待本页阅读时间后，下一步只翻到第 2 页", _ob.PageIndex == 1,
                        "page=" + _ob.PageIndex);
                    _ob.NextPage();
                    Check("翻页后再次立点不会连跳到第 4 页（冷却生效）", _ob.PageIndex == 1,
                        "page=" + _ob.PageIndex);
                    Next(2);
                    return;

                case 2: ShowPageShot(0, "g52_tutorial_1.png"); return;
                case 3: ShowPageShot(1, "g52_tutorial_2.png"); return;
                case 4: ShowPageShot(2, "g52_tutorial_3.png"); return;
                case 5: ShowPageShot(3, "g52_tutorial_4.png"); return;
                case 6: ShowPageShot(4, "g52_tutorial_5.png"); return;
                case 7: ShowPageShot(5, "g52_tutorial_6.png"); return;

                case 8:
                    if (Time.realtimeSinceStartup - _phaseT < 0.2f) return;
                    _ob.Close();
                    Finish("完成");
                    return;
            }
        }

        static void ShowPageShot(int page, string shot)
        {
            if (Time.realtimeSinceStartup - _phaseT < 0.25f) return;
            _ob.ShowPageForProbe(page);
            Check("第 " + (page + 1) + " 页索引正确", _ob.PageIndex == page, "page=" + _ob.PageIndex);
            Check("第 " + (page + 1) + " 页正文可读（字号≥18）", _ob.PageBodyFontSize >= 18,
                "font=" + _ob.PageBodyFontSize);
            if (page == 4)
            {
                Check("第 5 页正文不溢出（preferred≤rect+2）",
                    _ob.PageBodyPreferredHeight <= _ob.PageBodyHeight + 2f,
                    "preferred=" + _ob.PageBodyPreferredHeight.ToString("F1")
                    + " rect=" + _ob.PageBodyHeight.ToString("F1"));
                Check("第 5 页含情形 1/2、A/B 双路线与右击开门",
                    _ob.pages[4].Contains("情形 1") && _ob.pages[4].Contains("情形 2")
                    && _ob.pages[4].Contains("A 黄色主线") && _ob.pages[4].Contains("B 青色备用线")
                    && _ob.pages[4].Contains("右击即开"));
            }
            if (page == 5)
            {
                Check("第 6 页正文不溢出（preferred≤rect+2）",
                    _ob.PageBodyPreferredHeight <= _ob.PageBodyHeight + 2f,
                    "preferred=" + _ob.PageBodyPreferredHeight.ToString("F1")
                    + " rect=" + _ob.PageBodyHeight.ToString("F1"));
                Check("第 6 页含韩国官方五步 / NFTC 101 / 소화기",
                    _ob.pages[5].Contains("주변 사람에게 알린다") && _ob.pages[5].Contains("NFTC 101")
                    && _ob.pages[5].Contains("소화기"));
            }
            ShotHere(shot);
            Next(3 + page);
        }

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
                File.WriteAllText(Path.Combine(ShotDir, "_round52.txt"),
                    string.Join("\n", Log.ToArray()) + "\n\nFAIL_COUNT=" + Fails.Count
                    + "\nPROBE_EXIT=" + (Fails.Count == 0 ? 0 : 1) + "\n");
            }
            catch (Exception e) { Debug.LogError("[G52] 报告写入失败：" + e.Message); }
            Debug.Log("[G52] " + tag + "，失败数=" + Fails.Count);
            EditorApplication.update -= Tick;
            EditorApplication.Exit(Fails.Count == 0 ? 0 : 1);
        }
    }
}
#endif
