// 第 55 轮：纸张档案情景的双路线随机火情
//   两条通往东侧安全出口的路线：
//     路线 1「经门直达」：沿大厅东行 → 打开 door_b → 北侧通道 → 安全出口
//     路线 2「绕行通道」：沿大厅西侧开放通道北上 → 北侧办公区 → 安全出口
//   每次正式演练随机选一条路线起火，并按燃烧时间 / 面积 / 烟层高度判定「初起 / 已蔓延」。
//   初起 + 初期响应负责人：允许用干粉灭火器扑灭，随后沿起火路线继续撤离；
//   已蔓延、普通员工、或拒绝承担初期灭火：改走另一条畅通路线，出口解锁后迅速撤离。
//
// 第 57 轮：从「纸张专用」泛化为「情景路线表」——
//   电气（配电柜）与茶水间（小家电）各自也有一套两条真实路线，同样随机一条起火、同样判定与改道：
//     电气  ：路线 1「北廊直行」（配电柜 → 北侧通道 → 安全出口）
//             路线 2「中庭绕行」（配电柜 → 大厅中部通道 → 安全出口）
//     茶水间：路线 1「经门直达」（茶水间 → 南侧通道 → door_b → 安全出口）
//             路线 2「西侧绕行」（茶水间 → 南侧通道 → 西侧开口 → 大厅 → 安全出口）
//   每条路线自带火源 / 烟 / 灭火点 / 阻挡 / 锚点 / 状态牌 / 就近灭火器与灭火剂类型。
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace FireSafety
{
    [System.Serializable]
    public class RouteSet
    {
        [Tooltip("匹配 FireScenario.shortName，如「电气」「纸张」「茶水间」")]
        public string scenarioKey = "电气";
        [Tooltip("路线 1 的完整名称，如「路线 1「经门直达」」")]
        public string labelA = "路线 1「经门直达」";
        [Tooltip("路线 2 的完整名称")]
        public string labelB = "路线 2「绕行通道」";
        [Tooltip("状态牌短标题（不含状态行）")]
        public string headA = "路线 1 · 经门直达";
        public string headB = "路线 2 · 绕行通道";
        [Tooltip("第 59 轮：出口 B 备用走廊标题")]
        public string headC = "备用走廊 · 西线";
        public string headD = "备用走廊 · 中线";

        [Header("分叉点与两条路线的锚点（按行走顺序）")]
        public Transform splitPoint;
        public Transform[] routeAAnchors;
        public Transform[] routeBAnchors;

        [Header("两条路线的火源 / 烟 / 灭火点 / 实体阻挡（下标 0=A，1=B）")]
        public FireSource[] fires = new FireSource[2];
        public ParticleSystem[] smokes = new ParticleSystem[2];
        public ExtinguishPoint[] points = new ExtinguishPoint[2];
        public Collider[] blockers = new Collider[2];

        [Header("两块世界空间路线状态牌")]
        public Text signA;
        public Text signB;

        [Header("路线火用哪台灭火器 / 灭火剂 / 题库组")]
        public Extinguisher extinguisher;
        public Transform extinguisherHome;
        [Tooltip("留空则原地取用，不搬设备架")]
        public Transform extinguisherStand;
        public ExtinguisherKind extinguisherKind = ExtinguisherKind.PowderABC;
        public int quizSetIndex = 4;

        [Header("路线几何 / 知识口径")]
        [Tooltip("哪条路线要穿过 door_b（-1 = 都不穿）")]
        public int doorRouteIndex = -1;
        [Tooltip("路线火属于哪类火灾（写进提示）")]
        public string fireTip = "这是 A 类固体火灾，也是疏散通道上的障碍物";
        [Tooltip("韩国官方口径的一句话，进 HUD / 知识牌")]
        public string knowledgeTip = "";

        [Header("第 59 轮：出口 B 的两条备用走廊（通往南侧备用出口）")]
        public Transform[] routeCAnchors;
        public Transform[] routeDAnchors;
        public Text signC;
        public Text signD;
        [Tooltip("路线 1 / 2 通往哪个出口（0=东侧主出口，1=南侧备用出口）")]
        public int exitIndexA = 0;
        [Tooltip("路线 3 / 4（备用走廊）通往哪个出口")]
        public int exitIndexB = 1;
    }

    public class PaperRouteScenario : MonoBehaviour
    {
        public enum Route
        {
            Door = 0,       // 路线 1（历史名：经门直达）
            Bypass = 1      // 路线 2（历史名：绕行通道）
        }

        public enum FireStage
        {
            Incipient = 0,  // 火势初起：火焰未卷燃顶棚、烟层尚高、燃烧面积小
            Developed = 1   // 火势已蔓延：燃烧面积大、烟层压低，灭火器已无法安全压制
        }

        [Header("流程引用（留空自动查找）")]
        public DrillScenario scenario;
        public StageTwoFlow stageTwo;
        public GuidanceArrows arrows;
        public RoomDoor roomDoor;
        public ExitDoor exitDoor;
        public ExitHub hub;

        [Header("第 57 轮：三情景路线表（电气 / 纸张 / 茶水间）")]
        [Tooltip("按 scenarioKey 匹配当前情景；纸张也在这张表里，旧字段仅作兼容兜底")]
        public RouteSet[] routeSets = new RouteSet[0];

        [Header("纸张路线（第 55 轮旧字段，保留兼容）")]
        public Extinguisher routeExtinguisher;
        public Transform routeExtinguisherHome;
        public Transform routeExtinguisherStand;

        [Header("两条路线的火源 / 烟雾 / 灭火点位 / 实体阻挡")]
        [Tooltip("下标 0 = 路线 1 经门直达；下标 1 = 路线 2 绕行通道")]
        public FireSource[] routeFires = new FireSource[2];
        public ParticleSystem[] routeSmokes = new ParticleSystem[2];
        public ExtinguishPoint[] routePoints = new ExtinguishPoint[2];
        public Collider[] routeBlockers = new Collider[2];

        [Header("路线锚点（由装配脚本生成）")]
        public Transform splitPoint;
        public Transform[] doorRouteAnchors;
        public Transform[] bypassRouteAnchors;

        [Header("路线状态牌（世界空间文字）")]
        public Text doorSignText;
        public Text bypassSignText;

        [Header("火势判定参数")]
        [Tooltip("起火达到该时间即视为已蔓延")]
        public float developedAgeSeconds = 240f;
        [Tooltip("燃烧面积达到该值即视为已蔓延")]
        public float developedAreaM2 = 1.5f;
        [Tooltip("烟层高度低于该值即视为已蔓延")]
        public float developedSmokeHeight = 1.25f;
        public float incipientFireScale = 0.30f;
        public float developedFireScale = 0.55f;

        [Header("调试 / 自检")]
        [Tooltip("-1 = 每次随机；0/1 = 强制路线")]
        public int forcedRoute = -1;
        [Tooltip("-1 = 每次判定；0 = 强制初起；1 = 强制蔓延")]
        public int forcedStage = -1;
        public bool useLeadOverrideForTest = false;
        public bool leadOverrideForTest = false;
        public bool verboseLogs = true;

        public bool IsConfigured { get; private set; }
        public bool RouteFireStarted { get; private set; }
        public bool RouteFireCleared { get; private set; }
        public bool RedirectedToSafeRoute { get; private set; }
        public bool AttackAuthorized { get; private set; }
        public int BurningRouteIndex { get; private set; } = -1;
        public FireStage CurrentFireStage { get; private set; } = FireStage.Incipient;
        public float FireAgeSeconds { get; private set; }
        public float FireAreaM2 { get; private set; }
        public float SmokeLayerHeight { get; private set; }
        public string DecisionText { get; private set; } = "";
        public string AdviceText { get; private set; } = "";
        public string LastExtinguishBlockedHint { get; private set; } = "";

        /// <summary>当前情景名（「电气」「纸张」「茶水间」）。</summary>
        public string CurrentScenarioName
        {
            get
            {
                var sc = scenario != null ? scenario : DrillScenario.Instance;
                if (sc == null || sc.CurrentScenario == null) return "";
                return sc.CurrentScenario.shortName ?? "";
            }
        }

        /// <summary>当前情景是否走双路线随机火情（第 57 轮起三个情景都走）。</summary>
        public bool IsRouteScenario => FindSet() != null;

        /// <summary>兼容第 55 轮的接口：纸张情景是否走双路线。</summary>
        public bool IsPaperScenario => IsRouteScenario && CurrentScenarioName.Contains("纸张");

        public bool IsLead
        {
            get
            {
                if (useLeadOverrideForTest) return leadOverrideForTest;
                var flow = DrillFlowDirector.Instance;
                return flow != null && flow.RoleAllowsAttack;
            }
        }

        public int SafeRouteIndex => BurningRouteIndex < 0 ? -1 : 1 - BurningRouteIndex;
        public string BurningRouteLabel => BurningRouteIndex < 0 ? "" : RouteLabel(BurningRouteIndex);
        public string SafeRouteLabel => SafeRouteIndex < 0 ? "" : RouteLabel(SafeRouteIndex);
        public string FireStageLabel => CurrentFireStage == FireStage.Incipient ? "火势初起" : "火势已蔓延";
        public FireSource ActiveFire
        {
            get
            {
                var f = FireAt(BurningRouteIndex);
                return f;
            }
        }

        static int _lastRandomRoute = -1;

        void Awake()
        {
            Resolve();
            HideSigns();
        }

        void Resolve()
        {
            if (scenario == null) scenario = DrillScenario.Instance;
            if (scenario == null) scenario = FindObjectOfType<DrillScenario>();
            if (stageTwo == null) stageTwo = StageTwoFlow.Instance;
            if (stageTwo == null) stageTwo = FindObjectOfType<StageTwoFlow>();
            if (arrows == null) arrows = GuidanceArrows.Instance;
            if (arrows == null) arrows = FindObjectOfType<GuidanceArrows>();
            if (roomDoor == null) roomDoor = RoomDoor.Instance;
            if (roomDoor == null) roomDoor = FindObjectOfType<RoomDoor>();
            if (exitDoor == null) exitDoor = FindObjectOfType<ExitDoor>(true);
            if (hub == null) hub = FindObjectOfType<ExitHub>();
        }

        // ---------------- 路线表解析 ----------------

        /// <summary>按当前情景短名在 routeSets 里找配置；找不到时回落到第 55 轮的纸张旧字段。</summary>
        public RouteSet FindSet()
        {
            string name = CurrentScenarioName;
            if (string.IsNullOrEmpty(name)) return null;
            if (routeSets != null)
            {
                for (int i = 0; i < routeSets.Length; i++)
                {
                    var s = routeSets[i];
                    if (s == null || string.IsNullOrEmpty(s.scenarioKey)) continue;
                    if (name.Contains(s.scenarioKey)) return s;
                }
            }
            if (name.Contains("纸张") && HasLegacyPaperConfig) return BuildLegacyPaperSet();
            return null;
        }

        bool HasLegacyPaperConfig =>
            (routeFires != null && routeFires.Length >= 2 && routeFires[0] != null)
            || (routePoints != null && routePoints.Length >= 2 && routePoints[0] != null);

        RouteSet _legacy;

        RouteSet BuildLegacyPaperSet()
        {
            if (_legacy != null) return _legacy;
            _legacy = new RouteSet
            {
                scenarioKey = "纸张",
                labelA = "路线 1「经门直达」",
                labelB = "路线 2「绕行通道」",
                headA = "路线 1 · 经门直达",
                headB = "路线 2 · 绕行通道",
                splitPoint = splitPoint,
                routeAAnchors = doorRouteAnchors,
                routeBAnchors = bypassRouteAnchors,
                fires = routeFires,
                smokes = routeSmokes,
                points = routePoints,
                blockers = routeBlockers,
                signA = doorSignText,
                signB = bypassSignText,
                extinguisher = routeExtinguisher,
                extinguisherHome = routeExtinguisherHome,
                extinguisherStand = routeExtinguisherStand,
                extinguisherKind = ExtinguisherKind.PowderABC,
                quizSetIndex = 4,
                doorRouteIndex = (int)Route.Door,
                fireTip = "这是 A 类固体火灾，也是疏散通道上的障碍物",
                knowledgeTip = "初期灭火只对「火焰未及顶棚」的小火有效；通道、出口前不得堆物"
            };
            return _legacy;
        }

        FireSource FireAt(int i)
        {
            var s = FindSet();
            var arr = s != null ? s.fires : null;
            return arr != null && i >= 0 && i < arr.Length ? arr[i] : null;
        }

        ParticleSystem SmokeAt(int i)
        {
            var s = FindSet();
            var arr = s != null ? s.smokes : null;
            return arr != null && i >= 0 && i < arr.Length ? arr[i] : null;
        }

        ExtinguishPoint PointAt(int i)
        {
            var s = FindSet();
            var arr = s != null ? s.points : null;
            return arr != null && i >= 0 && i < arr.Length ? arr[i] : null;
        }

        Collider BlockerAt(int i)
        {
            var s = FindSet();
            var arr = s != null ? s.blockers : null;
            return arr != null && i >= 0 && i < arr.Length ? arr[i] : null;
        }

        Text SignAt(int i)
        {
            var s = FindSet();
            if (s == null) return null;
            switch (i)
            {
                case 0: return s.signA;
                case 1: return s.signB;
                case 2: return s.signC;
                default: return s.signD;
            }
        }

        /// <summary>第 59 轮：四条路线的锚点链（0/1 = 出口 A 走廊，2/3 = 出口 B 备用走廊）。</summary>
        Transform[] AnchorsAt(int i)
        {
            var s = FindSet();
            if (s == null) return null;
            switch (i)
            {
                case 0: return s.routeAAnchors;
                case 1: return s.routeBAnchors;
                case 2: return s.routeCAnchors;
                default: return s.routeDAnchors;
            }
        }

        /// <summary>路线 i 通往哪个出口（0=东侧，1=南侧）。第 60 轮：路线 1 → 出口 A，路线 2 → 出口 B。</summary>
        public int ExitIndexForRoute(int i)
        {
            var s = FindSet();
            if (s == null) return 0;
            if (i == 0) return s.exitIndexA;
            if (i == 1) return s.exitIndexB;
            return s.exitIndexB;
        }

        /// <summary>第 59 轮：当前引导指向的出口。</summary>
        public ExitDoor TargetExit { get; private set; }

        /// <summary>该路线是否要穿过 door_b。</summary>
        bool RouteUsesRoomDoor(int i)
        {
            var s = FindSet();
            return s != null && s.doorRouteIndex == i;
        }

        /// <summary>正式演练开始时调用。当前情景有路线表才选路/判定；其它情景只收掉路线火。</summary>
        public void PrepareForFormalRun()
        {
            Resolve();
            ResetRouteSet();
            if (!IsRouteScenario)
            {
                IsConfigured = false;
                return;
            }

            IsConfigured = true;
            RouteFireStarted = false;
            RouteFireCleared = false;
            RedirectedToSafeRoute = false;
            AttackAuthorized = false;

            int route;
            if (forcedRoute >= 0 && forcedRoute <= 1)
            {
                route = forcedRoute;
            }
            else
            {
                route = Random.Range(0, 2);
                if (route == _lastRandomRoute) route = 1 - route;
                _lastRandomRoute = route;
            }
            BurningRouteIndex = route;

            if (forcedStage == 0 || forcedStage == 1)
            {
                CurrentFireStage = forcedStage == 0 ? FireStage.Incipient : FireStage.Developed;
                SetCanonicalFireState(CurrentFireStage);
            }
            else
            {
                // 先随机一个“起火已持续多久”的真实火场年龄，再让系统按同一套阈值判定阶段。
                // 初起样本：35~150 s；已蔓延样本：270~450 s。两者不会落在判定灰区。
                bool early = Random.value < 0.5f;
                if (early)
                {
                    FireAgeSeconds = Random.Range(35f, 150f);
                    FireAreaM2 = Mathf.Lerp(0.25f, 0.72f, Mathf.InverseLerp(35f, 150f, FireAgeSeconds));
                    SmokeLayerHeight = Mathf.Lerp(2.05f, 1.72f, Mathf.InverseLerp(35f, 150f, FireAgeSeconds));
                }
                else
                {
                    FireAgeSeconds = Random.Range(270f, 450f);
                    FireAreaM2 = Mathf.Lerp(2.30f, 4.10f, Mathf.InverseLerp(270f, 450f, FireAgeSeconds));
                    SmokeLayerHeight = Mathf.Lerp(1.15f, 0.85f, Mathf.InverseLerp(270f, 450f, FireAgeSeconds));
                }
                CurrentFireStage = JudgeFireStage(FireAgeSeconds, FireAreaM2, SmokeLayerHeight);
            }

            DecisionText = string.Format(
                "系统判定：{0}起火 · {1}\n起火 {2:F0} s｜燃烧面积 {3:F2} ㎡｜烟层 {4:F2} m",
                RouteLabel(route), FireStageLabel, FireAgeSeconds, FireAreaM2, SmokeLayerHeight);

            UpdateSigns();
            if (verboseLogs)
                Debug.Log("[RouteFire] " + CurrentScenarioName + " 本次随机：" + RouteLabel(route) + " / " + FireStageLabel
                          + "（age=" + FireAgeSeconds.ToString("F0") + "s, area=" + FireAreaM2.ToString("F2")
                          + "㎡, smoke=" + SmokeLayerHeight.ToString("F2") + "m）");
        }

        void SetCanonicalFireState(FireStage stage)
        {
            if (stage == FireStage.Incipient)
            {
                FireAgeSeconds = 75f;
                FireAreaM2 = 0.55f;
                SmokeLayerHeight = 1.92f;
            }
            else
            {
                FireAgeSeconds = 330f;
                FireAreaM2 = 3.05f;
                SmokeLayerHeight = 1.03f;
            }
        }

        /// <summary>系统火势判定：任一条件越界即视为已蔓延。</summary>
        public FireStage JudgeFireStage(float ageSeconds, float areaM2, float smokeHeight)
        {
            if (ageSeconds >= developedAgeSeconds
                || areaM2 >= developedAreaM2
                || smokeHeight <= developedSmokeHeight)
                return FireStage.Developed;
            return FireStage.Incipient;
        }

        /// <summary>
        /// 第 2 阶段进入撤离路线时调用（三个情景同一入口）。
        /// evacuationOnly = true 表示玩家已经选择报警后直接撤离，不再允许折返灭火。
        /// </summary>
        public void BeginRoutePhase(bool evacuationOnly = false)
        {
            Resolve();
            if (!IsConfigured) PrepareForFormalRun();
            if (!IsRouteScenario || BurningRouteIndex < 0 || RouteFireStarted) return;

            RouteFireStarted = true;
            AttackAuthorized = !evacuationOnly && IsLead && CurrentFireStage == FireStage.Incipient;

            var fire = FireAt(BurningRouteIndex);
            var smoke = SmokeAt(BurningRouteIndex);
            var point = PointAt(BurningRouteIndex);
            var blocker = BlockerAt(BurningRouteIndex);
            var set = FindSet();

            if (fire != null)
            {
                fire.gameObject.SetActive(true);
                fire.onExtinguished.RemoveListener(OnRouteFireExtinguished);
                fire.onExtinguished.AddListener(OnRouteFireExtinguished);
                fire.onExtinguishBlocked.RemoveListener(OnRouteFireBlocked);
                fire.onExtinguishBlocked.AddListener(OnRouteFireBlocked);
                fire.lockHint = "路线火：对准火焰根部，左右扫射覆盖";
                fire.extinguishThreshold = CurrentFireStage == FireStage.Incipient ? 2.6f : 4.0f;
                fire.SetExtinguishLocked(!AttackAuthorized);
                ApplyFirePresentation(fire, CurrentFireStage);
                fire.IgniteNow();
            }

            if (smoke != null)
            {
                ApplySmokePresentation(smoke, CurrentFireStage);
                smoke.Clear();
                smoke.Play();
            }

            if (point != null)
            {
                point.gameObject.SetActive(true);
                point.fire = fire;
                point.radius = 0.48f;
                point.BuildRing();
            }

            if (blocker != null)
            {
                blocker.enabled = true;
            }

            MoveRouteExtinguisherToStand();
            UpdateSigns();

            if (AttackAuthorized)
            {
                if (arrows != null)
                {
                    arrows.showAlternateExitRoute = false;
                    Transform approach = point != null ? point.transform
                        : (set != null && set.extinguisher != null ? set.extinguisher.transform : fire.transform);
                    arrows.BeginTargetGuidance(approach);
                }
                // 第 60 轮：本次推荐出口解封，另一出口用火/烟/阻挡封堵
                ApplyExitGateForTarget(ExitForRoute(BurningRouteIndex));
                string kindName = set != null ? ExtinguisherKindInfo.Name(set.extinguisherKind) : "ABC 干粉";
                AdviceText = "你是初期响应负责人，且火势仍在初起：取就近的 " + kindName
                    + " 灭火器，站到青色圆环，灭火后沿 " + RouteLabel(BurningRouteIndex) + " 继续撤离。";
                ShowToast("【系统火情判定】" + DecisionText + "\n" + AdviceText, 8f);
                Hint(AdviceText);
                if (verboseLogs) Debug.Log("[RouteFire] 初起 + 负责人：允许灭火，等待扑灭后继续原路线。");
            }
            else
            {
                RedirectedToSafeRoute = true;
                if (fire != null) fire.SetExtinguishLocked(true);
                AdviceText = BuildRedirectAdvice(evacuationOnly);
                RedirectToSafeRoute(AdviceText, true);
                if (verboseLogs) Debug.Log("[RouteFire] 不满足初期灭火条件：改走 " + SafeRouteLabel + "。");
            }
        }

        string BuildRedirectAdvice(bool evacuationOnly)
        {
            if (CurrentFireStage == FireStage.Developed)
                return "火势已蔓延到顶棚/烟层压低，灭火器已无法安全压制：立即改走 " + SafeRouteLabel + " 迅速撤离，不折返取物。";
            if (!IsLead)
                return "你是普通员工，没有初期灭火职责：不要尝试灭火，立即改走 " + SafeRouteLabel + " 撤离并报 119。";
            if (evacuationOnly)
                return "你已选择报警后直接撤离，不再折返灭火：继续沿 " + SafeRouteLabel + " 迅速撤离。";
            return "当前不满足初期安全灭火条件：改走 " + SafeRouteLabel + " 迅速撤离。";
        }

        void RedirectToSafeRoute(string advice, bool danger)
        {
            int safe = SafeRouteIndex;
            if (safe < 0) return;

            if (RouteUsesRoomDoor(safe) && roomDoor != null) roomDoor.Open();
            UnlockExit("安全出口已解锁：沿 " + RouteLabel(safe) + " 到出口，右击门扇开门后撤到集合点");
            GuideAlongRoute(safe);
            // 第 60 轮：改道后的推荐出口解封，原受阻出口封堵
            ApplyExitGateForTarget(ExitForRoute(safe));

            var flow = DrillFlowDirector.Instance;
            if (flow != null)
                flow.BeginEvacuation("系统判定 " + BurningRouteLabel + " 受阻，改走" + RouteLabel(safe) + "：" + ShortReason(), danger, false);

            // 第 59 轮：若同一出口两条走廊都被火势压制，再提示南侧备用出口（备用走廊 C/D）。
            string backup = "";
            if (hub != null && hub.exitB != null)
                backup = "\n若 " + RouteLabel(safe) + " 前方也被烟火封住，请改走南侧备用出口（备用走廊）。";

            ShowToast("【系统火情判定】" + DecisionText + "\n" + advice + backup, 8f);
            Hint(advice);
        }

        string ShortReason()
        {
            if (CurrentFireStage == FireStage.Developed) return "火势已蔓延";
            if (!IsLead) return "普通员工无初期灭火权限";
            return "未选择初期灭火";
        }

        void OnRouteFireBlocked()
        {
            if (!RouteFireStarted || RouteFireCleared) return;
            LastExtinguishBlockedHint = AttackAuthorized
                ? "喷射未命中：站到青色圆环，对准火焰根部左右扫射"
                : "灭火无效：" + (CurrentFireStage == FireStage.Developed
                    ? "火势已蔓延，立即改走" + SafeRouteLabel
                    : "普通员工不得初期灭火，立即改走" + SafeRouteLabel);
            Hint(LastExtinguishBlockedHint);
        }

        void OnRouteFireExtinguished()
        {
            if (!RouteFireStarted || RouteFireCleared) return;
            RouteFireCleared = true;

            var fire = FireAt(BurningRouteIndex);
            if (fire != null)
            {
                fire.onExtinguished.RemoveListener(OnRouteFireExtinguished);
                fire.onExtinguishBlocked.RemoveListener(OnRouteFireBlocked);
            }
            var smoke = SmokeAt(BurningRouteIndex);
            if (smoke != null) smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var point = PointAt(BurningRouteIndex);
            if (point != null) point.gameObject.SetActive(false);
            var blocker = BlockerAt(BurningRouteIndex);
            if (blocker != null) blocker.enabled = false;

            // 火灭后沿“起火路线”继续走：穿门路线需要把 door_b 打开。
            if (RouteUsesRoomDoor(BurningRouteIndex) && roomDoor != null) roomDoor.Open();

            UnlockExit("火已扑灭：沿原起火路线 " + RouteLabel(BurningRouteIndex) + " 继续走到安全出口，右击门扇开门");
            GuideAlongRoute(BurningRouteIndex);
            ApplyExitGateForTarget(ExitForRoute(BurningRouteIndex));
            UpdateSigns();

            AdviceText = "路线火已扑灭，沿原路线 " + RouteLabel(BurningRouteIndex) + " 继续撤离；不要折返取物。";
            ShowToast("【路线已恢复】" + AdviceText, 7f);
            Hint(AdviceText);

            var flow = DrillFlowDirector.Instance;
            if (flow != null)
                flow.BeginEvacuation("初期灭火成功，沿原路线" + RouteLabel(BurningRouteIndex) + "继续撤离", false, false);

            if (verboseLogs) Debug.Log("[RouteFire] 路线火已灭，继续沿 " + RouteLabel(BurningRouteIndex) + " 撤离。");
        }

        void UnlockExit(string hint)
        {
            if (hub != null) hub.UnlockAll();
            if (stageTwo != null)
            {
                stageTwo.OpenExitForPaperRoute(hint);
                return;
            }
            if (exitDoor != null) exitDoor.UnlockSilently();
            Hint(hint);
        }

        void GuideAlongRoute(int routeIndex)
        {
            if (arrows == null) return;
            Vector3[] points = BuildRoutePoints(routeIndex);
            if (points == null || points.Length < 2) return;
            // 第 59 轮：箭头终点随路线所属出口切换（东侧主出口 / 南侧备用出口）
            if (TargetExit != null) arrows.exitTarget = TargetExit.transform;
            arrows.showAlternateExitRoute = false;
            arrows.BeginExitGuidance();
            arrows.SetForcedRoute(points);
        }

        Vector3[] BuildRoutePoints(int routeIndex)
        {
            var set = FindSet();
            var anchors = AnchorsAt(routeIndex);
            int extra = anchors != null ? anchors.Length : 0;
            var points = new Vector3[extra + 2];
            Vector3 start = set != null && set.splitPoint != null ? set.splitPoint.position : transform.position;
            start.y = 0.02f;
            points[0] = start;
            for (int i = 0; i < extra; i++)
            {
                if (anchors[i] == null) continue;
                Vector3 p = anchors[i].position;
                p.y = 0.02f;
                points[i + 1] = p;
            }
            ExitDoor target = ExitForRoute(routeIndex);
            TargetExit = target;
            Vector3 end = target != null ? target.transform.position
                : (exitDoor != null ? exitDoor.transform.position : new Vector3(5.25f, 0.02f, 1.02f));
            end.y = 0.02f;
            points[points.Length - 1] = end;
            return points;
        }

        /// <summary>按路线所属出口编号取出口门（优先 hub 登记的两个出口）。</summary>
        ExitDoor ExitForRoute(int routeIndex)
        {
            int idx = ExitIndexForRoute(routeIndex);
            if (hub != null)
            {
                var d = idx == 0 ? hub.exitA : hub.exitB;
                if (d != null) return d;
            }
            // 兜底：场景里同编号的第一个出口
            foreach (var d in ExitDoor.All)
                if (d != null && d.exitIndex == idx) return d;
            return exitDoor;
        }

        /// <summary>
        /// 第 60 轮：按本次推荐出口封堵/解封另一个出口。
        /// 推荐出口解除封堵；其余出口在门洞处生成火焰 + 烟雾 + 实体阻挡，玩家无法从这里通过。
        /// </summary>
        void ApplyExitGateForTarget(ExitDoor target)
        {
            foreach (var d in ExitDoor.All)
            {
                if (d == null) continue;
                var gate = d.GetComponent<ExitGate>();
                if (gate == null) continue;
                gate.SetBlocked(target != null && d != target);
            }
        }

        void ApplyFirePresentation(FireSource fire, FireStage stage)
        {
            if (fire == null) return;
            float scale = stage == FireStage.Incipient ? incipientFireScale : developedFireScale;
            fire.transform.localScale = Vector3.one * scale;

            Transform aim = fire.aimTarget;
            if (aim == null)
            {
                aim = fire.transform.Find("Aim");
                if (aim == null)
                {
                    var go = new GameObject("Aim");
                    aim = go.transform;
                    aim.SetParent(fire.transform, false);
                }
                fire.aimTarget = aim;
            }
            // 喷嘴约 1.2 m，火焰根部瞄准点抬到 0.85 m；父级有缩放，所以换算成局部高度。
            Vector3 lp = aim.localPosition;
            lp.y = 0.85f / Mathf.Max(0.01f, scale);
            aim.localPosition = lp;
            fire.flickerAmount = stage == FireStage.Incipient ? 0.28f : 0.55f;
        }

        void ApplySmokePresentation(ParticleSystem smoke, FireStage stage)
        {
            if (smoke == null) return;
            var main = smoke.main;
            main.startSize = stage == FireStage.Incipient
                ? new ParticleSystem.MinMaxCurve(0.55f, 0.90f)
                : new ParticleSystem.MinMaxCurve(1.10f, 1.75f);
            main.startSpeed = stage == FireStage.Incipient
                ? new ParticleSystem.MinMaxCurve(0.25f, 0.50f)
                : new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startColor = stage == FireStage.Incipient
                ? new Color(0.46f, 0.46f, 0.48f, 0.42f)
                : new Color(0.18f, 0.17f, 0.17f, 0.72f);
            var emission = smoke.emission;
            emission.rateOverTime = stage == FireStage.Incipient ? 9f : 38f;
        }

        void MoveRouteExtinguisherToStand()
        {
            var set = FindSet();
            if (set == null || set.extinguisher == null) return;
            var ext = set.extinguisher;

            var grab = ext.grab;
            if (grab != null && grab.IsHeld)
            {
                grab.ReleaseExternal();
                grab.ForceRelease();
            }
            var rb = ext.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.useGravity = false;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            var t = ext.transform;
            t.SetParent(null, true);
            if (set.extinguisherStand != null)
            {
                t.position = set.extinguisherStand.position;
                t.rotation = Quaternion.identity;
            }
            else if (set.extinguisherHome != null)
            {
                t.position = set.extinguisherHome.position;
                t.rotation = set.extinguisherHome.rotation;
            }
            ext.SetQuizSet(set.quizSetIndex, true);
            ext.SetKind(set.extinguisherKind, true);
            ext.gameObject.SetActive(true);
        }

        void ResetRouteSet()
        {
            var set = FindSet();
            for (int i = 0; i < 2; i++)
            {
                var fire = set != null ? FireAt(i) : null;
                if (fire != null)
                {
                    fire.onExtinguished.RemoveListener(OnRouteFireExtinguished);
                    fire.onExtinguishBlocked.RemoveListener(OnRouteFireBlocked);
                    fire.PrepareAsUnlit();
                    fire.SetExtinguishLocked(false);
                    fire.gameObject.SetActive(false);
                }
                var smoke = set != null ? SmokeAt(i) : null;
                if (smoke != null)
                {
                    smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
                var point = set != null ? PointAt(i) : null;
                if (point != null) point.gameObject.SetActive(false);
                var blocker = set != null ? BlockerAt(i) : null;
                if (blocker != null) blocker.enabled = false;
            }

            if (set != null && set.extinguisher != null && set.extinguisherHome != null)
            {
                var grab = set.extinguisher.grab;
                if (grab != null && grab.IsHeld)
                {
                    grab.ReleaseExternal();
                    grab.ForceRelease();
                }
                set.extinguisher.transform.SetParent(null, true);
                set.extinguisher.transform.position = set.extinguisherHome.position;
                set.extinguisher.transform.rotation = set.extinguisherHome.rotation;
            }

            if (arrows != null)
            {
                arrows.ClearForcedRoute();
                arrows.showAlternateExitRoute = true;
            }
            // 第 60 轮：复位时解除所有出口封堵
            ApplyExitGateForTarget(null);
            HideSigns();
            RouteFireStarted = false;
            RouteFireCleared = false;
            RedirectedToSafeRoute = false;
            AttackAuthorized = false;
            BurningRouteIndex = -1;
        }

        void HideSigns()
        {
            var set = FindSet();
            if (set != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    var sign = SignAt(i);
                    if (sign != null) sign.gameObject.SetActive(false);
                }
                return;
            }
            if (doorSignText != null) doorSignText.gameObject.SetActive(false);
            if (bypassSignText != null) bypassSignText.gameObject.SetActive(false);
        }

        void UpdateSigns()
        {
            var set = FindSet();
            if (set == null) return;
            for (int i = 0; i < 4; i++)
            {
                var sign = SignAt(i);
                if (sign == null) continue;
                sign.gameObject.SetActive(true);
                sign.text = SignText(i);
                sign.color = SignColor(i);
            }
        }

        string SignText(int routeIndex)
        {
            var set = FindSet();
            // 出口 B 的两条备用走廊：常态显示「畅通 · 备用线」
            if (routeIndex >= 2)
            {
                string headAlt = routeIndex == 2 ? set.headC : set.headD;
                return headAlt + "\n● 畅通 · 备用走廊 →";
            }
            string head = set == null ? "" : (routeIndex == (int)Route.Door ? set.headA : set.headB);
            if (!RouteFireStarted) return head;
            if (routeIndex == BurningRouteIndex)
            {
                if (RouteFireCleared) return head + "\n● 已扑灭 · 可通行";
                return head + "\n● 起火 · " + (CurrentFireStage == FireStage.Incipient ? "初起" : "已蔓延") + "\n禁止进入 · 请绕另一侧";
            }
            return head + "\n● 畅通 · 撤离此线 →";
        }

        Color SignColor(int routeIndex)
        {
            if (routeIndex >= 2) return new Color(0.30f, 0.82f, 0.55f);
            if (!RouteFireStarted) return routeIndex == (int)Route.Door
                ? new Color(1f, 0.80f, 0.24f)
                : new Color(0.28f, 0.86f, 0.96f);
            if (routeIndex == BurningRouteIndex)
                return RouteFireCleared ? new Color(0.35f, 1f, 0.55f) : new Color(1f, 0.26f, 0.18f);
            return new Color(0.35f, 1f, 0.55f);
        }

        string RouteLabel(int routeIndex)
        {
            var set = FindSet();
            if (set == null) return routeIndex == (int)Route.Door ? "路线 1" : "路线 2";
            return routeIndex == (int)Route.Door ? set.labelA : set.labelB;
        }

        void Hint(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (stageTwo != null && stageTwo.hud != null) stageTwo.hud.SetHint(text, true);
            else if (scenario != null && scenario.hud != null) scenario.hud.SetHint(text, true);
        }

        void ShowToast(string text, float seconds)
        {
            DrillToast.Show(text, null, seconds);
        }

        // ---------------- 自检 / 探针接口 ----------------

        public bool ConfigureForTest(int route, int stage, bool lead, bool evacuationOnly = false)
        {
            if (!IsRouteScenario) return false;
            forcedRoute = Mathf.Clamp(route, 0, 1);
            forcedStage = Mathf.Clamp(stage, 0, 1);
            useLeadOverrideForTest = true;
            leadOverrideForTest = lead;
            PrepareForFormalRun();
            BeginRoutePhase(evacuationOnly);
            return true;
        }

        public void ExtinguishActiveFireForTest()
        {
            var fire = ActiveFire;
            if (fire != null && !fire.IsExtinguished) fire.Extinguish();
        }

        public void ClearTestOverrides()
        {
            forcedRoute = -1;
            forcedStage = -1;
            useLeadOverrideForTest = false;
            leadOverrideForTest = false;
        }
    }
}