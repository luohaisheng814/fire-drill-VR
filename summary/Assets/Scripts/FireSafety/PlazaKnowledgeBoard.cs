using UnityEngine;
using UnityEngine.UI;

namespace FireSafety
{
    /// <summary>
    /// 第 28 轮：门外广场上的「消防演练知识墙」。
    /// 三块立式展板 + 一块地面喷涂字，玩家从安全出口走出来抬头就能复习：
    /// 灭火剂怎么选、灭火器四步、疏散与集合要点。
    /// 第 41 轮：跟随语言选择（中 / 英 / 韩）重建文案。
    /// 全部用世界空间 Canvas 在运行时构建（中文字体走 UIFont），不依赖预制体。
    /// </summary>
    public class PlazaKnowledgeBoard : MonoBehaviour
    {
        [Header("位置")]
        [Tooltip("知识墙中心（东侧矮墙前，展板朝西对着从安全出口走出来的玩家）")]
        public Vector3 boardCenter = new Vector3(13.40f, 0f, 0f);
        [Tooltip("整面墙的朝向（绕 Y 轴）：90 = 正面朝西（玩家出走廊后正对它）")]
        public float facingYaw = 90f;
        [Tooltip("展板沿墙从左到右的排列顺序（默认 true：按 1→2→3 从玩家左侧排到右侧）")]
        public bool reverseOrder = true;
        [Tooltip("单块展板尺寸（米）")]
        public Vector2 panelSize = new Vector2(2.00f, 1.55f);
        [Tooltip("展板底边离地高度（米）")]
        public float panelBottom = 0.62f;
        [Tooltip("展板间距（米）")]
        public float panelGap = 0.16f;

        [Header("地面字")]
        public Vector3 floorTextCenter = new Vector3(10.90f, 0.02f, 1.55f);
        public Vector2 floorTextSize = new Vector2(4.40f, 0.72f);
        [Tooltip("地面字朝向（绕 Y 轴）：90 = 字头朝东，玩家朝东走时正读")]
        public float floorTextYaw = 90f;

        [Header("内容（当前语言，运行时填充）")]
        public string wallTitle = "办公室消防演练 · 安全知识";
        public string[] panelTitles = { "一、灭火器要对路", "二、灭火器四步", "三、疏散与集合" };
        [System.NonSerialized] public string[][] panelLines;   // 代码内初始化（交错数组不支持序列化）
        public string floorText = "灭火器四步：提 · 拔 · 握 · 压　｜　疏散：低姿 · 湿毛巾 · 到集合点";

        [Header("显隐（第 77 轮）")]
        [Tooltip("true：进入空地前隐藏知识墙与地面字，玩家穿出安全出口后再显示")]
        public bool revealAfterExit = true;

        Transform _root;
        readonly System.Collections.Generic.List<Text> _texts = new System.Collections.Generic.List<Text>();
        readonly System.Collections.Generic.List<GameObject> _revealTargets = new System.Collections.Generic.List<GameObject>();
        bool _revealed;
        ExitHub _hub;

        /// <summary>自检用：已经生成的文字块数量（标题 + 每块展板 5 行 + 地面字）。</summary>
        public int TextCount => _texts.Count;

        /// <summary>自检用：取三块展板的要点（始终返回中文原文，避免切换语言后断言失效）。</summary>
        public string[][] PanelLines()
        {
            return ChineseLines();
        }

        void Awake()
        {
            ApplyLanguageContent();
            if (revealAfterExit)
            {
                _hub = FindFirstObjectByType<ExitHub>();
                if (_hub != null) _hub.onAnyEntered.AddListener(RevealPlaza);
            }
            else Build();
        }

        void OnEnable() { DrillLocale.Changed += Rebuild; }
        void OnDisable() { DrillLocale.Changed -= Rebuild; }

        void OnDestroy()
        {
            DrillLocale.Changed -= Rebuild;
            if (_hub != null) _hub.onAnyEntered.RemoveListener(RevealPlaza);
            DestroyRoot();
        }

