using UnityEngine;

namespace FireSafety
{
    /// <summary>
    /// 第 35 轮：灭火器交互教练。
    /// 在玩家「点击灭火器 / 拿起灭火器靠近火源 / 喷了一阵没灭」时，给出具体原因：
    /// 太远、太近、喷流偏了、被家具挡住、火还带电未断电、保险销没拔……
    /// 文案同时推给玩家视角提示条和桌面 HUD。
    /// </summary>
    [RequireComponent(typeof(Extinguisher))]
    public class ExtinguisherCoach : MonoBehaviour
    {
        [Header("拾取")]
        [Tooltip("鼠标/射线可以拿取的最远距离（米）")]
        public float pickupRange = 2.2f;
        [Tooltip("离瓶身过近、别说“太远”的阈值（米）")]
        public float pickupTooClose = 0.15f;

        [Header("喷射距离判定")]
        [Tooltip("小于该距离算“太近”，热浪会灼伤")]
        public float safeMinDistance = 1.2f;
        [Tooltip("大于有效射程算“太远”；实际射程仍以 Extinguisher.sprayRange 为准")]
        public float goodMaxDistance = 3.0f;
        [Tooltip("检查遮挡")]
        public bool checkOcclusion = true;

        [Header("节奏")]
        [Tooltip("同一句话最短重复间隔（秒）")]
        public float repeatInterval = 2.6f;
        [Tooltip("进入射程内巡视频率（秒）")]
        public float evaluateInterval = 0.35f;

        public enum FireBand
        {
            None, NoFire, TooFar, TooClose, Misaligned, Blocked, Locked, Good, Extinguished
        }

        public FireBand Band { get; private set; } = FireBand.None;
        public float LastDistance { get; private set; }
        public FireSource LastFire { get; private set; }
        /// <summary>问答面板打开时临时静音：避免距离提示条盖住题目，或与面板里的距离行重复。</summary>
        public bool HintsSuppressed { get; set; }

        /// <summary>第 56 轮：四步进度指引（步骤 n/4 · 现在做什么 ｜ 已遗漏什么），探针与自检可读。</summary>
        public string StepGuidance { get; private set; } = "";
        /// <summary>第 56 轮：当前处于第几步（1 拿起 → 2 拔销 → 3 对准 → 4 喷射）。</summary>
        public int CurrentStep { get; private set; } = 1;

        Extinguisher _ext;
        Camera _cam;
        float _nextEvaluate;
        string _lastKey;
        float _nextAllowed;
        bool _goodReported;
        bool _extinguishedReported;
        FireSource _sprayFire;
        float _sprayStartedAt;
        float _sprayStartProgress;

        void Awake()
        {
            _ext = GetComponent<Extinguisher>();
            if (_ext.grab != null) _ext.grab.GrabRejected += OnGrabRejected;
        }

        void OnDestroy()
        {
            if (_ext != null && _ext.grab != null) _ext.grab.GrabRejected -= OnGrabRejected;
        }

        void Update()
        {
            if (_ext == null || _ext.grab == null || !_ext.grab.IsHeld) { ResetState(); return; }
            if (Time.unscaledTime < _nextEvaluate) return;
            _nextEvaluate = Time.unscaledTime + evaluateInterval;

            if (_ext.IsSpraying && _sprayFire == null)
            {
                _sprayFire = NearestBurningFire(out _);
                _sprayStartedAt = Time.unscaledTime;
                _sprayStartProgress = _sprayFire != null ? _sprayFire.progress01 : 0f;
            }
            if (!_ext.IsSpraying) _sprayFire = null;

            FireBand band = Evaluate(out string message, out float distance, out FireSource fire);
            Band = band;
            LastDistance = distance;
            LastFire = fire;
            UpdateGuidance(band);

            if (band == FireBand.NoFire || band == FireBand.None) return;

            // 只在「进入新状态」或超过重复间隔时提示，避免每 0.35 秒刷屏
            string key = band + "|" + Mathf.RoundToInt(distance * 10f);
            if (key == _lastKey && Time.unscaledTime < _nextAllowed) return;
            _lastKey = key;
            _nextAllowed = Time.unscaledTime + repeatInterval;

            Show(message);
        }

