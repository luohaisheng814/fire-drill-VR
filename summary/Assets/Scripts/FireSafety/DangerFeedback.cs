using UnityEngine;
using UnityEngine.UI;

namespace FireSafety
{
    /// <summary>
    /// 第 56 轮：分级危险反馈（危险等级 → 视觉 / 音频 / 布局三处同时变化）。
    /// 对应教授第 4 部分「未看到危险警告 → 按危险等级调整视觉、音频、布局」。
    ///
    /// 三级：
    ///   1 注意（黄）：进入烟气区域，或最近明火 ≤ 4 米 —— 低姿、湿毛巾、沿绿色出口标志走；
    ///   2 危险（橙）：已进入火源危险半径，或生命值 ≤ 60% —— 停止灭火，立即后撤到安全通道；
    ///   3 危急（红）：生命值 ≤ 30%（或 ≤ 3 点）—— 立即撤离到集合点并拨打 119，不返回火场。
    ///
    /// 视觉：屏幕四边描边 + 顶部横幅（危急时描边呼吸闪烁）；
    /// 音频：等级上升时播放对应频率的短提示音（660 / 880 / 1180 Hz），5 秒内不重复；
    /// 布局：横幅固定在视线正上方，血量条在左下，二者不重叠；等级越高横幅位置越靠上、字号越大。
    ///
    /// 这些阈值是演示用的仿真参数，不是真实的人体危险阈值；真实处置依现场消防计划与 119 指示。
    /// </summary>
    [DisallowMultipleComponent]
    public class DangerFeedback : MonoBehaviour
    {
        public enum Tier { Calm = 0, Caution = 1, Warning = 2, Critical = 3 }

        [Header("数据来源（留空自动查找）")]
        public PlayerVitals vitals;

        [Header("分级阈值（仿真参数）")]
        [Tooltip("最近明火小于该距离 → 注意（米）")]
        public float cautionFireDistance = 4.0f;
        [Tooltip("生命值比例低于该值 → 危险")]
        public float warningHpRatio = 0.60f;
        [Tooltip("生命值比例低于该值 → 危急")]
        public float criticalHpRatio = 0.30f;

        [Header("音频")]
        public bool soundEnabled = true;
        [Tooltip("同一等级提示音最短间隔（秒）")]
        public float soundCooldown = 5f;
        [Range(0f, 1f)] public float soundVolume = 0.35f;

        [Header("布局")]
        public float hudDistance = 0.34f;
        public float canvasScale = 0.00034f;

        /// <summary>当前危险等级。</summary>
        public Tier CurrentTier { get; private set; } = Tier.Calm;
        /// <summary>当前横幅文案（探针断言用）。</summary>
        public string CurrentMessage { get; private set; } = "";
        /// <summary>本次演练到达过的最高等级。</summary>
        public Tier HighestTier { get; private set; } = Tier.Calm;
        /// <summary>已播放的提示音次数（探针断言用）。</summary>
        public int CueCount { get; private set; }

        public string TierName
        {
            get
            {
                switch (CurrentTier)
                {
                    case Tier.Caution: return DrillLocale.T("注意", "Caution");
                    case Tier.Warning: return DrillLocale.T("危险", "Danger");
                    case Tier.Critical: return DrillLocale.T("危急", "Critical");
                    default: return DrillLocale.T("正常", "Normal");
                }
            }
        }

        Canvas _canvas;
        CanvasGroup _group;
        Image _edgeTop, _edgeBottom, _edgeLeft, _edgeRight, _bannerBg;
        Text _banner;
        AudioSource _source;
        AudioClip _cueCaution, _cueWarning, _cueCritical;
        Camera _cam;
        float _lastCueAt = -999f;

        void Awake()
        {
            if (vitals == null) vitals = FindObjectOfType<PlayerVitals>();
            DrillLocale.Changed += OnLocaleChanged;
            Build();
        }

