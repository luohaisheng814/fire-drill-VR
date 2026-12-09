// 第 59 轮：路线牌 / 知识牌「可弹出提示框」。
//   世界空间立牌上只保留短标题与状态；玩家走近（默认 2.0 m）或调用 OpenNow()，
//   在相机正前方弹出一块面板，显示完整路线说明、火情口径与韩国官方知识要点；
//   走开超过 3.4 m 自动收起，也可点「关闭」。
//   多个立牌共用同一块面板（同一时刻只展开一个），避免场景里堆一堆世界空间画布。
using UnityEngine;
using UnityEngine.UI;

namespace FireSafety
{
    public class SignPopup : MonoBehaviour
    {
        [Header("弹窗文案")]
        [TextArea(1, 3)] public string title = "路线提示";
        [TextArea(3, 8)] public string body = "";

        [Header("触发距离（米）")]
        public float openDistance = 2.0f;
        public float closeDistance = 3.4f;
        [Tooltip("true = 走近自动弹出；false = 只能由交互（射线点击 / 探针）打开")]
        public bool autoOpen = true;

        public bool IsOpen { get; private set; }

        static SignPopup _active;
        static Canvas _canvas;
        static GameObject _panelRoot;
        static Text _titleText;
        static Text _bodyText;
        static Button _closeButton;

        void Update()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            float d = Vector3.Distance(cam.transform.position, transform.position);
            if (autoOpen && !IsOpen && d <= openDistance) OpenNow();
            else if (IsOpen && d > closeDistance) Close();
        }

        /// <summary>在相机正前方打开本立牌的提示框。</summary>
        public void OpenNow()
        {
            EnsurePanel();
            if (_active != null && _active != this) _active.Close();
            _active = this;
            IsOpen = true;
            _titleText.text = title;
            _bodyText.text = body;
            _panelRoot.transform.parent.gameObject.SetActive(true);
            _panelRoot.SetActive(true);
            PlaceInFrontOfCamera();
        }

        public void Close()
        {
            IsOpen = false;
            if (_active == this) _active = null;
            if (_panelRoot != null)
            {
                _panelRoot.SetActive(false);
                _panelRoot.transform.parent.gameObject.SetActive(false);
            }
        }

        void PlaceInFrontOfCamera()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 pos = cam.transform.position + cam.transform.forward * 1.15f + cam.transform.up * -0.05f;
            _canvas.transform.position = pos;
            _canvas.transform.rotation = Quaternion.LookRotation(pos - cam.transform.position, Vector3.up);
        }

        void OnDestroy()
        {
            if (_active == this) _active = null;
            if (Application.isPlaying) return;
            // 编辑模式下组件被删时不残留面板
            if (_canvas != null) DestroyImmediate(_canvas.gameObject);
        }

        // ---------------- 共用面板搭建 ----------------

        static void EnsurePanel()
        {
            if (_panelRoot != null) return;

            var go = new GameObject("Canvas_SignPopup");
            go.transform.SetParent(null, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            _canvas.sortingOrder = 260;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(1000, 640);
            rt.localScale = Vector3.one * 0.0009f;
            go.AddComponent<CanvasScaler>();
            go.AddComponent<GraphicRaycaster>();

            _panelRoot = new GameObject("PopupPanel", typeof(RectTransform), typeof(Image),
                typeof(VerticalLayoutGroup), typeof(CanvasGroup));
            _panelRoot.transform.SetParent(go.transform, false);
            var img = _panelRoot.GetComponent<Image>();
            img.color = new Color(0.05f, 0.07f, 0.12f, 0.96f);
            var layout = _panelRoot.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 14f;
            layout.padding = new RectOffset(30, 30, 26, 26);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            var prt = _panelRoot.GetComponent<RectTransform>();
            prt.sizeDelta = new Vector2(940, 580);
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.pivot = new Vector2(0.5f, 0.5f);

            _titleText = AddText(_panelRoot.transform, "", 40, new Color(1f, 0.85f, 0.2f), 64f);
            _bodyText = AddText(_panelRoot.transform, "", 28, Color.white, 380f);
            _bodyText.alignment = TextAnchor.UpperLeft;

            var closeRow = new GameObject("CloseRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            closeRow.transform.SetParent(_panelRoot.transform, false);
            var hl = closeRow.GetComponent<HorizontalLayoutGroup>();
            hl.childAlignment = TextAnchor.MiddleRight;
            hl.childControlWidth = true;
            hl.childControlHeight = false;
            var crt = closeRow.GetComponent<RectTransform>();
            crt.sizeDelta = new Vector2(880, 56f);
            var cle = closeRow.AddComponent<LayoutElement>();
            cle.preferredHeight = 56f;

            _closeButton = AddButton(closeRow.transform, "关闭", 26,
                new Color(0.52f, 0.20f, 0.20f, 1f), 56f, 120f);
            _closeButton.onClick.AddListener(() => { if (_active != null) _active.Close(); });
        }

        static Text AddText(Transform parent, string content, int size, Color color, float height)
        {
            var t = new GameObject("Text", typeof(RectTransform), typeof(Text));
            t.transform.SetParent(parent, false);
            var text = t.GetComponent<Text>();
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.font = UIFont.Resolve();
            if (text.font != null) text.material = text.font.material;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            var le = t.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            return text;
        }

        static Button AddButton(Transform parent, string label, int size, Color bg, float height, float width)
        {
            var b = new GameObject("Btn", typeof(RectTransform), typeof(Image), typeof(Button));
            b.transform.SetParent(parent, false);
            var img = b.GetComponent<Image>();
            img.color = bg;
            var btn = b.GetComponent<Button>();
            btn.targetGraphic = img;
            var le = b.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.preferredWidth = width;
            var brt = b.GetComponent<RectTransform>();
            brt.sizeDelta = new Vector2(width, height);

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(b.transform, false);
            var t = labelGo.GetComponent<Text>();
            t.text = label;
            t.fontSize = size;
            t.color = Color.white;
            t.font = UIFont.Resolve();
            if (t.font != null) t.material = t.font.material;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            return btn;
        }

        // 供自检/探针读取当前展开的立牌
        public static SignPopup Active => _active;
        public static bool PanelOpen => _active != null && _active.IsOpen;
    }
}