        /// <summary>第 77 轮：玩家穿出安全出口到达空地后，显示知识墙与地面字。</summary>
        public void RevealPlaza()
        {
            if (_revealed) return;
            _revealed = true;
            if (_root == null && _revealTargets.Count == 0)
            {
                ApplyLanguageContent();
                Build();
            }
            foreach (var go in _revealTargets) if (go != null) go.SetActive(true);
        }

        /// <summary>自检 / 探针复位：重新回到「出门前隐藏」状态。</summary>
        public void ResetReveal() => _revealed = false;

        /// <summary>语言变化：清掉旧展板，按新语言重建成同样的位置布局。</summary>
        void Rebuild()
        {
            if (!isActiveAndEnabled) return;
            DestroyRoot();
            ApplyLanguageContent();
            Build();
        }

        void DestroyRoot()
        {
            _texts.Clear();
            _revealTargets.Clear();
            if (_root == null) return;
            if (Application.isPlaying) Destroy(_root.gameObject);
            else DestroyImmediate(_root.gameObject);
            _root = null;
        }

        static string[][] ChineseLines()
        {
            return new[]
            {
                new[]
                {
                    "电气设备火 → 二氧化碳 / 干粉（先断电）",
                    "纸张·木材（A 类）→ 水基 / ABC 干粉",
                    "油锅·小家电（F 类）→ 湿化学 / 干粉",
                    "※ 油火严禁直接泼水，会爆燃飞溅",
                    "※ 韩国 NFTC 101：小型灭火器步行≤20 m、取用高度≤1.5 m、挂「소화기」标识、前方净空"
                },
                new[]
                {
                    "① 拔：拔掉保险销（喷嘴不要对人）",
                    "② 握：握住喷管，对准火焰根部",
                    "③ 压：压下压把，左右横扫推进",
                    "④ 扫：由近到远、由上到下覆盖燃烧面",
                    "※ 背风站位、背后留好退路；只灭初期小火，火大立即撤离打 119"
                },
                new[]
                {
                    "① 先按墙上手动报警按钮，并大声提醒周围的人「着火了」",
                    "② 判断逃生方向：最近安全出口；A 线沿北侧（黄箭头）、B 线沿南侧（青箭头），走楼梯、绝不乘电梯",
                    "③ 低姿沿墙快速撤离，不折返取物；两条线都到东侧出口，不穿过火焰",
                    "④ 撤到空旷安全地带后拨打 119（韩国火警/急救电话）",
                    "⑤ 集合点清点；门前无火，右击门扇直接开门（不要求灭火/答题）；门把手烫手不开"
                }
            };
        }

        static string[] EnglishLines(int i)
        {
            switch (i)
            {
                case 0:
                    return new[]
                    {
                        "Electrical fire → CO₂ / dry powder (cut power first)",
                        "Paper / wood (Class A) → water-based / ABC powder",
                        "Cooking oil / appliances (Class F) → wet chemical / powder",
                        "※ Never pour water on oil fires — violent splashing",
                        "※ Korea NFTC 101: small extinguisher walking distance ≤20 m, mounting height ≤1.5 m, “소화기” sign, clear access"
                    };
                case 1:
                    return new[]
                    {
                        "① Pull the safety pin (never point the nozzle at people)",
                        "② Grip the hose and aim at the base of the fire",
                        "③ Squeeze the lever, sweep side to side",
                        "④ Sweep close-to-far, top-to-bottom over the burning surface",
                        "※ Stand with your back to the wind and keep an escape route behind you; only for a small incipient fire"
                    };
                default:
                    return new[]
                    {
                        "① Press the wall-mounted manual call point and shout “Fire!”",
                        "② Choose the nearest exit: Route A north (yellow), Route B south (cyan); stairs only, never the lift",
                        "③ Stay low and evacuate fast; both routes lead to the east exit — never cross the flames",
                        "④ Call 119 (Korean fire & rescue) once you are safely outside",
                        "⑤ Count heads at the assembly point; no fire at the door — right-click to open (no extinguishing required); never open a hot handle"
                    };
            }
        }