        void OnDestroy()
        {
            DrillLocale.Changed -= OnLocaleChanged;
            if (_canvas != null)
            {
                if (Application.isPlaying) Destroy(_canvas.gameObject);
                else DestroyImmediate(_canvas.gameObject);
            }
        }

        /// <summary>语言切换后按当前等级重建横幅文案。</summary>
        void OnLocaleChanged() => Apply(CurrentTier);

        void Update()
        {
            Evaluate(Time.deltaTime);
        }

        /// <summary>按当前玩家状态刷新等级（每帧调用；探针可直接调）。</summary>
        public void Evaluate(float dt)
        {
            if (vitals == null) vitals = PlayerVitals.Instance;
            if (vitals == null) { Apply(Tier.Calm); return; }

            float hpRatio = vitals.maxHp > 0 ? (float)vitals.currentHp / vitals.maxHp : 0f;
            Tier tier = Tier.Calm;

            // 危急：生命值过低（仿真阈值）
            if (hpRatio <= Mathf.Max(0.01f, criticalHpRatio) || vitals.currentHp <= 3) tier = Tier.Critical;
            // 危险：已在火源危险半径内，或生命值已明显下降
            else if (vitals.NearFire || hpRatio <= Mathf.Max(0.01f, warningHpRatio)) tier = Tier.Warning;
            // 注意：烟气中，或明火就在附近
            else if (vitals.InSmoke || vitals.NearestFireDistance <= Mathf.Max(0.1f, cautionFireDistance)) tier = Tier.Caution;

            Apply(tier);
            if (tier > Tier.Calm) HighestTier = (Tier)Mathf.Max((int)HighestTier, (int)tier);
        }

        /// <summary>探针用：不做逐帧累计，只按给定状态求等级。</summary>
        public Tier EvaluateSignals(bool inSmoke, bool nearFire, float fireDistance, int hp, int maxHp)
        {
            float ratio = maxHp > 0 ? (float)hp / maxHp : 0f;
            Tier tier = Tier.Calm;
            if (ratio <= Mathf.Max(0.01f, criticalHpRatio) || hp <= 3) tier = Tier.Critical;
            else if (nearFire || ratio <= Mathf.Max(0.01f, warningHpRatio)) tier = Tier.Warning;
            else if (inSmoke || fireDistance <= Mathf.Max(0.1f, cautionFireDistance)) tier = Tier.Caution;
            Apply(tier);
            return tier;
        }

        /// <summary>重开演练用。</summary>
        public void ResetFeedback()
        {
            CurrentTier = Tier.Calm;
            HighestTier = Tier.Calm;
            CueCount = 0;
            _lastCueAt = -999f;
            Apply(Tier.Calm);
        }

        void Apply(Tier tier)
        {
            bool raised = tier > CurrentTier;
            CurrentTier = tier;

            Color edge = tier == Tier.Critical ? new Color(0.95f, 0.16f, 0.12f)
                       : tier == Tier.Warning ? new Color(1f, 0.52f, 0.12f)
                       : tier == Tier.Caution ? new Color(1f, 0.82f, 0.20f)
                       : new Color(0.30f, 0.55f, 0.70f);
            float edgeAlpha = tier == Tier.Critical ? 0.72f
                            : tier == Tier.Warning ? 0.48f
                            : tier == Tier.Caution ? 0.30f
                            : 0.10f;

            if (tier == Tier.Critical && Application.isPlaying)
            {
                // 危急：描边呼吸，提示“正在受伤”
                float pulse = 0.72f + 0.28f * (Mathf.Sin(Time.unscaledTime * 6f) * 0.5f + 0.5f);
                edgeAlpha *= pulse;
            }

            SetEdge(edge, edgeAlpha);

            CurrentMessage = MessageFor(tier);
            if (_banner != null)
            {
                _banner.text = CurrentMessage;
                _banner.fontSize = tier == Tier.Critical ? 40 : (tier == Tier.Warning ? 36 : 32);
                _banner.color = tier == Tier.Calm ? new Color(0.80f, 0.88f, 0.95f, 0.85f) : Color.white;
            }
            if (_bannerBg != null)
                _bannerBg.color = tier == Tier.Calm
                    ? new Color(0.04f, 0.07f, 0.10f, 0.55f)
                    : new Color(edge.r * 0.35f, edge.g * 0.25f, edge.b * 0.22f, 0.92f);

            if (raised && tier != Tier.Calm) PlayCue(tier);
        }

