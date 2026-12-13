// 第 59 轮：双安全出口统筹。
//   场景里现在有两个安全出口：东侧主出口（ExitDoor exitIndex=0）与南侧备用出口（exitIndex=1），
//   各配一个内容相同的集合平台。本组件统一负责：
//     · 疏散开始时解锁全部出口；
//     · 按玩家位置选最近的可通行出口；
//     · 判定玩家是否已进入任一集合平台（到达安全地点）；
//     · 汇总任一出口的「玩家已穿出」事件。
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace FireSafety
{
    public class ExitHub : MonoBehaviour
    {
        [Header("两个出口（留空则按 exitIndex 自动查找）")]
        public ExitDoor exitA;
        public ExitDoor exitB;

        [Header("集合平台")]
        public List<Vector3> assemblyPoints = new List<Vector3>
        {
            new Vector3(9.20f, 0f, 0f),      // 东侧广场圆盘
            new Vector3(3.60f, 0f, 11.80f)   // 北侧备用出口广场圆盘（第 64 轮：原南门迁到北侧新区）
        };
        public float assemblyRadius = 2.4f;

        [Header("事件")]
        public UnityEvent onAnyEntered = new UnityEvent();

        bool _enteredAny;

        /// <summary>第 87 轮：本次演练随机分配的主撤离出口；其余出口由封堵闸起火/锁闭阻断。</summary>
        public ExitDoor ActiveExit { get; private set; }

        public bool PlayerEnteredAny => _enteredAny;
        public IReadOnlyList<ExitDoor> AllExits
        {
            get
            {
                var list = new List<ExitDoor>();
                if (exitA != null) list.Add(exitA);
                if (exitB != null) list.Add(exitB);
                return list;
            }
        }

        void Awake() => CollectFromScene();

        /// <summary>把场景里的 ExitDoor 按编号收编进来，并挂上进入事件。</summary>
        public void CollectFromScene()
        {
            foreach (var d in ExitDoor.All)
            {
                if (d == null) continue;
                if (d.exitIndex == 0 && exitA == null) exitA = d;
                else if (d.exitIndex == 1 && exitB == null) exitB = d;
                d.onEntered.RemoveListener(OnExitEntered);
                d.onEntered.AddListener(OnExitEntered);
            }
        }

        /// <summary>解锁全部出口（疏散开始 / 火灭后调用）。</summary>
        public void UnlockAll()
        {
            if (exitA != null && !exitA.IsUnlocked) exitA.UnlockSilently();
            if (exitB != null && !exitB.IsUnlocked) exitB.UnlockSilently();
        }

        public bool AnyUnlocked => (exitA != null && exitA.IsUnlocked) || (exitB != null && exitB.IsUnlocked);

        /// <summary>
        /// 第 87 轮：本次运行随机指定一个主撤离出口。该出口解锁并解除封堵；
        /// 其余出口锁闭并由 ExitGate 起火 + 烟雾 + 实体阻挡阻断（另一侧不可通行）。
        /// 路线层 PaperRouteScenario 的 ApplyExitGateForTarget 会在有目标路线时再覆盖一次。
        /// </summary>
        public void AssignRandomActiveExit()
        {
            var list = AllExits;
            if (list.Count == 0) return;
            ActiveExit = list[Random.Range(0, list.Count)];
            foreach (var d in list)
            {
                if (d == null) continue;
                var gate = d.GetComponent<ExitGate>();
                if (d == ActiveExit)
                {
                    d.UnlockSilently();
                    if (gate != null) gate.SetBlocked(false);
                }
                else
                {
                    d.Lock();
                    if (gate != null) gate.SetBlocked(true);
                }
            }
        }

        /// <summary>只解锁本次分配的主出口；未分配出口时回退解锁全部（兼容旧流程）。</summary>
        public void UnlockActiveOnly()
        {
            if (ActiveExit != null)
            {
                ActiveExit.UnlockSilently();
                return;
            }
            UnlockAll();
        }

        /// <summary>自检 / 探针复位：清掉随机出口分配，解除全部封堵。</summary>
        public void ResetGates()
        {
            ActiveExit = null;
            foreach (var d in AllExits)
            {
                if (d == null) continue;
                var gate = d.GetComponent<ExitGate>();
                if (gate != null) gate.SetBlocked(false);
            }
        }

        /// <summary>离玩家最近的出口（优先已解锁 / 未封堵的出口；未配置时回退场景第一个 ExitDoor）。</summary>
        public ExitDoor NearestExit(Vector3 p)
        {
            ExitDoor best = null;
            float bestD = float.MaxValue;
            ExitDoor fallback = null;
            float fallbackD = float.MaxValue;
            foreach (var d in AllExits)
            {
                if (d == null) continue;
                float dd = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(d.transform.position.x, d.transform.position.z));
                if (dd < fallbackD) { fallbackD = dd; fallback = d; }
                if (!d.IsUnlocked) continue;
                if (dd < bestD) { bestD = dd; best = d; }
            }
            return best ?? fallback ?? (ExitDoor.All.Count > 0 ? ExitDoor.All[0] : null);
        }

        /// <summary>玩家是否已在任一集合平台半径内；out 最近距离（米）。</summary>
        public bool IsNearAssembly(Vector3 p, out float nearest)
        {
            nearest = float.MaxValue;
            for (int i = 0; i < assemblyPoints.Count; i++)
            {
                var ap = assemblyPoints[i];
                float dd = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(ap.x, ap.z));
                if (dd < nearest) nearest = dd;
            }
            return nearest <= assemblyRadius;
        }

        void OnExitEntered()
        {
            _enteredAny = true;
            onAnyEntered?.Invoke();
        }

        /// <summary>自检/探针复位：清除「已穿出」标记。</summary>
        public void ResetEntered() => _enteredAny = false;
    }
}
