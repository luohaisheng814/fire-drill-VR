using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace FireSafety
{
    /// <summary>
    /// 灭火器常识问答面板（默认 5 题，每题 A/B/C 三个选项）。
    ///   · 每题限时 10 秒，超时未作答计为答错；
    ///   · 答对比例达到 passRatio（默认 60%，可改 75%）才算通过，通过后才能拿起 / 拔销 / 喷射；
    ///   · 未通过时面板关闭并广播 onFailed，可再次右键单击灭火器重新答题。
    /// 面板固定出现在玩家前方约 1.2 米处、按米制尺寸渲染，不会随灭火器模型一起放大糊住镜头。
    /// </summary>
    public class ExtinguisherQuizPanel : MonoBehaviour
    {
        [System.Serializable]
        public class QuizQuestion
        {
            [TextArea(2, 4)] public string question;
            [Tooltip("3 个选项，第 correctIndex 个为正确答案（0 起，对应 A/B/C）")]
            public string[] options = new string[3];
            public int correctIndex;
            [TextArea(1, 3)] public string explanation;
        }

        [Header("题目（默认 5 题，可增删）")]
        public List<QuizQuestion> questions = new List<QuizQuestion>();

        [Header("限时与通过条件")]
        [Tooltip("每题作答限时（秒），超时计为答错")]
        public float timePerQuestion = 10f;
        [Tooltip("通过所需答对比例：0.6 = 60%（3/5），也可设为 0.75")]
        [Range(0.3f, 1f)] public float passRatio = 0.6f;

        [Header("面板位置（米制，跟随相机的固定距离）")]
        [Tooltip("面板出现在相机前方多少米（1.15 米是一臂外最佳阅读距离，按钮也不挡手）")]
        public float distanceFromCamera = 1.15f;
        [Tooltip("面板相对视线高度的上下偏移（米）：略低于视线，读题不用仰头")]
        public float verticalOffset = -0.05f;
        [Tooltip("面板打开时若玩家走开，自动重新放到正前方（避免走到墙角还在看远处的题）")]
        public bool followCamera = true;
        [Tooltip("跟随平滑：越大越贴视线（第 38 轮改为连续平滑跟随，不再等移动 0.5 米才瞬移）")]
        public float followSpeed = 12f;
        [Tooltip("前方有墙/家具时最近只能拉近到这个距离（米），再近会顶到脸上")]
        public float minDistance = 0.60f;
        [Tooltip("画布缩放（1 单位 ≈ 0.0009 米）：1000 单位 ≈ 0.9 米宽")]
        public float panelScale = 0.0009f;

        [Header("行为")]
        [Tooltip("答错时显示正确答案与讲解，随后进入下一题")]
        public bool teachOnWrong = true;
        [Tooltip("每道题作答后的停留秒数（第50轮：从 1.3 秒放慢到 5 秒，保证答案解析能读完）")]
        public float advanceDelay = 5f;
        [Tooltip("最后一题结束后的结果页停留秒数（第50轮：从 1.2 秒放慢到 5 秒，保证通过/未通过信息能看清）")]
        public float resultDwell = 5f;
        [Tooltip("答题时是否显示「距灭火器 ×× 米」提示行；第39轮按需求默认关闭，答题界面只留题目与选项")]
        public bool showDistanceHint = false;

        [Header("事件")]
        public UnityEvent onPassed = new UnityEvent();
        public UnityEvent onFailed = new UnityEvent();
        public UnityEvent<int> onCorrectChanged = new UnityEvent<int>();

        public bool IsOpen { get; private set; }
        public bool Passed { get; private set; }
        public bool Failed { get; private set; }
        public int CorrectCount { get; private set; }
        public int QuestionIndex => _index;
        public int QuestionCount => questions != null ? questions.Count : 0;
        public int OptionCount => 3;
        public float TimeLeft => Mathf.Max(0f, _timeLeft);
        /// <summary>选项条宽度（自检用：确认中文选项有足够宽度显示，不会只剩一个「A.」）。</summary>
        public float OptionRowWidth => (_optionButtons != null && _optionButtons.Count > 0)
            ? _optionButtons[0].GetComponent<RectTransform>().rect.width : 0f;
        public bool IsAnsweredThisQuestion => _answered;
        public int PassCorrectCount
        {
            get
            {
                int n = QuestionCount;
                if (n <= 0) return 0;
                return Mathf.CeilToInt(Mathf.Clamp01(passRatio) * n - 0.0001f);
            }
        }

        Canvas _canvas;
        GameObject _panelRoot;
        CanvasGroup _panelGroup;
        Text _progressText;
        Text _timerText;
        Image _timerFill;
        Text _questionText;
        Text _feedbackText;
        List<Button> _optionButtons = new List<Button>();
        List<Text> _optionLabels = new List<Text>();
        int _index;
        float _timeLeft;
        bool _answered;
        float _advanceTimer;
        bool _finished;
        float _closeTimer;
        AudioSource _src;
        Vector3 _placeCamPos;
        Vector3 _placeCamFwd = Vector3.forward;

        // 第 37 轮：答题面板里的「距灭火器 ×× 米」一行，可点右侧 × 暂时关闭。
        GameObject _distanceRow;
        Text _distanceText;
        Button _distanceCloseButton;
        Extinguisher _ext;
        ExtinguisherCoach _coach;
        Transform _anchor;
        bool _distanceClosed;

        public bool DistanceHintVisible => _distanceRow != null && _distanceRow.activeSelf;
        public bool DistanceHintClosed => _distanceClosed;
        public string DistanceText => _distanceText != null ? _distanceText.text : string.Empty;

        // ---------------- 题库 ----------------

        [Header("题库组（共 30 题，六组各 5 题，互不重复）")]
        [Tooltip("0 = A 组（基础）、1 = B 组（进阶）、2 = C 组（电气设备起火 · 先断电）、" +
                 "3 = D 组（出口疏散情景）、4 = E 组（纸张 / 固体可燃物）、5 = F 组（茶水间小家电 / 油类）")]
        [Range(0, 5)] public int questionSetIndex = 0;

        /// <summary>
        /// 题库池，共 30 道：0~4 = A 组（干粉灭火器基础）、5~9 = B 组（火灾处置进阶）、
        /// 10~14 = C 组（电气设备起火 / 先断电）、15~19 = D 组（安全出口 / 疏散情景）、
        /// 20~24 = E 组（纸张等固体可燃物）、25~29 = F 组（茶水间小家电 / 油类）。
        /// 各组题面不重复，正确答案分散在 A/B/C 三个位置。
        /// </summary>
        public static List<QuizQuestion> BuildAllQuestions()
        {
            return new List<QuizQuestion>
            {
                // ---------- A 组（Extinguisher01） ----------
                new QuizQuestion
                {
                    question = "手提式干粉灭火器的有效喷射距离大约是多少？",
                    options = new[] { "0.5 米以内", "2~3 米", "10 米以上" },
                    correctIndex = 1,
                    explanation = "干粉灭火器有效射程约 2~3 米，太远打不到火焰根部，太近容易被高温灼伤。"
                },
                new QuizQuestion
                {
                    question = "使用灭火器灭火时，正确的站位是？",
                    options = new[] { "下风方向", "紧贴火焰正前方", "上风或侧上风方向" },
                    correctIndex = 2,
                    explanation = "站在上风或侧上风方向，火焰与高温烟气才不会扑向自己。"
                },
                new QuizQuestion
                {
                    question = "拔出保险销后，压把应该怎么操作？",
                    options = new[] { "持续压住压把", "快速反复点按", "按一下就立刻松开" },
                    correctIndex = 0,
                    explanation = "压把要持续压住，灭火剂才会连续喷出；断续点按会导致喷射时有时无。"
                },
                new QuizQuestion
                {
                    question = "火场浓烟中撤离，正确的做法是？",
                    options = new[] { "直立快跑冲出烟雾", "乘电梯快速下楼", "湿毛巾捂口鼻、弯腰低姿沿墙撤离" },
                    correctIndex = 2,
                    explanation = "烟气向上聚集，低姿撤离能避开最浓的烟层；火场严禁乘电梯。"
                },
                new QuizQuestion
                {
                    question = "扑救带电设备火灾前，首先应该做什么？",
                    options = new[] { "直接对着设备喷射", "先切断电源", "打开全部门窗通风" },
                    correctIndex = 1,
                    explanation = "带电灭火有触电风险，必须先切断电源，再使用干粉灭火器扑救。"
                },

                // ---------- B 组（Extinguisher02） ----------
                new QuizQuestion
                {
                    question = "灭火器压力表的指针指在哪个区域说明压力正常？",
                    options = new[] { "绿色区域", "红色区域", "黄色区域" },
                    correctIndex = 0,
                    explanation = "指针在绿区表示压力正常；红区压力不足，黄区压力偏高，都需要报修或更换。"
                },
                new QuizQuestion
                {
                    question = "使用灭火器喷射时，喷嘴应该对准哪里？",
                    options = new[] { "火焰的最上方", "火焰的中部", "火焰的根部" },
                    correctIndex = 2,
                    explanation = "对准火焰根部左右扫射才能切断燃烧，对着火苗顶部喷几乎没有效果。"
                },
                new QuizQuestion
                {
                    question = "办公场所的灭火器至少应该多久检查一次？",
                    options = new[] { "每年一次", "每季度一次", "每月一次" },
                    correctIndex = 2,
                    explanation = "灭火器应每月检查压力表、瓶身和喷管，发现问题立即报修。"
                },
                new QuizQuestion
                {
                    question = "发现初起火灾时，第一件该做的事是什么？",
                    options = new[] { "先拍照记录现场", "立即拨打 119 报警并组织人员疏散", "先把电脑关机再撤离" },
                    correctIndex = 1,
                    explanation = "先报警、先疏散，再考虑扑救；初期处置的每几十秒都影响逃生结果。"
                },
                new QuizQuestion
                {
                    question = "灭火器使用口诀「提、拔、握、压」中的「握」指的是？",
                    options = new[] { "握住压把准备按下", "握住喷管、对准火焰根部", "双手握住瓶身" },
                    correctIndex = 1,
                    explanation = "「握」是握住喷管并瞄准火焰根部，「压」才是压下压把喷射。"
                },

                // ---------- C 组（Extinguisher02：电气设备起火 · 必须先断电） ----------
                new QuizQuestion
                {
                    question = "办公室电脑机箱冒烟起火，第一步应该做什么？",
                    options = new[] { "先切断电源", "直接对着机箱喷射干粉", "先打开机箱看看哪里烧了" },
                    correctIndex = 0,
                    explanation = "带电设备起火先断电：既切断持续发热的源头，也避免灭火时触电。"
                },
                new QuizQuestion
                {
                    question = "扑救带电设备火灾，适合用哪种灭火器？",
                    options = new[] { "清水灭火器", "泡沫灭火器", "干粉或二氧化碳灭火器" },
                    correctIndex = 2,
                    explanation = "水和泡沫导电，带电灭火会造成触电；干粉、二氧化碳不导电，适合电气火灾。"
                },
                new QuizQuestion
                {
                    question = "配电箱冒烟起火时，靠近之前要注意什么？",
                    options = new[] { "直接用湿毛巾捂住配电箱", "确认已断电，并保持身体与带电体距离", "先把配电箱门全部打开散热" },
                    correctIndex = 1,
                    explanation = "未断电时靠近配电箱有触电和电弧灼伤风险，必须先断闸确认无电。"
                },
                new QuizQuestion
                {
                    question = "在办公室扑救设备火时，正确站位是？",
                    options = new[] { "站在上风或侧上风方向", "站在设备正下方", "紧贴设备正面" },
                    correctIndex = 0,
                    explanation = "上风或侧上风方向能避免火焰、高温烟气和干粉回扑到脸上。"
                },
                new QuizQuestion
                {
                    question = "电器火灾扑灭后，还应该做什么？",
                    options = new[] { "马上把设备重新通电继续用", "原地观察防止复燃，并联系电工检修", "用水冲洗设备降温" },
                    correctIndex = 1,
                    explanation = "电气火灾易复燃，扑灭后要持续观察，设备必须由电工检查后才能再通电。"
                },

                // ---------- D 组（Extinguisher03：安全出口 / 疏散情景） ----------
                new QuizQuestion
                {
                    question = "疏散时「安全出口」标识通常是什么颜色？",
                    options = new[] { "绿色", "红色", "黄色" },
                    correctIndex = 0,
                    explanation = "安全出口标识为绿色底白字，火灾中沿绿色标识方向撤离。"
                },
                new QuizQuestion
                {
                    question = "走廊里已经有烟，正确的撤离姿势是？",
                    options = new[] { "直立快跑", "弯腰低姿、捂住口鼻沿墙前进", "趴在地上爬行" },
                    correctIndex = 1,
                    explanation = "烟气向上聚集，弯腰低姿能避开最浓的烟层，同时保持移动速度。"
                },
                new QuizQuestion
                {
                    question = "出口前被火焰封住，应该怎么做？",
                    options = new[] { "退回房间躲起来", "直接用身体冲过去", "先扑灭出口处的火焰，再迅速撤离" },
                    correctIndex = 2,
                    explanation = "出口火势不大时先用灭火器打开通道，火势失控则退回房间封门待援。"
                },
                new QuizQuestion
                {
                    question = "办公楼疏散时，下列哪种做法是正确的？",
                    options = new[] { "乘电梯快速下楼", "走安全楼梯疏散", "回工位取回贵重物品" },
                    correctIndex = 1,
                    explanation = "火灾时电梯可能断电困人，必须走安全楼梯；也不要折返取物。"
                },
                new QuizQuestion
                {
                    question = "打开安全出口门、撤离到室外后，应该做什么？",
                    options = new[] { "返回楼内确认火情", "在安全区域集合、清点人数并报警", "站在门口围观拍照" },
                    correctIndex = 1,
                    explanation = "撤离后到指定集合点清点人数，向消防人员说明情况，不能再返回火场。"
                },

                // ---------- E 组（纸张 / 纸箱等固体可燃物起火，A 类） ----------
                new QuizQuestion
                {
                    question = "办公桌上的一摞纸张、文件开始燃烧，属于哪类火灾？",
                    options = new[] { "A 类（固体可燃物）", "B 类（液体火灾）", "D 类（金属火灾）" },
                    correctIndex = 0,
                    explanation = "纸张、木材、织物等固体可燃物属于 A 类火灾，用水基或 ABC 干粉灭火器最有效。"
                },
                new QuizQuestion
                {
                    question = "扑救纸张、纸箱起火，最适合用哪种灭火器？",
                    options = new[] { "二氧化碳灭火器（只适合精密设备）", "ABC 干粉（或水基型）灭火器", "直接端一盆水泼上去" },
                    correctIndex = 1,
                    explanation = "A 类火灾最有效的是水基型或 ABC 干粉灭火器；二氧化碳对固体火灾容易复燃，整盆泼水又会把燃烧物冲散。"
                },
                new QuizQuestion
                {
                    question = "桌上纸箱、文件堆正在燃烧，正确的处置顺序是？",
                    options = new[] { "先把燃烧的纸箱搬到走廊再处理", "先灭火，不要搬动正在燃烧的纸箱", "用嘴把火苗吹灭" },
                    correctIndex = 1,
                    explanation = "搬动燃烧物会让火星和燃烧碎片沿途掉落、扩大火场，应先就地扑灭再清理。"
                },
                new QuizQuestion
                {
                    question = "固体可燃物火灾扑灭后，最需要注意什么？",
                    options = new[] { "防止阴燃复燃，翻开纸堆检查内部", "马上把废纸堆回抽屉", "打开所有门窗让空气流通" },
                    correctIndex = 0,
                    explanation = "纸堆内部容易阴燃，表面看不见火也可能复燃，必须翻开检查并持续观察。"
                },
                new QuizQuestion
                {
                    question = "办公室纸张起火初期，门窗应该怎么处理？",
                    options = new[] { "全部打开，加速排烟", "关上以减缓火势蔓延，撤离时再打开出口", "完全不用管" },
                    correctIndex = 1,
                    explanation = "初期关闭门窗可减少空气流通、减缓蔓延；人员撤离时再打开出口门，切勿为排烟把火引向走廊。"
                },

                // ---------- F 组（茶水间小家电 / 插座起火） ----------
                new QuizQuestion
                {
                    question = "茶水间微波炉冒烟起火，第一步应该做什么？",
                    options = new[] { "先拔掉插头 / 切断该区域电源", "直接对着微波炉喷射干粉", "打开炉门看看里面" },
                    correctIndex = 0,
                    explanation = "小家电起火先断电，既切断持续加热的源头，也避免灭火时触电；打开炉门会让大量空气进入、火焰瞬间变大。"
                },
                new QuizQuestion
                {
                    question = "插座面板冒火花并伴有焦糊味，应该怎么做？",
                    options = new[] { "继续用，等它自己好", "立即停止使用、断电报修", "用湿毛巾把插座捂住" },
                    correctIndex = 1,
                    explanation = "打火与焦糊味是线路过载或接触不良的前兆，必须断电并报修，湿毛巾捂插座有触电危险。"
                },
                new QuizQuestion
                {
                    question = "小家电起火时，为什么不能用水或泡沫灭火器？",
                    options = new[] { "水会损坏设备外观", "设备可能带电，水和泡沫导电会触电", "水会让火变小，没必要用" },
                    correctIndex = 1,
                    explanation = "未确认断电时设备带电，水和泡沫导电会造成触电，应使用干粉或二氧化碳灭火器。"
                },
                new QuizQuestion
                {
                    question = "茶水间油锅（食用油）起火，正确的做法是？",
                    options = new[] { "盖锅盖或灭火毯隔绝空气", "立刻端锅往外跑", "往锅里倒水降温" },
                    correctIndex = 0,
                    explanation = "油火不能用水：水瞬间汽化会把燃烧的油溅开。应先关火源、盖锅盖或用灭火毯隔绝空气。"
                },
                new QuizQuestion
                {
                    question = "电器火灾扑灭后，插座和设备应该怎么处理？",
                    options = new[] { "擦干净就直接通电继续用", "由电工检查线路后再通电", "用水冲洗降温后通电" },
                    correctIndex = 1,
                    explanation = "电气火灾易复燃，且线路可能已受损，必须由电工检查合格后再恢复供电。"
                }
            };
        }

        /// <summary>按组取 5 题：0 = A 组，1 = B 组，2 = C 组（电气），3 = D 组（疏散），4 = E 组（纸张），5 = F 组（小家电/油类）。</summary>
        public static List<QuizQuestion> BuildQuestionSet(int setIndex)
        {
            var all = BuildAllQuestions();
            int start = Mathf.Clamp(setIndex, 0, 5) * 5;
            var set = new List<QuizQuestion>();
            for (int i = 0; i < 5; i++) set.Add(all[start + i]);
            return set;
        }

        /// <summary>兼容旧调用：返回 A 组 5 题。</summary>
        public static List<QuizQuestion> BuildDefaultQuestions() => BuildQuestionSet(0);

        /// <summary>让装配脚本把题库刷成当前组（A 组或 B 组）的 5 题。</summary>
        public void ResetToDefaultQuestions()
        {
            questions = BuildQuestionSet(questionSetIndex);
        }

        void Awake()
        {
            if (questions == null || questions.Count == 0) questions = BuildQuestionSet(questionSetIndex);
            BuildUI();
            _src = GetComponent<AudioSource>();
        }

        void Update()
        {
            if (!IsOpen) return;
            KeepInFrontOfCamera();
            RefreshDistanceHint();
            AdvanceTime(Time.deltaTime);
        }

        /// <summary>面板独立在世界空间后，灭掉本组件时要一并把画布收掉，避免留下孤儿 UI。</summary>
        void OnDestroy()
        {
            if (_canvas == null) return;
            if (Application.isPlaying) Destroy(_canvas.gameObject);
            else DestroyImmediate(_canvas.gameObject);
            _canvas = null;
        }

        /// <summary>玩家走出原位 / 转头过多时，把面板重新放回正前方（否则题目跑到视野外）。</summary>
        void KeepInFrontOfCamera()
        {
            FollowCamera(Time.deltaTime);
        }

        /// <summary>
        /// 第 38 轮：面板连续平滑跟随玩家视角，而不是等移动超过 0.5 米或转头 36° 才瞬移。
        /// 公开给自检/探针按固定步长驱动，避免编辑模式下 Update 不跑导致无法断言。
        /// </summary>
        public void FollowCamera(float dt)
        {
            if (!followCamera || _canvas == null) return;
            Camera cam = Camera.main;
            if (cam == null) return;

            Transform c = cam.transform;
            Vector3 target = c.position + c.forward * distanceFromCamera + c.up * verticalOffset;
            Quaternion targetRot = Quaternion.LookRotation(target - c.position, Vector3.up);
            float k = 1f - Mathf.Exp(-Mathf.Max(0.1f, followSpeed) * Mathf.Max(0f, dt));
            _canvas.transform.position = Vector3.Lerp(_canvas.transform.position, target, k);
            _canvas.transform.rotation = Quaternion.Slerp(_canvas.transform.rotation, targetRot, k);
            _placeCamPos = c.position;
            _placeCamFwd = c.forward;
        }

        /// <summary>面板世界坐标（自检 / 探针断言跟随用）。</summary>
        public Vector3 PanelWorldPosition => _canvas != null ? _canvas.transform.position : Vector3.zero;
        /// <summary>面板与相机的直线距离（应稳定在 distanceFromCamera 附近）。</summary>
        public float PanelDistanceToCamera
        {
            get
            {
                var cam = Camera.main;
                return cam != null && _canvas != null
                    ? Vector3.Distance(cam.transform.position, _canvas.transform.position)
                    : -1f;
            }
        }


        /// <summary>推进问答计时（Update 调用；自检里可用固定步长直接驱动）。</summary>
        public void AdvanceTime(float dt)
        {
            if (!IsOpen || dt <= 0f) return;

            // 已结束：停留一会儿自动收起面板
            if (_finished)
            {
                _closeTimer -= dt;
                if (_closeTimer <= 0f) Close();
                return;
            }

            // 已作答：等待进入下一题
            if (_answered)
            {
                _advanceTimer -= dt;
                if (_advanceTimer <= 0f)
                {
                    if (_index + 1 < questions.Count) ShowQuestion(_index + 1);
                    else Finish();
                }
                return;
            }

            if (questions == null || _index >= questions.Count) return;
            _timeLeft -= dt;
            RefreshTimer();
            if (_timeLeft <= 0f)
            {
                _timeLeft = 0f;
                OnTimeOut();
            }
        }

        // ---------------- 对外接口 ----------------

        /// <summary>在玩家相机前方打开问答面板（anchor 参数保留兼容，不再按灭火器缩放）。</summary>
        public void Open(Transform anchor = null)
        {
            if (Passed || IsOpen) return;
            if (questions == null || questions.Count == 0)
            {
                Debug.LogWarning("[Quiz] 没有配置题目，直接视为通过。");
                Passed = true;
                onPassed?.Invoke();
                return;
            }

            if (_canvas == null) BuildUI();
            _anchor = anchor != null ? anchor : transform;
            _ext = _anchor.GetComponentInParent<Extinguisher>();
            _coach = (_ext != null ? _ext.GetComponent<ExtinguisherCoach>() : null);
            if (_coach == null) _coach = GetComponentInParent<ExtinguisherCoach>();
            _distanceClosed = !showDistanceHint;
            if (_distanceRow != null) _distanceRow.SetActive(showDistanceHint);
            // 第39轮：答题时不再弹「距灭火器多远」。教练 Toast/HUD 仍要抑制，防止另一条距离提示从旁边冒出来。
            SetCoachSuppressed(true);
            DrillToast.HideNow();
            PlaceInFrontOfCamera();
            SetPeripheralHud(false);
            _canvas.gameObject.SetActive(true);
            _panelRoot.SetActive(true);
            if (Application.isPlaying)
            {
                _panelGroup.alpha = 0f;
                UIFX.Fade(this, _panelGroup, 0f, 1f, 0.25f);
                UIFX.ScaleIn(this, _panelRoot.transform, 0.9f, 1f, 0.28f, 1.05f);
            }
            else _panelGroup.alpha = 1f;

            _index = 0;
            CorrectCount = 0;
            Failed = false;
            _answered = false;
            _advanceTimer = 0f;
            _finished = false;
            _closeTimer = 0f;
            IsOpen = true;
            ShowQuestion(0);
        }

        public void Close()
        {
            IsOpen = false;
            _finished = false;
            _answered = false;
            _distanceClosed = !showDistanceHint;
            SetCoachSuppressed(false);
            SetPeripheralHud(true);
            if (_canvas != null) _canvas.gameObject.SetActive(false);
        }

        /// <summary>第 37 轮：点 × 暂时关闭「距灭火器 ×× 米」这一行，本次答题不再显示距离提示。</summary>
        public void HideDistanceHint()
        {
            _distanceClosed = true;
            if (_distanceRow != null) _distanceRow.SetActive(false);
            SetCoachSuppressed(true);
            DrillToast.HideNow();
        }

        void SetCoachSuppressed(bool suppressed)
        {
            if (_coach == null)
            {
                var ext = _ext != null ? _ext : GetComponentInParent<Extinguisher>();
                if (ext != null) _coach = ext.GetComponent<ExtinguisherCoach>();
            }
            if (_coach != null) _coach.HintsSuppressed = suppressed;
        }

        void RefreshDistanceHint()
        {
            if (!showDistanceHint || _distanceRow == null || _distanceText == null || _distanceClosed) return;
            Camera cam = Camera.main;
            Transform bottle = _ext != null ? _ext.transform : _anchor;
            if (cam == null || bottle == null)
            {
                _distanceText.text = DrillLocale.T("距灭火器 — 米 · 点右侧「关闭」暂时隐藏",
                    "Extinguisher distance: — m · tap Close to hide");
                return;
            }
            float d = Vector3.Distance(cam.transform.position, bottle.position);
            bool far = _coach != null && d > _coach.pickupRange;
            _distanceText.color = far ? new Color(1f, 0.72f, 0.32f) : new Color(0.72f, 0.88f, 1f);
            _distanceText.text = DrillLocale.T(
                "距灭火器 " + d.ToString("F1") + " 米 · 点右侧「关闭」暂时隐藏",
                "Extinguisher distance: " + d.ToString("F1") + " m · tap Close to hide");
        }

        /// <summary>
        /// 问答面板是模态的：打开时把世界空间 HUD 提示条与倒计时牌让开，
        /// 否则三者叠在同一块视线里，题目和选项直接被盖住（实测标题被"02:55"压掉）。
        /// </summary>
        void SetPeripheralHud(bool on)
        {
            var hud = FindObjectOfType<VRDrillHud>();
            if (hud != null) hud.suppressed = !on;
            AnyOpen = !on;
            if (DrillCountdown.Instance != null) DrillCountdown.Instance.SetHudVisible(on);
        }

        /// <summary>是否有问答面板正开着（世界空间 HUD 据此让位，无需再去场景里找组件）。</summary>
        public static bool AnyOpen { get; private set; }

        public void ResetQuiz()
        {
            Passed = false;
            Failed = false;
            IsOpen = false;
            CorrectCount = 0;
            _index = 0;
            _answered = false;
            _advanceTimer = 0f;
            _finished = false;
            _closeTimer = 0f;
            _distanceClosed = !showDistanceHint;
            if (_distanceRow != null) _distanceRow.SetActive(showDistanceHint);
            SetCoachSuppressed(false);
            if (_canvas != null) _canvas.gameObject.SetActive(false);
        }

        /// <summary>键盘 / 鼠标作答（0 起，对应 A/B/C）。仅当面板打开且该选项可点时生效。</summary>
        public bool AnswerOption(int optionIndex)
        {
            if (!IsOpen || _answered) return false;
            if (_optionButtons == null || optionIndex < 0 || optionIndex >= _optionButtons.Count) return false;

            var btn = _optionButtons[optionIndex];
            if (btn == null || !btn.gameObject.activeSelf || !btn.interactable) return false;

            OnOptionClicked(optionIndex);
            return true;
        }

        // ---------------- UI ----------------

        void BuildUI()
        {
            var go = new GameObject("Canvas_Quiz");
            // 面板必须独立在世界空间：挂在灭火器根下时，一旦玩家把瓶拿在手里，
            // 面板会跟着瓶子的手部姿态一起翻转（玩家视角实测文字变成镜像、位置也跑到瓶后）。
            go.transform.SetParent(null, false);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            _canvas.sortingOrder = 250;
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(1000, 780);
            rt.localScale = Vector3.one * 0.0009f;      // 1000 单位 ≈ 0.9 米宽
            go.AddComponent<CanvasScaler>();
            go.AddComponent<GraphicRaycaster>();
            go.AddComponent<TrackedDeviceGraphicRaycaster>();

            var panel = new GameObject("QuizPanel", typeof(RectTransform), typeof(Image),
                typeof(VerticalLayoutGroup), typeof(CanvasGroup));
            panel.transform.SetParent(go.transform, false);
            var img = panel.GetComponent<Image>();
            img.color = new Color(0.05f, 0.07f, 0.12f, 0.95f);
            var layout = panel.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 10f;
            layout.padding = new RectOffset(26, 26, 24, 24);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var prt = panel.GetComponent<RectTransform>();
            prt.sizeDelta = new Vector2(940, 720);
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.pivot = new Vector2(0.5f, 0.5f);
            prt.anchoredPosition = Vector2.zero;
            _panelGroup = panel.GetComponent<CanvasGroup>();
            _panelRoot = panel;

            AddText(panel.transform, "灭火器常识问答", 42, new Color(1f, 0.85f, 0.2f), 62f);

            var infoRow = new GameObject("InfoRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            infoRow.transform.SetParent(panel.transform, false);
            var hl = infoRow.GetComponent<HorizontalLayoutGroup>();
            hl.spacing = 12f;
            hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = true;
            hl.childControlHeight = false;
            hl.childForceExpandWidth = true;
            hl.childForceExpandHeight = false;
            var hrt = infoRow.GetComponent<RectTransform>();
            hrt.sizeDelta = new Vector2(880, 40);
            var le0 = infoRow.AddComponent<LayoutElement>();
            le0.preferredHeight = 40f;

            _progressText = AddTextTo(infoRow.transform, "", 28, new Color(0.6f, 0.8f, 1f), 40f);
            _timerText = AddTextTo(infoRow.transform, "", 28, new Color(1f, 0.9f, 0.4f), 40f);

            // 第 37 轮：距离提示行（不用 Toast 盖住题目）；右侧 × 可临时关掉
            _distanceRow = new GameObject("DistanceHintRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            _distanceRow.transform.SetParent(panel.transform, false);
            var dh = _distanceRow.GetComponent<HorizontalLayoutGroup>();
            dh.spacing = 10f;
            dh.padding = new RectOffset(4, 0, 0, 0);
            dh.childAlignment = TextAnchor.MiddleLeft;
            dh.childControlWidth = true;
            dh.childControlHeight = false;
            dh.childForceExpandWidth = true;
            dh.childForceExpandHeight = false;
            var drt = _distanceRow.GetComponent<RectTransform>();
            drt.sizeDelta = new Vector2(880, 38);
            var dle = _distanceRow.AddComponent<LayoutElement>();
            dle.preferredHeight = 38f;

            _distanceText = AddTextTo(_distanceRow.transform, "", 23, new Color(0.72f, 0.88f, 1f), 38f);
            _distanceText.alignment = TextAnchor.MiddleLeft;

            _distanceCloseButton = AddButton(_distanceRow.transform, "关闭", 22,
                new Color(0.52f, 0.20f, 0.20f, 1f), 38f, 76f);
            var dcl = _distanceCloseButton.GetComponent<LayoutElement>();
            if (dcl != null) { dcl.preferredWidth = 76f; dcl.flexibleWidth = 0f; }
            var dct = _distanceCloseButton.GetComponentInChildren<Text>();
            if (dct != null) dct.alignment = TextAnchor.MiddleCenter;
            _distanceCloseButton.onClick.AddListener(HideDistanceHint);
            // 第39轮：默认不显示距离行，面板构建完成时就收起，避免打开瞬间闪一下。
            _distanceClosed = !showDistanceHint;
            _distanceRow.SetActive(showDistanceHint);

            // 计时条
            var barBg = new GameObject("TimerBar", typeof(RectTransform), typeof(Image));
            barBg.transform.SetParent(panel.transform, false);
            barBg.GetComponent<Image>().color = new Color(0.18f, 0.2f, 0.26f, 1f);
            barBg.GetComponent<Image>().raycastTarget = false;
            var bgr = barBg.GetComponent<RectTransform>();
            bgr.sizeDelta = new Vector2(880, 10);
            var bgle = barBg.AddComponent<LayoutElement>();
            bgle.preferredHeight = 10f;

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(barBg.transform, false);
            _timerFill = fillGo.GetComponent<Image>();
            _timerFill.color = new Color(0.25f, 0.75f, 0.95f, 1f);
            _timerFill.type = Image.Type.Filled;
            _timerFill.fillMethod = Image.FillMethod.Horizontal;
            _timerFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            _timerFill.raycastTarget = false;
            var frt = fillGo.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;

            _questionText = AddText(panel.transform, "", 32, Color.white, 88f);

            var optionsHost = new GameObject("Options", typeof(RectTransform), typeof(VerticalLayoutGroup));
            optionsHost.transform.SetParent(panel.transform, false);
            var ol = optionsHost.GetComponent<VerticalLayoutGroup>();
            ol.spacing = 8f;
            ol.padding = new RectOffset(10, 10, 2, 2);
            ol.childControlWidth = true;
            ol.childForceExpandWidth = true;
            var ort = optionsHost.GetComponent<RectTransform>();
            ort.sizeDelta = new Vector2(880, 232);
            _optionButtons.Clear();
            _optionLabels.Clear();
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                // 按钮必须占满选项条宽度：只给 100 单位宽时中文选项会被裁成只剩「A.」
                var b = AddButton(optionsHost.transform, "", 30, new Color(0.16f, 0.38f, 0.62f, 1f), 64f, 860f);
                _optionButtons.Add(b);
                _optionLabels.Add(b.GetComponentInChildren<Text>());
                b.onClick.AddListener(() => OnOptionClicked(idx));
            }

            _feedbackText = AddText(panel.transform, "", 26, Color.cyan, 64f);
            AddText(panel.transform,
                "每题 10 秒 · 超时计为答错 · 答对 " + PassCorrectCount + " / " + QuestionCount + " 题即可拿起灭火器",
                20, new Color(0.72f, 0.72f, 0.72f), 34f);

            go.SetActive(false);
        }

        Text AddText(Transform parent, string content, int size, Color color, float height)
        {
            var t = new GameObject("Text", typeof(RectTransform), typeof(Text));
            t.transform.SetParent(parent, false);
            var text = t.GetComponent<Text>();
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.font = UIFont.Resolve();
            if (text.font != null) text.material = text.font.material;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            var le = t.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            var trt = t.GetComponent<RectTransform>();
            trt.sizeDelta = new Vector2(trt.sizeDelta.x, height);
            return text;
        }

        Text AddTextTo(Transform parent, string content, int size, Color color, float height)
        {
            var text = AddText(parent, content, size, color, height);
            var le = text.GetComponent<LayoutElement>();
            if (le != null) le.flexibleWidth = 1f;
            return text;
        }

        Button AddButton(Transform parent, string label, int size, Color bg, float height, float width = 0f)
        {
            var b = new GameObject("Btn", typeof(RectTransform), typeof(Image), typeof(Button));
            b.transform.SetParent(parent, false);
            var img = b.GetComponent<Image>();
            img.color = bg;
            img.raycastTarget = true;
            var btn = b.GetComponent<Button>();
            btn.targetGraphic = img;
            var le = b.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            var brt = b.GetComponent<RectTransform>();
            brt.sizeDelta = new Vector2(width > 0f ? width : brt.sizeDelta.x, height);
            if (width > 0f)
            {
                le.preferredWidth = width;
                le.flexibleWidth = 1f;
            }

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(b.transform, false);
            var t = labelGo.GetComponent<Text>();
            t.text = label;
            t.fontSize = size;
            t.color = Color.white;
            t.font = UIFont.Resolve();
            if (t.font != null) t.material = t.font.material;
            t.alignment = TextAnchor.MiddleLeft;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.raycastTarget = false;
            var lrt = labelGo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(16f, 0f);
            lrt.offsetMax = new Vector2(-8f, 0f);
            return btn;
        }

        /// <summary>把面板放到相机正前方固定距离处，并面向玩家。</summary>
        public void PlaceInFrontOfCamera()
        {
            Camera cam = Camera.main;
            Transform c = cam != null ? cam.transform : transform;
            Vector3 pos = c.position + c.forward * distanceFromCamera + c.up * verticalOffset;
            _canvas.transform.position = pos;
            _canvas.transform.rotation = Quaternion.LookRotation(pos - c.position, Vector3.up);
            _placeCamPos = c.position;
            _placeCamFwd = c.forward;
        }

        // ---------------- 答题流程 ----------------

        void ShowQuestion(int index)
        {
            if (index >= questions.Count) { Finish(); return; }

            var q = questions[index];
            _index = index;
            _answered = false;
            _timeLeft = Mathf.Max(1f, timePerQuestion);
            _progressText.text = DrillLocale.T(
                "第 " + (index + 1) + " / " + questions.Count + " 题",
                "Question " + (index + 1) + " / " + questions.Count,
                "문제 " + (index + 1) + " / " + questions.Count);
            _questionText.text = q.question;
            _questionText.color = Color.white;
            _feedbackText.text = "";
            RefreshTimer();

            for (int i = 0; i < _optionButtons.Count; i++)
            {
                bool valid = q.options != null && i < q.options.Length && !string.IsNullOrEmpty(q.options[i]);
                _optionButtons[i].gameObject.SetActive(valid);
                if (valid) _optionLabels[i].text = OptionLetter(i) + ". " + q.options[i];
                _optionButtons[i].interactable = true;
                _optionButtons[i].image.color = new Color(0.16f, 0.38f, 0.62f, 1f);
            }
        }

        void RefreshTimer()
        {
            if (_timerText != null)
                _timerText.text = DrillLocale.T(
                    "剩余 " + Mathf.CeilToInt(Mathf.Max(0f, _timeLeft)) + " 秒",
                    Mathf.CeilToInt(Mathf.Max(0f, _timeLeft)) + " s left",
                    "남은 시간 " + Mathf.CeilToInt(Mathf.Max(0f, _timeLeft)) + "초");

            if (_timerFill != null)
            {
                float k = timePerQuestion > 0f ? Mathf.Clamp01(_timeLeft / timePerQuestion) : 0f;
                _timerFill.fillAmount = k;
                _timerFill.color = k > 0.5f
                    ? new Color(0.25f, 0.75f, 0.95f, 1f)
                    : (k > 0.25f ? new Color(1f, 0.75f, 0.25f, 1f) : new Color(0.9f, 0.25f, 0.25f, 1f));
            }
        }

        static string OptionLetter(int i) => i == 0 ? "A" : (i == 1 ? "B" : (i == 2 ? "C" : "D"));

        void OnOptionClicked(int optionIndex)
        {
            if (!IsOpen || _answered) return;
            if (_index >= questions.Count) return;

            var q = questions[_index];
            _answered = true;

            for (int i = 0; i < _optionButtons.Count; i++) _optionButtons[i].interactable = false;

            if (optionIndex == q.correctIndex)
            {
                CorrectCount++;
                onCorrectChanged?.Invoke(CorrectCount);
                _optionButtons[optionIndex].image.color = new Color(0.15f, 0.65f, 0.30f, 1f);
                _feedbackText.text = DrillLocale.T("回答正确！", "Correct!", "정답입니다!")
                    + (string.IsNullOrEmpty(q.explanation) ? "" : q.explanation);
                _feedbackText.color = Color.green;
                Play("Sounds/SFX/quiz_correct");
            }
            else
            {
                _optionButtons[optionIndex].image.color = new Color(0.75f, 0.2f, 0.2f, 1f);
                if (q.correctIndex >= 0 && q.correctIndex < _optionButtons.Count)
                    _optionButtons[q.correctIndex].image.color = new Color(0.15f, 0.65f, 0.30f, 1f);
                _feedbackText.text = DrillLocale.T("回答错误。", "Wrong.", "오답입니다.")
                    + (teachOnWrong && !string.IsNullOrEmpty(q.explanation) ? q.explanation : "");
                _feedbackText.color = teachOnWrong ? new Color(1f, 0.8f, 0.4f) : Color.red;
                Play("Sounds/SFX/quiz_wrong");
            }

            if (_timerText != null) _timerText.text = DrillLocale.T("已作答", "Answered", "답변 완료");
            ScheduleAdvance();
        }

        void OnTimeOut()
        {
            if (_answered) return;
            _answered = true;
            var q = _index < questions.Count ? questions[_index] : null;

            for (int i = 0; i < _optionButtons.Count; i++) _optionButtons[i].interactable = false;
            if (q != null && q.correctIndex >= 0 && q.correctIndex < _optionButtons.Count)
                _optionButtons[q.correctIndex].image.color = new Color(0.15f, 0.65f, 0.30f, 1f);

            _feedbackText.text = DrillLocale.T("超时！本题计为答错。", "Time out — counted as wrong.", "시간 초과 — 오답 처리됩니다.")
                + (q != null && !string.IsNullOrEmpty(q.explanation) ? q.explanation : "");
            _feedbackText.color = new Color(1f, 0.55f, 0.35f);
            Play("Sounds/SFX/quiz_wrong");
            if (_timerText != null) _timerText.text = DrillLocale.T("已作答", "Answered", "답변 완료");
            ScheduleAdvance();
        }

        void ScheduleAdvance()
        {
            _advanceTimer = Mathf.Max(0.01f, advanceDelay);
        }

        void Finish()
        {
            int total = QuestionCount;
            bool pass = total > 0 && CorrectCount >= PassCorrectCount;
            Passed = pass;
            Failed = !pass;

            _progressText.text = DrillLocale.T("答题结束", "Quiz finished", "퀴즈 종료");
            _questionText.text = pass
                ? DrillLocale.T(
                    "通过！答对 " + CorrectCount + " / " + total + " 题，已达到 " + Mathf.RoundToInt(passRatio * 100f) + "% 的要求。",
                    "Passed: " + CorrectCount + " / " + total + " correct — reached " + Mathf.RoundToInt(passRatio * 100f) + "%.",
                    "통과: " + CorrectCount + " / " + total + " 정답 — 기준 " + Mathf.RoundToInt(passRatio * 100f) + "% 도달.")
                : DrillLocale.T(
                    "未通过：答对 " + CorrectCount + " / " + total + " 题，需要至少 " + PassCorrectCount +
                      " 题（" + Mathf.RoundToInt(passRatio * 100f) + "%）。右键单击灭火器可重新答题。",
                    "Failed: " + CorrectCount + " / " + total + " correct; need at least " + PassCorrectCount +
                      " (" + Mathf.RoundToInt(passRatio * 100f) + "%). Right-click the extinguisher to retry.",
                    "미통과: " + CorrectCount + " / " + total + " 정답; 최소 " + PassCorrectCount +
                      "문제(" + Mathf.RoundToInt(passRatio * 100f) + "%) 필요. 소화기를 우클릭해 재응시하세요.");
            _questionText.color = pass ? new Color(0.5f, 0.95f, 0.55f) : new Color(1f, 0.45f, 0.45f);
            _feedbackText.text = "";
            for (int i = 0; i < _optionButtons.Count; i++) _optionButtons[i].gameObject.SetActive(false);

            if (pass)
            {
                Play("Sounds/SFX/quiz_correct");
                onPassed?.Invoke();
            }
            else
            {
                Play("Sounds/SFX/quiz_wrong");
                onFailed?.Invoke();
            }

            // 结果页不再显示「剩余 10 秒」，避免和“答题结束”自相矛盾
            if (_timerText != null) _timerText.text = DrillLocale.T("本轮结束", "Round finished", "라운드 종료");
            if (_timerFill != null) _timerFill.fillAmount = 0f;

            // 结果停留一会儿再自动收起（AdvanceTime 里推进，便于自检）
            _finished = true;
            _closeTimer = Mathf.Max(0.01f, resultDwell);
        }

        void Play(string resourcePath)
        {
            var clip = Resources.Load<AudioClip>(resourcePath);
            if (clip == null) return;
            if (_src == null) _src = GetComponent<AudioSource>();
            if (_src != null) _src.PlayOneShot(clip, 0.7f);
            else AudioSource.PlayClipAtPoint(clip, transform.position, 0.7f);
        }
    }
}