        string MessageFor(Tier tier)
        {
            switch (tier)
            {
                case Tier.Caution:
                    return DrillLocale.T("注意：有烟气扩散 → 低姿弯腰、湿毛巾捂住口鼻，沿绿色安全出口标志移动",
                                         "Caution: smoke spreading — stay low, cover your mouth, follow the green exits",
                                         "주의: 연기가 확산 중 → 저자세로 허리 숙이고 수건으로 코를 막고 녹색 비상구 표지 따라 이동");
                case Tier.Warning:
                    return DrillLocale.T("危险：已接近火源或体力下降 → 停止灭火，后撤到安全通道再判断",
                                         "Danger: close to the fire or losing stamina — stop the attack, back off to a safe route",
                                         "위험: 화원에 가깝거나 체력 저하 → 소화를 멈추고 안전 통로로 후퇴하여 판단");
                case Tier.Critical:
                    return DrillLocale.T("危急：立即撤离到集合点并拨打 119，不要返回火场",
                                         "Critical: evacuate to the assembly point and call 119 — do not re-enter",
                                         "위급: 즉시 집결지로 대피하고 119에 신고할 것, 화장에 되돌아오지 마세요");
                default:
                    return DrillLocale.T("状态正常：按现场消防计划行动", "Normal: follow the site fire plan",
                                         "정상: 현장 소방 계획에 따라 행동");
            }
        }

        void PlayCue(Tier tier)
        {
            if (!soundEnabled) return;
            if (Time.unscaledTime - _lastCueAt < Mathf.Max(0.5f, soundCooldown)) return;
            _lastCueAt = Time.unscaledTime;

            if (_source == null)
            {
                var go = new GameObject("DangerCueSource");
                go.transform.SetParent(transform, false);
                _source = go.AddComponent<AudioSource>();
                _source.playOnAwake = false;
                _source.spatialBlend = 0f;
            }
            AudioClip clip = tier == Tier.Critical ? _cueCritical : (tier == Tier.Warning ? _cueWarning : _cueCaution);
            if (clip != null) _source.PlayOneShot(clip, soundVolume);
            CueCount++;
        }

