// 第 55 轮：纸张档案情景的双路线随机火情
//   两条通往东侧安全出口的路线：
//     路线 1「经门直达」：沿大厅东行 → 打开 door_b → 北侧通道 → 安全出口
//     路线 2「绕行通道」：沿大厅西侧开放通道北上 → 北侧办公区 → 安全出口
//   每次正式演练随机选一条路线起火，并按燃烧时间 / 面积 / 烟层高度判定「初起 / 已蔓延」。
//   初起 + 初期响应负责人：允许用干粉灭火器扑灭，随后沿起火路线继续撤离；
//   已蔓延、普通员工、或拒绝承担初期灭火：改走另一条畅通路线，出口解锁后迅速撤离。
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace FireSafety
{
    public class PaperRouteScenario : MonoBehaviour
    {
        public enum Route
        {
            Door = 0,       // 路线 1：经门直达
            Bypass = 1      // 路线 2：绕行通道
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

        [Header("路线专用灭火器（复用 04 号干粉瓶，演练结束后归位）")]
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

        public bool IsPaperScenario
        {
            get
            {
                var sc = scenario != null ? scenario : DrillScenario.Instance;
                if (sc == null || sc.CurrentScenario == null) return false;
                string n = sc.CurrentScenario.shortName;
                return !string.IsNullOrEmpty(n) && n.Contains("纸张");
            }
        }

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
        public FireSource ActiveFire => BurningRouteIndex >= 0 && routeFires != null && BurningRouteIndex < routeFires.Length
            ? routeFires[BurningRouteIndex] : null;

        static int _lastRandomRoute = -1;

        readonly List<UnityAction> _noop = new List<UnityAction>();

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
        }

        /// <summary>正式演练开始时调用。纸张情景才选路/判定；其它情景只收掉路线火。</summary>
        public void PrepareForFormalRun()
        {
            Resolve();
            ResetRouteSet();
            if (!IsPaperScenario)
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
                Debug.Log("[PaperRoute] 本次随机：" + RouteLabel(route) + " / " + FireStageLabel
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
        /// 第 2 阶段进入纸张区路线时调用。
        /// evacuationOnly = true 表示玩家已经选择报警后直接撤离，不再允许折返灭火。
        /// </summary>
        public void BeginRoutePhase(bool evacuationOnly = false)
        {
            Resolve();
            if (!IsConfigured) PrepareForFormalRun();
            if (!IsPaperScenario || BurningRouteIndex < 0 || RouteFireStarted) return;

            RouteFireStarted = true;
            AttackAuthorized = !evacuationOnly && IsLead && CurrentFireStage == FireStage.Incipient;

            var fire = routeFires[BurningRouteIndex];
            var smoke = routeSmokes[BurningRouteIndex];
            var point = routePoints[BurningRouteIndex];
            var blocker = routeBlockers[BurningRouteIndex];

            if (fire != null)
            {
                fire.gameObject.SetActive(true);
                fire.onExtinguished.RemoveListener(OnRouteFireExtinguished);
                fire.onExtinguished.AddListener(OnRouteFireExtinguished);
                fire.onExtinguishBlocked.RemoveListener(OnRouteFireBlocked);
                fire.onExtinguishBlocked.AddListener(OnRouteFireBlocked);
                fire.lockHint = "纸张路线火：对准火焰根部，左右扫射覆盖";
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
                        : (routeExtinguisher != null ? routeExtinguisher.transform : fire.transform);
                    arrows.BeginTargetGuidance(approach);
                }
                AdviceText = "你是初期响应负责人，且火势仍在初起：取路线设备柜的 ABC 干粉灭火器，站到青色圆环，灭火后沿 " + RouteLabel(BurningRouteIndex) + " 继续撤离。";
                ShowToast("【系统火情判定】" + DecisionText + "\n" + AdviceText, 8f);
                Hint(AdviceText);
                if (verboseLogs) Debug.Log("[PaperRoute] 初起 + 负责人：允许灭火，等待干粉扑灭后继续原路线。");
            }
            else
            {
                RedirectedToSafeRoute = true;
                if (fire != null) fire.SetExtinguishLocked(true);
                AdviceText = BuildRedirectAdvice(evacuationOnly);
                RedirectToSafeRoute(AdviceText, true);
                if (verboseLogs) Debug.Log("[PaperRoute] 不满足初期灭火条件：改走 " + SafeRouteLabel + "。");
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

            if (safe == (int)Route.Door && roomDoor != null) roomDoor.Open();
            UnlockExit("安全出口已解锁：沿 " + RouteLabel(safe) + " 到出口，右击门扇开门后撤到集合点");
            GuideAlongRoute(safe);

            var flow = DrillFlowDirector.Instance;
            if (flow != null)
                flow.BeginEvacuation("系统判定改走" + RouteLabel(safe) + "：" + ShortReason(), danger, false);

            ShowToast("【系统火情判定】" + DecisionText + "\n" + advice, 8f);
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

            var fire = routeFires[BurningRouteIndex];
            if (fire != null)
            {
                fire.onExtinguished.RemoveListener(OnRouteFireExtinguished);
                fire.onExtinguishBlocked.RemoveListener(OnRouteFireBlocked);
            }
            var smoke = routeSmokes[BurningRouteIndex];
            if (smoke != null) smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var point = routePoints[BurningRouteIndex];
            if (point != null) point.gameObject.SetActive(false);
            var blocker = routeBlockers[BurningRouteIndex];
            if (blocker != null) blocker.enabled = false;

            // 火灭后沿“起火路线”继续走：路线 1 打开 room door；路线 2 本来就是开放通道。
            if (BurningRouteIndex == (int)Route.Door && roomDoor != null) roomDoor.Open();

            UnlockExit("火已扑灭：沿原起火路线 " + RouteLabel(BurningRouteIndex) + " 继续走到安全出口，右击门扇开门");
            GuideAlongRoute(BurningRouteIndex);
            UpdateSigns();

            AdviceText = "路线火已扑灭，沿原路线 " + RouteLabel(BurningRouteIndex) + " 继续撤离；不要折返取物。";
            ShowToast("【路线已恢复】" + AdviceText, 7f);
            Hint(AdviceText);

            var flow = DrillFlowDirector.Instance;
            if (flow != null)
                flow.BeginEvacuation("初期灭火成功，沿原路线" + RouteLabel(BurningRouteIndex) + "继续撤离", false, false);

            if (verboseLogs) Debug.Log("[PaperRoute] 路线火已灭，继续沿 " + RouteLabel(BurningRouteIndex) + " 撤离。");
        }

        void UnlockExit(string hint)
        {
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
            arrows.showAlternateExitRoute = false;
            arrows.BeginExitGuidance();
            arrows.SetForcedRoute(points);
        }

        Vector3[] BuildRoutePoints(int routeIndex)
        {
            var anchors = routeIndex == (int)Route.Door ? doorRouteAnchors : bypassRouteAnchors;
            int extra = anchors != null ? anchors.Length : 0;
            var points = new Vector3[extra + 2];
            Vector3 start = splitPoint != null ? splitPoint.position : transform.position;
            start.y = 0.02f;
            points[0] = start;
            for (int i = 0; i < extra; i++)
            {
                if (anchors[i] == null) continue;
                Vector3 p = anchors[i].position;
                p.y = 0.02f;
                points[i + 1] = p;
            }
            Vector3 end = exitDoor != null ? exitDoor.transform.position : new Vector3(5.25f, 0.02f, 1.02f);
            end.y = 0.02f;
            points[points.Length - 1] = end;
            return points;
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
            if (routeExtinguisher == null || routeExtinguisherStand == null) return;
            var grab = routeExtinguisher.grab;
            if (grab != null && grab.IsHeld)
            {
                grab.ReleaseExternal();
                grab.ForceRelease();
            }
            var rb = routeExtinguisher.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.useGravity = false;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            var t = routeExtinguisher.transform;
            t.SetParent(null, true);
            t.position = routeExtinguisherStand.position;
            t.rotation = Quaternion.identity;
            routeExtinguisher.SetQuizSet(4, true);
            routeExtinguisher.SetKind(ExtinguisherKind.PowderABC, true);
            routeExtinguisher.gameObject.SetActive(true);
        }

        void ResetRouteSet()
        {
            for (int i = 0; i < 2; i++)
            {
                var fire = routeFires != null && i < routeFires.Length ? routeFires[i] : null;
                if (fire != null)
                {
                    fire.onExtinguished.RemoveListener(OnRouteFireExtinguished);
                    fire.onExtinguishBlocked.RemoveListener(OnRouteFireBlocked);
                    fire.PrepareAsUnlit();
                    fire.SetExtinguishLocked(false);
                    fire.gameObject.SetActive(false);
                }
                var smoke = routeSmokes != null && i < routeSmokes.Length ? routeSmokes[i] : null;
                if (smoke != null)
                {
                    smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
                var point = routePoints != null && i < routePoints.Length ? routePoints[i] : null;
                if (point != null) point.gameObject.SetActive(false);
                var blocker = routeBlockers != null && i < routeBlockers.Length ? routeBlockers[i] : null;
                if (blocker != null) blocker.enabled = false;
            }

            if (routeExtinguisher != null && routeExtinguisherHome != null)
            {
                var grab = routeExtinguisher.grab;
                if (grab != null && grab.IsHeld)
                {
                    grab.ReleaseExternal();
                    grab.ForceRelease();
                }
                routeExtinguisher.transform.SetParent(null, true);
                routeExtinguisher.transform.position = routeExtinguisherHome.position;
                routeExtinguisher.transform.rotation = routeExtinguisherHome.rotation;
            }

            if (arrows != null)
            {
                arrows.ClearForcedRoute();
                arrows.showAlternateExitRoute = true;
            }
            HideSigns();
            RouteFireStarted = false;
            RouteFireCleared = false;
            RedirectedToSafeRoute = false;
            AttackAuthorized = false;
            BurningRouteIndex = -1;
        }

        void HideSigns()
        {
            if (doorSignText != null) doorSignText.gameObject.SetActive(false);
            if (bypassSignText != null) bypassSignText.gameObject.SetActive(false);
        }

        void UpdateSigns()
        {
            if (doorSignText != null) doorSignText.gameObject.SetActive(true);
            if (bypassSignText != null) bypassSignText.gameObject.SetActive(true);

            if (doorSignText != null)
            {
                doorSignText.text = SignText((int)Route.Door);
                doorSignText.color = SignColor((int)Route.Door);
            }
            if (bypassSignText != null)
            {
                bypassSignText.text = SignText((int)Route.Bypass);
                bypassSignText.color = SignColor((int)Route.Bypass);
            }
        }

        string SignText(int routeIndex)
        {
            string head = routeIndex == (int)Route.Door ? "路线 1 · 经门直达" : "路线 2 · 绕行通道";
            if (!RouteFireStarted) return head;
            if (routeIndex == BurningRouteIndex)
            {
                if (RouteFireCleared) return head + "\n● 已扑灭 · 可通行";
                return head + "\n● 起火 · " + (CurrentFireStage == FireStage.Incipient ? "初起" : "已蔓延") + "\n禁止进入";
            }
            return head + "\n● 畅通 · 撤离此线 →";
        }

        Color SignColor(int routeIndex)
        {
            if (!RouteFireStarted) return routeIndex == (int)Route.Door
                ? new Color(1f, 0.80f, 0.24f)
                : new Color(0.28f, 0.86f, 0.96f);
            if (routeIndex == BurningRouteIndex)
                return RouteFireCleared ? new Color(0.35f, 1f, 0.55f) : new Color(1f, 0.26f, 0.18f);
            return new Color(0.35f, 1f, 0.55f);
        }

        string RouteLabel(int routeIndex)
        {
            return routeIndex == (int)Route.Door ? "路线 1「经门直达」" : "路线 2「绕行通道」";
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
            if (!IsPaperScenario) return false;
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