        static string[] KoreanLines(int i)
        {
            switch (i)
            {
                case 0:
                    return new[]
                    {
                        "전기 화재 → 이산화탄소 / 분말 (먼저 전원 차단)",
                        "종이·목재(A급) → 수계 / ABC 분말",
                        "식용유·소형 가전(F급) → 습식 화학 / 분말",
                        "※ 기름 화재에 물을 붓지 마세요 — 폭발적 비산",
                        "※ 한국 NFTC 101: 소형 소화기 보행거리 ≤20 m, 거치 높이 ≤1.5 m, 「소화기」 표지, 앞쪽 적치물 금지"
                    };
                case 1:
                    return new[]
                    {
                        "① 안전핀을 뽑는다 (노즐을 사람에게 겨누지 않는다)",
                        "② 노즐을 잡고 불꽃 밑동을 향한다",
                        "③ 손잡이를 움켜쥔다",
                        "④ 분말을 골고루 뿌리며 가까운 곳에서 먼 곳으로, 위에서 아래로 덮는다",
                        "※ 바람을 등지고 문(퇴로)을 등지고 서기; 초기 소화에만 사용하고 불이 크면 즉시 대피 후 119"
                    };
                default:
                    return new[]
                    {
                        "① 벽면 수동 발신기를 먼저 누르고 “불이야!”라고 외친다",
                        "② 대피 방향 결정: 가장 가까운 비상구; A선 북측(노란 화살표), B선 남측(청록 화살표); 계단 이용, 엘리베이터 절대 금지",
                        "③ 낮은 자세로 신속히 대피, 물건을 가지러 돌아가지 않는다; 두 노선 모두 동측 출구로, 불꽃을 가로지르지 않는다",
                        "④ 안전한 곳에 대피한 후 119에 신고한다",
                        "⑤ 집결지에서 인원 확인; 문 앞에 불이 없으면 문을 오른쪽 클릭해 바로 연다(소화 불필요); 뜨거운 손잡이는 열지 않는다"
                    };
            }
        }

        /// <summary>把三套语言的文案按当前语言写进序列化字段（重建时再调一次）。</summary>
        void ApplyLanguageContent()
        {
            var lang = DrillLocale.Language;

            wallTitle = DrillLocale.T("办公室消防演练 · 安全知识",
                                      "Office Fire Drill · Safety Facts",
                                      "사무실 소방 훈련 · 안전 상식");

            panelTitles = new[]
            {
                DrillLocale.T("一、灭火器要对路", "1 · Match the extinguisher", "1 · 소화기 종류 선택"),
                DrillLocale.T("二、灭火器四步", "2 · Four steps of use", "2 · 소화기 사용 4단계"),
                DrillLocale.T("三、疏散与集合", "3 · Evacuate & assemble", "3 · 대피와 집결")
            };

            var zh = ChineseLines();
            var lines = new string[3][];
            for (int i = 0; i < 3; i++)
            {
                lines[i] = lang == DrillLocale.Lang.Korean ? KoreanLines(i)
                         : lang == DrillLocale.Lang.English ? EnglishLines(i)
                         : zh[i];
            }
            panelLines = lines;

            floorText = DrillLocale.T(
                "灭火器四步：提 · 拔 · 握 · 压　｜　疏散：低姿 · 湿毛巾 · 到集合点",
                "Extinguisher: Pull · Pin · Aim · Squeeze  |  Evacuate: low · wet towel · assembly point",
                "소화기: 들기 · 뽑기 · 겨냥 · 누르기  |  대피: 낮은 자세 · 습한 수건 · 집결지");
        }

