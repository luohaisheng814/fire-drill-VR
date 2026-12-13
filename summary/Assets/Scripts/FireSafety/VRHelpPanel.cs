using UnityEngine;
using UnityEngine.UI;

namespace FireSafety
{
    /// <summary>
    /// 第 30 轮：头显里的「操作帮助 / 输入诊断」面板。
    /// Y 键（左手柄 secondary）或 F5 打开/关闭；面板贴在视线前 0.95 米、略低于视线中心。
    /// 面板里同时给出：当前模式、手柄识别状态、输入源、实时扳机/握把数值 —— 手柄没反应时，
    /// 玩家在头显里就能看出是哪一层断了（设备没识别 / 有设备但按键值不动 / 只是没指到目标）。
    /// </summary>
    public class VRHelpPanel : MonoBehaviour
    {
        [Header("摆放")]
        public Transform head;
        public float distance = 0.95f;
        public float verticalOffset = -0.12f;

        [Header("内容")]
        public bool startsOpen = false;

        Canvas _canvas;
        Text _title;
        Text _body;
        bool _visible;
        float _nextRefresh;

        public bool Visible => _visible;

        /// <summary>自检入口：读取帮助面板正文文本（已随当前语言刷新）。</summary>
        public string BodyTextForTest
        {
            get
            {
                Refresh();
                return _body != null ? _body.text : "";
            }
        }

        void Awake()
        {
            Build();
            SetVisible(startsOpen);
        }

        void Build()
        {
            var go = new GameObject("VRHelpPanelCanvas", typeof(RectTransform));
            go.transform.SetParent(transform, false);

            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            _canvas.sortingOrder = 350;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 8f;

            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(900f, 800f);
            rt.localScale = Vector3.one * 0.00078f;

            var bgGo = new GameObject("Bg", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(go.transform, false);
            var bg = bgGo.GetComponent<Image>();
            bg.color = new Color(0.03f, 0.05f, 0.08f, 1f);
            bg.raycastTarget = false;
            Stretch(bgGo.GetComponent<RectTransform>(), 0f);

            var titleGo = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleGo.transform.SetParent(go.transform, false);
            _title = titleGo.GetComponent<Text>();
            _title.font = UIFont.Resolve();
            if (_title.font != null) _title.material = _title.font.material;
            _title.fontSize = 38;
            _title.fontStyle = FontStyle.Bold;
            _title.color = new Color(1f, 0.86f, 0.35f, 1f);
            _title.alignment = TextAnchor.MiddleLeft;
            _title.horizontalOverflow = HorizontalWrapMode.Overflow;
            _title.raycastTarget = false;
            var trt = titleGo.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0f, 0.86f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.offsetMin = new Vector2(34f, 0f);
            trt.offsetMax = new Vector2(-34f, -8f);

            var bodyGo = new GameObject("Body", typeof(RectTransform), typeof(Text));
            bodyGo.transform.SetParent(go.transform, false);
            _body = bodyGo.GetComponent<Text>();
            _body.font = UIFont.Resolve();
            if (_body.font != null) _body.material = _body.font.material;
            _body.fontSize = 26;
            _body.color = new Color(0.92f, 0.95f, 1f, 1f);
            _body.alignment = TextAnchor.UpperLeft;
            _body.lineSpacing = 1.08f;
            _body.horizontalOverflow = HorizontalWrapMode.Wrap;
            _body.verticalOverflow = VerticalWrapMode.Overflow;
            _body.raycastTarget = false;
            var brt = bodyGo.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0f, 0f);
            brt.anchorMax = new Vector2(1f, 0.86f);
            brt.offsetMin = new Vector2(34f, 22f);
            brt.offsetMax = new Vector2(-34f, -4f);

            Refresh();
        }

        static void Stretch(RectTransform rt, float pad)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
        }

        public void Toggle()
        {
            SetVisible(!_visible);
        }

        public void SetVisible(bool visible)
        {
            _visible = visible;
            if (_canvas != null) _canvas.gameObject.SetActive(visible);
            if (visible) Refresh();
        }

        void LateUpdate()
        {
            if (!_visible) return;
            if (head == null && Camera.main != null) head = Camera.main.transform;
            if (head == null) return;

            Vector3 desired = head.position + head.forward * distance + head.up * verticalOffset;
            _canvas.transform.position = Vector3.Lerp(_canvas.transform.position, desired, Time.deltaTime * 8f);
            Vector3 look = _canvas.transform.position - head.position;
            if (look.sqrMagnitude > 0.0001f)
            {
                Quaternion rot = Quaternion.LookRotation(look.normalized, Vector3.up);
                _canvas.transform.rotation = Quaternion.Slerp(_canvas.transform.rotation, rot, Time.deltaTime * 8f);
            }

            if (Time.unscaledTime >= _nextRefresh)
            {
                _nextRefresh = Time.unscaledTime + 0.25f;
                Refresh();
            }
        }

