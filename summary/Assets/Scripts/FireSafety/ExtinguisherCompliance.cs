using UnityEngine;
using UnityEngine.UI;

namespace FireSafety
{
    /// <summary>
    /// 第 58 轮：소화기 배치 적합성（韩国 NFTC 101「소화기구 및 자동소화장치의 화재안전기술기준」）
    ///   · 2.1.1.4.2：建筑内任意部位到 1 台小型灭火器的**步行距离 ≤ 20 m**；
    ///   · 2.1.1.6：灭火器取用高度 **≤ 1.5 m**，且不得被堆物遮住。
    /// 这里把上述条文做成玩家随时能看到的实时读数：HUD 每 0.4 秒（或移动超过 0.3 m 时）
    /// 重算「到最近一台灭火器的步行距离」，超 20 m 立刻给红字提醒「不要折返取灭火器，先撤离」。
    ///
    /// 说明：步行距离用「水平直线距离 × detourFactor（1.25）」近似，属于仿真参数，
    /// 不是实测的绕行路径长度；本项目只做教学演示，不替代消防设计审核。
    /// </summary>
    [DisallowMultipleComponent]
    public class ExtinguisherCompliance : MonoBehaviour
    {
        public static ExtinguisherCompliance Instance { get; private set; }

        /// <summary>NFTC 101 2.1.1.4.2：小型灭火器步行距离上限（米）。</summary>
        public const float StandardWalkDistance = 20f;
        /// <summary>NFTC 101 2.1.1.6：灭火器取用高度上限（米）。</summary>
        public const float MountHeightLimit = 1.5f;

        [Header("口径（NFTC 101）")]
        public float standardWalkDistance = StandardWalkDistance;
        public float mountHeightLimit = MountHeightLimit;
        [Tooltip("直线距离 → 步行距离的修正系数（仿真参数：绕开桌椅与隔断的折线近似）")]
        public float detourFactor = 1.25f;
        [Tooltip("最小重算间隔（秒）")]
        public float refreshInterval = 0.4f;
        [Tooltip("玩家移动超过这个距离就立即重算（米）")]
        public float moveThreshold = 0.30f;

        [Header("HUD（跟随头部，压在生命值面板下方）")]
        public Transform head;
        public float distance = 0.78f;
        public float rightOffset = -0.40f;
        public float downOffset = -0.18f;   // 与生命值条（-0.30）上下排开，仍在视野内
        public float followSpeed = 10f;
        public float canvasScale = 0.00052f;

        /// <summary>到最近一台灭火器的步行距离（米，无灭火器时为 +∞）。</summary>
        public float NearestWalkDistance { get; private set; } = float.PositiveInfinity;
        public Extinguisher Nearest { get; private set; }
        /// <summary>是否满足 20 m 步行距离（NFTC 101）。</summary>
        public bool WithinStandard => NearestWalkDistance <= standardWalkDistance + 0.001f;
        public int RegisteredCount { get; private set; }
        public float MaxMountHeight { get; private set; }

        Canvas _canvas;
        Text _line1;
        Text _line2;
        Transform _head;
        float _timer;
        Vector3 _lastPos = new Vector3(9999f, 0f, 0f);
        Extinguisher[] _cache;

        // ---------------- 静态算法（自检可直接调用） ----------------

        /// <summary>水平直线距离 × 折线修正。太近（&lt;0.3 m）按 0.3 m 计，避免贴身显示 0.0 m。</summary>
        public static float WalkDistance(Vector3 from, Vector3 to, float detour)
        {
            float flat = new Vector2(from.x - to.x, from.z - to.z).magnitude;
            return Mathf.Max(0.3f, flat * Mathf.Max(1f, detour));
        }

        /// <summary>从给定灭火器里挑最近的一台（按步行距离）。</summary>
        public static Extinguisher NearestExtinguisher(Vector3 from, Extinguisher[] all, float detour, out float distance)
        {
            distance = float.PositiveInfinity;
            Extinguisher best = null;
            if (all == null) return null;
            for (int i = 0; i < all.Length; i++)
            {
                var e = all[i];
                if (e == null) continue;
                if (!e.gameObject.activeInHierarchy) continue;
                float d = WalkDistance(from, e.transform.position, detour);
                if (d < distance) { distance = d; best = e; }
            }
            return best;
        }

