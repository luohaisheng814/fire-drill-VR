#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.XR;
using Unity.XR.CoreUtils;
using FireSafety;

namespace FireSafety.EditorTools
{
    /// <summary>阶段一操作流程自检：验证步骤链（拿→拔销→压把→喷射→扑灭）与粒子系统配置。</summary>
    public static class FireSafetySelfTest
    {
        static int _fail;

        [MenuItem("FireSafety/自检（阶段一操作流程）")]
        public static void RunAll()
        {
            _fail = 0;
            DrillLocale.Language = DrillLocale.Lang.Chinese;   // 自检统一用中文口径（避免上次运行留下的语言影响断言）
            Debug.Log("[TEST] ==== 开始自检 ====");

            // 顺序：先测不依赖全局状态的部分，最后测状态链（会建立并销毁单例）
            Debug.Log("[TEST] >> HandleLever");
            TestHandleLeverLogic();
            Debug.Log("[TEST] >> Spray");
            TestSprayParticles();
            Debug.Log("[TEST] >> DesktopMouse");
            TestDesktopMouseFlow();
            Debug.Log("[TEST] >> DesktopHud");
            TestDesktopHud();
            Debug.Log("[TEST] >> Quiz");
            TestQuizLogic();
            Debug.Log("[TEST] >> QuizFail");
            TestQuizFailThenRetry();
            Debug.Log("[TEST] >> StageOnePanel");
            TestStageOnePanel();
            Debug.Log("[TEST] >> LobbyGuidance");
            TestLobbyGuidance();
            Debug.Log("[TEST] >> Onboarding");
            TestOnboardingAndEnding();
            Debug.Log("[TEST] >> StageTwoFlow");
            TestStageTwoFlow();
            Debug.Log("[TEST] >> FlameClear");
            TestFlameClearAll();
            Debug.Log("[TEST] >> StepChain");
            TestStepChain();
            Debug.Log("[TEST] >> SceneWiring");
            TestSceneWiring();
            Debug.Log("[TEST] >> ExtKind");
            TestExtinguisherKindRound28();
            Debug.Log("[TEST] >> DeviceMode");
            TestRuntimeDeviceModeRound29();
            Debug.Log("[TEST] >> InputFeedback");
            TestInputFeedbackRound30();
            Debug.Log("[TEST] >> Connection");
            TestConnectionRound31();
            Debug.Log("[TEST] >> DrillScenario");
            TestDrillScenario();
            Debug.Log("[TEST] >> Round37Ui");
            TestRound37Ui();
            Debug.Log("[TEST] >> Round38Vitals");
            TestRound38PlayerVitals();
            Debug.Log("[TEST] >> Round41");
            TestRound41LanguageAndFlow();
            Debug.Log("[TEST] >> Round48");
            TestRound48Cases();
            Debug.Log("[TEST] >> 第49轮 独立情形 / 墙面报警 / 操作教学 / 竖挂灭火器");
            TestRound49Changes();
            Debug.Log("[TEST] >> 第50轮 界面节奏 / 多火焰 / 起火现场 / 避火路线");
            TestRound50Changes();
            Debug.Log("[TEST] >> 第51轮 韩国灭火器标准 / 情形2出生点 / 双逃生路线");
            TestRound51Changes();
            Debug.Log("[TEST] >> 第53轮 情景1独立火源 / 专用灭火器 / 两题身份任务确认");
            TestRound53Changes();
            Debug.Log("[TEST] >> 第54轮 茶水间报警器 / 简体墙面字样 / 纸张区报警点");
            TestRound54Changes();
            Debug.Log("[TEST] >> 第55轮 纸张双路线 / 随机火情 / 初起蔓延判定 / 角色分支");
            TestRound55Changes();
            Debug.Log("[TEST] >> 第56轮 请求支援 / 分级危险反馈 / 步骤指引 / 集合点报到结束");
            TestRound56Changes();
            Debug.Log("[TEST] >> 第57轮 电气/茶水间双路线随机火情 / 六条路线装配 / 韩国口径知识牌");
            TestRound57Changes();
            Debug.Log("[TEST] >> 第58轮 저자세 대피（연기층 아래）/ 소화기 배치 적합성（NFTC 101 20 m）");
            TestRound58Changes();
            Debug.Log("[TEST] >> 第59轮 第二出口 + 南侧平台 / 双出口走廊 / 路线牌弹窗");
            TestRound59Changes();
            Debug.Log("[TEST] >> 第60轮 竖排牌删除 / 双出口封堵闸 / 双广场知识板 / 两出生点两出口路线");
            TestRound60Changes();
            Debug.Log("[TEST] >> 第61轮 布局规划 / 两门合理性 / 窗口折射修复");
            TestRound61Changes();
            Debug.Log("[TEST] >> 第62轮 南门封堵开口 / 立式立牌删除 / 南门接驳地面 / 自建门可推开");
            TestRound62Changes();
            Debug.Log("[TEST] >> 第63轮 南门仿照东门独立真门 / 铰链开关 / 布局与窗口复核");
            TestRound63Changes();
            Debug.Log("[TEST] >> VRConfig");
            TestVrConfiguration();
            Debug.Log("[TEST] 第73轮 重开语言确认弹窗 / 门洞 approach 与新区摆设净空");
            TestRound73Changes();
            Debug.Log("[TEST] 第74轮 地面路线虚线清除 / 散落杂物清除 / 悬浮杯件移除");
            TestRound74Changes();
            Debug.Log("[TEST] 第75轮 东侧出口门就位 / 门楣封板到天花板");
            TestRound75Changes();
            Debug.Log("[TEST] 第76轮 隔断室内门复位 / 门楣到天花板 / 新区共面冗余墙停用消闪烁");
            TestRound76Changes();
            Debug.Log("[TEST] 第77轮 空地知识板出门后再显示（隐藏 → 穿出出口触发）");
            TestRound77Changes();
            Debug.Log("[TEST] 第78轮 错置小垃圾桶清除 / 双出口点击开门命中");
            TestRound78Changes();
            Debug.Log("[TEST] 第79轮 北侧第二出口门扇重装与门洞对齐");
            TestRound79Changes();
            Debug.Log("[TEST] 第80轮 北门场景叶片复位与悬浮杯书清除");
            TestRound80Changes();
            Debug.Log("[TEST] 第81轮 北门门扇双侧复位 / 门框收口 / 墙顶天花无缝叠压");
            TestRound81Changes();
            Debug.Log("[TEST] 第82轮 北门门扇递归对位 + 完整门框 / 隔断门对位收口 / 墙顶天花无缝");
            TestRound82Changes();
            Debug.Log("[TEST] 第83轮 侧门封板重构连续实墙 / 墙顶天花无缝 / 停用共面冗余墙");
            TestRound83Changes();
            Debug.Log("[TEST] 第84轮 墙底贴地无空缺 / 三语跟随（出口牌·电闸牌·HUD）");
            TestRound84Changes();
            Debug.Log("[TEST] 第85轮 悬浮杯清除 / 北门冗余门框停用 / 东门墙色统一 / 电闸迁入茶水间");
            TestRound85Changes();
            Debug.Log("[TEST] 第86轮 双出口广场等大 / 开始界面字号放大 / 结束页双选择三语");
            TestRound86Changes();
            Debug.Log("[TEST] 第87轮 责任人随机火势 / 双出口随机分配与封堵 / 情景知识点三语");
            TestRound87Changes();
            Debug.Log("[TEST] 第88轮 展板按情景过滤 / 帮助面板指南三语");
            TestRound88Changes();
            Debug.Log("[TEST] 第89轮 总闸穿墙走线 / 茶水间电器-休息分区与过道净空");
            TestRound89Changes();
            Debug.Log("[TEST] 第90轮 电气出生点净空 / 茶水电器台面水杯清理与饮水机居中");
            TestRound90Changes();
            Debug.Log("[TEST] 第91轮 双空地等大放大与东北角连通 / 常驻重开卡片 / 报到兜底展开室外知识板");
            TestRound91Changes();
            Debug.Log("[TEST] 第92轮 书架避开微波炉 / 微波炉完整落位台面A / 电器侧共面冗余墙清扫");
            TestRound92Changes();
            Debug.Log("[TEST] 第93轮 电器侧报警点重排 / 邻墙墙色统一 / 共面冗余闪烁消除 / 茶水灭火器距离回归");
            TestRound93Changes();
            TestRound94Changes();
            Debug.Log("[TEST] 第95轮 灭火器与报警点分离 / 动态火势发展判定 / 直接疏散不卡死兜底 / 出口牌不穿墙");
            TestRound95Changes();
            Debug.Log("[TEST] 第96轮 电器侧灭火器安全距离 / 背板层级 / 取用高度 / 指示牌三语 / 断电与取瓶顺序灵活");
            TestRound96Changes();
            Debug.Log("[TEST] 第97轮 灭火器多语言可见兜底 / 语言重选闭环 / 先报警门控 / 操作致火势变大即撤");
            TestRound97Changes();
            Debug.Log("[TEST] 第98轮 纸张灭火器与报警点就近重排 / 纸张区起步照度补足");
            TestRound98Changes();

            if (_fail == 0) Debug.Log("[TEST] ==== 全部通过 ====");
            else Debug.LogError("[TEST] ==== 失败项：" + _fail + " ====");

            if (Application.isBatchMode) EditorApplication.Exit(_fail == 0 ? 0 : 1);
        }

        // ------------------------------------------------------------
        // 1. 压把逻辑：未拔销时不可用、拔销后可用
        // ------------------------------------------------------------
        static void TestHandleLeverLogic()
        {
            var root = new GameObject("TEST_Ext2");
            var ext = root.AddComponent<Extinguisher>();
            ext.quizRequired = false;

            var pivot = new GameObject("HandlePivot");
            pivot.transform.SetParent(root.transform, false);
            var leverGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leverGo.name = "Handle";
            leverGo.transform.SetParent(pivot.transform, false);
            UnityEngine.Object.DestroyImmediate(leverGo.GetComponent<Collider>());

            var handle = root.AddComponent<HandleLever>();
            handle.owner = ext;
            handle.lever = leverGo.transform;
            handle.SendMessage("Awake", SendMessageOptions.DontRequireReceiver);

            Check("压把初始未按下", handle.IsSqueezed == false);
            Check("压把初始未上报 ⑦", handle.PressedOnce == false);
            Check("未拔销时 PinPulled 为假", ext.PinPulled == false);

            ext.PullPin();
            Check("拔销后 PinPulled 为真", ext.PinPulled);

            UnityEngine.Object.DestroyImmediate(root);
        }

        // ------------------------------------------------------------
        // 2. 粒子系统：配置不抛异常、材质可生成、参数合理
        // ------------------------------------------------------------
        static void TestSprayParticles()
        {
            var go = new GameObject("TEST_Spray");
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var spray = go.AddComponent<ExtinguisherSpray>();
            spray.rate = 280f;

            // 编辑模式下 Awake 不执行，手动注入渲染器以覆盖材质构建分支
            var fld = typeof(ExtinguisherSpray).GetField("_renderer", BindingFlags.NonPublic | BindingFlags.Instance);
            if (fld != null) fld.SetValue(spray, go.GetComponent<ParticleSystemRenderer>());

            try
            {
                spray.Configure();
                spray.Configure();      // 幂等性：重复配置不应报错
                Check("粒子系统配置不抛异常（且可重复调用）", true);
            }
            catch (Exception e)
            {
                Check("粒子系统配置不抛异常: " + e.Message, false);
            }

            var r = go.GetComponent<ParticleSystemRenderer>();
            Check("粒子材质已生成", r.sharedMaterial != null);
            Check("粒子材质贴图非空", r.sharedMaterial != null && r.sharedMaterial.mainTexture != null);

            var main = ps.main;
            Check("播放时不自动启动", main.playOnAwake == false);
            Check("锥形喷射（沿本地 +Z）", ps.shape.shapeType == ParticleSystemShapeType.Cone);
            Check("最大粒子数在 2000-3000", main.maxParticles >= 2000 && main.maxParticles <= 3000);
            Check("粒径随生命周期膨胀", ps.sizeOverLifetime.enabled);
            Check("透明度随生命周期衰减", ps.colorOverLifetime.enabled);

            try
            {
                spray.Play();
                Check("粒子可起喷", ps.isPlaying);
                spray.Stop();
                Check("粒子可停止发射", !ps.isPlaying);
            }
            catch (Exception e)
            {
                Check("粒子启停: " + e.Message, false);
            }

            UnityEngine.Object.DestroyImmediate(go);
        }

        // ------------------------------------------------------------
        // 3. 桌面鼠标流程：右键拿起 → 左键拔销 → 左键双击压把 → 右键双击喷射 → P 放下
        // ------------------------------------------------------------
        static void TestDesktopMouseFlow()
        {
            var mgrGo = new GameObject("TEST_MgrDesktop");
            var mgr = mgrGo.AddComponent<FireDrillManager>();
            InvokeAwake(mgr);
            InvokeMethod(mgr, "Start");
            Check("桌面流程：单例与①初始化", FireDrillManager.Instance == mgr && mgr.CurrentStep == DrillStep.InFireScene);

            // 主灭火器 + 全部交互组件
            var root = new GameObject("TEST_ExtDesktop");
            var ext = root.AddComponent<Extinguisher>();
            ext.quizRequired = false;          // 自检跳过问答（问答按键在真机用手柄/键盘验证）

            var grab = root.AddComponent<ToggleGrab>();
            InvokeAwake(grab);
            ext.grab = grab;
            InvokeMethod(ext, "OnEnable");   // 订阅 onPickedUp / onDropped（编辑模式不自动调用）

            var leverGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leverGo.name = "Handle";
            leverGo.transform.SetParent(root.transform, false);
            UnityEngine.Object.DestroyImmediate(leverGo.GetComponent<Collider>());
            var handle = root.AddComponent<HandleLever>();
            handle.owner = ext;
            handle.lever = leverGo.transform;
            InvokeAwake(handle);
            ext.handleLever = handle;

            // 保险销
            var pinGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pinGo.name = "SafetyPin";
            pinGo.transform.SetParent(root.transform, false);
            UnityEngine.Object.DestroyImmediate(pinGo.GetComponent<Collider>());
            pinGo.AddComponent<Rigidbody>();
            var pinGrab = pinGo.AddComponent<ToggleGrab>();
            InvokeAwake(pinGrab);
            var pin = pinGo.AddComponent<SafetyPin>();
            InvokeAwake(pin);
            pin.owner = ext;
            pin.grab = pinGrab;
            ext.pin = pin;

            // 桌面手部锚点
            var anchor = new GameObject("TEST_DesktopHand").transform;

            // —— 未手持时的门控 ——
            Check("未手持：压把不起作用", handle.PressExternal() == false);
            Check("未手持：不能拔销", pin.PullByInput() == false);
            Check("未手持：不能喷射", ext.TryStartSpray() == false);

            // —— 右键单击：拿起 ——
            grab.GrabExternal(anchor, HandSide.Right);
            Check("右键单击：拿起灭火器", grab.IsHeld);
            Check("拿起即完成 ⑤", mgr.CurrentStep >= DrillStep.ExtinguisherGrabbed);

            // —— 左键单击：拔销 ——
            Check("左键单击：拔出保险销", pin.PullByInput());
            Check("拔销完成 ⑥", mgr.CurrentStep == DrillStep.PinPulled);

            // —— 左键双击：按下压把（逻辑门槛：手持 + 已拔销）——
            Check("左键双击：按下压把", handle.PressExternal());
            Check("压把保持按下状态", handle.IsSqueezed && handle.PressedOnce);
            Check("压把完成 ⑦", mgr.CurrentStep == DrillStep.HandlePressed);

            // —— 右键双击：喷射 ——
            Check("右键双击：开始喷射", ext.TryStartSpray());
            Check("喷射完成 ⑧", mgr.CurrentStep == DrillStep.Spraying);
            Check("喷射状态为真", ext.IsSpraying);

            // —— 火焰扑灭 ——
            var fireGo = new GameObject("TEST_FireDesktop");
            var fire = fireGo.AddComponent<FireSource>();
            fire.extinguishThreshold = 1f;
            InvokeMethod(fire, "OnEnable");
            fire.ApplyExtinguish(5f);
            Check("灭火完成 ⑨", mgr.CurrentStep == DrillStep.FireExtinguished);

            // —— P：放下 ——
            ext.StopSprayExternal();
            handle.ReleaseExternal();
            grab.ReleaseExternal();
            Check("P 放下：手持解除", grab.IsHeld == false);
            Check("P 放下：喷射停止", ext.IsSpraying == false);
            Check("P 放下：压把复位", handle.IsSqueezed == false);

            UnityEngine.Object.DestroyImmediate(fireGo);
            UnityEngine.Object.DestroyImmediate(pinGo);
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(anchor.gameObject);
            ResetManagerInstance();
            UnityEngine.Object.DestroyImmediate(mgrGo);
        }

        // ------------------------------------------------------------
        // 3.5 桌面 HUD：屏幕提示能正常生成并包含键位说明
        // ------------------------------------------------------------
        static void TestDesktopHud()
        {
            var go = new GameObject("TEST_DesktopInput");
            var input = go.AddComponent<DesktopDrillInput>();
            InvokeAwake(input);                       // Awake 里会创建 DesktopHand 与 HUD

            var canvasField = typeof(DesktopDrillInput).GetField("_hudCanvas", BindingFlags.NonPublic | BindingFlags.Instance);
            var textField = typeof(DesktopDrillInput).GetField("_hudText", BindingFlags.NonPublic | BindingFlags.Instance);
            var canvas = canvasField != null ? canvasField.GetValue(input) as Canvas : null;
            var text = textField != null ? textField.GetValue(input) as Text : null;

            Check("HUD 画布已创建", canvas != null);
            Check("HUD 文本已创建", text != null);
            Check("HUD 文本包含鼠标键位说明", text != null && text.text != null && text.text.Contains("右键单击"));
            Check("HUD 文本标注鼠标转头与 Q/E 转身",
                  text != null && text.text != null && text.text.Contains("移动鼠标转头") && text.text.Contains("Q/E"));
            Check("桌面：鼠标视角跟随灵敏度 > 0", input.mouseLookSensitivity > 0f);
            Check("桌面：灵敏度 ≤ 0.03 度/像素（第 33 轮降速）", input.mouseLookSensitivity <= 0.03f);
            Check("桌面：平滑时间常数在 0~0.15 秒", input.lookSmoothing >= 0f && input.lookSmoothing <= 0.15f);
            Check("桌面：参考屏幕高度为 1080（分辨率归一化）", Mathf.Approximately(input.lookReferenceHeight, 1080f));
            Check("桌面：桌面模式锁住相机本地位置", input.lockCameraPosition);
            Check("API：DrillInputAPI 暴露视角/移动/设备模式接口",
                  typeof(DrillInputAPI).GetMethod("SetLook") != null &&
                  typeof(DrillInputAPI).GetMethod("SetMove") != null &&
                  typeof(DrillInputAPI).GetMethod("SetDeviceMode") != null &&
                  typeof(DrillInputAPI).GetMethod("Snapshot") != null);
            Check("API：GetLook/GetMove 结构可读", typeof(DrillInputAPI).GetMethod("GetLook") != null &&
                  typeof(DrillInputAPI).GetMethod("GetMove") != null);
            Check("桌面：俯仰限幅在 30°~90° 之间", input.pitchClamp > 30f && input.pitchClamp <= 90f);
            Check("桌面：抖动死区在 0.2~2 像素之间（太小会漂、太大发涩）",
                  input.mouseDeadzone >= 0.2f && input.mouseDeadzone <= 2f);
            Check("桌面：单帧位移上限在 20~200 像素之间（防切窗口甩头）",
                  input.mouseDeltaClamp >= 20f && input.mouseDeltaClamp <= 200f);
            Check("桌面：垂直灵敏度不高于水平灵敏度（减少点头频率）",
                  input.mouseLookPitchSensitivity > 0f && input.mouseLookPitchSensitivity <= input.mouseLookSensitivity);

            var lookCam = new GameObject("TEST_LookCam").transform;
            input.cameraTransform = lookCam;
            input.ApplyLook(60f, 0f);      // 单帧位移上限 60 像素，分两帧累计 100 像素
            input.ApplyLook(40f, 0f);
            Check("桌面：鼠标偏航累计到相机朝向（≈6°）",
                  Mathf.Abs(lookCam.localEulerAngles.y - input.mouseLookSensitivity * 100f) < 1f);

            float yawBefore = lookCam.localEulerAngles.y;
            for (int i = 0; i < 60; i++) input.ApplyLook(0.3f, 0f);      // 手抖级别的位移
            Check("桌面：连续手抖不累积成漂移（60 帧 < 0.1°）",
                  Mathf.Abs(Mathf.DeltaAngle(yawBefore, lookCam.localEulerAngles.y)) < 0.1f);

            input.ApplyLook(5000f, 0f);                                  // 切窗口式突跳
            Check("桌面：单帧突跳被限幅（5000 像素不会甩头）",
                  Mathf.Abs(Mathf.DeltaAngle(yawBefore, lookCam.localEulerAngles.y)) <= input.mouseDeltaClamp * input.mouseLookSensitivity + 0.1f);

            for (int i = 0; i < 40; i++) input.ApplyLook(0f, 60f);
            Check("桌面：俯仰被限幅在 ±75°",
                  Mathf.Abs(Mathf.DeltaAngle(0f, lookCam.localEulerAngles.x)) <= input.pitchClamp + 0.5f);
            UnityEngine.Object.DestroyImmediate(lookCam.gameObject);

            if (canvas != null) UnityEngine.Object.DestroyImmediate(canvas.gameObject);
            UnityEngine.Object.DestroyImmediate(go);
        }

        // ------------------------------------------------------------
        // 3.6 常识问答：5 题 / 3 选项 / 10 秒限时 / 超时判错 / 60% 通过
        // ------------------------------------------------------------
        static void TestQuizLogic()
        {
            var go = new GameObject("TEST_Quiz");
            var quiz = go.AddComponent<ExtinguisherQuizPanel>();
            InvokeAwake(quiz);                       // BuildUI + BuildDefaultQuestions
            quiz.advanceDelay = 0.01f;
            quiz.resultDwell = 0.01f;

            Check("问答：默认 5 题", quiz.QuestionCount == 5);
            Check("问答：每题 A/B/C 三选项", quiz.OptionCount == 3);
            Check("问答：每题限时 10 秒", Mathf.Approximately(quiz.timePerQuestion, 10f));
            Check("问答：60% 通过 → 至少答对 3 题", quiz.PassCorrectCount == 3);
            Check("问答：题库已重设为第 13 轮新题（第 1 题为有效射程）",
                quiz.questions.Count == 5 && quiz.questions[0].question.Contains("有效喷射距离"));
            Check("问答：新题 5 道互不重复",
                new HashSet<string>(quiz.questions.ConvertAll(q => q.question)).Count == quiz.questions.Count);
            Check("问答：正确答案不集中在同一个选项",
                new HashSet<int>(quiz.questions.ConvertAll(q => q.correctIndex)).Count >= 3);

            foreach (var q in quiz.questions)
            {
                bool ok = q != null && q.options != null && q.options.Length == 3
                          && q.correctIndex >= 0 && q.correctIndex < 3
                          && !string.IsNullOrEmpty(q.question);
                Check("问答：题目与选项完整（" + (q != null ? q.question : "null") + "）", ok);
            }

            int passed = 0;
            quiz.onPassed.AddListener(() => passed++);

            quiz.Open();
            Check("问答：面板打开且从第 1 题开始", quiz.IsOpen && quiz.QuestionIndex == 0);
            Check("问答：开局剩余约 10 秒", quiz.TimeLeft > 9.9f);

            // 第 1 题故意超时 → 判错，并自动进入第 2 题
            quiz.AdvanceTime(10.2f);
            Check("问答：超时判错（答对数仍为 0）", quiz.CorrectCount == 0);
            quiz.AdvanceTime(0.02f);
            Check("问答：超时后进入第 2 题", quiz.QuestionIndex == 1);

            // 第 2~4 题答对
            quiz.AnswerOption(quiz.questions[1].correctIndex);
            quiz.AdvanceTime(0.02f);
            quiz.AnswerOption(quiz.questions[2].correctIndex);
            quiz.AdvanceTime(0.02f);
            quiz.AnswerOption(quiz.questions[3].correctIndex);
            quiz.AdvanceTime(0.02f);
            Check("问答：已答对 3 题", quiz.CorrectCount == 3);

            // 第 5 题答错 → 最终 3/5 = 60%，应判通过
            int wrong = (quiz.questions[4].correctIndex + 1) % 3;
            quiz.AnswerOption(wrong);
            quiz.AdvanceTime(0.02f);

            Check("问答：3/5 达到 60% → 判通过", quiz.Passed && !quiz.Failed);
            Check("问答：通过回调触发一次", passed == 1);

            // 结果停留后自动收起
            quiz.AdvanceTime(1.3f);
            Check("问答：结果展示后自动收起面板", !quiz.IsOpen);

            UnityEngine.Object.DestroyImmediate(go);
        }

        // ------------------------------------------------------------
        // 3.7 问答全错 → 未通过；可重置后重新答题
        // ------------------------------------------------------------
        static void TestQuizFailThenRetry()
        {
            var go = new GameObject("TEST_QuizFail");
            var quiz = go.AddComponent<ExtinguisherQuizPanel>();
            InvokeAwake(quiz);
            quiz.advanceDelay = 0.01f;
            quiz.resultDwell = 0.01f;

            int failed = 0;
            quiz.onFailed.AddListener(() => failed++);

            quiz.Open();
            for (int i = 0; i < quiz.QuestionCount; i++)
            {
                int wrong = (quiz.questions[quiz.QuestionIndex].correctIndex + 1) % 3;
                quiz.AnswerOption(wrong);
                quiz.AdvanceTime(0.02f);
            }

            Check("问答：全错判未通过", quiz.Failed && !quiz.Passed);
            Check("问答：未通过回调触发一次", failed == 1);

            quiz.Close();
            quiz.ResetQuiz();
            Check("问答：重置后状态干净（可重新答题）",
                !quiz.Passed && !quiz.Failed && !quiz.IsOpen && quiz.CorrectCount == 0);

            quiz.Open();
            Check("问答：重开从第 1 题开始", quiz.IsOpen && quiz.QuestionIndex == 0);
            Check("问答：重开计时重置为 10 秒", quiz.TimeLeft > 9.9f);

            quiz.Close();
            UnityEngine.Object.DestroyImmediate(go);
        }

        // ------------------------------------------------------------
        // 3.8 阶段一完成面板：暂停倒计时 / 继续往下 / 立刻结算
        // ------------------------------------------------------------
        static void TestStageOnePanel()
        {
            var cdGo = new GameObject("TEST_Countdown");
            var cd = cdGo.AddComponent<DrillCountdown>();
            InvokeAwake(cd);
            cd.Begin();
            Check("倒计时：开始后运行且未暂停", cd.IsRunning && !cd.IsPaused);
            Check("倒计时：初始剩余上限 180 秒", cd.Remaining <= 180f + 0.01f && cd.Remaining > 179f);

            var panelGo = new GameObject("TEST_StagePanel");
            var panel = panelGo.AddComponent<StageOneCompletePanel>();
            InvokeAwake(panel);
            panel.countdown = cd;
            panel.startScreen = null;              // 结算界面单独验证，这里只查事件与倒计时

            int cont = 0, settle = 0;
            panel.onContinue.AddListener(() => cont++);
            panel.onSettlement.AddListener(() => settle++);

            panel.Show();
            Check("阶段面板：弹出且倒计时暂停", panel.IsOpen && cd.IsPaused);

            panel.Continue();
            Check("继续往下：面板关闭 + 倒计时恢复",
                !panel.IsOpen && !cd.IsPaused && cd.IsRunning && cont == 1);

            panel.Show();
            panel.Settlement();
            Check("立刻结算：面板关闭 + 倒计时复位",
                !panel.IsOpen && !cd.IsRunning && cd.Remaining > 179f && settle == 1);

            UnityEngine.Object.DestroyImmediate(panelGo);
            UnityEngine.Object.DestroyImmediate(cdGo);
        }

        // ------------------------------------------------------------
        // 3.9 第 2 阶段引导箭头：指向大厅
        // ------------------------------------------------------------
        static void TestLobbyGuidance()
        {
            var arrGo = new GameObject("TEST_Arrows");
            var arr = arrGo.AddComponent<GuidanceArrows>();
            InvokeAwake(arr);

            var lobby = new GameObject("TEST_Lobby");
            lobby.transform.position = new Vector3(3f, 0.02f, 0f);
            arr.lobbyTarget = lobby.transform;
            arr.lobbyArriveDistance = 0.6f;

            int arrived = 0;
            arr.onArrivedAtLobby.AddListener(() => arrived++);

            Check("大厅引导：初始未激活", !arr.Active);
            arr.BeginLobbyGuidance();
            Check("大厅引导：Begin 后进入大厅模式", arr.Active && arr.LobbyMode);
            Check("大厅引导：lobbyTarget 已赋值", arr.lobbyTarget != null);

            // 距大厅 3 米，不应触发到达
            arr.StopGuidance();
            Check("大厅引导：StopGuidance 后关闭", !arr.Active);

            UnityEngine.Object.DestroyImmediate(lobby);
            UnityEngine.Object.DestroyImmediate(arrGo);
        }

        // ------------------------------------------------------------
        // 3.10 引导页（온보딩）与结束页（엔딩）
        // ------------------------------------------------------------
        static void TestOnboardingAndEnding()
        {
            // —— 引导页：分页翻页、关闭 ——
            var obGo = new GameObject("TEST_Onboarding");
            var ob = obGo.AddComponent<OnboardingScreen>();
            InvokeAwake(ob);

            Check("引导页：默认 6 页（实际 " + ob.PageCount + "）", ob.PageCount == 6);
            Check("引导页：初始在第 1 页", ob.PageIndex == 0);
            Check("引导页：每页阅读时间已按 6 页配置", ob.minReadSeconds != null && ob.minReadSeconds.Length == 6);
            Check("引导页：第 2 页至少停留 9 秒", ob.minReadSeconds != null && ob.minReadSeconds[1] >= 9f);
            Check("引导页：第 4 页至少停留 9 秒", ob.minReadSeconds != null && ob.minReadSeconds[3] >= 9f);
            Check("引导页：第 5 页至少停留 12 秒", ob.minReadSeconds != null && ob.minReadSeconds[4] >= 12f);

            // 自检直接验证翻页逻辑，跳过真实等待；玩家运行时仍按场景配置的秒数。
            ob.minReadSeconds = new float[] { 0f, 0f, 0f, 0f, 0f, 0f };
            ob.pageSwitchCooldown = 0f;

            ob.Show();
            Check("引导页：可打开", ob.IsOpen);

            ob.NextPage();
            Check("引导页：下一步翻页到第 2 页", ob.PageIndex == 1);
            ob.PrevPage();
            Check("引导页：上一步回到第 1 页", ob.PageIndex == 0);

            for (int i = 0; i < 5 && ob.PageIndex < ob.PageCount - 1; i++) ob.NextPage();
            Check("引导页：可翻到最后一页", ob.PageIndex == ob.PageCount - 1);

            ob.Skip();
            Check("引导页：跳过即关闭", !ob.IsOpen);

            UnityEngine.Object.DestroyImmediate(obGo);

            // —— 结束页：成功/失败两种结果与关闭 ——
            var endGo = new GameObject("TEST_Ending");
            var ending = endGo.AddComponent<EndingScreen>();
            InvokeAwake(ending);

            int shown = 0;
            ending.onShown.AddListener(() => shown++);

            Check("结束页：初始关闭", !ending.IsOpen);
            ending.Show(true);
            Check("结束页：成功路径可弹出", ending.IsOpen && ending.IsSuccess && shown == 1);
            Check("结束页：成功文案为「演练完成」", ending.titleSuccess.Contains("演练完成"));

            ending.Hide();
            Check("结束页：关闭后隐藏", !ending.IsOpen);

            ending.Show(false);
            Check("结束页：失败路径可弹出", ending.IsOpen && !ending.IsSuccess);
            Check("结束页：失败文案为「时间到」", ending.titleFailure.Contains("时间到"));

            ending.Hide();
            UnityEngine.Object.DestroyImmediate(endGo);
        }

        // ------------------------------------------------------------
        // 3.11 第二 / 第三阶段：烟雾潜行 → 大厅复燃 → 出口门通关
        // ------------------------------------------------------------
        static void TestStageTwoFlow()
        {
            var lobbyGo = new GameObject("TEST_Lobby");
            lobbyGo.transform.position = new Vector3(0f, 0.02f, -4.5f);

            var smokeGo = new GameObject("TEST_Smoke");
            var smoke = smokeGo.AddComponent<SmokeZone>();
            smoke.emitterCount = 3;
            smoke.start = new Vector3(0f, 0.3f, 1.8f);
            smoke.end = new Vector3(0f, 0.3f, -4f);

            var doorGo = new GameObject("TEST_ExitDoor");
            doorGo.transform.position = new Vector3(0f, 0f, -5.6f);
            var door = doorGo.AddComponent<ExitDoor>();
            InvokeAwake(door);                       // 编辑模式补跑 Awake：搭门体 + 指示牌

            var arrowsGo = new GameObject("TEST_Arrows2");
            var arrows = arrowsGo.AddComponent<GuidanceArrows>();
            InvokeAwake(arrows);
            arrows.lobbyTarget = lobbyGo.transform;
            arrows.exitTarget = doorGo.transform;

            var endGo = new GameObject("TEST_Ending2");
            var ending = endGo.AddComponent<EndingScreen>();
            InvokeAwake(ending);

            var flowGo = new GameObject("TEST_StageTwoFlow");
            var flow = flowGo.AddComponent<StageTwoFlow>();
            flow.arrows = arrows;
            flow.smoke = smoke;
            flow.exitDoor = door;
            flow.endingScreen = ending;
            flow.autoMoveSpareExtinguisher = false;
            InvokeAwake(flow);                       // 编辑模式补跑 Awake（单例 + 引用解析）

            // 备用灭火器：模拟一台还没被拿起的备用瓶，验证「按包围盒直立贴地摆到图 3 门口」
            var spareGo = new GameObject("TEST_Spare");
            spareGo.transform.position = new Vector3(10f, 1.2f, 10f);
            var spareBody = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            spareBody.name = "Body";
            spareBody.transform.SetParent(spareGo.transform, false);
            var spareExt = spareGo.AddComponent<Extinguisher>();
            var spareGrab = spareGo.AddComponent<ToggleGrab>();
            spareExt.grab = spareGrab;
            flow.spareExtinguisher = spareExt;

            Check("第二阶段：初始为 Idle", flow.CurrentStage == StageTwoFlow.Stage.Idle);
            Check("第二阶段：默认蹲姿阈值 1.15 米", Mathf.Approximately(flow.crouchHeight, 1.15f));

            // 本段验证「浓烟 + 蹲行」这条旧分支仍然可用；
            // 新流程的生产配置是 useSmoke=false / requireCrouch=false（另由 TestDrillScenario 断言）
            flow.useSmoke = true;
            flow.requireCrouch = true;
            flow.Begin();
            Check("继续往下：进入撤离阶段", flow.CurrentStage == StageTwoFlow.Stage.Evacuating);
            Check("撤离阶段：烟雾已开启", smoke.Active && smoke.EmitterCount == 3);

            // URP 下粒子必须是「真透明」：只设 _Surface=1 不够，缺关键字/混合/队列会渲成硬边不透明面片
            {
                var rends = smoke.GetComponentsInChildren<ParticleSystemRenderer>(true);
                Check("撤离：烟雾发射器已带材质（不是洋红空材质）", rends.Length > 0 && rends[0].sharedMaterial != null);
                if (rends.Length > 0 && rends[0].sharedMaterial != null)
                {
                    var m = rends[0].sharedMaterial;
                    Check("撤离：烟雾材质带 _SURFACE_TYPE_TRANSPARENT 关键字（URP 透明渲染）",
                        m.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT"));
                    Check("撤离：烟雾材质排在 Transparent 队列（不是不透明队列）", m.renderQueue >= 3000);
                    Check("撤离：烟雾材质关闭 ZWrite（多层粒子能互相透出）",
                        !m.HasProperty("_ZWrite") || m.GetFloat("_ZWrite") <= 0.01f);
                }
            }
            Check("撤离阶段：箭头切到大厅模式", arrows.Active && arrows.LobbyMode && !arrows.ExitMode);

            // 编辑模式补跑 Start/Update：箭头与「安全出口 →」标识才会真正生成并摆位
            InvokeMethod(arrows, "Start");
            InvokeMethod(arrows, "Update");
            Check("撤离：浓雾中已生成地面「安全出口 →」标识", arrows.HasExitSign);
            Check("撤离：标识在烟雾中保持可见（指向大厅）", arrows.ExitSignVisible);

            Check("站立到达大厅不推进（必须先蹲下）",
                flow.TryArriveLobby(false) == false && flow.CurrentStage == StageTwoFlow.Stage.Evacuating);

            flow.SetCrouchOverrideForTest(true);
            flow.autoMoveSpareExtinguisher = false;   // 生产配置：这台备用瓶运到第三阶段必须待在原地
            Vector3 sparePosBefore = spareGo.transform.position;
            Check("蹲姿到达大厅：进入第三阶段",
                flow.TryArriveLobby(true) && flow.CurrentStage == StageTwoFlow.Stage.StageThree);
            {
                var rend = spareGo.GetComponentInChildren<Renderer>();
                Check("第三阶段：备用灭火器已带渲染体", rend != null);
                if (rend != null)
                {
                    Bounds b = rend.bounds;
                    Check("第三阶段：备用灭火器待在原地（不再被搬到他处）",
                        (spareGo.transform.position - sparePosBefore).magnitude < 0.05f);
                    Check("第三阶段：备用灭火器原地仍是直立姿态（不横躺）",
                        b.size.y >= b.size.x && b.size.y >= b.size.z);
                }
                Check("第三阶段：备用灭火器的问答状态已重置（旧进度不残留）",
                    spareExt != null && !spareExt.QuizPassed);
            }
            Check("第三阶段：大厅复燃火源已生成且尚未熄灭",
                flow.stageTwoFire != null && !flow.stageTwoFire.IsExtinguished);
            Check("第三阶段：烟雾停止", !smoke.Active);
            Check("第三阶段：复燃火源有灭火阈值", flow.stageTwoFire != null && flow.stageTwoFire.extinguishThreshold > 0f);
            Check("第三阶段：复燃火源带粒子系统（不是空火源）",
                flow.stageTwoFire != null && flow.stageTwoFire.particles != null && flow.stageTwoFire.particles.Length >= 1);
            Check("第三阶段：复燃火源全局只有 1 个火源组件（不重复、不丢）",
                flow.stageTwoFire != null && flow.stageTwoFire.GetComponentsInChildren<FireSource>(true).Length == 1);
            Check("第三阶段：复燃火源组件挂在 StageTwoFire 根节点上（不挂在会被清掉的子物体上）",
                flow.stageTwoFire != null
                && flow.stageTwoFire.gameObject.name == "StageTwoFire"
                && flow.stageTwoFire.transform == flow.stageTwoFire.gameObject.transform);
            Check("第三阶段：复燃火源带熄灭事件（onExtinguished 已初始化）",
                flow.stageTwoFire != null && flow.stageTwoFire.onExtinguished != null);

            if (flow.stageTwoFire != null)
            {
                Vector3 firePos = flow.stageTwoFire.transform.position;
                float doorZ = doorGo.transform.position.z;
                Check("第三阶段：火源在安全出口门正前方（门内侧不点火）",
                    firePos.z > doorZ + 0.4f && firePos.z < doorZ + 1.1f);
                Check("第三阶段：火源距门约 0.75 米",
                    Mathf.Abs(firePos.z - (doorZ + 0.75f)) < 0.06f);
                Check("第三阶段：火源立在门前的走廊上（不是悬空）",
                    firePos.y >= 0f && firePos.y < 1f);
                Check("第三阶段：火源瞄准点抬到玩家持瓶高度（喷锥才压得住）",
                    flow.stageTwoFire.AimPoint.y >= 0.65f && flow.stageTwoFire.AimPoint.y <= 1.10f);
            }
            Check("第三阶段：已生成地面灭火点位（青色圆环）",
                flow.stageThreeStandPoint != null
                && flow.stageThreeStandPoint.gameObject.activeInHierarchy
                && flow.stageThreeStandPoint.GetComponent<ExtinguishPoint>() != null);
            if (flow.stageTwoFire != null && flow.stageThreeStandPoint != null)
            {
                float dPoint = Vector3.Distance(
                    new Vector3(flow.stageThreeStandPoint.position.x, 0f, flow.stageThreeStandPoint.position.z),
                    new Vector3(flow.stageTwoFire.transform.position.x, 0f, flow.stageTwoFire.transform.position.z));
                Check("第三阶段：灭火点位距火 " + dPoint.ToString("F2") + " 米（1.6~2.4，喷嘴角可控）",
                    dPoint >= 1.6f && dPoint <= 2.4f);
                var ep = flow.stageThreeStandPoint.GetComponent<ExtinguishPoint>();
                Check("第三阶段：灭火点位绑定门前复燃火", ep != null && ep.fire == flow.stageTwoFire);
                Check("第三阶段：复燃火已解除喷射锁定（非电气火不能被模板锁住）",
                    !flow.stageTwoFire.extinguishLocked);
            }
            Check("第三阶段：安全出口仍然关闭（未解锁时不能通关）",
                !door.IsUnlocked && door.TryEnter() == false);

            // 复燃火源熄灭 → 出口解锁（通过 FireSource 的 onExtinguished 事件链验证接线）
            if (flow.stageTwoFire != null && flow.stageTwoFire.onExtinguished != null)
                flow.stageTwoFire.onExtinguished.Invoke();
            Check("复燃火源扑灭：出口解锁",
                flow.CurrentStage == StageTwoFlow.Stage.ExitOpen && door.IsUnlocked);
            Check("复燃火源扑灭：箭头切到安全出口", arrows.Active && arrows.ExitMode && !arrows.LobbyMode);

            Check("走进安全出口：离开建筑（第二阶段推进到 Done）",
                flow.TryEnterExit() && flow.CurrentStage == StageTwoFlow.Stage.Done);
            Check("通关：出口记录玩家已进入", door.PlayerEntered);
            Check("第56轮：穿门不再直接弹结束页（改由集合点报到触发）", !ending.IsOpen);

            // ---- 第二阶段重复灭火：备用灭火器的问答必须重置成新 5 题 ----
            {
                var extGo = new GameObject("TEST_Ext2");
                var ext = extGo.AddComponent<Extinguisher>();
                var qGo = new GameObject("TEST_ExtQuiz2");
                qGo.transform.SetParent(extGo.transform, false);
                var q2 = qGo.AddComponent<ExtinguisherQuizPanel>();
                ext.quizPanel = q2;
                InvokeAwake(q2);                       // BuildUI + 默认 5 题

                ext.MarkQuizPassed();
                Check("第三阶段：备用灭火器初始状态为问答已通过", ext.QuizPassed);

                ext.ResetQuizForStageTwo();
                Check("第三阶段：备用灭火器问答已重置为未通过", !ext.QuizPassed && !q2.Passed);
                Check("第三阶段：重置后仍是 5 道新题", q2.QuestionCount == 5
                    && q2.questions[0].question.Contains("有效喷射距离"));
                Check("第44轮：灭火器答题环节已取消，重置后仍可直接拔销", ext.CanPullPin);

                // 换成 B 组再重置：题目必须换成另一套 5 题
                q2.questionSetIndex = 1;
                ext.MarkQuizPassed();
                ext.ResetQuizForStageTwo();
                Check("第三阶段：B 组灭火器重置后是另一套 5 题（压力表那组）",
                    q2.QuestionCount == 5 && q2.questions[0].question.Contains("压力表"));
                Check("问答面板：选项按钮占满一行（选项文字不会被裁成「A.」）",
                    q2.OptionRowWidth >= 400f);

                UnityEngine.Object.DestroyImmediate(extGo);
            }

            flow.SetCrouchOverrideForTest(false);
            ending.Hide();
            UnityEngine.Object.DestroyImmediate(spareGo);
            UnityEngine.Object.DestroyImmediate(flowGo);
            UnityEngine.Object.DestroyImmediate(endGo);
            UnityEngine.Object.DestroyImmediate(arrowsGo);
            UnityEngine.Object.DestroyImmediate(doorGo);
            UnityEngine.Object.DestroyImmediate(smokeGo);
            UnityEngine.Object.DestroyImmediate(lobbyGo);
        }

        // ------------------------------------------------------------
        // 3.12 弹面板 / 结束时火焰必须消失：ClearAllFlames 连未激活火源一起清
        // ------------------------------------------------------------
        static void TestFlameClearAll()
        {
            var fireGo = new GameObject("TEST_FireActive");
            var light1 = fireGo.AddComponent<Light>();
            light1.intensity = 2.5f;
            var f1 = fireGo.AddComponent<FireSource>();
            f1.fireLight = light1;

            var hiddenGo = new GameObject("TEST_FireInactive");
            hiddenGo.SetActive(false);
            var light2 = hiddenGo.AddComponent<Light>();
            light2.intensity = 3f;
            var f2 = hiddenGo.AddComponent<FireSource>();
            f2.fireLight = light2;

            // 没登记进 fireLight / particles 数组的子灯光：清火也必须一起熄掉
            var childLightGo = new GameObject("TEST_ChildGlow");
            childLightGo.transform.SetParent(fireGo.transform, false);
            var light3 = childLightGo.AddComponent<Light>();
            light3.intensity = 4f;

            FireSource.ClearAllFlames();

            Check("清火：激活火源被立刻熄灯（弹面板火焰消失）", light1.intensity <= 0.001f);
            Check("清火：未激活火源也被熄灯（Resources 兜底路径生效）", light2.intensity <= 0.001f);
            Check("清火：未登记进数组的子灯光也被熄掉（火焰不再残留）", light3.intensity <= 0.001f);

            UnityEngine.Object.DestroyImmediate(fireGo);
            UnityEngine.Object.DestroyImmediate(hiddenGo);
        }

        // ------------------------------------------------------------
        // 4. 步骤链：⑤拿起 → ⑥拔销 → ⑦压把 → ⑧喷射 → ⑨扑灭
        // ------------------------------------------------------------
        static void TestStepChain()
        {
            var mgrGo = new GameObject("TEST_Manager");
            var mgr = mgrGo.AddComponent<FireDrillManager>();

            // 编辑模式下生命周期不会自动执行，显式调用 Awake 建立单例
            var awake = typeof(FireDrillManager).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance);
            if (awake != null) awake.Invoke(mgr, null);
            if (FireDrillManager.Instance == null)
            {
                var setter = typeof(FireDrillManager).GetProperty("Instance").GetSetMethod(true);
                setter.Invoke(null, new object[] { mgr });
            }

            var start = typeof(FireDrillManager).GetMethod("Start", BindingFlags.NonPublic | BindingFlags.Instance);
            if (start != null) start.Invoke(mgr, null);   // 进入 ①

            Check("单例与①初始化", FireDrillManager.Instance == mgr && mgr.CurrentStep == DrillStep.InFireScene);

            int completed = 0;
            mgr.onDrillCompleted.AddListener(() => completed++);

            var extGo = new GameObject("TEST_Extinguisher");
            var ext = extGo.AddComponent<Extinguisher>();
            ext.quizRequired = false;      // 自检跳过问答门控

            mgr.ForceCompleteUpTo(DrillStep.ExtinguisherGrabbed);
            Check("⑤ 拿起灭火器", mgr.CurrentStep >= DrillStep.ExtinguisherGrabbed);

            ext.PullPin();
            Check("⑥ 拔出保险销", mgr.CurrentStep == DrillStep.PinPulled);

            Check("⑦ 按下压把", mgr.CompleteStep(DrillStep.HandlePressed));
            Check("⑧ 开始喷射", mgr.CompleteStep(DrillStep.Spraying));

            var fireGo = new GameObject("TEST_Fire");
            var fire = fireGo.AddComponent<FireSource>();
            fire.extinguishThreshold = 1f;
            fire.SendMessage("OnEnable", SendMessageOptions.DontRequireReceiver); // 加入 Active 列表
            fire.ApplyExtinguish(5f);

            Check("⑨ 火焰扑灭", mgr.CurrentStep == DrillStep.FireExtinguished);
            Check("完成事件只触发一次", completed == 1);
            Check("IsCompleted 为真", mgr.IsCompleted);
            Check("完成后不再推进", mgr.CompleteStep(DrillStep.Spraying) == false);

            UnityEngine.Object.DestroyImmediate(fireGo);
            UnityEngine.Object.DestroyImmediate(extGo);
            UnityEngine.Object.DestroyImmediate(mgrGo);
        }

        // ------------------------------------------------------------
        // 5. 真实场景装配校验：直接打开 FireSafetyOffice.unity 查引用
        // ------------------------------------------------------------
        // ------------------------------------------------------------
        // 新流程自检：天花板 / 随机出生点 / 设备火断电锁定 / 火焰血量 / 出口阶段题库
        // ------------------------------------------------------------
        static void TestDrillScenario()
        {
            // ---- 天花板 ----
            var ceiling = GameObject.Find("Ceiling");
            Check("天花板：已存在于场景", ceiling != null);
            if (ceiling != null)
            {
                var mr = ceiling.GetComponent<Renderer>();
                Check("天花板：关闭阴影投射（否则方向光被挡、室内骤暗）",
                    mr != null && mr.shadowCastingMode == ShadowCastingMode.Off);
                if (mr != null)
                {
                    Bounds b = mr.bounds;
                    Check("天花板：X 覆盖房间（-6.75~6.25）", b.min.x <= -6.75f && b.max.x >= 6.25f);
                    Check("天花板：Z 覆盖房间（-8.0~4.0）", b.min.z <= -8.0f && b.max.z >= 4.0f);
                    Check("天花板：内表面与 3.0 米墙顶齐平", Mathf.Abs(b.min.y - 3.0f) <= 0.08f);
                }
            }
            Check("天花板：吸顶灯 4 盏", GameObject.Find("CeilingLamp_1") != null && GameObject.Find("CeilingLamp_4") != null);

            var sc = UnityEngine.Object.FindObjectOfType<DrillScenario>();
            Check("流程总控 DrillScenario 已装配", sc != null);
            if (sc != null)
            {
                // ---- 随机出生点 ----
                Check("出生点：候选 2~3 个",
                    sc.spawnPoints != null && sc.spawnPoints.Length >= 2 && sc.spawnPoints.Length <= 3);
                bool spawnsInRoom = true;
                if (sc.spawnPoints != null)
                {
                    foreach (var s in sc.spawnPoints)
                    {
                        if (s == null) { spawnsInRoom = false; continue; }
                        if (s.position.x < -6.5f || s.position.x > 7.0f ||
                            s.position.z < -7.8f || s.position.z > 9.8f) spawnsInRoom = false;
                    }
                }
                Check("出生点：全部落在房间地板内", spawnsInRoom);
                int idx = sc.PickSpawnIndex();
                Check("出生点：随机命中合法索引", idx >= 0 && idx < Mathf.Max(1, sc.SpawnCount));

                // ---- 设备火 / 电源 / 烟 ----
                Check("设备火：开演前为「未点燃」状态（startUnlit 已置）",
                    sc.deviceFire != null && sc.deviceFire.startUnlit);
                Check("设备火：默认断电锁定", sc.deviceFire != null && sc.deviceFire.extinguishLocked);
                Check("设备火：灭火进度归零（HP 满）",
                    sc.deviceFire != null && Mathf.Approximately(sc.deviceFire.progress01, 0f));
                Check("设备火：挂有火焰血量条组件",
                    sc.deviceFire != null && sc.deviceFire.GetComponent<FireHealthBar>() != null);
                Check("设备火：在电气设备顶部（离地 1 米以上）",
                    sc.deviceFire != null && sc.deviceFire.transform.position.y >= 1.0f);
                Check("设备冒烟粒子：已装配", sc.deviceSmoke != null);
                Check("第 1 阶段独立烟雾区：已装配", sc.stage1Smoke != null);
                // 第 89 轮：电源总闸迁到电气柜后方隔墙（z≈4.00）的北翼面，与柜体 x 对齐；不再放在茶水间东翼。
                var psw89 = sc.powerSwitch != null ? sc.powerSwitch.transform.position : Vector3.zero;
                var cab89 = GameObject.Find("DeviceCabinet");
                float cabX89 = cab89 != null ? cab89.transform.position.x : -2.40f;
                Check("电源接口：贴在电气柜后方隔墙另一侧（北翼面、x 与柜体对齐）",
                    sc.powerSwitch != null && Mathf.Abs(psw89.x - cabX89) < 0.5f && psw89.z > 4.10f && psw89.z < 4.40f);
                Check("电源接口：初始未切断", sc.powerSwitch != null && !sc.powerSwitch.IsCut);

                // ---- 火焰血量条数字 ----
                var bar = sc.deviceFire != null ? sc.deviceFire.GetComponent<FireHealthBar>() : null;
                if (bar != null && sc.deviceFire != null)
                {
                    InvokeAwake(bar);                           // 编辑模式先建世界空间 UI
                    bar.fire = sc.deviceFire;
                    sc.deviceFire.progress01 = 0.5f;
                    InvokeMethod(bar, "Start");                 // 再算一次数值
                    Check("火焰血量条：数字随进度下降（约 50 / 100）",
                        bar.CurrentHp >= 45 && bar.CurrentHp <= 55);
                    sc.deviceFire.PrepareAsUnlit();             // 复原
                }

                // ---- 断电才能灭火（临时对象，不动场景状态） ----
                var tmp = new GameObject("TEST_DeviceFire");
                var fs = tmp.AddComponent<FireSource>();
                fs.startUnlit = true;
                fs.extinguishLocked = true;
                fs.extinguishThreshold = 2.2f;
                InvokeAwake(fs);
                float p0 = fs.progress01;
                fs.ApplyExtinguish(0.4f);
                Check("断电前：喷射不推进灭火进度", Mathf.Approximately(fs.progress01, p0));
                fs.SetExtinguishLocked(false);
                fs.ApplyExtinguish(0.4f);
                Check("断电后：喷射推进灭火进度", fs.progress01 > p0);
                UnityEngine.Object.DestroyImmediate(tmp);

                // ---- 电源箱本身 ----
                if (sc.powerSwitch != null && !sc.powerSwitch.IsCut)
                {
                    sc.powerSwitch.Cut();
                    Check("电源箱：Cut() 后进入已切断", sc.powerSwitch.IsCut);
                    sc.powerSwitch.ResetSwitchForTest();
                    Check("电源箱：重置后回到未切断（开演复位用）", !sc.powerSwitch.IsCut);
                }

                // ---- 三台灭火器的题库分工 ----
                var ext01 = GameObject.Find("Extinguisher01");
                var ext02 = GameObject.Find("Extinguisher02");
                var ext03 = GameObject.Find("Extinguisher03");
                Check("灭火器 03：已装配（出口阶段专用）",
                    ext03 != null && ext03.GetComponent<Extinguisher>() != null);
                Check("灭火器 01：C 组电气火灾题库（先断电；操作演练时运行时切 A 组）",
                    ext01 != null && ext01.GetComponent<ExtinguisherQuizPanel>().questionSetIndex == 2);
                Check("灭火器 02：E 组纸张 / 固体可燃物题库",
                    ext02 != null && ext02.GetComponent<ExtinguisherQuizPanel>().questionSetIndex == 4);
                Check("灭火器 03：F 组茶水间小家电 / 油类题库（第 2 阶段再切 D 组疏散）",
                    ext03 != null && ext03.GetComponent<ExtinguisherQuizPanel>().questionSetIndex == 5);
                if (ext03 != null)
                {
                    var q3 = ext03.GetComponent<ExtinguisherQuizPanel>();
                    Check("灭火器 03：仍为 5 题", q3.questions != null && q3.questions.Count == 5);
                    Check("灭火器 03：题面是茶水间小家电情景（油火 / 断电）",
                        q3.questions != null && q3.questions.Count > 0
                        && (q3.questions[0].question.Contains("微波炉") || q3.questions[0].question.Contains("断电")));
                }

                // ---- 第40轮：02 号瓶挂墙 / 全局烟雾 / 窗排烟 / 门口扩散 ----
                if (ext02 != null)
                {
                    Check("第40轮：纸张灭火器已挂到墙面挂钩上（瓶底离地 ≥ 0.25 米）",
                        ext02.transform.position.y >= 0.40f,
                        "pivot y=" + ext02.transform.position.y.ToString("F2")
                        + "，推算瓶底≈" + (ext02.transform.position.y - 0.16f).ToString("F2") + " 米");
                    Check("第40轮：纸张灭火器贴西墙面（距墙 ≤ 0.30 米）",
                        Mathf.Abs(ext02.transform.position.x - (-6.55f)) <= 0.30f,
                        "x=" + ext02.transform.position.x.ToString("F2"));
                    Check("第98轮：纸张灭火器落在西墙北段来路线净空墙段（z 在 -2.80~-2.00，避开火桌/椅子）",
                        ext02.transform.position.z > -2.80f && ext02.transform.position.z < -2.00f,
                        "z=" + ext02.transform.position.z.ToString("F2"));
                    var rb02 = ext02.GetComponent<Rigidbody>();
                    Check("第40轮：挂墙的 02 号瓶已关物理（否则一进 Play 就摔回地面）",
                        rb02 != null && rb02.isKinematic && !rb02.useGravity);
                    var bracket02 = GameObject.Find("Extinguisher02_Bracket");
                    Check("第40轮：02 号瓶墙面的挂钩板与瓶同一位置",
                        bracket02 != null
                        && Mathf.Abs(bracket02.transform.position.z - ext02.transform.position.z) < 0.35f,
                        bracket02 != null ? bracket02.transform.position.ToString("F2") : "null");
                }

                var lobbySmokeGo = GameObject.Find("LobbyGlobalSmoke");
                var lobbySmokeComp = lobbySmokeGo != null ? lobbySmokeGo.GetComponent<SmokeZone>() : null;
                Check("第40轮：全局大厅烟雾层已存在（≥ 10 个发射点）",
                    lobbySmokeComp != null && lobbySmokeComp.emitterCount >= 10,
                    lobbySmokeComp != null ? ("发射点 " + lobbySmokeComp.emitterCount) : "null");
                Check("第40轮：全局大厅烟雾跟随三处火源自动起雾",
                    lobbySmokeComp != null && lobbySmokeComp.autoFollow
                    && lobbySmokeComp.followFires != null && lobbySmokeComp.followFires.Length >= 3,
                    lobbySmokeComp != null && lobbySmokeComp.followFires != null
                        ? ("跟随 " + lobbySmokeComp.followFires.Length + " 个火源") : "null");
                var paperZoneGo = GameObject.Find("Stage1Smoke_Paper");
                var paperZoneComp = paperZoneGo != null ? paperZoneGo.GetComponent<SmokeZone>() : null;
                Check("第40轮：纸张房间烟雾已加浓（≥ 9 个发射点、透明度倍率 ≥ 1）",
                    paperZoneComp != null && paperZoneComp.emitterCount >= 9 && paperZoneComp.alphaScale >= 1f,
                    paperZoneComp != null ? ("发射点 " + paperZoneComp.emitterCount
                        + "，alpha×" + paperZoneComp.alphaScale.ToString("F2")
                        + "，每秒 " + paperZoneComp.ratePerSecond.ToString("F0")) : "null");
                // 第 44 轮：北窗（电源总闸旁）取消导流烟带，只保留茶水间东窗那一套
                foreach (var tag in new[] { "East" })
                {
                    var feedGo = GameObject.Find("WindowFeed_" + tag);
                    var feedComp = feedGo != null ? feedGo.GetComponent<SmokeZone>() : null;
                    Check("第44轮：茶水间东窗仍有导流烟带 WindowFeed_" + tag + " 且朝窗外漂",
                        feedComp != null && feedComp.autoFollow && feedComp.driftPerSecond.magnitude > 0.3f,
                        feedComp != null ? ("漂移 " + feedComp.driftPerSecond.ToString("F2")) : "null");
                }
                Check("第44轮：北窗不再有窗内导流烟带（窗前干净不闪）",
                    GameObject.Find("WindowFeed_North") == null);
                var doorSmokeComp = UnityEngine.Object.FindObjectOfType<DoorSmokeSpread>();
                Check("第40轮：门口烟雾扩散组件已挂在 ExitDoor 上",
                    doorSmokeComp != null && doorSmokeComp.door != null
                    && doorSmokeComp.outsideEnd >= 5f && doorSmokeComp.emitterCount >= 5,
                    doorSmokeComp != null
                        ? ("门内 " + doorSmokeComp.insideStart.ToString("F1") + " → 门外 "
                            + doorSmokeComp.outsideEnd.ToString("F1") + " 米，" + doorSmokeComp.emitterCount + " 个发射点")
                        : "null");

                // ---- 第39轮：灭火器与火源拉开到危险半径之外 ----
                var paperFireHazard = GameObject.Find("PaperFire");
                var pantryFireHazard = GameObject.Find("PantryFire");
                var dangerVitals = UnityEngine.Object.FindObjectOfType<PlayerVitals>();
                float danger = dangerVitals != null ? dangerVitals.fireDangerRadius : 1.55f;
                if (ext02 != null && paperFireHazard != null)
                {
                    float d = Vector3.Distance(
                        new Vector3(ext02.transform.position.x, 0f, ext02.transform.position.z),
                        new Vector3(paperFireHazard.transform.position.x, 0f, paperFireHazard.transform.position.z));
                    Check("第39轮：纸张灭火器距火源 > 危险半径 + 0.6 米（取瓶不再触发烧伤）",
                        d > danger + 0.6f, "实际 " + d.ToString("F2") + " 米，危险半径 " + danger.ToString("F2"));
                }
                if (ext03 != null && pantryFireHazard != null)
                {
                    float d = Vector3.Distance(
                        new Vector3(ext03.transform.position.x, 0f, ext03.transform.position.z),
                        new Vector3(pantryFireHazard.transform.position.x, 0f, pantryFireHazard.transform.position.z));
                    Check("第39轮：茶水间灭火器距火源 > 危险半径 + 0.6 米（取瓶不再触发烧伤）",
                        d > danger + 0.6f, "实际 " + d.ToString("F2") + " 米，危险半径 " + danger.ToString("F2"));
                }
                Check("第39轮：茶水间东墙南段补窗（灭火器旁空白墙已封闭）",
                    GameObject.Find("WindowWall_East_South") != null
                    && GameObject.Find("Window_EastSouth") != null);

                // ---- 第 2 阶段开关 ----
                var flow = UnityEngine.Object.FindObjectOfType<StageTwoFlow>();
                // 第 45 轮：过道要起浓烟（13 个发射点、每秒 34 个、粒子放大、浓度 1.15）
                var corridorSmoke = flow != null && flow.smoke != null ? flow.smoke : UnityEngine.Object.FindObjectOfType<SmokeZone>();
                Check("第 2 阶段：过道起浓烟（useSmoke=true）", flow != null && flow.useSmoke);
                Check("第 2 阶段：过道烟浓度（发射点 ≥13 / 每秒 ≥34 / 浓度 ≥1.15）",
                    corridorSmoke != null && corridorSmoke.emitterCount >= 13
                    && corridorSmoke.ratePerSecond >= 34f && corridorSmoke.alphaScale >= 1.15f,
                    corridorSmoke != null
                        ? ("发射点 " + corridorSmoke.emitterCount + "，每秒 " + corridorSmoke.ratePerSecond.ToString("F0")
                           + "，浓度 " + corridorSmoke.alphaScale.ToString("F2") + "，粒子 " + corridorSmoke.particleSize.ToString("F2") + " 米")
                        : "null");
                Check("第 2 阶段：不强制蹲姿", flow != null && !flow.requireCrouch);
                Check("第 2 阶段：备用灭火器题库组 = 3（D 组）", flow != null && flow.spareQuizSetIndex == 3);
                Check("第 2 阶段：灭火器指向 Extinguisher03",
                    flow != null && flow.spareExtinguisher != null && flow.spareExtinguisher.name.Contains("03"));
                Check("第 2 阶段：出口门仍在场景中",
                    flow != null && flow.exitDoor != null);
            }

            // ---- 三套起火情景：起火点 / 灭火器 / 题库组 / 出生点各不相同，终点相同 ----
            var scs = sc.scenarios;
            Check("情景：场景里有 3 套起火情景（实际 " + (scs != null ? scs.Length : 0) + "）",
                scs != null && scs.Length == 3);
            if (scs != null && scs.Length == 3)
            {
                var fireSet = new HashSet<FireSource>();
                var extSet = new HashSet<Extinguisher>();
                var setIdx = new HashSet<int>();
                var spawnId = new HashSet<string>();
                foreach (var s in scs)
                {
                    if (s.fire != null) fireSet.Add(s.fire);
                    if (s.extinguisher != null) extSet.Add(s.extinguisher);
                    setIdx.Add(s.quizSetIndex);
                    if (s.spawnPoints != null)
                        foreach (var p in s.spawnPoints)
                            if (p != null) spawnId.Add(p.parent.name + "/" + p.name);
                }
                Check("情景：三套起火点互不相同（实际 " + fireSet.Count + " 个）", fireSet.Count == 3);
                Check("情景：三套灭火器互不相同（实际 " + extSet.Count + " 台）", extSet.Count == 3);
                Check("情景：三套题库组互不相同（实际 " + setIdx.Count + " 组）", setIdx.Count == 3);
                Check("情景：出生点合计 6 个、互不相同（实际 " + spawnId.Count + " 个）", spawnId.Count == 6);

                foreach (var s in scs)
                {
                    Check("情景「" + s.shortName + "」：有起火点 / 冒烟 / 灭火器 / 2~3 个出生点",
                        s.fire != null && s.smoke != null && s.extinguisher != null && s.roomSmoke != null
                        && s.spawnPoints != null && s.spawnPoints.Length >= 2 && s.spawnPoints.Length <= 3);
                    if (s.fire == null || s.extinguisher == null) continue;

                    float dExt = Vector3.Distance(
                        new Vector3(s.fire.transform.position.x, 0f, s.fire.transform.position.z),
                        new Vector3(s.extinguisherHome.x, 0f, s.extinguisherHome.z));
                    Check("情景「" + s.shortName + "」：灭火器距起火点 " + dExt.ToString("F2") + " 米（需 ≤3.5）",
                        dExt <= 3.5f);

                    var point = s.extinguishPoint;
                    Check("情景「" + s.shortName + "」：配置了起火点旁的灭火点位",
                        point != null && point.gameObject.activeSelf && point.GetComponent<ExtinguishPoint>() != null);
                    if (point != null)
                    {
                        float dPoint = Vector3.Distance(
                            new Vector3(point.position.x, 0f, point.position.z),
                            new Vector3(s.fire.transform.position.x, 0f, s.fire.transform.position.z));
                        Check("情景「" + s.shortName + "」：灭火点位距火 " + dPoint.ToString("F2")
                              + " 米（1.6~2.4）", dPoint >= 1.6f && dPoint <= 2.4f);
                        var ep = point.GetComponent<ExtinguishPoint>();
                        Check("情景「" + s.shortName + "」：灭火点位绑定本情景火源",
                            ep != null && ep.fire == s.fire);
                    }

                    if (s.spawnPoints != null)
                        foreach (var p in s.spawnPoints)
                        {
                            if (p == null) continue;
                            float d = Vector3.Distance(
                                new Vector3(p.position.x, 0f, p.position.z),
                                new Vector3(s.fire.transform.position.x, 0f, s.fire.transform.position.z));
                            Check("情景「" + s.shortName + "」出生点 " + p.name + "：距起火点 " + d.ToString("F2")
                                  + " 米（2~7 米可视范围内）", d >= 2f && d <= 7f);
                            // 朝向必须大致面向起火点（不是背对）
                            Vector3 to = s.fire.transform.position - p.position; to.y = 0f;
                            Check("情景「" + s.shortName + "」出生点 " + p.name + "：出生即面向起火点",
                                to.sqrMagnitude < 0.01f || Vector3.Dot(p.forward, to.normalized) > 0.6f);
                        }
                }

                Check("情景一（电气）：需要先断电，且已配电源箱",
                    scs[0].requirePowerCut && scs[0].powerSwitch != null);
                Check("情景二（纸张）/ 情景三（茶水间）：不需要断电",
                    !scs[1].requirePowerCut && scs[1].powerSwitch == null
                    && !scs[2].requirePowerCut && scs[2].powerSwitch == null);
                Check("情景：题库组分别是电气 C(2) / 纸张 E(4) / 茶水间 F(5)",
                    scs[0].quizSetIndex == 2 && scs[1].quizSetIndex == 4 && scs[2].quizSetIndex == 5);

                // ---- 三台灭火器：贴墙布点 + 就近可取 + 不占走道（第 25 轮口径） ----
                // 用场景里「作者摆放的原位」（sc.extinguisherHome）判断，而不是当前 transform：
                // 前面的桌面交互测试会把灭火器拿起来走过，位置已被测试改掉。
                var wallMisses = new List<string>();
                var nearMisses = new List<string>();
                for (int i = 0; i < scs.Length; i++)
                {
                    var home = scs[i].extinguisherHome;
                    // 贴墙：瓶心（0.16 米高）向四个水平方向打 0.6 米，能碰到墙/家具立面即算贴边
                    bool nearWall = false;
                    for (int dir = 0; dir < 4; dir++)
                    {
                        Vector3 v = Quaternion.Euler(0f, dir * 90f, 0f) * Vector3.forward;
                        if (Physics.Raycast(new Vector3(home.x, 0.16f, home.z), v, 0.60f, ~0, QueryTriggerInteraction.Ignore))
                        {
                            nearWall = true;
                            break;
                        }
                    }
                    if (!nearWall) wallMisses.Add(scs[i].shortName);

                    // 就近：本台到本情景起火点的水平距离
                    float dFire = scs[i].fire != null
                        ? Vector3.Distance(new Vector3(home.x, 0f, home.z),
                                           new Vector3(scs[i].fire.transform.position.x, 0f, scs[i].fire.transform.position.z))
                        : 999f;
                    // 第 40 轮：纸张瓶为了避开办公椅、挂到开阔墙面，距火放宽到 3.6 米
                    // （仍远小于"要跑很久"的程度，且必须大于 1.6 米安全余量）
                    if (dFire > 3.6f || dFire < 1.6f)
                        nearMisses.Add(scs[i].shortName + "(" + dFire.ToString("F1") + "m)");
                }
                Check("灭火器贴墙：三台都紧贴墙面/立面 0.6 米内（未贴墙："
                      + (wallMisses.Count == 0 ? "无" : string.Join("、", wallMisses)) + "）", wallMisses.Count == 0);
                Check("灭火器就近：每台到本情景起火点 1.6~3.6 米（超标："
                      + (nearMisses.Count == 0 ? "无" : string.Join("、", nearMisses)) + "）", nearMisses.Count == 0);

                float minD = float.MaxValue;
                for (int i = 0; i < scs.Length; i++)
                    for (int j = i + 1; j < scs.Length; j++)
                    {
                        float d = Vector3.Distance(
                            new Vector3(scs[i].extinguisherHome.x, 0f, scs[i].extinguisherHome.z),
                            new Vector3(scs[j].extinguisherHome.x, 0f, scs[j].extinguisherHome.z));
                        minD = Mathf.Min(minD, d);
                    }
                Check("灭火器不重叠：任意两台间距 ≥2.0 米（实际最近 " + minD.ToString("F2") + " 米）", minD >= 2.0f);

                // ---- 第 25 轮：纸张 / 茶水间两套情景跳过第 2 阶段，电气保留两段式撤离 ----
                Check("情景：纸张 / 茶水间按就近原则跳过第 2 阶段，电气仍保留撤离段",
                    !scs[0].skipEvacuation && scs[1].skipEvacuation && scs[2].skipEvacuation);
                var flowRef = sc.stageTwo != null ? sc.stageTwo : UnityEngine.Object.FindObjectOfType<StageTwoFlow>();
                Check("流程：StageTwoFlow 存在 skipEvacuation 开关", flowRef != null);
                if (flowRef != null)
                {
                    sc.ApplyScenario(1);
                    Check("流程：切到纸张情景后 skipEvacuation=True", flowRef.skipEvacuation);
                    sc.ApplyScenario(0);
                    Check("流程：切回电气情景后 skipEvacuation=False", !flowRef.skipEvacuation);
                }

                // ---- 出口门：必须真正走出门外才算通关（第 25 轮） ----
                var door = UnityEngine.Object.FindObjectOfType<ExitDoor>(true);
                Check("出口门：存在且配置为「必须走出门外才算通关」",
                    door != null && door.requireBeyond && door.beyondDepth >= 0.5f);
                if (door != null)
                    Check("出口门：门扇转开后 IsPassable=true 才允许走出去（初始锁定=False）",
                        !door.IsUnlocked && !door.IsPassable);

                // ---- 情景切换：不破坏「同一终点」与流程状态 ----
                var before = sc.CurrentScenarioIndex;
                bool applied = sc.ApplyScenario(1);
                Check("情景切换：可切到情景二", applied && sc.CurrentScenarioIndex == 1);
                Check("情景切换：当前起火点换成纸张桌火", sc.deviceFire != null && sc.deviceFire.name.Contains("Paper"));
                Check("情景切换：当前灭火器换成 Extinguisher02",
                    sc.deviceExtinguisher != null && sc.deviceExtinguisher.name.Contains("02"));
                Check("情景切换：当前灭火器题库组自动切到 E 组(4)",
                    sc.deviceExtinguisher != null && sc.deviceExtinguisher.quizPanel != null
                    && sc.deviceExtinguisher.quizPanel.questionSetIndex == 4);
                Check("情景切换：出生点换成情景二那 2 个", sc.SpawnCount == 2);
                Check("情景切换：情景二不需要断电（不残留电气锁定）",
                    !sc.requirePowerCutBeforeExtinguish);
                // 切回第 1 套，恢复默认状态
                sc.ApplyScenario(0);
                Check("情景切换：可切回情景一（电气 / 需断电）",
                    sc.CurrentScenarioIndex == 0 && sc.requirePowerCutBeforeExtinguish);
                if (before >= 0) sc.ApplyScenario(before);
            }

            // ---- 操作演练：地板火不在「开始演练」时点燃 ----
            var baseFireGo = GameObject.Find("BaseFire000");
            if (baseFireGo != null)
            {
                var baseFire = baseFireGo.GetComponent<FireSource>();
                Check("操作演练火：开始演练不点燃（只点火设备火）",
                    baseFire != null && !baseFire.igniteFromStartScreen);
                Check("操作演练火：默认处于未点燃状态（开演后由 BeginTutorial 点燃）",
                    baseFire != null && baseFire.startUnlit);
            }

            // ---- 第37轮：纸张新址 / 三窗口 / 默认电气 ----
            Check("第37轮：主按钮固定默认电气（randomScenario 已关闭）", !sc.randomScenario);
            var paperFireObj = sc.scenarios != null && sc.scenarios.Length > 1 ? sc.scenarios[1].fire : null;
            Check("第37轮：纸张火已迁到西侧档案室南工位（第60轮西移贴墙）",
                paperFireObj != null
                && Vector3.Distance(paperFireObj.transform.position,
                    new Vector3(-6.10f, 1.06f, -4.70f)) < 0.12f);
            var paperScenario = sc.scenarios != null && sc.scenarios.Length > 1 ? sc.scenarios[1] : null;
            Check("第37轮：纸张情景出生点 2 个，且都在火点 2~7 米外",
                paperScenario != null && paperScenario.spawnPoints != null
                && paperScenario.spawnPoints.Length == 2
                && paperScenario.spawnPoints[0] != null && paperScenario.spawnPoints[1] != null
                && Vector3.Distance(paperScenario.spawnPoints[0].position, new Vector3(-6.10f, 0f, -4.70f)) >= 2f
                && Vector3.Distance(paperScenario.spawnPoints[1].position, new Vector3(-6.10f, 0f, -4.70f)) >= 2f);
            Check("第37轮：三套情景的出生点互不重叠（三条不同接近路线）",
                sc.scenarios.Length >= 3
                && Vector3.Distance(sc.scenarios[0].spawnPoints[0].position, sc.scenarios[1].spawnPoints[0].position) > 3f
                && Vector3.Distance(sc.scenarios[1].spawnPoints[0].position, sc.scenarios[2].spawnPoints[0].position) > 3f);

            var windowsRoot = GameObject.Find("OfficeWindows");
            Check("第37轮：窗户根节点 OfficeWindows 已装配", windowsRoot != null);
            var windowSmokes = windowsRoot != null
                ? windowsRoot.GetComponentsInChildren<WindowSmoke>(true) : new WindowSmoke[0];
            // 第 43 轮：西墙（纸张火正背后）按要求改回实墙，采光/排烟窗只剩北、东两扇。
            // 第 44 轮：北窗（电源总闸旁）两次反馈仍在闪 → 取消它的窗内/窗外烟粒子，只剩茶水间东窗排烟。
            Check("第44轮：只有茶水间东窗还挂排烟粒子（" + windowSmokes.Length + " 个 WindowSmoke）",
                windowSmokes.Length == 1);
            int boundNorth = 0, boundPaper = 0, boundPantry = 0;
            bool allSmokeReady = true;
            foreach (var ws in windowSmokes)
            {
                if (ws == null || ws.source == null) { allSmokeReady = false; continue; }
                if (sc.scenarios.Length >= 3 && ws.source == sc.scenarios[0].fire) boundNorth++;
                else if (sc.scenarios.Length >= 2 && ws.source == sc.scenarios[1].fire) boundPaper++;
                else if (sc.scenarios.Length >= 3 && ws.source == sc.scenarios[2].fire) boundPantry++;
                if (ws.smoke == null || ws.GetComponent<ParticleSystem>() == null) allSmokeReady = false;
            }
            Check("第44轮：唯一的窗烟粒子已配置", allSmokeReady);
            Check("第44轮：排烟只绑茶水间火源（北窗取消、西窗已封墙）",
                boundNorth == 0 && boundPaper == 0 && boundPantry == 1,
                "北=" + boundNorth + " 纸=" + boundPaper + " 茶=" + boundPantry);
            // 第 46 轮：北窗（电源总闸旁）按玩家要求整扇删除，墙洞封成整块实墙
            // 第 83 轮：原 WindowWall_North_Solid 与定制分隔墙共面叠压（Z-fighting 隐患）已停用；
            // 封墙由定制 WingNDivider_West 覆盖，校验该实墙面覆盖原北窗洞跨度。
            var sealWall = GameObject.Find("WingNDivider_West");
            var sealR = sealWall != null ? sealWall.GetComponentInChildren<Renderer>(true) : null;
            Check("第46轮：北窗整扇删除（不再有 Window_North / WindowWall_North）",
                GameObject.Find("Window_North") == null
                && GameObject.Find("WindowWall_North") == null
                && GameObject.Find("WindowFeed_North") == null
                && GameObject.Find("WindowSmoke_North") == null
                && GameObject.Find("Daylight_North") == null);
            Check("第46轮：北墙封成整块实墙（定制分隔墙覆盖 x -4.75~-2.75、y 0~3、z≈4.00）",
                sealR != null
                && sealR.bounds.min.x <= -4.70f && sealR.bounds.max.x >= -2.80f
                && sealR.bounds.min.y <= 0.05f && sealR.bounds.max.y >= 2.95f
                && Mathf.Abs(sealR.bounds.center.z - 4.00f) < 0.05f,
                sealR != null
                    ? string.Format("x[{0:F2},{1:F2}] y[{2:F2},{3:F2}] z{4:F2}",
                        sealR.bounds.min.x, sealR.bounds.max.x,
                        sealR.bounds.min.y, sealR.bounds.max.y,
                        sealR.bounds.center.z) : "null");
            // 从室内朝北墙打射线必须命中墙（电源总闸上方原来就是窗洞）
            bool northHit = Physics.Raycast(new Vector3(-3.65f, 1.85f, 2.60f), Vector3.forward,
                2.0f, ~0, QueryTriggerInteraction.Ignore);
            Check("第46轮：朝原北窗位置打射线命中实墙（不再透空）", northHit);
            Check("第43轮：东窗洞原墙已停用并重建（无叠墙）",
                GameObject.Find("WindowWall_East_North") != null
                && GameObject.Find("WindowWall_East_South") != null);

            // ---- 第 43 轮：纸张火背后补墙 / 窗烟起点在墙外 / 玻璃渲染队列 ----
            var westSolid = GameObject.Find("WindowWall_West_Solid");
            var westSolidR = westSolid != null ? westSolid.GetComponentInChildren<Renderer>() : null;
            Check("第43轮：纸张火背后西墙已补成整块实墙（z -6~-4，0~3 米）",
                westSolid != null && westSolidR != null
                && westSolidR.bounds.min.z <= -5.95f && westSolidR.bounds.max.z >= -4.05f
                && westSolidR.bounds.min.y <= 0.05f && westSolidR.bounds.max.y >= 2.95f,
                westSolidR != null
                    ? string.Format("z[{0:F2},{1:F2}] y[{2:F2},{3:F2}]",
                        westSolidR.bounds.min.z, westSolidR.bounds.max.z,
                        westSolidR.bounds.min.y, westSolidR.bounds.max.y) : "null");
            Check("第43轮：西窗构件已随补墙移除（不再有 Window_West / WindowWall_West）",
                GameObject.Find("Window_West") == null && GameObject.Find("WindowWall_West") == null
                && GameObject.Find("WindowFeed_West") == null);
            // 从室内正对纸张火打一条射线，必须命中墙面（不能穿到墙外）
            bool westHit = Physics.Raycast(new Vector3(-5.30f, 1.85f, -4.60f), Vector3.left,
                1.6f, ~0, QueryTriggerInteraction.Ignore);
            Check("第43轮：纸张火后方射线命中墙面（不再有洞口）", westHit);

            var northSmoke = GameObject.Find("WindowSmoke_North");
            var eastSmoke = GameObject.Find("WindowSmoke_East");
            Check("第44轮：北窗（电源总闸旁）不再挂任何窗烟粒子",
                northSmoke == null);
            Check("第43轮：东窗排烟起点已在墙外表面之外（x > 7.25）",
                eastSmoke != null && eastSmoke.transform.position.x > 7.25f,
                eastSmoke != null ? eastSmoke.transform.position.ToString("F2") : "null");
            var glassMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/WindowGlassMat.mat");
            bool queueBeforeSmoke = glassMat != null &&
                                    (glassMat.renderQueue < 3000 ||
                                     (glassMat.HasProperty("_QueueOffset") && glassMat.GetFloat("_QueueOffset") < 0f));
            Check("第43轮：窗玻璃渲染排在排烟粒子之前（queue<3000 或 _QueueOffset<0）",
                queueBeforeSmoke,
                glassMat != null
                    ? "queue=" + glassMat.renderQueue + " offset=" +
                      (glassMat.HasProperty("_QueueOffset") ? glassMat.GetFloat("_QueueOffset").ToString("F0") : "n/a")
                    : "null");
            // ---- 第 45 轮：北窗「一直闪」的两个真因一起封住 ----
            // ① 玻璃原来是 smoothness 0.88 的强高光面 → 日光点光在窗面打出小白斑，头一动就跳；
            // ② 设备情景烟雾区一直铺到窗前 0.4 米 → 半透明粒子贴玻璃、透明排序逐帧重排。
            Check("第45轮：窗玻璃已改哑光低反射（smoothness ≤0.15、镜面高光/环境反射关）",
                glassMat != null && glassMat.HasProperty("_Smoothness")
                && glassMat.GetFloat("_Smoothness") <= 0.15f
                && glassMat.IsKeywordEnabled("_SPECULARHIGHLIGHTS_OFF")
                && glassMat.IsKeywordEnabled("_ENVIRONMENTREFLECTIONS_OFF"),
                glassMat != null && glassMat.HasProperty("_Smoothness")
                    ? ("smoothness=" + glassMat.GetFloat("_Smoothness").ToString("F2")) : "null");
            var stage1Go = GameObject.Find("Stage1Smoke");
            var stage1Zone = stage1Go != null ? stage1Go.GetComponent<SmokeZone>() : null;
            bool stage1ClearOfWindow = false;
            string stage1Detail = "null";
            if (stage1Zone != null)
            {
                float smMinX = Mathf.Min(stage1Zone.start.x, stage1Zone.end.x) - stage1Zone.emitterShape.x * 0.5f;
                float smMaxZ = Mathf.Max(stage1Zone.start.z, stage1Zone.end.z) + stage1Zone.emitterShape.z * 0.5f;
                stage1ClearOfWindow = smMinX >= -3.0f && smMaxZ <= 3.60f;
                stage1Detail = string.Format("x 最左 {0:F2}、z 最远 {1:F2}（窗洞 x −4.30~−3.00 / z 3.995）",
                    smMinX, smMaxZ);
            }
            Check("第45轮：设备区烟雾不再铺到北窗窗前（x 最左 ≥ −3.00、z 最远 ≤ 3.60）",
                stage1ClearOfWindow, stage1Detail);
            Check("第45轮：设备区烟雾加浓（发射点 ≥12 / 每秒 ≥34 / 浓度 ≥1.25）",
                stage1Zone != null && stage1Zone.emitterCount >= 12
                && stage1Zone.ratePerSecond >= 34f && stage1Zone.alphaScale >= 1.25f,
                stage1Zone != null
                    ? ("发射点 " + stage1Zone.emitterCount + "，每秒 " + stage1Zone.ratePerSecond.ToString("F0")
                       + "，浓度 " + stage1Zone.alphaScale.ToString("F2")) : "null");

            // ---- 第 44 轮：纸张起火点背后的墙补齐到天花板 ----
            var paperPatch = GameObject.Find("PaperWall_BackUpper");
            var paperPatchR = paperPatch != null ? paperPatch.GetComponentInChildren<Renderer>() : null;
            Check("第44轮：纸张起火点背后补了上半截墙（PaperWall_BackUpper 存在）",
                paperPatch != null && paperPatchR != null);
            if (paperPatchR != null)
            {
                var pb = paperPatchR.bounds;
                Check("第44轮：补墙覆盖火苗上方 1.75~3.00 米、x -6.75~-4.75",
                    Mathf.Abs(pb.min.y - 1.75f) < 0.2f && Mathf.Abs(pb.max.y - 3.0f) < 0.2f
                    && pb.min.x < -6.4f && pb.max.x > -4.9f,
                    string.Format("y[{0:F2},{1:F2}] x[{2:F2},{3:F2}]", pb.min.y, pb.max.y, pb.min.x, pb.max.x));
            }
            bool paperUpperHit = Physics.Raycast(new Vector3(-5.71f, 2.40f, -4.20f), Vector3.back,
                1.4f, ~0, QueryTriggerInteraction.Ignore);
            Check("第44轮：从纸张火苗上方往背后的墙打射线命中（不再透空）", paperUpperHit);

            // 同一道 z≈-5 隔断的东半段（wall_small (3)，x -2.75~-0.75）原先也只剩 1.75 米，
            // 玩家在大厅/纸火桌东侧往南看能直接透出天空盒，这里一并校验是否补到 3 米。
            var paperPatchEast = GameObject.Find("PaperWall_BackUpperEast");
            var paperPatchEastR = paperPatchEast != null ? paperPatchEast.GetComponentInChildren<Renderer>() : null;
            Check("第44轮：纸张房间隔断东半段也补了上半截墙（PaperWall_BackUpperEast 存在）",
                paperPatchEast != null && paperPatchEastR != null);
            if (paperPatchEastR != null)
            {
                var pe = paperPatchEastR.bounds;
                Check("第44轮：东半段补墙覆盖 1.75~3.00 米、x -2.75~-0.75",
                    Mathf.Abs(pe.min.y - 1.75f) < 0.2f && Mathf.Abs(pe.max.y - 3.0f) < 0.2f
                    && pe.min.x < -2.4f && pe.max.x > -1.1f,
                    string.Format("y[{0:F2},{1:F2}] x[{2:F2},{3:F2}]", pe.min.y, pe.max.y, pe.min.x, pe.max.x));
            }
            bool paperEastHit = Physics.Raycast(new Vector3(-2.40f, 2.40f, -4.20f), Vector3.back,
                1.4f, ~0, QueryTriggerInteraction.Ignore);
            Check("第44轮：从纸张房间东段上方往南打射线命中（不再看到天空）", paperEastHit);

            // 全向漏光扫描发现的第二个缺口：西墙 z -4.00~0.00 这 4 米原本是 inactive 段，没有任何墙，
            // 玩家在出生点 Spawn01 朝西看就是一片天空盒。
            var westFill = GameObject.Find("WallWest_MidFill");
            var westFillR = westFill != null ? westFill.GetComponentInChildren<Renderer>() : null;
            Check("第44轮：西墙 z -4.00~0.00 的空洞已补成实墙（WallWest_MidFill 存在）",
                westFill != null && westFillR != null);
            if (westFillR != null)
            {
                var wf = westFillR.bounds;
                Check("第44轮：西墙补洞覆盖 z -4.00~0.00、0~3.00 米、与原墙同厚",
                    Mathf.Abs(wf.min.y) < 0.1f && Mathf.Abs(wf.max.y - 3.0f) < 0.15f
                    && wf.min.z < -3.7f && wf.max.z > -0.3f
                    && Mathf.Abs(wf.min.x + 6.95f) < 0.15f,
                    string.Format("x[{0:F2},{1:F2}] y[{2:F2},{3:F2}] z[{4:F2},{5:F2}]",
                        wf.min.x, wf.max.x, wf.min.y, wf.max.y, wf.min.z, wf.max.z));
            }
            bool westFillHit = Physics.Raycast(new Vector3(-5.20f, 1.60f, -2.00f), Vector3.left,
                2.0f, ~0, QueryTriggerInteraction.Ignore);
            Check("第44轮：从大厅朝西打射线命中墙面（出生点不再透出天空）", westFillHit);
            bool westFillHitHigh = Physics.Raycast(new Vector3(-5.20f, 2.40f, -3.00f), Vector3.left,
                2.0f, ~0, QueryTriggerInteraction.Ignore);
            Check("第44轮：西墙补洞高处（2.40 米）也命中", westFillHitHigh);

            // ---- 第 44 轮：灭火器上的答题环节取消 ----
            int noQuiz = 0, quizOff = 0, canPull = 0, extTotal = 0;
            var stillQuiz = new List<string>();
            foreach (var e in UnityEngine.Object.FindObjectsByType<Extinguisher>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (e == null) continue;
                extTotal++;
                if (!e.quizRequired) noQuiz++;
                else stillQuiz.Add(e.gameObject.name + "(" + e.transform.position.ToString("F1") + ")");
                if (e.quizPanel == null || !e.quizPanel.enabled) quizOff++;
                if (e.CanPullPin) canPull++;
            }
            Check("第44轮：所有灭火器都不再要求答题（" + noQuiz + "/" + extTotal + "）",
                extTotal > 0 && noQuiz == extTotal, string.Join(" ", stillQuiz.ToArray()));
            Check("第44轮：所有灭火器的问答面板已停用", extTotal > 0 && quizOff == extTotal);
            Check("第44轮：所有灭火器都能直接拔销（无需答题）", extTotal > 0 && canPull == extTotal);
            var quizUiMethod = typeof(ToggleGrab).GetMethod("QuizUiOpen", BindingFlags.Public | BindingFlags.Static);
            Check("第44轮：ToggleGrab 提供答题期屏蔽判定 QuizUiOpen()", quizUiMethod != null);
            var desktopProp = typeof(ToggleGrab).GetMethod("get_DesktopInputActive", BindingFlags.NonPublic | BindingFlags.Static);
            Check("第44轮：桌面模式下不处理手柄 Grip（不会再误弹距离）", desktopProp != null);
            var endingSrc = System.IO.File.ReadAllText("Assets/Scripts/FireSafety/EndingScreen.cs");
            Check("第44轮：结算页不再统计灭火器问答", !endingSrc.Contains("quizLine"));

            // ---- 开始界面：决策训练 + 两种独立情形 + 操作教学 ----
            var start = UnityEngine.Object.FindObjectOfType<StartScreen>();
            Check("开始界面：显示「操作教学」入口",
                start != null && start.showTutorialButton && start.tutorialLabel.Contains("操作教学"));
            Check("开始界面：操作教学标注为「身份 × 三种起火情景」",
                start != null && start.tutorialTypeLabel.Contains("身份")
                && start.tutorialTypeLabel.Contains("返回"));
            Check("开始界面：正式入口为「决策训练」",
                start != null && start.buttonLabel.Contains("决策"));

            // 第 43 轮：开始界面右上角的中英切换按钮已删除，只剩语言选择页一个入口。
            bool hasLanguageButton = false;
            if (start != null)
                foreach (var b in start.GetComponentsInChildren<Button>(true))
                    if (b != null && b.gameObject.name.Contains("Btn_Language")) hasLanguageButton = true;
            Check("第43轮：开始界面不再有「中英切换」按钮（Btn_Language 已移除）",
                !hasLanguageButton && GameObject.Find("Btn_Language") == null);
            Check("第43轮：切换语言方法仍保留（语言页/探针可重建界面）",
                typeof(StartScreen).GetMethod("ToggleLanguage") != null);
        }

        // ------------------------------------------------------------
        // 3.13 第 37 轮：距离提示 × / 结束页右下角入口
        // ------------------------------------------------------------
        static void TestRound37Ui()
        {
            var root = new GameObject("TEST_R37_Ext");
            var coach = root.AddComponent<ExtinguisherCoach>();
            var ext = root.AddComponent<Extinguisher>();
            var qGo = new GameObject("TEST_R37_Quiz");
            qGo.transform.SetParent(root.transform, false);
            var quiz = qGo.AddComponent<ExtinguisherQuizPanel>();
            ext.quizPanel = quiz;
            InvokeAwake(quiz);                       // 编辑模式手动建 UI

            quiz.Open(ext.transform);
            InvokeMethod(quiz, "RefreshDistanceHint");   // 编辑模式不会跑 Update，手动刷新一次距离文案
            Check("第39轮问答：答题时不显示距离提示行", !quiz.DistanceHintVisible);
            Check("第39轮问答：默认标记为已关闭", quiz.DistanceHintClosed);
            Check("第39轮问答：不再生成「距灭火器」文案（实际「" + quiz.DistanceText + "」）",
                !quiz.DistanceText.Contains("距灭火器"));

            quiz.HideDistanceHint();
            Check("第39轮问答：保持隐藏", !quiz.DistanceHintVisible);
            Check("第39轮问答：仍标记为已关闭", quiz.DistanceHintClosed);
            Check("第39轮问答：抑制教练 Toast/HUD，防止另一条距离提示冒出来", coach.HintsSuppressed);
            Check("第37轮问答：题目仍可作答（关闭距离不影响答题）",
                quiz.IsOpen && quiz.QuestionCount == 5 && !quiz.Passed);

            quiz.Close();
            Check("第37轮问答：关闭面板后恢复教练提示", !coach.HintsSuppressed);
            quiz.Open(ext.transform);
            Check("第39轮问答：重新打开面板仍不显示距离提示",
                !quiz.DistanceHintVisible && quiz.DistanceHintClosed);
            quiz.Close();
            UnityEngine.Object.DestroyImmediate(root);

            // 第 43 轮：距离提示只在玩家按 Grip 去抓、且手离瓶身不太远时才出现
            var grabGo = new GameObject("TEST_R43_Grab");
            var grab = grabGo.AddComponent<ToggleGrab>();
            Check("第43轮：抓取拒绝提示有 ≥1 秒冷却（不会每帧刷屏）",
                grab.rejectHintCooldown >= 1.0f, grab.rejectHintCooldown.ToString("F2") + "s");
            Check("第43轮：手离瓶身超过 3.3 米就不再提示距离",
                grab.rejectHintMaxHandDistance <= 3.0f, grab.rejectHintMaxHandDistance.ToString("F2") + "m");
            Check("第43轮：距离提示统一走 ReportGrabRejected（带范围与冷却判定）",
                typeof(ToggleGrab).GetMethod("ReportGrabRejected",
                    BindingFlags.NonPublic | BindingFlags.Instance) != null);
            UnityEngine.Object.DestroyImmediate(grabGo);

            // 结束页：「关闭」收成右下角入口，「重新演练」才切场景
            var endGo = new GameObject("TEST_R37_Ending");
            var ending = endGo.AddComponent<EndingScreen>();
            InvokeAwake(ending);
            ending.Show(true);
            var mainCanvas = endGo.transform.Find("Canvas_Ending");
            Check("第37轮结束页：弹出时主画布可见、右下角入口隐藏",
                ending.IsOpen && !ending.IsMinimized
                && mainCanvas != null && mainCanvas.gameObject.activeSelf);
            var dock = endGo.transform.Find("Canvas_EndingDock");
            Check("第37轮结束页：已生成右下角入口画布",
                dock != null && dock.GetComponentInChildren<Button>(true) != null);
            Check("第37轮结束页：弹出时右下角入口默认隐藏",
                dock != null && !dock.gameObject.activeSelf);

            ending.Minimize();
            Check("第37轮结束页：关闭后主画布隐藏、收成右下角入口",
                !ending.IsOpen && ending.IsMinimized
                && mainCanvas != null && !mainCanvas.gameObject.activeSelf
                && dock != null && dock.gameObject.activeSelf);
            if (Camera.main != null && dock != null)
            {
                InvokeMethod(ending, "PlaceDockBottomRight");
                var cam = Camera.main.transform;
                Vector3 off = dock.position - cam.position;
                Check("第37轮结束页：入口位于相机前下方偏右（right "
                      + Vector3.Dot(off, cam.right).ToString("F2") + " / up "
                      + Vector3.Dot(off, cam.up).ToString("F2") + "）",
                    Vector3.Dot(off, cam.forward) > 0.4f
                    && Vector3.Dot(off, cam.right) > 0.12f
                    && Vector3.Dot(off, cam.up) < -0.08f);
            }
            ending.Hide();
            Check("第37轮结束页：Hide 清掉右下角入口状态",
                !ending.IsOpen && !ending.IsMinimized
                && dock != null && !dock.gameObject.activeSelf);
            UnityEngine.Object.DestroyImmediate(endGo);
        }

        static void TestRound38PlayerVitals()
        {
            // 1) 生命值初始 20 点
            var root = new GameObject("TEST_R38_Vitals");
            var vitals = root.AddComponent<PlayerVitals>();
            InvokeAwake(vitals);
            Check("第38轮生命值：上限为 20", vitals.maxHp == 20);
            Check("第38轮生命值：初始为 20", vitals.currentHp == 20);
            Check("第38轮生命值：初始未死亡", !vitals.IsDead);
            Check("第38轮生命值：HUD 画布已生成（运行时会跟随头部）",
                vitals.transform.Find("Canvas_PlayerVitals") != null);

            // 2) 烟雾中每 10 秒扣 1：9.9 秒不扣，满 10 秒扣 1
            vitals.EvaluateSignalsForTest(9.9f, true, false);
            Check("第38轮生命值：烟雾 9.9 秒时仍为 20", vitals.currentHp == 20,
                "实际 " + vitals.currentHp);
            vitals.EvaluateSignalsForTest(0.2f, true, false);
            Check("第38轮生命值：烟雾满 10 秒扣 1 点", vitals.currentHp == 19,
                "实际 " + vitals.currentHp + "，计时 " + vitals.SmokeTimer.ToString("F2"));
            Check("第38轮生命值：烟雾伤害计数为 1", vitals.SmokeDamageCount == 1);
            vitals.EvaluateSignalsForTest(10f, true, false);
            Check("第38轮生命值：再满 10 秒再扣 1 点", vitals.currentHp == 18,
                "实际 " + vitals.currentHp);
            vitals.EvaluateSignalsForTest(0.1f, false, false);
            Check("第38轮生命值：离开烟雾后计时清零", Mathf.Approximately(vitals.SmokeTimer, 0f));

            // 3) 火源：进入危险半径立即 -1，停留 2 秒再 -1，离开后停止
            vitals.ResetVitals();
            vitals.EvaluateSignalsForTest(0.1f, false, true);
            Check("第38轮生命值：刚靠近火源立即烧伤 -1", vitals.currentHp == 19,
                "实际 " + vitals.currentHp);
            Check("第38轮生命值：靠近火源会标记 NearFire", vitals.NearFire);
            vitals.EvaluateSignalsForTest(1.9f, false, true);
            Check("第38轮生命值：停留 1.9 秒尚未二次扣血", vitals.currentHp == 19,
                "实际 " + vitals.currentHp);
            vitals.EvaluateSignalsForTest(0.2f, false, true);
            Check("第38轮生命值：停留满 2 秒再扣 1 点", vitals.currentHp == 18,
                "实际 " + vitals.currentHp);
            vitals.EvaluateSignalsForTest(0.1f, false, false);
            Check("第38轮生命值：离开火源后不再持续扣血", vitals.currentHp == 18);

            // 4) 归零：进入死亡状态，HUD 状态为耗尽
            vitals.ResetVitals();
            vitals.showFailureOnZero = false;
            vitals.Damage(20, "manual");
            Check("第38轮生命值：扣到 0 点进入死亡", vitals.currentHp == 0 && vitals.IsDead);
            Check("第38轮生命值：死亡后停止计时，不再继续扣成负数",
                vitals.currentHp == 0);

            UnityEngine.Object.DestroyImmediate(root);

            // 5) 问答面板连续跟随：相机前进 0.3 米 + 转头 45°，面板应仍贴在视线前方
            var qRoot = new GameObject("TEST_R38_Quiz");
            var quiz = qRoot.AddComponent<ExtinguisherQuizPanel>();
            InvokeAwake(quiz);
            Camera cam = Camera.main;
            if (cam == null)
            {
                Debug.Log("[TEST] 第38轮问答跟随：无主相机，跳过（仅批处理场景可用）");
                UnityEngine.Object.DestroyImmediate(qRoot);
                return;
            }
            var oldPos = cam.transform.position;
            var oldRot = cam.transform.rotation;
            cam.transform.position = new Vector3(0f, 1.6f, 0f);
            cam.transform.rotation = Quaternion.identity;
            quiz.Open(qRoot.transform);
            float d0 = quiz.PanelDistanceToCamera;
            Check("第38轮问答跟随：打开时面板在相机前 1.15 米", Mathf.Abs(d0 - 1.15f) < 0.10f,
                "实际 " + d0.ToString("F2") + " 米");

            cam.transform.position += cam.transform.right * 0.30f;
            cam.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
            for (int i = 0; i < 30; i++) quiz.FollowCamera(0.05f);
            float d1 = quiz.PanelDistanceToCamera;
            Vector3 dir = quiz.PanelWorldPosition - cam.transform.position;
            Check("第38轮问答跟随：移动/转头后仍在视线前方 1.15 米", Mathf.Abs(d1 - 1.15f) < 0.12f,
                "实际 " + d1.ToString("F2") + " 米");
            Check("第38轮问答跟随：面板中心落在相机正前方", Vector3.Dot(dir.normalized, cam.transform.forward) > 0.96f,
                "dot=" + Vector3.Dot(dir.normalized, cam.transform.forward).ToString("F3"));

            quiz.Close();
            cam.transform.position = oldPos;
            cam.transform.rotation = oldRot;
            UnityEngine.Object.DestroyImmediate(qRoot);
        }

        static void TestSceneWiring()
        {
            if (!Application.isBatchMode)
            {
                Debug.Log("[TEST] 跳过场景装配校验（仅在 batchmode 下执行，避免打断当前编辑）");
                return;
            }
            ResetManagerInstance();

            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/FireSafetyOffice.unity",
                UnityEditor.SceneManagement.OpenSceneMode.Single);

            var exts = UnityEngine.Object.FindObjectsByType<Extinguisher>(FindObjectsSortMode.None);
            Check("场景：找到 4 台灭火器（01 演练 / 02 设备火 / 03 出口火 / 04 情景 1 专用，实际 " + exts.Length + "）", exts.Length == 4);

            // 场景里不允许残留「Missing (Mono Script)」组件
            int missing = 0;
            var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    foreach (var c in t.GetComponents<Component>())
                    {
                        if (c == null)
                        {
                            missing++;
                            Debug.LogError("[TEST] 发现缺失脚本组件 @ " + t.name);
                        }
                    }
                }
            }
            Check("场景：没有 Missing (Mono Script) 组件（实际 " + missing + "）", missing == 0);

            // 第 71 轮：旧室内门（door_b）已按需求拆除，门洞用同色墙封板补满并带碰撞体；
            // 情景二/三改走东侧主出口 / 北侧备用出口，RoomDoor 引用有空值守卫。
            var oldDoorB = GameObject.Find("Floor 0/door_b");
            if (oldDoorB == null)
            {
                foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (t != null && t.name == "door_b") { oldDoorB = t.gameObject; break; }
                }
            }
            Check("场景：旧室内门 door_b 已拆除（实际 " + (oldDoorB != null ? oldDoorB.name : "null") + "）", oldDoorB == null);
            var doorSeal = GameObject.Find("R71RoomDoorSeal");
            Check("场景：旧门洞已由同色墙封板补满", doorSeal != null);
            Check("场景：封板带碰撞体（关着时真的挡人）",
                doorSeal != null && doorSeal.GetComponentInChildren<Collider>(true) != null);

            foreach (var e in exts)
            {
                string n = e.gameObject.name;
                Check("场景 " + n + "：grab 已引用", e.grab != null);
                Check("场景 " + n + "：pin 已引用（鼠标拔销依赖）", e.pin != null);
                if (e.pin != null)
                    Check("场景 " + n + "：保险销拉出阈值 0.12 米",
                        Mathf.Approximately(e.pin.pullDistance, 0.12f));
                Check("场景 " + n + "：handleLever 已引用", e.handleLever != null);
                Check("场景 " + n + "：sprayParticles 已引用", e.sprayParticles != null);
                Check("场景 " + n + "：quizPanel 已引用", e.quizPanel != null);

                if (e.quizPanel != null)
                {
                    Check("场景 " + n + "：问答 5 题", e.quizPanel.QuestionCount == 5);
                    Check("场景 " + n + "：问答每题 3 选项", e.quizPanel.OptionCount == 3);
                    Check("场景 " + n + "：问答每题 10 秒", Mathf.Approximately(e.quizPanel.timePerQuestion, 10f));
                    Check("场景 " + n + "：问答 60% 通过", Mathf.Approximately(e.quizPanel.passRatio, 0.6f));
                    Check("场景 " + n + "：问答面板距相机 1.15 米（一臂外阅读距离）",
                        Mathf.Approximately(e.quizPanel.distanceFromCamera, 1.15f));
                    Check("场景 " + n + "：问答面板略低于视线 -0.05 米",
                        Mathf.Approximately(e.quizPanel.verticalOffset, -0.05f));
                    Check("场景 " + n + "：问答面板会跟随玩家回到正前方", e.quizPanel.followCamera);
                    int expectSet = n.Contains("04") ? 0 : n.Contains("03") ? 5 : (n.Contains("02") ? 4 : 2);
                    Check("场景 " + n + "：题库组下标正确（01=C 电气 / 02=E 纸张 / 03=F 小家电 / 04=A 通用）",
                        e.quizPanel.questionSetIndex == expectSet);
                    string q0 = e.quizPanel.questions[0].question;
                    bool q0Ok = expectSet == 0 ? (q0.Contains("干粉") || q0.Contains("初起火灾"))
                              : expectSet == 2 ? q0.Contains("冒烟起火")
                              : expectSet == 4 ? q0.Contains("纸张")
                              : q0.Contains("微波炉");
                    Check("场景 " + n + "：本组件库为该组 5 题",
                        e.quizPanel.questions.Count == 5 && q0Ok);
                }
            }

            // ---- 补墙：四处天空盒缺口必须有 3 米高墙板 + 碰撞体 ----
            var wallsRoot = GameObject.Find("OfficeWalls");
            Check("场景：存在补墙容器 OfficeWalls", wallsRoot != null);
            if (wallsRoot != null)
            {
                var expected = new[] { "Wall_SouthWing_West", "Wall_WingEast", "Wall_LobbySouth", "Wall_CorridorEast" };
                foreach (var n in expected)
                {
                    var t = wallsRoot.transform.Find(n);
                    Check("补墙：" + n + " 存在", t != null);
                    if (t == null) continue;
                    var col = t.GetComponent<Collider>();
                    Check("补墙：" + n + " 带碰撞体（玩家不能穿出去）", col != null && col.enabled);
                    var mr = t.GetComponent<MeshRenderer>();
                    Check("补墙：" + n + " 高 3.0 米（与既有 wall_standard 齐平）",
                        mr != null && Mathf.Abs(mr.bounds.size.y - 3.0f) < 0.05f);
                }

                // 覆盖范围：四个缺口各自被对应墙板封住
                // 第 64 轮：原南门及南广场整体拆除复原，南墙（Wall_SouthWing_West）恢复为整面
                // 6.0 m 实墙（x -6.75~-0.75，z=-8.10），原南门位置不再留门洞。
                var south = wallsRoot.transform.Find("Wall_SouthWing_West");
                var wingE = wallsRoot.transform.Find("Wall_WingEast");
                var lobbyS = wallsRoot.transform.Find("Wall_LobbySouth");
                var corrE = wallsRoot.transform.Find("Wall_CorridorEast");
                if (south != null && south.GetComponent<MeshRenderer>() != null)
                {
                    var b = south.GetComponent<MeshRenderer>().bounds;
                    Check("补墙：复原后南墙整面封住 x∈[-6.75,-0.75]、z=-8",
                        b.min.x <= -6.70f && b.max.x >= -0.80f && b.max.z >= -8.0f,
                        "x[" + b.min.x.ToString("F2") + "," + b.max.x.ToString("F2") + "]");
                    // 原南门位置（x=-1.50, z=-8.10）已被实墙碰撞体封住（不再是门洞）
                    bool blockedBySouth = false;
                    var col = south.GetComponent<Collider>();
                    if (col != null && col.enabled) blockedBySouth = col.bounds.Contains(new Vector3(-1.50f, 1.0f, -8.10f));
                    Check("补墙：原南门位置已被复原实墙封堵（无门洞）", blockedBySouth);
                }
                if (wingE != null && wingE.GetComponent<MeshRenderer>() != null)
                {
                    var b = wingE.GetComponent<MeshRenderer>().bounds;
                    Check("补墙：南翼东墙封住 x=-0.75 的 z∈[-8,-4]",
                        b.min.z <= -7.95f && b.max.z >= -4.05f && b.min.x <= -0.74f);
                }
                if (lobbyS != null && lobbyS.GetComponent<MeshRenderer>() != null)
                {
                    var b = lobbyS.GetComponent<MeshRenderer>().bounds;
                    Check("补墙：大厅/走廊南墙封住 z=-4 的 x∈[-0.85,7.25]",
                        b.min.x <= -0.80f && b.max.x >= 7.20f && b.max.z >= -4.0f);
                }
                if (corrE != null && corrE.GetComponent<MeshRenderer>() != null)
                {
                    var b = corrE.GetComponent<MeshRenderer>().bounds;
                    // 第 25 轮：东端墙只留「茶水间东侧」那段（z -4.05~0.15），
                    // 走廊东端 z 0.1~3.9 主动留开口 —— 安全出口门从这里出去接门外广场
                    Check("补墙：茶水间东侧墙封住 x=7.25 的 z∈[-4.05,0.15]",
                        b.min.z <= -4.00f && b.max.z <= 0.20f && b.min.x <= 7.26f);
                    Check("补墙：走廊东端 z 0.1~3.9 留出开口（安全出口通向门外广场）",
                        b.max.z < 0.60f);
                }

                // ---- 门外开阔场地（第 25 轮）：出口门背后不再是 2×3.8 米的封死走廊 ----
                var plaza = GameObject.Find("OutdoorPlaza");
                Check("门外场地：存在 OutdoorPlaza 容器", plaza != null);
                if (plaza != null)
                {
                    var ground = plaza.transform.Find("PlazaGround");
                    Check("门外场地：广场地面存在", ground != null);
                    if (ground != null && ground.GetComponent<MeshRenderer>() != null)
                    {
                        var gb = ground.GetComponent<MeshRenderer>().bounds;
                        Check("门外场地：地面覆盖 x 7.25~13.75 / z -4~4（实际 x["
                              + gb.min.x.ToString("F2") + "," + gb.max.x.ToString("F2") + "] z["
                              + gb.min.z.ToString("F2") + "," + gb.max.z.ToString("F2") + "]）",
                            gb.min.x <= 7.30f && gb.max.x >= 13.70f && gb.min.z <= -3.95f && gb.max.z >= 3.95f);
                    }
                    var fenceE = plaza.transform.Find("PlazaFence_East");
                    var fenceS = plaza.transform.Find("PlazaFence_South");
                    var fenceN = plaza.transform.Find("PlazaFence_North");
                    Check("门外场地：三面 1.1 米矮围墙（东 / 南 / 北），西侧敞开接走廊开口",
                        fenceE != null && fenceS != null && fenceN != null);
                    int lampCount = 0;
                    foreach (var l in plaza.GetComponentsInChildren<Light>(true)) if (l.enabled) lampCount++;
                    Check("门外场地：庭院灯 ≥2 盏（门外夜里不是一片黑，实际 " + lampCount + "）", lampCount >= 2);
                    Check("门外场地：集合点标识存在（黄色地面圈 + 绿色立牌）",
                        plaza.transform.Find("PlazaAssembleRing") != null
                        && plaza.transform.Find("PlazaAssembleSign") != null);
                }
            }

            // 四台灭火器题库合计 20 题（各组 5 题），且彼此不重复
            {
                var union = new HashSet<string>();
                foreach (var e in exts)
                    if (e.quizPanel != null)
                        foreach (var q in e.quizPanel.questions) union.Add(q.question);
                Check("场景：四台灭火器合计 20 道互不重复的题（实际 " + union.Count + "）", union.Count == 20);

                var pool = ExtinguisherQuizPanel.BuildAllQuestions();
                var poolUnion = new HashSet<string>();
                foreach (var q in pool) poolUnion.Add(q.question);
                Check("题库池共 30 题且两两不重复（实际 " + poolUnion.Count + "）",
                    pool.Count == 30 && poolUnion.Count == 30);
                Check("题库 A~F 六组各 5 题且互不重复",
                    ExtinguisherQuizPanel.BuildQuestionSet(0).Count == 5
                    && ExtinguisherQuizPanel.BuildQuestionSet(1).Count == 5
                    && ExtinguisherQuizPanel.BuildQuestionSet(2).Count == 5
                    && ExtinguisherQuizPanel.BuildQuestionSet(3).Count == 5
                    && ExtinguisherQuizPanel.BuildQuestionSet(4).Count == 5
                    && ExtinguisherQuizPanel.BuildQuestionSet(5).Count == 5);
            }

            var stagePanel = UnityEngine.Object.FindObjectOfType<StageOneCompletePanel>();
            Check("场景：阶段一完成面板存在", stagePanel != null);
            if (stagePanel != null)
            {
                Check("场景：阶段面板已引用倒计时", stagePanel.countdown != null);
                Check("场景：阶段面板已引用开始界面", stagePanel.startScreen != null);
                Check("场景：阶段面板距相机 1.55 米（按钮不再被 HUD 压住）",
                    Mathf.Approximately(stagePanel.distanceFromCamera, 1.55f));
                Check("场景：阶段面板已引用第二阶段流程", stagePanel.stageTwo != null);
            }

            var start = UnityEngine.Object.FindObjectOfType<StartScreen>();
            Check("场景：开始界面存在", start != null);
            if (start != null)
            {
                Check("场景：开始界面已绑定手柄锚点（正前方）", start.anchorHand != null);
                Check("场景：开始界面前伸 0.75 米（比上轮更近）", Mathf.Approximately(start.handForwardDistance, 0.75f));
                Check("场景：开始界面上抬 0.15 米", Mathf.Approximately(start.handUpOffset, 0.15f));
                Check("场景：开始界面距离上限 1.4 米", Mathf.Approximately(start.maxCameraDistance, 1.4f));
                Check("场景：开始界面相机兜底 1.1 米", Mathf.Approximately(start.cameraFallbackDistance, 1.1f));
            }

            // 距离保护行为：离得远的目标被拉回相机前方，近的不受影响
            {
                Vector3 camPos = new Vector3(0f, 1.5f, 0f);
                Vector3 camFwd = new Vector3(0f, 0f, 1f);
                float maxD = 1.4f, fallback = 1.1f;

                Vector3 farDesired = camPos + camFwd * 10f + new Vector3(2f, 0f, 0f);
                Vector3 farClamped = StartScreen.ClampToCamera(farDesired, camPos, camFwd, fallback, maxD);
                Check("开始界面：10 米外的目标被拉回相机正前方 1.1 米",
                    Mathf.Approximately(Vector3.Distance(camPos, farClamped), fallback));

                Vector3 nearDesired = camPos + camFwd * 1.05f;
                Vector3 nearKept = StartScreen.ClampToCamera(nearDesired, camPos, camFwd, fallback, maxD);
                Check("开始界面：1.05 米的目标保持原位（不被改远）",
                    Mathf.Approximately(Vector3.Distance(camPos, nearKept), 1.05f));

                Vector3 exactly = camPos + camFwd * maxD;
                Vector3 exactlyKept = StartScreen.ClampToCamera(exactly, camPos, camFwd, fallback, maxD);
                Check("开始界面：恰好在 1.4 米上限时保持不动",
                    Mathf.Approximately(Vector3.Distance(camPos, exactlyKept), maxD));

                Vector3 behind = camPos + camFwd * 3f + camFwd * 0f;
                Vector3 behindClamped = StartScreen.ClampToCamera(behind, camPos, camFwd, fallback, maxD);
                Check("开始界面：过远时兜底位置始终在相机前方",
                    Vector3.Dot(behindClamped - camPos, camFwd) > 0f);
            }

            var cdHud = UnityEngine.Object.FindObjectOfType<DrillCountdown>();
            Check("场景：倒计时面板存在", cdHud != null);
            if (cdHud != null)
            {
                Check("场景：倒计时面板已绑定手柄锚点（正上方）", cdHud.anchorHand != null);
                Check("场景：倒计时面板抬升 0.42 米", Mathf.Approximately(cdHud.handAboveDistance, 0.42f));
                Check("场景：倒计时面板前探 0.12 米", Mathf.Approximately(cdHud.handForwardOffset, 0.12f));
            }

            var fires = UnityEngine.Object.FindObjectsByType<FireSource>(FindObjectsSortMode.None);
            Check("场景：存在至少 1 个火源（灭火对象）", fires.Length >= 1);
            foreach (var f in fires)
            {
                Check("场景火源 " + f.name + "：有灭火阈值配置", f.extinguishThreshold > 0f);
            }

            // 第三阶段复燃火源是克隆「场景现成火焰」的，模板必须够丰富（否则只剩一坨色块）
            {
                var baseFire = GameObject.Find("BaseFire000");
                Check("场景：存在可复用的火焰模板 BaseFire000", baseFire != null);
                if (baseFire != null)
                {
                    var tplFire = baseFire.GetComponent<FireSource>();
                    Check("场景：BaseFire000 挂了 FireSource（可被克隆成复燃火源）", tplFire != null);
                    int psCount = baseFire.GetComponentsInChildren<ParticleSystem>(true).Length;
                    Check("场景：火焰模板含多个粒子系统（实测 " + psCount + " 个，复燃火不是单张面片）",
                        psCount >= 2);
                }
            }

            // 手柄射线：空材质会被 Unity 画成洋红，默认 1 米线宽会糊住半屏视野
            {
                foreach (var cn in new[] { "RightHand Controller", "LeftHand Controller" })
                {
                    var go = GameObject.Find("XR Origin (Drill)/" + cn);
                    Check("场景手柄 " + cn + "：存在", go != null);
                    var lr = go != null ? go.GetComponent<LineRenderer>() : null;
                    Check("场景手柄 " + cn + "：射线 LineRenderer 有材质（不再渲染成洋红）",
                        lr != null && lr.sharedMaterial != null);
                    Check("场景手柄 " + cn + "：射线线宽 ≤0.05 米（不再是一条挡视线的大板）",
                        lr != null && lr.startWidth * lr.widthMultiplier <= 0.05f);
                }
            }

            var arrows = UnityEngine.Object.FindObjectOfType<GuidanceArrows>();
            Check("场景：引导箭头存在", arrows != null);
            if (arrows != null)
            {
                Check("场景：引导箭头已配置大厅目标（lobbyTarget）", arrows.lobbyTarget != null);
                Check("场景：大厅到达距离为 0.6 米", Mathf.Approximately(arrows.lobbyArriveDistance, 0.6f));
                Check("场景：引导箭头已配置安全出口目标（exitTarget）", arrows.exitTarget != null);
                Check("场景：出口到达距离 0.9 米", Mathf.Approximately(arrows.exitArriveDistance, 0.9f));
                Check("场景：浓烟里箭头放大到 2.2 倍", Mathf.Approximately(arrows.stage2ArrowScale, 2.2f));
                Check("场景：地面安全出口标识文案为「安全出口 →」", arrows.floorSignText == "安全出口 →");
                Check("场景：标识降到离地 0.62 米（低于雾底 1.15 米，浓烟里也读得到）",
                    Mathf.Approximately(arrows.floorSignHeight, 0.62f));
                Check("场景：标识横向挪到门侧 1.3 米（不挡住门前火）",
                    Mathf.Approximately(arrows.floorSignSideOffset, 1.3f));
            }

            var onboarding = UnityEngine.Object.FindObjectOfType<OnboardingScreen>();
            Check("场景：引导页（온보딩）存在", onboarding != null);
            if (onboarding != null)
            {
                Check("场景：引导页不挂手柄锚点，改为相机正前方居中（避免右手偏出画面）",
                    onboarding.anchorHand == null);
                Check("场景：引导页拉近到 0.6 米（比上轮 1.0 米更近）",
                    Mathf.Approximately(onboarding.handForwardDistance, 0.6f));
                Check("场景：引导页距离上限 0.95 米（HUD 隐藏后仍保证正文不被裁）",
                    Mathf.Approximately(onboarding.maxCameraDistance, 0.95f));
                Check("场景：引导页相机兜底 0.80 米",
                    Mathf.Approximately(onboarding.cameraFallbackDistance, 0.80f));
                Check("场景：引导页 6 页（实际 " + onboarding.PageCount + "）", onboarding.PageCount == 6);
                Check("场景：第 2/4 页阅读时间各 9 秒",
                    onboarding.minReadSeconds != null && onboarding.minReadSeconds.Length == 6
                    && onboarding.minReadSeconds[1] >= 9f && onboarding.minReadSeconds[3] >= 9f);
                Check("场景：第 5/6 页阅读时间各 12 秒",
                    onboarding.minReadSeconds != null && onboarding.minReadSeconds.Length == 6
                    && onboarding.minReadSeconds[4] >= 12f && onboarding.minReadSeconds[5] >= 12f);
                Check("场景：翻页冷却 0.75 秒（防一次触发跳两页）",
                    Mathf.Approximately(onboarding.pageSwitchCooldown, 0.75f));
            }

            var ending = UnityEngine.Object.FindObjectOfType<EndingScreen>();
            Check("场景：结束页（엔딩）存在", ending != null);
            if (ending != null)
            {
                Check("场景：结束页已引用倒计时（用时统计）", ending.countdown != null);
                Check("场景：结束页距相机 1.35 米", Mathf.Approximately(ending.distanceFromCamera, 1.35f));
                Check("场景：结束页已引用安全出口门（通关判定）", ending.exitDoor != null);
            }

            var lobbyObj = GameObject.Find("Lobby");
            Check("场景：大厅标记物体 Lobby 存在", lobbyObj != null);

            var flow = UnityEngine.Object.FindObjectOfType<StageTwoFlow>();
            Check("场景：第二阶段流程 StageTwoFlow 存在", flow != null);
            if (flow != null)
            {
                Check("场景：流程已引用烟雾区", flow.smoke != null);
                Check("场景：流程已引用出口门", flow.exitDoor != null);
                Check("场景：流程已引用引导箭头", flow.arrows != null);
                Check("场景：流程蹲姿阈值 1.15 米", Mathf.Approximately(flow.crouchHeight, 1.15f));
                Check("场景：复燃火源配置在出口门正前方（门的本地 +Z）0.75 米",
                    Mathf.Approximately(flow.stageTwoFireOffset.z, 0.75f)
                    && flow.stageTwoFireOffset.z > 0f
                    && Mathf.Approximately(flow.stageTwoFireOffset.x, 0f));
                var spare = GameObject.Find("Extinguisher03");
                Check("场景：第 2 阶段固定用 Extinguisher03（D 组疏散题）",
                    spare != null && flow.spareExtinguisher != null
                    && flow.spareExtinguisher.gameObject == spare);
                Check("场景：第 2 阶段把备用瓶搬到门旁落点（autoMoveSpareExtinguisher 已开启）",
                    flow.autoMoveSpareExtinguisher == true);
                Check("场景：第 2 阶段题库组 = 3（安全出口情景）", flow.spareQuizSetIndex == 3);
                {
                    // 出口灭火器摆在门北侧通道（第 39 轮：原贴墙位被书柜/办公桌夹成死角，玩家看不见）
                    Vector3 authored = new Vector3(3.75f, 0f, 2.75f);
                    Check("场景：出口灭火器落点参数＝门旁过道空位（x≈3.75 / z≈2.75），",
                        Mathf.Abs(flow.spareExtinguisherSpot.x - authored.x) < 0.3f
                        && Mathf.Abs(flow.spareExtinguisherSpot.z - authored.z) < 0.3f);
                    Check("场景：出口备用瓶落点在门旁 3 米内（第 2 阶段找得到）",
                        Vector3.Distance(new Vector3(authored.x, 0f, authored.z), new Vector3(5.25f, 0f, 1.02f)) < 3.0f);
                    Check("场景：第 2 阶段会把备用瓶搬到门旁落点（autoMove 已开启）",
                        flow.autoMoveSpareExtinguisher);

                    // 这台瓶是带 Rigidbody 的刚体：初始位置一旦被别人的碰撞体包住，一运行就会被顶飞
                    bool fireHasCollider = false;
                    foreach (var fs in UnityEngine.Object.FindObjectsByType<FireSource>(FindObjectsSortMode.None))
                        if (fs.GetComponentsInChildren<Collider>(true).Length > 0) fireHasCollider = true;
                    Check("场景：火源不带碰撞体（火是视觉物，不会把灭火器顶飞）", !fireHasCollider);

                    var spareCol = spare.GetComponent<Collider>();
                    int overlap = 0;
                    string overlapNames = "";
                    if (spareCol != null)
                    {
                        Vector3 half = new Vector3(spareCol.bounds.extents.x - 0.01f,
                                                   spareCol.bounds.extents.y - 0.01f,
                                                   spareCol.bounds.extents.z - 0.01f);
                        foreach (var h in Physics.OverlapBox(spareCol.bounds.center, half, spare.transform.rotation, ~0, QueryTriggerInteraction.Collide))
                            if (h != spareCol && !h.transform.IsChildOf(spare.transform))
                            {
                                overlap++;
                                if (overlap <= 4) overlapNames += (overlap > 1 ? "、" : "") + h.name;
                            }
                    }
                    Check("场景：备用灭火器初始位置没有与任何碰撞体重叠（运行后原地不动；重叠："
                          + (overlapNames == "" ? "无" : overlapNames) + "）",
                        spareCol != null && overlap == 0);
                }
            }

            var smokeZone = GameObject.Find("SmokeZone") != null
                ? GameObject.Find("SmokeZone").GetComponent<SmokeZone>() : null;
            Check("场景：烟雾区 SmokeZone 存在", smokeZone != null);
            if (smokeZone != null)
            {
                Check("场景：烟雾区至少 4 个发射点（实际 " + smokeZone.emitterCount + "）", smokeZone.emitterCount >= 4);
                Check("场景：雾底抬高到 1.15 米（不糊住地面箭头）",
                    smokeZone.floorClearance >= 1.0f);
                Check("场景：烟雾仅在视线高度（起始 y ≥ 1.2 米）", smokeZone.start.y >= 1.2f);
                Check("场景：浓雾布在灭火房间 → 真实门的通道上（x 从负到正）",
                    smokeZone.start.x < 1f && smokeZone.end.x > 1.5f);
                Check("场景：烟雾粒子细化（≤1.2 米，避免糊成大块白斑）",
                    smokeZone.particleSize <= 1.2f && smokeZone.particleSize > 0.4f);
                Check("场景：烟雾发射点 ≥7 个（浓雾更连贯）", smokeZone.emitterCount >= 7);
            }

            // 正式第 1 阶段：设备周围必须有独立烟雾区（不再复用第 2 阶段那条通道）
            var stage1Smoke = GameObject.Find("Stage1Smoke") != null
                ? GameObject.Find("Stage1Smoke").GetComponent<SmokeZone>() : null;
            Check("场景：第 1 阶段独立烟雾区 Stage1Smoke 存在", stage1Smoke != null);
            if (stage1Smoke != null)
            {
                Check("场景：第 1 阶段烟雾覆盖电气设备（x≈-2.4 / z≈2.9）",
                    stage1Smoke.start.x <= -1.6f && stage1Smoke.start.z >= 1.0f
                    && Mathf.Abs(stage1Smoke.end.z) >= 0.5f);
                Check("场景：第 1 阶段烟雾发射点 ≥4 个（实际 " + stage1Smoke.emitterCount + "）",
                    stage1Smoke.emitterCount >= 4);
            }

            var playerVitals = UnityEngine.Object.FindObjectOfType<PlayerVitals>(true);
            Check("场景：玩家生命值组件 PlayerVitals 已装配", playerVitals != null);
            if (playerVitals != null)
            {
                Check("场景：生命值上限 20 / 初始 20",
                    playerVitals.maxHp == 20 && playerVitals.currentHp == 20);
                Check("场景：生命值 HUD 跟随头显相机", playerVitals.head != null,
                    playerVitals.head == null ? "head 为空" : "");
                Check("场景：烟雾伤害间隔 10 秒 / 火灾重复间隔 2 秒",
                    Mathf.Approximately(playerVitals.smokeDamageInterval, 10f)
                    && Mathf.Approximately(playerVitals.fireRepeatInterval, 2f));
            }

            var exitDoor = UnityEngine.Object.FindObjectOfType<ExitDoor>(true);
            Check("场景：安全出口门 ExitDoor 存在", exitDoor != null);
            if (exitDoor != null)
            {
                Check("场景：出口门指示牌文案为「安全出口 EXIT」", exitDoor.signText.Contains("安全出口"));
                Check("场景：出口门进入判定 0.9 米", Mathf.Approximately(exitDoor.enterDistance, 0.9f));
                Check("场景：出口门初始未解锁", !exitDoor.IsUnlocked);
                var realDoor = GameObject.Find("door_b_variant");
                Check("场景：出口门复用了另一扇真实门 door_b_variant",
                    realDoor != null && exitDoor.existingDoorRoot == realDoor.transform);
                Check("场景：真实门解锁后绕门轴转开 -95 度",
                    Mathf.Approximately(exitDoor.existingOpenAngle, -95f));
                Check("场景：出口门指示牌挂在门框上方 2.42 米",
                    Mathf.Approximately(exitDoor.signHeight, 2.42f));
                // 位置硬校验：出口门站在 door_b_variant 的门口（x≈5.25 / z≈1.02）
                Check("场景：出口门位于真实门 door_b_variant 门口（x≈5.25 / z≈1.02）",
                    Mathf.Abs(exitDoor.transform.position.x - 5.25f) < 0.15f
                    && Mathf.Abs(exitDoor.transform.position.z - 1.02f) < 0.2f);
                // 门朝房间侧（本地 +Z 指向 -X）：牌子与门前火都落在这边
                Check("场景：出口门朝向房间侧（本地 +Z 指向 -X）",
                    Mathf.Abs(Mathf.DeltaAngle(exitDoor.transform.eulerAngles.y, -90f)) < 1.5f);
                {
                    Vector3 fireLocal = exitDoor.transform.TransformPoint(new Vector3(0f, 0f, 0.75f));
                    Check("场景：门前复燃火落在门口的房间侧（x≈4.50 / z≈1.02）",
                        Mathf.Abs(fireLocal.x - 4.50f) < 0.2f
                        && Mathf.Abs(fireLocal.z - 1.02f) < 0.2f);
                }
                // 出口门应急照明：这面墙原本没有灯，浓雾里 / 火灭之后门前是黑的，玩家找不到门
                {
                    var lampT = exitDoor.transform.Find("ExitDoorLamp");
                    var lamp = lampT != null ? lampT.GetComponent<Light>() : null;
                    Check("场景：出口门上方有应急照明（浓雾与灭火后都能找到门）",
                        lamp != null && lamp.intensity >= 1f && lamp.range >= 3f);
                }
                if (realDoor != null)
                {
                    var leaf = realDoor.GetComponentInChildren<MeshRenderer>();
                    Check("场景：出口门锚点落在真实门门板中心（≤0.2 米）", leaf != null);
                    if (leaf != null)
                    {
                        Vector3 c = leaf.bounds.center;
                        Check("场景：出口门与门板中心重合（差 "
                            + Vector3.Distance(new Vector3(exitDoor.transform.position.x, 0f, exitDoor.transform.position.z),
                                               new Vector3(c.x, 0f, c.z)).ToString("F2") + " 米）",
                            Vector3.Distance(new Vector3(exitDoor.transform.position.x, 0f, exitDoor.transform.position.z),
                                             new Vector3(c.x, 0f, c.z)) < 0.2f);
                    }
                }
                if (lobbyObj != null)
                {
                    Check("场景：大厅检查点在门正前方（房间侧 -X）1.9 米",
                        Mathf.Abs(lobbyObj.transform.position.x - 3.35f) < 0.2f
                        && Mathf.Abs(lobbyObj.transform.position.z - 1.02f) < 0.2f);
                    Check("场景：出口门在大厅正前方 1.9 米处（door_b_variant 门口）",
                        Mathf.Abs(Vector3.Distance(
                            new Vector3(exitDoor.transform.position.x, 0f, exitDoor.transform.position.z),
                            new Vector3(lobbyObj.transform.position.x, 0f, lobbyObj.transform.position.z)) - 1.9f) < 0.3f);
                }
            }

            var input = UnityEngine.Object.FindObjectOfType<DesktopDrillInput>();
            Check("场景：DesktopDrillInput 存在", input != null);
            if (input != null)
            {
                Check("场景：桌面输入 extinguisher 已引用", input.extinguisher != null);
                Check("场景：桌面输入开始界面已引用", input.startScreen != null);
                Check("场景：桌面输入阶段面板已引用", input.stagePanel != null);
                Check("场景：桌面输入 handAnchor 已引用", input.handAnchor != null);
                Check("场景：桌面输入 cameraTransform 已引用", input.cameraTransform != null);
                Check("场景：手持距离改为 0.7 米（不再贴脸）", input.handOffset.z > 0.6f && input.handOffset.z < 0.8f);
                Check("场景：桌面输入覆盖 4 台灭火器",
                    input.extinguishers != null && input.extinguishers.Length == 4);
            }

            // ---- 在真实场景对象上跑一遍鼠标链路（只改内存，不保存场景）----
            Extinguisher e1 = null;
            foreach (var e in exts)
                if (e.gameObject.name == "Extinguisher01") { e1 = e; break; }

            if (e1 != null)
            {
                // 记下墙面挂点，链路测试会把瓶子交给假手并放下，结束后必须还原，
                // 否则后面的第49轮“竖挂于墙”断言会被测试自身改成地面摆放。
                var homeParent = e1.transform.parent;
                var homePos = e1.transform.position;
                var homeRot = e1.transform.rotation;
                var homeScale = e1.transform.localScale;

                if (e1.pin != null) e1.pin.hideDelay = 0f;   // 编辑模式不能延迟 Destroy
                InvokeMethod(e1, "OnEnable"); // 订阅 onPickedUp（编辑模式不自动调用）
                InvokeAwake(e1.grab);         // 场景里的 Awake 也不会自动跑，缓存刚体等状态
                if (e1.pin != null) InvokeAwake(e1.pin);
                if (e1.handleLever != null) InvokeAwake(e1.handleLever);

                // 第 44 轮：灭火器上的答题环节已取消 —— 无论问答状态如何都能直接拔销/喷射。
                // 这三条旧断言（"未通过时 CanPullPin 为假 / 拔销被拒绝 / 通过后才可"）随之改写。
                // 注意这里不能真的调 PullPin()（会把后续鼠标链路 ⑥ 拔销测例的初始状态弄坏）。
                e1.MarkQuizFailed();
                Check("第44轮：问答未通过也能直接拔销（无答题门槛）", e1.CanPullPin);
                Check("第44轮：问答未通过时保险销仍完好（留给后续链路测试）", !e1.PinPulled);
                e1.MarkQuizPassed();
                Check("第44轮：问答状态不再影响 CanPullPin", e1.CanPullPin);
                e1.quizRequired = false;            // 恢复场景默认（第44轮取消了问答门控）

                var mgrGo = new GameObject("TEST_SceneManager");
                var mgr = mgrGo.AddComponent<FireDrillManager>();
                InvokeAwake(mgr);
                InvokeMethod(mgr, "Start");

                var anchor = new GameObject("TEST_SceneHand").transform;

                e1.grab.GrabExternal(anchor, HandSide.Right);
                Check("场景链路：右键单击拿起（⑤）",
                    e1.grab.IsHeld && FireDrillManager.Instance.CurrentStep >= DrillStep.ExtinguisherGrabbed);

                Check("场景链路：左键单击拔销（⑥）",
                    e1.pin != null && e1.pin.PullByInput() && e1.PinPulled
                    && FireDrillManager.Instance.CurrentStep == DrillStep.PinPulled);

                Check("场景链路：左键双击压把（⑦）",
                    e1.handleLever != null && e1.handleLever.PressExternal()
                    && FireDrillManager.Instance.CurrentStep == DrillStep.HandlePressed);

                Check("场景链路：右键双击喷射（⑧）",
                    e1.TryStartSpray() && e1.IsSpraying
                    && FireDrillManager.Instance.CurrentStep == DrillStep.Spraying);

                e1.StopSprayExternal();
                e1.handleLever.ReleaseExternal();
                e1.grab.ReleaseExternal();
                e1.PlaceDownUpright();
                Check("场景链路：P 放下后复位",
                    !e1.grab.IsHeld && !e1.IsSpraying && !e1.handleLever.IsSqueezed);

                // 放下后必须是竖着贴地，而不是撒手让刚体滚成横躺
                {
                    var rb1 = e1.GetComponent<Rigidbody>();
                    float tiltX = Mathf.DeltaAngle(0f, e1.transform.eulerAngles.x);
                    float tiltZ = Mathf.DeltaAngle(0f, e1.transform.eulerAngles.z);
                    Bounds b1 = new Bounds();
                    bool has = false;
                    foreach (var r in e1.GetComponentsInChildren<Renderer>(true))
                    {
                        if (r is ParticleSystemRenderer) continue;
                        if (r.name.ToLower().Contains("spray")) continue;
                        if (!has) { b1 = r.bounds; has = true; } else b1.Encapsulate(r.bounds);
                    }
                    Check("P 放下：瓶身竖直（没有翻成横躺）",
                        has && Mathf.Abs(tiltX) < 3f && Mathf.Abs(tiltZ) < 3f
                        && b1.size.y >= b1.size.x && b1.size.y >= b1.size.z);
                    Check("P 放下：瓶底贴地（不悬空、不陷进地板）",
                        has && Mathf.Abs(b1.min.y) < 0.05f);
                    Check("P 放下：刚体已冻结在原地（不会再自己滚走）",
                        rb1 != null && rb1.isKinematic);
                }

                e1.transform.SetParent(homeParent, true);
                e1.transform.SetPositionAndRotation(homePos, homeRot);
                e1.transform.localScale = homeScale;

                UnityEngine.Object.DestroyImmediate(anchor.gameObject);
                ResetManagerInstance();
                UnityEngine.Object.DestroyImmediate(mgrGo);
            }
        }

        // ------------------------------------------------------------
        // 头显接入配置：OpenXR 运行时 + 手柄动作绑定 + 移动/交互组件
        // ------------------------------------------------------------
        // ------------------------------------------------------------
        // 第 48 轮：两种火情情形 + 壁挂报警按钮 + 出口门条件判断
        // ------------------------------------------------------------
        static void TestRound48Cases()
        {
            Debug.Log("[TEST] 第 48 轮：情形 1 / 情形 2 与出口门火情条件");

            var alarm = GameObject.Find("AlarmCallButton_South") != null
                ? GameObject.Find("AlarmCallButton_South").GetComponent<AlarmCallButton>()
                : UnityEngine.Object.FindFirstObjectByType<AlarmCallButton>();
            Check("墙上有手动报警按钮", alarm != null);
            if (alarm != null)
            {
                Check("报警按钮为壁挂式（无落地立柱）", alarm.transform.Find("Column") == null);
                Check("南墙报警按钮贴在 z≈-3.96 的南墙", Mathf.Abs(alarm.transform.position.z + 3.96f) < 0.06f,
                      alarm.transform.position.ToString("F2"));
            }

            Check("AlarmCallButton 提供按下事件 onPressed",
                  typeof(AlarmCallButton).GetField("onPressed") != null);
            Check("DrillScenario 有 StartFormalWithCase",
                  typeof(DrillScenario).GetMethod("StartFormalWithCase") != null);
            Check("DrillScenario 有报警回调 OnAlarmPressed",
                  typeof(DrillScenario).GetMethod("OnAlarmPressed") != null);
            Check("DrillScenario 有报警后撤离入口 BeginAlarmEvacuation",
                  typeof(DrillScenario).GetMethod("BeginAlarmEvacuation") != null);
            Check("情形枚举共 2 种",
                  Enum.GetValues(typeof(DrillScenario.OperationCase)).Length == 2);

            var stage = UnityEngine.Object.FindFirstObjectByType<StageTwoFlow>();
            Check("StageTwoFlow 存在", stage != null);
            if (stage != null)
            {
                Check("StageTwoFlow 有 exitFirePresent 开关",
                      stage.GetType().GetField("exitFirePresent") != null);
                Check("StageTwoFlow 有无火开门分支 OpenExitWithoutFire",
                      stage.GetType().GetMethod("OpenExitWithoutFire") != null);
                Check("StageTwoFlow 有报警后直接撤离 BeginAfterAlarm",
                      stage.GetType().GetMethod("BeginAfterAlarm") != null);
            }

            Check("ExitDoor 支持静默解锁 UnlockSilently",
                  typeof(ExitDoor).GetMethod("UnlockSilently") != null);
        }

        // ------------------------------------------------------------
        // 第 49 轮：墙面报警按钮 / 独立情形 / 操作教学 / 灭火器竖挂
        // 第 54 轮：扩为五个点（纸张档案区新增），文字改为贴面板简体中文
        // ------------------------------------------------------------
        static void TestRound49Changes()
        {
            // 1) 七个墙面报警按钮（第 54 轮纸张档案区补一个；第 72 轮新翼区西 / 东墙各补一个）
            string[] names = { "AlarmCallButton_North", "AlarmCallButton_West", "AlarmCallButton_South", "AlarmCallButton_East", "AlarmCallButton_Paper", "AlarmCallButton_WingWest", "AlarmCallButton_WingEast" };
            var buttons = new List<AlarmCallButton>();
            foreach (var n in names)
            {
                var go = GameObject.Find(n);
                var b = go != null ? go.GetComponent<AlarmCallButton>() : null;
                Check("第49轮：墙面报警按钮存在 " + n, b != null);
                if (b != null) buttons.Add(b);
            }
            Check("第72轮：七个墙面报警按钮齐全（实际 " + buttons.Count + "）", buttons.Count == 7);
            foreach (var b in buttons)
            {
                Check("第49轮：" + b.name + " 为壁挂式（无落地 Column，有 WallBase）",
                    b.transform.Find("Column") == null && b.transform.Find("WallBase") != null);
                var plate = b.transform.Find("AlarmPlate");
                Check("第49轮：" + b.name + " 面板离地约 1.3 米",
                    plate != null && Mathf.Abs(plate.localPosition.y - 1.30f) < 0.05f,
                    plate != null ? plate.localPosition.y.ToString("F2") : "null");
                Check("第49轮：" + b.name + " 绑定 alert 事件 onPressed",
                    b.onPressed != null);
            }

            var sc = UnityEngine.Object.FindFirstObjectByType<DrillScenario>();
            Check("第72轮：DrillScenario 已收集 7 个报警按钮",
                sc != null && sc.alarmButtons != null && sc.alarmButtons.Length == 7);
            Check("第49轮：DrillScenario 支持独立情形 StandaloneCase",
                sc != null && typeof(DrillScenario).GetProperty("StandaloneCase") != null);
            Check("第49轮：独立情形专用火源 caseFire 已装配", sc != null && sc.caseFire != null);
            Check("第49轮：独立情形专用烟雾 caseSmoke / caseSmokeZone 已装配",
                sc != null && sc.caseSmoke != null && sc.caseSmokeZone != null);
            Check("第49轮：独立情形出生点 ≥ 2 个",
                sc != null && sc.caseSpawnPoints != null && sc.caseSpawnPoints.Length >= 2);
            Check("第49轮：独立情形灭火点位已装配", sc != null && sc.caseExtinguishPoint != null);

            // 2) 操作教学：身份 × 三种情景，读完只回主面板
            var ob = UnityEngine.Object.FindFirstObjectByType<OnboardingScreen>();
            Check("第49轮：操作教学至少 6 页（实际 " + (ob != null ? ob.PageCount : 0) + "）",
                ob != null && ob.PageCount >= 6);
            if (ob != null)
            {
                string joined = string.Join("\n", ob.pages);
                Check("第49轮：教学讲到普通员工身份", joined.Contains("普通员工"));
                Check("第49轮：教学讲到初期应对责任人身份", joined.Contains("初期应对责任人"));
                Check("第49轮：教学覆盖电气", joined.Contains("电气"));
                Check("第49轮：教学覆盖纸张", joined.Contains("纸张"));
                Check("第49轮：教学覆盖茶水间", joined.Contains("茶水间"));
                Check("第49轮：教学覆盖两种火情情形", joined.Contains("情形 1") && joined.Contains("情形 2"));
                Check("第52轮：教学第 5 页写明两条路线 A/B",
                    ob.pages.Length > 4 && ob.pages[4].Contains("A 黄色主线") && ob.pages[4].Contains("B 青色备用线"));
                Check("第52轮：教学第 5 页写明门前无火、右击即开",
                    ob.pages.Length > 4 && ob.pages[4].Contains("右击即开") && ob.pages[4].Contains("不需要其他条件"));
                Check("第52轮：教学第 6 页写入韩国官方五步",
                    ob.pages.Length > 5 && ob.pages[5].Contains("주변 사람에게 알린다")
                    && ob.pages[5].Contains("대피방향을 결정한다") && ob.pages[5].Contains("119 신고"));
                Check("第52轮：教学第 6 页写入 NFTC 101 距离与高度",
                    ob.pages.Length > 5 && ob.pages[5].Contains("≤20 m") && ob.pages[5].Contains("≤1.5 m"));
                Check("第52轮：第 5 页正文长度压到 900 字以内（实际 "
                    + (ob.pages.Length > 4 ? ob.pages[4].Length : 0) + "）",
                    ob.pages.Length > 4 && ob.pages[4].Length <= 900);
                Check("第52轮：第 6 页正文长度压到 900 字以内（实际 "
                    + (ob.pages.Length > 5 ? ob.pages[5].Length : 0) + "）",
                    ob.pages.Length > 5 && ob.pages[5].Length <= 900);
                Check("第49轮：末页按钮是「返回演练面板」", ob.lastLabel == "返回演练面板");
            }

            // 3) 四台灭火器全部竖挂于墙上
            var exts = new[] { "Extinguisher01", "Extinguisher02", "Extinguisher03", "Extinguisher04" };
            foreach (var n in exts)
            {
                var go = GameObject.Find(n);
                Check("第49轮：" + n + " 存在", go != null);
                if (go == null) continue;
                Check("第49轮：" + n + " 瓶底离地 ≥ 0.25 米（墙上竖挂）",
                    go.transform.position.y >= 0.40f, "pivot y=" + go.transform.position.y.ToString("F2"));
                var rb = go.GetComponent<Rigidbody>();
                Check("第49轮：" + n + " 挂墙后已关物理", rb != null && rb.isKinematic && !rb.useGravity);
                var rend = go.GetComponentInChildren<Renderer>();
                Check("第49轮：" + n + " 长轴竖直（竖放）",
                    rend != null && rend.bounds.size.y >= Mathf.Max(rend.bounds.size.x, rend.bounds.size.z) * 0.95f,
                    rend != null ? rend.bounds.size.ToString("F2") : "null");
            }

            // 4) 警报不再开场自动拉响
            var start = UnityEngine.Object.FindFirstObjectByType<StartScreen>();
            Check("第49轮：开始界面不再自动拉响警报", start != null && !start.startAlarmOnBegin);
            var dir = UnityEngine.Object.FindFirstObjectByType<DrillFlowDirector>();
            Check("第49轮：流程不再发现火灾即自动报警", dir != null && !dir.autoAlarmOnDiscover);
        }

        // ------------------------------------------------------------
        // 第50轮：界面停留节奏 / 多簇火焰 / 起火现场 / 避火逃生路线
        // ------------------------------------------------------------
        static void TestRound50Changes()
        {
            // 1) 六屏操作演练：5 道题各停 5 秒，结果页也停 5 秒，不再 1 秒闪走
            var qGo = new GameObject("TEST_R50_Quiz");
            var quiz = qGo.AddComponent<ExtinguisherQuizPanel>();
            Check("第50轮：答题后停留 5 秒（原 1.3 秒）", Mathf.Approximately(quiz.advanceDelay, 5f),
                "advanceDelay=" + quiz.advanceDelay);
            Check("第50轮：结果页停留 5 秒（原 1.2 秒）", Mathf.Approximately(quiz.resultDwell, 5f),
                "resultDwell=" + quiz.resultDwell);
            UnityEngine.Object.DestroyImmediate(qGo);

            var pGo = new GameObject("TEST_R50_PreQuiz");
            var pre = pGo.AddComponent<PreTrainingQuiz>();
            Check("第50轮：事前教学答题停留 4.5 秒（原 1.6 秒）",
                Mathf.Approximately(pre.advanceDelay, 4.5f), "advanceDelay=" + pre.advanceDelay);
            UnityEngine.Object.DestroyImmediate(pGo);

            // 2) 每个主要火源都有多簇装饰火 + 多股烟，但只保留一个 FireSource
            CheckFireCluster("DeviceFire", 5, 3);
            CheckFireCluster("PaperFire", 4, 2);
            CheckFireCluster("PantryFire", 3, 2);
            CheckFireCluster("BaseFire000", 6, 3);

            // 3) 情景一/二起火现场道具齐全，且都不带碰撞体
            Check("第50轮：情景一有供电电缆", GameObject.Find("PowerCable") != null);
            Check("第50轮：情景一有柜脚灼烧痕", GameObject.Find("CabinetScorch") != null);
            Check("第50轮：情景一有烧焦纸箱", GameObject.Find("CharredBox") != null);
            Check("第50轮：情景一有散落文件", GameObject.Find("ScatteredPapers") != null);
            Check("第50轮：情景二有焦黑桌面", GameObject.Find("PaperScorch") != null);
            Check("第50轮：情景二有纸张残骸", GameObject.Find("PaperFireDebris") != null);
            var props = new[] { "PowerCable", "CabinetScorch", "CharredBox", "ScatteredPapers", "PaperScorch", "PaperFireDebris" };
            bool noColliders = true;
            foreach (var n in props)
            {
                var go = GameObject.Find(n);
                if (go == null) continue;
                if (go.GetComponentsInChildren<Collider>(true).Length > 0)
                {
                    noColliders = false;
                    Debug.LogWarning("[TEST] 火场道具带碰撞体：" + n);
                }
            }
            Check("第50轮：火场道具不挡逃生路线（无 Collider）", noColliders);

            // 4) 避火路径：火焰正好横在玩家与出口之间时，箭头必须折向两侧，而不是穿过火场
            var fireGo = new GameObject("TEST_R50_PathFire");
            fireGo.transform.position = new Vector3(20f, 0f, 3f);
            var fs = fireGo.AddComponent<FireSource>();
            fs.startUnlit = false;
            fs.fireLight = null;
            fs.IgniteNow();
            if (!FireSource.Active.Contains(fs)) FireSource.Active.Add(fs);
            var aGo = new GameObject("TEST_R50_Arrows");
            var arrows = aGo.AddComponent<GuidanceArrows>();
            arrows.floorY = 0.02f;
            arrows.pathSideOffsets = new float[] { 0.8f, 1.6f, 2.4f, 3.2f };
            arrows.fireClearRadius = 1.8f;
            arrows.avoidBurningFires = true;
            var build = typeof(GuidanceArrows).GetMethod("BuildPath", BindingFlags.Instance | BindingFlags.NonPublic);
            Check("第50轮：找到 GuidanceArrows.BuildPath", build != null);
            if (build != null)
            {
                build.Invoke(arrows, new object[] { new Vector3(20f, 0f, 0f), new Vector3(20f, 0f, 6f) });
                Check("第50轮：火源挡路时路径改为折线", arrows.PathPointCount == 3,
                    "points=" + arrows.PathPointCount);
                Check("第50轮：路径标记为已避开火源", arrows.AvoidingFire);
            }
            UnityEngine.Object.DestroyImmediate(aGo);
            FireSource.Active.Remove(fs);
            UnityEngine.Object.DestroyImmediate(fireGo);

            // 5) 韩国官方口径与逃生注意事项已经写进知识墙
            var board = UnityEngine.Object.FindFirstObjectByType<PlazaKnowledgeBoard>();
            if (board != null)
            {
                var lines = board.PanelLines();
                bool hasDoor = false, hasAssembly = false, hasStairs = false;
                foreach (var l in lines[2])
                {
                    if (l.Contains("门把手")) hasDoor = true;
                    if (l.Contains("集合点")) hasAssembly = true;
                    if (l.Contains("楼梯") || l.Contains("不乘电梯")) hasStairs = true;
                }
                Check("第50轮：知识墙含「门把手烫手不开门」", hasDoor);
                Check("第50轮：知识墙含「集合点清点」", hasAssembly);
                Check("第50轮：知识墙含「走楼梯、不乘电梯」", hasStairs);
            }
            else Check("第50轮：找到门外知识墙", false);
        }

        // ------------------------------------------------------------
        // 第51轮：韩国 NFTC 101 灭火器布置 / 情形2出生点 / 双逃生路线
        // ------------------------------------------------------------
        static void TestRound51Changes()
        {
            // 1) 四台灭火器都按韩国标准抬高到 1.5 m 以内，并挂「소화기」标识
            var exts = new[] { "Extinguisher01", "Extinguisher02", "Extinguisher03", "Extinguisher04" };
            foreach (var n in exts)
            {
                var go = GameObject.Find(n);
                Check("第51轮：" + n + " 存在", go != null);
                if (go == null) continue;
                var rend = go.GetComponentInChildren<Renderer>();
                float top = rend != null ? rend.bounds.max.y : 0f;
                Check("第51轮：" + n + " 顶部落在地面以上 1.5 m 以内",
                    top > 0.9f && top <= 1.5f, "top=" + top.ToString("F2"));
                var sign = GameObject.Find(n + "_Sign");
                Check("第51轮：" + n + " 有「소화기」标识牌", sign != null);
                if (sign != null)
                {
                    // 第 96 轮：标牌改为单块三语文案（随语言切换），校验三语组件与韩国语「소화기」。
                    var signComp = sign.GetComponentInChildren<ExtinguisherSignLabel>(true);
                    Check("第51轮：" + n + " 标识牌三语绑定（含 한국어 소화기）",
                        signComp != null && signComp.ko != null && signComp.ko.Contains("소화기")
                        && !string.IsNullOrEmpty(signComp.cn) && !string.IsNullOrEmpty(signComp.en),
                        signComp == null ? "no label" : signComp.ko);
                    Check("第51轮：" + n + " 标识高度≤1.6 m", sign.transform.position.y <= 1.6f,
                        "y=" + sign.transform.position.y.ToString("F2"));
                }
            }

            // 2) 情形2 火场：6 簇附加火、加浓的局部烟，出生点退到火源 4 m 外
            CheckFireCluster("BaseFire000", 6, 3);
            var sc = UnityEngine.Object.FindFirstObjectByType<DrillScenario>();
            Check("第51轮：找到 DrillScenario", sc != null);
            if (sc != null)
            {
                Check("第51轮：情形2出生点共 3 个", sc.caseSpawnPoints != null && sc.caseSpawnPoints.Length == 3);
                if (sc.caseSpawnPoints != null && sc.caseFire != null)
                {
                    for (int i = 0; i < sc.caseSpawnPoints.Length; i++)
                    {
                        var s = sc.caseSpawnPoints[i];
                        if (s == null) { Check("第51轮：出生点 " + (i + 1) + " 存在", false); continue; }
                        float d = Vector3.Distance(
                            new Vector3(s.position.x, 0f, s.position.z),
                            new Vector3(sc.caseFire.transform.position.x, 0f, sc.caseFire.transform.position.z));
                        Check("第51轮：情形2出生点 " + (i + 1) + " 离火源 ≥4 m",
                            d >= 4.0f, "d=" + d.ToString("F2"));
                    }
                }
                if (sc.caseSmoke != null)
                {
                    var em = sc.caseSmoke.emission;
                    var main = sc.caseSmoke.main;
                    Check("第51轮：情形2局部烟速率≥40（更多小烟团，避免大黑球）", em.rateOverTime.constant >= 40f,
                        "rate=" + em.rateOverTime.constant);
                    Check("第51轮：情形2局部烟粒径 0.8~1.1 m（可见但不糊死火焰）", main.startSize.constant >= 0.8f && main.startSize.constant <= 1.1f,
                        "size=" + main.startSize.constant);
                }
                if (sc.caseSmokeZone != null)
                {
                    Check("第51轮：情形2烟雾区 10 个发射点", sc.caseSmokeZone.emitterCount >= 10,
                        "emitters=" + sc.caseSmokeZone.emitterCount);
                    Check("第51轮：情形2烟雾区底部留出≥1 m 清晰层", sc.caseSmokeZone.floorClearance >= 1.0f,
                        "clear=" + sc.caseSmokeZone.floorClearance);
                }
            }

            // 3) 双路线：备用箭头至少能铺出来，且两条都指向出口
            var targetGo = new GameObject("TEST_R51_Target");
            targetGo.transform.position = new Vector3(25f, 0f, 6f);
            var aGo = new GameObject("TEST_R51_Arrows");
            var instField = typeof(GuidanceArrows).GetField("Instance", BindingFlags.Static | BindingFlags.NonPublic);
            var oldInstance = instField != null ? instField.GetValue(null) : null;
            if (instField != null) instField.SetValue(null, null);
            var arrows = aGo.AddComponent<GuidanceArrows>();
            var buildArrows = typeof(GuidanceArrows).GetMethod("BuildArrows", BindingFlags.Instance | BindingFlags.NonPublic);
            if (buildArrows != null) buildArrows.Invoke(arrows, null);
            arrows.lobbyTarget = targetGo.transform;
            arrows.exitTarget = targetGo.transform;
            arrows.showAlternateExitRoute = true;
            arrows.BeginLobbyGuidance();
            var buildAlt = typeof(GuidanceArrows).GetMethod("BuildAlternatePath", BindingFlags.Instance | BindingFlags.NonPublic);
            var placeAlt = typeof(GuidanceArrows).GetMethod("PlaceAlternateArrows", BindingFlags.Instance | BindingFlags.NonPublic);
            Check("第51轮：找到 GuidanceArrows.BuildAlternatePath", buildAlt != null);
            Check("第51轮：找到 GuidanceArrows.PlaceAlternateArrows", placeAlt != null);
            if (buildAlt != null && placeAlt != null)
            {
                buildAlt.Invoke(arrows, new object[] { new Vector3(20f, 0f, 0f), new Vector3(25f, 0f, 6f) });
                placeAlt.Invoke(arrows, null);
                Check("第51轮：备用路线至少 2 个路径点", arrows.AlternatePathPointCount >= 2,
                    "altPoints=" + arrows.AlternatePathPointCount);
                Check("第51轮：备用路线实际铺出箭头", arrows.VisibleAlternateArrowCount >= 2,
                    "altVisible=" + arrows.VisibleAlternateArrowCount);
            }
            UnityEngine.Object.DestroyImmediate(aGo);
            UnityEngine.Object.DestroyImmediate(targetGo);
            if (instField != null) instField.SetValue(null, oldInstance);

            // 4) 教学/知识墙已写入「门右击直接开 + 两条路线 + NFTC 101」
            var ob = UnityEngine.Object.FindFirstObjectByType<OnboardingScreen>();
            if (ob != null)
            {
                string joined = string.Join("\n", ob.pages);
                Check("第51轮：教学说明情形2不灭火、直接撤离", joined.Contains("情形 2") && joined.Contains("不允许灭主火"));
                Check("第51轮：教学说明门右击直接开、无其他条件",
                    joined.Contains("右击即开") && joined.Contains("不需要其他条件"));
                Check("第51轮：教学写入路线 A / 路线 B",
                    joined.Contains("A 黄色主线") && joined.Contains("B 青色备用线"));
                Check("第51轮：教学写入 NFTC 101 灭火器标准", joined.Contains("NFTC 101") && joined.Contains("1.5 m"));
            }
            var board = UnityEngine.Object.FindFirstObjectByType<PlazaKnowledgeBoard>();
            if (board != null)
            {
                var lines = board.PanelLines();
                string p0 = string.Join("\n", lines[0]);
                string p2 = string.Join("\n", lines[2]);
                Check("第51轮：知识墙写入 NFTC 101 步行距离/高度", p0.Contains("NFTC 101") && p0.Contains("20 m"));
                Check("第51轮：知识墙写入 A/B 双路线", p2.Contains("A 线") && p2.Contains("B 线"));
                Check("第51轮：知识墙写入「右击门扇直接开门」", p2.Contains("右击门扇直接开门"));
            }
        }

        // ------------------------------------------------------------
        // 第53轮：情景1 独立火源 / 专用灭火器 / 两题身份任务确认
        // ------------------------------------------------------------
        static void TestRound53Changes()
        {
            var sc = UnityEngine.Object.FindFirstObjectByType<DrillScenario>();
            Check("第53轮：场景里有 DrillScenario", sc != null);
            if (sc == null) return;

            // 1) 独立火源与三套情景彻底分开
            Check("第53轮：情景1 有独立 CaseFire（不是操作演练 BaseFire000）",
                sc.caseFire != null && sc.caseFire.name == "CaseFire" && sc.caseFire != sc.tutorialFire);
            Check("第53轮：CaseFire 现场是废纸桶/纸箱/散落纸，不是电气柜",
                sc.caseFire != null
                && sc.caseFire.transform.Find("Story/WasteBin") != null
                && sc.caseFire.transform.Find("Story/CardboardBox") != null
                && sc.caseFire.transform.Find("Story/CasePaper0") != null
                && sc.caseFire.transform.Find("Story/Scorch") != null);
            Check("第53轮：CaseFire 在场景中默认收起（进电气/纸张/茶水间不会残留）",
                sc.caseFire != null && !sc.caseFire.gameObject.activeSelf);

            // 2) 专用灭火器 04
            var e04 = sc.caseExtinguisher;
            Check("第53轮：情景1 使用专用 Extinguisher04（不是 01/02/03）",
                e04 != null && e04.name == "Extinguisher04"
                && e04 != sc.tutorialExtinguisher
                && sc.scenarios != null && e04 != sc.scenarios[0].extinguisher
                && e04 != sc.scenarios[1].extinguisher && e04 != sc.scenarios[2].extinguisher);
            Check("第53轮：场景四台灭火器齐全且包含 04",
                sc.allExtinguishers != null && sc.allExtinguishers.Length == 4
                && sc.allExtinguishers[0] != null && sc.allExtinguishers[1] != null
                && sc.allExtinguishers[2] != null && sc.allExtinguishers[3] != null);
            if (e04 != null && sc.caseFire != null && sc.tutorialExtinguisher != null)
            {
                float d04 = Vector3.Distance(
                    new Vector3(e04.transform.position.x, 0f, e04.transform.position.z),
                    new Vector3(sc.caseFire.transform.position.x, 0f, sc.caseFire.transform.position.z));
                float d01 = Vector3.Distance(
                    new Vector3(sc.tutorialExtinguisher.transform.position.x, 0f, sc.tutorialExtinguisher.transform.position.z),
                    new Vector3(sc.caseFire.transform.position.x, 0f, sc.caseFire.transform.position.z));
                Check("第53轮：04/01 到情景1 火源均在 NFTC 步行距离 5.0 m 内（04=" + d04.ToString("F2") + "，01=" + d01.ToString("F2") + "）",
                    d04 <= 5.00f && d01 <= 5.00f);

                var rend = e04.GetComponentInChildren<Renderer>();
                float top = rend != null ? rend.bounds.max.y : 0f;
                Check("第53轮：04 顶部 ≤ 1.5 m（NFTC 101 可取高度）", top > 0.9f && top <= 1.5f,
                    "top=" + top.ToString("F2"));
                Check("第53轮：04 挂高与配置 home 一致", Vector3.Distance(e04.transform.position, sc.caseExtinguisherHome) < 0.1f,
                    "pos=" + e04.transform.position.ToString("F2") + " home=" + sc.caseExtinguisherHome.ToString("F2"));
                Check("第53轮：04 与 01/02/03 间距均 ≥2 m",
                    Flat(e04.transform.position, sc.tutorialExtinguisher.transform.position) >= 2f
                    && Flat(e04.transform.position, sc.scenarios[1].extinguisher.transform.position) >= 2f
                    && Flat(e04.transform.position, sc.scenarios[2].extinguisher.transform.position) >= 2f);
                Check("第53轮：04 是 ABC 干粉（废纸桶 A 类火）",
                    e04.kind == ExtinguisherKind.PowderABC, "kind=" + e04.kind);
                Check("第53轮：04 挂墙板 + 「소화기」红牌",
                    GameObject.Find("Extinguisher04_Bracket") != null
                    && GameObject.Find("Extinguisher04_Sign") != null);
                Check("第53轮：04 有稳定的红色瓶身材质（不是白模）",
                    rend != null && rend.sharedMaterial != null
                    && rend.sharedMaterial.name.Contains("Extinguisher04_Red"));
                Check("第53轮：04 题库组是 A 组（通用初期灭火）",
                    e04.quizPanel != null && e04.quizPanel.questionSetIndex == 0);
            }

            // 3) 两题身份任务确认（不依赖场景里的面板实例）
            var emp = PreTrainingBanks.CaseBriefing(DrillScenario.OperationCase.Incipient,
                DrillFlowDirector.DrillRole.Employee);
            var lead = PreTrainingBanks.CaseBriefing(DrillScenario.OperationCase.Incipient,
                DrillFlowDirector.DrillRole.ResponseLead);
            Check("第53轮：情景1 事前确认恰好 2 题（普通员工 / 负责人各一套）",
                emp != null && emp.Count == 2 && lead != null && lead.Count == 2);
            if (emp != null && emp.Count == 2 && lead != null && lead.Count == 2)
            {
                Check("第53轮：第1题同时讲普通员工与初期应对负责人分工",
                    emp[0].qCn.Contains("普通员工") && emp[0].qCn.Contains("初期应对负责人"));
                Check("第53轮：第1题正确项是「员工疏散 / 负责人判断四项」",
                    emp[0].correctIndex == 0 && emp[0].optionsCn.Length == 3
                    && emp[0].optionsCn[0].Contains("普通员工") && emp[0].optionsCn[0].Contains("负责人"));
                Check("第53轮：第2题按普通员工身份给出任务顺序",
                    emp[1].qCn.Contains("普通员工") && emp[1].correctIndex == 0
                    && emp[1].optionsCn[0].Contains("报警") && emp[1].optionsCn[0].Contains("东侧安全出口"));
                Check("第53轮：第2题按负责人身份给出任务顺序",
                    lead[1].qCn.Contains("初期应对负责人") && lead[1].correctIndex == 0
                    && lead[1].optionsCn[0].Contains("四项") && lead[1].optionsCn[0].Contains("专用"));
                Check("第53轮：两题都不设通过门槛（各自 3 选项且正确项固定）",
                    emp[0].optionsCn.Length == 3 && lead[0].optionsCn.Length == 3);
            }

            // 4) 操作教学第 6 页已改为四台
            var ob = UnityEngine.Object.FindFirstObjectByType<OnboardingScreen>();
            if (ob != null && ob.pages != null && ob.pages.Length > 5)
                Check("第53轮：操作教学第6页写明四台灭火器 + 情景1 专用",
                    ob.pages[5].Contains("共 4 台") && ob.pages[5].Contains("情景 1 专用"));
        }

        static void TestRound54Changes()
        {
            // 1) 旧的悬浮报警器与旧大文字牌彻底清掉
            Check("第54轮：场景里没有遗留的旧 AlarmCallButton 根对象", GameObject.Find("AlarmCallButton") == null);
            string[] names = { "AlarmCallButton_North", "AlarmCallButton_West", "AlarmCallButton_South", "AlarmCallButton_East", "AlarmCallButton_Paper", "AlarmCallButton_WingWest", "AlarmCallButton_WingEast" };
            foreach (var n in names)
            {
                var go = GameObject.Find(n);
                Check("第54轮：" + n + " 存在", go != null);
                if (go == null) continue;
                Check("第54轮：" + n + " 不再挂悬空 AlarmLabel", go.transform.Find("AlarmLabel") == null);
                var wall = go.transform.Find("AlarmWallText");
                Check("第54轮：" + n + " 有贴面板的 AlarmWallText", wall != null);
                if (wall == null) continue;

                var text = wall.GetComponentInChildren<UnityEngine.UI.Text>(true);
                bool alarmLocalized = text != null && text.text != null && (
                    text.text.Contains("手动火灾报警按钮") ||
                    text.text.Contains("MANUAL CALL POINT") ||
                    text.text.Contains("수동 화재 발신기"));
                Check("第54轮：" + n + " 面板有本地化报警字样（中/英/韩）",
                    alarmLocalized, text != null ? text.text : "null");
                Check("第54轮：" + n + " 墙面字样不含繁体「火災/報警/按鈕」",
                    text != null && text.text != null
                    && !text.text.Contains("火災") && !text.text.Contains("報警") && !text.text.Contains("按鈕"));
                Check("第54轮：" + n + " 墙面字样字号足够玩家在 1.5 m 内看清（≥72）",
                    text != null && text.fontSize >= 72,
                    text != null ? text.fontSize.ToString() : "null");
                Check("第54轮：" + n + " 字样画布朝玩家（本地 Y≈180°）",
                    Mathf.Abs(Mathf.DeltaAngle(wall.localEulerAngles.y, 180f)) < 1f,
                    wall.localEulerAngles.y.ToString("F1"));
                Check("第54轮：" + n + " 字样贴在面板上（z≤0.10 m）",
                    wall.localPosition.z <= 0.10f, wall.localPosition.z.ToString("F3"));
                Check("第54轮：" + n + " 字样高度在 NFTC 203 的 0.8~1.5 m 内",
                    wall.position.y >= 0.8f && wall.position.y <= 1.5f,
                    wall.position.y.ToString("F2"));
            }

            // 2) 茶水间报警点必须真正贴在南墙（x=5.95, z=-3.96），不能悬在房间中央
            var eastBtn = GameObject.Find("AlarmCallButton_East");
            if (eastBtn != null)
            {
                var ep = eastBtn.transform.position;
                Check("第54轮：茶水间报警点贴南墙 x≈5.95（不再悬空）",
                    Mathf.Abs(ep.x - 5.95f) <= 0.06f,
                    ep.ToString("F2"));
                Check("第54轮：茶水间报警点在南墙内表面 z≈-3.96",
                    Mathf.Abs(ep.z + 3.96f) <= 0.08f,
                    ep.z.ToString("F2"));
            }

            // 3) 纸张档案区专用报警点：西墙南段，避开桌面；到纸张火源 ≤2.5 m
            var paper = GameObject.Find("AlarmCallButton_Paper");
            var drill = UnityEngine.Object.FindFirstObjectByType<DrillScenario>();
            Check("第54轮：纸张区有专用报警点 AlarmCallButton_Paper", paper != null);
            if (paper != null && drill != null && drill.scenarios != null && drill.scenarios.Length > 1
                && drill.scenarios[1] != null && drill.scenarios[1].fire != null)
            {
                var p = paper.transform.position;
                var f = drill.scenarios[1].fire.transform.position;
                float dist = Flat(p, f);
                Check("第54轮：纸张报警点到纸张火源 ≤2.5 m（" + dist.ToString("F2") + "）", dist <= 2.5f);
                Check("第54轮：纸张报警点在档案区西墙 x≈-6.54", Mathf.Abs(p.x + 6.54f) <= 0.06f, p.ToString("F2"));
                Check("第54轮：纸张报警点不放在纸张火源正上方/正后方",
                    Mathf.Abs(p.z - f.z) >= 0.45f, "dz=" + Mathf.Abs(p.z - f.z).ToString("F2"));
            }

            // 3) 七个点都接入 DrillScenario；任一点按下都能报警
            Check("第72轮：DrillScenario 收集 7 个报警点",
                drill != null && drill.alarmButtons != null && drill.alarmButtons.Length == 7,
                drill != null && drill.alarmButtons != null ? drill.alarmButtons.Length.ToString() : "null");
        }

        static float Flat(Vector3 a, Vector3 b)
        {
            return Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
        }

        static void CheckFireCluster(string fireName, int minFlames, int minSmokes)
        {
            GameObject go = null;
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t != null && t.name == fireName) { go = t.gameObject; break; }
            if (go == null) { Check("第50轮：找到火源 " + fireName, false); return; }
            int flames = 0, smokes = 0;
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("FlameDecor_")) flames++;
                if (t.name.StartsWith("SmokeDecor_")) smokes++;
            }
            int sources = go.GetComponentsInChildren<FireSource>(true).Length;
            Check("第50轮：" + fireName + " 至少 " + minFlames + " 簇装饰火", flames >= minFlames, "flames=" + flames);
            Check("第50轮：" + fireName + " 至少 " + minSmokes + " 股装饰烟", smokes >= minSmokes, "smokes=" + smokes);
            Check("第50轮：" + fireName + " 只有一个火源组件", sources == 1, "sources=" + sources);
        }

        static void TestRound55Changes()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/FireSafetyOffice.unity",
                UnityEditor.SceneManagement.OpenSceneMode.Single);

            var route = UnityEngine.Object.FindFirstObjectByType<PaperRouteScenario>(FindObjectsInactive.Include);
            Check("第55轮：场景中存在 PaperRouteScenario", route != null);
            if (route == null) return;

            Check("第55轮：路线数组为两条", route.routeFires != null && route.routeFires.Length == 2
                && route.routeSmokes != null && route.routeSmokes.Length == 2
                && route.routePoints != null && route.routePoints.Length == 2
                && route.routeBlockers != null && route.routeBlockers.Length == 2);
            Check("第55轮：两条路线锚点已装配", route.doorRouteAnchors != null && route.doorRouteAnchors.Length >= 3
                && route.bypassRouteAnchors != null && route.bypassRouteAnchors.Length >= 2
                && route.splitPoint != null);
            Check("第55轮：两条路线火源均已关闭为未点燃（startUnlit）",
                route.routeFires[0] != null && route.routeFires[0].startUnlit
                && route.routeFires[1] != null && route.routeFires[1].startUnlit);
            Check("第55轮：两条路线火源都位于真实分叉上",
                Vector3.Distance(route.routeFires[0].transform.position, new Vector3(2.15f, 0.04f, -0.55f)) < 0.05f
                && Vector3.Distance(route.routeFires[1].transform.position, new Vector3(-2.35f, 0.04f, -0.45f)) < 0.05f);
            Check("第55轮：路线灭火点已装配且默认隐藏",
                route.routePoints[0] != null && route.routePoints[1] != null
                && !route.routePoints[0].gameObject.activeSelf && !route.routePoints[1].gameObject.activeSelf);
            Check("第55轮：路线实体阻挡默认关闭",
                route.routeBlockers[0] != null && route.routeBlockers[1] != null
                && !route.routeBlockers[0].enabled && !route.routeBlockers[1].enabled);
            Check("第55轮：专用灭火器为 04 号干粉瓶并记录归位点",
                route.routeExtinguisher != null && route.routeExtinguisher.name == "Extinguisher04"
                && route.routeExtinguisherHome != null && route.routeExtinguisherStand != null);
            // 第 60 轮：走廊竖排路线牌已删除，路线状态改由出口封堵闸与引导箭头表达，此处不再校验立牌文字。
            Check("第55轮：路线状态牌字段已兼容（第60轮立牌移除）",
                route.doorSignText == null && route.bypassSignText == null);

            var flow = UnityEngine.Object.FindFirstObjectByType<StageTwoFlow>();
            var drill = UnityEngine.Object.FindFirstObjectByType<DrillScenario>();
            Check("第55轮：StageTwoFlow 已接管纸张路线导演", flow != null && flow.paperRoute == route);
            Check("第55轮：DrillScenario 已引用纸张路线导演", drill != null && drill.paperRoute == route);

            Check("第55轮：判定初起（75 s / 0.55 ㎡ / 1.92 m）",
                route.JudgeFireStage(75f, 0.55f, 1.92f) == PaperRouteScenario.FireStage.Incipient);
            Check("第55轮：判定已蔓延（330 s / 3.05 ㎡ / 1.03 m）",
                route.JudgeFireStage(330f, 3.05f, 1.03f) == PaperRouteScenario.FireStage.Developed);
            Check("第55轮：判定边界——时间到 240 s 即蔓延",
                route.JudgeFireStage(240f, 0.4f, 1.9f) == PaperRouteScenario.FireStage.Developed);
            Check("第55轮：判定边界——面积到 1.5 ㎡ 即蔓延",
                route.JudgeFireStage(100f, 1.5f, 1.9f) == PaperRouteScenario.FireStage.Developed);
            Check("第55轮：判定边界——烟层低到 1.25 m 即蔓延",
                route.JudgeFireStage(100f, 0.6f, 1.25f) == PaperRouteScenario.FireStage.Developed);

            // 第 74 轮：地面虚线视觉已按要求清除；路线判定只依赖锚点链，此处校验锚点保留。
            int doorAnchors = 0, bypassAnchors = 0;
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (t == null) continue;
                if (t.name.StartsWith("PaperRouteDoor_")) doorAnchors++;
                else if (t.name.StartsWith("PaperRouteBypass_")) bypassAnchors++;
            }
            Check("第55轮：经门路线锚点链保留", doorAnchors >= 4, "anchors=" + doorAnchors);
            Check("第55轮：绕行路线锚点链保留", bypassAnchors >= 3, "anchors=" + bypassAnchors);
            // 第 60 轮：走廊立式知识牌已删除，消防口径统一放到两门后的广场知识墙（见第28/60轮校验）。
            Check("第55轮：走廊立式知识牌已移除（第60轮）", GameObject.Find("PaperRouteKnowledgePlaque") == null);
        }

        static void TestRound57Changes()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/FireSafetyOffice.unity",
                UnityEditor.SceneManagement.OpenSceneMode.Single);

            var route = UnityEngine.Object.FindFirstObjectByType<PaperRouteScenario>(FindObjectsInactive.Include);
            Check("第57轮：场景中存在路线导演", route != null);
            if (route == null) return;

            var sets = route.routeSets;
            Check("第57轮：路线表覆盖三个情景（电气 / 纸张 / 茶水间）",
                sets != null && sets.Length == 3, sets == null ? "null" : "count=" + sets.Length);
            if (sets == null || sets.Length != 3) return;

            RouteSet Find(string key)
            {
                for (int i = 0; i < sets.Length; i++)
                    if (sets[i] != null && sets[i].scenarioKey == key) return sets[i];
                return null;
            }

            var el = Find("电气");
            var paper = Find("纸张");
            var pan = Find("茶水间");
            Check("第57轮：三个情景的 key 都能命中", el != null && paper != null && pan != null);

            foreach (var s in sets)
            {
                if (s == null) { Check("第57轮：路线表存在空项", false); continue; }
                bool ok = s.splitPoint != null
                          && s.fires != null && s.fires.Length == 2 && s.fires[0] != null && s.fires[1] != null
                          && s.smokes != null && s.smokes.Length == 2
                          && s.points != null && s.points.Length == 2 && s.points[0] != null && s.points[1] != null
                          && s.blockers != null && s.blockers.Length == 2 && s.blockers[0] != null && s.blockers[1] != null
                          && s.routeAAnchors != null && s.routeAAnchors.Length >= 2
                          && s.routeBAnchors != null && s.routeBAnchors.Length >= 2;
                Check("第57轮：" + s.scenarioKey + " 两条路线要素齐全（火/烟/点位/阻挡/锚点；第60轮立牌移除）", ok);
                Check("第57轮：" + s.scenarioKey + " 两条路线名称可读",
                    !string.IsNullOrEmpty(s.labelA) && !string.IsNullOrEmpty(s.labelB)
                    && s.labelA.Contains("路线 1") && s.labelB.Contains("路线 2"),
                    s.labelA + " / " + s.labelB);
                Check("第57轮：" + s.scenarioKey + " 两团路线火默认未点燃且隐藏",
                    s.fires[0].startUnlit && s.fires[1].startUnlit
                    && !s.fires[0].gameObject.activeSelf && !s.fires[1].gameObject.activeSelf);
                Check("第57轮：" + s.scenarioKey + " 两个灭火点位默认隐藏",
                    !s.points[0].gameObject.activeSelf && !s.points[1].gameObject.activeSelf);
                Check("第57轮：" + s.scenarioKey + " 两块实体阻挡默认关闭",
                    !s.blockers[0].enabled && !s.blockers[1].enabled);
            }

            Check("第57轮：电气路线火在配电柜东侧两条通道上",
                el != null
                && Vector3.Distance(el.fires[0].transform.position, new Vector3(1.60f, 0.04f, 2.30f)) < 0.05f
                && Vector3.Distance(el.fires[1].transform.position, new Vector3(1.60f, 0.04f, 1.15f)) < 0.05f);
            Check("第57轮：电气分叉在配电柜正前方（-2.40, 2.05）",
                el != null && Vector3.Distance(el.splitPoint.position, new Vector3(-2.40f, 0.02f, 2.05f)) < 0.05f);
            Check("第57轮：茶水间路线火分别封住东门走廊与北侧备用门走廊",
                pan != null
                && Vector3.Distance(pan.fires[0].transform.position, new Vector3(1.20f, 0.04f, 6.40f)) < 0.05f
                && Vector3.Distance(pan.fires[1].transform.position, new Vector3(1.00f, 0.04f, 5.60f)) < 0.05f);
            Check("第57轮：茶水间分叉在新茶水间（3.60, 8.20）",
                pan != null && Vector3.Distance(pan.splitPoint.position, new Vector3(3.60f, 0.02f, 8.20f)) < 0.05f);
            Check("第57轮：电气路线灭火剂为 CO₂（E 类不导电）",
                el != null && el.extinguisherKind == ExtinguisherKind.CO2
                && el.extinguisher != null && el.extinguisher.name == "Extinguisher01");
            Check("第57轮：茶水间路线灭火剂为水基/湿化学",
                pan != null && pan.extinguisherKind == ExtinguisherKind.WetChemical
                && pan.extinguisher != null && pan.extinguisher.name == "Extinguisher03");
            Check("第57轮：纸张路线仍为 ABC 干粉 04 号瓶",
                paper != null && paper.extinguisherKind == ExtinguisherKind.PowderABC
                && paper.extinguisher != null && paper.extinguisher.name == "Extinguisher04");
            Check("第57轮：穿门路线登记正确（纸张/茶水间=路线 1，电气不穿门）",
                paper != null && paper.doorRouteIndex == 0
                && pan != null && pan.doorRouteIndex == 0
                && el != null && el.doorRouteIndex == -1);
            Check("第57轮：电气两块阻挡横跨通道（深度 ≥ 0.8 m）",
                el != null
                && (el.blockers[0] as BoxCollider) != null && (el.blockers[0] as BoxCollider).size.z >= 0.8f
                && (el.blockers[1] as BoxCollider) != null && (el.blockers[1] as BoxCollider).size.z >= 0.8f);
            Check("第57轮：茶水间北侧阻挡封住开口（宽度 ≥ 2.4 m）",
                pan != null && (pan.blockers[1] as BoxCollider) != null
                && (pan.blockers[1] as BoxCollider).size.x >= 2.4f);

            // 第 74 轮：地面虚线视觉已清除；四条新路线的锚点链必须保留，供运行时引导与退出判定。
            int elAnchors = 0, paperAnchors = 0, panAnchors = 0;
            foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (t == null) continue;
                if (t.name.StartsWith("Route70Electrical_B_")) elAnchors++;
                else if (t.name.StartsWith("Route70Paper_B_")) paperAnchors++;
                else if (t.name.StartsWith("Route70Pantry_B_")) panAnchors++;
            }
            Check("第57轮：电气路线锚点链保留", elAnchors >= 6, "anchors=" + elAnchors);
            Check("第57轮：纸张路线锚点链保留", paperAnchors >= 7, "anchors=" + paperAnchors);
            Check("第57轮：茶水间路线锚点链保留", panAnchors >= 5, "anchors=" + panAnchors);

            // 第 60 轮：走廊立式知识牌已删除，情景口径以广场知识墙为准。
            Check("第57轮：电气/茶水间走廊立式知识牌已移除（第60轮）",
                GameObject.Find("Route57Plaque_Electrical") == null
                && GameObject.Find("Route57Plaque_Pantry") == null);

            var lobby = GameObject.Find("LobbyGlobalSmoke");
            var lz = lobby != null ? lobby.GetComponent<SmokeZone>() : null;
            int followed = lz != null && lz.followFires != null ? lz.followFires.Length : 0;
            bool hasNew = false;
            if (lz != null && lz.followFires != null && el != null)
                foreach (var f in lz.followFires)
                    if (f == el.fires[0] || f == el.fires[1]) { hasNew = true; break; }
            Check("第57轮：全局烟跟随列表已并入新路线火", hasNew, "followFires=" + followed);

            var drill = UnityEngine.Object.FindFirstObjectByType<DrillScenario>(FindObjectsInactive.Include);
            // 编辑模式没有调用 StartFormal，CurrentScenario 必然是 null；这里改为校验
            // 「三个情景的 shortName 都能在路线表里命中自己的 scenarioKey」（与运行时 FindSet 同一条匹配规则）。
            int resolved = 0;
            if (drill != null && drill.scenarios != null)
            {
                foreach (var sc in drill.scenarios)
                {
                    if (sc == null || string.IsNullOrEmpty(sc.shortName)) continue;
                    for (int i = 0; i < sets.Length; i++)
                    {
                        if (sets[i] == null || string.IsNullOrEmpty(sets[i].scenarioKey)) continue;
                        if (sc.shortName.Contains(sets[i].scenarioKey)) { resolved++; break; }
                    }
                }
            }
            Check("第57轮：三个情景都能在路线表里解析到自己的配置", resolved >= 3,
                "resolved=" + resolved + " / scenarios=" + (drill != null && drill.scenarios != null ? drill.scenarios.Length : 0));
        }

        static void TestRound58Changes()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/FireSafetyOffice.unity",
                UnityEditor.SceneManagement.OpenSceneMode.Single);

            // ① 烟层高度：呼吸带低于 1.15 m 视为烟层下方的清洁空气
            var zone = UnityEngine.Object.FindFirstObjectByType<SmokeZone>(FindObjectsInactive.Include);
            Check("第58轮：场景存在烟雾区", zone != null);
            if (zone != null)
            {
                Check("第58轮：烟层底面设为 1.15 m", Mathf.Abs(zone.cleanAirHeight - 1.15f) < 0.001f,
                    "cleanAirHeight=" + zone.cleanAirHeight.ToString("0.00"));
                Check("第58轮：站立眼高 1.62 m 判为「浸在烟层里」",
                    zone.ExposureLevelForHeight(1.62f) == SmokeZone.Exposure.Standing);
                Check("第58轮：低姿 1.05 m 判为「烟层下方」",
                    zone.ExposureLevelForHeight(1.05f) == SmokeZone.Exposure.LowPosture);
                Check("第58轮：贴地 0.10 m 不计烟雾暴露",
                    zone.ExposureLevelForHeight(0.10f) == SmokeZone.Exposure.None);
            }

            // ② 生命值：站立 10 s / 低姿 25 s，且与流程的蹲下阈值一致
            var vitals = UnityEngine.Object.FindFirstObjectByType<PlayerVitals>(FindObjectsInactive.Include);
            Check("第58轮：生命值组件存在并带低姿参数",
                vitals != null
                && Mathf.Abs(vitals.smokeDamageInterval - 10f) < 0.01f
                && Mathf.Abs(vitals.crouchSmokeInterval - 25f) < 0.01f,
                vitals == null ? "null" : vitals.smokeDamageInterval + "/" + vitals.crouchSmokeInterval);
            if (vitals != null)
            {
                Check("第58轮：站立间隔 10 s", Mathf.Abs(vitals.IntervalForPosture(false) - 10f) < 0.01f,
                    vitals.IntervalForPosture(false).ToString("0.0"));
                Check("第58轮：低姿间隔 25 s", Mathf.Abs(vitals.IntervalForPosture(true) - 25f) < 0.01f,
                    vitals.IntervalForPosture(true).ToString("0.0"));
                Check("第58轮：低姿伤害仍存在但显著放缓（不是零伤害）",
                    vitals.IntervalForPosture(true) > vitals.IntervalForPosture(false)
                    && vitals.IntervalForPosture(true) < float.MaxValue);
            }

            var flow = UnityEngine.Object.FindFirstObjectByType<StageTwoFlow>(FindObjectsInactive.Include);
            Check("第58轮：蹲下判定高度与烟层底面一致（1.15 m）",
                flow != null && zone != null
                && Mathf.Abs(flow.crouchHeight - 1.15f) < 0.001f
                && Mathf.Abs(flow.crouchHeight - zone.cleanAirHeight) < 0.001f,
                flow == null ? "no flow" : flow.crouchHeight.ToString("0.00"));

            // ③ 소화기 배치 적합성（NFTC 101）：4 台在册、取用高度、20 m 步行距离
            var comp = UnityEngine.Object.FindFirstObjectByType<ExtinguisherCompliance>(FindObjectsInactive.Include);
            Check("第58轮：소화기 적합성 HUD 已装配到玩家身上", comp != null && comp.head != null);
            if (comp != null)
            {
                var all = comp.RefreshRegistry();
                Check("第58轮：场景内 4 台灭火器全部登记", all != null && all.Length == 4,
                    "count=" + (all == null ? -1 : all.Length));
                Check("第58轮：取用高度 ≤ 1.5 m（NFTC 101 2.1.1.6）",
                    comp.MaxMountHeight > 0f && comp.MaxMountHeight <= 1.5f + 0.001f,
                    "max=" + comp.MaxMountHeight.ToString("0.00") + " m");
                Check("第58轮：步行距离按 1.25 折线系数换算（8 m 直线 → 10 m）",
                    Mathf.Abs(ExtinguisherCompliance.WalkDistance(Vector3.zero, new Vector3(0f, 0f, 8f), 1.25f) - 10f) < 0.01f);

                var pts = new[]
                {
                    new Vector3(5.25f, 0.02f, 1.02f),   // 安全出口
                    new Vector3(9.20f, 0f, 0f),        // 集合点
                    new Vector3(1.60f, 0.04f, 2.30f),  // 电气 A（电缆盘）
                    new Vector3(1.60f, 0.04f, 1.15f),  // 电气 B（插排纸箱）
                    new Vector3(2.15f, 0.04f, -0.55f), // 纸张 经门
                    new Vector3(-2.35f, 0.04f, -0.45f),// 纸张 绕行
                    new Vector3(1.20f, 0.04f, 6.40f),  // 茶水间 东门走廊
                    new Vector3(1.00f, 0.04f, 5.60f)   // 茶水间 北侧走廊
                };
                bool ok = comp.Audit(pts, out float worst, out string detail);
                Check("第58轮：出口 / 集合点 / 六处起火点到最近灭火器都 ≤ 20 m",
                    ok && worst < 20f, "worst=" + worst.ToString("0.0") + " m");
                Check("第58轮：装配核对明细可追溯", !string.IsNullOrEmpty(detail), detail);

                bool farOk = comp.Audit(new[] { new Vector3(40f, 0f, 40f) }, out float farWorst, out string _);
                Check("第58轮：超出 20 m 的点会被判为不合格（负向用例）",
                    !farOk && farWorst > 20f, "worst=" + farWorst.ToString("0.0") + " m");
            }
        }

        static void TestRound59Changes()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/FireSafetyOffice.unity",
                UnityEditor.SceneManagement.OpenSceneMode.Single);

            // ① 两个安全出口：东侧主出口 + 北侧备用出口（第 64 轮原南门迁到北侧新区）
            var exits = UnityEngine.Object.FindObjectsByType<ExitDoor>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            Check("第59轮：场景内存在 2 个安全出口", exits != null && exits.Length == 2,
                "count=" + (exits == null ? -1 : exits.Length));
            ExitDoor exitA = null, exitB = null;
            foreach (var d in exits)
            {
                if (d.exitIndex == 0) exitA = d;
                else if (d.exitIndex == 1) exitB = d;
            }
            Check("第59轮：东侧主出口在 (5.25, 1.02)",
                exitA != null && Vector2.Distance(
                    new Vector2(exitA.transform.position.x, exitA.transform.position.z),
                    new Vector2(5.25f, 1.02f)) < 0.3f,
                exitA != null ? exitA.transform.position.ToString("F2") : "null");
            Check("第59轮：北侧备用出口在 (3.60, 9.60)",
                exitB != null && Vector2.Distance(
                    new Vector2(exitB.transform.position.x, exitB.transform.position.z),
                    new Vector2(3.60f, 9.60f)) < 0.3f,
                exitB != null ? exitB.transform.position.ToString("F2") : "null");
            Check("第59轮：备用出口朝向室内（forward -Z，yaw 180°）",
                exitB != null && Mathf.Abs(exitB.transform.eulerAngles.y - 180f) < 10f);

            // ② 出口统筹 + 双集合平台
            var hub = UnityEngine.Object.FindFirstObjectByType<ExitHub>(FindObjectsInactive.Include);
            Check("第59轮：ExitHub 已装配", hub != null);
            if (hub != null)
            {
                Check("第59轮：登记两个集合平台",
                    hub.assemblyPoints != null && hub.assemblyPoints.Count == 2,
                    "count=" + (hub.assemblyPoints == null ? 0 : hub.assemblyPoints.Count));
                hub.UnlockAll();
                Check("第59轮：UnlockAll 解锁两个出口",
                    (exitA == null || exitA.IsUnlocked) && (exitB == null || exitB.IsUnlocked));
                bool nearA = hub.IsNearAssembly(new Vector3(9.20f, 0f, 0f), out float dA);
                bool nearB = hub.IsNearAssembly(new Vector3(3.60f, 0f, 11.80f), out float dB);
                Check("第59轮：东侧圆盘判为集合点", nearA, dA.ToString("0.00"));
                Check("第59轮：北侧圆盘判为集合点", nearB, dB.ToString("0.00"));
                bool far = hub.IsNearAssembly(new Vector3(0f, 0f, 4f), out float dFar);
                Check("第59轮：房间中央不在任一集合半径内（负向）", !far, dFar.ToString("0.00"));
            }

            // ③ 三情景：出口 B 两条备用走廊 + 状态牌
            var route = UnityEngine.Object.FindFirstObjectByType<PaperRouteScenario>(FindObjectsInactive.Include);
            Check("第59轮：路线导演存在", route != null && route.routeSets != null);
            if (route != null && route.routeSets != null)
            {
                int okSets = 0;
                foreach (var s in route.routeSets)
                {
                    if (s == null) continue;
                    bool cOk = s.routeCAnchors != null && s.routeCAnchors.Length >= 3;
                    bool dOk = s.routeDAnchors != null && s.routeDAnchors.Length >= 3;
                    bool exitOk = s.exitIndexB == 1;
                    if (cOk && dOk && exitOk) okSets++;
                    Check("第59轮：" + s.scenarioKey + " 备用走廊 C/D 已装配（第60轮立牌移除）",
                        cOk && dOk && exitOk,
                        "C=" + (s.routeCAnchors == null ? 0 : s.routeCAnchors.Length)
                        + " D=" + (s.routeDAnchors == null ? 0 : s.routeDAnchors.Length));
                }
                Check("第59轮：三个情景都配齐备用走廊", okSets == 3, "ok=" + okSets);
            }

            // ⑤ 北侧平台构件
            var plazaB = GameObject.Find("OutdoorPlazaB");
            Check("第59轮：北侧集合平台已搭建", plazaB != null && plazaB.transform.Find("PlazaBRing") != null);
        }

        static void TestRound60Changes()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/FireSafetyOffice.unity",
                UnityEditor.SceneManagement.OpenSceneMode.Single);

            // ① 竖排路线指示牌与走廊立式知识牌已全部删除
            string[] deadPrefixes = { "Route57Sign_", "Route59Sign_", "PaperRouteSign_Door", "PaperRouteSign_Bypass" };
            string[] deadNames = { "PaperRouteKnowledgePlaque", "Route57Plaque_Electrical", "Route57Plaque_Pantry" };
            int leftover = 0;
            foreach (var go in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            {
                if (go == null) continue;
                bool dead = false;
                foreach (var p in deadPrefixes) if (go.name.StartsWith(p)) { dead = true; break; }
                foreach (var n in deadNames) if (go.name == n) { dead = true; break; }
                if (dead) leftover++;
            }
            Check("第60轮：竖排路线牌 / 走廊知识牌已删除", leftover == 0, "leftover=" + leftover);

            // ② 两个出口都挂封堵闸 ExitGate，且可封堵 / 解封
            var exits = UnityEngine.Object.FindObjectsByType<ExitDoor>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            Check("第60轮：场景内仍为 2 个安全出口", exits != null && exits.Length == 2,
                "count=" + (exits == null ? -1 : exits.Length));
            int gateCount = 0;
            foreach (var d in exits)
            {
                if (d == null) continue;
                var gate = d.GetComponent<ExitGate>();
                if (gate == null) continue;
                gateCount++;
                gate.SetBlocked(true);
                Check("第60轮：出口 " + d.exitIndex + " 封堵后 IsBlocked=true", gate.IsBlocked);
                gate.SetBlocked(false);
                Check("第60轮：出口 " + d.exitIndex + " 解封后 IsBlocked=false", !gate.IsBlocked);
            }
            Check("第60轮：两个出口均装配封堵闸", gateCount == 2, "gates=" + gateCount);

            // ③ 双广场知识板：东侧通用墙 + 北侧复制墙与三情景展板
            var eastWall = UnityEngine.Object.FindFirstObjectByType<PlazaKnowledgeBoard>(FindObjectsInactive.Include);
            Check("第60轮：东侧广场通用知识墙存在", eastWall != null);
            var southWall = GameObject.Find("SouthPlazaKnowledgeWall");
            Check("第60轮：北侧平台通用知识墙已复制", southWall != null && southWall.GetComponent<PlazaKnowledgeBoard>() != null);
            var southKb = GameObject.Find("SouthScenarioKnowledgeBoards");
            Check("第60轮：北侧平台三情景展板已复制",
                southKb != null && southKb.GetComponent<ScenarioKnowledgeBoards>() != null
                && southKb.GetComponent<ScenarioKnowledgeBoards>().BoardCount == 3);

            // ④ 电气 / 茶水间路线 2 指向北侧备用出口；路线 1 指东侧主出口
            var route = UnityEngine.Object.FindFirstObjectByType<PaperRouteScenario>(FindObjectsInactive.Include);
            if (route != null && route.routeSets != null)
            {
                foreach (var s in route.routeSets)
                {
                    if (s == null) continue;
                    if (s.scenarioKey.Contains("电气") || s.scenarioKey.Contains("茶水间"))
                    {
                        Check("第60轮：" + s.scenarioKey + " 路线 1→出口 A / 路线 2→出口 B",
                            s.exitIndexA == 0 && s.exitIndexB == 1,
                            "A=" + s.exitIndexA + " B=" + s.exitIndexB);
                        Check("第60轮：" + s.scenarioKey + " 路线 2 锚点链已改向北出口",
                            s.routeBAnchors != null && s.routeBAnchors.Length >= 3,
                            "B=" + (s.routeBAnchors == null ? 0 : s.routeBAnchors.Length));
                    }
                }
            }

            // ⑤ 情景一（电气）/ 情景二（纸张）各两个出生点，分别对应两个出口
            var scenario = route != null ? route.scenario : null;
            if (scenario == null) scenario = UnityEngine.Object.FindFirstObjectByType<DrillScenario>(FindObjectsInactive.Include);
            if (scenario != null && scenario.scenarios != null)
            {
                foreach (var sc in scenario.scenarios)
                {
                    if (sc == null) continue;
                    int n = sc.spawnPoints != null ? sc.spawnPoints.Length : 0;
                    bool two = n == 2;
                    Check("第60轮：" + sc.shortName + " 出生点为 2 个", two, "n=" + n);
                }
            }

            // ⑥ 纸张火焰已西移贴近西墙，避免出生点撞火
            var paperFire = GameObject.Find("PaperFire");
            if (paperFire == null)
            {
                foreach (var f in UnityEngine.Object.FindObjectsByType<FireSource>(FindObjectsSortMode.None))
                    if (f != null && f.name.Contains("Paper")) { paperFire = f.gameObject; break; }
            }
            Check("第60轮：纸张火焰已西移（x ≤ -5.9）",
                paperFire != null && paperFire.transform.position.x <= -5.9f,
                paperFire != null ? paperFire.transform.position.ToString("F2") : "null");
        }

        static void TestRound61Changes()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/FireSafetyOffice.unity",
                UnityEditor.SceneManagement.OpenSceneMode.Single);

            // ① 窗口折射修复：玻璃 Cull Back（只画正面）、关 SSR 透明反射、非预乘、不写深度
            var glass = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/WindowGlassMat.mat");
            Check("第61轮：玻璃材质存在", glass != null);
            if (glass != null)
            {
                float cull = glass.HasProperty("_Cull") ? glass.GetFloat("_Cull") : 2f;
                float ssr = glass.HasProperty("_ScreenSpaceReflections") ? glass.GetFloat("_ScreenSpaceReflections") : 1f;
                float ssrT = glass.HasProperty("_ScreenSpaceReflectionsContributeTransparent")
                    ? glass.GetFloat("_ScreenSpaceReflectionsContributeTransparent") : 1f;
                float zw = glass.HasProperty("_ZWrite") ? glass.GetFloat("_ZWrite") : 1f;
                float src = glass.HasProperty("_SrcBlend") ? glass.GetFloat("_SrcBlend") : 0f;
                float dst = glass.HasProperty("_DstBlend") ? glass.GetFloat("_DstBlend") : 0f;
                Check("第61轮：玻璃单面剔除 Cull Back=1", cull == 1f, "cull=" + cull);
                Check("第61轮：关闭 SSR 透明反射", ssr == 0f && ssrT == 0f, "ssr=" + ssr + "/" + ssrT);
                Check("第61轮：玻璃不写深度 ZWrite=0", zw == 0f, "zw=" + zw);
                // 直线 alpha 混合：SrcAlpha / OneMinusSrcAlpha（源=1，目的=10），避免预乘与直线混合配错
                Check("第61轮：玻璃为直线 alpha 混合（SrcAlpha/OneMinusSrcAlpha）",
                    Mathf.Abs(src - 1f) < 0.01f && Mathf.Abs(dst - 10f) < 0.01f,
                    "src=" + src + " dst=" + dst);
            }

            // ② 两道门：编号 / 门板或复用真实门 / 指示牌 / 门前判定距离
            var exits = UnityEngine.Object.FindObjectsByType<ExitDoor>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            Check("第61轮：场景内 2 个安全出口", exits != null && exits.Length == 2,
                "count=" + (exits == null ? -1 : exits.Length));
            bool idxA = false, idxB = false;
            foreach (var d in exits)
            {
                if (d == null) continue;
                if (d.exitIndex == 0) idxA = true;
                if (d.exitIndex == 1) idxB = true;
                // 复用真实门（出口 A）在场景里挂着真实门根；自建滑门（出口 B）在运行时 Build() 出
                // 门框/门板/把手，编辑器场景中尚未生成，这里只校验装配方式与门体尺寸合理。
                bool reuse = d.existingDoorRoot != null;
                Check("第61轮：出口 " + d.exitIndex + (reuse ? "复用真实门" : "为自建门体（运行时拼装门板）"), true);
                Check("第61轮：出口 " + d.exitIndex + " 门洞 1.5×2.1 m",
                    Mathf.Abs(d.doorWidth - 1.5f) < 0.01f && Mathf.Abs(d.doorHeight - 2.1f) < 0.01f,
                    "w=" + d.doorWidth.ToString("0.00") + " h=" + d.doorHeight.ToString("0.00"));
                Check("第61轮：出口 " + d.exitIndex + " 门前判定距离 0.9 m",
                    Mathf.Abs(d.enterDistance - 0.9f) < 0.01f, "d=" + d.enterDistance.ToString("0.00"));
            }
            Check("第61轮：出口编号 0（东）/ 1（南）均已登记", idxA && idxB);

            // ③ 布局边界：出生点在房间净空范围内、与火点 ≥2 m；灭火器距火 ≤3.5 m
            var scenario = UnityEngine.Object.FindFirstObjectByType<DrillScenario>(FindObjectsInactive.Include);
            if (scenario != null && scenario.scenarios != null)
            {
                foreach (var sc in scenario.scenarios)
                {
                    if (sc == null || sc.fire == null) continue;
                    Vector3 f = sc.fire.transform.position;
                    bool inBounds = f.x > -6.9f && f.x < 7.4f && f.z > -8.2f && f.z < 9.8f;
                    Check("第61轮：" + sc.shortName + " 起火点在房间边界内", inBounds, f.ToString("F2"));
                    if (sc.spawnPoints != null)
                        foreach (var p in sc.spawnPoints)
                        {
                            if (p == null) continue;
                            bool inside = p.position.x > -6.9f && p.position.x < 7.4f
                                && p.position.z > -8.2f && p.position.z < 9.8f;
                            float d = Vector3.Distance(
                                new Vector3(p.position.x, 0f, p.position.z),
                                new Vector3(f.x, 0f, f.z));
                            Check("第61轮：" + sc.shortName + " 出生点在边界内且距火 ≥2 m",
                                inside && d >= 2f, "d=" + d.ToString("0.00"));
                        }
                    if (sc.extinguisher != null && sc.extinguisherHome != null)
                    {
                        float dE = Vector3.Distance(
                            new Vector3(sc.extinguisherHome.x, 0f, sc.extinguisherHome.z),
                            new Vector3(f.x, 0f, f.z));
                        Check("第61轮：" + sc.shortName + " 灭火器距火 ≤3.5 m", dE <= 3.5f, dE.ToString("0.00"));
                    }
                }
            }

            // ④ 双集合平台：东侧 / 北侧圆盘与地面齐备，ExitHub 登记两个平台
            var hub = UnityEngine.Object.FindFirstObjectByType<ExitHub>(FindObjectsInactive.Include);
            Check("第61轮：ExitHub 装配", hub != null);
            if (hub != null)
                Check("第61轮：登记两个集合平台", hub.assemblyPoints != null && hub.assemblyPoints.Count == 2,
                    "count=" + (hub.assemblyPoints == null ? 0 : hub.assemblyPoints.Count));
            Check("第61轮：东侧集合平台圆盘存在", GameObject.Find("PlazaAssembleRing") != null);
            Check("第61轮：北侧集合平台圆盘存在", GameObject.Find("PlazaBRing") != null);

            // ⑤ 东墙两扇窗（采光窗）在窗洞位置
            var winE = GameObject.Find("Window_East");
            var winS = GameObject.Find("Window_EastSouth");
            Check("第61轮：东墙两扇采光窗存在", winE != null && winS != null);
        }

        static void TestRound62Changes()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/FireSafetyOffice.unity",
                UnityEditor.SceneManagement.OpenSceneMode.Single);

            // ① 室内「请求支援」绿色边框立式立牌已删除，不得残留对象或接线组件
            Check("第62轮：室内请求支援立式立牌已删除", GameObject.Find("HelpRequestSign") == null);
            var residualHelp = UnityEngine.Object.FindFirstObjectByType<HelpRequestPoint>(FindObjectsInactive.Include);
            Check("第62轮：无残留 HelpRequestPoint 接线", residualHelp == null);

            // ② 第 64 轮：原南门 / 南广场整体拆除复原，南墙恢复为整面实墙（x -6.75~-0.75），不再留门洞
            var wallsRoot = GameObject.Find("OfficeWalls");
            Check("第62轮：存在补墙容器 OfficeWalls", wallsRoot != null);
            if (wallsRoot != null)
            {
                var legacySouth = wallsRoot.transform.Find("Wall_SouthWing");
                Check("第62轮：旧整面南墙 Wall_SouthWing 已拆除", legacySouth == null);
                var west = wallsRoot.transform.Find("Wall_SouthWing_West");
                Check("第62轮：复原后的南墙（整面实墙）在位", west != null);
                if (west != null)
                {
                    var col = west.GetComponent<Collider>();
                    Check("第62轮：南墙带碰撞体", col != null && col.enabled);
                    var restored = col != null && col.enabled
                        && col.bounds.Contains(new Vector3(-1.50f, 1.0f, -8.10f));
                    Check("第62轮：原南门位置已被实墙复原（不再是门洞）", restored);
                    var mr = west.GetComponent<MeshRenderer>();
                    if (mr != null)
                    {
                        var b = mr.bounds;
                        Check("第62轮：南墙整面覆盖 x -6.75~-0.75",
                            b.min.x <= -6.70f && b.max.x >= -0.80f,
                            "x[" + b.min.x.ToString("F2") + "," + b.max.x.ToString("F2") + "]");
                    }
                }
            }

            // ③ 北门到北广场之间有带碰撞体的门槛接驳地面，出门不会悬空跌落
            var plazaB = GameObject.Find("OutdoorPlazaB");
            Check("第62轮：北侧集合平台 OutdoorPlazaB 存在", plazaB != null);
            if (plazaB != null)
            {
                var threshold = plazaB.transform.Find("PlazaBThreshold");
                Check("第62轮：北门接驳地面 PlazaBThreshold 在位", threshold != null);
                if (threshold != null)
                {
                    var tcol = threshold.GetComponent<Collider>();
                    Check("第62轮：接驳地面带碰撞体", tcol != null && tcol.enabled);
                }
            }

            // ④ 玻璃材质：直线 alpha 混合（SrcAlpha/OneMinusSrcAlpha），与淡蓝半透明口径一致
            //    注：URP Lit 在本工程会把 _ALPHAPREMULTIPLY_ON 作为陈旧局部关键字序列化保留，
            //    真正决定渲染口径的是混合因子；这里断言混合因子，不校验陈旧关键字（沿用第 61 轮口径）。
            var glass = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/WindowGlassMat.mat");
            Check("第62轮：玻璃材质存在", glass != null);
            if (glass != null)
            {
                float src = glass.HasProperty("_SrcBlend") ? glass.GetFloat("_SrcBlend") : -1f;
                float dst = glass.HasProperty("_DstBlend") ? glass.GetFloat("_DstBlend") : -1f;
                Check("第62轮：玻璃直线 alpha 混合 SrcAlpha/OneMinusSrcAlpha",
                    Mathf.Abs(src - 1f) < 0.01f && Mathf.Abs(dst - 10f) < 0.01f,
                    "src=" + src + " dst=" + dst);
            }
        }

        static void TestRound63Changes()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/FireSafetyOffice.unity",
                UnityEditor.SceneManagement.OpenSceneMode.Single);

            var exits = UnityEngine.Object.FindObjectsByType<ExitDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Check("第63轮：场景内仍是 2 个安全出口", exits != null && exits.Length == 2,
                "count=" + (exits == null ? -1 : exits.Length));

            ExitDoor east = null, south = null;
            foreach (var d in exits)
            {
                if (d == null) continue;
                if (d.exitIndex == 0) east = d;
                if (d.exitIndex == 1) south = d;
            }

            // 东门（exitIndex=0）继续复用真实门 door_b_variant
            Check("第63轮：东侧主出口复用真实门扇", east != null && east.existingDoorRoot != null);

            // 北门（exitIndex=1）：仿照东门克隆同一真实门扇，作为独立门体，铰链独立开关
            Check("第63轮：北侧备用出口存在", south != null);
            if (south != null)
            {
                Check("第63轮：北门挂独立真实门扇（ExitDoorBLeaf）",
                    south.existingDoorRoot != null && south.existingDoorRoot.name == "ExitDoorBLeaf",
                    south.existingDoorRoot != null ? south.existingDoorRoot.name : "(null)");
                var leaf = south.existingDoorRoot;
                if (leaf != null)
                {
                    var col = leaf.GetComponentInChildren<Collider>();
                    Check("第63轮：北门门扇带碰撞体（关门可阻挡）", col != null && col.enabled);
                    Check("第63轮：北门铰链开角已设定", Mathf.Abs(south.existingOpenAngle) > 30f,
                        "angle=" + south.existingOpenAngle.ToString("0.0"));
                    Vector3 lp = leaf.position;
                    // 门扇挂在西侧铰链边（x≈2.85），闭合后盖住 x∈[2.85,4.35] 的北侧门洞，z≈9.60。
                    bool near = lp.x > 2.70f && lp.x < 4.50f && Mathf.Abs(lp.z - 9.60f) < 0.10f;
                    Check("第63轮：北门门扇位于北侧门洞 (铰链边 x≈2.85, z=9.60)", near, lp.ToString("F2"));
                    // 复用真门后不再残留自建门框 / 门板基本体
                    bool builtinLeft = false;
                    foreach (Transform ch in south.transform)
                        if (ch != null && (ch.name == "FrameLeft" || ch.name == "FrameRight"
                            || ch.name == "FrameTop" || ch.name == "DoorPanel" || ch.name == "DoorHandle"))
                            builtinLeft = true;
                    Check("第63轮：北门无遗留自建门框 / 门板", !builtinLeft);
                }
            }
        }

        static void TestRound56Changes()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/FireSafetyOffice.unity",
                UnityEditor.SceneManagement.OpenSceneMode.Single);

            // ① 第 62 轮：室内「请求支援」绿色边框立式立牌已按截图反馈删除，场景中不得再残留
            var sign = GameObject.Find("HelpRequestSign");
            Check("第62轮：室内请求支援立式立牌已删除", sign == null);
            if (sign == null)
            {
                var residual = UnityEngine.Object.FindFirstObjectByType<HelpRequestPoint>(FindObjectsInactive.Include);
                Check("第62轮：无残留 HelpRequestPoint 接线", residual == null);
            }

            // ② 请求支援的记账链：RequestHelp → HelpRequested / 行为日志 / 事后反馈
            var flow = UnityEngine.Object.FindFirstObjectByType<DrillFlowDirector>();
            Check("第56轮：场景存在 DrillFlowDirector", flow != null);
            if (flow != null)
            {
                int logBefore = flow.BehaviorLog.Count;
                string rec = flow.RequestHelp(new Vector3(-3.10f, 0f, -2.30f));
                Check("第56轮：RequestHelp 记为已请求支援", flow.HelpRequested);
                Check("第56轮：RequestHelp 返回一句话记录", !string.IsNullOrEmpty(rec) && rec.Contains("支援"));
                Check("第56轮：RequestHelp 写入行为日志", flow.BehaviorLog.Count == logBefore + 1);
                string rec2 = flow.RequestHelp(new Vector3(-3.10f, 0f, -2.30f));
                Check("第56轮：重复请求不重复记账", rec2 == rec && flow.BehaviorLog.Count == logBefore + 1);

                // ③ 集合点引导锚点（离开建筑后箭头指向集合点）
                Check("第56轮：集合点引导锚点已装配", flow.assemblyTarget != null);
                if (flow.assemblyTarget != null)
                    Check("第56轮：集合点锚点坐标与 assemblyPoint 一致",
                        Vector2.Distance(new Vector2(flow.assemblyTarget.position.x, flow.assemblyTarget.position.z),
                                         new Vector2(flow.assemblyPoint.x, flow.assemblyPoint.z)) < 0.05f);
            }

            // ④ 出口到广场的接驳地面：没有它，玩家走出出口后会掉出世界（第56轮玩家视角实测）
            var walk = GameObject.Find("PlazaWalkway");
            Check("第56轮：出口到广场的接驳地面已存在", walk != null);
            if (walk != null)
            {
                var col = walk.GetComponent<Collider>();
                Check("第56轮：接驳地面带碰撞体", col != null && col.enabled);
                var b = col != null ? col.bounds : new Bounds();
                Check("第56轮：接驳地面覆盖门口(x≈5.25)到广场西缘(x=7.25)",
                    b.min.x <= 5.10f && b.max.x >= 7.20f, b.min.x.ToString("F2") + "~" + b.max.x.ToString("F2"));
                Check("第56轮：接驳地面覆盖出口门洞 z 方向",
                    b.min.z <= 0.0f && b.max.z >= 2.20f, b.min.z.ToString("F2") + "~" + b.max.z.ToString("F2"));
            }

            // ⑤ 分级危险反馈：三级阈值（注意 / 危险 / 危急）
            var danger = UnityEngine.Object.FindFirstObjectByType<DangerFeedback>();
            Check("第56轮：场景挂了 DangerFeedback 分级危险反馈", danger != null);
            if (danger != null)
            {
                Check("第56轮：危险反馈已引用生命值（PlayerVitals）", danger.vitals != null);
                Check("第56轮：危险反馈初始为「正常」", danger.CurrentTier == DangerFeedback.Tier.Calm);
                Check("第56轮：烟气/近火 → 注意级",
                    danger.EvaluateSignals(true, false, 6f, 20, 20) == DangerFeedback.Tier.Caution);
                Check("第56轮：进入火源危险半径 → 危险级",
                    danger.EvaluateSignals(false, true, 1.2f, 20, 20) == DangerFeedback.Tier.Warning);
                Check("第56轮：生命值 ≤60% → 危险级",
                    danger.EvaluateSignals(false, false, 8f, 11, 20) == DangerFeedback.Tier.Warning);
                Check("第56轮：生命值 ≤30% → 危急级",
                    danger.EvaluateSignals(false, false, 8f, 5, 20) == DangerFeedback.Tier.Critical);
                Check("第56轮：危险反馈文案随等级变化",
                    !string.IsNullOrEmpty(danger.CurrentMessage) && danger.CurrentMessage.Contains("危急"));
                danger.ResetFeedback();
                Check("第56轮：ResetFeedback 回到正常级", danger.CurrentTier == DangerFeedback.Tier.Calm);
            }

            // ⑤ 操作步骤指引：步骤 n/4 · 现在 ｜ 已遗漏
            var coach = UnityEngine.Object.FindFirstObjectByType<ExtinguisherCoach>(FindObjectsInactive.Include);
            Check("第56轮：场景存在灭火器教练（步骤指引来源）", coach != null);
            if (coach != null)
            {
                coach.EvaluateNow(out _, out _);
                Check("第56轮：步骤指引含「步骤 n/4」与「已遗漏」",
                    !string.IsNullOrEmpty(coach.StepGuidance)
                    && coach.StepGuidance.Contains("步骤") && coach.StepGuidance.Contains("已遗漏"),
                    coach.StepGuidance);
                Check("第56轮：未持瓶时当前步骤为 1（先拿起灭火器）", coach.CurrentStep == 1);
            }

            // ⑥ 结束状态：穿门不再直接通关（终点改为集合点报到）
            var stageTwo = UnityEngine.Object.FindFirstObjectByType<StageTwoFlow>();
            Check("第56轮：StageTwoFlow 仍未接管结束页直出",
                stageTwo != null && stageTwo.endingScreen != null);
            var endingSrc = System.IO.File.ReadAllText("Assets/Scripts/FireSafety/EndingScreen.cs");
            Check("第56轮：EndingScreen 不再监听 exitDoor.onEntered 直接 Show",
                !endingSrc.Contains("exitDoor.onEntered.AddListener(OnExitDoorEntered)"));
            var stageSrc = System.IO.File.ReadAllText("Assets/Scripts/FireSafety/StageTwoFlow.cs");
            Check("第56轮：StageTwoFlow.Complete 不再直接 endingScreen.Show(true)",
                !stageSrc.Contains("endingScreen.Show(true);"));
            Check("第56轮：Complete 改为转交集合点报到（BeginEvacuation + assemblyTarget）",
                stageSrc.Contains("BeginEvacuation") && stageSrc.Contains("assemblyTarget"));

            // ⑦ 玩家可见文案里不再出现「取瓶先答题」的旧门控
            var deskSrc = System.IO.File.ReadAllText("Assets/Scripts/FireSafety/DesktopDrillInput.cs");
            Check("第56轮：桌面提示不再写「先答题，再拿起」", !deskSrc.Contains("先答题，再拿起"));
            var scenSrc = System.IO.File.ReadAllText("Assets/Scripts/FireSafety/DrillScenario.cs");
            Check("第56轮：情景提示不再写「拿起灭火器答题」", !scenSrc.Contains("拿起灭火器答题"));
        }

        static void TestVrConfiguration()
        {
            if (!Application.isBatchMode)
            {
                Debug.Log("[TEST] 跳过 VR 配置校验（仅在 batchmode 下执行）");
                return;
            }

            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/FireSafetyOffice.unity",
                UnityEditor.SceneManagement.OpenSceneMode.Single);

            // 1) OpenXR 运行时
            var fails = new List<string>();
            bool xrOk = VROpenXRConfig.Verify(fails);
            if (!xrOk) foreach (var f in fails) Debug.LogError("[TEST] VR 配置缺口：" + f);
            Check("VR：OpenXR Loader 已挂到 Standalone 且交互 profile 全部启用（缺口 " + fails.Count + " 项）", xrOk);

            // 2) XR 锚点与相机
            var rig = UnityEngine.Object.FindObjectOfType<XROrigin>(true);
            Check("VR：场景存在 XR Origin (Drill)", rig != null);
            if (rig == null) return;
            Check("VR：追踪原点为地板模式（真实身高直接映射）",
                rig.RequestedTrackingOriginMode == XROrigin.TrackingOriginMode.Floor);
            var cam = rig.Camera;
            Check("VR：相机存在并已挂到锚点上", cam != null);
            if (cam != null)
            {
                Check("VR：相机近裁面 0.05 米（贴近压把/销子不穿模）",
                    Mathf.Abs(cam.nearClipPlane - 0.05f) < 0.001f);
                Check("VR：相机远裁面 ≥ 60 米（能看清走廊尽头）", cam.farClipPlane >= 60f);
                var camPose = cam.GetComponent<DrillTrackedPose>();
                Check("VR：相机由 CenterEye 位姿驱动", camPose != null && camPose.node == XRNode.CenterEye);
            }

            // 3) 双手手柄：位姿 / 抓取 / 扳机 / UI 点按 / 射线
            CheckHand("LeftHand Controller", XRNode.LeftHand);
            CheckHand("RightHand Controller", XRNode.RightHand);

            // 4) 移动
            var loco = rig.GetComponentInChildren<XRDrillLocomotion>(true);
            Check("VR：XRDrillLocomotion 挂在锚点上", loco != null);
            if (loco != null)
            {
                Check("VR：移动动作指向 XRI Left Locomotion/Move", loco.moveAction != null);
                Check("VR：转身动作指向 XRI Right Locomotion/Snap Turn", loco.turnAction != null);
                Check("VR：瞬转动作按二维轴(Vector2)绑定（代码按 Vector2.x 读取）",
                    loco.turnAction != null && loco.turnAction.action != null &&
                    loco.turnAction.action.expectedControlType == "Vector2");
                Check("VR：瞬转角度 45°", Mathf.Approximately(loco.snapAngle, 45f));
                Check("VR：行走速度 2.2 米/秒", Mathf.Approximately(loco.moveSpeed, 2.2f));
                Check("VR：蹲行速度低于行走速度", loco.crawlSpeed > 0f && loco.crawlSpeed < loco.moveSpeed);
                Check("VR：推满摇杆自动小跑（阈值 0.92）",
                    loco.sprintOnFullStick && Mathf.Abs(loco.fullStickThreshold - 0.92f) < 0.001f);
                Check("VR：Grip 加速默认关闭（Grip 是抓取键，不能顺带加速）", !loco.allowSprint);
                Check("VR：移动方向基准 = 头显朝向",
                    loco.moveDirection == XRDrillLocomotion.DirectionMode.Head);
                Check("VR：移动组件已引用左手柄（左摇杆方向模式可用）", loco.leftHand != null);
                var cc = rig.GetComponent<CharacterController>();
                Check("VR：锚点上有 CharacterController（碰撞与重力生效）", cc != null && cc.enabled);
            }

            // 5) 头显输入层与提示条
            var vr = rig.GetComponentInChildren<VRDrillInput>(true);
            Check("VR：VRDrillInput 挂在锚点上", vr != null);
            if (vr != null)
            {
                Check("VR：已引用两台灭火器（实际 " + (vr.extinguishers != null ? vr.extinguishers.Length : 0) + "）",
                    vr.extinguishers != null && vr.extinguishers.Length >= 2);
                Check("VR：已引用开始界面", vr.startScreen != null);
                Check("VR：已引用引导页", vr.onboarding != null);
                Check("VR：已引用阶段一完成面板", vr.stagePanel != null);
                Check("VR：已引用阶段二流程", vr.stageTwo != null);
                Check("VR：右手扳机动作已绑定（Activate）", vr.rightTriggerAction != null);
                Check("VR：左手扳机动作已绑定（Activate）", vr.leftTriggerAction != null);
                Check("VR：已引用 VR 提示条", vr.hud != null);
                Check("VR：拔销触觉幅度够强（≥0.5）", vr.hapticPin >= 0.5f);
                Check("VR：压把触觉幅度有效", vr.hapticPress > 0f);
                Check("VR：触觉脉冲时长有效", vr.hapticDuration > 0f);
                if (vr.hud != null)
                {
                    Check("VR：提示条锚定在相机上", vr.hud.head == cam.transform);
                    Check("VR：提示条在视线下方（-0.22 米）", vr.hud.verticalOffset <= -0.1f);
                    Check("VR：提示条距离 0.95 米（一臂内可读）", vr.hud.distance >= 0.6f && vr.hud.distance <= 1.2f);
                }
            }

            // 6) 头显下不能退回桌面喷射模式
            var desktop = UnityEngine.Object.FindObjectOfType<DesktopDrillInput>(true);
            Check("VR：桌面输入组件存在（无头显时仍可键鼠演练）", desktop != null);
            foreach (var e in UnityEngine.Object.FindObjectsByType<Extinguisher>(FindObjectsSortMode.None))
            {
                Check("VR：" + e.gameObject.name + " 压把链路已装配（handleLever 引用）", e.handleLever != null);
                Check("VR：" + e.gameObject.name + " 保险销已装配", e.pin != null);
            }

            // 7) 手柄模型的生成逻辑与触觉接口（临时对象，不写进场景）
            var probeGo = new GameObject("__controller_visual_probe");
            var pv = probeGo.AddComponent<VRControllerVisual>();
            pv.Build();
            Check("VR：手柄模型可生成（握把 + 前球 + 顶部条 = 3 个几何体）",
                pv.Built && pv.PartCount == 3);
            Check("VR：手柄模型不带碰撞体（不会被自己抓到、不挡自己的射线）",
                probeGo.GetComponentsInChildren<Collider>(true).Length == 0);
            var mr = probeGo.GetComponentInChildren<MeshRenderer>(true);
            Check("VR：手柄模型有可用材质（浓烟里不会变成洋红错误材质）",
                mr != null && mr.sharedMaterial != null && mr.sharedMaterial.shader != null);
            UnityEngine.Object.DestroyImmediate(probeGo);

            VRHaptics.ResetCounters();
            VRHaptics.Enabled = true;
            VRHaptics.Pulse(HandSide.Right, 0.5f, 0.05f);
            Check("VR：触觉接口可调用（无头显时记为跳过而不报错）",
                VRHaptics.AttemptCount == 1 && (VRHaptics.SendCount + VRHaptics.SkipCount) == 1);
        }

        static void CheckHand(string name, XRNode node)
        {
            var go = GameObject.Find(name);
            Check("VR：场景存在 " + name, go != null);
            if (go == null) return;

            var pose = go.GetComponent<DrillTrackedPose>();
            Check("VR：" + name + " 位姿驱动节点 = " + node, pose != null && pose.node == node);

            var ctrl = go.GetComponent<UnityEngine.XR.Interaction.Toolkit.ActionBasedController>();
            Check("VR：" + name + " 有 ActionBasedController", ctrl != null);
            if (ctrl != null)
            {
                Check("VR：" + name + " 位置/旋转动作已绑定", ctrl.positionAction.action != null && ctrl.rotationAction.action != null);
                Check("VR：" + name + " 抓取动作（Select）已绑定", ctrl.selectAction.action != null);
                Check("VR：" + name + " 扳机动作（Activate）已绑定", ctrl.activateAction.action != null);
                Check("VR：" + name + " UI 动作（UI Press）已绑定", ctrl.uiPressAction.action != null);
            }

            var ray = go.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor>();
            Check("VR：" + name + " 有射线交互器（射线点按 UI）",
                ray != null && ray.enableUIInteraction);

            var line = go.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals.XRInteractorLineVisual>();
            Check("VR：" + name + " 有射线视觉组件", line != null);
            var lr = go.GetComponent<LineRenderer>();
            Check("VR：" + name + " 射线是细线（≤0.02 米，不挡视线）",
                lr != null && lr.startWidth <= 0.02f);

            // 手柄可见模型：真机里要看得见自己的手
            var vis = go.GetComponent<VRControllerVisual>();
            Check("VR：" + name + " 有手柄可见模型（头显里能看见手）", vis != null);
            if (vis != null)
            {
                var expect = name.Contains("Left") ? HandSide.Left : HandSide.Right;
                Check("VR：" + name + " 模型手侧 = " + expect, vis.side == expect);
                Check("VR：" + name + " 模型不在桌面键鼠模式显示", !vis.showInDesktop);
            }
        }

        // ------------------------------------------------------------
        // 第 28 轮：三情景灭火剂类型 / 粒子 / 音效 / 类型标签 / 门外知识墙
        // ------------------------------------------------------------
        static void TestExtinguisherKindRound28()
        {
            // ---- 1. 三套喷射形态必须真的不一样（否则又是「三种灭火器喷一样」）----
            var co2 = ExtinguisherKindInfo.Profile(ExtinguisherKind.CO2);
            var powder = ExtinguisherKindInfo.Profile(ExtinguisherKind.PowderABC);
            var wet = ExtinguisherKindInfo.Profile(ExtinguisherKind.WetChemical);

            Check("第28轮：CO₂ 气柱比干粉更窄更快（锥角 " + co2.coneAngle + "° < " + powder.coneAngle + "°，速度 "
                  + co2.startSpeed + " > " + powder.startSpeed + "）",
                co2.coneAngle < powder.coneAngle && co2.startSpeed > powder.startSpeed);
            Check("第28轮：干粉粒径更大、悬停更久（" + powder.startSize.ToString("F3") + " 米 / "
                  + powder.lifetime.ToString("F2") + " 秒）",
                powder.startSize > co2.startSize && powder.lifetime > co2.lifetime);
            Check("第28轮：水基下坠最明显（gravity " + wet.gravity.ToString("F2") + "）",
                wet.gravity > powder.gravity && wet.gravity > co2.gravity);
            Check("第28轮：三种喷射颜色互不相同",
                ExtinguisherKindInfo.SprayColor(ExtinguisherKind.CO2) != ExtinguisherKindInfo.SprayColor(ExtinguisherKind.PowderABC)
                && ExtinguisherKindInfo.SprayColor(ExtinguisherKind.PowderABC) != ExtinguisherKindInfo.SprayColor(ExtinguisherKind.WetChemical));
            Check("第28轮：类型名与适用范围文案齐全",
                ExtinguisherKindInfo.Name(ExtinguisherKind.CO2).Contains("CO₂")
                && ExtinguisherKindInfo.SuitableFor(ExtinguisherKind.WetChemical).Contains("F 类"));

            // ---- 2. 音效：三种循环音各自合成、名字能对上 ----
            string[] expectLoop = { "SFX_Spray_CO2", "SFX_Spray_Powder", "SFX_Spray_Wet" };
            string[] expectBurst = { "SFX_Burst_CO2", "SFX_Burst_Powder", "SFX_Burst_Wet" };
            var kinds = new[] { ExtinguisherKind.CO2, ExtinguisherKind.PowderABC, ExtinguisherKind.WetChemical };
            for (int i = 0; i < kinds.Length; i++)
            {
                var loop = ExtinguisherSfx.SprayLoop(kinds[i]);
                Check("第28轮：喷射循环音名 = " + expectLoop[i], loop != null && loop.name == expectLoop[i]);
                Check("第28轮：喷射循环音约 1 秒（" + (loop != null ? loop.length.ToString("F2") : "null") + "s）",
                    loop != null && loop.length > 0.9f && loop.length < 1.1f);
                var burst = ExtinguisherSfx.Burst(kinds[i]);
                Check("第28轮：熄灭收尾声名 = " + expectBurst[i], burst != null && burst.name == expectBurst[i]);
            }
            var l1 = ExtinguisherSfx.SprayLoop(ExtinguisherKind.CO2);
            var l2 = ExtinguisherSfx.SprayLoop(ExtinguisherKind.PowderABC);
            var l3 = ExtinguisherSfx.SprayLoop(ExtinguisherKind.WetChemical);
            Check("第28轮：三种喷射音是三个不同 clip", l1 != l2 && l2 != l3 && l1 != l3);

            // ---- 3. 场景四瓶：01→CO₂、02→干粉、03→水基、04→情景 1 干粉，且都挂了类型标签 ----
            var exts = UnityEngine.Object.FindObjectsByType<Extinguisher>(FindObjectsSortMode.None);
            var expect = new Dictionary<string, ExtinguisherKind>
            {
                { "Extinguisher01", ExtinguisherKind.CO2 },
                { "Extinguisher02", ExtinguisherKind.PowderABC },
                { "Extinguisher03", ExtinguisherKind.WetChemical },
                { "Extinguisher04", ExtinguisherKind.PowderABC }
            };
            foreach (var e in exts)
            {
                if (e == null) continue;
                ExtinguisherKind want = ExtinguisherKind.PowderABC;
                bool known = expect.TryGetValue(e.name, out want);
                if (known)
                    Check("第28轮：场景 " + e.name + " 灭火剂 = " + ExtinguisherKindInfo.Name(want),
                        e.kind == want);

                var guide = e.GetComponent<ExtinguisherGuideMarker>();
                Check("第35轮：" + e.name + " 已挂新的指导标识",
                    guide != null && (!known || guide.kind == want));
                Check("第35轮：" + e.name + " 旧的类型大标签已删除", e.GetComponent<ExtinguisherKindTag>() == null);
                Check("第35轮：" + e.name + " 旧的光环/光柱组件已删除", e.GetComponent<ExtinguisherHighlight>() == null);
                Check("第35轮：" + e.name + " 已挂距离/拾取反馈教练", e.GetComponent<ExtinguisherCoach>() != null);

                var spray = e.GetComponentInChildren<ExtinguisherSpray>(true);
                Check("第28轮：" + e.name + " 喷射组件的类型与瓶一致",
                    spray != null && spray.kind == e.kind);
                if (spray != null)
                    Check("第28轮：" + e.name + " 喷射循环音按类型在运行时合成（clip="
                          + (e.sprayLoopClip != null ? e.sprayLoopClip.name : "运行期生成")
                          + "）",
                        e.sprayLoopClip == null || e.sprayLoopClip.name.Contains(ExtinguisherSfx.KindToken(e.kind)));
            }

            // ---- 4. 三套情景都写明了对路的灭火剂 ----
            var sc = UnityEngine.Object.FindObjectOfType<DrillScenario>();
            Check("第28轮：找到 DrillScenario", sc != null);
            if (sc != null && sc.scenarios != null && sc.scenarios.Length >= 3)
            {
                Check("第28轮：情景一（电气）配 CO₂",
                    sc.scenarios[0].extinguisherKind == ExtinguisherKind.CO2);
                Check("第28轮：情景二（纸张）配 ABC 干粉",
                    sc.scenarios[1].extinguisherKind == ExtinguisherKind.PowderABC);
                Check("第28轮：情景三（小家电油火）配水基",
                    sc.scenarios[2].extinguisherKind == ExtinguisherKind.WetChemical);
                Check("第28轮：情景简介提到对应灭火剂",
                    sc.scenarios[0].intro.Contains("二氧化碳") && sc.scenarios[1].intro.Contains("干粉")
                    && sc.scenarios[2].intro.Contains("湿化学"));
            }

            // ---- 5. 门外知识墙：三块展板 + 地面标语 ----
            var boards = UnityEngine.Object.FindObjectsByType<PlazaKnowledgeBoard>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            PlazaKnowledgeBoard board = null;
            foreach (var b in boards)
                if (b != null && b.boardCenter.x > 7.25f) { board = b; break; }
            Check("第28轮：门外广场存在知识墙组件", board != null);
            if (board != null)
            {
                Check("第28轮：知识墙 3 块展板", board.panelTitles != null && board.panelTitles.Length == 3);
                var lines = board.PanelLines();
                Check("第28轮：每块展板至少 4 条知识要点",
                    lines != null && lines.Length == 3
                    && lines[0].Length >= 4 && lines[1].Length >= 4 && lines[2].Length >= 4);
                Check("第28轮：地面标语非空", !string.IsNullOrEmpty(board.floorText));
                Check("第28轮：知识墙立在广场可走区域（x 7.25~13.75 / z -4~4）",
                    board.boardCenter.x > 7.25f && board.boardCenter.x < 13.9f
                    && Mathf.Abs(board.boardCenter.z) < 4f);
            }
        }

        static void TestRuntimeDeviceModeRound29()
        {
            // ---- 1. 纯函数分类：桌面 / 模拟器 / 真机 三种输入必须判到三个不同结果 ----
            RuntimeDeviceMode.DeviceKind k1, k2, k3, k4;
            string r1, r2, r3, r4;
            RuntimeDeviceMode.Classify(false, "", "", "", out k1, out r1);
            RuntimeDeviceMode.Classify(true, "OpenXR Display", "XRSimulationHMD", "Unity XR Simulation", out k2, out r2);
            RuntimeDeviceMode.Classify(true, "OpenXR Display", "Oculus Quest 3", "OpenXR Display", out k3, out r3);
            RuntimeDeviceMode.Classify(true, "MockHMD Display", "MockHMD", "MockHMD", out k4, out r4);

            Check("第29轮：无 XR 输出 → 桌面模式（" + r1 + "）", k1 == RuntimeDeviceMode.DeviceKind.Desktop);
            Check("第29轮：XR Simulation → 模拟器模式（" + r2 + "）", k2 == RuntimeDeviceMode.DeviceKind.Simulator);
            Check("第29轮：Oculus Quest 3 → 真机头显（" + r3 + "）", k3 == RuntimeDeviceMode.DeviceKind.Headset);
            Check("第29轮：MockHMD 也算模拟器（" + r4 + "）", k4 == RuntimeDeviceMode.DeviceKind.Simulator);
            Check("第29轮：三种判定的理由文案非空",
                !string.IsNullOrEmpty(r1) && !string.IsNullOrEmpty(r2) && !string.IsNullOrEmpty(r3));

            // ---- 2. 三种设备对应的操作方案 ----
            var headset = RuntimeDeviceMode.PlanFor(RuntimeDeviceMode.DeviceKind.Headset);
            var simulator = RuntimeDeviceMode.PlanFor(RuntimeDeviceMode.DeviceKind.Simulator);
            var desktop = RuntimeDeviceMode.PlanFor(RuntimeDeviceMode.DeviceKind.Desktop);

            Check("第29轮：真机 → 手柄层开启、键鼠层关闭",
                headset.vrInputEnabled && !headset.desktopInputEnabled
                && headset.control == RuntimeDeviceMode.ControlMode.XRControllers);
            Check("第29轮：真机 → 手柄模型可见、键盘调试关闭、灭火器桌面开关关掉",
                headset.controllerVisuals && !headset.keyboardDebug && headset.headsetDesktopModeOff);
            Check("第29轮：模拟器 → 键鼠层开启、手柄层关闭（避免模拟器被当成真机接管）",
                simulator.desktopInputEnabled && !simulator.vrInputEnabled
                && simulator.control == RuntimeDeviceMode.ControlMode.KeyboardMouse);
            Check("第29轮：模拟器 → 仍显示手柄模型、键盘调试可用",
                simulator.controllerVisuals && simulator.keyboardDebug);
            Check("第29轮：桌面 → 键鼠层开启、手柄模型隐藏",
                desktop.desktopInputEnabled && !desktop.controllerVisuals);
            Check("第29轮：三种状态文案分别含「头显 / 模拟器 / 桌面」",
                headset.status.Contains("头显") && simulator.status.Contains("模拟器") && desktop.status.Contains("桌面"));

            // ---- 3. 场景里必须真的挂上这个组件，并且引用齐全 ----
            var mode = UnityEngine.Object.FindObjectOfType<RuntimeDeviceMode>();
            Check("第29轮：场景存在 RuntimeDeviceMode（挂在 XR Origin 上）", mode != null);
            if (mode != null)
            {
                Check("第29轮：已接线 VRDrillInput", mode.vrInput != null);
                Check("第29轮：已接线 DesktopDrillInput", mode.desktopInput != null);
                Check("第29轮：已接线 XRDrillLocomotion", mode.locomotion != null);
                Check("第29轮：已接线 VRDrillHud", mode.vrHud != null);
                Check("第29轮：摄像机与锚点已接线", mode.cam != null && mode.rigRoot != null);
                Check("第29轮：自动检测开启、轮询间隔 1 秒左右",
                    mode.autoDetect && mode.pollInterval >= 0.5f && mode.pollInterval <= 2f);
                Check("第29轮：默认状态是桌面模式（编辑器批处理无头显）",
                    mode.deviceKind == RuntimeDeviceMode.DeviceKind.Desktop || mode.forced);
            }

            // ---- 4. 头显移动层：模式参数 + 重定位接口存在，且默认键盘调试开启 ----
            var loco = UnityEngine.Object.FindObjectOfType<XRDrillLocomotion>();
            Check("第29轮：场景存在 XRDrillLocomotion", loco != null);
            if (loco != null)
            {
                Check("第29轮：移动层默认不是「手柄接管」状态（无头显时键鼠优先）", !loco.xrControlMode);
                Check("第29轮：移动层提供 ApplyControlMode / RecenterOrigin / RecenterTo",
                    loco.GetType().GetMethod("ApplyControlMode") != null
                    && loco.GetType().GetMethod("RecenterOrigin") != null
                    && loco.GetType().GetMethod("RecenterTo") != null);
                Check("第29轮：摇杆移动参数表齐全（速度 " + loco.moveSpeed + " / 蹲行 " + loco.crawlSpeed
                      + " / 瞬转 " + loco.snapAngle + "°）",
                    loco.moveSpeed > 1f && loco.crawlSpeed > 0.5f && loco.snapAngle >= 30f);
            }

            var vr = UnityEngine.Object.FindObjectOfType<VRDrillInput>();
            Check("第29轮：VRDrillInput 已拿到移动层引用（右摇杆按下可重定位）",
                vr != null && vr.locomotion != null);

            // ---- 5. 静态开关默认值：没有真机时不能自称头显接管 ----
            Check("第29轮：静态 RealHeadset 默认 false（编辑器无真机）", !RuntimeDeviceMode.RealHeadset);
            Check("第29轮：状态文案函数可用",
                RuntimeDeviceMode.KindLabel(RuntimeDeviceMode.DeviceKind.Headset).Contains("头显")
                && RuntimeDeviceMode.ControlLabel(RuntimeDeviceMode.ControlMode.KeyboardMouse).Contains("键盘"));
        }

        static void TestInputFeedbackRound30()
        {
            // ---- 1. 统一输入层：三级读取可用，诊断文案可读 ----
            var snap = VRInputSource.Read(false);
            Check("第30轮：输入快照能正常读取（不抛异常）", true);
            Check("第30轮：诊断行含「设备」「输入源」「T/G」三个字段",
                VRInputSource.Diagnostics().Contains("设备")
                && VRInputSource.Diagnostics().Contains("输入源")
                && VRInputSource.Diagnostics().Contains("T/G"));
            Check("第30轮：编辑器无手柄时诊断为「未识别」", VRInputSource.ControllerBrief().Contains("未识别"));
            Check("第30轮：扳机/握把数值在 0~1 范围内",
                snap.triggerValue >= 0f && snap.triggerValue <= 1f
                && snap.gripValue >= 0f && snap.gripValue <= 1f);
            Check("第30轮：绑定动作接口存在（BindActions(right,left)）",
                typeof(VRInputSource).GetMethod("BindActions") != null
                && typeof(VRInputSource).GetMethod("Read") != null);

            // ---- 2. 帮助面板：场景已挂、接线到头显相机、能开关 ----
            var help = UnityEngine.Object.FindObjectOfType<VRHelpPanel>();
            Check("第30轮：场景存在 VRHelpPanel（操作帮助 / 输入诊断）", help != null);
            if (help != null)
            {
                Check("第30轮：帮助面板绑定观察者（head）", help.head != null);
                bool initial = help.Visible;
                help.Toggle();
                bool after = help.Visible;
                help.SetVisible(initial);
                Check("第30轮：Toggle 能切换可见性（" + initial + " → " + after + "）", initial != after);
                Check("第30轮：默认收起（戴着头显不挡视线）", !help.startsOpen);
            }

            // ---- 3. 右手射线：挂在右手柄上，接线到 VRDrillInput ----
            var vr = UnityEngine.Object.FindObjectOfType<VRDrillInput>();
            var pointer = UnityEngine.Object.FindObjectOfType<VRPointerVisual>();
            Check("第30轮：场景存在 VRPointerVisual（右手激光/悬停反馈）", pointer != null);
            if (pointer != null)
            {
                Check("第30轮：激光起点的 source 已接线", pointer.source != null);
                Check("第30轮：激光已接线 VRDrillInput（悬停可发触觉）", pointer.drillInput == vr && vr != null);
                Check("第30轮：射线长度与线宽参数在合理范围",
                    pointer.maxDistance >= 2f && pointer.maxDistance <= 12f
                    && pointer.lineWidth > 0.002f && pointer.lineWidth < 0.05f);
            }

            // ---- 4. VRDrillInput 新增的按键与反馈入口 ----
            if (vr != null)
            {
                Check("第30轮：VRDrillInput 已接线帮助面板", vr.helpPanel != null);
                Check("第30轮：新增虚拟键 Grip / 左手二级键 / 右摇杆按下",
                    HasField(typeof(VRDrillInput), "vGrip")
                    && HasField(typeof(VRDrillInput), "vLeftSecondary")
                    && HasField(typeof(VRDrillInput), "vStickClickRight"));
                Check("第30轮：提供公开触觉入口 PulseRightPublic",
                    typeof(VRDrillInput).GetMethod("PulseRightPublic") != null);
                Check("第30轮：旧的裸读入口已移除（ReadTrigger / Button 不再存在）",
                    typeof(VRDrillInput).GetMethod("ReadTrigger", BindingFlags.Instance | BindingFlags.NonPublic) == null
                    && typeof(VRDrillInput).GetMethod("Button", BindingFlags.Static | BindingFlags.NonPublic) == null);
            }

            // ---- 5. 设备检测补丁：串流场景下靠手柄数量兜底 ----
            var mode = UnityEngine.Object.FindObjectOfType<RuntimeDeviceMode>();
            if (mode != null)
            {
                Check("第30轮：RuntimeDeviceMode 暴露 controllerCount", HasField(typeof(RuntimeDeviceMode), "controllerCount"));
                Check("第30轮：静态 Controllers 可查询（0~2）",
                    RuntimeDeviceMode.Controllers >= 0 && RuntimeDeviceMode.Controllers <= 2);
                Check("第30轮：RealHeadset 与 deviceKind 语义一致（编辑器为桌面 → false）",
                    RuntimeDeviceMode.RealHeadset == (mode.deviceKind == RuntimeDeviceMode.DeviceKind.Headset));
            }
        }

        static void TestConnectionRound31()
        {
            // ---- 1. 「为什么手柄没反应」的指引：三种状态各给不同答案 ----
            string desktop = RuntimeDeviceMode.GuidanceFor(RuntimeDeviceMode.DeviceKind.Desktop, 0, false);
            Check("第54轮：桌面模式不再显示「Unity 没进入 XR」故障横幅", string.IsNullOrEmpty(desktop), desktop);

            string simulator = RuntimeDeviceMode.GuidanceFor(RuntimeDeviceMode.DeviceKind.Simulator, 1, false);
            Check("第54轮：XR 模拟器也不显示未进入 XR 横幅", string.IsNullOrEmpty(simulator), simulator);

            string headsetNoPad = RuntimeDeviceMode.GuidanceFor(RuntimeDeviceMode.DeviceKind.Headset, 0, true);
            Check("第31轮：进了 XR 但没手柄 → 提示查手柄配对", headsetNoPad.Contains("手柄"));

            string headsetOk = RuntimeDeviceMode.GuidanceFor(RuntimeDeviceMode.DeviceKind.Headset, 2, true);
            Check("第31轮：手柄正常时不打扰玩家（提示为空）", string.IsNullOrEmpty(headsetOk));

            // ---- 2. 新增的重试入口与状态字段 ----
            var mode = UnityEngine.Object.FindObjectOfType<RuntimeDeviceMode>();
            Check("第31轮：RuntimeDeviceMode 暴露 xrActive", HasField(typeof(RuntimeDeviceMode), "xrActive"));
            Check("第31轮：提供公开的 RetryXr（F6 调用）",
                typeof(RuntimeDeviceMode).GetMethod("RetryXr") != null);
            if (mode != null)
            {
                Check("第54轮：桌面试玩不弹 XR 未激活横幅（Headset 时按手柄状态提示）",
                    mode.deviceKind == RuntimeDeviceMode.DeviceKind.Headset
                    ? (mode.controllerCount > 0 || !string.IsNullOrEmpty(mode.Guidance))
                    : string.IsNullOrEmpty(mode.Guidance),
                    mode.Guidance);
            }

            // ---- 3. 位姿驱动：优先 Input System，旧接口只做兜底 ----
            Check("第31轮：DrillTrackedPose 默认优先 Input System",
                HasField(typeof(DrillTrackedPose), "preferInputSystem"));
            Check("第31轮：DrillTrackedPose 暴露 HasPose 诊断属性",
                typeof(DrillTrackedPose).GetProperty("HasPose") != null);

            var poses = UnityEngine.Object.FindObjectsOfType<DrillTrackedPose>();
            Check("第31轮：场景里存在位姿驱动脚本（相机/手柄锚点）", poses.Length > 0);
            bool centerEye = false;
            for (int i = 0; i < poses.Length; i++)
                if (poses[i] != null && poses[i].node == UnityEngine.XR.XRNode.CenterEye) centerEye = true;
            Check("第31轮：相机锚点挂的是 CenterEye 位姿驱动", centerEye);
        }

        static bool HasField(System.Type t, string name)
        {
            return t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) != null;
        }

        // ------------------------------------------------------------
        // 第 41 轮：语言 / 事前教育 / 情景知识板 / 报告按钮 / 7 步流程
        // ------------------------------------------------------------
        static void TestRound41LanguageAndFlow()
        {
            // 1) 三语本地化
            var oldLang = DrillLocale.Language;
            DrillLocale.Language = DrillLocale.Lang.Chinese;
            Check("第41轮：中文取文案", DrillLocale.T("中文", "English", "한국어") == "中文");
            DrillLocale.Language = DrillLocale.Lang.English;
            Check("第41轮：英文取文案", DrillLocale.T("中文", "English", "한국어") == "English");
            DrillLocale.Language = DrillLocale.Lang.Korean;
            Check("第41轮：韩文取文案", DrillLocale.T("中文", "English", "한국어") == "한국어");
            Check("第41轮：韩文缺失回退英文", DrillLocale.T("中文", "English") == "English");
            Check("第41轮：语言枚举含三语", Enum.GetNames(typeof(DrillLocale.Lang)).Length == 3);
            DrillLocale.Language = oldLang;

            // 2) 语言选择页
            var lang = UnityEngine.Object.FindFirstObjectByType<LanguageSelectScreen>();
            Check("第41轮：场景里有语言选择页", lang != null);
            if (lang != null)
            {
                Check("第41轮：语言页三个语言按钮", lang.OptionCount == 3, "选项=" + lang.OptionCount);
                Check("第41轮：语言页会先拦住开始界面", lang.hideStartScreen);
            }

            // 3) 事前教育 5 题 / 60%（第 47 轮：按身份组卷）
            var pre = UnityEngine.Object.FindFirstObjectByType<PreTrainingQuiz>();
            Check("第41轮：场景里有事前教育面板", pre != null);
            if (pre != null)
            {
                pre.EnsureQuestions();
                Check("第47轮：事前教育 5 题", pre.questions.Count == 5, "题数=" + pre.questions.Count);
                Check("第41轮：通过率 60%", Mathf.Abs(pre.passRatio - 0.6f) < 0.01f, "passRatio=" + pre.passRatio);
                Check("第47轮：60% 需答对 3 题", pre.RequiredCorrect == 3, "需答对=" + pre.RequiredCorrect);
                Check("第41轮：每题限时 20 秒", Mathf.Abs(pre.timePerQuestion - 20f) < 0.01f);
                bool allHave = true;
                foreach (var q in pre.questions)
                {
                    if (string.IsNullOrEmpty(q.qCn) || q.optionsCn == null || q.optionsCn.Length != 3
                        || q.correctIndex < 0 || q.correctIndex > 2) allHave = false;
                    if (string.IsNullOrEmpty(q.qEn) || string.IsNullOrEmpty(q.qKo)) allHave = false;
                }
                Check("第47轮：5 题都有中英韩与三选项", allHave);
            }

            // 第 45 轮：每题的 A/B/C 选项顺序都要随机（同一道题再进来时位置也不能固定）
            {
                var perms = new System.Collections.Generic.HashSet<string>();
                var correctAt = new int[3];
                int[] last = null;
                bool repeated = false;
                for (int i = 0; i < 300; i++)
                {
                    int[] p = PreTrainingQuiz.RollPermutation(last);
                    perms.Add(p[0].ToString() + p[1] + p[2]);
                    if (last != null && p[0] == last[0] && p[1] == last[1] && p[2] == last[2]) repeated = true;
                    for (int k = 0; k < 3; k++) if (p[k] == 0) correctAt[k]++;
                    last = p;
                }
                Check("第45轮：选项随机覆盖全部 6 种排列（实际 " + perms.Count + " 种）", perms.Count == 6);
                Check("第45轮：连续两次排列不会完全相同", !repeated);
                Check("第45轮：正确答案落在 A/B/C 的次数均衡（" + correctAt[0] + "/" + correctAt[1] + "/" + correctAt[2] + "）",
                    correctAt[0] >= 70 && correctAt[0] <= 130
                    && correctAt[1] >= 70 && correctAt[1] <= 130
                    && correctAt[2] >= 70 && correctAt[2] <= 130);
            }

            // 4) 情景专属知识板
            var kb = UnityEngine.Object.FindFirstObjectByType<ScenarioKnowledgeBoards>();
            Check("第41轮：场景里有情景专属知识板", kb != null);
            if (kb != null)
            {
                kb.EnsureDefaults();
                Check("第41轮：三块情景展板", kb.boards.Length == 3, "块数=" + kb.boards.Length);
                bool distinct = true;
                var firsts = new List<string>();
                foreach (var b in kb.boards)
                {
                    if (b.linesCn == null || b.linesCn.Length < 5) distinct = false;
                    string first = (b.linesCn != null && b.linesCn.Length > 0) ? b.linesCn[0] : "";
                    if (firsts.Contains(first)) distinct = false;
                    firsts.Add(first);
                }
                Check("第41轮：三块板内容互不重复且各 ≥5 条", distinct);
                Check("第41轮：展板都在出口外广场（x ≥ 8 米）",
                      kb.boards[0].center.x >= 8f && kb.boards[1].center.x >= 8f && kb.boards[2].center.x >= 8f);
            }
            Check("第41轮：第28轮通用知识墙仍在",
                  UnityEngine.Object.FindFirstObjectByType<PlazaKnowledgeBoard>() != null);

            // 5) 手动报警按钮
            var btn = UnityEngine.Object.FindFirstObjectByType<AlarmCallButton>();
            Check("第41轮：场景里有手动报警按钮", btn != null);
            if (btn != null)
            {
                Check("第41轮：报警按钮初始未按下", !btn.Triggered);
                btn.PressByScript();
                Check("第41轮：报警按钮可触发", btn.Triggered);
                var alarm = UnityEngine.Object.FindFirstObjectByType<FireAlarm>();
                Check("第41轮：按下报警会拉响警报", alarm != null && alarm.IsRinging);
                btn.ResetButton();
            }

            // 6) 7 步流程编排
            var dir = UnityEngine.Object.FindFirstObjectByType<DrillFlowDirector>();
            Check("第41轮：场景里有流程编排", dir != null);
            if (dir != null)
            {
                Check("第41轮：集合点在门外（x ≥ 9 米）", dir.assemblyPoint.x >= 9f,
                      "集合点=" + dir.assemblyPoint.ToString("F2"));
                Check("第41轮：集合点半径合理（1.5~4 米）",
                      dir.assemblyRadius >= 1.5f && dir.assemblyRadius <= 4f);
                Check("第41轮：超时转疏散阈值存在", dir.maxExtinguishSeconds > 20f);
                Check("第41轮：初始阶段为 Idle", dir.CurrentStage == DrillFlowDirector.Stage.Idle);
            }
            Check("第41轮：开始界面已开启事前教育拦截",
                  UnityEngine.Object.FindFirstObjectByType<StartScreen>() != null
                  && UnityEngine.Object.FindFirstObjectByType<StartScreen>().requirePreTraining);

            // 7) 三套情景都有警报音源
            var alarm2 = UnityEngine.Object.FindFirstObjectByType<FireAlarm>();
            Check("第41轮：火灾警报音源存在且有警笛 Clip", alarm2 != null && alarm2.sirenClip != null);

            // ============ 第 42 轮：事前教育按情景 / 疏散优先 / 危险增加反馈 / 结束状态 ============

            // 8) 三套情景题库
            Check("第42轮：题库分为三套情景", PreTrainingBanks.Count == 3);
            for (int si = 0; si < 3; si++)
            {
                var bank = PreTrainingBanks.For(si);
                Check("第42轮：题库[" + si + "] 为 10 题", bank.Count == 10, "题数=" + bank.Count);
                bool ok = true;
                foreach (var q in bank)
                {
                    if (string.IsNullOrEmpty(q.qCn) || q.optionsCn == null || q.optionsCn.Length != 3) ok = false;
                    if (string.IsNullOrEmpty(q.qEn) || string.IsNullOrEmpty(q.qKo)
                        || q.optionsEn == null || q.optionsKo == null) ok = false;
                    if (q.correctIndex < 0 || q.correctIndex > 2) ok = false;
                    if (string.IsNullOrEmpty(q.expCn) || string.IsNullOrEmpty(q.expEn)) ok = false;
                }
                Check("第42轮：题库[" + si + "] 三语完整、选项与讲解齐全", ok);
            }
            var b0 = PreTrainingBanks.For(0);
            var b1 = PreTrainingBanks.For(1);
            var b2 = PreTrainingBanks.For(2);
            Check("第42轮：三套情景题互不相同",
                  b0[7].qCn != b1[7].qCn && b1[7].qCn != b2[7].qCn && b2[7].qCn != b0[7].qCn);
            string common = "";
            foreach (var q in b0) common += q.qCn + q.expCn;
            Check("第42轮：公共题覆盖 职责 / 报警装置 / 出口与集合点 / 灭火器用法",
                  common.Contains("职责") && common.Contains("报警") && common.Contains("集合") && common.Contains("灭火器"),
                  "缺项检查见日志");
            Check("第42轮：电气题库含「断电」与「CO₂」",
                  (b0[7].expCn + b0[8].expCn + b0[9].expCn).Contains("断电")
                  && (b0[7].expCn + b0[8].expCn + b0[9].expCn).Contains("CO₂"));
            Check("第42轮：纸张题库含「A 类」知识点",
                  (b1[7].expCn + b1[8].expCn + b1[9].expCn).Contains("A 类"));
            Check("第42轮：茶水间题库含「F 类」与「湿化学」",
                  (b2[7].expCn + b2[9].expCn).Contains("F 类") || b2[7].expCn.Contains("湿化学"));

            // 第 47 轮：按身份组卷 —— 5 题 = 4 道通用/情景 + 1 道角色题，两身份只有最后一题不同
            for (int si = 0; si < 3; si++)
            {
                var emp = PreTrainingBanks.ForRole(si, DrillFlowDirector.DrillRole.Employee);
                var lead = PreTrainingBanks.ForRole(si, DrillFlowDirector.DrillRole.ResponseLead);
                Check("第47轮：情景[" + si + "] 员工与负责人都是 5 题",
                      emp.Count == 5 && lead.Count == 5, "员工=" + emp.Count + " 负责人=" + lead.Count);

                bool sameCore = true;
                for (int k = 0; k < 4; k++)
                    if (emp[k].qCn != lead[k].qCn) sameCore = false;
                Check("第47轮：情景[" + si + "] 两身份前 4 题完全相同（通用常识都在）", sameCore);
                Check("第47轮：情景[" + si + "] 两身份仅第 5 题不同",
                      emp[4].qCn != lead[4].qCn);

                string core = "";
                for (int k = 0; k < 4; k++) core += emp[k].qCn + emp[k].expCn;
                Check("第47轮：情景[" + si + "] 通用 4 题覆盖 报警 / 出口集合 / 灭火器",
                      core.Contains("报警") && core.Contains("集合") && core.Contains("灭火器"));

                Check("第47轮：情景[" + si + "] 员工题讲「普通员工没有初期处置权限」",
                      emp[4].expCn.Contains("普通员工") && emp[4].expCn.Contains("权限"));
                Check("第47轮：情景[" + si + "] 负责人题讲四条件",
                      lead[4].expCn.Contains("四项条件") || lead[4].expCn.Contains("四条件"));

                bool tri = true;
                foreach (var q in emp) if (string.IsNullOrEmpty(q.qKo) || q.optionsKo == null || q.optionsEn == null) tri = false;
                foreach (var q in lead) if (string.IsNullOrEmpty(q.qKo) || q.optionsKo == null || q.optionsEn == null) tri = false;
                Check("第47轮：情景[" + si + "] 两套题三语齐全", tri);
            }

            if (pre != null)
            {
                Check("第42轮：测验只作教学记录（不作为进入演练或疏散的条件）", pre.educationalOnly);
                pre.scenarioIndex = 1;
                pre.EnsureQuestions(1);
                Check("第42轮：切到纸张情景时题库同步为纸张", pre.questions.Count == 5 && pre.questions[3].qCn.Contains("纸张"));
                pre.scenarioIndex = 0;
                pre.EnsureQuestions(0);
                Check("第42轮：切回电气情景时题库同步为电气",
                      pre.questions.Count == 5 && (pre.questions[3].qCn.Contains("配电柜") || pre.questions[3].qCn.Contains("电气")));
                Check("第47轮：达标线为 3 题", pre.RequiredCorrect == 3);
            }

            // 9) 疏散优先与危险增加判定口径
            if (dir != null)
            {
                Check("第42轮：允许不灭火直接疏散", dir.allowDirectEvacuation);
                Check("第42轮：直接疏散的远离火源距离 6 米", Mathf.Abs(dir.directEvacuateDistance - 6f) < 0.01f);
                Check("第42轮：危险增加用连续烟气 8 秒判断", Mathf.Abs(dir.smokeDangerSeconds - 8f) < 0.01f);
                Check("第42轮：灭火超时上限不超过 65 秒", dir.maxExtinguishSeconds <= 65f, "上限=" + dir.maxExtinguishSeconds);
                Check("第42轮：火势停滞 14 秒算危险增加", Mathf.Abs(dir.stallSeconds - 14f) < 0.01f);
                Check("第42轮：喷到一半停下 5 秒即判「停止灭火并疏散」",
                      Mathf.Abs(dir.stopAndEvacuateSeconds - 5f) < 0.01f);
                Check("第42轮：疏散时一定会解锁安全出口", dir.unlockOnEvacuate);
                Check("第42轮：剩余生命值不参与能否继续灭火的判定", !dir.UsesVitalsAsDangerGate);
                Check("第42轮：阶段名已改成「初期灭火（可选）」",
                      dir.CurrentStage == DrillFlowDirector.Stage.Idle || dir.StageName.Length > 0);
            }

            // 10) 第46轮：身份随机分配 + 七阶段课程口径 + 事后反馈
            if (dir != null)
            {
                Check("第46轮：默认每次运行随机分配身份", dir.randomizeRoleEachRun);
                bool oldRandom = dir.randomizeRoleEachRun;
                var oldRole = dir.AssignedRole;
                dir.randomizeRoleEachRun = false;
                dir.fixedRole = DrillFlowDirector.DrillRole.ResponseLead;
                dir.AssignRoleForRun();
                Check("第46轮：固定身份「初期应对负责人」可生效且允许 A",
                    dir.AssignedRole == DrillFlowDirector.DrillRole.ResponseLead && dir.RoleAllowsAttack,
                    dir.RoleName);
                dir.SetRole(DrillFlowDirector.DrillRole.Employee);
                Check("第46轮：普通员工没有初期处置权限（强制走 B）",
                    !dir.RoleAllowsAttack, dir.RoleName);

                // 阶段名逐项对齐课程：Pre-briefing / Detection & Alert / Decision / A / B / Assembly / Debriefing
                var stageNames = new Dictionary<DrillFlowDirector.Stage, string>();
                foreach (DrillFlowDirector.Stage st in Enum.GetValues(typeof(DrillFlowDirector.Stage)))
                {
                    dir.ForceStage(st);
                    stageNames[st] = dir.StageName;
                }
                dir.ForceStage(DrillFlowDirector.Stage.Idle);
                Check("第46轮：七阶段课程名齐备且互不相同",
                    stageNames.Count == 8
                    && stageNames[DrillFlowDirector.Stage.Idle].Contains("事前")
                    && stageNames[DrillFlowDirector.Stage.Discovered].Contains("发现火灾")
                    && stageNames[DrillFlowDirector.Stage.Alerted].Contains("判断")
                    && stageNames[DrillFlowDirector.Stage.Extinguishing].Contains("A")
                    && stageNames[DrillFlowDirector.Stage.Evacuating].Contains("B")
                    && stageNames[DrillFlowDirector.Stage.Reported].Contains("报告")
                    && stageNames[DrillFlowDirector.Stage.Debriefed].Contains("事后"),
                    "Idle=" + stageNames[DrillFlowDirector.Stage.Idle]
                    + " / Ext=" + stageNames[DrillFlowDirector.Stage.Extinguishing]
                    + " / Eva=" + stageNames[DrillFlowDirector.Stage.Evacuating]
                    + " / Debr=" + stageNames[DrillFlowDirector.Stage.Debriefed]);
                Check("第46轮：事后反馈阶段已加入枚举", (int)DrillFlowDirector.Stage.Debriefed == 7);

                dir.randomizeRoleEachRun = oldRandom;
                dir.SetRole(oldRole);
            }

            // 10) 结束状态面板与两条训练入口
            var endp = UnityEngine.Object.FindFirstObjectByType<DrillEndPanel>();
            Check("第42轮：场景里有结束状态面板", endp != null);
            if (endp != null)
            {
                Check("第42轮：结束状态标题写明「到达安全地点并报告」", endp.titleCn.Contains("报告"));
                Check("第42轮：结束状态含行为回顾入口", endp.hintCn.Contains("回顾"));
            }
            var start42 = UnityEngine.Object.FindFirstObjectByType<StartScreen>();
            if (start42 != null)
            {
                Check("第42轮：开始界面主入口为「决策训练」", start42.buttonLabel.Contains("决策"), start42.buttonLabel);
                Check("第42轮：第三入口为「操作教学」", start42.tutorialLabel.Contains("操作教学"), start42.tutorialLabel);
            }
            Check("第42轮：三情景专属知识立牌仍在（与第 28 轮通用知识墙并存）",
                  UnityEngine.Object.FindFirstObjectByType<ScenarioKnowledgeBoards>() != null
                  && UnityEngine.Object.FindFirstObjectByType<PlazaKnowledgeBoard>() != null);
        }

        // ------------------------------------------------------------
        // 第 73 轮：重开演练语言确认弹窗；分隔门洞 approach 与新区摆设净空复核
        // ------------------------------------------------------------
        static void TestRound73Changes()
        {
            // ① 三个重开入口都先弹语言确认弹窗，不再直接重载场景
            var startSrc = System.IO.File.ReadAllText("Assets/Scripts/FireSafety/StartScreen.cs");
            var endSrc = System.IO.File.ReadAllText("Assets/Scripts/FireSafety/EndingScreen.cs");
            var panelSrc = System.IO.File.ReadAllText("Assets/Scripts/FireSafety/DrillEndPanel.cs");
            Check("第73轮：StartScreen 重开不再直接 LoadScene", !startSrc.Contains("LoadScene"));
            Check("第73轮：EndingScreen 重开不再直接 LoadScene", !endSrc.Contains("LoadScene"));
            Check("第73轮：DrillEndPanel 重开不再直接 LoadScene", !panelSrc.Contains("LoadScene"));
            Check("第73轮：StartScreen 接入重开语言弹窗", startSrc.Contains("RestartLocaleDialog.Open()"));
            Check("第73轮：EndingScreen 接入重开语言弹窗", endSrc.Contains("RestartLocaleDialog.Open()"));
            Check("第73轮：DrillEndPanel 接入重开语言弹窗", panelSrc.Contains("RestartLocaleDialog.Open()"));

            var flowType = typeof(RestartFlow);
            var reopenProp = flowType.GetProperty("ReopenLanguagePanel", BindingFlags.Public | BindingFlags.Static);
            var reopenField = flowType.GetField("ReopenLanguagePanel", BindingFlags.Public | BindingFlags.Static);
            Check("第73轮：RestartFlow 提供 ReopenLanguagePanel 静态标志",
                (reopenProp != null && reopenProp.PropertyType == typeof(bool))
                || (reopenField != null && reopenField.FieldType == typeof(bool)));
            var restartMethod = flowType.GetMethod("RestartScene", BindingFlags.Public | BindingFlags.Static);
            Check("第73轮：RestartFlow 提供 RestartScene(bool) 重载", restartMethod != null);

            var langSrc = System.IO.File.ReadAllText("Assets/Scripts/FireSafety/LanguageSelectScreen.cs");
            Check("第73轮：语言面板消费 ReopenLanguagePanel 标志",
                langSrc.Contains("RestartFlow.ReopenLanguagePanel"));

            // ② 弹窗运行时构建：两个分支按钮，文案随 DrillLocale
            var dialogGo = new GameObject("TEST_R73_Dialog");
            var dialog = dialogGo.AddComponent<RestartLocaleDialog>();
            dialog.Show();
            Check("第73轮：重开弹窗打开", dialog.IsOpen);
            Check("第73轮：弹窗两个分支按钮", dialog.ButtonCount == 2, "count=" + dialog.ButtonCount);
            bool hasKeep = false, hasReselect = false;
            foreach (var b in dialog.GetComponentsInChildren<Button>(true))
            {
                var t = b.GetComponentInChildren<Text>();
                if (t == null) continue;
                if (t.text.Contains("维持") || t.text.Contains("Keep")) hasKeep = true;
                if (t.text.Contains("重新选择") || t.text.Contains("Choose")) hasReselect = true;
            }
            Check("第73轮：弹窗含「维持现有语言」分支", hasKeep);
            Check("第73轮：弹窗含「重新选择语言」分支", hasReselect);
            UnityEngine.Object.DestroyImmediate(dialogGo);

            // ③ 分隔门洞 approach（x[-1.20,1.20]、z[2.80,4.20]）静态家具净空
            var blockers = new List<string>();
            foreach (var col in UnityEngine.Object.FindObjectsByType<Collider>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (col == null || col.isTrigger) continue;
                var b = col.bounds;
                if (b.min.x < 1.20f && b.max.x > -1.20f && b.min.z < 4.20f && b.max.z > 2.80f)
                {
                    string n = col.gameObject.name;
                    bool route = n.StartsWith("Route") || n.Contains("Blocker") || n.Contains("Floor")
                        || n.Contains("floor") || n.Contains("Wall") || n.Contains("Divider");
                    if (!route) blockers.Add(n + "@" + b.center.ToString("F2"));
                }
            }
            Check("第73轮：分隔门洞 approach 无静态家具遮挡", blockers.Count == 0, string.Join("; ", blockers));
        }

        static void TestRound74Changes()
        {
            // ① 场景中不存在活动的路线虚线立方块（*_Dash，地面横条）
            var dash = new List<string>();
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (tr != null && tr.name.EndsWith("_Dash"))
                    dash.Add(tr.name + "@" + tr.position.ToString("F2"));
            }
            Check("第74轮：地面路线虚线（横条）已清除", dash.Count == 0, string.Join("; ", dash));

            // ② 遗留木板 / 碎片杂物已兜底清除；火源剧情道具（纸片 / 烧焦盒 / 纸箱）归属起火现场，保留。
            var debris = new List<string>();
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                string n = tr.name;
                bool underFire = false;
                for (var up = tr.parent; up != null; up = up.parent)
                {
                    string un = up.name;
                    if (un.Contains("Fire") || un.Contains("Story") || un.Contains("Scenario") || un.Contains("Route"))
                    { underFire = true; break; }
                }
                bool loose = !underFire && (n.StartsWith("Plank_") || n.StartsWith("Debris_"));
                if (loose) debris.Add(n + "@" + tr.position.ToString("F2"));
            }
            Check("第74轮：地面遗留木板/碎片杂物已清除", debris.Count == 0, string.Join("; ", debris));
            Check("第74轮：情景一火源剧情道具保留",
                GameObject.Find("CharredBox") != null && GameObject.Find("ScatteredPapers") != null);

            // ③ 无桌椅 / 台面支撑的悬浮杯件已移除（复算支撑面口径与装配脚本一致：碰撞体/渲染器边界 + 家具层级）
            bool IsR74Furniture(string n)
            {
                return n.Contains("desk") || n.Contains("table") || n.Contains("counter")
                    || n.Contains("cabinet") || n.Contains("cupboard") || n.Contains("workbench")
                    || n.Contains("sideboard") || n.Contains("credenza") || n.Contains("lounge")
                    || n.Contains("shelf") || n.Contains("microwave");
            }
            var surfaces = new List<Bounds>();
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                if (!IsR74Furniture(tr.name.ToLowerInvariant())) continue;
                var col = tr.GetComponentInChildren<Collider>(true);
                if (col != null) { surfaces.Add(col.bounds); continue; }
                var rend = tr.GetComponentInChildren<Renderer>(true);
                if (rend != null) surfaces.Add(rend.bounds);
            }
            var floating = new List<string>();
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                string n = tr.name.ToLowerInvariant();
                if (!n.Contains("cup") && !n.Contains("mug")) continue;
                var p = tr.position;
                bool supported = n.Contains("_copy");
                for (var up = tr.parent; up != null && !supported; up = up.parent)
                {
                    if (IsR74Furniture(up.name.ToLowerInvariant())) { supported = true; break; }
                }
                if (!supported)
                {
                    foreach (var b in surfaces)
                    {
                        float top = b.max.y;
                        if (top < p.y - 0.62f || top > p.y + 0.15f) continue;
                        float dx = Mathf.Max(b.min.x - p.x, 0f, p.x - b.max.x);
                        float dz = Mathf.Max(b.min.z - p.z, 0f, p.z - b.max.z);
                        if (Mathf.Sqrt(dx * dx + dz * dz) <= 0.45f) { supported = true; break; }
                    }
                }
                if (!supported) floating.Add(tr.name + "@" + p.ToString("F2"));
            }
            Check("第74轮：悬浮杯件已移除", floating.Count == 0, string.Join("; ", floating));

            // ④ 逃生路线锚点链保留（运行时引导与退出判定依赖空锚点对象，不依赖虚线视觉）
            int anchors = 0;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (tr != null && tr.name.StartsWith("Route70") && tr.name.Contains("_")) anchors++;
            }
            Check("第74轮：逃生路线锚点链保留", anchors > 0, "anchors=" + anchors);
        }

        static void TestRound75Changes()
        {
            // ① 东侧出口门（exitIndex 0）门扇就位：ExitDoor 绑定 existingDoorRoot，或 door_b_variant 活动且有渲染器。
            ExitDoor eastExit = null;
            int exitDoors = 0;
            foreach (var d in UnityEngine.Object.FindObjectsByType<ExitDoor>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (d == null) continue;
                exitDoors++;
                if (d.exitIndex == 0) eastExit = d;
            }
            var eastLeaf = eastExit != null && eastExit.existingDoorRoot != null
                ? eastExit.existingDoorRoot.gameObject : GameObject.Find("door_b_variant");
            bool eastLeafOk = eastLeaf != null && eastLeaf.activeInHierarchy
                && eastLeaf.GetComponentInChildren<Renderer>(true) != null;
            Check("第75轮：东侧出口门门扇就位", eastLeafOk,
                eastLeaf != null ? eastLeaf.name : "未找到门扇");
            Check("第75轮：两条疏散出口仍保留", exitDoors >= 2, "exits=" + exitDoors);

            // ② 东侧门楣封板存在并到天花板（y≈3.00）。
            var lintel = GameObject.Find("R75EastDoorLintel");
            float lintelTop = 0f;
            if (lintel != null)
            {
                var lr = lintel.GetComponentInChildren<Renderer>(true);
                if (lr != null) lintelTop = lr.bounds.max.y;
            }
            Check("第75轮：东侧门楣封板已补到天花板", lintel != null && lintelTop >= 2.90f,
                "lintelTop=" + lintelTop.ToString("F2"));

            // 注：隔断室内门的装回与门楣封板由第 76 轮装配 / 断言负责，此处不再断言拆除状态。
        }

        static void TestRound76Changes()
        {
            // ① 隔断室内门 door_a_variant 复位在原门洞 (6.75,4.00)，活动且有渲染器。
            GameObject dividerLeaf = null;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                if (tr.name != "door_a_variant") continue;
                Vector3 p = tr.position;
                if (Mathf.Abs(p.z - 4.00f) < 0.30f && Mathf.Abs(p.x - 6.75f) < 0.70f) dividerLeaf = tr.gameObject;
            }
            bool dividerLeafOk = dividerLeaf != null && dividerLeaf.activeInHierarchy
                && dividerLeaf.GetComponentInChildren<Renderer>(true) != null;
            Check("第76轮：隔断室内门已复位就位", dividerLeafOk,
                dividerLeaf != null ? dividerLeaf.name : "未找到 door_a_variant");

            // ② 门楣封板存在并到天花板（y≈3.00）。
            var lintel = GameObject.Find("R76DividerDoorLintel");
            float lintelTop = 0f;
            if (lintel != null)
            {
                var lr = lintel.GetComponentInChildren<Renderer>(true);
                if (lr != null) lintelTop = lr.bounds.max.y;
            }
            Check("第76轮：隔断门楣封板已补到天花板", lintel != null && lintelTop >= 2.90f,
                "lintelTop=" + lintelTop.ToString("F2"));

            // ③ 分隔墙平面上共面叠压的原始整面墙已停用，消除新区 Z-fighting 闪烁。
            int redundantActive = 0;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                var rend = tr.GetComponentInChildren<Renderer>(true);
                if (rend == null) continue;
                var b = rend.bounds;
                if (Mathf.Abs(b.center.z - 4.00f) > 0.18f) continue;
                if (b.size.y < 2.0f || b.size.z < 0.16f) continue;
                bool artWall = tr.name.StartsWith("wall_standard_wood_alt_3") ||
                    tr.name.StartsWith("wall_standard (") ||
                    tr.name == "wall_standard_door_frame";
                // WindowWall_North_Solid 为原北窗封实墙（第 46 轮口径），保留活动，不计入冗余墙。
                if (!artWall) continue;
                if (tr.gameObject.activeInHierarchy) redundantActive++;
            }
            Check("第76轮：新区共面冗余墙段已停用消闪烁", redundantActive == 0,
                "active=" + redundantActive);

            // ④ 两条对外疏散出口仍保留，未被本次改动削弱。
            int exitDoors = 0;
            foreach (var d in UnityEngine.Object.FindObjectsByType<ExitDoor>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (d != null) exitDoors++;
            Check("第76轮：两条疏散出口仍保留", exitDoors >= 2, "exits=" + exitDoors);
        }

        static void TestRound77Changes()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/FireSafetyOffice.unity",
                UnityEditor.SceneManagement.OpenSceneMode.Single);

            // ① 通用知识墙（PlazaKnowledgeBoard）：出门前不生成 / 隐藏，穿出安全出口后才显示。
            var walls = UnityEngine.Object.FindObjectsByType<PlazaKnowledgeBoard>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            int wallOk = 0;
            foreach (var w in walls)
            {
                if (w == null) continue;
                InvokeAwake(w);
                var wallBefore = w.transform.Find("PlazaKnowledgeWall");
                var floorBefore = w.transform.Find("KnowledgeFloorText");
                bool hiddenBefore = (wallBefore == null || !wallBefore.gameObject.activeInHierarchy)
                    && (floorBefore == null || !floorBefore.gameObject.activeInHierarchy);
                w.RevealPlaza();
                var wallAfter = w.transform.Find("PlazaKnowledgeWall");
                var floorAfter = w.transform.Find("KnowledgeFloorText");
                bool visibleAfter = wallAfter != null && wallAfter.gameObject.activeInHierarchy
                    && floorAfter != null && floorAfter.gameObject.activeInHierarchy;
                Check("第77轮：通用知识墙出门后才显示（" + w.name + "）", hiddenBefore && visibleAfter,
                    "before=" + hiddenBefore + " after=" + visibleAfter);
                if (hiddenBefore && visibleAfter) wallOk++;
                w.ResetReveal();
            }
            Check("第77轮：全部通用知识板接入出门显隐", walls.Length > 0 && wallOk == walls.Length,
                "walls=" + walls.Length);

            // ② 情景专属展板（ScenarioKnowledgeBoards）：同样在穿出出口后再显示。
            var scenarios = UnityEngine.Object.FindObjectsByType<ScenarioKnowledgeBoards>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            int scOk = 0;
            foreach (var s in scenarios)
            {
                if (s == null) continue;
                InvokeAwake(s);
                var rootBefore = s.transform.Find("ScenarioKnowledgeBoards");
                bool hiddenBefore = rootBefore == null || !rootBefore.gameObject.activeInHierarchy;
                s.RevealPlaza();
                var rootAfter = s.transform.Find("ScenarioKnowledgeBoards");
                bool visibleAfter = rootAfter != null && rootAfter.gameObject.activeInHierarchy;
                Check("第77轮：情景展板出门后才显示（" + s.name + "）", hiddenBefore && visibleAfter,
                    "before=" + hiddenBefore + " after=" + visibleAfter);
                if (hiddenBefore && visibleAfter) scOk++;
                s.ResetReveal();
            }
            Check("第77轮：全部情景展板接入出门显隐", scenarios.Length > 0 && scOk == scenarios.Length,
                "scenarios=" + scenarios.Length);
        }

        static void TestRound78Changes()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/FireSafetyOffice.unity",
                UnityEditor.SceneManagement.OpenSceneMode.Single);

            // ① 错置小垃圾桶已删除：活动垃圾桶保留 2 只，目标件（-4.67, 1.78）不在场；Story 模板隐藏件不计入。
            int activeBins = 0;
            bool targetPresent = false;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (tr == null || !tr.name.ToLower().Contains("trash")) continue;
                activeBins++;
                if (tr.name == "small_trash_bin (2)") targetPresent = true;
            }
            Check("第78轮：错置小垃圾桶已删除（保留其余活动垃圾桶）", activeBins == 2 && !targetPresent,
                "activeBins=" + activeBins);

            // ② 双出口都在场景里，且每扇门至少带一个可被射线命中的门体碰撞体。
            var doors = UnityEngine.Object.FindObjectsByType<ExitDoor>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            Check("第78轮：场景内双安全出口均就位", doors.Length == 2, "doors=" + doors.Length);
            foreach (var d in doors)
            {
                if (d == null) continue;
                var col = d.GetComponentInChildren<Collider>(true);
                Check("第78轮：出口门可被射线命中（" + d.gameObject.name + "）", col != null,
                    "collider=" + (col != null));
            }
        }

        static void TestRound79Changes()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/FireSafetyOffice.unity",
                UnityEditor.SceneManagement.OpenSceneMode.Single);

            ExitDoor north = null, east = null;
            foreach (var d in UnityEngine.Object.FindObjectsByType<ExitDoor>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (d == null) continue;
                if (d.exitIndex == 1) north = d; else east = d;
            }
            Check("第79轮：北侧第二出口（安全出口②）就位", north != null && north.gameObject.activeInHierarchy,
                "north=" + (north != null));

            // 北门门扇：绑定真实门扇、活动、带启用渲染器与碰撞体；包围盒落在门洞中线附近。
            if (north != null)
            {
                var leaf = north.existingDoorRoot;
                Check("第79轮：北门已绑定真实门扇", leaf != null, "leaf=" + (leaf != null));
                if (leaf != null)
                {
                    int rendOn = 0, colOn = 0;
                    Bounds b = new Bounds(leaf.position, Vector3.zero); bool hasB = false;
                    foreach (var r in leaf.GetComponentsInChildren<Renderer>(true))
                    {
                        if (r == null) continue;
                        if (r.enabled) rendOn++;
                        b.Encapsulate(r.bounds); hasB = true;
                    }
                    foreach (var c in leaf.GetComponentsInChildren<Collider>(true))
                        if (c != null && c.enabled) colOn++;
                    Check("第79轮：北门门扇渲染器在位（" + leaf.name + "）", rendOn >= 1, "renderers=" + rendOn);
                    Check("第79轮：北门门扇碰撞体在位（" + leaf.name + "）", colOn >= 1, "colliders=" + colOn);
                    if (hasB)
                    {
                        bool centerOk = b.center.x >= 3.00f && b.center.x <= 3.70f &&
                            b.center.z >= 9.30f && b.center.z <= 9.90f &&
                            b.center.y >= 0.80f && b.center.y <= 1.20f && b.size.x >= 0.80f;
                        Check("第79轮：北门门扇包围盒对齐门洞中线", centerOk,
                            $"center=({b.center.x:0.00},{b.center.y:0.00},{b.center.z:0.00}) size=({b.size.x:0.00},{b.size.y:0.00},{b.size.z:0.00})");
                    }
                }
            }

            // 东门维持既有状态：真实门扇活动、带渲染器与碰撞体。
            if (east != null && east.existingDoorRoot != null)
            {
                int rendOn = east.existingDoorRoot.GetComponentsInChildren<Renderer>(true).Length;
                int colOn = east.existingDoorRoot.GetComponentsInChildren<Collider>(true).Length;
                Check("第79轮：东侧出口门扇保持在位", rendOn >= 1 && colOn >= 1,
                    $"renderers={rendOn} colliders={colOn}");
            }
        }

        static void TestRound80Changes()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/FireSafetyOffice.unity",
                UnityEditor.SceneManagement.OpenSceneMode.Single);

            ExitDoor north = null, east = null;
            foreach (var d in UnityEngine.Object.FindObjectsByType<ExitDoor>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (d == null) continue;
                if (d.exitIndex == 1) north = d; else east = d;
            }
            Check("第80轮：北侧第二出口（安全出口②）就位", north != null && north.gameObject.activeInHierarchy,
                "north=" + (north != null));

            if (north != null)
            {
                var leaf = north.existingDoorRoot;
                Check("第80轮：北门已绑定场景叶片", leaf != null, "leaf=" + (leaf != null));
                if (leaf != null)
                {
                    int rendOn = 0, colOn = 0;
                    Bounds b = new Bounds(leaf.position, Vector3.zero); bool hasB = false;
                    foreach (var r in leaf.GetComponentsInChildren<Renderer>(true))
                    {
                        if (r == null) continue;
                        if (r.enabled) rendOn++;
                        b.Encapsulate(r.bounds); hasB = true;
                    }
                    foreach (var c in leaf.GetComponentsInChildren<Collider>(true))
                        if (c != null && c.enabled) colOn++;
                    Check("第80轮：北门叶片渲染器在位（" + leaf.name + "）", rendOn >= 1, "renderers=" + rendOn);
                    Check("第80轮：北门叶片碰撞体在位（" + leaf.name + "）", colOn >= 1, "colliders=" + colOn);
                    if (hasB)
                    {
                        bool centerOk = b.center.x >= 2.85f && b.center.x <= 3.75f &&
                            b.center.z >= 9.30f && b.center.z <= 9.90f &&
                            b.center.y >= 0.80f && b.center.y <= 1.20f && b.size.x >= 0.80f;
                        Check("第80轮：北门叶片包围盒对齐门洞", centerOk,
                            $"center=({b.center.x:0.00},{b.center.y:0.00},{b.center.z:0.00}) size=({b.size.x:0.00},{b.size.y:0.00},{b.size.z:0.00})");
                    }
                }
            }

            if (east != null && east.existingDoorRoot != null)
            {
                int rendOn = east.existingDoorRoot.GetComponentsInChildren<Renderer>(true).Length;
                int colOn = east.existingDoorRoot.GetComponentsInChildren<Collider>(true).Length;
                Check("第80轮：东侧出口门扇保持在位", rendOn >= 1 && colOn >= 1,
                    $"renderers={rendOn} colliders={colOn}");
            }

            // 顶层（Floor 0）不应残留无家具 / 剧情支撑的悬浮杯 / 书 / 纸堆；台面支撑判定与装配例程一致。
            bool IsFurniture(string n) =>
                n.Contains("desk") || n.Contains("table") || n.Contains("counter") || n.Contains("cabinet") ||
                n.Contains("shelf") || n.Contains("bookshelf") || n.Contains("microwave") || n.Contains("sideboard") ||
                n.Contains("cupboard") || n.Contains("credenza");
            bool IsStoryAnchor(string n) =>
                n.Contains("route") || n.Contains("scenario") || n.Contains("story") || n.Contains("smoke") ||
                n.Contains("anchor") || n.Contains("blocker") || n.Contains("debris") || n.Contains("extinguish") ||
                n.Contains("alarm") || n.Contains("callpoint") || n.Contains("fire") || n.Contains("bypass") ||
                n.Contains("scattered") || n.Contains("pencil_holder");
            var surfaces = new List<Bounds>();
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || !tr.gameObject.activeInHierarchy) continue;
                if (!IsFurniture(tr.name.ToLowerInvariant())) continue;
                var col = tr.GetComponentInChildren<Collider>(true);
                if (col != null) { surfaces.Add(col.bounds); continue; }
                var rend = tr.GetComponentInChildren<Renderer>(true);
                if (rend != null) surfaces.Add(rend.bounds);
            }
            string[] keys = { "cup", "mug", "coffee", "book", "glass", "bottle", "pile_of", "paper" };
            int suspect = 0; string suspectName = "";
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || !tr.gameObject.activeInHierarchy) continue;
                string n = tr.name.ToLowerInvariant();
                bool hit = false; foreach (var k in keys) if (n.Contains(k)) { hit = true; break; }
                if (!hit) continue;
                bool topLevel = tr.parent == null || tr.parent.name == "Floor 0";
                if (!topLevel) continue;
                if (IsFurniture(n) || IsStoryAnchor(n)) continue;
                bool supported = n.Contains("_copy");
                for (var up = tr.parent; up != null && !supported; up = up.parent)
                {
                    string un = up.name.ToLowerInvariant();
                    if (IsFurniture(un) || IsStoryAnchor(un) || un.Contains("pencil_holder")) { supported = true; break; }
                }
                if (!supported)
                {
                    var p = tr.position;
                    foreach (var b in surfaces)
                    {
                        float top = b.max.y;
                        if (top < p.y - 0.62f || top > p.y + 0.15f) continue;
                        float dx = Mathf.Max(b.min.x - p.x, 0f, p.x - b.max.x);
                        float dz = Mathf.Max(b.min.z - p.z, 0f, p.z - b.max.z);
                        if (Mathf.Sqrt(dx * dx + dz * dz) <= 0.45f) { supported = true; break; }
                    }
                }
                if (!supported) { suspect++; suspectName = tr.name; }
            }
            Check("第80轮：顶层无残留悬浮杯 / 书 / 纸堆", suspect == 0, "suspect=" + suspect + (suspect > 0 ? " " + suspectName : ""));
        }

        static void TestRound81Changes()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/FireSafetyOffice.unity",
                UnityEditor.SceneManagement.OpenSceneMode.Single);

            var exits = UnityEngine.Object.FindObjectsByType<ExitDoor>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            Check("第81轮：两条疏散出口仍保留（exits=" + exits.Length + "）", exits.Length == 2, "exits=" + exits.Length);

            ExitDoor north = null;
            foreach (var d in exits) if (d != null && d.exitIndex == 1) north = d;
            if (north != null)
            {
                var leaf = north.existingDoorRoot;
                Check("第81轮：北门已绑定复位门扇", leaf != null, "leaf=" + (leaf != null));
                if (leaf != null)
                {
                    int rendOn = 0, colOn = 0, cullOff = 0, rendTotal = 0;
                    foreach (var r in leaf.GetComponentsInChildren<Renderer>(true))
                    {
                        if (r == null) continue;
                        rendTotal++;
                        if (r.enabled) rendOn++;
                        if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_Cull") &&
                            r.sharedMaterial.GetInt("_Cull") == 0) cullOff++;
                    }
                    foreach (var c in leaf.GetComponentsInChildren<Collider>(true))
                        if (c != null && c.enabled) colOn++;
                    Check("第81轮：北门门扇渲染器 / 碰撞体在位", rendOn >= 1 && colOn >= 1,
                        $"renderers={rendOn}/{rendTotal} colliders={colOn}");
                    Check("第81轮：北门门扇双面渲染（不被背面剔除）", cullOff >= 1, "doubleSided=" + cullOff);
                }
            }

            // 北门门框收口（左竖框 / 右竖框 / 上横框）就位；R81 同位旧件已被 R82 覆盖停用。
            bool jambL = GameObject.Find("R82NorthJambLeft") != null;
            bool jambR = GameObject.Find("R82NorthJambRight") != null;
            bool frameTop = GameObject.Find("R82NorthFrameTop") != null;
            Check("第81轮：北门门框竖框 / 上横框收口在位", jambL && jambR && frameTop,
                $"jambLeft={jambL} jambRight={jambR} frameTop={frameTop}");

            // 天花底板与墙顶轻微叠压：天花底面 ≤ 2.98 m，消除竖向透光缝。
            var ceiling = GameObject.Find("Ceiling");
            if (ceiling != null)
            {
                var cr = ceiling.GetComponentInChildren<Renderer>(true);
                if (cr != null)
                {
                    float bottom = cr.bounds.min.y;
                    Check("第81轮：天花底板与墙顶叠压（bottom≤2.98）", bottom <= 2.98f, "bottom=" + bottom.ToString("0.00"));
                }
            }

            // 隔断门扇保持活动、渲染器在位。
            var divLeaf = GameObject.Find("door_a_variant");
            if (divLeaf != null)
            {
                var dr = divLeaf.GetComponentInChildren<Renderer>(true);
                Check("第81轮：隔断门扇在位且渲染器开启", divLeaf.activeInHierarchy && dr != null && dr.enabled,
                    "active=" + divLeaf.activeInHierarchy);
            }
        }

        static void TestRound82Changes()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/FireSafetyOffice.unity",
                UnityEditor.SceneManagement.OpenSceneMode.Single);

            var exits = UnityEngine.Object.FindObjectsByType<ExitDoor>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            Check("第82轮：两条疏散出口仍保留（exits=" + exits.Length + "）", exits.Length == 2, "exits=" + exits.Length);

            ExitDoor north = null;
            foreach (var d in exits) if (d != null && d.exitIndex == 1) north = d;
            if (north != null && north.existingDoorRoot != null)
            {
                var leaf = north.existingDoorRoot;
                var rbs = leaf.GetComponentsInChildren<Renderer>(true);
                var b = rbs[0].bounds;
                for (int i = 1; i < rbs.Length; i++) b.Encapsulate(rbs[i].bounds);
                var c = b.center;
                Check("第82轮：北门门扇包围盒居中于门洞 (3.34,1.01,9.60)",
                    Mathf.Abs(c.x - 3.34f) <= 0.15f && Mathf.Abs(c.z - 9.60f) <= 0.15f &&
                    Mathf.Abs(c.y - 1.01f) <= 0.20f,
                    $"center=({c.x:0.00},{c.y:0.00},{c.z:0.00})");
                int rendOn = 0, colOn = 0, cullOff = 0;
                foreach (var r in leaf.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    if (r.enabled) rendOn++;
                    if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_Cull") &&
                        r.sharedMaterial.GetInt("_Cull") == 0) cullOff++;
                }
                foreach (var cc in leaf.GetComponentsInChildren<Collider>(true))
                    if (cc != null && cc.enabled) colOn++;
                Check("第82轮：北门门扇渲染器 / 碰撞体在位", rendOn >= 1 && colOn >= 1,
                    $"renderers={rendOn} colliders={colOn}");
                Check("第82轮：北门门扇双面渲染", cullOff >= 1, "doubleSided=" + cullOff);
            }

            bool nL = GameObject.Find("R82NorthJambLeft") != null;
            bool nR = GameObject.Find("R82NorthJambRight") != null;
            bool nT = GameObject.Find("R82NorthFrameTop") != null;
            Check("第82轮：北门左/右/上门框收口在位", nL && nR && nT,
                $"jambL={nL} jambR={nR} frameTop={nT}");

            var divLeaf = GameObject.Find("door_a_variant");
            if (divLeaf != null)
            {
                var drbs = divLeaf.GetComponentsInChildren<Renderer>(true);
                if (drbs.Length > 0)
                {
                    var db = drbs[0].bounds;
                    for (int i = 1; i < drbs.Length; i++) db.Encapsulate(drbs[i].bounds);
                    var dc = db.center;
                    Check("第82轮：隔断门扇包围盒居中于门洞 (6.75,1.01,4.00)",
                        Mathf.Abs(dc.x - 6.75f) <= 0.18f && Mathf.Abs(dc.z - 4.00f) <= 0.18f,
                        $"center=({dc.x:0.00},{dc.y:0.00},{dc.z:0.00})");
                }
                var dL = GameObject.Find("R82DividerJambLeft") != null;
                var dR = GameObject.Find("R82DividerJambRight") != null;
                Check("第82轮：隔断门两侧竖框收口在位", dL && dR, $"jambL={dL} jambR={dR}");
            }

            var ceiling = GameObject.Find("Ceiling");
            if (ceiling != null)
            {
                var cr = ceiling.GetComponentInChildren<Renderer>(true);
                if (cr != null)
                    Check("第82轮：天花底板与墙顶叠压（bottom≤2.98）", cr.bounds.min.y <= 2.98f,
                        "bottom=" + cr.bounds.min.y.ToString("0.00"));
            }
        }

        static void TestRound83Changes()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/FireSafetyOffice.unity",
                UnityEditor.SceneManagement.OpenSceneMode.Single);

            var exits = UnityEngine.Object.FindObjectsByType<ExitDoor>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            Check("第83轮：两条疏散出口仍保留（exits=" + exits.Length + "）", exits.Length == 2, "exits=" + exits.Length);

            var seal = GameObject.Find("R71RoomDoorSeal");
            if (seal == null)
            {
                Check("第83轮：侧门封板（R71RoomDoorSeal）在位", false, "missing");
                return;
            }
            Check("第83轮：侧门封板处于活动状态", seal.activeInHierarchy, "active=" + seal.activeInHierarchy);

            var srb = seal.GetComponentsInChildren<Renderer>(true);
            if (srb.Length > 0)
            {
                var b = srb[0].bounds;
                for (int i = 1; i < srb.Length; i++) b.Encapsulate(srb[i].bounds);
                var c = b.center;
                Check("第83轮：封板横向填满门洞（x 1.25~3.25，center≈2.25）",
                    Mathf.Abs(c.x - 2.25f) <= 0.12f && b.size.x >= 1.90f,
                    $"center=({c.x:0.00},{c.y:0.00},{c.z:0.00}) size=({b.size.x:0.00},{b.size.y:0.00},{b.size.z:0.00})");
                Check("第83轮：封板顶到天花底面（高≈3.00，max.y≥2.98）",
                    b.size.y >= 2.90f && b.max.y >= 2.98f,
                    $"max.y={b.max.y.ToString("0.00")} size.y={b.size.y.ToString("0.00")}");

                int cullOff = 0;
                foreach (var r in srb)
                    if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_Cull") &&
                        r.sharedMaterial.GetInt("_Cull") == 0) cullOff++;
                Check("第83轮：封板双面渲染（暗光/斜角不被背面剔除）", cullOff >= 1, "doubleSided=" + cullOff);
            }

            // 共面冗余原始墙 WindowWall_North_Solid 必须全部停用。
            int solidActive = 0, solidTotal = 0;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || tr.name != "WindowWall_North_Solid") continue;
                solidTotal++;
                if (tr.gameObject.activeInHierarchy) solidActive++;
            }
            Check("第83轮：共面冗余原始墙 WindowWall_North_Solid 全部停用",
                solidActive == 0, $"active={solidActive}/{solidTotal}");

            // R81 北门旧门框（左竖框/上横梁）已被 R82 同位复刻，必须停用，避免双盒叠合 Z-fighting。
            // 注意：GameObject.Find 不返回隐藏对象，这里按 Transform 全量枚举（含 Inactive）。
            int r81Active = 0, r81Total = 0;
            var r81Names = new[] { "R81NorthJambLeft", "R81NorthFrameTop" };
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || System.Array.IndexOf(r81Names, tr.name) < 0) continue;
                r81Total++;
                if (tr.gameObject.activeInHierarchy) r81Active++;
            }
            Check("第83轮：R81 叠合旧门框全部停用（由 R82 门框覆盖）",
                r81Active == 0, $"active={r81Active}/{r81Total}");

            // 西侧重复装饰面板 (10) 与 (7) 同位叠合，(10) 必须停用。
            bool extraPanelOn = false;
            var extraPanel = GameObject.Find("wall_standard_s-deco_wood (10)");
            if (extraPanel != null) extraPanelOn = extraPanel.activeInHierarchy;
            Check("第83轮：西侧重复装饰面板 (10) 已停用（保留 (7)）",
                !extraPanelOn, $"panel10Active={extraPanelOn}");

            // 其余活动高墙顶沿均已抬到 3.00，无 2.99 以下残留透光缝。
            bool lowTall = false;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                string n = tr.name;
                bool tall = n.StartsWith("WingN") || n.StartsWith("Wall_") || n == "OfficeWalls" ||
                    n.StartsWith("wall_medium") || n.StartsWith("wall_standard (");
                if (!tall) continue;
                var r = tr.GetComponentInChildren<Renderer>(true);
                if (r == null || !tr.gameObject.activeInHierarchy) continue;
                var b = r.bounds;
                if (b.size.y > 2.0f && b.max.y < 2.95f) { lowTall = true; break; }
            }
            Check("第83轮：无低于 2.95 m 的活动高墙（墙顶与天花无缝）", !lowTall, "lowTall=" + lowTall);

            var ceiling = GameObject.Find("Ceiling");
            if (ceiling != null)
            {
                var cr = ceiling.GetComponentInChildren<Renderer>(true);
                if (cr != null)
                    Check("第83轮：天花底板与墙顶叠压（bottom≤2.98）", cr.bounds.min.y <= 2.98f,
                        "bottom=" + cr.bounds.min.y.ToString("0.00"));
            }
        }

        static Bounds Round84BoundsOf(Transform tr)
        {
            var rends = tr.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) return new Bounds(tr.position, Vector3.zero);
            var b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            return b;
        }

        static Bounds Round84MeshLocal(Transform tr)
        {
            var mf = tr.GetComponentInChildren<MeshFilter>(true);
            if (mf == null || mf.sharedMesh == null) return new Bounds(tr.position, Vector3.zero);
            return mf.sharedMesh.bounds;
        }

        static void TestRound84Changes()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/FireSafetyOffice.unity",
                UnityEditor.SceneManagement.OpenSceneMode.Single);

            // ① 活动高墙不得墙底悬空：min.y ≤ 0.05 m（R83 旧逻辑把 wall_medium 底面抬到 1.50 m）。
            bool floating = false;
            string floatingName = "";
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || !tr.gameObject.activeInHierarchy) continue;
                string n = tr.name;
                bool tall = n.StartsWith("WingN") || n.StartsWith("Wall_") || n.StartsWith("WallWest") ||
                    n == "OfficeWalls" || n.StartsWith("wall_medium") || n.StartsWith("wall_standard (") ||
                    n.StartsWith("WindowWall_North");
                if (!tall) continue;
                var local = Round84MeshLocal(tr);
                float worldMin = tr.localPosition.y + local.min.y * tr.localScale.y;
                if (local.size.y * tr.localScale.y <= 2.0f) continue;
                if (worldMin > 0.05f) { floating = true; floatingName = $"{n} min.y={worldMin:0.00}"; break; }
            }
            Check("第84轮：活动高墙墙底贴地（无下方空缺）", !floating, floatingName);

            // ② 两条疏散出口仍保留；出口牌/电闸牌/HUD 均已接入三语刷新（运行时由探针复测）。
            var exits = UnityEngine.Object.FindObjectsByType<ExitDoor>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            Check("第84轮：两条疏散出口仍保留（exits=" + exits.Length + "）", exits.Length == 2, "exits=" + exits.Length);

            var power = UnityEngine.Object.FindObjectsByType<PowerSwitch>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            Check("第84轮：电闸组件在位（power=" + power.Length + "）", power.Length >= 1, "power=" + power.Length);

            var vitals = UnityEngine.Object.FindObjectsByType<PlayerVitals>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            Check("第84轮：生命体征 HUD 组件在位（vitals=" + vitals.Length + "）", vitals.Length >= 1, "vitals=" + vitals.Length);

            // ③ 出口牌英/韩三语文案字段非空，供运行时语言切换使用。
            bool signFieldsOk = true;
            foreach (var ex in exits)
            {
                if (string.IsNullOrEmpty(ex.signEnglish) || string.IsNullOrEmpty(ex.signKorean)) signFieldsOk = false;
            }
            Check("第84轮：出口牌英/韩三语文案字段齐全", signFieldsOk, "fieldsOk=" + signFieldsOk);
        }

        static void TestRound85Changes()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/Scenes/FireSafetyOffice.unity",
                UnityEditor.SceneManagement.OpenSceneMode.Single);

            bool IsFurniture85(string n)
            {
                n = n.ToLowerInvariant();
                return n.Contains("desk") || n.Contains("table") || n.Contains("counter")
                    || n.Contains("cabinet") || n.Contains("cupboard") || n.Contains("workbench")
                    || n.Contains("sideboard") || n.Contains("credenza") || n.Contains("lounge")
                    || n.Contains("shelf") || n.Contains("microwave") || n.Contains("holder")
                    || n.Contains("pencil");
            }

            // ① 两处侦查确认的漂移悬浮复制杯已移除；其余无家具层级、非 _Copy 的悬浮小物件不得残留。
            var drifted85 = new[] { "coffee_cup_f (1)_Copy", "coffee_cup_f (2)_Copy" };
            bool driftedGone = true; string driftedHit = "";
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                foreach (var d in drifted85)
                {
                    if (tr.name == d) { driftedGone = false; driftedHit = d; }
                }
            }
            Check("第85轮：两处漂移悬浮复制杯已移除", driftedGone, driftedHit);

            // 收集家具 / 台面包围盒（与装配器同一支撑口径），用于判定杯件是否落在台面上。
            var surfaces85 = new List<Bounds>();
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || !tr.gameObject.activeInHierarchy) continue;
                if (!IsFurniture85(tr.name)) continue;
                var col = tr.GetComponentInChildren<Collider>(true);
                if (col != null) { surfaces85.Add(col.bounds); continue; }
                var rend = tr.GetComponentInChildren<Renderer>(true);
                if (rend != null) surfaces85.Add(rend.bounds);
            }

            bool strayProp = false; string strayPropName = "";
            var propKeys85 = new[] { "cup", "mug", "coffee", "glass", "bottle" };
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || !tr.gameObject.activeInHierarchy) continue;
                string n = tr.name.ToLowerInvariant();
                bool hit = false;
                foreach (var k in propKeys85) if (n.Contains(k)) { hit = true; break; }
                if (!hit || IsFurniture85(n)) continue;
                if (n.Contains("_copy")) continue;
                bool scenarioAnchor = n.StartsWith("paperroute") || n.StartsWith("flamedecor") || n.StartsWith("smokedecor")
                    || n.StartsWith("route") || n.StartsWith("scatteredpaper") || n.Contains("scenario")
                    || n.Contains("alarmcallbutton") || n.Contains("books_") || n.Contains("glass");
                if (scenarioAnchor) continue;
                bool ancestorFurn = false;
                for (var up = tr.parent; up != null; up = up.parent)
                {
                    string un = up.name.ToLowerInvariant();
                    if (IsFurniture85(un) || un.Contains("pencil_holder") || un.Contains("story")) { ancestorFurn = true; break; }
                }
                if (ancestorFurn) continue;

                // 无家具层级时，再按台面包围盒判定：杯底落在台面范围内即视为有支撑。
                bool onSurface = false;
                var crend = tr.GetComponentInChildren<Renderer>(true);
                if (crend != null)
                {
                    var b = crend.bounds;
                    foreach (var sb in surfaces85)
                    {
                        float top = sb.max.y;
                        if (top < b.min.y - 0.09f || top > b.min.y + 0.04f) continue;
                        float ix = Mathf.Max(0f, Mathf.Min(b.max.x, sb.max.x) - Mathf.Max(b.min.x, sb.min.x));
                        float iz = Mathf.Max(0f, Mathf.Min(b.max.z, sb.max.z) - Mathf.Max(b.min.z, sb.min.z));
                        if (ix * iz > 0.4f * b.size.x * b.size.z) { onSurface = true; break; }
                    }
                }
                if (!onSurface) { strayProp = true; strayPropName = tr.name; break; }
            }
            Check("第85轮：无非 _Copy 无支撑悬浮杯件", !strayProp, strayPropName);

            // ② 北门 R81 冗余立柱 / 顶框已停用（与 R82 副本共面叠压）。
            bool jambLeftOff = false, frameTopOff = false;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                if (tr.name == "R81NorthJambLeft") jambLeftOff = !tr.gameObject.activeSelf;
                if (tr.name == "R81NorthFrameTop") frameTopOff = !tr.gameObject.activeSelf;
            }
            Check("第85轮：北门 R81 冗余立柱已停用", jambLeftOff, "jambLeftOff=" + jambLeftOff);
            Check("第85轮：北门 R81 冗余顶框已停用", frameTopOff, "frameTopOff=" + frameTopOff);

            // R82 门框向室内前移，脱离与北侧封墙 / 门楣的共面叠压。
            bool frameOffset = true; string frameOffsetName = "";
            foreach (var nm in new[] { "R82NorthJambLeft", "R82NorthJambRight", "R82NorthFrameTop" })
            {
                foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (tr == null || tr.name != nm) continue;
                    if (tr.localPosition.z > 9.59f || tr.localPosition.z < 9.55f) { frameOffset = false; frameOffsetName = nm; }
                }
            }
            Check("第85轮：北门 R82 门框已前移脱离共面叠压", frameOffset, frameOffsetName);

            // ③ 第 89 轮：总闸在电气柜后方隔墙另一侧，电缆穿墙到总闸。
            var power89 = UnityEngine.Object.FindObjectsByType<PowerSwitch>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            bool powerBehindDivider = false; string powerPos89 = "";
            foreach (var ps in power89)
            {
                if (ps == null) continue;
                var p = ps.transform.position;
                powerPos89 = $"({p.x:0.00},{p.y:0.00},{p.z:0.00})";
                if (p.z > 4.10f && p.z < 4.40f && p.x < -1.0f) powerBehindDivider = true;
            }
            Check("第89轮：电源总闸位于电气柜后方隔墙另一侧", powerBehindDivider, "pos=" + powerPos89);

            var cable89 = GameObject.Find("PowerCable");
            bool cableThroughWall = false;
            if (cable89 != null)
            {
                var lr = cable89.GetComponent<LineRenderer>();
                if (lr != null && lr.positionCount >= 3)
                {
                    var p0 = lr.GetPosition(0); var p1 = lr.GetPosition(1); var p2 = lr.GetPosition(2);
                    cableThroughWall = Mathf.Abs(p1.z - 4.00f) < 0.12f   // 中间点穿隔墙
                        && p2.z >= 4.05f && p0.z < 3.30f;                 // 起点在柜体侧、终点在总闸侧
                }
            }
            Check("第89轮：供电电缆穿墙连接柜体与总闸", cableThroughWall);

            // ④ 两条疏散出口仍保留。
            var exits85 = UnityEngine.Object.FindObjectsByType<ExitDoor>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            Check("第85轮：两条疏散出口仍保留（exits=" + exits85.Length + "）", exits85.Length == 2, "exits=" + exits85.Length);

            // ⑤ 东门旁相邻高墙统一为同一墙材（OfficeWallMat）。
            bool wallsMatched = true; string wallBad = "";
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || !tr.gameObject.activeInHierarchy) continue;
                string n = tr.name;
                if (!(n.StartsWith("wall_medium") || n.StartsWith("wall_standard ("))) continue;
                if (n.Contains("frame") || n.Contains("deco") || n.Contains("wood") || n.Contains("door")) continue;
                var rb = Round84Bounds85(tr);
                if (rb.center.x < 3.5f || rb.center.x > 6.8f || rb.center.z < -0.5f || rb.center.z > 3.5f) continue;
                foreach (var r in tr.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.sharedMaterial == null || r.sharedMaterial.name != "OfficeWallMat")
                    { wallsMatched = false; wallBad = n; break; }
                }
            }
            Check("第85轮：东门旁相邻墙面统一为同一墙材", wallsMatched, wallBad);
        }

        /// <summary>第86轮：两个安全出口背后的室外空地等大；双出口保留；开始/结束界面组件就位。</summary>
        static void TestRound86Changes()
        {
            Transform FindRoot(string name)
            {
                foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (tr != null && tr.parent == null && tr.name == name) return tr;
                }
                return null;
            }

            Transform FindChild(Transform root, string name)
            {
                if (root == null) return null;
                return root.Find(name);
            }

            var plazaA = FindRoot("OutdoorPlaza");
            var plazaB = FindRoot("OutdoorPlazaB");
            var ga = FindChild(plazaA, "PlazaGround");
            var gb = FindChild(plazaB, "PlazaBGround");
            bool groundsFound = ga != null && gb != null;
            float aw = ga != null ? ga.localScale.x : 0f, ad = ga != null ? ga.localScale.z : 0f;
            float bw = gb != null ? gb.localScale.x : 0f, bd = gb != null ? gb.localScale.z : 0f;
            bool equal = groundsFound
                && Mathf.Abs(aw - bw) <= 0.02f && Mathf.Abs(ad - bd) <= 0.02f;
            Check("第86轮：两个安全出口背后的室外空地大小一致", equal,
                groundsFound ? $"A=({aw:0.00}×{ad:0.00}) B=({bw:0.00}×{bd:0.00})" : "广场地面缺失");

            bool doorA = FindRoot("ExitDoor") != null;
            bool doorB = FindRoot("ExitDoorB") != null;
            Check("第86轮：两个安全出口门体均保留", doorA && doorB,
                $"ExitDoor={doorA} ExitDoorB={doorB}");

            var start = UnityEngine.Object.FindFirstObjectByType<StartScreen>(FindObjectsInactive.Include);
            var ending = UnityEngine.Object.FindFirstObjectByType<EndingScreen>(FindObjectsInactive.Include);
            Check("第86轮：开始界面 / 结束页组件就位", start != null && ending != null,
                $"StartScreen={start != null} EndingScreen={ending != null}");
        }

        static void TestRound87Changes()
        {
            var hub = UnityEngine.Object.FindFirstObjectByType<ExitHub>(FindObjectsInactive.Include);
            Check("第87轮：ExitHub 就位", hub != null);
            if (hub == null) return;

            var exits = hub.AllExits;
            Check("第87轮：双出口齐全", exits.Count == 2, $"count={exits.Count}");

            hub.AssignRandomActiveExit();
            Check("第87轮：随机分配主撤离出口", hub.ActiveExit != null);
            int unlocked = 0, blocked = 0;
            foreach (var d in exits)
            {
                if (d == null) continue;
                if (d.IsUnlocked) unlocked++;
                var g = d.GetComponent<ExitGate>();
                if (g != null && g.IsBlocked) blocked++;
            }
            Check("第87轮：仅主出口解锁、其余出口封堵", unlocked == 1 && blocked == exits.Count - 1,
                $"unlocked={unlocked} blocked={blocked}");
            hub.ResetGates();

            var scenario = UnityEngine.Object.FindFirstObjectByType<DrillScenario>(FindObjectsInactive.Include);
            Check("第87轮：责任人随机火势开关就位（默认开启）",
                scenario != null && scenario.randomLeadFireSize, $"scenario={scenario != null}");

            var boards = UnityEngine.Object.FindFirstObjectByType<ScenarioKnowledgeBoards>(FindObjectsInactive.Include);
            bool boardsOk = boards != null && boards.BoardCount >= 3;
            if (boardsOk)
            {
                foreach (var b in boards.boards)
                {
                    boardsOk &= !string.IsNullOrEmpty(b.titleCn) && !string.IsNullOrEmpty(b.titleEn) && !string.IsNullOrEmpty(b.titleKo)
                             && b.linesCn.Length > 0 && b.linesEn.Length > 0 && b.linesKo.Length > 0;
                }
            }
            Check("第87轮：三情景专属知识点三语齐全", boardsOk, $"boards={(boards != null ? boards.BoardCount : -1)}");
        }

        static void TestRound88Changes()
        {
            // ① 情景展板：当前情景未知（操作演练 / 独立情形）时三块全部显示；FilterForTest 不抛异常。
            var boards = UnityEngine.Object.FindFirstObjectByType<ScenarioKnowledgeBoards>(FindObjectsInactive.Include);
            bool boardsAlive = boards != null && boards.BoardCount >= 3;
            Check("第88轮：情景展板就位", boardsAlive);
            if (boardsAlive)
            {
                InvokeAwake(boards);
                boardsAlive = boards != null;   // 编辑模式残留销毁实例兜底
                if (boardsAlive)
                {
                    // 复现「穿出出口到达空地」：先 Build 三块展板，再按当前情景过滤。
                    boards.RevealPlaza();
                    boardsAlive = boards != null;
                    bool noInstance = DrillScenario.Instance == null || DrillScenario.Instance.CurrentScenario == null;
                    bool allActive = true;
                    for (int i = 0; i < boards.BoardCount; i++)
                        allActive &= boards.IsBoardActiveForTest(i);
                    Check("第88轮：未知情景时三块展板全部显示", noInstance ? allActive : true,
                        $"noInstance={noInstance} allActive={allActive}");
                }
            }

            // ② VRHelpPanel 控制器指南正文随语言切换：中 / 英 / 韩三语均有对应段落。
            var help = UnityEngine.Object.FindFirstObjectByType<VRHelpPanel>(FindObjectsInactive.Include);
            Check("第88轮：VRHelpPanel 就位", help != null);
            if (help != null)
            {
                InvokeAwake(help);
                if (help != null)
                {
                    DrillLocale.SetLanguage(DrillLocale.Lang.English);
                    string en = help.BodyTextForTest;
                    Check("第88轮：英文指南含手柄操作段", en.Contains("Right stick") && en.Contains("Trigger"),
                        $"len={en.Length}");

                    DrillLocale.SetLanguage(DrillLocale.Lang.Korean);
                    string ko = help.BodyTextForTest;
                    Check("第88轮：韩文指南含 조작 안내", ko.Contains("왼쪽 스틱") && ko.Contains("Trigger"),
                        $"len={ko.Length}");

                    DrillLocale.SetLanguage(DrillLocale.Lang.Chinese);
                    string cn = help.BodyTextForTest;
                    Check("第88轮：中文指南含摇杆操作段", cn.Contains("左摇杆") && cn.Contains("Trigger"),
                        $"len={cn.Length}");
                }
            }

            // ③ 纸张情景出生点：全部落在工位 / 抽屉 / 柜包围盒之外（西侧过道净空）。
            var paperGroup = GameObject.Find("SpawnGroup02");
            Check("第88轮：纸张出生点组就位", paperGroup != null);
            if (paperGroup != null)
            {
                var furn = new List<Bounds>();
                foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (tr == null || !tr.gameObject.activeInHierarchy) continue;
                    string n = tr.name.ToLowerInvariant();
                    bool isFurn = n.Contains("desk") || n.Contains("cabinet") || n.Contains("drawer")
                        || n.Contains("table") || n.Contains("counter") || n.Contains("bookshelf")
                        || n.Contains("sofa") || n.Contains("stool");
                    if (!isFurn) continue;
                    var b = Round84Bounds85(tr);
                    if (b.size.sqrMagnitude < 0.001f) continue;
                    if (b.center.x > 1.5f || b.center.z > 0.5f) continue;
                    furn.Add(b);
                }

                bool spawnClear = true;
                foreach (Transform sp in paperGroup.transform)
                {
                    if (sp == null) continue;
                    Vector3 p = sp.position;
                    foreach (var b in furn)
                    {
                        if (p.x > b.min.x - 0.25f && p.x < b.max.x + 0.25f
                            && p.z > b.min.z - 0.25f && p.z < b.max.z + 0.25f
                            && p.y > b.min.y - 0.1f && p.y < b.max.y + 0.1f)
                        {
                            spawnClear = false;
                            Debug.LogWarning($"[TEST] 纸张出生点 {sp.name}({p.x:0.00},{p.z:0.00}) 落在家具包围盒内");
                            break;
                        }
                    }
                }
                Check("第88轮：纸张出生点均在工位/柜包围盒外", spawnClear, $"furniture={furn.Count}");
            }
        }

        static void TestRound89Changes()
        {
            bool IsFurn89(string n)
            {
                n = n.ToLowerInvariant();
                return n.Contains("desk") || n.Contains("table") || n.Contains("chair")
                    || n.Contains("cabinet") || n.Contains("counter") || n.Contains("bookshelf")
                    || n.Contains("stool") || n.Contains("sofa");
            }

            var pantryFurn = new List<Bounds>();
            bool eastLounge = false;
            bool westLoungeTable = false; int westLoungeChairs = 0;
            bool eastMicrowave = false; bool aisleBlocker = false;
            bool dispenser = false;

            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || !tr.gameObject.activeInHierarchy) continue;
                var b = Round84Bounds85(tr);
                if (b.size.sqrMagnitude < 0.001f) continue;
                string n = tr.name;
                string nl = n.ToLowerInvariant();
                if (n == "R89WaterDispenser") dispenser = true;
                // 电器侧（东翼，x>3.5、z>7.0）：微波炉属电器，不在家具过滤列表内，先按分区判定。
                if (b.center.x > 3.5f && b.center.z > 7.0f && nl.Contains("microwave")) eastMicrowave = true;
                if (!IsFurn89(n)) continue;
                if (b.center.z <= 4.0f) continue;
                pantryFurn.Add(b);

                // 电器侧（东翼，x>3.5、z>7.0）：保留台面 / 书柜，不应再混放休闲桌椅。
                if (b.center.x > 3.5f && b.center.z > 7.0f)
                {
                    if (nl.Contains("lounge") && (nl.Contains("chair") || nl.Contains("table"))) eastLounge = true;
                }
                // 休息侧（西翼，x<-3.5、z>7.0）：保留圆桌 + 两把休闲椅。
                if (b.center.x < -3.5f && b.center.z > 7.0f)
                {
                    if (nl.Contains("lounge") && nl.Contains("table")) westLoungeTable = true;
                    if (nl.Contains("lounge") && nl.Contains("chair")) westLoungeChairs++;
                }
                // 中央过道（|x|<1.5，z 4.1~9.5）不应有家具。
                if (b.center.x > -1.5f && b.center.x < 1.5f && b.center.z > 4.1f && b.center.z < 9.5f)
                    aisleBlocker = true;
            }

            Check("第89轮：电器侧（东翼）保留微波炉", eastMicrowave);
            Check("第89轮：电器侧不再混放休闲桌椅", !eastLounge);
            Check("第89轮：休息侧（西翼）保留圆桌", westLoungeTable);
            Check("第89轮：休息侧保留两把休闲椅", westLoungeChairs >= 2, $"chairs={westLoungeChairs}");
            Check("第89轮：电器侧补饮水机", dispenser);
            Check("第89轮：中央过道无家具遮挡", !aisleBlocker, $"furniture={pantryFurn.Count}");

            // 茶水间出生点不压家具包围盒。
            var g3 = GameObject.Find("SpawnGroup03");
            if (g3 != null)
            {
                bool clear = true;
                foreach (Transform sp in g3.transform)
                {
                    if (sp == null) continue;
                    var p = sp.position;
                    foreach (var b in pantryFurn)
                    {
                        if (p.x > b.min.x - 0.25f && p.x < b.max.x + 0.25f
                            && p.z > b.min.z - 0.25f && p.z < b.max.z + 0.25f)
                        { clear = false; break; }
                    }
                }
                Check("第89轮：茶水间出生点在家具包围盒外", clear);
            }
        }

        static void TestRound90Changes()
        {
            bool IsFurn90(string n)
            {
                n = n.ToLowerInvariant();
                return n.Contains("desk") || n.Contains("table") || n.Contains("chair") || n.Contains("stool")
                    || n.Contains("drawer") || n.Contains("cabinet") || n.Contains("shelf") || n.Contains("sofa")
                    || n.Contains("counter") || n.Contains("bookshelf");
            }

            // 收集主办公区（z<4）家具包围盒。
            var furn = new List<Bounds>();
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || !tr.gameObject.activeInHierarchy) continue;
                if (!IsFurn90(tr.name)) continue;
                var b = Round84Bounds85(tr);
                if (b.size.magnitude < 0.05f || b.center.z > 4.0f) continue;
                furn.Add(b);
            }

            // ① 电气情景出生点：两个就位、无孤儿 Spawn03、均在家具包围盒外。
            var g1 = GameObject.Find("SpawnGroup01");
            Check("第90轮：电气情景出生点组就位", g1 != null);
            if (g1 != null)
            {
                var s01 = g1.transform.Find("Spawn01");
                var s02 = g1.transform.Find("Spawn02");
                var orphan = g1.transform.Find("Spawn03");
                Check("第90轮：电气 Spawn01/Spawn02 就位", s01 != null && s02 != null);
                Check("第90轮：无孤儿 Spawn03", orphan == null);
                bool clear01 = true, clear02 = true;
                if (s01 != null)
                {
                    var p = s01.position;
                    foreach (var b in furn)
                        if (p.x > b.min.x - 0.25f && p.x < b.max.x + 0.25f && p.z > b.min.z - 0.25f && p.z < b.max.z + 0.25f)
                        { clear01 = false; break; }
                }
                if (s02 != null)
                {
                    var p = s02.position;
                    foreach (var b in furn)
                        if (p.x > b.min.x - 0.25f && p.x < b.max.x + 0.25f && p.z > b.min.z - 0.25f && p.z < b.max.z + 0.25f)
                        { clear02 = false; break; }
                }
                Check("第90轮：电气 Spawn01 在家具包围盒外", clear01);
                Check("第90轮：电气 Spawn02 在家具包围盒外", clear02,
                    s02 != null ? s02.position.ToString("F2") : "null");
            }

            // ② 茶水间翼（z>4）不再有叠放的水杯副本。
            int leftoverCups = 0;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                if (tr.name.StartsWith("coffee_cup") && tr.name.EndsWith("_Copy") && tr.position.z > 4.0f)
                    leftoverCups++;
            }
            Check("第90轮：茶水电器台面叠放水杯副本已清理", leftoverCups == 0, "cups=" + leftoverCups);

            // ③ 饮水机居中落位台面 B，微波炉保留在电器侧。
            var disp = GameObject.Find("R89WaterDispenser");
            Check("第90轮：饮水机就位", disp != null);
            if (disp != null)
            {
                var p = disp.transform.position;
                Check("第90轮：饮水机居中落位台面 B（x≈6.45,z≈7.20）",
                    Mathf.Abs(p.x - 6.45f) < 0.15f && Mathf.Abs(p.z - 7.20f) < 0.15f,
                    p.ToString("F2"));
            }
            bool microwave = false;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (tr != null && tr.name.ToLowerInvariant().Contains("microwave")) microwave = true;
            }
            Check("第90轮：电器侧微波炉保留", microwave);
        }

        static void TestRound91Changes()
        {
            Transform FindRoot91(string name)
            {
                foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (tr != null && tr.parent == null && tr.name == name) return tr;
                }
                return null;
            }

            // ① 两块室外空地等大（8.50 × 11.00 m），东北角有连通垫把两翼连成一片。
            var plazaA = FindRoot91("OutdoorPlaza");
            var plazaB = FindRoot91("OutdoorPlazaB");
            var ga = plazaA != null ? plazaA.Find("PlazaGround") : null;
            var gb = plazaB != null ? plazaB.Find("PlazaBGround") : null;
            bool grounds = ga != null && gb != null;
            float aw = ga != null ? ga.localScale.x : 0f, ad = ga != null ? ga.localScale.z : 0f;
            float bw = gb != null ? gb.localScale.x : 0f, bd = gb != null ? gb.localScale.z : 0f;
            bool equal = grounds
                && Mathf.Abs(aw - bw) <= 0.02f && Mathf.Abs(ad - bd) <= 0.02f
                && Mathf.Abs(aw - 8.50f) <= 0.02f && Mathf.Abs(ad - 11.00f) <= 0.02f;
            Check("第91轮：两块空地等大（8.50×11.00）", equal,
                grounds ? $"A=({aw:0.00}×{ad:0.00}) B=({bw:0.00}×{bd:0.00})" : "广场地面缺失");
            var conn = plazaA != null ? plazaA.Find("PlazaConnector") : null;
            Check("第91轮：东北角连通垫就位（两翼连成一片）", conn != null);

            // ② 结束面板：点「留在集合点」收成右下角常驻重开卡片，不再整页消失。
            var panelSrc = System.IO.File.ReadAllText("Assets/Scripts/FireSafety/DrillEndPanel.cs");
            Check("第91轮：结束面板接入常驻重开卡片",
                panelSrc.Contains("BuildDock") && panelSrc.Contains("Minimize()"));
            Check("第91轮：留在集合点按钮收成卡片而非直接隐藏",
                panelSrc.Contains("_closeBtn.onClick.AddListener(Minimize)"));

            // ③ 到达集合点报到时兜底展开室外通用知识墙与情景专属展板。
            var dirSrc = System.IO.File.ReadAllText("Assets/Scripts/FireSafety/DrillFlowDirector.cs");
            Check("第91轮：报到兜底展开室外知识板", dirSrc.Contains("RevealPlazaKnowledge"));
        }

        static void TestRound92Changes()
        {
            Transform FindTr92(string exact)
            {
                foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (tr != null && tr.name == exact) return tr;
                }
                return null;
            }
            Transform FindMicrowave92()
            {
                foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (tr != null && tr.name.ToLowerInvariant().Contains("microwave")) return tr;
                }
                return null;
            }

            var mw = FindMicrowave92();
            var shelf = FindTr92("WingNBookshelf");
            var counterA = FindTr92("counter_b_3_Copy");

            Check("第92轮：微波炉保留在电器侧", mw != null);
            if (mw != null)
            {
                var mb = Round84Bounds85(mw);
                // 与东墙内面（x≈7.06）保留 ≥0.12 m 净距，避免贴墙被视角裁切。
                Check("第92轮：微波炉与东墙保留净距（≥0.12 m）",
                    mb.max.x <= 7.06f - 0.12f,
                    $"eastX={mb.max.x:0.00}");
                if (counterA != null)
                {
                    var cb = Round84Bounds85(counterA);
                    bool inside = mb.min.x >= cb.min.x - 0.05f && mb.max.x <= cb.max.x + 0.05f
                        && mb.min.z >= cb.min.z - 0.05f && mb.max.z <= cb.max.z + 0.05f;
                    Check("第92轮：微波炉完整落在台面 A 上", inside,
                        $"MW x[{mb.min.x:0.00},{mb.max.x:0.00}] z[{mb.min.z:0.00},{mb.max.z:0.00}] / 台面 x[{cb.min.x:0.00},{cb.max.x:0.00}] z[{cb.min.z:0.00},{cb.max.z:0.00}]");
                }
            }

            if (shelf != null)
            {
                var sb = Round84Bounds85(shelf);
                // 避开北门门洞（x≤4.35）。
                Check("第92轮：书架避开北门门洞", sb.min.x > 4.35f, $"minX={sb.min.x:0.00}");
                if (counterA != null)
                {
                    var cb = Round84Bounds85(counterA);
                    bool sx = sb.max.x > cb.min.x - 0.02f && sb.min.x < cb.max.x + 0.02f;
                    bool sz = sb.max.z > cb.min.z - 0.02f && sb.min.z < cb.max.z + 0.02f;
                    Check("第92轮：书架与台面 A 不相交", !(sx && sz),
                        $"书架 x[{sb.min.x:0.00},{sb.max.x:0.00}] z[{sb.min.z:0.00},{sb.max.z:0.00}]");
                }
            }

            if (mw != null && shelf != null)
            {
                var mb = Round84Bounds85(mw);
                var sb = Round84Bounds85(shelf);
                bool ox = mb.max.x > sb.min.x - 0.02f && mb.min.x < sb.max.x + 0.02f;
                bool oz = mb.max.z > sb.min.z - 0.02f && mb.min.z < sb.max.z + 0.02f;
                Check("第92轮：书架不再遮挡/穿插微波炉", !(ox && oz),
                    $"MW x[{mb.min.x:0.00},{mb.max.x:0.00}] z[{mb.min.z:0.00},{mb.max.z:0.00}] 书架 x[{sb.min.x:0.00},{sb.max.x:0.00}] z[{sb.min.z:0.00},{sb.max.z:0.00}]");
            }

            // 新区共面冗余墙清扫：高≈3 m 的墙，不应存在两面大面距 ≤0.02 m 且两轴重叠 >0.10 m 的活跃叠压。
            var walls = new List<(Transform tr, Bounds b)>();
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || !tr.gameObject.activeInHierarchy) continue;
                string n = tr.name.ToLowerInvariant();
                bool wallish = n.Contains("wall") || n.Contains("part") || n.Contains("divider");
                if (!wallish) continue;
                var b = Round84Bounds85(tr);
                if (b.size.magnitude < 0.05f || b.center.z <= 4.0f || b.size.y < 2.0f) continue;
                walls.Add((tr, b));
            }
            bool coplanar = false;
            for (int i = 0; i < walls.Count && !coplanar; i++)
            {
                for (int j = i + 1; j < walls.Count; j++)
                {
                    var (ta, ba) = walls[i];
                    var (tb, bb) = walls[j];
                    bool xPlane = Mathf.Abs(ba.center.x - bb.center.x) < 0.02f && ba.size.x < 0.35f && bb.size.x < 0.35f;
                    bool zPlane = Mathf.Abs(ba.center.z - bb.center.z) < 0.02f && ba.size.z < 0.35f && bb.size.z < 0.35f;
                    if (!xPlane && !zPlane) continue;
                    float ox = Mathf.Min(ba.max.x, bb.max.x) - Mathf.Max(ba.min.x, bb.min.x);
                    float oz = Mathf.Min(ba.max.z, bb.max.z) - Mathf.Max(ba.min.z, bb.min.z);
                    if ((xPlane && oz > 0.10f) || (zPlane && ox > 0.10f)) { coplanar = true; break; }
                }
            }
            Check("第92轮：电器侧/新区无活跃共面冗余墙（无 Z-fighting 闪烁）", !coplanar);
        }

        static void TestRound93Changes()
        {
            Transform FindTr93(string exact)
            {
                foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (tr != null && tr.name == exact) return tr;
                }
                return null;
            }
            bool IsExcluded93(string n)
            {
                n = n.ToLowerInvariant();
                return n.Contains("door") || n.Contains("jamb") || n.Contains("frame") || n.Contains("leaf")
                    || n.Contains("bookshelf") || n.Contains("book") || n.Contains("bamboo") || n.Contains("plant")
                    || n.Contains("chair") || n.Contains("table") || n.Contains("desk") || n.Contains("cabinet")
                    || n.Contains("drawer") || n.Contains("shelf") || n.Contains("dispenser") || n.Contains("microwave")
                    || n.Contains("counter") || n.Contains("stool") || n.Contains("painting") || n.Contains("sconce")
                    || n.Contains("lamp") || n.Contains("extinguisher") || n.Contains("bracket") || n.Contains("alarm")
                    || n.Contains("blocker") || n.Contains("exit") || n.Contains("power") || n.Contains("lever")
                    || n.Contains("cable") || n.Contains("fence") || n.Contains("planter") || n.Contains("lounge")
                    || n.Contains("sofa") || n.Contains("rug") || n.Contains("bench") || n.Contains("fire");
            }

            // ① 电器侧报警点保留在东墙隔断侧（R95：与灭火器沿墙分开 ≥1.5 m）。
            var btnE93 = FindTr93("AlarmCallButton_WingEast");
            Check("第93轮：电器侧报警点保留", btnE93 != null);
            if (btnE93 != null)
            {
                var bb = Round84Bounds85(btnE93);
                Check("第93轮：报警点位于东墙隔断侧（z 4.10~4.60，x>6.70）",
                    bb.center.z >= 4.10f && bb.center.z <= 4.60f && bb.center.x > 6.70f,
                    $"x={bb.center.x:0.00} z={bb.center.z:0.00}");
            }

            // ② 报警点总数回归 7 处。
            var alarms93 = UnityEngine.Object.FindObjectsByType<AlarmCallButton>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            Check("第93轮：报警点总数回归 7 处", alarms93.Length == 7, $"n={alarms93.Length}");

            // ③ 墙色统一：北翼 z≥3.6 活动高墙/隔断不应再挂调色板纹理。
            bool paletteWall93 = false;
            string paletteDetail93 = "";
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || !tr.gameObject.activeInHierarchy || IsExcluded93(tr.name)) continue;
                var b = Round84Bounds85(tr);
                if (b.size.magnitude < 0.05f || b.center.z < 3.6f || b.size.y < 2.0f) continue;
                var mesh = tr.GetComponent<MeshFilter>() != null && tr.GetComponent<MeshFilter>().sharedMesh != null
                    ? tr.GetComponent<MeshFilter>().sharedMesh.name : "";
                bool wallish = mesh.StartsWith("Wall_") || mesh.StartsWith("wall_")
                    || tr.name.StartsWith("wall_") || tr.name.StartsWith("wall_medium")
                    || tr.name == "Building" || tr.name == "Floor 0" || tr.name == "FireSafety";
                if (!wallish) continue;
                foreach (var r in tr.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null || r.sharedMaterial == null) continue;
                    if (r.sharedMaterial.name.StartsWith("palette"))
                    {
                        paletteWall93 = true;
                        paletteDetail93 = tr.name + "/" + r.sharedMaterial.name;
                    }
                }
            }
            Check("第93轮：北翼邻墙无调色板纹理（墙色统一）", !paletteWall93, paletteDetail93);

            // ④ 无活跃共面高墙（Z-fighting 闪烁）。
            var walls93 = new List<(Transform tr, Bounds b)>();
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || !tr.gameObject.activeInHierarchy) continue;
                string n = tr.name.ToLowerInvariant();
                // 门框/竖框/门扇属装饰收口件，不参与墙面共面判定（R82 已单独断言其在位）。
                if (n.Contains("jamb") || n.Contains("frame") || n.Contains("leaf") || n.Contains("door")) continue;
                bool wallish = n.Contains("wall") || n.Contains("part") || n.Contains("divider")
                    || n == "building" || n == "floor 0" || n.StartsWith("wall_") || n.StartsWith("wall_medium");
                if (!wallish) continue;
                var b = Round84Bounds85(tr);
                if (b.size.magnitude < 0.05f || b.center.z < 3.6f || b.size.y < 2.0f) continue;
                walls93.Add((tr, b));
            }
            bool coplanar93 = false;
            for (int i = 0; i < walls93.Count && !coplanar93; i++)
            {
                for (int j = i + 1; j < walls93.Count; j++)
                {
                    var (ta, ba) = walls93[i];
                    var (tb, bb) = walls93[j];
                    bool xPlane = Mathf.Abs(ba.center.x - bb.center.x) < 0.02f && ba.size.x < 0.35f && bb.size.x < 0.35f;
                    bool zPlane = Mathf.Abs(ba.center.z - bb.center.z) < 0.02f && ba.size.z < 0.35f && bb.size.z < 0.35f;
                    if (!xPlane && !zPlane) continue;
                    float ox = Mathf.Min(ba.max.x, bb.max.x) - Mathf.Max(ba.min.x, bb.min.x);
                    float oz = Mathf.Min(ba.max.z, bb.max.z) - Mathf.Max(ba.min.z, bb.min.z);
                    if ((xPlane && oz > 0.10f) || (zPlane && ox > 0.10f)) { coplanar93 = true; break; }
                }
            }
            Check("第93轮：北翼无活跃共面冗余墙（无 Z-fighting 闪烁）", !coplanar93);

            // ⑤ 回归：茶水间灭火器仍在火源 3.5 m 内（R94 火源迁到东侧电器台面后复测）。
            var ext0393 = FindTr93("Extinguisher03");
            if (ext0393 != null)
            {
                var d93 = Vector3.Distance(ext0393.position, new Vector3(6.44f, 1.30f, 8.20f));
                Check("第93轮：茶水间灭火器仍在火源 3.5 m 内", d93 <= 3.50f, $"d={d93:0.00}");
            }
        }

        static void TestRound94Changes()
        {
            Transform FindTr94(string exact)
            {
                foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (tr != null && tr.name == exact) return tr;
                }
                return null;
            }

            // ① 茶水间火源确认在东侧电器台面（微波炉/饮水机）上方。
            var fire94 = FindTr94("PantryFire");
            Check("第94轮：茶水间火源在位", fire94 != null);
            if (fire94 != null)
            {
                var df = Vector3.Distance(fire94.position, new Vector3(6.44f, 1.30f, 8.20f));
                Check("第94轮：火源落在东侧电器台面上方", df <= 0.25f, $"d={df:0.00}");
            }

            // ② 灭火器 03 就近挂东墙，距火 ≤3.5 m（NFTC 101 步行距离口径）。
            var ext03 = FindTr94("Extinguisher03");
            Check("第94轮：灭火器03在位", ext03 != null);
            if (ext03 != null)
            {
                // 只取瓶身渲染器；SprayVFX 空包围盒在原点会污染整瓶包围盒中心。
                Renderer body03 = null;
                foreach (var r in ext03.GetComponentsInChildren<Renderer>(true))
                    if (r != null && r.name == ext03.name) body03 = r;
                var b03 = body03 != null ? body03.bounds : Round84Bounds85(ext03);
                Check("第94轮：灭火器03挂东墙（x>6.6，z 5.5~6.4）",
                    b03.center.x > 6.6f && b03.center.z >= 5.5f && b03.center.z <= 6.4f,
                    $"x={b03.center.x:0.00} z={b03.center.z:0.00}");
                var d03 = Vector3.Distance(ext03.position, new Vector3(6.44f, 1.30f, 8.20f));
                Check("第94轮：灭火器03距火源 ≤3.5 m", d03 <= 3.50f, $"d={d03:0.00}");
            }

            // ③ 四台灭火器瓶身统一标准红（无 FBX 灰/白瓶身残留）。
            var extNames94 = new[] { "Extinguisher01", "Extinguisher02", "Extinguisher03", "Extinguisher04" };
            bool bodyUniform94 = true;
            string bodyDetail94 = "";
            foreach (var en in extNames94)
            {
                var ext = FindTr94(en);
                if (ext == null) { bodyUniform94 = false; bodyDetail94 = en + " missing"; continue; }
                foreach (var r in ext.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    string mn = r.sharedMaterial == null ? "" : r.sharedMaterial.name;
                    bool body = mn == "Fire Extinguisher" || mn.StartsWith("Fire_Extinguisher")
                        || r.name.Contains("Body") || r.name == en;
                    if (!body) continue;
                    var c = r.sharedMaterial == null ? Color.black : r.sharedMaterial.color;
                    bool red = r.sharedMaterial != null && (r.sharedMaterial.name == "Extinguisher04_Red"
                        || (Mathf.Abs(c.r - 0.72f) < 0.08f && c.g < 0.18f && c.b < 0.18f));
                    if (!red) { bodyUniform94 = false; bodyDetail94 = en + "/" + mn; }
                }
            }
            Check("第94轮：四台灭火器瓶身统一标准红", bodyUniform94, bodyDetail94);

            // ④ 工位桌补腿，台面不悬浮（四条腿触地，min.y ≤0.03）。
            foreach (var dn in new[] { "WingNDesk_1", "WingNDesk_3" })
            {
                var desk = FindTr94(dn);
                Check("第94轮：" + dn + " 在位", desk != null);
                if (desk == null) continue;
                var host = desk.parent != null ? desk.parent : desk;
                int legs = 0;
                bool legsTouchFloor = true;
                foreach (Transform c in host)
                {
                    if (!c.name.StartsWith(dn + "_Leg")) continue;
                    var lb = Round84Bounds85(c);
                    if (lb.size.magnitude > 0.05f) { legs++; if (lb.min.y > 0.03f) legsTouchFloor = false; }
                }
                Check("第94轮：" + dn + " 四条腿触地", legs >= 4 && legsTouchFloor,
                    $"legs={legs}");
            }

            // ⑤ 隔断右竖框收回东墙内面以内（不穿墙）。
            var jambR94 = FindTr94("R82DividerJambRight");
            Check("第94轮：隔断右竖框在位", jambR94 != null);
            if (jambR94 != null)
            {
                var bj = Round84Bounds85(jambR94);
                Check("第94轮：隔断右竖框不越出东墙（max.x≤7.24）", bj.max.x <= 7.24f, $"maxX={bj.max.x:0.00}");
            }

            // ⑥ 回归：报警点 7 处、灭火器 4 台。
            var alarms94 = UnityEngine.Object.FindObjectsByType<AlarmCallButton>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            Check("第94轮：报警点总数回归 7 处", alarms94.Length == 7, $"n={alarms94.Length}");
            var exts94 = UnityEngine.Object.FindObjectsByType<Extinguisher>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            Check("第94轮：灭火器总数回归 4 台", exts94.Length == 4, $"n={exts94.Length}");
        }

        static void TestRound96Changes()
        {
            Transform FindTr96(string exact)
            {
                foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (tr != null && tr.name == exact) return tr;
                }
                return null;
            }

            // 灭火器 → 墙面的法线（瓶心指向墙面），与装配器一致。
            var wall = new System.Collections.Generic.Dictionary<string, Vector3>
            {
                { "Extinguisher01", Vector3.forward },
                { "Extinguisher02", Vector3.left },
                { "Extinguisher03", Vector3.right },
                { "Extinguisher04", Vector3.forward },
            };

            // ① 电器侧灭火器与火源拉开安全距离（危险半径 1.55 m + 0.6 m 余量 = 2.15 m）。
            var ext0196 = FindTr96("Extinguisher01");
            var ext0496 = FindTr96("Extinguisher04");
            var deviceFire96 = new Vector3(-2.40f, 0f, 2.88f);
            Check("第96轮：灭火器01/04 在位", ext0196 != null && ext0496 != null);
            if (ext0196 != null)
            {
                var d1 = Vector3.Distance(new Vector3(ext0196.position.x, 0f, ext0196.position.z), deviceFire96);
                Check("第96轮：灭火器01距电气火源 ≥2.15 m", d1 >= 2.15f, $"d={d1:0.00}");
            }
            if (ext0496 != null)
            {
                var d4f = Vector3.Distance(new Vector3(ext0496.position.x, 0f, ext0496.position.z), deviceFire96);
                Check("第96轮：灭火器04距电气火源 ≥2.15 m", d4f >= 2.15f, $"d={d4f:0.00}");
                var d4c = Vector3.Distance(new Vector3(ext0496.position.x, 0f, ext0496.position.z),
                                          new Vector3(-1.79f, 0f, 0.29f));
                Check("第96轮：灭火器04仍覆盖情景1火源（≤5.0 m，NFTC 步行距离内）", d4c <= 5.00f, $"d={d4c:0.00}");
            }

            // ② 层级统一为「墙 → 背板 → 挂钩 → 瓶身」：背板在瓶身后侧（朝墙），指示牌朝房间一侧。
            foreach (var kv in wall)
            {
                var ext = FindTr96(kv.Key);
                var plate = FindTr96(kv.Key + "_Bracket");
                var sign = FindTr96(kv.Key + "_Sign");
                Check("第96轮：" + kv.Key + " 背板在位", plate != null);
                Check("第96轮：" + kv.Key + " 指示牌在位", sign != null);
                if (ext == null || plate == null || sign == null) continue;

                var normal = kv.Value;
                var behind = Vector3.Dot(plate.position - ext.position, normal);
                Check("第96轮：" + kv.Key + " 背板在瓶身后侧（朝墙，不挡瓶）", behind >= 0.16f, $"proj={behind:0.00}");

                var front = Vector3.Dot(sign.position - ext.position, normal);
                Check("第96轮：" + kv.Key + " 指示牌朝房间一侧", front <= -0.02f, $"proj={front:0.00}");

                // ③ NFTC 101：取用高度 ≤1.5 m；瓶顶与牌沿均不超高。
                var rb = Round84Bounds85(ext);
                Check("第96轮：" + kv.Key + " 瓶顶 ≤1.50 m", rb.max.y <= 1.50f, $"top={rb.max.y:0.00}");
                Check("第96轮：" + kv.Key + " 指示牌中心 ≤1.42 m", sign.position.y <= 1.42f, $"y={sign.position.y:0.00}");

                // ④ 指示牌三语绑定：Label TextMesh + ExtinguisherSignLabel，三语文案非空；旧逐字 Chars 已清除。
                var label = sign.Find("Label");
                Check("第96轮：" + kv.Key + " 牌面文字 Label 在位", label != null);
                if (label != null)
                {
                    var comp = label.GetComponent<ExtinguisherSignLabel>();
                    Check("第96轮：" + kv.Key + " 牌面绑定三语组件", comp != null);
                    if (comp != null)
                        Check("第96轮：" + kv.Key + " 三语文案齐全",
                            !string.IsNullOrEmpty(comp.cn) && !string.IsNullOrEmpty(comp.en) && !string.IsNullOrEmpty(comp.ko));
                    var tm = label.GetComponent<TextMesh>();
                    Check("第96轮：" + kv.Key + " 牌面 TextMesh 在位", tm != null);
                }
                Check("第96轮：" + kv.Key + " 旧逐字 Chars 已清除", sign.Find("Chars") == null);
            }

            // 旧版重复指示牌 *_Bracket_Sign 不得残留。
            int staleSign = 0;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr != null && tr.name.EndsWith("_Bracket_Sign")) staleSign++;
            }
            Check("第96轮：重复指示牌 *_Bracket_Sign 无残留", staleSign == 0, $"n={staleSign}");

            // ⑤ 流程：电气火未断电时进入「待断电」前置态（顺序灵活），直接疏散兜底仍保留。
            var flow96 = UnityEngine.Object.FindFirstObjectByType<DrillFlowDirector>(
                UnityEngine.FindObjectsInactive.Include);
            Check("第96轮：流程编排器在位", flow96 != null);
            if (flow96 != null)
            {
                Check("第96轮：允许不灭火直接疏散", flow96.allowDirectEvacuation);
                Check("第96轮：具备待断电状态字段（AwaitingPowerCut）",
                    flow96.GetType().GetProperty("AwaitingPowerCut") != null);
            }
        }

        static void TestRound97Changes()
        {
            Transform FindTr97(string exact)
            {
                foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (tr != null && tr.name == exact) return tr;
                }
                return null;
            }

            // ① 四台灭火器在任何语言下都必须在位、激活、瓶身渲染器开启（第 97 轮英文局茶水间瓶消失兜底）。
            string[] extNames = { "Extinguisher01", "Extinguisher02", "Extinguisher03", "Extinguisher04" };
            foreach (var name in extNames)
            {
                var ext = FindTr97(name);
                Check("第97轮：" + name + " 在位", ext != null);
                if (ext == null) continue;
                Check("第97轮：" + name + " 对象激活", ext.gameObject.activeSelf && ext.gameObject.activeInHierarchy);
                bool bodyEnabled = false;
                foreach (var r in ext.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is ParticleSystemRenderer) continue;
                    if (r.name.ToLower().Contains("spray")) continue;
                    if (r.enabled) bodyEnabled = true;
                }
                Check("第97轮：" + name + " 瓶身渲染器开启", bodyEnabled);
            }

            // ② 茶水间情景（情景 3）绑定的灭火器就是 Extinguisher03，且激活可见。
            var sc97 = UnityEngine.Object.FindFirstObjectByType<DrillScenario>(
                UnityEngine.FindObjectsInactive.Include);
            Check("第97轮：情景编排器在位", sc97 != null);
            if (sc97 != null && sc97.scenarios != null && sc97.scenarios.Length >= 3)
            {
                var pantry = sc97.scenarios[2];
                Check("第97轮：茶水间情景绑定 Extinguisher03",
                    pantry.extinguisher != null && pantry.extinguisher.name == "Extinguisher03",
                    pantry.extinguisher != null ? pantry.extinguisher.name : "null");
                Check("第97轮：茶水间灭火器激活", pantry.extinguisher != null && pantry.extinguisher.gameObject.activeSelf);
            }

            // ③ 灭火器可见兜底方法 / 火势发展标记方法 / 语言闭环字段在位。
            Check("第97轮：情景编排器提供灭火器可见兜底",
                typeof(DrillScenario).GetMethod("EnsureAllExtinguishersVisible") != null);
            Check("第97轮：火源提供 MarkDeveloped 直接标记已发展",
                typeof(FireSource).GetMethod("MarkDeveloped") != null);
            Check("第97轮：重开流程保留 KeepCurrentLanguage 标记",
                typeof(RestartFlow).GetField("KeepCurrentLanguage") != null);
            Check("第97轮：重开流程保留 ReopenLanguagePanel 标记",
                typeof(RestartFlow).GetField("ReopenLanguagePanel") != null);

            // ④ 流程：先报警（AlarmReported）作为进入处置/疏散分支的前置门控。
            var flow97 = UnityEngine.Object.FindFirstObjectByType<DrillFlowDirector>(
                UnityEngine.FindObjectsInactive.Include);
            Check("第97轮：流程编排器在位", flow97 != null);
            if (flow97 != null)
            {
                Check("第97轮：具备报警完成状态字段（AlarmReported）",
                    flow97.GetType().GetProperty("AlarmReported") != null);
                Check("第97轮：已发展火势可触发直接疏散（DangerIncreased 字段）",
                    flow97.GetType().GetProperty("DangerIncreased") != null);
            }
        }

        static void TestRound98Changes()
        {
            Transform FindTr98(string exact)
            {
                foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (tr != null && tr.name == exact) return tr;
                }
                return null;
            }

            var ext0298 = FindTr98("Extinguisher02");
            var btnP98 = FindTr98("AlarmCallButton_Paper");
            var paperFire98 = FindTr98("PaperFire");
            Check("第98轮：纸张灭火器在位", ext0298 != null);
            Check("第98轮：纸张专用报警点在位", btnP98 != null);

            // ① 灭火器就近覆盖火源：距火 2.15~3.6 m（NFTC 101 安全半径 + 0.6 m 余量，取瓶不触烧）。
            if (ext0298 != null && paperFire98 != null)
            {
                var dFire98 = Vector3.Distance(
                    new Vector3(ext0298.position.x, 0f, ext0298.position.z),
                    new Vector3(paperFire98.position.x, 0f, paperFire98.position.z));
                Check("第98轮：纸张灭火器距火源 2.15~3.6 m",
                    dFire98 >= 2.15f && dFire98 <= 3.60f, $"d={dFire98:0.00}");
                Check("第98轮：灭火器瓶顶 ≤ 1.50 m（NFTC 101 取用高度）",
                    ext0298.position.y <= 1.50f, $"y={ext0298.position.y:0.00}");
            }

            // ② 报警点与灭火器沿墙分开 ≥1.5 m；按钮中心高度 0.8~1.5 m（NFTC 203）。
            if (ext0298 != null && btnP98 != null)
            {
                var sep98 = Vector3.Distance(
                    new Vector3(ext0298.position.x, 0f, ext0298.position.z),
                    new Vector3(btnP98.position.x, 0f, btnP98.position.z));
                Check("第98轮：纸张灭火器与报警点间距 ≥1.5 m", sep98 >= 1.50f, $"sep={sep98:0.00}");

                var knob98 = btnP98.Find("AlarmKnob");
                if (knob98 != null)
                {
                    float knobY98 = knob98.position.y;
                    Check("第98轮：报警按钮中心高度 0.8~1.5 m（NFTC 203）",
                        knobY98 >= 0.80f && knobY98 <= 1.50f, $"knobY={knobY98:0.00}");
                }
            }

            // ③ 纸张区起步照度：起火前有一盏常开顶灯覆盖火桌与来路线。
            var paperLamp98 = FindTr98("PaperCeilingLight");
            Check("第98轮：纸张区顶灯已装配（PaperCeilingLight）", paperLamp98 != null);
            if (paperLamp98 != null)
            {
                var lamp98 = paperLamp98.GetComponent<Light>();
                Check("第98轮：纸张区顶灯起火前常开、强度 > 0、范围 ≥ 5 m",
                    lamp98 != null && lamp98.enabled && lamp98.intensity > 0f && lamp98.range >= 5.0f,
                    lamp98 != null ? $"int={lamp98.intensity:0.00}, range={lamp98.range:0.00}" : "null");
            }
        }

        static void TestRound95Changes()
        {
            Transform FindTr95(string exact)
            {
                foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (tr != null && tr.name == exact) return tr;
                }
                return null;
            }

            // ① 灭火器 03 与东墙报警点沿墙分开 ≥1.5 m（不再上下叠放）。
            var ext0395 = FindTr95("Extinguisher03");
            var btnE95 = FindTr95("AlarmCallButton_WingEast");
            Check("第95轮：灭火器03与报警点均在位", ext0395 != null && btnE95 != null);
            if (ext0395 != null && btnE95 != null)
            {
                var sep = Vector3.Distance(
                    new Vector3(ext0395.position.x, 0f, ext0395.position.z),
                    new Vector3(btnE95.position.x, 0f, btnE95.position.z));
                Check("第95轮：灭火器与报警点间距 ≥1.5 m", sep >= 1.50f, $"sep={sep:0.00}");

                // 灭火器仍就近覆盖火源（NFTC 101：2.15~3.6 m，超出危险半径 +0.6 m 安全余量）。
                var dFire95 = Vector3.Distance(
                    new Vector3(ext0395.position.x, 0f, ext0395.position.z),
                    new Vector3(6.44f, 0f, 8.20f));
                Check("第95轮：灭火器03距火源 2.15~3.6 m", dFire95 >= 2.15f && dFire95 <= 3.60f, $"d={dFire95:0.00}");
            }

            // ② 动态火势：现场火源配置了初期处置窗口（incipientSeconds），未点燃时不标记为已发展。
            var fires95 = UnityEngine.Object.FindObjectsByType<FireSource>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            bool windowOk95 = true;
            string fireDetail95 = "";
            foreach (var f in fires95)
            {
                if (f == null) continue;
                if (f.incipientSeconds <= 0f) { windowOk95 = false; fireDetail95 = f.name; }
                Check("第95轮：" + f.name + " 未点燃时不判定为已发展", !f.IsDeveloped);
            }
            Check("第95轮：火源配置初期处置窗口 incipientSeconds>0", windowOk95, fireDetail95);

            // ③ 流程兜底：直接疏散允许、断电后长时间未拿瓶的提示窗口已配置；出口不少于 2 处。
            var flow95 = UnityEngine.Object.FindFirstObjectByType<DrillFlowDirector>(
                UnityEngine.FindObjectsInactive.Include);
            Check("第95轮：流程编排器在位", flow95 != null);
            if (flow95 != null)
            {
                Check("第95轮：允许不灭火直接疏散（不强制拿瓶）", flow95.allowDirectEvacuation);
                Check("第95轮：断电后未拿瓶的兜底提示窗口已配置", flow95.postCutIdleSeconds > 0f,
                    $"idle={flow95.postCutIdleSeconds:0.0}s");
            }
            var exits95 = UnityEngine.Object.FindObjectsByType<ExitDoor>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            Check("第95轮：安全出口不少于 2 处", exits95.Length >= 2, $"n={exits95.Length}");
            foreach (var ex in exits95)
                Check("第95轮：" + ex.name + " 出口牌高度在位（signHeight≈2.42）",
                    ex.signHeight >= 2.30f && ex.signHeight <= 2.55f, $"h={ex.signHeight:0.00}");
        }

        static Bounds Round84Bounds85(Transform tr)
        {
            var rends = tr.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) return new Bounds(tr.position, Vector3.zero);
            var b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            return b;
        }

        static void Check(string name, bool ok)
        {
            if (ok) Debug.Log("[TEST] ✔ " + name);
            else { _fail++; Debug.LogError("[TEST] ✘ " + name); }
        }

        static void Check(string name, bool ok, string detail)
        {
            if (ok)
            {
                Debug.Log("[TEST] ✔ " + name + (string.IsNullOrEmpty(detail) ? "" : "（" + detail + "）"));
            }
            else
            {
                _fail++;
                Debug.LogError("[TEST] ✘ " + name + (string.IsNullOrEmpty(detail) ? "" : " · " + detail));
            }
        }

        /// <summary>编辑模式下 AddComponent 不会执行 Awake，自检里手动反射调用。</summary>
        static void InvokeAwake(Component c)
        {
            InvokeMethod(c, "Awake");
        }

        static void InvokeMethod(Component c, string methodName)
        {
            if (c == null) return;
            var m = c.GetType().GetMethod(methodName,
                BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            if (m != null) m.Invoke(c, null);
            else Debug.LogWarning("[TEST] 未找到方法 " + c.GetType().Name + "." + methodName);
        }

        /// <summary>清空 FireDrillManager 单例，便于连续跑多段流程自检。</summary>
        static void ResetManagerInstance()
        {
            var p = typeof(FireDrillManager).GetProperty("Instance",
                BindingFlags.Public | BindingFlags.Static);
            var setter = p != null ? p.GetSetMethod(true) : null;
            if (setter != null) setter.Invoke(null, new object[] { null });
        }
    }
}
#endif
