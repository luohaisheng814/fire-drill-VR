using UnityEngine;
using UnityEngine.SceneManagement;

namespace FireSafety
{
    /// <summary>
    /// 第 73 轮：重新演练的流程状态；第 97 轮补充「维持现有语言」会话标记。
    /// 点「重新演练」先弹语言确认弹窗：维持现有语言直接进入演练；
    /// 选择重新选择语言则回到最开始的语言选择面板。
    /// </summary>
    public static class RestartFlow
    {
        /// <summary>下一次进入场景时是否需要重新弹出语言选择面板（由「重新选择语言」分支置位，进入后由语言面板消费清零）。</summary>
        public static bool ReopenLanguagePanel;

        /// <summary>
        /// 第 97 轮：本次会话是否明确选择「维持现有语言」。
        /// 只有玩家在结算弹窗里点了「维持现有语言」才为 true；其余路径（首次启动 / 选择重新选择）均为 false，
        /// 进入场景时必须重新选择语言，不沿用上次的语言。
        /// </summary>
        public static bool KeepCurrentLanguage;

        /// <summary>重载当前场景。keepLanguage=true 沿用现有语言直接开局；false 回到初始语言面板。</summary>
        public static void RestartScene(bool keepLanguage)
        {
            ReopenLanguagePanel = !keepLanguage;
            KeepCurrentLanguage = keepLanguage;
            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
            else SceneManager.LoadScene(scene.name);
        }
    }
}
