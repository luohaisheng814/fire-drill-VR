using UnityEngine;
using UnityEngine.Rendering;

namespace FireSafety
{
    /// <summary>
    /// 第 60 轮：出口封堵闸（ExitGate）。
    /// 每扇安全出口门挂一个：当该出口不是本次演练的推荐撤离路线时，
    /// 在门洞处生成火焰 + 烟雾 + 实体阻挡盒，玩家无法从这里通过；
    /// 推荐出口则清除封堵，门可正常推开。
    /// 门体本身在演练过程中始终可被推开（TryOpenByPlayer 不受封堵限制），
    /// 通行判定由封堵盒与门后的烟火共同阻止。
    /// </summary>
    public class ExitGate : MonoBehaviour
    {
        [Header("封堵几何（相对门本地坐标）")]
        public Vector3 blockerCenter = Vector3.zero;
        public Vector3 blockerSize = new Vector3(1.50f, 2.10f, 0.40f);

        [Header("封堵烟火强度")]
        public float fireScale = 0.55f;
        public float smokeRate = 26f;

        public bool IsBlocked { get; private set; }

        GameObject _root;
        BoxCollider _blocker;
        FireSource _gateFire;
        SmokeZone _gateSmoke;
        Light _gateLight;

        void Awake()
        {
            EnsureBuilt();
            SetBlocked(false);
        }

        /// <summary>组装封堵件（幂等：重复调用不会重复创建）。</summary>
        public void EnsureBuilt()
        {
            if (_root != null) return;

            _root = new GameObject("ExitBlocker");
            _root.transform.SetParent(transform, false);
            _root.transform.localPosition = blockerCenter;
            _root.transform.localRotation = Quaternion.identity;

            // 实体阻挡盒：透明立方体，带 BoxCollider，CharacterController 无法穿过
            var boxGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            boxGo.name = "BlockerBox";
            boxGo.transform.SetParent(_root.transform, false);
            boxGo.transform.localPosition = Vector3.zero;
            boxGo.transform.localScale = blockerSize;
            _blocker = boxGo.GetComponent<BoxCollider>();
            var br = boxGo.GetComponent<Renderer>();
            if (br != null)
            {
                var bm = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                bm.color = new Color(0.95f, 0.20f, 0.08f, 0.18f);
                br.sharedMaterial = bm;
                br.shadowCastingMode = ShadowCastingMode.Off;
            }

            // 封堵火焰：复用场景 BaseFire000 克隆，缺模板时用基本体兜底
            var template = GameObject.Find("BaseFire000");
            GameObject fireGo;
            if (template != null)
            {
                fireGo = Instantiate(template);
                fireGo.name = "GateFire";
            }
            else
            {
                fireGo = new GameObject("GateFire");
            }
            fireGo.transform.SetParent(_root.transform, false);
            fireGo.transform.localPosition = Vector3.zero;
            float ts = template != null ? template.transform.localScale.x : 1f;
            fireGo.transform.localScale = Vector3.one * (ts * fireScale);
            foreach (var c in fireGo.GetComponentsInChildren<Collider>(true)) Destroy(c);
            _gateFire = fireGo.GetComponent<FireSource>();
            if (_gateFire == null) _gateFire = fireGo.AddComponent<FireSource>();
            _gateFire.SetExtinguishLocked(true);   // 封堵火不可被玩家扑灭
            var parts = fireGo.GetComponentsInChildren<ParticleSystem>(true);
            _gateFire.particles = parts;
            var fl = fireGo.GetComponentInChildren<Light>(true);
            if (fl != null)
            {
                fl.type = LightType.Point;
                fl.color = new Color(1f, 0.50f, 0.18f);
                fl.range = 4.5f;
                fl.intensity = 2.2f;
                _gateFire.fireLight = fl;
            }

            // 封堵烟雾：小范围 SmokeZone，覆盖门洞
            var smokeGo = new GameObject("GateSmoke");
            smokeGo.transform.SetParent(_root.transform, false);
            smokeGo.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            _gateSmoke = smokeGo.AddComponent<SmokeZone>();
            _gateSmoke.emitterCount = 5;
            _gateSmoke.emitterShape = new Vector3(1.40f, 0.15f, 0.50f);
            _gateSmoke.ratePerSecond = smokeRate;
            _gateSmoke.countsForDamage = true;

            // 红色警示灯
            var lightGo = new GameObject("GateLight");
            lightGo.transform.SetParent(_root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 2.15f, 0.10f);
            _gateLight = lightGo.AddComponent<Light>();
            _gateLight.type = LightType.Point;
            _gateLight.color = new Color(1f, 0.22f, 0.12f);
            _gateLight.range = 4.0f;
            _gateLight.intensity = 1.6f;
            _gateLight.shadows = LightShadows.None;
        }

        /// <summary>封堵 / 解除封堵该出口。</summary>
        public void SetBlocked(bool blocked)
        {
            EnsureBuilt();
            IsBlocked = blocked;
            _root.SetActive(blocked);
            if (_blocker != null) _blocker.enabled = blocked;
            if (_gateFire != null)
            {
                if (blocked) _gateFire.IgniteNow();
                else _gateFire.PrepareAsUnlit();
            }
            if (_gateSmoke != null)
            {
                if (blocked) _gateSmoke.Begin();
                else _gateSmoke.Stop();
            }
            if (_gateLight != null) _gateLight.enabled = blocked;
        }

        /// <summary>供自检/探针直接取封堵件。</summary>
        public GameObject BlockerRoot => _root;
    }
}