        /// <summary>
        /// 逐个关键点（出生点 / 三处起火点 / 出口 / 集合点）核对 20 m 步行距离。
        /// 返回 true 表示全部满足；worst 给出最差的那个距离。
        /// </summary>
        public bool Audit(Vector3[] keyPoints, out float worst, out string detail)
        {
            worst = 0f;
            detail = "";
            var all = RefreshRegistry();
            if (all == null || all.Length == 0) { detail = "no extinguishers"; return false; }
            if (keyPoints == null) { detail = "no key points"; return false; }

            bool ok = true;
            for (int i = 0; i < keyPoints.Length; i++)
            {
                float d;
                var e = NearestExtinguisher(keyPoints[i], all, detourFactor, out d);
                if (e == null) { ok = false; detail += "#" + i + "=none; "; continue; }
                if (d > worst) worst = d;
                if (d > standardWalkDistance) ok = false;
                detail += "#" + i + "=" + d.ToString("0.0") + "m(" + e.name + "); ";
            }
            return ok;
        }

        /// <summary>重新扫描场景里的灭火器（4 台，含被挪到大厅的备用瓶）。</summary>
        public Extinguisher[] RefreshRegistry()
        {
            _cache = UnityEngine.Object.FindObjectsByType<Extinguisher>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            RegisteredCount = _cache != null ? _cache.Length : 0;
            float top = 0f;
            if (_cache != null)
            {
                for (int i = 0; i < _cache.Length; i++)
                {
                    if (_cache[i] == null) continue;
                    if (_cache[i].transform.position.y > top) top = _cache[i].transform.position.y;
                }
            }
            MaxMountHeight = top;
            return _cache;
        }

        // ---------------- 运行时 ----------------

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            DrillLocale.Changed += OnLocaleChanged;
            BuildUI();
            RefreshRegistry();
        }

        void OnDestroy()
        {
            DrillLocale.Changed -= OnLocaleChanged;
            if (Instance == this) Instance = null;
            if (_canvas != null)
            {
                if (Application.isPlaying) Destroy(_canvas.gameObject);
                else DestroyImmediate(_canvas.gameObject);
            }
        }

        /// <summary>语言切换后重建合规提示文案。</summary>
        void OnLocaleChanged() => Recompute();

        void Start()
        {
            ResolveHead();
            Recompute();
        }

        void Update()
        {
            ResolveHead();
            if (_head == null) return;

            _timer += Time.deltaTime;
            bool moved = (_head.position - _lastPos).sqrMagnitude > moveThreshold * moveThreshold;
            if (_timer >= Mathf.Max(0.1f, refreshInterval) || moved)
            {
                _timer = 0f;
                _lastPos = _head.position;
                Recompute();
            }
        }

        void LateUpdate() => FollowHead();

        /// <summary>重算并刷新 HUD（自检 / 探针可直接调用）。</summary>
        public void Recompute()
        {
            Vector3 from = _head != null ? _head.position : transform.position;
            var all = _cache != null && _cache.Length > 0 ? _cache : RefreshRegistry();
            Nearest = NearestExtinguisher(from, all, detourFactor, out float d);
            NearestWalkDistance = Nearest != null ? d : float.PositiveInfinity;
            RefreshHud();
        }

        void ResolveHead()
        {
            if (head == null && Camera.main != null) head = Camera.main.transform;
            _head = head;
        }

        void FollowHead()
        {
            if (_canvas == null || _head == null) return;
            Vector3 target = _head.position + _head.forward * distance
                             + _head.right * rightOffset + _head.up * downOffset;
            float k = 1f - Mathf.Exp(-Mathf.Max(0.1f, followSpeed) * Time.deltaTime);
            _canvas.transform.position = Vector3.Lerp(_canvas.transform.position, target, k);
            // 与相机同姿态：面板在视野左下、玩家带俯仰时，世界竖直对齐会让面板在屏幕上歪 4–6°
            _canvas.transform.rotation = Quaternion.Slerp(_canvas.transform.rotation, _head.rotation, k);
        }

