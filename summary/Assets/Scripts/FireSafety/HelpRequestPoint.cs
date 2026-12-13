using UnityEngine;
using UnityEngine.UI;

namespace FireSafety
{
    /// <summary>
    /// 第 56 轮：通道受阻时的「请求支援 / 도움 요청」呼叫点。
    /// 对应教授第 1 部分实现范围表里标为「미구현 / 未实现」的「请求帮助」，
    /// 以及 Module 2 的「主路线不可用（可选）→ 判断安全替代路线或请求救援」。
    ///
    /// 交互方式与手动报警按钮一致：走到 1.8 米内注视牌面约 0.9 秒即触发，桌面与头显通用；
    /// 探针可以直接调用 <see cref="PressByScript"/>。
    ///
    /// 触发后把「已请求支援」记进 DrillFlowDirector 的行为日志与事后反馈，并给出韩国官方口径：
    ///   1) 不要原地等待救援，能走安全通道就先走；
    ///   2) 无法安全移动时，在受保护区域向 119 报告位置并请求救援。
    /// </summary>
    [DisallowMultipleComponent]
    public class HelpRequestPoint : MonoBehaviour
    {
        [Header("判定")]
        [Tooltip("玩家进入这个距离内才可能触发（米）")]
        public float engageDistance = 1.8f;
        [Tooltip("视线与牌面夹角小于该角度才算「看着牌」（度）")]
        public float lookAngle = 34f;
        [Tooltip("需要注视多久才触发（秒）")]
        public float dwellSeconds = 0.9f;
        [Tooltip("留空则用 Camera.main")]
        public Transform player;

        [Header("表现")]
        [Tooltip("牌面边框（含 Renderer），留空按名字 Border 兜底")]
        public Transform plate;
        [Tooltip("牌面上的文字，留空按 Text/Label 兜底")]
        public Text wallText;
        public Color idleColor = new Color(0.96f, 0.72f, 0.10f, 1f);
        public Color pressedColor = new Color(0.16f, 0.78f, 0.38f, 1f);

        /// <summary>是否已请求过支援（重复按不会重复记账）。</summary>
        public bool Triggered { get; private set; }
        /// <summary>注视进度 0~1，HUD 与探针可用。</summary>
        public float DwellProgress => Triggered ? 1f : Mathf.Clamp01(_dwell / Mathf.Max(0.01f, dwellSeconds));
        public float PlayerDistance { get; private set; } = float.PositiveInfinity;
        /// <summary>最近一次触发时提交给流程的说明。</summary>
        public string LastRequest { get; private set; } = "";

        Renderer _plateRenderer;
        float _dwell;
        float _dwellStart = -1f;

        void Awake()
        {
            if (plate == null)
            {
                var t = transform.Find("Border");
                if (t == null) t = transform.Find("Plate");
                if (t != null) plate = t;
            }
            if (wallText == null)
            {
                var t = transform.Find("Text/Label");
                if (t == null) t = transform.Find("Label");
                if (t != null) wallText = t.GetComponent<Text>();
            }
            if (plate != null) _plateRenderer = plate.GetComponent<Renderer>();
            PaintPlate(Triggered ? pressedColor : idleColor);
            RefreshLabel();
            DrillLocale.Changed -= RefreshLabel;
            DrillLocale.Changed += RefreshLabel;
        }

        void OnDestroy()
        {
            DrillLocale.Changed -= RefreshLabel;
        }

        /// <summary>按当前语言重写牌面文字；韩文字形较宽时自动缩小到牌面内。</summary>
        public void RefreshLabel()
        {
            if (wallText == null) return;
            wallText.font = UIFont.Resolve();
            if (wallText.font != null) wallText.material = wallText.font.material;
            wallText.fontSize = 46;
            wallText.resizeTextForBestFit = true;
            wallText.resizeTextMinSize = 18;
            wallText.resizeTextMaxSize = 46;
            wallText.lineSpacing = 0.94f;
            wallText.alignment = TextAnchor.MiddleCenter;
            wallText.horizontalOverflow = HorizontalWrapMode.Wrap;
            wallText.verticalOverflow = VerticalWrapMode.Overflow;
            wallText.color = Triggered ? Color.white : new Color(1f, 0.93f, 0.76f);
            wallText.text = Triggered
                ? DrillLocale.T("已请求支援\n沿另一条安全通道撤离", "HELP REQUESTED\nTAKE THE OTHER ROUTE", "지원 요청 완료\n다른 안전 통로로 대피")
                : DrillLocale.T("通道受阻 · 请求支援\n注视此牌 1 秒", "ROUTE BLOCKED\nLOOK HERE TO REQUEST HELP",
                    "통로 막힘 · 도움 요청\n이 표지를 1초간 보세요");
        }