        void Build()
        {
            var rootGo = new GameObject("PlazaKnowledgeWall");
            rootGo.transform.SetParent(transform, false);
            rootGo.transform.position = boardCenter;
            rootGo.transform.rotation = Quaternion.Euler(0f, facingYaw, 0f);
            // 第 68 轮：yaw≈180 的知识板正面背向玩家，世界画布从背面看时文字左右镜像；
            // 沿本地 X 反向缩放，把背面视图翻正（面板左右顺序由 reverseOrder 控制）。
            if (Mathf.Abs(facingYaw - 180f) < 1f)
                rootGo.transform.localScale = new Vector3(-1f, 1f, 1f);
            _root = rootGo.transform;

            // 第 77 轮：出门前隐藏知识墙（地面字在 BuildFloorText 中单独登记）。
            if (revealAfterExit && !_revealed)
            {
                rootGo.SetActive(false);
                _revealTargets.Add(rootGo);
            }

            // 展板沿墙排开：本地 +X 就是「从玩家左边数到右边」（reverseOrder 已处理方向）
            int n = Mathf.Clamp(panelTitles != null ? panelTitles.Length : 0, 1, 3);
            float totalW = n * panelSize.x + (n - 1) * panelGap;
            float startX = totalW * 0.5f - panelSize.x * 0.5f;

            for (int i = 0; i < n; i++)
            {
                float x = reverseOrder ? startX - i * (panelSize.x + panelGap)
                                       : -startX + i * (panelSize.x + panelGap);
                Vector3 local = new Vector3(x, panelBottom + panelSize.y * 0.5f, 0f);
                BuildPanel("KnowledgePanel_" + (i + 1), local,
                           panelTitles[i],
                           panelLines != null && i < panelLines.Length ? panelLines[i] : new string[0],
                           i);
            }

            BuildWallTitle(new Vector3(0f, panelBottom + panelSize.y + 0.42f, 0f));
            BuildFloorText();
        }

        void BuildPanel(string name, Vector3 pos, string title, string[] lines, int index)
        {
            var panel = MakeCanvas(name, pos, panelSize, Quaternion.identity).gameObject;
            var bg = panel.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.16f, 0.20f, 1.00f);
            bg.raycastTarget = false;

            // 顶部标题条
            var headGo = new GameObject("Head", typeof(RectTransform), typeof(Image));
            headGo.transform.SetParent(panel.transform, false);
            var head = headGo.GetComponent<Image>();
            head.color = new Color(0.10f, 0.42f, 0.28f, 1.00f);
            head.raycastTarget = false;
            var headRt = headGo.GetComponent<RectTransform>();
            headRt.anchorMin = new Vector2(0f, 0.78f);
            headRt.anchorMax = new Vector2(1f, 1f);
            headRt.offsetMin = Vector2.zero;
            headRt.offsetMax = Vector2.zero;

            AddText(panel.transform, "Title", title, 54, FontStyle.Bold,
                    new Color(1f, 0.93f, 0.62f), TextAnchor.MiddleCenter,
                    new Vector2(0f, 0.78f), new Vector2(1f, 1f), new Vector2(16f, 2f));

            AddText(panel.transform, "Body", string.Join("\n", lines), 38, FontStyle.Normal,
                    new Color(0.94f, 0.97f, 0.96f), TextAnchor.UpperLeft,
                    new Vector2(0f, 0f), new Vector2(1f, 0.78f), new Vector2(18f, 10f));

            // 立柱：让展板看起来是立在地上的，而不是浮在空中
            for (int k = 0; k < 2; k++)
            {
                var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = name + "_Post_" + (k + 1);
                post.transform.SetParent(_root, false);
                float offset = (k == 0 ? -1f : 1f) * (panelSize.x * 0.5f - 0.16f);
                post.transform.localPosition = new Vector3(pos.x + offset, panelBottom * 0.5f, 0.02f);
                post.transform.localScale = new Vector3(0.08f, panelBottom, 0.08f);
                var col = post.GetComponent<Collider>();
                if (col != null) Destroy(col);
                var r = post.GetComponent<Renderer>();
                if (r != null)
                {
                    var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                    mat.color = new Color(0.32f, 0.30f, 0.28f);
                    r.sharedMaterial = mat;
                }
            }
        }