        void Refresh()
        {
            if (_title == null || _body == null) return;

            string kind = RuntimeDeviceMode.HasInstance
                ? KindLabelLocal(RuntimeDeviceMode.Instance.deviceKind)
                : (VRDrillInput.DrillInputActive
                    ? DrillLocale.T("VR 头显", "VR headset", "VR 헤드셋")
                    : DrillLocale.T("桌面", "Desktop", "데스크톱"));
            string control = RuntimeDeviceMode.HasInstance
                ? ControlLabelLocal(RuntimeDeviceMode.Instance.controlMode)
                : (VRDrillInput.DrillInputActive
                    ? DrillLocale.T("手柄摇杆 / Grip+Trigger", "Controller stick / Grip+Trigger", "컨트롤러 스틱 / Grip+Trigger")
                    : DrillLocale.T("键盘鼠标", "Keyboard & mouse", "키보드 마우스"));

            _title.text = DrillLocale.T("操作帮助 · ", "Help · ", "도움말 · ") + kind;

            var snap = VRInputSource.Read(false);
            string guide = RuntimeDeviceMode.HasInstance ? RuntimeDeviceMode.Instance.Guidance : "";

            var sb = new System.Text.StringBuilder();
            sb.Append(DrillLocale.T("模式：", "Mode: ", "모드: ")).Append(kind).Append(" · ").Append(control).Append('\n');
            sb.Append(VRInputSource.Diagnostics()).Append('\n');
            if (!string.IsNullOrEmpty(guide)) sb.Append("⚠ ").Append(guide).Append('\n');
            if (snap.keyboardFallback)
                sb.Append(DrillLocale.T("⚠ 手柄没识别到，正在用键盘兜底\n",
                    "⚠ Controller not detected — keyboard fallback\n",
                    "⚠ 컨트롤러 미감지 — 키보드 보조\n"));

            sb.Append('\n');
            sb.Append(DrillLocale.T(
                "左摇杆     移动（沿头显朝向，推满小跑）\n"
                + "右摇杆     左右 45° 瞬转 / 按下原地重定位\n"
                + "Grip       抓取 / 放下灭火器\n"
                + "Trigger    拔销 → 压把 → 喷射\n"
                + "           空手：指电源箱断电 / 指门开门\n"
                + "A          开始 / 翻页 / 继续 / 选 A\n"
                + "B / X      问答选 B / 选 C\n"
                + "Y          开关本面板（F5 同效）\n"
                + "左摇杆按下 蹲下 / 站起\n",
                "Left stick  Move (follow headset; push fully to jog)\n"
                + "Right stick Snap turn 45° / press to recenter\n"
                + "Grip        Grab / put down extinguisher\n"
                + "Trigger     Pin → squeeze → spray\n"
                + "            Empty: point at breaker to cut power / at door to open\n"
                + "A           Start / page / continue / pick A\n"
                + "B / X       Quiz: pick B / pick C\n"
                + "Y           Toggle this panel (F5)\n"
                + "Left stick press  Crouch / stand up\n",
                "왼쪽 스틱  이동(헤드셋 방향, 밀면 달리기)\n"
                + "오른쪽 스틱  45° 회전 / 누르면 재정위치\n"
                + "Grip        소화기 잡기/내려놓기\n"
                + "Trigger     핀 → 압력 레버 → 분사\n"
                + "            빈손: 차단기 지목 전원 차단 / 문 지목 개방\n"
                + "A           시작/페이지/계속/A 선택\n"
                + "B / X       퀴즈 B/C 선택\n"
                + "Y           패널 열기/닫기(F5)\n"
                + "왼쪽 스틱 누르기  앉기/일어서기\n"));

            // 已经给出「为什么连不上 / 下一步做什么」时，不再重复底部的通用排查段，
            // 否则面板高度装不下、文字会顶到背景外面。
            if (string.IsNullOrEmpty(guide))
                sb.Append(DrillLocale.T(
                    "\n没反应就按顺序查：\n"
                    + "① 「设备」是否识别到左右手柄\n"
                    + "② 按 Trigger / Grip 看 T/G 数值是否跳动\n"
                    + "③ 数值会动但没反应 → 射线没指到目标",
                    "\nNo response, check in order:\n"
                    + "① Are both controllers detected?\n"
                    + "② Press Trigger/Grip — do T/G values move?\n"
                    + "③ Values move but no response → ray not on target",
                    "\n반응 없으면 순서대로 확인:\n"
                    + "① 양쪽 컨트롤러 감지 여부\n"
                    + "② Trigger/Grip 시 T/G 값 변동 여부\n"
                    + "③ 값은 움직이나 반응 없음 → 레이가 대상에 닿지 않음"));

            _body.text = sb.ToString();
        }

        static string KindLabelLocal(RuntimeDeviceMode.DeviceKind kind)
        {
            switch (kind)
            {
                case RuntimeDeviceMode.DeviceKind.Headset:
                    return DrillLocale.T("VR 头显", "VR headset", "VR 헤드셋");
                case RuntimeDeviceMode.DeviceKind.Simulator:
                    return DrillLocale.T("XR 模拟器", "XR simulator", "XR 시뮬레이터");
                default:
                    return DrillLocale.T("桌面模式", "Desktop", "데스크톱");
            }
        }

        static string ControlLabelLocal(RuntimeDeviceMode.ControlMode mode)
        {
            return mode == RuntimeDeviceMode.ControlMode.XRControllers
                ? DrillLocale.T("手柄摇杆 / Grip+Trigger", "Controller stick / Grip+Trigger", "컨트롤러 스틱 / Grip+Trigger")
                : DrillLocale.T("键盘鼠标 / WASD+鼠标", "Keyboard & mouse / WASD+mouse", "키보드 마우스 / WASD+마우스");
        }
    }
}