        /// <summary>装配用：直接绑定牌面与文字（编辑器里只改引用，不在此加载运行时字体）。</summary>
        public void ConfigureVisual(Transform plateTransform, Text label)
        {
            plate = plateTransform;
            wallText = label;
            if (plate != null) _plateRenderer = plate.GetComponent<Renderer>();
            PaintPlate(Triggered ? pressedColor : idleColor);
            if (wallText != null && string.IsNullOrEmpty(wallText.text))
                wallText.text = DrillLocale.T("通道受阻 · 请求支援\n注视此牌 1 秒", "ROUTE BLOCKED\nLOOK HERE TO REQUEST HELP",
                    "통로 막힘 · 도움 요청\n이 표지를 1초간 보세요");
        }

        void Update()
        {
            if (Triggered) return;
            var cam = player != null ? player : (Camera.main != null ? Camera.main.transform : null);
            if (cam == null) return;

            Vector3 target = plate != null ? plate.position : transform.position + Vector3.up * 1.4f;
            PlayerDistance = Vector3.Distance(cam.position, target);

            bool looking = false;
            if (PlayerDistance <= engageDistance)
            {
                Vector3 dir = (target - cam.position).normalized;
                looking = Vector3.Angle(cam.forward, dir) <= lookAngle;
            }

            if (looking)
            {
                if (_dwellStart < 0f) _dwellStart = Time.realtimeSinceStartup;
                _dwell = Time.realtimeSinceStartup - _dwellStart;   // 真实时间，避免某些运行模式 deltaTime 为 0
            }
            else
            {
                _dwellStart = -1f;
                _dwell = 0f;
            }

            if (_dwell >= dwellSeconds) PressByScript();
        }

        /// <summary>触发请求支援（桌面注视 / 手柄射线 / 探针都走这里）。</summary>
        public void PressByScript()
        {
            if (Triggered) return;
            Triggered = true;

            var flow = DrillFlowDirector.Instance;
            if (flow == null) flow = FindObjectOfType<DrillFlowDirector>();
            LastRequest = flow != null
                ? flow.RequestHelp(transform.position)
                : DrillLocale.T("通道受阻，已向现场负责人请求支援", "Route blocked — help requested from the site lead",
                    "통로가 막혀 현장 책임자에게 지원을 요청했습니다");

            PaintPlate(pressedColor);
            RefreshLabel();

            var clip = Resources.Load<AudioClip>("Sounds/SFX/ui_click");
            if (clip != null && Application.isPlaying)
                AudioSource.PlayClipAtPoint(clip, transform.position, 0.6f);

            DrillToast.Show(DrillLocale.T(
                "已请求支援：不要原地等待 —— 能走安全通道就先撤离；无法移动时在受保护区域向 119 报告位置。",
                "Help requested: don't wait in place — evacuate by a safe route if you can; if you cannot move, call 119 from a protected area.",
                "지원 요청 완료: 제자리에서 기다리지 마세요. 안전 통로로 대피하고, 이동이 불가능하면 보호 구역에서 119에 위치를 신고하세요."),
                null, 4.5f);

            Debug.Log("[Help] 已触发请求支援：" + LastRequest);
        }

        /// <summary>重开演练用：恢复到未触发状态。</summary>
        public void ResetPoint()
        {
            Triggered = false;
            _dwell = 0f;
            _dwellStart = -1f;
            LastRequest = "";
            PaintPlate(idleColor);
            RefreshLabel();
        }

        void PaintPlate(Color color)
        {
            if (_plateRenderer == null) return;
            var mat = _plateRenderer.material;
            if (mat == null) return;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", color * 0.4f);
        }
    }
}