        void ResetState()
        {
            Band = FireBand.None;
            _lastKey = null;
            _goodReported = false;
            _extinguishedReported = false;
            _sprayFire = null;
            StepGuidance = "";
            CurrentStep = 1;
        }

        /// <summary>给探针/自检调用的即时评估，不依赖 Update 节奏。</summary>
        public FireBand EvaluateNow(out string message, out float distance)
        {
            var band = Evaluate(out message, out distance, out _);
            Band = band;
            LastDistance = distance;
            UpdateGuidance(band);
            return band;
        }

        /// <summary>
        /// 第 56 轮：把「反复弄错操作顺序」变成结构化指引 —— 步骤 n/4 · 现在做什么 ｜ 已遗漏什么。
        /// 四步与韩国 119 / OSHA 的 PASS 顺序一致：拿起 → 拔销 → 对准根部 → 压把喷射。
        /// </summary>
        void UpdateGuidance(FireBand band)
        {
            bool held = _ext != null && _ext.grab != null && _ext.grab.IsHeld;
            bool pin = _ext != null && _ext.PinPulled;
            bool spraying = _ext != null && _ext.IsSpraying;
            bool aimOk = band == FireBand.Good || band == FireBand.Extinguished || spraying;
            bool progOk = spraying && _sprayFire != null && _sprayFire.progress01 > 0.03f;

            int done = 0;
            if (held) done++;
            if (pin) done++;
            if (aimOk) done++;
            if (progOk) done++;
            CurrentStep = Mathf.Clamp(done + 1, 1, 4);

            string nowCn, nowEn, nowKo;
            switch (CurrentStep)
            {
                case 1:
                    nowCn = "走到灭火器 2.2 米内，右键 / 扳机把它拿起来";
                    nowEn = "walk within 2.2 m and grab the extinguisher";
                    nowKo = "2.2 m 이내로 이동해 소화기를 집으세요";
                    break;
                case 2:
                    nowCn = "拔掉保险销：左手捏住销环向外拉";
                    nowEn = "pull the safety pin (grip the ring and pull)";
                    nowKo = "안전핀을 뽑으세요(고리를 잡고 당김)";
                    break;
                case 3:
                    nowCn = "喷嘴对准火焰根部，站在 1.6~2.2 米处";
                    nowEn = "aim the nozzle at the base of the fire, stand 1.6–2.2 m away";
                    nowKo = "노즐을 불꽃 뿌리에 맞추고 1.6~2.2 m 거리 유지";
                    break;
                default:
                    nowCn = "压下手柄连续喷射 2~3 秒，左右扫射覆盖火焰根部";
                    nowEn = "hold the lever and sweep the base for 2–3 s";
                    nowKo = "손잡이를 눌러 2~3초 분사하며 뿌리를 좌우로 쓸기";
                    break;
            }

            string missCn = "", missEn = "", missKo = "";
            if (!held && CurrentStep > 1) { missCn += "拿起灭火器；"; missEn += "pick up; "; missKo += "소화기 들기; "; }
            if (!pin && CurrentStep > 2) { missCn += "拔保险销；"; missEn += "pull pin; "; missKo += "안전핀 뽑기; "; }
            if (!aimOk && CurrentStep > 3) { missCn += "对准火焰根部；"; missEn += "aim at the base; "; missKo += "뿌리 조준; "; }
            if (missCn.Length == 0) { missCn = "无（按顺序继续）"; missEn = "none"; missKo = "없음(순서대로 진행)"; }

            StepGuidance = DrillLocale.T(
                "步骤 " + CurrentStep + "/4 · 现在：" + nowCn + " ｜ 已遗漏：" + missCn,
                "Step " + CurrentStep + "/4 — now: " + nowEn + " | missing: " + missEn,
                "단계 " + CurrentStep + "/4 · 지금: " + nowKo + " | 누락: " + missKo);
        }