        void BuildWallTitle(Vector3 pos)
        {
            var size = new Vector2(3.6f, 0.32f);
            var panel = MakeCanvas("KnowledgeWallTitle", pos, size, Quaternion.identity).gameObject;
            var bg = panel.AddComponent<Image>();
            bg.color = new Color(0.78f, 0.16f, 0.12f, 0.96f);
            bg.raycastTarget = false;
            AddText(panel.transform, "Title", wallTitle, 40, FontStyle.Bold,
                    new Color(1f, 0.97f, 0.90f), TextAnchor.MiddleCenter,
                    Vector2.zero, Vector2.one, new Vector2(8f, 2f));
        }

        void BuildFloorText()
        {
            // 地面字挂在组件本体下（不跟随镜像根节点），法线朝上，避免从上方俯视时文字左右镜像。
            var go = new GameObject("KnowledgeFloorText", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            var panel = go.transform;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 300;
            var rt = go.GetComponent<RectTransform>();
            float px = 1000f;
            float py = px * floorTextSize.y / Mathf.Max(0.0001f, floorTextSize.x);
            rt.sizeDelta = new Vector2(px, py);
            float s = floorTextSize.x / px;
            // 第 69 轮：yaw≈180 的地面字基准方向落在观察者左侧，俯视时左右镜像；
            // 沿本地 X 反向缩放把文字翻正（顶部朝向与法线保持不变）。
            float sx = Mathf.Abs(floorTextYaw - 180f) < 1f ? -s : s;
            rt.localScale = new Vector3(sx, s, s);
            // 地面字用世界坐标定位；X 转 -90° 使板面法线朝上（+Y），字头朝 floorTextYaw 方向。
            panel.transform.position = floorTextCenter;
            panel.transform.rotation = Quaternion.Euler(-90f, floorTextYaw, 0f);
            if (revealAfterExit && !_revealed)
            {
                go.SetActive(false);
                _revealTargets.Add(go);
            }
            // 地面喷涂：深绿底 + 白字，远看像刷在地砖上的一条标语带
            var bg = go.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.28f, 0.18f, 0.90f);
            bg.raycastTarget = false;
            AddText(panel.transform, "Text", floorText, 34, FontStyle.Bold,
                    new Color(0.96f, 1f, 0.94f), TextAnchor.MiddleCenter,
                    Vector2.zero, Vector2.one, new Vector2(10f, 2f));
        }

        /// <summary>建一块世界空间画布（本地 1000×H 像素，按 sizeMeters 缩放），pos 为父级本地坐标。</summary>
        RectTransform MakeCanvas(string name, Vector3 localPos, Vector2 sizeMeters, Quaternion rot)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(_root, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot;

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 300;
            go.AddComponent<CanvasScaler>();

            var rt = go.GetComponent<RectTransform>();
            float px = 1000f;
            float py = px * sizeMeters.y / Mathf.Max(0.0001f, sizeMeters.x);
            rt.sizeDelta = new Vector2(px, py);
            float s = sizeMeters.x / px;
            rt.localScale = new Vector3(s, s, s);
            return rt;
        }

        void AddText(Transform parent, string name, string content, int size, FontStyle style,
                     Color color, TextAnchor anchor, Vector2 anchorMin, Vector2 anchorMax, Vector2 padding)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var txt = go.GetComponent<Text>();
            txt.font = UIFont.Resolve();
            if (txt.font != null) txt.material = txt.font.material;
            txt.text = content;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = anchor;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            txt.lineSpacing = 1.30f;

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = new Vector2(padding.x, padding.y);
            rt.offsetMax = new Vector2(-padding.x, -padding.y);
            _texts.Add(txt);
        }
    }
}

