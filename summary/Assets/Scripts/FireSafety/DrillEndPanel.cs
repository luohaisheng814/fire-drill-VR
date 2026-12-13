using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FireSafety
{
    /// <summary>
    /// 第 42 轮：第 ⑦ 步的结束状态面板——「到达安全地点并报告」。
    /// 与 EndingScreen（倒计时到点 / 生命值耗尽的失败页）分开：
    /// 这里不会清掉场景里仍在燃烧的火（玩家可能是「不灭火直接疏散」），
    /// 只展示报告结论与行为回顾（警报、疏散判断、灭火操作、路线选择），供后续训练复盘。
    /// </summary>
    public class DrillEndPanel : MonoBehaviour
    {
        public static DrillEndPanel Instance { get; private set; }

        [Header("文案")]
        public string titleCn = "演练完成 · 到达安全地点并报告";
        public string titleEn = "DRILL COMPLETE · REPORTED AT ASSEMBLY";
        public string titleKo = "훈련 완료 · 집결지 보고";
        public string hintCn = "行为回顾（可用于后续训练）：";
        public string hintEn = "Behaviour review (for follow-up training):";
        public string hintKo = "행동 리뷰(후속 훈련용):";
        public string retryCn = "重新演练";
        public string retryEn = "RESTART";
        public string retryKo = "다시 훈련";
        public string closeCn = "留在集合点";
        public string closeEn = "STAY AT ASSEMBLY";
        public string closeKo = "집결지 대기";

        [Header("面板")]
        public float distanceFromCamera = 1.50f;
        public float verticalOffset = -0.05f;
        public float panelScale = 0.00095f;

        public bool IsOpen { get; private set; }
        public string LastRecord { get; private set; } = "";

        Canvas _canvas;
        Text _title, _body, _foot;
        Button _retryBtn, _closeBtn;

        // 第 91 轮：点「留在集合点」后，主面板收成右下角常驻小卡片（重演练入口），不再整页消失。
        Canvas _dockCanvas;
        Button _dockButton;
        Text _dockLabel;
        bool _minimized;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        public void Show(string record)
        {
            LastRecord = record ?? "";
            IsOpen = true;
            _minimized = false;
            if (_canvas == null) Build();
            else _canvas.gameObject.SetActive(true);
            if (_dockCanvas != null) _dockCanvas.gameObject.SetActive(false);
            Refresh();
            Debug.Log("[End] 结束面板已弹出（到达集合点并报告）");
        }

        public void Hide()
        {
            IsOpen = false;
            _minimized = false;
            if (_canvas != null) _canvas.gameObject.SetActive(false);
            if (_dockCanvas != null) _dockCanvas.gameObject.SetActive(false);
        }

        /// <summary>第 91 轮：点「留在集合点」——主面板收起，右下角常驻「重新演练」小卡片。</summary>
        public void Minimize()
        {
            IsOpen = false;
            _minimized = true;
            if (_canvas != null) _canvas.gameObject.SetActive(false);
            if (_dockCanvas == null) BuildDock();
            if (_dockCanvas != null) _dockCanvas.gameObject.SetActive(true);
            PlaceDock();
            Debug.Log("[End] 结束面板已收成右下角「重新演练」入口");
        }

        /// <summary>探针用：把面板摆到相机正前方（世界空间面板换机位后会停在旧位置）。</summary>
        public void ForcePlace()
        {
            if (_canvas == null) return;
            var cam = Camera.main;
            if (cam == null) return;
            _canvas.transform.position = cam.transform.position
                                        + cam.transform.forward * distanceFromCamera
                                        + Vector3.up * verticalOffset;
            _canvas.transform.rotation = cam.transform.rotation;
        }

        void LateUpdate()
        {
            if (IsOpen) { ForcePlace(); return; }
            if (_minimized) PlaceDock();
        }

        void Refresh()
        {
            if (_title != null) _title.text = DrillLocale.T(titleCn, titleEn, titleKo);
            if (_body != null) _body.text = LastRecord;
            if (_foot != null)
                _foot.text = DrillLocale.T(hintCn, hintEn, hintKo) + "\n"
                           + DrillLocale.T("本次已包含：绕行通道分支、通道受阻时请求支援、集合点报到与向负责人报告。3 m / 20° / 2.2 s / 20 点生命值为仿真参数，不是真实安全距离或人体危险阈值。",
                                           "Covered in this run: detour branch, help request when a route is blocked, assembly-point reporting. 3 m / 20° / 2.2 s / 20 HP are simulation parameters, not real safety distances or human danger thresholds.",
                                           "이번 훈련 포함: 우회 통로 분기, 통로 차단 시 지원 요청, 집결지 보고. 3 m / 20° / 2.2 s / 20 HP는 시뮬레이션 파라미터이며 실제 안전거리·인체 위험 임계값이 아닙니다.");
            SetButtonLabel(_retryBtn, DrillLocale.T(retryCn, retryEn, retryKo));
            SetButtonLabel(_closeBtn, DrillLocale.T(closeCn, closeEn, closeKo));
        }

        static void SetButtonLabel(Button b, string label)
        {
            if (b == null) return;
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.text = label;
        }

        void Build()
        {
            var go = new GameObject("DrillEndCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            _canvas = go.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            _canvas.sortingOrder = 460;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(1000, 940);
            rt.localScale = new Vector3(panelScale, panelScale, panelScale);

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(go.transform, false);
            var img = panel.GetComponent<Image>();
            img.color = new Color(0.03f, 0.07f, 0.06f, 0.995f);
            var prt = panel.GetComponent<RectTransform>();
            prt.sizeDelta = new Vector2(1000, 940);
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.anchoredPosition = Vector2.zero;

            _title = MakeText(panel.transform, "", 40, new Color(0.52f, 0.98f, 0.62f),
                              new Vector2(0, -20), new Vector2(930, 56));
            _body = MakeText(panel.transform, "", 24, new Color(0.93f, 0.96f, 1f),
                             new Vector2(0, -84), new Vector2(920, 430), TextAnchor.UpperLeft);
            // 报告 + 支援 + 事后反馈合起来会到 12 行以上，字号按内容自动缩，绝不允许压到页脚
            if (_body != null)
            {
                _body.resizeTextForBestFit = true;
                _body.resizeTextMinSize = 15;
                _body.resizeTextMaxSize = 24;
            }
            _foot = MakeText(panel.transform, "", 18, new Color(0.78f, 0.86f, 1f),
                             new Vector2(0, -524), new Vector2(920, 110), TextAnchor.UpperLeft);

            _retryBtn = MakeButton(panel.transform, "", new Vector2(-250, -652), new Vector2(430, 84),
                                   new Color(0.12f, 0.36f, 0.22f));
            _retryBtn.onClick.AddListener(() => RestartLocaleDialog.Open());

            _closeBtn = MakeButton(panel.transform, "", new Vector2(250, -652), new Vector2(430, 84),
                                   new Color(0.16f, 0.22f, 0.34f));
            _closeBtn.onClick.AddListener(Minimize);
        }

        /// <summary>右下角常驻小卡片：留在集合点后出现，点击重新演练并回到语言确认弹窗。</summary>
        void BuildDock()
        {
            var go = new GameObject("DrillEndDock", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            _dockCanvas = go.GetComponent<Canvas>();
            _dockCanvas.renderMode = RenderMode.WorldSpace;
            _dockCanvas.sortingOrder = 461;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(360, 110);
            rt.localScale = Vector3.one * panelScale;

            var b = new GameObject("Btn_RestartDock", typeof(RectTransform), typeof(Image), typeof(Button));
            b.transform.SetParent(go.transform, false);
            var img = b.GetComponent<Image>();
            img.color = new Color(0.10f, 0.46f, 0.30f, 0.96f);
            img.raycastTarget = true;
            _dockButton = b.GetComponent<Button>();
            _dockButton.targetGraphic = img;
            _dockButton.onClick.AddListener(() => RestartLocaleDialog.Open());
            var brt = b.GetComponent<RectTransform>();
            brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f);
            brt.pivot = new Vector2(0.5f, 0.5f);
            brt.sizeDelta = new Vector2(340, 92);

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(b.transform, false);
            _dockLabel = labelGo.GetComponent<Text>();
            _dockLabel.text = DrillLocale.T("重新演练\n选择情景", "RESTART\nChoose scenario", "재훈련\n상황 선택");
            _dockLabel.fontSize = 25;
            _dockLabel.color = Color.white;
            _dockLabel.font = UIFont.Resolve();
            if (_dockLabel.font != null) _dockLabel.material = _dockLabel.font.material;
            _dockLabel.alignment = TextAnchor.MiddleCenter;
            _dockLabel.raycastTarget = false;
            var lrt = labelGo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(8f, 4f);
            lrt.offsetMax = new Vector2(-8f, -4f);

            b.AddComponent<ButtonFeedback>().Init(img.color);
            go.SetActive(false);
        }

        /// <summary>把右下角小卡片放到相机前下方偏右，转头也保持在视野右下角。</summary>
        void PlaceDock()
        {
            var cam = Camera.main;
            Transform c = cam != null ? cam.transform : transform;
            Vector3 pos = c.position + c.forward * 0.82f + c.right * 0.28f + c.up * -0.19f;
            _dockCanvas.transform.position = pos;
            _dockCanvas.transform.rotation = Quaternion.LookRotation(pos - c.position, c.up);
        }

        Text MakeText(Transform parent, string content, int size, Color color,
                      Vector2 anchored, Vector2 sizeDelta,
                      TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = UIFont.Resolve();
            if (t.font != null) t.material = t.font.material;
            t.text = content;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.lineSpacing = 1.2f;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = sizeDelta;
            rt.anchoredPosition = anchored;
            return t;
        }

        Button MakeButton(Transform parent, string label, Vector2 anchored, Vector2 sizeDelta, Color bg)
        {
            var go = new GameObject("Btn", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = bg;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = sizeDelta;
            rt.anchoredPosition = anchored;

            var textGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(go.transform, false);
            var t = textGo.GetComponent<Text>();
            t.font = UIFont.Resolve();
            if (t.font != null) t.material = t.font.material;
            t.text = label;
            t.fontSize = 26;
            t.color = Color.white;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            var trt = textGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            return btn;
        }
    }
}