        FireBand Evaluate(out string message, out float distance, out FireSource fire)
        {
            message = "";
            distance = 0f;
            fire = NearestBurningFire(out distance);

            if (fire == null)
            {
                bool anyExtinguished = _ext != null && _lastFireWasBurning;
                if (anyExtinguished && !_extinguishedReported)
                {
                    _extinguishedReported = true;
                    message = DrillLocale.T("火已经扑灭了，放下灭火器撤离即可。", "Fire is out. Put the extinguisher down and evacuate.");
                    return FireBand.Extinguished;
                }
                message = DrillLocale.T("附近没有明火：先把灭火器拿到起火点旁。", "No fire nearby. Bring the extinguisher to the fire.");
                return FireBand.NoFire;
            }

            _lastFireWasBurning = true;
            _extinguishedReported = false;

            if (fire.extinguishLocked)
            {
                message = DrillLocale.T(
                    "火还带电，喷了也不会灭：" + fire.lockHint,
                    "The fire is still energized — spraying won't work. Cut the power first.");
                return FireBand.Locked;
            }

            if (!_ext.nozzle)
            {
                message = DrillLocale.T("灭火器没有喷嘴引用，无法判定喷射方向。", "The extinguisher has no nozzle reference.");
                return FireBand.Misaligned;
            }

            Vector3 origin = _ext.nozzle.position;
            Vector3 toFire = fire.AimPoint - origin;
            distance = toFire.magnitude;
            if (distance > _ext.sprayRange)
            {
                message = DrillLocale.T(
                    "距离火源 " + distance.ToString("F1") + " 米，太远了（有效射程 " + _ext.sprayRange.ToString("F1") + " 米）→ 再走近一步。",
                    "Too far: " + distance.ToString("F1") + " m to the fire (effective range " + _ext.sprayRange.ToString("F1") + " m). Step closer.");
                return FireBand.TooFar;
            }

            if (distance < safeMinDistance)
            {
                message = DrillLocale.T(
                    "距离火源 " + distance.ToString("F1") + " 米，太近了 → 后退到约 1.6~2.2 米，避免热浪灼伤。",
                    "Too close: " + distance.ToString("F1") + " m. Back off to about 1.6–2.2 m.");
                return FireBand.TooClose;
            }

            if (checkOcclusion)
            {
                Vector3 dir = toFire.normalized;
                if (Physics.Raycast(origin, dir, out var hit, distance, _ext.blockingMask, QueryTriggerInteraction.Ignore))
                {
                    bool isFire = hit.transform == fire.transform || hit.transform.IsChildOf(fire.transform)
                                  || hit.transform == _ext.transform || hit.transform.IsChildOf(_ext.transform);
                    if (!isFire)
                    {
                        message = DrillLocale.T(
                            "喷流被「" + hit.collider.name + "」挡住了（距喷嘴 " + hit.distance.ToString("F1") + " 米）→ 换个角度。",
                            "Spray is blocked by \"" + hit.collider.name + "\" (" + hit.distance.ToString("F1") + " m). Move to a clear line.");
                        return FireBand.Blocked;
                    }
                }
            }

            float angle = Vector3.Angle(_ext.nozzle.forward, toFire);
            if (angle > _ext.sprayAngle)
            {
                message = DrillLocale.T(
                    "喷流偏了 " + Mathf.RoundToInt(angle) + "°（有效喷锥 ±" + Mathf.RoundToInt(_ext.sprayAngle) + "°）→ 把喷嘴对准火焰根部。",
                    "Spray is off by " + Mathf.RoundToInt(angle) + "° (cone ±" + Mathf.RoundToInt(_ext.sprayAngle) + "°). Aim at the base of the flame.");
                return FireBand.Misaligned;
            }

            // 已经喷了 1 秒但火没掉血：不是距离问题，就是锁定/灭火剂不对
            if (_ext.IsSpraying && _sprayFire == fire &&
                Time.unscaledTime - _sprayStartedAt > 1.0f &&
                fire.progress01 - _sprayStartProgress < 0.03f)
            {
                message = DrillLocale.T(
                    "喷流打到了，但火焰血量没下降：检查是否断电，或换用对路的灭火剂。",
                    "The spray is hitting but the fire HP is not dropping. Check the power or use the correct extinguisher type.");
                return FireBand.Blocked;
            }

            if (!_goodReported)
            {
                _goodReported = true;
                message = DrillLocale.T(
                    "距离合适（" + distance.ToString("F1") + " 米）→ 按住压把持续 2~3 秒。",
                    "Good distance (" + distance.ToString("F1") + " m). Hold the lever for 2–3 seconds.");
            }
            return FireBand.Good;
        }

