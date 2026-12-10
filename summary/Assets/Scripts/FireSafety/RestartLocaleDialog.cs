using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FireSafety
{
    /// <summary>
    /// 第 73 轮：结算 / 结束面板上点「重新演练」后先弹出的语言确认弹窗。
    ///   · 维持现有语言：沿用 PlayerPrefs 里的语言，重载场景后直接进入演练模板（开始界面）；
    ///   · 重新选择语言：置位 <see cref="RestartFlow.ReopenLanguagePanel"/>，重载场景后回到最开始的语言选择面板。
    /// 世界空间画布，鼠标 / 手柄射线均可点按；纯代码生成，无需在场景里手工摆放。
    /// </summary>
    public class RestartLocaleDialog : MonoBehaviour
    {
        public static RestartLocaleDialog Instance { get; private set; }

        [Header("位置与比例")]
        public float distanceFromCamera = 1.15f;
        public float verticalOffset = -0.02f;
        public float canvasScale = 0.001f;
        public Vector2 panelSize = new Vector2(880f, 560f);

        [Header("文案")]
        public string titleCn = "重新演练 · 语言确认";
        public string titleEn = "RESTART DRILL · LANGUAGE";
        public string titleKo = "훈련 재시작 · 언어 확인";
        public string subCn = "本次演练沿用当前语言，还是重新选择界面语言？";
        public string subEn = "Keep the current language, or choose another?";
        public string subKo = "현재 언어를 유지하시겠어요, 언어를 다시 선택하시겠어요?";
        public string keepCn = "维持现有语言 · 直接开始";
        public string keepEn = "Keep current language · Start";
        public string keepKo = "현재 언어 유지 · 시작";
        public string reselectCn = "重新选择语言";
        public string reselectEn = "Choose another language";
        public string reselectKo = "언어 다시 선택";

        public bool IsOpen { get; private set; }
        public int ButtonCount => _buttons.Count;

        Canvas _canvas;
        Transform _panel;
        readonly List<Button> _buttons = new List<Button>();

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>外部（结算面板 / 结束页 / 右下角卡片）调起弹窗。</summary>
        public static void Open()
        {
            var inst = Instance != null ? Instance : FindObjectOfType<RestartLocaleDialog>();
            if (inst == null)
            {
                var go = new GameObject("RestartLocaleDialog");
                inst = go.AddComponent<RestartLocaleDialog>();
            }
            inst.Show();
        }

        public void Show()
        {
            IsOpen = true;
            if (_canvas == null) Build();
            else _canvas.gameObject.SetActive(true);
            Refresh();
            ForcePlace();
        }

        public void Hide()
        {
            IsOpen = false;
            if (_canvas != null) _canvas.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (IsOpen) ForcePlace();
        }

        /// <summary>探针用：把弹窗摆到相机正前方（世界空间面板换机位后会停在旧位置）。</summary>
        public void ForcePlace()
        {
            if (!IsOpen || _canvas == null) return;
            var cam = Camera.main;
            if (cam == null) cam = FindObjectOfType<Camera>();
            if (cam == null) return;
            if (!_canvas.gameObject.activeSelf) _canvas.gameObject.SetActive(true);
            _canvas.transform.position = cam.transform.position
                                        + cam.transform.forward * distanceFromCamera
                                        + Vector3.up * verticalOffset;
            _canvas.transform.rotation = cam.transform.rotation;
        }

        void Refresh()
        {
            // 标签在 Build 时按当前语言写死；语言变化后本弹窗通常随场景重载，这里不做动态重建。
        }

        void Build()
        {
            var go = new GameObject("RestartLocaleCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            _canvas = go.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            _canvas.sortingOrder = 500;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = panelSize;
            rt.localScale = new Vector3(canvasScale, canvasScale, canvasScale);

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            panel.transform.SetParent(go.transform, false);
            var img = panel.GetComponent<Image>();
            img.color = new Color(0.04f, 0.07f, 0.12f, 0.96f);
            img.raycastTarget = true;
            var layout = panel.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 18f;
            layout.padding = new RectOffset(40, 40, 36, 36);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var prt = panel.GetComponent<RectTransform>();
            prt.sizeDelta = panelSize;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.pivot = new Vector2(0.5f, 0.5f);
            prt.anchoredPosition = Vector2.zero;
            _panel = panel.transform;

            AddText(DrillLocale.T(titleCn, titleEn, titleKo), 48, new Color(1f, 0.85f, 0.28f), 86f);
            AddText(DrillLocale.T(subCn, subEn, subKo), 22, new Color(0.78f, 0.86f, 0.96f), 100f);

            AddOption(DrillLocale.T(keepCn, keepEn, keepKo),
                      new Color(0.12f, 0.55f, 0.30f, 1f), true);
            AddOption(DrillLocale.T(reselectCn, reselectEn, reselectKo),
                      new Color(0.20f, 0.34f, 0.62f, 1f), false);
        }

        void AddOption(string label, Color color, bool keepLanguage)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(_panel, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = true;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(panelSize.x - 80f, 100f);

            var textGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(go.transform, false);
            var t = textGo.GetComponent<Text>();
            t.text = label;
            t.font = UIFont.Resolve();
            if (t.font != null) t.material = t.font.material;
            t.fontSize = 30;
            t.fontStyle = FontStyle.Bold;
            t.color = Color.white;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            var trt = textGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            var feedback = go.AddComponent<ButtonFeedback>();
            feedback.Init(color);
            btn.onClick.AddListener(() =>
            {
                PlayClick();
                RestartFlow.RestartScene(keepLanguage);
            });
            _buttons.Add(btn);
        }

        void AddText(string content, int size, Color color, float height)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(_panel, false);
            var t = go.GetComponent<Text>();
            t.font = UIFont.Resolve();
            if (t.font != null) t.material = t.font.material;
            t.text = content;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(panelSize.x - 80f, height);
        }

        void PlayClick()
        {
            var clip = Resources.Load<AudioClip>("Sounds/SFX/ui_click");
            if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position, 0.7f);
        }
    }
}