        /// <summary>生成短提示音：不同等级用不同频率，不依赖外部音频资源。</summary>
        static AudioClip MakeTone(string clipName, float frequency, float seconds)
        {
            int rate = 44100;
            int samples = Mathf.Max(1, Mathf.RoundToInt(rate * seconds));
            var data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / rate;
                float env = Mathf.Min(1f, t / 0.01f) * Mathf.Clamp01((seconds - t) / 0.05f);
                data[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * 0.5f * env;
            }
            var clip = AudioClip.Create(clipName, samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // ---------------- UI ----------------

        void Build()
        {
            if (_canvas != null) return;

            if (_cueCaution == null)
            {
                _cueCaution = MakeTone("danger_caution", 660f, 0.16f);
                _cueWarning = MakeTone("danger_warning", 880f, 0.18f);
                _cueCritical = MakeTone("danger_critical", 1180f, 0.22f);
            }

            var go = new GameObject("Canvas_DangerFeedback", typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(transform, false);
            _canvas = go.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            _canvas.sortingOrder = 318;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(1400f, 800f);
            rt.localScale = Vector3.one * canvasScale;
            _group = go.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;

            _edgeTop = MakeEdge(go.transform, "EdgeTop", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, 40f));
            _edgeBottom = MakeEdge(go.transform, "EdgeBottom", new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(0.5f, 0f), new Vector2(0f, 40f));
            _edgeLeft = MakeEdge(go.transform, "EdgeLeft", new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(0f, 0.5f), new Vector2(40f, 0f));
            _edgeRight = MakeEdge(go.transform, "EdgeRight", new Vector2(1f, 0f), new Vector2(1f, 1f),
                new Vector2(1f, 0.5f), new Vector2(40f, 0f));

            // 横幅固定在画面上方中央（不与左下角生命值条重叠）
            var banner = new GameObject("BannerBg", typeof(RectTransform), typeof(Image));
            banner.transform.SetParent(go.transform, false);
            _bannerBg = banner.GetComponent<Image>();
            _bannerBg.raycastTarget = false;
            var brt = banner.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.5f, 1f);
            brt.anchorMax = new Vector2(0.5f, 1f);
            brt.pivot = new Vector2(0.5f, 1f);
            brt.sizeDelta = new Vector2(1080f, 104f);
            brt.anchoredPosition = new Vector2(0f, -56f);

            var textGo = new GameObject("BannerText", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(banner.transform, false);
            _banner = textGo.GetComponent<Text>();
            _banner.font = UIFont.Resolve();
            if (_banner.font != null) _banner.material = _banner.font.material;
            _banner.fontSize = 32;
            _banner.alignment = TextAnchor.MiddleCenter;
            _banner.horizontalOverflow = HorizontalWrapMode.Wrap;
            _banner.verticalOverflow = VerticalWrapMode.Overflow;
            _banner.raycastTarget = false;
            var trt = textGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(22f, 8f);
            trt.offsetMax = new Vector2(-22f, -8f);

            Apply(Tier.Calm);
        }

        Image MakeEdge(Transform parent, string edgeName, Vector2 anchorMin, Vector2 anchorMax,
                       Vector2 pivot, Vector2 sizeDelta)
        {
            var go = new GameObject(edgeName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            img.color = new Color(0.3f, 0.55f, 0.7f, 0.1f);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.sizeDelta = sizeDelta;
            rt.anchoredPosition = Vector2.zero;
            return img;
        }

        void SetEdge(Color color, float alpha)
        {
            Color c = color;
            c.a = alpha;
            if (_edgeTop != null) _edgeTop.color = c;
            if (_edgeBottom != null) _edgeBottom.color = c;
            if (_edgeLeft != null) _edgeLeft.color = c;
            if (_edgeRight != null) _edgeRight.color = c;
        }

        /// <summary>
        /// 让画布立刻贴到当前相机前（LateUpdate 每帧调用；截图/编辑器预览也会主动调，
        /// 否则在同一帧里先移动相机再渲染，画布还停在上一帧的位置，截图里看不到横幅）。
        /// </summary>
        public void LayoutHudNow()
        {
            if (_canvas == null) return;
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            Vector3 pos = _cam.transform.position + _cam.transform.forward * hudDistance;
            _canvas.transform.position = pos;
            _canvas.transform.rotation = _cam.transform.rotation;

            // 按相机实际 FOV 换算：描边始终贴在画面四边（桌面 55° / 头显 ~90° 都成立）
            float half = Mathf.Tan(Mathf.Deg2Rad * Mathf.Max(20f, _cam.fieldOfView) * 0.5f);
            float heightMeters = 2f * hudDistance * half;
            float scale = heightMeters / 800f;
            if (scale <= 0f || float.IsNaN(scale)) scale = canvasScale;
            _canvas.transform.localScale = Vector3.one * scale;

            var crt = _canvas.GetComponent<RectTransform>();
            if (crt != null)
            {
                float w = 800f * Mathf.Max(1f, _cam.aspect);
                if (Mathf.Abs(crt.sizeDelta.x - w) > 0.5f) crt.sizeDelta = new Vector2(w, 800f);
            }
        }

        void LateUpdate()
        {
            LayoutHudNow();
        }
    }
}