        bool _lastFireWasBurning;

        FireSource NearestBurningFire(out float distance)
        {
            distance = 0f;
            if (_ext == null || _ext.nozzle == null) return null;

            FireSource best = null;
            float bestDist = float.MaxValue;
            foreach (var f in FireSource.Active)
            {
                if (f == null || !f.IsBurning || f.IsExtinguished) continue;
                float d = Vector3.Distance(_ext.nozzle.position, f.AimPoint);
                if (d < bestDist) { bestDist = d; best = f; }
            }
            distance = best != null ? bestDist : 0f;
            return best;
        }

        /// <summary>鼠标右键 / 手柄扳机射线点中灭火器时调用；返回是否可以继续进入问答/拿起。</summary>
        public bool CanPickup(float distance, out string message)
        {
            message = "";
            if (_ext.grab != null && _ext.grab.IsHeld)
            {
                message = DrillLocale.T("手上已经拿着灭火器了。", "You are already holding an extinguisher.");
                return false;
            }
            if (distance > pickupRange)
            {
                message = DrillLocale.T(
                    "距离灭火器 " + distance.ToString("F1") + " 米，太远了 → 先走到 " + pickupRange.ToString("F1") + " 米内再拿。",
                    "Too far from the extinguisher: " + distance.ToString("F1") + " m. Walk within " + pickupRange.ToString("F1") + " m.");
                return false;
            }
            if (distance < pickupTooClose)
            {
                message = DrillLocale.T(
                    "贴得太近了（" + distance.ToString("F2") + " 米），退后半步再伸手拿。",
                    "Too close (" + distance.ToString("F2") + " m). Step back half a pace.");
                return false;
            }
            return true;
        }

        public void ShowPickupRejected(float distance, string reason = null)
        {
            if (string.IsNullOrEmpty(reason))
            {
                CanPickup(distance, out reason);
            }
            if (!string.IsNullOrEmpty(reason)) Show(reason, 3.0f);
        }

        /// <summary>手柄 Grip 在抓取范围外按下：告诉玩家还差多远。</summary>
        void OnGrabRejected(float handDistance)
        {
            float gap = Mathf.Max(0f, handDistance - (_ext.grab != null ? _ext.grab.grabRange : 0.55f));
            Show(DrillLocale.T(
                "手柄离瓶身还差 " + gap.ToString("F2") + " 米（抓取范围 " + (_ext.grab != null ? _ext.grab.grabRange.ToString("F2") : "0.55") + " 米）→ 再靠近一点。",
                "Hand is " + gap.ToString("F2") + " m short of the extinguisher (grab range " + (_ext.grab != null ? _ext.grab.grabRange.ToString("F2") : "0.55") + " m). Move closer."));
        }

        /// <summary>未拔销/未答题/未压把时，由 Extinguisher 推送原因。</summary>
        public void ShowBlockedReason(string reason)
        {
            if (!string.IsNullOrEmpty(reason)) Show(reason, 3.0f);
        }

        void Show(string message, float seconds = 3.2f)
        {
            if (HintsSuppressed) return;
            // 第 44 轮：答题面板开着时不弹任何距离/操作提示（玩家截图里「还差 2.73 米」压在题目上）
            if (ToggleGrab.QuizUiOpen()) return;
            // 第 56 轮：所有操作提示都带上「步骤 n/4 · 现在 ｜ 已遗漏」，避免玩家只看到结果不知道该做哪一步
            string full = string.IsNullOrEmpty(StepGuidance) ? message : message + "\n" + StepGuidance;
            DrillToast.ShowRaw(full, seconds);
            var desktop = DesktopDrillInput.Instance;
            if (desktop != null) desktop.PushHint(full);
        }
    }
}