        void RefreshHud()
        {
            if (_line1 == null) return;

            bool has = Nearest != null && !float.IsInfinity(NearestWalkDistance);
            _line1.text = has
                ? DrillLocale.T("NFTC 101 · 最近灭火器 " + NearestWalkDistance.ToString("0.0") + " m ／ 基准 20 m",
                                "NFTC 101 · nearest extinguisher " + NearestWalkDistance.ToString("0.0") + " m ／ limit 20 m",
                                "NFTC 101 · 가장 가까운 소화기 " + NearestWalkDistance.ToString("0.0") + " m ／ 기준 20 m")
                : DrillLocale.T("NFTC 101 · 场景内没有可用灭火器", "NFTC 101 · no available extinguisher", "NFTC 101 · 사용 가능한 소화기 없음");
            _line1.color = !has ? new Color(1f, 0.55f, 0.35f)
                : (WithinStandard ? new Color(0.62f, 0.90f, 0.72f) : new Color(1f, 0.48f, 0.36f));

            if (_line2 == null) return;
            if (!has)
            {
                _line2.text = DrillLocale.T("不要返回火场取器材 · 立即撤离并拨打 119",
                                            "Do not return for gear · evacuate and call 119",
                                            "화장에 되돌아가 장비를 챙기지 마세요 · 즉시 대피하고 119 신고");
                _line2.color = new Color(1f, 0.55f, 0.35f);
            }
            else if (WithinStandard)
            {
                _line2.text = DrillLocale.T("取用高度 " + MaxMountHeight.ToString("0.00") + " m ≤ 1.5 m · 共 " + RegisteredCount + " 台",
                                            "Mount height " + MaxMountHeight.ToString("0.00") + " m ≤ 1.5 m · " + RegisteredCount + " units",
                                            "설치 높이 " + MaxMountHeight.ToString("0.00") + " m ≤ 1.5 m · 총 " + RegisteredCount + " 대");
                _line2.color = new Color(0.66f, 0.80f, 0.92f);
            }
            else
            {
                _line2.text = DrillLocale.T("已超出 20 m：不要折返取灭火器，先撤离",
                                            "Over 20 m: do not turn back for the extinguisher, evacuate first",
                                            "20 m 초과: 되돌아가 소화기를 챙기지 말고 먼저 대피");
                _line2.color = new Color(1f, 0.48f, 0.36f);
            }
        }

        /// <summary>打开教学/问答面板时隐藏，避免压在小面板上（口径与生命值 HUD 一致）。</summary>
        public void SetHudVisible(bool visible)
        {
            if (_canvas != null) _canvas.gameObject.SetActive(visible);
        }

        // ---------------- UI ----------------

        void BuildUI()
        {
            if (_canvas != null) return;
            var go = new GameObject("Canvas_ExtinguisherCompliance", typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(transform, false);
            _canvas = go.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            _canvas.sortingOrder = 305;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(700f, 84f);
            rt.localScale = Vector3.one * canvasScale;
            var group = go.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            var bg = new GameObject("BG", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(go.transform, false);
            var img = bg.GetComponent<Image>();
            img.color = new Color(0.03f, 0.06f, 0.09f, 0.72f);
            img.raycastTarget = false;
            var brt = bg.GetComponent<RectTransform>();
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;

            _line1 = MakeText(go.transform, "NFTC 101 · 最近灭火器 -- m ／ 基准 20 m", 22,
                new Color(0.62f, 0.90f, 0.72f), new Vector2(672f, 30f), new Vector2(14f, -8f));
            _line2 = MakeText(go.transform, "取用高度 ≤ 1.5 m · 通道畅通", 18,
                new Color(0.66f, 0.80f, 0.92f), new Vector2(672f, 26f), new Vector2(14f, -44f));
        }

        static Text MakeText(Transform parent, string content, int size, Color color,
            Vector2 sizeDelta, Vector2 anchoredPos)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.font = UIFont.Resolve();
            if (text.font != null) text.material = text.font.material;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = sizeDelta;
            rt.anchoredPosition = anchoredPos;
            return text;
        }
    }
}