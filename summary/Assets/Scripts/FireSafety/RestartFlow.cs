using UnityEngine;
using UnityEngine.SceneManagement;

namespace FireSafety
{
    /// <summary>
    /// 第 73 轮：重新演练的流程状态。
    /// 点「重新演练」先弹语言确认弹窗：维持现有语言直接进入演练模板；
    /// 选择重新选择语言则回到最开始的语言选择面板。
    /// </summary>
    public static class RestartFlow
    {
        /// <summary>下一次进入场景时是否需要重新弹出语言选择面板（由「重新选择语言」分支置位，进入后由语言面板消费清零）。</summary>
        public static bool ReopenLanguagePanel;

        /// <summary>重载当前场景。keepLanguage=true 沿用现有语言直接开局；false 回到初始语言面板。</summary>
        public static void RestartScene(bool keepLanguage)
        {
            ReopenLanguagePanel = !keepLanguage;
            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
            else SceneManager.LoadScene(scene.name);
        }
    }
}
