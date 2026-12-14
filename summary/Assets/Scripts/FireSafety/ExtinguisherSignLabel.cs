using UnityEngine;

namespace FireSafety
{
    /// <summary>
    /// 第 96 轮：灭火器上方墙面指示牌的三语文案绑定。
    /// 牌面文字随玩家选择的语言（中文 / English / 한국어）切换，与 DrillLocale.Changed 同步刷新；
    /// 装配脚本通过 Apply(...) 注入三语文案。
    /// </summary>
    public class ExtinguisherSignLabel : MonoBehaviour
    {
        public string cn = "灭火器";
        public string en = "Extinguisher";
        public string ko = "소화기";

        TextMesh _tm;

        void Awake()
        {
            DrillLocale.Changed -= Refresh;
            DrillLocale.Changed += Refresh;
            Refresh();
        }

        void OnDestroy() => DrillLocale.Changed -= Refresh;

        /// <summary>由装配脚本设置三语文案后立即刷新。</summary>
        public void Apply(string chinese, string english, string korean)
        {
            cn = chinese;
            en = english;
            ko = korean;
            Refresh();
        }

        void Refresh()
        {
            if (_tm == null) _tm = GetComponent<TextMesh>();
            if (_tm == null) return;
            _tm.text = DrillLocale.T(cn, en, ko);
            _tm.font = UIFont.Resolve();
            if (_tm.font != null)
            {
                var mr = GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = _tm.font.material;
            }
        }
    }
}
