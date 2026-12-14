#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Unity.XR.CoreUtils;
using FireSafety;

namespace FireSafety.EditorTools
{
    /// <summary>
    /// 一键搭建「办公室消防知识演练」场景的编辑器脚本（幂等，可反复执行）：
    ///   1. 创建 XR 锚点（XRRig + 相机 + 左右手柄控制器/射线/位姿驱动）
    ///   2. 用户移动：XRDrillLocomotion + CharacterController（摇杆移动/转身 + 键盘调试）
    ///   3. 开始界面：StartScreen（标题 + 玩法说明文本框 + 开始按钮 + 动画）
    ///   4. 火灾警报：FireAlarm（循环警笛 + 红色爆闪灯，点击开始后拉响）
    ///   5. 背景音乐：BackgroundMusic 接上新 BGM（office_ambient）与警报音（fire_alarm_siren）
    ///   6. 灭火器装配：ToggleGrab(抓取+音效) + Extinguisher(步骤/喷射/问答门控)
    ///      + SafetyPin(保险销) + ExtinguisherQuizPanel(常识问答) + GrabPoseMatcher(手型匹配)
    ///   7. EventSystem + XRUIInputModule：手柄射线可点按 UI
    /// 用法：
    ///   · 编辑器菜单：FireSafety → 一键搭建并保存场景
    ///   · 命令行批处理：Unity.exe -batchmode -quit -projectPath "D:\43763\VR\summary"
    ///       -executeMethod FireSafety.EditorTools.FireSafetySetup.RunSetupFromMenu
    /// </summary>
    public static class FireSafetySetup
    {
        const string ScenePath = "Assets/Scenes/FireSafetyOffice.unity";
        const string InputAssetPath =
            "Assets/Samples/XR Interaction Toolkit/3.6.1/Starter Assets/XRI Default Input Actions.inputactions";
        const string FbxPath =
            "Assets/AK STUDIO ART/Fire Extinguisher/Models/Fire Extinguisher/Fire Extinguisher.fbx";
        // 第 63 轮：东侧主出口复用的真实门扇（door_b_variant），南侧备用出口克隆同一门扇，样式与开关方式统一。
        const string DoorVariantPrefabPath =
            "Assets/VNB - Office Set/Prefabs/Building/door_b_variant.prefab";
        // 第 76 轮：分隔墙室内门（door_a_variant）复位用预制体。
        const string DoorAVariantPrefabPath =
            "Assets/VNB - Office Set/Prefabs/Building/door_a_variant.prefab";
        const string RefDir = "Assets/Scripts/FireSafety/InputRefs";

        const string RigName = "XR Origin (Drill)";
        const string OffsetName = "Camera Offset";
        const string CameraName = "Main Camera";
        const string LeftHandName = "LeftHand Controller";
        const string RightHandName = "RightHand Controller";

        static InputActionAsset _asset;

        // ================================================================
        // 入口
        // ================================================================

        [MenuItem("FireSafety/一键搭建并保存场景")]
        public static void RunSetupFromMenu()
        {
            RunSetup();
        }

        public static void RunSetup()
        {
            Debug.Log("[Setup] ==== 开始一键搭建 FireSafetyOffice ====");
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid()) { Debug.LogError("[Setup] 打开场景失败：" + ScenePath); return; }

            _asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputAssetPath);
            if (_asset == null)
            {
                Debug.LogError("[Setup] 找不到 XRI 默认输入资产：" + InputAssetPath + "，先导入 XRI Starter Assets 样例。");
                return;
            }

            // 1. XR 锚点
            var rig = FindOrCreateRig();
            var cam = rig.Camera.transform;
            var leftHand = BuildController(rig, HandSide.Left);
            var rightHand = BuildController(rig, HandSide.Right);

            // 2. 移动
            SetupLocomotion(rig, cam);

            // 3. 开始界面
            SetupStartScreen(rightHand);
            SetupOnboarding(rightHand);

            // 4. 警报
            SetupFireAlarm();

            // 5. 背景音乐
            SetupBackgroundMusic();

            // 5.5 演练倒计时（3 分钟上限）+ 地面引导箭头
            SetupDrillCountdown(rightHand);
            SetupGuidanceArrows();

            // 5.6 阶段一完成面板（暂停倒计时 + 立刻结算 / 继续往下）
            SetupStageOnePanel();
            SetupEndingScreen();
            SetupStageTwoFlow();

            // 5.6b 情景二/三通往出口的房间门（第 27 轮）：第一阶段火灭后才能打开
            SetupRoomDoor();

            // 5.7 天花板（办公室原来只有地板，抬头能直接看到天空盒）
            SetupCeiling();

            // 5.8 补墙：封住南侧 / 南翼东侧 / 大厅南边 / 茶水间东侧四处敞开的天空盒缺口
            SetupWalls();

            // 5.8b 第 64 轮：向北扩区（过道 → 办公工位 → 新茶水间），含新区墙体/地面/隔断与家具
            SetupRound64Wing();

            // 5.8c 第 66 轮：清除挡道的访客椅 / 新区遗留椅，保证两条逃生路线净空
            ClearR66VisitorChairs();

            // 5.8d 第 67 轮：补齐北侧新区照明（顶灯 / 台灯 / 落地灯 / 壁灯），暖白光分层照亮房间
            SetupRound67WingLighting();

            // 5.8e 第 68 轮：清新区地面散落木板 / 杂物；旧茶水间 1:1 复制到新区东侧；西侧休闲区；重置北门门体铰链；翻正北侧知识板镜像文字
            SetupRound68Wing();

            // 5.9 门外开阔场地：安全出口门背后不再是一条封死的窄走廊
            SetupOutdoorPlaza();

            // 6. 灭火器（01 = 操作演练 / 02 = 正式第 1 阶段设备火 / 03 = 第 2 阶段出口火）
            SetupExtinguisher("Extinguisher01", rig, leftHand, rightHand);
            SetupExtinguisher("Extinguisher02", rig, leftHand, rightHand);
            SetupExtinguisher("Extinguisher03", rig, leftHand, rightHand);
            SetupExtinguisher("Extinguisher04", rig, leftHand, rightHand);

            // 7. UI 输入
            SetupEventSystem();

            // 8. 桌面鼠标调试输入（无头显也能走完阶段一操作流程）
            SetupDesktopInput(rig);

            // 9. 头显输入层：Trigger 拔销/压把/喷射、A/B/X 问答与翻页、左摇杆按下蹲起、VR 提示条
            SetupVrInput(rig, cam);

            // 9.1 运行环境识别与操作模式切换（真机=手柄 / XR 模拟器=键鼠 / 桌面=键鼠）
            SetupRuntimeDeviceMode(rig, cam);

            // 10. 新流程编排：操作演练 + 正式两阶段（随机出生点 / 设备火 / 电源 / 火焰血量 / 出口火）
            SetupDrillScenario(rig != null ? rig.gameObject : null);

            // 11. 第 41 轮：语言选择页 / 事前教育 10 题 / 情景专属知识板 / 手动报警按钮 / 7 步流程编排
            SetupRound41(rightHand);

            // 11.5 第 55 轮：纸张档案情景的双路线随机火情（经门 / 绕行、初起 / 已蔓延）
            SetupPaperRoutes();

            // 11.55 第 57 轮：电气（配电柜）与茶水间（小家电）也扩成双路线随机火情
            SetupRound57Routes();

            // 11.6 第 56 轮：请求支援呼叫点 / 分级危险反馈 / 集合点引导锚点
            SetupRound56();

            // 11.7 第 58 轮：저자세 대피（연기층 아래 맑은 공기）+ 소화기 배치 적합성（NFTC 101 20 m）
            SetupRound58();

            // 11.8 第 59 轮：第二安全出口 + 南侧集合平台、双出口各两条走廊、路线牌弹窗化
            SetupRound59();

            // 11.9 第 60 轮：删除竖排路线牌、双出口封堵闸、双广场知识板、两出生点/两出口路线、纸张避火
            SetupRound60();

            // 5.8f 第 68 轮：路线/门体装配完成后再清新区地面杂物，并重置北门门体铰链（不被后续流程覆盖）。
            ClearR68WingDebris();
            ApplyR68NorthDoorFix();

            // 5.8g 第 69 轮：拆除北门正前遮挡台面 / 茶几 / 凳，清理残留木板杂物，门洞上方封楣，地面字翻正。
            SetupRound69Wing();

            // 5.8h 第 70 轮：封北门门扇与东墙缝隙；电气 / 纸张 / 茶水间路线 2 重指北侧备用出口并补全锚点链。
            SetupRound70();

            // 5.8i 第 71 轮：封北门上缝；拆除旧室内门并封洞；新区补装饰与第二组休闲家具；
            //               电气总闸迁出配电区；茶水间火源迁到新区西侧休闲区方位。
            SetupRound71();

            // 5.8j 第 72 轮：新翼区西墙 / 东墙两侧各补一个壁挂手动报警按钮；汇总全部报警点接入流程。
            SetupRound72();

            // 5.8k 第 73 轮：分隔门洞 approach 清障；新区散落杂物兜底清除；门洞装饰板复核。
            SetupRound73();

            // 5.8l 第 74 轮：清除地面路线虚线（横条）与无台面支撑的悬浮杯件；保留剧情锚点、灯具与固定家具。
            SetupRound74();

            // 5.8m 第 75 轮：东侧出口门复核装回并封死门洞上方 / 墙顶间隙；拆除隔断室内门并补墙；保留两条疏散出口。
            SetupRound75();

            // 5.8n 第 76 轮：隔断室内门复位并补门楣到天花板；停用分隔墙平面上共面叠压的冗余美术墙，消除新区 Z-fighting 闪烁。
            SetupRound76();

            // 第 77 轮：空地知识板 / 情景展板出门后再显示（隐藏 → 穿出安全出口触发）。
            SetupRound77();

            // 第 78 轮：清除大厅桌腿旁错置的白色小垃圾桶（截图红框标记件），保留其余活动垃圾桶与剧情模板。
            SetupRound78();
            SetupRound79NorthDoor();
            SetupRound80();
            SetupRound81();
            SetupRound82();
            SetupRound83();
            SetupRound84();
            SetupRound85();
            SetupRound88();
            SetupRound89();
            SetupRound90();
            SetupRound92();
            SetupRound93();
            SetupRound94();

            // 第 83 轮：WindowWall_North_Solid 是与定制分隔墙共面叠压的原始冗余墙（第 76/77 轮保守保留），
            // 定制 WingNDivider_West/East 已覆盖分隔墙整面，故两个副本一并停用，消除新区 Z-fighting 闪烁。
            int northSolid = 0;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || tr.name != "WindowWall_North_Solid") continue;
                if (tr.gameObject.activeSelf) { tr.gameObject.SetActive(false); northSolid++; }
            }

            // 10. 清理历史遗留的「缺失脚本」组件
            RemoveMissingScripts();

            // 10.5 第 44 轮：灭火器上的答题环节统一取消（含场景里后来补的备用瓶），
            //      无论哪一台灭火器，拿起即可拔销/喷射，问答组件一律停用。
            int quizCleared = 0;
            foreach (var e in UnityEngine.Object.FindObjectsByType<Extinguisher>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (e == null) continue;
                e.quizRequired = false;
                if (e.quizPanel == null) e.quizPanel = e.GetComponentInChildren<ExtinguisherQuizPanel>(true);
                if (e.quizPanel != null) e.quizPanel.enabled = false;
                quizCleared++;
            }
            Debug.Log("[Setup] ✔ 灭火器答题环节已取消：" + quizCleared + " 台灭火器 quizRequired=false，问答面板停用");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("[Setup] ==== 搭建完成，场景已保存：" + ScenePath + " ====");
            Debug.Log("[Setup] 提示：开始界面玩法说明文字请在场景 StartScreen 的 Instructions 字段修改；"
                      + "灭火器抓握姿态在 ToggleGrab.heldLocalPosition/heldLocalEuler 微调；"
                      + "倒计时时长在 DrillCountdown.durationSeconds 调整（上限 180 秒）。"
                      + "桌面鼠标操作：右键单击灭火器拿起 / 左键单击拔销 / 左键双击压把 / 右键双击喷射 / P 放下。");
        }

        // ================================================================
        // 第 41 轮：语言选择页 / 事前教育 / 情景知识板 / 手动报警按钮 / 流程编排
        // ================================================================

        static void SetupRound41(Transform rightHand)
        {
            // 1) 启动语言选择页（世界空间面板，运行时构建）
            var langGo = GameObject.Find("LanguageSelectScreen") ?? new GameObject("LanguageSelectScreen");
            var lang = langGo.GetComponent<LanguageSelectScreen>() ?? langGo.AddComponent<LanguageSelectScreen>();
            lang.distanceFromCamera = 1.15f;
            lang.verticalOffset = -0.02f;
            lang.hideStartScreen = true;
            Debug.Log("[Setup] ✔ 语言选择页：中文 / 한국어 / English（启动时先于开始界面）");

            // 2) 事前教育 10 题（60% 通过）
            var preGo = GameObject.Find("PreTrainingQuiz") ?? new GameObject("PreTrainingQuiz");
            var pre = preGo.GetComponent<PreTrainingQuiz>() ?? preGo.AddComponent<PreTrainingQuiz>();
            pre.passRatio = 0.6f;
            pre.timePerQuestion = 20f;
            pre.useBuiltInBanks = true;      // 第 42 轮：按情景用内置题库（0 电气 / 1 纸张 / 2 茶水间）
            pre.educationalOnly = true;      // 只作教学记录，不作为进入演练或疏散的条件
            pre.scenarioIndex = 0;
            pre.EnsureQuestions(0);
            Debug.Log("[Setup] ✔ 事前教育：" + pre.questions.Count + " 题，教学达标线 "
                      + UnityEngine.Mathf.RoundToInt(pre.questions.Count * pre.passRatio) + " 题（60%），"
                      + "不作为门槛；题库按情景分三套（电气 / 纸张 / 茶水间）");

            // 3) 三套情景的专属知识板（第 28 轮通用知识墙保持不动）
            var kbGo = GameObject.Find("ScenarioKnowledgeBoards") ?? new GameObject("ScenarioKnowledgeBoards");
            var kb = kbGo.GetComponent<ScenarioKnowledgeBoards>() ?? kbGo.AddComponent<ScenarioKnowledgeBoards>();
            kb.EnsureDefaults();
            Debug.Log("[Setup] ✔ 情景专属知识板：" + kb.boards.Length + " 块（电气 / 纸张 / 茶水间）");

            // 4) 手动火灾报警按钮：第 54 轮按韩国 NFTC 203 复核
            //    开关高度 0.8~1.5 m、每个报警点水平覆盖 25 m；面板文字直接贴在按钮面板上，
            //    不再挂一块向前伸出的世界空间大牌子（旧牌子会读成「悬浮的第二台报警器」）。
            //    北墙 (z=3.76) / 西墙北段 (x=-6.54, z=2.20) / 南墙 (z=-3.96) / 茶水间南墙中段 (x=5.95, z=-3.96)
            //    纸张档案区专用报警点 (x=-6.54, z=-5.20)：R98 从火桌后方难取位置移到南通道侧净空墙面，
            //    位于来路线可达处、与纸张灭火器（西墙北段）相距 ≥2.8 m，避开火桌与南侧大桌。
            var legacyAlarm = GameObject.Find("AlarmCallButton");
            if (legacyAlarm != null) UnityEngine.Object.DestroyImmediate(legacyAlarm);

            var btnN = BuildAlarmCallButton("AlarmCallButton_North", new Vector3(2.40f, 0f, 3.76f), 180f);
            var btnW = BuildAlarmCallButton("AlarmCallButton_West", new Vector3(-6.54f, 0f, 2.20f), 90f);
            var btnS = BuildAlarmCallButton("AlarmCallButton_South", new Vector3(2.55f, 0f, -3.96f), 0f);
            var btnE = BuildAlarmCallButton("AlarmCallButton_East", new Vector3(5.95f, 0f, -3.96f), 0f);
            var btnP = BuildAlarmCallButton("AlarmCallButton_Paper", new Vector3(-6.54f, 0f, -5.20f), 90f);
            Debug.Log("[Setup] ✔ 手动报警按钮（壁挂 ×5）：北" + btnN.transform.position.ToString("F2")
                      + " / 西" + btnW.transform.position.ToString("F2")
                      + " / 南" + btnS.transform.position.ToString("F2")
                      + " / 东" + btnE.transform.position.ToString("F2")
                      + " / 纸张" + btnP.transform.position.ToString("F2"));

            // 5) 7 步流程编排
            var dirGo = GameObject.Find("DrillFlowDirector") ?? new GameObject("DrillFlowDirector");
            var dir = dirGo.GetComponent<DrillFlowDirector>() ?? dirGo.AddComponent<DrillFlowDirector>();
            dir.scenario = UnityEngine.Object.FindFirstObjectByType<DrillScenario>();
            dir.vitals = UnityEngine.Object.FindFirstObjectByType<PlayerVitals>();
            dir.exitDoor = UnityEngine.Object.FindFirstObjectByType<ExitDoor>();
            dir.alarmButton = btnS;
            dir.fireAlarm = UnityEngine.Object.FindFirstObjectByType<FireAlarm>();
            dir.autoAlarmOnDiscover = false;   // 第 49 轮：必须玩家按下墙面按钮才响警报
            var drScenario = UnityEngine.Object.FindFirstObjectByType<DrillScenario>();
            if (drScenario != null)
            {
                drScenario.alarmButton = btnS;
                drScenario.alarmButtons = new[] { btnN, btnW, btnS, btnE, btnP };
            }
            dir.preTraining = pre;
            // 第 56 轮：集合点对齐广场上的黄色地面圆盘（PlazaAssembleRing 圆心 x 9.20 / z 0）。
            // 原来写 10.40/1.35 落在圆盘东北边缘、离情景知识板只剩 0.2 米，玩家报到时等于把脸贴在展板上。
            dir.assemblyPoint = new Vector3(9.20f, 0f, 0.00f);
            dir.assemblyRadius = 2.4f;
            dir.smokeDangerSeconds = 8f;
            dir.maxExtinguishSeconds = 60f;
            dir.stallSeconds = 14f;
            dir.allowDirectEvacuation = true;
            dir.directEvacuateDistance = 6f;
            dir.directEvacuateExitDistance = 2.2f;
            dir.stopAndEvacuateSeconds = 5f;
            dir.unlockOnEvacuate = true;
            var endGo = GameObject.Find("DrillEndPanel") ?? new GameObject("DrillEndPanel");
            var end = endGo.GetComponent<DrillEndPanel>() ?? endGo.AddComponent<DrillEndPanel>();
            end.panelScale = 0.00095f;
            end.distanceFromCamera = 1.50f;
            // 面板内容变长（报告 + 支援 + 事后反馈），整体下移一点，标题不再和顶部倒计时叠在一起
            end.verticalOffset = -0.10f;
            dir.endPanel = end;
            Debug.Log("[Setup] ✔ 流程编排（第 42 轮）：发现火灾 → 警示报告 → 判断 → 初期灭火(可选) → 危险增加即疏散 → 集合点报告");
            Debug.Log("[Setup] ✔ 结束状态面板：到达集合点并报告（" + endGo.name + "）");

            // 6) 开始界面：先上本情景的「事前教育」（教学环节，不是门槛）
            var start = UnityEngine.Object.FindFirstObjectByType<StartScreen>();
            if (start != null)
            {
                start.requirePreTraining = true;
                start.startAlarmOnBegin = false;   // 第 49 轮：警报只在按下墙面按钮后响
                start.switchBgmToAlarm = false;
                start.buttonLabel = "决策训练";
                start.tutorialLabel = "操作教学";
                start.tutorialTypeLabel = "身份 × 三种起火情景的决断；读完返回本面板再选择";
                start.instructions =
                    "【决策训练】选择电气 / 纸张 / 茶水间三种起火情景，按身份完成：报警 → 疏散或初期灭火 → 撤到集合点。\n" +
                    "【独立火情演练】情形 1 火势初起 / 情形 2 火势已发展，与上面三种起火物无关。\n" +
                    "【操作教学】先读普通员工与初期应对责任人在三种情景中的决断，读完回到本面板。\n" +
                    "所有演练：火警警报必须由玩家走到墙边按下手动报警按钮才会响（共七处，覆盖大厅、茶水间、纸张档案区与新翼区两侧）。";
                start.instructionsEnglish =
                    "[Decision drill] Choose electrical / paper / pantry fire and act by role: alarm → evacuate or initial attack → assembly point.\n" +
                    "[Standalone cases] Case 1 incipient / Case 2 developed; independent of the three fire origins.\n" +
                    "[Operation tutorial] Read the employee vs initial-response-lead decisions for all three origins, then return to this panel.\n" +
                    "Every drill: the alarm sounds only after you press a wall-mounted manual call point (seven points, one near each fire area and on both wing walls).";
                Debug.Log("[Setup] ✔ 开始界面：决策训练 / 独立情形 / 操作教学（读完返回主面板）");
            }
        }

        /// <summary>
        /// 第 54 轮：壁挂手动火灾报警按钮。
        /// 韩国 NFTC 203：操作开关离地 0.8~1.5 m，报警点水平覆盖 25 m。
        /// 本轮取消向前伸出的独立大文字牌，把简体中文 / 英文 / 韩文直接贴在红色面板正面；
        /// 文字画布旋转 180°，正面对着玩家，避免从背面看到镜像或疑似繁体字。
        /// </summary>
        static AlarmCallButton BuildAlarmCallButton(string name, Vector3 pos, float yaw)
        {
            var existing = GameObject.Find(name);
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing);

            var root = new GameObject(name);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // 壁挂底座（贴墙的薄板，让面板不像悬空）
            var basePlate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            basePlate.name = "WallBase";
            basePlate.transform.SetParent(root.transform, false);
            basePlate.transform.localPosition = new Vector3(0f, 1.30f, 0.02f);
            basePlate.transform.localScale = new Vector3(0.36f, 0.62f, 0.04f);
            UnityEngine.Object.DestroyImmediate(basePlate.GetComponent<Collider>());
            Tint(basePlate, new Color(0.86f, 0.86f, 0.84f));

            var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.name = "AlarmPlate";
            plate.transform.SetParent(root.transform, false);
            plate.transform.localPosition = new Vector3(0f, 1.30f, 0.06f);
            plate.transform.localScale = new Vector3(0.30f, 0.46f, 0.06f);
            UnityEngine.Object.DestroyImmediate(plate.GetComponent<Collider>());
            var plateRenderer = plate.GetComponent<Renderer>();
            if (plateRenderer != null)
            {
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                mat.color = new Color(0.72f, 0.12f, 0.10f);
                plateRenderer.sharedMaterial = mat;
            }

            // 按钮圆心（凸起的小方块，朝 +Z 面向走廊里的玩家）
            var knob = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            knob.name = "AlarmKnob";
            knob.transform.SetParent(root.transform, false);
            knob.transform.localPosition = new Vector3(0f, 1.19f, 0.105f);
            knob.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            knob.transform.localScale = new Vector3(0.14f, 0.025f, 0.14f);
            UnityEngine.Object.DestroyImmediate(knob.GetComponent<Collider>());
            Tint(knob, new Color(0.92f, 0.24f, 0.18f));

            // 文字直接压在面板正面：z 只比面板前表面高 5 mm，不再是悬空的大招牌。
            // 画布本地绕 Y 转 180°，让 Unity UI 的正面朝向房间，玩家看到的是正常简中，不是镜像。
            var labelGo = new GameObject("AlarmWallText", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            labelGo.transform.SetParent(root.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 1.41f, 0.095f);
            labelGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var canvas = labelGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 260;
            var rt = labelGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(1000f, 360f);
            float s = 0.30f / 1000f;
            rt.localScale = new Vector3(s, s, s);

            var bg = labelGo.AddComponent<UnityEngine.UI.Image>();
            bg.color = new Color(0.72f, 0.12f, 0.10f, 1f);
            bg.raycastTarget = false;

            var txtGo = new GameObject("Text", typeof(RectTransform), typeof(UnityEngine.UI.Text));
            txtGo.transform.SetParent(labelGo.transform, false);
            var txt = txtGo.GetComponent<UnityEngine.UI.Text>();
            txt.font = UIFont.Resolve();
            if (txt.font != null) txt.material = txt.font.material;
            txt.text = DrillLocale.T(
                "手动火灾报警按钮\nFIRE ALARM",
                "MANUAL CALL POINT\nFIRE ALARM",
                "수동 화재 발신기\n화재 경보");
            txt.fontSize = 108;
            txt.fontStyle = FontStyle.Bold;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.lineSpacing = 0.92f;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            var trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(10f, 6f);
            trt.offsetMax = new Vector2(-10f, -6f);

            var comp = root.AddComponent<AlarmCallButton>();
            comp.alarm = UnityEngine.Object.FindFirstObjectByType<FireAlarm>();
            comp.engageDistance = 2.0f;
            comp.dwellSeconds = 0.8f;
            var audio = root.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 1f;
            comp.clickSource = audio;
            comp.ConfigureLabel(txt);
            comp.ConfigureVisual(plate.transform, plateRenderer);
            return comp;
        }

        static void Tint(GameObject go, Color color)
        {
            var r = go.GetComponent<Renderer>();
            if (r == null) return;
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            mat.color = color;
            r.sharedMaterial = mat;
        }


        static XROrigin FindOrCreateRig()
        {
            var rootGO = GameObject.Find(RigName) ?? new GameObject(RigName);
            var rig = rootGO.GetComponent<XROrigin>() ?? rootGO.AddComponent<XROrigin>();
            rig.Origin = rootGO;                                // GameObject
            rig.CameraYOffset = 0f;

            // Camera Offset：只认本 rig 自己的子物体，避免复用到其它预制体 rig 的 offset
            GameObject offset = null;
            foreach (var ch in rootGO.GetComponentsInChildren<Transform>(true))
                if (ch != rootGO.transform && ch.name == OffsetName && ch.parent == rootGO.transform) { offset = ch.gameObject; break; }
            if (offset == null)
            {
                offset = new GameObject(OffsetName);
                offset.transform.SetParent(rootGO.transform, false);
            }
            offset.transform.localPosition = new Vector3(0f, 1.6f, 0f);   // 站立眼高 1.6 米
            rig.CameraFloorOffsetObject = offset;

            // Main Camera：本 rig 自带一台相机，保证「XR Origin 一动，视角就跟着动」。
            // 场景里 XRI Starter Assets 预制体的第二套 XR Origin 会随场景还原，抢同一个 Camera.main，
            // 因此这里不共用它的相机，而是把它的相机和整条旧 rig 一起停用。
            var camGO = offset.transform.Find(CameraName)?.gameObject;
            if (camGO == null)
            {
                camGO = new GameObject(CameraName);
                camGO.transform.SetParent(offset.transform, false);
                var c = camGO.AddComponent<Camera>();
                c.fieldOfView = 60f;
                c.nearClipPlane = 0.05f;
                c.farClipPlane = 100f;
                c.clearFlags = CameraClearFlags.Skybox;
                camGO.AddComponent<AudioListener>();
            }
            camGO.tag = "MainCamera";
            camGO.transform.localPosition = Vector3.zero;
            camGO.transform.localRotation = Quaternion.identity;
            rig.Camera = camGO.GetComponent<Camera>();

            // 旧的第二套 XR Origin（预制体自带相机/手柄）整体停用，避免双相机、双追踪
            foreach (var other in UnityEngine.Object.FindObjectsByType<XROrigin>(FindObjectsSortMode.None))
            {
                if (other == rig) continue;
                if (other.GetComponentInChildren<Camera>(true) != null)
                {
                    other.gameObject.SetActive(false);
                    Debug.Log("[Setup] 停用重复的 XR Origin：" + other.name + "（相机与手柄已由 " + RigName + " 承担）");
                }
            }

            // 头显近裁面：0.05 米（再近会切脸），远裁面 100 米够看清走廊尽头
            if (rig.Camera != null)
            {
                rig.Camera.nearClipPlane = 0.05f;
                rig.Camera.farClipPlane = 100f;
                rig.Camera.fieldOfView = 60f;
            }

            // 站立身高追踪：地板为原点，玩家真实身高直接映射
            rig.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;

            var pose = camGO.GetComponent<DrillTrackedPose>() ?? camGO.AddComponent<DrillTrackedPose>();
            pose.node = XRNode.CenterEye;

            // 交互管理器
            var mgrGO = GameObject.Find("XR Interaction Manager") ?? new GameObject("XR Interaction Manager");
            if (mgrGO.GetComponent<XRInteractionManager>() == null) mgrGO.AddComponent<XRInteractionManager>();

            try { rootGO.tag = "Player"; } catch (Exception) { Debug.LogWarning("[Setup] 项目缺少 Player 标签，已跳过（可在 Tag Manager 添加）。"); }

            Debug.Log("[Setup] ✔ XR 锚点就绪：" + RigName);
            return rig;
        }

        static Transform BuildController(XROrigin rig, HandSide side)
        {
            string name = side == HandSide.Left ? LeftHandName : RightHandName;
            string poseMap = side == HandSide.Left ? "XRI Left" : "XRI Right";                       // 位姿动作
            string interactMap = side == HandSide.Left ? "XRI Left Interaction" : "XRI Right Interaction"; // 交互动作
            XRNode node = side == HandSide.Left ? XRNode.LeftHand : XRNode.RightHand;

            var go = GameObject.Find(name) ?? new GameObject(name);
            go.transform.SetParent(rig.Origin.transform, false);
            go.transform.localPosition = side == HandSide.Left
                ? new Vector3(-0.35f, 1.3f, 0.3f)
                : new Vector3(0.35f, 1.3f, 0.3f);

            var pose = go.GetComponent<DrillTrackedPose>() ?? go.AddComponent<DrillTrackedPose>();
            pose.node = node;

            var ctrl = go.GetComponent<ActionBasedController>() ?? go.AddComponent<ActionBasedController>();
            ctrl.positionAction = new InputActionProperty(FindAction(poseMap, "Position"));
            ctrl.rotationAction = new InputActionProperty(FindAction(poseMap, "Rotation"));
            ctrl.selectAction = new InputActionProperty(FindAction(interactMap, "Select"));
            ctrl.activateAction = new InputActionProperty(FindAction(interactMap, "Activate"));
            ctrl.uiPressAction = new InputActionProperty(FindAction(interactMap, "UI Press"));

            var ray = go.GetComponent<XRRayInteractor>() ?? go.AddComponent<XRRayInteractor>();
            ray.enableUIInteraction = true;                     // 允许射线点按 UI
            ray.interactionManager = UnityEngine.Object.FindObjectOfType<XRInteractionManager>();

            if (go.GetComponent<XRInteractorLineVisual>() == null) go.AddComponent<XRInteractorLineVisual>();
            FixRayLine(go);   // 射线不设材质/宽度 → 手边一条 1 米宽洋红色带子挡视线

            // 手柄可见模型：真机里看得见自己的手在哪、抓没抓住
            var vis = go.GetComponent<VRControllerVisual>() ?? go.AddComponent<VRControllerVisual>();
            vis.side = side;
            vis.showInDesktop = false;
            vis.accentColor = side == HandSide.Left ? new Color(0.28f, 0.82f, 1f) : new Color(1f, 0.55f, 0.2f);
            vis.emission = 0.55f;

            Debug.Log("[Setup] ✔ 手柄控制器：" + name);
            return go.transform;
        }

        /// <summary>
        /// 手柄射线：LineRenderer 若没有材质，Unity 用「洋红」当错误材质；而 XRILV 自动挂上的
        /// LineRenderer 默认宽度是 1 米，玩家第一人称视角里就被一条贴脸的洋红大板挡住。
        /// 这里把宽度调回细线、颜色改成青色，并补一份 URP 透明材质。
        /// </summary>
        static void FixRayLine(GameObject go)
        {
            var lr = go.GetComponent<LineRenderer>();
            if (lr != null)
            {
                for (int i = 0; i < lr.positionCount; i++) { }   // 保留已有点位
                var flat = new AnimationCurve();
                flat.AddKey(0f, 0.012f);
                flat.AddKey(1f, 0.012f);
                lr.widthCurve = flat;
                lr.startWidth = 0.012f;
                lr.endWidth = 0.012f;
                lr.widthMultiplier = 1f;
                lr.useWorldSpace = true;
                lr.numCapVertices = 4;
                lr.alignment = LineAlignment.View;
                var tint = new Color(0.38f, 0.85f, 1f, 0.55f);
                lr.startColor = tint;
                lr.endColor = tint;

                if (lr.sharedMaterial == null)
                {
                    var mat = SmokeZone.CreateParticleMaterial(null, true);
                    if (mat != null)
                    {
                        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
                        if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
                        mat.name = "HandRay_LineMat";
                        lr.sharedMaterial = mat;
                    }
                }
            }

            // XRI 的线视觉组件在运行期会用自己的 lineWidth 覆盖 LineRenderer，一并写掉
            var vis = go.GetComponent<XRInteractorLineVisual>();
            if (vis == null) return;
            foreach (var f in vis.GetType().GetFields(System.Reflection.BindingFlags.Instance |
                                                      System.Reflection.BindingFlags.Public |
                                                      System.Reflection.BindingFlags.NonPublic))
            {
                if (f.FieldType == typeof(float) && f.Name.ToLower().Contains("linewidth"))
                {
                    if (f.IsInitOnly) continue;
                    try { f.SetValue(vis, 0.012f); } catch (Exception) { }
                }
                else if (f.FieldType == typeof(Material) && f.Name.ToLower().Contains("material"))
                {
                    if (lr != null && lr.sharedMaterial != null)
                        try { f.SetValue(vis, lr.sharedMaterial); } catch (Exception) { }
                }
            }
        }

        // ================================================================
        // 2. 用户移动
        // ================================================================

        static void SetupLocomotion(XROrigin rig, Transform cam)
        {
            var root = rig.Origin.transform;
            var cc = root.GetComponent<CharacterController>();
            if (cc == null) cc = root.gameObject.AddComponent<CharacterController>();
            cc.height = 1.6f;
            cc.center = new Vector3(0f, 0.8f, 0f);
            cc.radius = 0.3f;

            var loco = root.GetComponent<XRDrillLocomotion>();
            if (loco == null) loco = root.gameObject.AddComponent<XRDrillLocomotion>();
            loco.rigRoot = root;
            loco.head = cam;
            loco.moveAction = GetOrCreateRef("XRI Left Locomotion", "Move");
            loco.turnAction = GetOrCreateRef("XRI Right Locomotion", "Snap Turn");
            loco.moveSpeed = 2.2f;
            loco.crawlSpeed = 1.05f;
            loco.sprintMultiplier = 1.45f;
            loco.turnSpeed = 90f;
            loco.snapAngle = 45f;
            loco.snapCooldown = 0.35f;
            loco.deadzone = 0.2f;
            loco.stickExponent = 1.55f;              // 小推杆更细腻，避免「碰一下就窜」
            loco.stickSmoothing = 0.06f;             // 摇杆低通，压掉零漂抖动
            loco.acceleration = 4.5f;                // 第 33 轮：约 0.22 秒到巡航，不再「一推就窜」
            loco.deceleration = 6f;                  // 松手后约 0.4 米滑行，不瞬停也不漂远
            loco.turnDeadzone = 0.65f;
            loco.turnSmoothing = 12f;
            loco.crouchHeight = 1.15f;
            loco.useSnapTurn = true;
            loco.sprintOnFullStick = true;           // 推满摇杆自动小跑
            loco.fullStickThreshold = 0.92f;
            loco.allowSprint = false;                // Grip 是抓取键，不再兼任加速
            loco.moveDirection = XRDrillLocomotion.DirectionMode.Head;
            loco.leftHand = GameObject.Find(LeftHandName) != null ? GameObject.Find(LeftHandName).transform : null;
            loco.rightHand = GameObject.Find(RightHandName) != null ? GameObject.Find(RightHandName).transform : null;
            loco.keyboardDebug = true;
            Debug.Log("[Setup] ✔ 用户移动：左摇杆(XRI Move)移动 / 右摇杆(XRI Snap Turn)瞬转 45°"
                      + " / 推满摇杆小跑 / 蹲下自动降速 / WASD+Q E 桌面调试");
        }

        // ================================================================
        // 3. 开始界面
        // ================================================================

        static void SetupStartScreen(Transform anchorHand)
        {
            var go = GameObject.Find("StartScreen") ?? new GameObject("StartScreen");
            var start = go.GetComponent<StartScreen>() ?? go.AddComponent<StartScreen>();
            start.worldPosition = new Vector3(0f, 1.3f, 1.8f);
            start.canvasScale = 0.0009f;              // 约 0.9 米宽，一臂外可读且不糊视野
            start.anchorHand = anchorHand;           // 开始界面跟随到右手手柄正前方
            start.handForwardDistance = 0.75f;        // 手柄前向约 0.75 米（凑近一点，视野内正好读完）
            start.handUpOffset = 0.15f;               // 略向上抬，居中可读
            start.maxCameraDistance = 1.4f;           // 离相机超过 1.4 米就改用相机兜底，避免面板跑到房间另一头
            start.cameraFallbackDistance = 1.1f;      // 兜底：相机正前方 1.1 米（0.9 米宽面板约占屏高一半）
            start.startAlarmOnBegin = false;   // 第 49 轮：先按墙面报警按钮才响
            start.switchBgmToAlarm = false;
            start.igniteFiresOnBegin = true;
            start.instructions =
                "玩法说明：\n" +
                "① 点「开始演练」→ 警报拉响、倒计时 3 分钟；出生点会在 3 处中随机落到一处，旁边就是起火的电气设备；\n" +
                "② 设备起火会冒烟：先走到旁边的电源箱，右键单击（VR 扳机点射）切断电源——未断电时喷射无效；\n" +
                "③ 拿灭火器：进入视线会高亮；右键单击灭火器 → 5 道题、每题 10 秒、答对 60%（3 题）才能拿起；\n" +
                "④ 拔销（左键单击 / 扳机）→ 压把（左键双击 / 扳机）→ 喷射（右键双击 / 按住扳机）；\n" +
                "   火焰上方有血量条（HP 100 → 0），喷到归零即扑灭；\n" +
                "⑤ 灭掉设备火 → 第 2 阶段：沿「安全出口」标识与地面箭头撤离，出口前会再升起一团火；\n" +
                "⑥ 用出口旁的灭火器再答 5 题 → 灭掉出口火 →「安全出口 EXIT」开门，走进门内通关。\n" +
                "想先熟悉流程？点「操作演练」：原地练一遍 拿瓶 → 答题 → 拔销 → 压把 → 喷射。\n" +
                "键盘：W/A/S/D 移动、鼠标转头、C 蹲下、P 放下灭火器；回车 / 空格 开始演练。";
            start.tutorialLabel = "操作演练";
            start.showTutorialButton = true;
            start.onboardingLabel = "操作教学";
            Debug.Log("[Setup] ✔ 开始界面：StartScreen（锚定右手手柄正前方；玩法说明可在 Inspector 修改）");
        }

        // ================================================================
        // 4. 火灾警报
        // ================================================================

        static void SetupFireAlarm()
        {
            var go = GameObject.Find("FireAlarm") ?? new GameObject("FireAlarm");
            var alarm = go.GetComponent<FireAlarm>() ?? go.AddComponent<FireAlarm>();   // RequireComponent 会自动加 AudioSource
            var src = go.GetComponent<AudioSource>();
            src.spatialBlend = 1f;
            src.loop = true;
            src.playOnAwake = false;

            alarm.sirenSource = src;
            alarm.sirenClip = Resources.Load<AudioClip>("Sounds/BGM/fire_alarm_siren");
            alarm.sirenVolume = 0.8f;
            alarm.startDelay = 0f;
            alarm.autoStart = false;          // 由「开始演练」按钮触发
            alarm.completeStep2 = true;

            // 红色爆闪灯子物体（始终新建干净的灯，避免复用旧对象导致的空组件）
            var oldLight = go.transform.Find("AlarmLight");
            if (oldLight != null) UnityEngine.Object.DestroyImmediate(oldLight.gameObject);
            var lightGO = new GameObject("AlarmLight");
            lightGO.transform.SetParent(go.transform, false);
            lightGO.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            var lt = lightGO.AddComponent<Light>();
            if (lt == null) { Debug.LogError("[Setup] 添加 Light 组件失败"); return; }
            lt.type = LightType.Point;
            lt.color = Color.red;
            lt.range = 12f;
            lt.intensity = 0f;
            alarm.alarmLights = new[] { lt };
            Debug.Log("[Setup] ✔ 火灾警报：FireAlarm（警笛 + 红闪灯，点击开始后拉响）");
        }

        // ================================================================
        // 5. 背景音乐
        // ================================================================

        static void SetupBackgroundMusic()
        {
            var go = GameObject.Find("BackgroundMusic") ?? new GameObject("BackgroundMusic");
            if (go.GetComponent<AudioSource>() == null) go.AddComponent<AudioSource>();
            var bgm = go.GetComponent<BackgroundMusic>() ?? go.AddComponent<BackgroundMusic>();
            bgm.musicClip = Resources.Load<AudioClip>("Sounds/BGM/office_ambient");
            bgm.volume = 0.35f;
            bgm.playOnStart = true;
            bgm.fadeInSeconds = 2f;
            bgm.alarmClip = Resources.Load<AudioClip>("Sounds/BGM/fire_alarm_siren");
            bgm.alarmVolume = 0.55f;
            Debug.Log("[Setup] ✔ 背景音乐：office_ambient（开始后切 fire_alarm_siren）");
        }

        // ================================================================
        // 5.5 演练倒计时 + 地面引导箭头
        // ================================================================

        static void SetupDrillCountdown(Transform anchorHand)
        {
            var go = GameObject.Find("DrillCountdown") ?? new GameObject("DrillCountdown");
            var cd = go.GetComponent<DrillCountdown>() ?? go.AddComponent<DrillCountdown>();
            cd.durationSeconds = 180f;       // 上限 3 分钟（脚本内再做 180s 钳制）
            cd.warningSeconds = 30f;
            cd.dangerSeconds = 10f;
            cd.hudOffset = new Vector3(0f, 0.35f, 0.6f);
            cd.anchorHand = anchorHand;       // 倒计时牌跟随到右手手柄正上方
            cd.handAboveDistance = 0.42f;    // 正上方约 0.42 米，余光可读
            cd.handForwardOffset = 0.12f;    // 向前探出，避免被手臂遮挡
            cd.canvasScale = 0.0028f;
            Debug.Log("[Setup] ✔ 演练倒计时：DrillCountdown（绑定右手手柄正上方；点击开始后启动，上限 180 秒）");
        }

        static void SetupGuidanceArrows()
        {
            var go = GameObject.Find("GuidanceArrows") ?? new GameObject("GuidanceArrows");
            var arrows = go.GetComponent<GuidanceArrows>() ?? go.AddComponent<GuidanceArrows>();
            arrows.arrowCount = 8;
            arrows.spacing = 1.1f;
            arrows.arrowStartDistance = 0.9f;
            arrows.pathProbeHeight = 0.35f;
            arrows.pathClearRadius = 0.30f;
            arrows.pathSideOffsets = new float[] { 0.8f, 1.6f, 2.4f, 3.2f };
            arrows.fireClearRadius = 1.8f;
            arrows.fireProbeStep = 0.35f;
            arrows.avoidBurningFires = true;
            arrows.adaptiveExitSign = true;
            arrows.floorY = 0.02f;
            arrows.autoStartOnAlarm = true;

            // 第 2 阶段：大厅撤离目标（地面标记 + 绿色圆柱视觉，可在场景里平移）
            // 第 16 轮：出口门换成 door_b_variant（x≈5.25 的墙上，门朝 -X 房间侧），
            // 大厅检查点就放在门正前方 1.9 米（x≈3.35），玩家从房间侧一路走来
            var lobby = GameObject.Find("Lobby") ?? new GameObject("Lobby");
            lobby.transform.localPosition = new Vector3(3.35f, 0.02f, 1.02f);
            if (lobby.transform.childCount == 0)
            {
                var pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pad.name = "LobbyPad";
                pad.transform.SetParent(lobby.transform, false);
                pad.transform.localPosition = Vector3.zero;
                pad.transform.localScale = new Vector3(0.6f, 0.02f, 0.6f);
                var rend = pad.GetComponent<Renderer>();
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                mat.color = new Color(0.2f, 0.85f, 0.45f, 0.85f);
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", new Color(0.1f, 0.6f, 0.25f, 1f));
                rend.sharedMaterial = mat;
                var col = pad.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
            }
            arrows.lobbyTarget = lobby.transform;
            arrows.lobbyArriveDistance = 0.6f;
            Debug.Log("[Setup] ✔ 地面引导箭头：GuidanceArrows（警报后指向灭火器；继续往下后指向大厅 Lobby）");
        }

        // ================================================================
        // 5.6b 情景二/三通往出口的房间门（第 27 轮）
        // ================================================================

        /// <summary>
        /// 场景里 z≈0 那道隔墙上的 door_b（门后是带玻璃窗的小房间）是情景二/三去安全出口的必经之门。
        /// 之前它是纯装饰：门扇带碰撞体、堵死整道隔墙（实测 x -0.8~7.3 全被挡），
        /// 玩家在第 1 阶段灭完火后根本走不到出口。这里给它挂 RoomDoor，
        /// 第一阶段的火灭掉之后即可用右键 / 扳机射线打开。
        /// </summary>
        public static void SetupRoomDoor()
        {
            var root = GameObject.Find("Floor 0/door_b");
            if (root == null) root = GameObject.Find("door_b");
            if (root == null)
            {
                Debug.LogWarning("[Setup] 找不到 door_b，房间门未装配。");
                return;
            }

            var door = root.GetComponent<RoomDoor>() ?? root.AddComponent<RoomDoor>();
            door.leaf = null;                 // 轴心就在 door_b 根节点（x=2.75 一侧）
            door.openAngle = 95f;             // 朝疏散方向（北侧走廊）开：真实疏散门也是朝逃生方向开，且不会把南侧走来的玩家顶住
            door.openDuration = 0.8f;
            door.maxInteractDistance = 4.0f;
            door.requireStageOneCleared = true;
            Debug.Log("[Setup] ✔ 房间门：door_b 挂 RoomDoor（情景二/三第 1 阶段火灭后可打开）");
        }


        // ================================================================
        // 5.6 阶段一完成面板（暂停倒计时 + 立刻结算 / 继续往下）
        // ================================================================

        static void SetupStageOnePanel()
        {
            var go = GameObject.Find("StageOnePanel") ?? new GameObject("StageOnePanel");
            var panel = go.GetComponent<StageOneCompletePanel>() ?? go.AddComponent<StageOneCompletePanel>();
            panel.countdown = UnityEngine.Object.FindObjectOfType<DrillCountdown>();
            panel.startScreen = UnityEngine.Object.FindObjectOfType<StartScreen>();
            panel.distanceFromCamera = 1.55f;   // 1.2 米时面板顶满视野、按钮被桌面 HUD 压住；1.55 米更稳
            panel.verticalOffset = 0.08f;
            panel.title = "阶段一完成";
            panel.buttonSettlement = "立刻结算";
            panel.buttonContinue = "继续往下";
            if (go.GetComponent<AudioSource>() == null) go.AddComponent<AudioSource>();
            Debug.Log("[Setup] ✔ 阶段一完成面板：StageOneCompletePanel（暂停倒计时 + 立刻结算/继续往下）");
        }

        /// <summary>引导页（온보딩）：分页操作教学，锚定右手手柄正前方。</summary>
        static void SetupOnboarding(Transform rightHand)
        {
            var go = GameObject.Find("OnboardingScreen") ?? new GameObject("OnboardingScreen");
            var ob = go.GetComponent<OnboardingScreen>() ?? go.AddComponent<OnboardingScreen>();
            ob.startScreen = UnityEngine.Object.FindObjectOfType<StartScreen>();
            // 玩家视角实测：教学面板若继续挂在右手锚点，会偏到画面右侧、正文右侧被裁掉。
            // 改成相机正前方居中（VR/桌面都不会偏），仍保留距离保护。
            ob.anchorHand = null;
            ob.handForwardDistance = 0.6f;
            ob.handUpOffset = 0.12f;
            ob.canvasScale = 0.00085f;
            ob.fallbackDistance = 0.80f;
            ob.maxCameraDistance = 0.95f;
            ob.cameraFallbackDistance = 0.80f;
            ob.title = "操作教学 · 身份与情景判断";
            ob.prevLabel = "上一步";
            ob.nextLabel = "下一步";
            ob.lastLabel = "返回演练面板";
            ob.skipLabel = "跳过教学";
            ob.pages = OnboardingScreen.BuildDefaultPages();   // 身份 × 三种起火情景 × 两种火情情形，读完回主面板
            // 第 52 轮：每页最短阅读时间 + 翻页冷却，避免页 2/4 被重复触发一闪而过。
            ob.minReadSeconds = new float[] { 7f, 9f, 9f, 9f, 12f, 12f };
            ob.pageSwitchCooldown = 0.75f;
            ob.autoAdvance = false;
            if (go.GetComponent<AudioSource>() == null) go.AddComponent<AudioSource>();
            Debug.Log("[Setup] ✔ 操作教学：OnboardingScreen（6 页：身份总则 / 电气 / 纸张 / 茶水间 / 两种情形 / 韩国官方五步，末页只返回主面板）");
        }

        /// <summary>结束页（엔딩）：撤离到大厅成功 / 倒计时耗尽失败。</summary>
        static void SetupEndingScreen()
        {
            var go = GameObject.Find("EndingScreen") ?? new GameObject("EndingScreen");
            var ending = go.GetComponent<EndingScreen>() ?? go.AddComponent<EndingScreen>();
            ending.countdown = UnityEngine.Object.FindObjectOfType<DrillCountdown>();
            var ext = GameObject.Find("Extinguisher01");
            if (ext != null) ending.quiz = ext.GetComponentInChildren<ExtinguisherQuizPanel>(true);
            ending.distanceFromCamera = 1.35f;
            ending.verticalOffset = 0f;
            ending.exitDoor = UnityEngine.Object.FindObjectOfType<ExitDoor>(true);
            ending.titleSuccess = "演练完成 · 成功撤离";
            ending.titleFailure = "演练结束 · 时间到";
            ending.buttonRestart = "重新演练";
            ending.buttonClose = "关闭";
            if (go.GetComponent<AudioSource>() == null) go.AddComponent<AudioSource>();
            Debug.Log("[Setup] ✔ 结束页：EndingScreen（走进安全出口=成功 / 倒计时耗尽=失败，含成绩汇总）");
        }

        /// <summary>
        /// 第二 / 第三阶段：烟雾区 + 安全出口门 + 流程编排（StageTwoFlow）。
        /// 大厅 Lobby 是第二阶段检查点，出口门在它后方 1.1 米，玩家进门才通关。
        /// </summary>
        static void SetupStageTwoFlow()
        {
            // 烟雾区：灭火房间 → 新出口门（door_b_variant，x≈5.25）之间的通道
            var smokeGo = GameObject.Find("SmokeZone") ?? new GameObject("SmokeZone");
            var smoke = smokeGo.GetComponent<SmokeZone>() ?? smokeGo.AddComponent<SmokeZone>();
            // 第 45 轮：第二阶段过道要求「更浓」。发射点 7→13、每秒 20→34 个、粒子 1.05→1.28 米，
            // 浓度系数 1.15，让玩家沿走廊走的时候视野里能明显感觉到烟在变浓。
            // 旧发射点（Smoke_1..7）会随场景一起被保存下来，重装时必须先清掉，
            // 否则运行时 Build 会再叠一层，变成 20 多个发射点。
            for (int i = smokeGo.transform.childCount - 1; i >= 0; i--)
                UnityEngine.Object.DestroyImmediate(smokeGo.transform.GetChild(i).gameObject);
            smoke.emitterCount = 13;
            // 雾层抬高到 1.6 米：浓雾罩住视线高度，但雾底离地 1.15 米，
            // 地面上的「安全出口」箭头不会被粒子糊住
            smoke.start = new Vector3(-1.50f, 1.60f, 0.60f);
            smoke.end = new Vector3(4.30f, 1.60f, 1.10f);
            smoke.floorClearance = 1.15f;
            // 粒子仍控制在 ≤1.2 米（再大就会糊成大块白斑），浓度靠发射点/发射率/alpha 提升
            smoke.particleSize = 1.18f;
            smoke.ratePerSecond = 34f;
            smoke.alphaScale = 1.15f;
            smoke.particleCap = 380;

            // 安全出口门：复用场景里另一扇真实门 door_b_variant
            // （门板中心 x≈5.25 / z≈1.02，门在 x≈5.25 的墙面上朝 -X 房间侧开）
            var realDoor = GameObject.Find("door_b_variant");
            var doorGo = GameObject.Find("ExitDoor") ?? new GameObject("ExitDoor");
            doorGo.transform.position = new Vector3(5.25f, 0f, 1.02f);
            // 门朝 -X：让指示牌（本地 +Z 0.12 米）也落在房间这一侧，同时让门前火的偏移跟着门走
            doorGo.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            var door = doorGo.GetComponent<ExitDoor>() ?? doorGo.AddComponent<ExitDoor>();
            door.existingDoorRoot = realDoor != null ? realDoor.transform : null;
            door.existingOpenAngle = -95f;
            door.signHeight = 2.42f;
            door.enterDistance = 0.9f;
            door.signText = "安全出口 EXIT";

            // 复用的前提下，清掉以前运行时生成、又被误存进场景的自建门体/指示牌子物体
            if (realDoor != null && doorGo.transform.childCount > 0)
            {
                for (int i = doorGo.transform.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.DestroyImmediate(doorGo.transform.GetChild(i).gameObject);
            }

            // 出口门应急照明：这面墙附近本来没有灯，浓雾里 + 火灭之后门前是一片黑，
            // 玩家找不到门。门上方加一盏壁灯，照亮门口一小片（不改变整间屋子的亮度）
            var lampGo = doorGo.transform.Find("ExitDoorLamp");
            if (lampGo == null)
            {
                lampGo = new GameObject("ExitDoorLamp").transform;
                lampGo.SetParent(doorGo.transform, false);
            }
            lampGo.localPosition = new Vector3(0f, 2.30f, 0.30f);
            var lamp = lampGo.GetComponent<Light>();
            if (lamp == null) lamp = lampGo.gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.90f, 0.72f);
            lamp.intensity = 1.8f;
            lamp.range = 4.2f;
            lamp.shadows = LightShadows.None;

            // 场景自带的火（BaseFire000）带了一个把整间屋子都包住的 BoxCollider（约 8.7 米）。
            // 灭火器是带 Rigidbody 的刚体，一进运行就被这个盒子「顶」出去 —— 表现为“运行后直接弹到他处”。
            // 火是纯视觉，不需要碰撞体：全部移除（也顺带不再挡住右键射线 / 视线遮挡判定）。
            foreach (var fireSource in UnityEngine.Object.FindObjectsByType<FireSource>(FindObjectsSortMode.None))
            {
                if (fireSource == null) continue;
                int removed = 0;
                foreach (var c in fireSource.GetComponentsInChildren<Collider>(true))
                {
                    UnityEngine.Object.DestroyImmediate(c);
                    removed++;
                }
                if (removed > 0)
                    Debug.Log("[Setup] 已移除火源 " + fireSource.name + " 的 " + removed + " 个碰撞体（避免把刚体顶飞）");
            }

            var go = GameObject.Find("StageTwoFlow") ?? new GameObject("StageTwoFlow");
            var flow = go.GetComponent<StageTwoFlow>() ?? go.AddComponent<StageTwoFlow>();
            flow.smoke = smoke;
            flow.exitDoor = door;
            flow.arrows = UnityEngine.Object.FindObjectOfType<GuidanceArrows>();
            flow.countdown = UnityEngine.Object.FindObjectOfType<DrillCountdown>();
            flow.endingScreen = UnityEngine.Object.FindObjectOfType<EndingScreen>();
            flow.crouchHeight = 1.15f;
            flow.lobbyEnterDistance = 1.2f;
            flow.exitEnterDistance = 0.9f;
            // 第 45 轮：第 2 阶段过道要真的起烟（浓一点），但仍不强制蹲姿 —— 玩家可以正常走过去，
            // 只在站立暴露一段时间后给出口鼻防护提示（StageTwoFlow 内部逻辑，不阻挡推进）
            flow.useSmoke = true;
            flow.requireCrouch = false;
            // 复燃火源放在安全出口门正前方 0.75 米（按门的本地坐标解释，门朝哪边就落在哪边）
            flow.stageTwoFireOffset = new Vector3(0f, 0.25f, 0.75f);

            // 第 2 阶段固定用 Extinguisher03（D 组：安全出口 / 疏散情景），摆在出口门旁
            var spare = GameObject.Find("Extinguisher03");
            if (spare != null) flow.spareExtinguisher = spare.GetComponent<Extinguisher>();
            flow.autoMoveSpareExtinguisher = false;
            // 第 39 轮：原落点 (4.95, 3.20) 卡在书柜与办公桌夹出的死角里，玩家视角几乎看不见；
            // 前移到门北侧通道、贴东墙，出来即可看到，且距门前火 1.88 米（在 1.55 米危险半径外）。
            flow.spareExtinguisherSpot = new Vector3(3.75f, 0f, 2.75f);
            flow.spareQuizSetIndex = 3;

            // 箭头能指到出口
            var arrows = UnityEngine.Object.FindObjectOfType<GuidanceArrows>();
            if (arrows != null)
            {
                arrows.exitTarget = doorGo.transform;
                arrows.exitArriveDistance = 0.9f;
                arrows.stage2ArrowScale = 2.2f;         // 浓烟里箭头放大
                arrows.floorSignText = "安全出口 →";    // 悬浮标识，烟挡不住
                arrows.floorSignHeight = 0.62f;         // 贴在雾底（1.15 米）以下，浓烟里也读得到
                arrows.floorSignBackOffset = 0.9f;
                arrows.floorSignSideOffset = 1.3f;      // 挪到门侧：正对门口会被门前火挡住
            }

            var panel = UnityEngine.Object.FindObjectOfType<StageOneCompletePanel>();
            if (panel != null) panel.stageTwo = flow;

            var ending = UnityEngine.Object.FindObjectOfType<EndingScreen>();
            if (ending != null) ending.exitDoor = door;

            Debug.Log("[Setup] ✔ 第二阶段流程：StageTwoFlow + SmokeZone（13 个烟雾发射点、每秒 34 个、浓度 1.15）+ ExitDoor（复用 door_b_variant 真实门，解锁后门扇转开）");
        }

        // ================================================================
        // 5.7 天花板 + 顶灯
        // ================================================================
        /// <summary>
        /// 场景原本只有 Floor 0，抬起头能直接看到天空盒 —— 火灾房间里出现"天花板开了个洞"的违和感。
        /// 用一块 14×12 米的 Cube 封住 3.0 米高的墙顶。关键点：必须关闭阴影投射，
        /// 否则方向光被整块板挡住，室内会骤然变暗。
        /// </summary>
        static void SetupCeiling()
        {
            var go = GameObject.Find("Ceiling");
            if (go == null)
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Ceiling";
            }
            var col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);   // 不参与碰撞，纯视觉

            go.transform.position = new Vector3(0.25f, 3.05f, 0.80f);   // 内表面 y=3.0，与墙顶齐；第 64 轮向北扩区，封顶到 z=9.6
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = new Vector3(14f, 0.1f, 17.6f);

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = EnsureSetupMaterial("Assets/Materials/CeilingMat.mat",
                    new Color(0.72f, 0.73f, 0.76f), 0.15f);
                mr.shadowCastingMode = ShadowCastingMode.Off;   // 不挡方向光，保持室内亮度
                mr.receiveShadows = false;
            }

            // 顶灯：四盏吸顶灯盘 + 低强度点光，补天花板下方的照度（不改变原有氛围）
            var lampDefs = new[]
            {
                new Vector3(-3.80f, 2.92f, 1.60f),
                new Vector3(1.00f, 2.92f, 1.60f),
                new Vector3(4.60f, 2.92f, 1.60f),
                new Vector3(-1.40f, 2.92f, -3.20f)
            };
            for (int i = 0; i < lampDefs.Length; i++)
            {
                string lampName = "CeilingLamp_" + (i + 1);
                var lampGo = GameObject.Find(lampName);
                Transform t = lampGo != null ? lampGo.transform : null;
                if (t == null)
                {
                    var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    disc.name = lampName;
                    var dc = disc.GetComponent<Collider>();
                    if (dc != null) UnityEngine.Object.DestroyImmediate(dc);
                    t = disc.transform;
                }
                t.position = lampDefs[i];
                t.localScale = new Vector3(0.30f, 0.015f, 0.30f);
                var dmr = t.GetComponent<MeshRenderer>();
                if (dmr != null)
                    dmr.sharedMaterial = EnsureSetupMaterial("Assets/Materials/CeilingLampMat.mat",
                        new Color(1f, 0.96f, 0.88f), 0.6f, emission: new Color(1f, 0.92f, 0.78f) * 1.2f);

                Transform lightT = t.Find("PointLight");
                if (lightT == null)
                {
                    var lgo = new GameObject("PointLight");
                    lgo.transform.SetParent(t, false);
                    lightT = lgo.transform;
                }
                lightT.localPosition = new Vector3(0f, -1.0f / Mathf.Max(0.01f, t.localScale.y) * 0.015f, 0f);
                var lamp = lightT.GetComponent<Light>();
                if (lamp == null) lamp = lightT.gameObject.AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.color = new Color(1f, 0.94f, 0.84f);
                lamp.intensity = 1.1f;
                lamp.range = 6.0f;
                lamp.shadows = LightShadows.None;
            }

            Debug.Log("[Setup] ✔ 天花板：14×12 米封顶（内表面 y=3.0，阴影投射已关闭）+ 4 盏吸顶灯");
        }

        /// <summary>
        /// 补墙：办公室的围合原本全靠美术拼件（wall_standard 3 米 / wall_medium 2.5 米 /
        /// wall_small 1.75 米），实际有四处边界是敞开的，玩家走过去就是空的天空盒（地板也到边为止）。
        /// 这里按实测包围盒补四段 3 米高的墙板，凑成完整房间：
        ///   ① 南翼南墙 z=-8.0（x -6.75~-0.75）
        ///   ② 南翼东墙 x=-0.75（z -8~-4，地板在这一段以东并不存在）
        ///   ③ 大厅 + 走廊南墙 z=-4.0（x -0.85~7.25）
        ///   ④ 东端墙 x=7.25（z -4~4）
        /// 墙板带 BoxCollider，玩家不能穿出去；外侧再压一条踢脚线，避免"凭空一块灰片"的观感。
        /// </summary>
        static void SetupWalls()
        {
            var root = GameObject.Find("OfficeWalls");
            if (root == null) root = new GameObject("OfficeWalls");
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            var wallMat = EnsureSetupMaterial("Assets/Materials/OfficeWallMat.mat",
                new Color(0.855f, 0.845f, 0.805f), 0.10f);
            var skirtMat = EnsureSetupMaterial("Assets/Materials/OfficeWallSkirtingMat.mat",
                new Color(0.40f, 0.40f, 0.39f), 0.22f);

            // 名称 / 中心点 / 尺寸（单位：米）
            // 第 25 轮：Wall_CorridorEast 只留「茶水间东侧」那段（z -4~0.1），
            // 走廊东端（z 0.1~3.9）留空 —— 安全出口门从这里出去，接门外的开阔场地。
            // 第 62 轮：南墙（Wall_SouthWing）原来整面 6.0 m 厚墙把南侧备用出口
            // （x=-1.50, z=-7.85）完全封死。门洞宽 1.5 m（x ∈ [-2.25, -0.75]），
            // 南墙只保留门洞西侧一段；东侧由 Wall_WingEast 转角墙收口。
            // 第 64 轮：原南侧备用出口（x=-1.50, z=-7.85）及其南广场整体拆除复原，
            // 南墙（Wall_SouthWing_West）恢复为整面 6.0 m 实墙（x -6.75~-0.75，z=-8.10），不再留门洞。
            var legacySouth = root.transform.Find("Wall_SouthWing");
            if (legacySouth != null) UnityEngine.Object.DestroyImmediate(legacySouth.gameObject);
            var legacySouthSkirt = root.transform.Find("Wall_SouthWing_Skirt");
            if (legacySouthSkirt != null) UnityEngine.Object.DestroyImmediate(legacySouthSkirt.gameObject);

            var defs = new[]
            {
                new { name = "Wall_SouthWing_West", pos = new Vector3(-3.75f, 1.50f, -8.10f), size = new Vector3(6.00f, 3.00f, 0.20f) },
                new { name = "Wall_WingEast",    pos = new Vector3(-0.85f, 1.50f, -6.00f), size = new Vector3(0.20f, 3.00f, 4.00f) },
                new { name = "Wall_LobbySouth",  pos = new Vector3(3.15f, 1.50f, -4.10f), size = new Vector3(8.20f, 3.00f, 0.20f) },
                new { name = "Wall_CorridorEast",pos = new Vector3(7.15f, 1.50f, -1.95f), size = new Vector3(0.20f, 3.00f, 4.10f) },
            };

            foreach (var d in defs)
            {
                Transform t = root.transform.Find(d.name);
                if (t == null)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = d.name;
                    t = go.transform;
                    t.SetParent(root.transform, false);
                }
                t.localPosition = d.pos;
                t.localRotation = Quaternion.identity;
                t.localScale = d.size;

                var mr = t.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    mr.sharedMaterial = wallMat;
                    mr.shadowCastingMode = ShadowCastingMode.On;
                    mr.receiveShadows = true;
                }
                var col = t.GetComponent<Collider>();
                if (col == null) t.gameObject.AddComponent<BoxCollider>();
                col = t.GetComponent<Collider>();
                if (col != null) col.enabled = true;

                // 踢脚线：底边 0.12 米高、比墙厚 4 厘米
                Transform skirt = root.transform.Find(d.name + "_Skirt");
                if (skirt == null)
                {
                    var s = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    s.name = d.name + "_Skirt";
                    var sc = s.GetComponent<Collider>();
                    if (sc != null) UnityEngine.Object.DestroyImmediate(sc);
                    skirt = s.transform;
                    skirt.SetParent(root.transform, false);
                }
                skirt.localPosition = new Vector3(d.pos.x, 0.06f, d.pos.z);
                skirt.localRotation = Quaternion.identity;
                skirt.localScale = new Vector3(d.size.x + 0.04f, 0.12f, d.size.z + 0.04f);
                var smr = skirt.GetComponent<MeshRenderer>();
                if (smr != null) smr.sharedMaterial = skirtMat;
            }

            Debug.Log("[Setup] ✔ 补墙：" + defs.Length + " 段 3 米高墙板（南翼南墙 z=-8 / 南翼东墙 x=-0.75 / "
                      + "大厅南墙 z=-4 / 茶水间东侧 x=7.25(仅 z -4~0.1，走廊东端留开口接门外广场)），"
                      + "带 BoxCollider + 踢脚线");
        }

        /// <summary>
        /// 灭火器墙面挂钩板：背板 + 挂钩横杆 + 上方三语指示牌，让「灭火器贴墙」在画面上真实成立。
        /// 层级固定为：墙 → 背板 → 挂钩 → 瓶身；指示牌在瓶体上方、朝房间一侧，牌面文字随语言切换。
        /// wallNormal：从瓶心指向墙面的方向（+Z / -Z / -X / +X 等）。
        /// </summary>
        static void SetupExtinguisherWallBracket(Vector3 bottlePos, Vector3 wallNormal, string name,
            float plateOffset = 0.24f, float hookOffset = 0.16f)
        {
            var root = GameObject.Find("ExtinguisherBrackets");
            if (root == null) root = new GameObject("ExtinguisherBrackets");
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            var plateMat = EnsureSetupMaterial("Assets/Materials/ExtinguisherBracketMat.mat",
                new Color(0.60f, 0.10f, 0.10f), 0.30f, new Color(0.26f, 0.02f, 0.02f));
            var signMat = EnsureSetupMaterial("Assets/Materials/ExtinguisherSignMat.mat",
                new Color(0.78f, 0.08f, 0.06f), 0.25f, new Color(0.34f, 0.02f, 0.01f));

            bool alongZ = Mathf.Abs(wallNormal.z) > 0.5f;
            // 第 51 轮：瓶体从 0.46 m 抬到 0.82 m；挂板/挂钩同步抬高，保持“瓶底落在挂钩上”。
            float lift = bottlePos.y - 0.46f;

            // 清理旧版重复指示牌（*_Bracket_Sign 为历史遗留，只保留 *_Sign）。
            for (int i = root.transform.childCount - 1; i >= 0; i--)
            {
                var child = root.transform.GetChild(i);
                if (child.name.EndsWith("_Bracket_Sign"))
                    UnityEngine.Object.DestroyImmediate(child.gameObject, true);
            }

            // 背板（贴墙，在瓶身后侧，不挡瓶身）
            Transform plate = root.transform.Find(name);
            if (plate == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                plate = go.transform;
                plate.SetParent(root.transform, false);
                var c = go.GetComponent<Collider>();
                if (c != null) UnityEngine.Object.DestroyImmediate(c);
            }
            plate.position = new Vector3(bottlePos.x, 0.55f + lift, bottlePos.z) + wallNormal * plateOffset;
            plate.rotation = Quaternion.identity;
            plate.localScale = alongZ ? new Vector3(0.50f, 0.90f, 0.03f) : new Vector3(0.03f, 0.90f, 0.50f);
            var mr = plate.GetComponent<MeshRenderer>();
            if (mr != null) { mr.sharedMaterial = plateMat; mr.shadowCastingMode = ShadowCastingMode.On; }

            // 挂钩横杆（托住瓶身提把，位于背板与瓶身之间）
            Transform hook = root.transform.Find(name + "_Hook");
            if (hook == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name + "_Hook";
                hook = go.transform;
                hook.SetParent(root.transform, false);
                var c = go.GetComponent<Collider>();
                if (c != null) UnityEngine.Object.DestroyImmediate(c);
            }
            hook.position = new Vector3(bottlePos.x, 0.70f + lift, bottlePos.z) + wallNormal * hookOffset;
            hook.rotation = Quaternion.identity;
            hook.localScale = alongZ ? new Vector3(0.36f, 0.05f, 0.05f) : new Vector3(0.05f, 0.05f, 0.36f);
            var hmr = hook.GetComponent<MeshRenderer>();
            if (hmr != null) { hmr.sharedMaterial = plateMat; hmr.shadowCastingMode = ShadowCastingMode.On; }

            // NFTC 101：灭火器取用高度距地板 ≤1.5 m；瓶体中心 0.75 m、瓶顶约 1.49 m，
            // 指示牌上沿不超过 1.5 m 太多；牌面朝房间一侧，文字随所选语言三语切换。
            string signName = name.EndsWith("_Bracket") ? name.Substring(0, name.Length - "_Bracket".Length) + "_Sign" : name + "_Sign";
            Transform sign = root.transform.Find(signName);
            if (sign == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = signName;
                sign = go.transform;
                sign.SetParent(root.transform, false);
                var c = go.GetComponent<Collider>();
                if (c != null) UnityEngine.Object.DestroyImmediate(c);
            }
            sign.position = new Vector3(bottlePos.x, 1.34f, bottlePos.z) - wallNormal * 0.045f;
            sign.rotation = Quaternion.LookRotation(-wallNormal, Vector3.up);
            sign.localScale = new Vector3(0.46f, 0.24f, 0.025f);
            var smr = sign.GetComponent<MeshRenderer>();
            if (smr != null) { smr.sharedMaterial = signMat; smr.shadowCastingMode = ShadowCastingMode.Off; }

            // 清掉旧版逐字 Chars / 旧 Text，统一为单块三语文案。
            var oldChars = sign.Find("Chars");
            if (oldChars != null) UnityEngine.Object.DestroyImmediate(oldChars.gameObject, true);
            var oldText = sign.Find("Text");
            if (oldText != null) UnityEngine.Object.DestroyImmediate(oldText.gameObject, true);

            // 牌面文字（三语绑定，语言切换时自动刷新）
            Transform label = sign.Find("Label");
            if (label == null)
            {
                var go = new GameObject("Label");
                label = go.transform;
                label.SetParent(sign, false);
            }
            label.localPosition = new Vector3(0f, 0.02f, 0.014f);
            label.localRotation = Quaternion.identity;
            // 牌面朝向房间一侧（-wallNormal）时，LookRotation 会把局部 +X 翻到世界 -X，
            // 文字被左右镜像；这里把标签 X 向负缩放，把阅读顺序校正回观察者视角。
            label.localScale = new Vector3(-1f / 0.46f, 1f / 0.24f, 1f);
            var tm = label.GetComponent<TextMesh>();
            if (tm == null) tm = label.gameObject.AddComponent<TextMesh>();
            tm.fontSize = 58;
            tm.characterSize = 0.016f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.98f, 0.97f, 0.92f);
            var labelComp = label.GetComponent<ExtinguisherSignLabel>() ?? label.gameObject.AddComponent<ExtinguisherSignLabel>();
            labelComp.Apply("灭火器", "Extinguisher", "소화기");

            // 向下箭头：牌底小三角，指向下方瓶身。
            Transform arrow = sign.Find("Arrow");
            if (arrow == null)
            {
                var go = new GameObject("Arrow");
                arrow = go.transform;
                arrow.SetParent(sign, false);
            }
            arrow.localPosition = new Vector3(0f, -0.105f, 0.014f);
            arrow.localRotation = Quaternion.identity;
            arrow.localScale = new Vector3(1f / 0.46f, 1f / 0.24f, 1f);
            var atm = arrow.GetComponent<TextMesh>();
            if (atm == null) atm = arrow.gameObject.AddComponent<TextMesh>();
            atm.text = "▼";
            atm.font = UIFont.Resolve();
            atm.fontSize = 40;
            atm.characterSize = 0.012f;
            atm.anchor = TextAnchor.MiddleCenter;
            atm.alignment = TextAlignment.Center;
            atm.color = new Color(0.98f, 0.97f, 0.92f);
            if (atm.font != null)
            {
                var amr = arrow.GetComponent<MeshRenderer>();
                if (amr != null) amr.sharedMaterial = atm.font.material;
            }
        }

        /// <summary>
        /// 第 25 轮：安全出口门外 = 开阔场地（原「东端墙」把门后封成 2×3.8 米的死角）。
        /// 做法：把 Wall_CorridorEast 只留茶水间那段（z -4~0.1），走廊东端（z 0.1~3.9）开口，
        /// 门口往东铺一块 6.5×8 米的室外广场：地面 + 三面 1.1 米矮墙 + 集合点标识 + 两盏庭院灯 + 绿化。
        /// </summary>
        static void SetupOutdoorPlaza()
        {
            var root = GameObject.Find("OutdoorPlaza");
            if (root == null) root = new GameObject("OutdoorPlaza");
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            // 第 91 轮：东翼空地放大到 8.50 × 11.00 m（x 7.25~15.75，z -5.50~5.50），
            // 与北翼空地同尺寸；东北角另加一条连通接地垫把两翼连成一片。
            const float cx = 11.50f, cz = 0.00f;
            const float w = 8.50f, d = 11.00f;

            var groundMat = EnsureSetupMaterial("Assets/Materials/PlazaGroundMat.mat",
                new Color(0.46f, 0.47f, 0.45f), 0.06f);
            var lowWallMat = EnsureSetupMaterial("Assets/Materials/PlazaFenceMat.mat",
                new Color(0.70f, 0.69f, 0.66f), 0.08f);
            var yellowMat = EnsureSetupMaterial("Assets/Materials/PlazaMarkMat.mat",
                new Color(0.92f, 0.78f, 0.16f), 0.20f, new Color(0.30f, 0.24f, 0.02f));
            var greenMat = EnsureSetupMaterial("Assets/Materials/PlazaSignMat.mat",
                new Color(0.10f, 0.48f, 0.24f), 0.20f, new Color(0.12f, 0.42f, 0.18f));

            Boxing(root.transform, "PlazaGround", new Vector3(cx, -0.05f, cz), new Vector3(w, 0.10f, d), groundMat, true);

            // 第 91 轮：东北角连通垫 —— 东翼北缘(z=5.50)到北翼南缘(z=9.60)之间，紧贴东墙外侧，
            // 把两块空地在东北角连成一片，玩家可从任一出口走到另一片。
            Boxing(root.transform, "PlazaConnector", new Vector3(7.55f, -0.05f, 7.55f),
                new Vector3(0.60f, 0.10f, 4.10f), groundMat, true);

            // 三面 1.1 米矮围墙（南 / 北 / 东）；西侧不砌墙 —— 敞开接办公室走廊开口
            Boxing(root.transform, "PlazaFence_South", new Vector3(cx, 0.55f, cz - d * 0.5f + 0.05f), new Vector3(w, 1.10f, 0.10f), lowWallMat, true);
            Boxing(root.transform, "PlazaFence_North", new Vector3(cx, 0.55f, cz + d * 0.5f - 0.05f), new Vector3(w, 1.10f, 0.10f), lowWallMat, true);
            Boxing(root.transform, "PlazaFence_East", new Vector3(cx + w * 0.5f - 0.05f, 0.55f, cz), new Vector3(0.10f, 1.10f, d), lowWallMat, true);

            // 集合点：黄色地面标线（圆形盘，不是方板——从门里看一块黄方块不像集合点）+ 绿色「集合点」立牌
            Transform ring = root.transform.Find("PlazaAssembleRing");
            if (ring != null && ring.GetComponent<MeshFilter>() != null
                && ring.GetComponent<MeshFilter>().sharedMesh != null
                && ring.GetComponent<MeshFilter>().sharedMesh.name.ToLower().Contains("cube"))
            {
                // 旧版是 2.6×2.6 的方块地毯，重建为圆盘
                UnityEngine.Object.DestroyImmediate(ring.gameObject);
                ring = null;
            }
            if (ring == null)
            {
                var ringGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ringGo.name = "PlazaAssembleRing";
                ring = ringGo.transform;
                ring.SetParent(root.transform, false);
                var rc = ringGo.GetComponent<Collider>();
                if (rc != null) UnityEngine.Object.DestroyImmediate(rc);
            }
            ring.localPosition = new Vector3(9.20f, 0.005f, 0.00f);
            ring.localRotation = Quaternion.identity;
            ring.localScale = new Vector3(2.60f, 0.005f, 2.60f);   // 直径 2.6 米、厚 1 厘米
            {
                var rmr = ring.GetComponent<MeshRenderer>();
                if (rmr != null) { rmr.sharedMaterial = yellowMat; rmr.shadowCastingMode = ShadowCastingMode.Off; }
            }

            // 绿色立牌：正对出口门方向（玩家一出门就能看到），带自发光，避免背光时整块发黑
            Boxing(root.transform, "PlazaAssembleSign", new Vector3(10.90f, 1.05f, -1.60f), new Vector3(0.06f, 1.80f, 1.20f), greenMat, true);
            Boxing(root.transform, "PlazaAssembleSign_POST", new Vector3(10.90f, 0.45f, -1.60f), new Vector3(0.10f, 0.90f, 0.10f), lowWallMat, false);

            // 两盏庭院灯（灯柱 + 灯头 + 点光），让门外不像黑走廊
            for (int i = 0; i < 2; i++)
            {
                float lx = i == 0 ? 8.40f : 12.20f;
                float lz = i == 0 ? -2.60f : 2.90f;
                Boxing(root.transform, "PlazaLampPost_" + (i + 1), new Vector3(lx, 1.60f, lz), new Vector3(0.12f, 3.20f, 0.12f), lowWallMat, false);
                Boxing(root.transform, "PlazaLampHead_" + (i + 1), new Vector3(lx, 3.28f, lz), new Vector3(0.34f, 0.20f, 0.34f), yellowMat, false);

                var lightGo = root.transform.Find("PlazaLamp_" + (i + 1));
                if (lightGo == null)
                {
                    var lg = new GameObject("PlazaLamp_" + (i + 1));
                    lightGo = lg.transform;
                    lightGo.SetParent(root.transform, false);
                    var l = lg.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.color = new Color(1.0f, 0.95f, 0.82f);
                    l.intensity = 1.6f;
                    l.range = 7.0f;
                    l.shadows = LightShadows.None;
                }
                lightGo.position = new Vector3(lx, 3.05f, lz);
                var lc = lightGo.GetComponent<Light>();
                if (lc != null) { lc.type = LightType.Point; lc.intensity = 1.6f; lc.range = 7.0f; lc.enabled = true; }
            }

            // 绿化：两个花箱，给广场一点尺度参照
            Boxing(root.transform, "PlazaPlanter_1", new Vector3(8.10f, 0.28f, 3.10f), new Vector3(0.90f, 0.55f, 0.55f), lowWallMat, true);
            Boxing(root.transform, "PlazaPlanter_2", new Vector3(12.60f, 0.28f, -3.10f), new Vector3(0.90f, 0.55f, 0.55f), lowWallMat, true);

            // 第 28 轮：门外广场知识墙（3 块立式展板 + 顶部标语 + 地面喷涂字），展板竖在东侧矮墙前朝西
            var board = root.GetComponent<PlazaKnowledgeBoard>() ?? root.AddComponent<PlazaKnowledgeBoard>();
            board.boardCenter = new Vector3(13.40f, 0f, 0f);
            board.facingYaw = 90f;
            board.reverseOrder = false;
            board.panelBottom = 0.62f;
            board.floorTextCenter = new Vector3(10.90f, 0.02f, 1.55f);
            board.floorTextYaw = 90f;

            Debug.Log("[Setup] ✔ 门外开阔场地：广场 6.5×8 米（x 7.25~13.75 / z -4~4）、三面 1.1 米矮墙、"
                      + "集合点标识 2 处、庭院灯 2 盏、花箱 2 个；走廊东端 z 0.1~3.9 开口通向广场；"
                      + "另加知识墙 3 块展板（中心 x 13.40 朝西）+ 地面标语 1 条");
        }

        /// <summary>建/复用一个立方体装饰件（可选带 BoxCollider）。</summary>
        static void Boxing(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, bool collider)
        {
            Transform t = parent.Find(name);
            if (t == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                t = go.transform;
                t.SetParent(parent, false);
            }
            t.localPosition = pos;
            t.localRotation = Quaternion.identity;
            t.localScale = size;
            t.gameObject.SetActive(true);

            var mr = t.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                // 第 65 轮：显式保证编辑模式下可见——激活、渲染器开启、材质非空（避免历史会话残留的关闭/丢材质）。
                mr.enabled = true;
                mr.sharedMaterial = mat != null ? mat : EnsureSetupMaterial("Assets/Materials/PlazaGroundMat.mat", new Color(0.46f, 0.47f, 0.45f), 0.06f);
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
            }

            var col = t.GetComponent<Collider>();
            if (collider)
            {
                if (col == null) col = t.gameObject.AddComponent<BoxCollider>();
                col.enabled = true;
            }
            else if (col != null)
            {
                UnityEngine.Object.DestroyImmediate(col);
            }
        }

        /// <summary>取/建一个 URP Lit 材质资产（场景保存后引用不会丢）。</summary>
        static Material EnsureSetupMaterial(string assetPath, Color color, float smoothness, Color? emission = null)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials"))
                AssetDatabase.CreateFolder("Assets", "Materials");

            var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                mat = new Material(shader);
                mat.name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            mat.color = color;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ================================================================
        // 10. 新流程编排：操作演练 + 正式第 1 阶段（设备起火 / 电源 / 随机出生）+ 第 2 阶段
        // ================================================================
        static void SetupDrillScenario(GameObject rig)
        {
            Vector3 devicePos = new Vector3(-2.40f, 0f, 2.90f);   // desk_5 西侧、北墙前 0.9 米的开阔地

            // ============================================================
            // 三套起火情景：起火点不同 / 灭火器不同 / 题库不同 / 出生点不同，
            // 但终点相同（都沿「安全出口」标识撤到同一扇出口门）。
            // ============================================================
            // 灭火器一律「贴墙」摆放（第 25 轮）：靠近墙面、固定在自己的挂钩板上，
            // 不占走道中线 —— 玩家按就近原则取最近的那台。
            // 第 49 轮：三台灭火器全部改为「墙上竖挂」——瓶底离地 0.30 米、挂钩板贴墙，不再落地
            // 第 51 轮：按韩国《소화기구 및 자동소화장치의 화재안전기술기준(NFTC 101)》重排。
            // 官方硬指标：小型灭火器任何点到最近一台的“步行距离”≤20 m；瓶体/取用高度≤1.5 m；
            // 放在容易取用、看得见的位置并挂「소화기」标识，前方不得堆物。
            // 本办公室约 13.6×9.8 m，最远点到最近灭火器 7.9 m，按 1:2.5 缩小后≈19.8 m，
            // 正好落在 20 m 上限内；三台分别守住电气区、纸张区、茶水间三个独立隔间。
            // 第 53 轮：大厅情景 1 独立火情再加 1 台 04 号专用瓶，位于北墙中段、废纸桶火源北侧 3.4 m。
            Vector3 ext01Pos = new Vector3(-4.85f, 0.75f, 3.42f);    // 电气：北墙西段净空段（距电气火源 2.51 m，处于 2.15~3.5 m 就近带；瓶顶≤1.5 m）
            Vector3 ext02Pos = new Vector3(-6.26f, 0.75f, -2.40f);   // 纸张：西墙北段来路线侧净空（R98 就近落位，距火源约 2.31 米，避开火桌/椅子）
            Vector3 ext03Pos = new Vector3(1.80f, 0.75f, 8.70f);    // 第65轮：新区茶水间隔断旁（K급 湿化学瓶）
            Vector3 ext04Pos = new Vector3(1.55f, 0.75f, 3.42f);    // 情景 1：北墙东段；避开分隔门洞 approach，与电气火源拉开安全距离，独立于 01/02/03

            // ---------------- 出生点：每套情景 3 个候选（随机取一个，尽量避开上一次） ----------------
            var spawnRoot = GameObject.Find("DrillSpawnPoints");
            if (spawnRoot == null) spawnRoot = new GameObject("DrillSpawnPoints");
            var deviceLook = new Vector3(devicePos.x, 1.0f, devicePos.z);

            var g1 = EnsureGroup(spawnRoot.transform, "SpawnGroup01");
            var g2 = EnsureGroup(spawnRoot.transform, "SpawnGroup02");
            var g3 = EnsureGroup(spawnRoot.transform, "SpawnGroup03");

            // 情景一（电气）：第 60 轮改为两个出生点，分别对应东侧主出口 / 南侧备用出口两条路线
            var spawn0 = EnsureSpawn(g1, "Spawn01", new Vector3(2.90f, 0f, 1.10f), deviceLook);
            var spawn1 = EnsureSpawn(g1, "Spawn02", new Vector3(-1.50f, 0f, 0.50f), deviceLook);
            var spawn2 = spawn1;   // 兼容旧引用，情景一最终只挂两个出生点

            // 情景二（纸张 / 档案）：第 60 轮把火焰西移贴近西墙（往外放），出生点与火焰拉开距离，
            // 避免玩家一出出生点就撞到火焰；两个出生点分别对应东侧 / 南侧两条撤离路线。
            var paperFirePos = new Vector3(-6.10f, 1.06f, -4.70f);
            var paperLook = new Vector3(paperFirePos.x, 1.0f, paperFirePos.z);
            var spawnP0 = EnsureSpawn(g2, "Spawn01", new Vector3(-5.10f, 0f, -1.80f), paperLook);
            var spawnP1 = EnsureSpawn(g2, "Spawn02", new Vector3(-3.10f, 0f, -5.10f), paperLook);

            // 情景三（茶水间）：第 94 轮确认起火点落在东侧电器台面（微波炉/饮水机）上方，
            // 与「茶水间台面电器起火」剧情一致；西侧为休息区，不放火源。
            var pantryFirePos = new Vector3(6.44f, 1.30f, 8.20f);
            var pantryLook = new Vector3(pantryFirePos.x, 1.0f, pantryFirePos.z);
            var spawnK0 = EnsureSpawn(g3, "Spawn01", new Vector3(0.80f, 0f, 5.40f), pantryLook);
            var spawnK1 = EnsureSpawn(g3, "Spawn02", new Vector3(0.20f, 0f, 5.80f), pantryLook);
            var spawnK2 = spawnK1;

            // ---------------- 起火的电气设备（配电柜） ----------------
            var device = GameObject.Find("DeviceCabinet");
            if (device == null)
            {
                device = GameObject.CreatePrimitive(PrimitiveType.Cube);
                device.name = "DeviceCabinet";
            }
            device.transform.position = new Vector3(devicePos.x, 0.525f, devicePos.z);
            device.transform.rotation = Quaternion.identity;
            device.transform.localScale = new Vector3(0.70f, 1.05f, 0.55f);
            var deviceRenderer = device.GetComponent<MeshRenderer>();
            if (deviceRenderer != null)
            {
                deviceRenderer.sharedMaterial = EnsureSetupMaterial("Assets/Materials/DeviceCabinetMat.mat",
                    new Color(0.30f, 0.31f, 0.34f), 0.35f);
                deviceRenderer.shadowCastingMode = ShadowCastingMode.On;
            }
            // 面板散热条与运行指示灯（让「设备」一眼可辨认，不是一块灰砖）
            var panel = EnsureChildCube(device.transform, "Panel", new Vector3(0f, 0.02f, -0.505f),
                new Vector3(0.56f, 0.34f, 0.02f), "Assets/Materials/DevicePanelMat.mat", new Color(0.14f, 0.15f, 0.17f), 0.25f);
            EnsureChildCube(device.transform, "LedRed", new Vector3(0.24f, 0.30f, -0.505f),
                new Vector3(0.055f, 0.055f, 0.02f), "Assets/Materials/DeviceLedMat.mat", new Color(1f, 0.25f, 0.18f), 0.6f,
                emission: new Color(1f, 0.18f, 0.10f) * 3f);

            // 第 50 轮：把起火点从「孤立的黑盒子」补成完整的电气火灾现场（电缆、纸箱、散落纸张、灼烧痕）。
            SetupScenario1FireStory(devicePos, device.transform);

            // ---------------- 设备顶部的火焰（克隆场景自带 BaseFire000） ----------------
            var fireGo = GameObject.Find("DeviceFire");
            var template = GameObject.Find("BaseFire000");
            if (fireGo == null)
            {
                if (template != null)
                {
                    fireGo = UnityEngine.Object.Instantiate(template);
                    fireGo.name = "DeviceFire";
                }
                else
                {
                    fireGo = new GameObject("DeviceFire");
                }
            }
            // 不能挂到设备下面：设备 scale(0.7,1.05,0.55) 会把火焰压变形
            fireGo.transform.SetParent(null, true);
            fireGo.transform.position = new Vector3(devicePos.x, 1.06f, devicePos.z - 0.02f);
            float templateScale = template != null ? template.transform.localScale.x : 1f;
            fireGo.transform.localScale = Vector3.one * (templateScale * 0.55f);

            var fireSource = PrepareFireClone(fireGo, locked: true, startUnlit: true);
            // 火焰顶部再挂一个瞄准点 + 血量条（FireHealthBar 自己建世界空间 UI）
            var aim = fireGo.transform.Find("Aim");
            if (aim == null)
            {
                var aimGo = new GameObject("Aim").transform;
                aimGo.SetParent(fireGo.transform, false);
                aimGo.localPosition = new Vector3(0f, 0.30f, 0f);
                aim = aimGo;
            }
            if (fireSource != null) fireSource.aimTarget = aim;
            if (fireGo.GetComponent<FireHealthBar>() == null) fireGo.AddComponent<FireHealthBar>();

            // 第 50 轮：电气机柜不再是一根孤零零的大火柱——
            // 顶部左右两簇、柜体正面一簇、桌面纸堆一簇、地面电缆一簇，形成「一台机柜向四周蔓延」的火场。
            // 全部是主火源的子粒子：主火一灭，FireSource.ClearFlame 会连同这些装饰火一起收掉。
            AddFireDecor(fireGo, "Device",
                new[]
                {
                    new Vector3(-0.34f, -0.02f, 0.20f),
                    new Vector3(0.36f, -0.03f, -0.18f),
                    new Vector3(0.02f, -0.05f, 0.34f),
                    new Vector3(-0.82f, -0.10f, 0.26f),   // 桌面纸堆（飞火引燃）
                    new Vector3(0.58f, -0.94f, 0.10f)     // 机柜脚下电缆
                },
                new[]
                {
                    new Vector3(0.02f, 1.45f, 0.04f),
                    new Vector3(-0.55f, 1.10f, 0.28f),
                    new Vector3(0.52f, 1.20f, -0.22f)
                }, 0.38f);
            Debug.Log("[Setup] ✔ 设备火焰 DeviceFire：断电锁定 + 火焰血量条（HP 100 起）+ 5 簇蔓延火 / 3 股烟");

            // ---------------- 设备冒烟（开始演练即播放） ----------------
            var smokeGo = GameObject.Find("DeviceSmoke");
            if (smokeGo == null) smokeGo = new GameObject("DeviceSmoke");
            smokeGo.transform.SetParent(null, true);
            smokeGo.transform.position = new Vector3(devicePos.x, 1.40f, devicePos.z);
            var smokePs = smokeGo.GetComponent<ParticleSystem>();
            if (smokePs == null) smokePs = smokeGo.AddComponent<ParticleSystem>();
            ConfigureSmoke(smokePs, new Color(0.32f, 0.32f, 0.34f, 0.62f),
                rate: 26f, speed: 0.55f, size: 1.15f, life: 3.4f, additive: false, radius: 0.18f);
            smokePs.name = "DeviceSmoke";

            // ---------------- 电源接口（配电箱总闸，贴着北墙） ----------------
            var boxRoot = GameObject.Find("PowerBox");
            if (boxRoot == null) boxRoot = new GameObject("PowerBox");
            boxRoot.transform.position = new Vector3(devicePos.x, 1.35f, 3.68f);
            boxRoot.transform.rotation = Quaternion.identity;   // 正面（本地 -Z）朝房间内
            var powerSwitch = boxRoot.GetComponent<PowerSwitch>();
            if (powerSwitch == null) powerSwitch = boxRoot.AddComponent<PowerSwitch>();
            BuildPowerBox(boxRoot, powerSwitch);

            // ---------------- 正式第 1 阶段独立烟雾区 ----------------
            // 第 40 轮：原来 5 个点、1.0 米粒子、18/秒，玩家基本感觉不到"有烟"。
            // 现在铺满设备区 → 大厅走廊的一段，粒子放大、发射率提高、透明度加倍。
            // 第 45 轮：烟区原来一直铺到 (-1.55, 1.55, 3.55)，形状盒 x 半宽 1.6 米，
            // 粒子会飘到北窗（窗洞 x −4.30~−3.00、z 3.995、y 1.30~2.40）正前方 0.4 米处，
            // 一层层半透明粒子贴着玻璃，透明排序逐帧重排 → 这就是"电源总闸旁窗户一直闪"的真凶。
            // 现在把烟区整体往室内收（x 最左 −2.95、z 最深 3.10），并把漂移改为朝房间内，
            // 窗前 0.6 米内不再有粒子；浓度也顺势提高（发射点 9→12、每秒 26→34、浓度 1.10→1.25）。
            var s1Go = GameObject.Find("Stage1Smoke");
            if (s1Go == null) s1Go = new GameObject("Stage1Smoke");
            var s1 = s1Go.GetComponent<SmokeZone>();
            if (s1 == null) s1 = s1Go.AddComponent<SmokeZone>();
            s1.emitterCount = 12;
            ClearSmokeEmitters(s1.transform);
            s1.start = new Vector3(-2.40f, 1.55f, 1.05f);
            s1.end = new Vector3(-1.40f, 1.55f, 3.10f);
            s1.floorClearance = 1.00f;
            s1.particleSize = 1.55f;
            s1.ratePerSecond = 34f;
            s1.emitterShape = new Vector3(1.10f, 0.55f, 0.90f);   // x 半宽 1.1 → 最左 −2.95，避开窗前
            s1.alphaScale = 1.25f;
            s1.particleCap = 380;
            s1.sizeGrowth = 1.55f;
            s1.driftPerSecond = new Vector3(0.10f, 0.05f, -0.16f); // 朝房间内漂，不往北窗积

            // ---------------- 情景二 / 三的起火点（克隆 BaseFire000，不继承模板的进度与事件） ----------------
            var paperFire = EnsureScenarioFire("PaperFire", paperFirePos, template, 0.26f,
                "桌面纸张、档案正在燃烧！这属于 A 类固体火灾");
            // 第 50 轮：纸张火从「一簇小火苗」扩成桌面多簇火焰 + 两股纸烟，
            // 并让火舌盖住散落的档案纸，视觉上读得出「纸张向四周延烧」。
            AddFireDecor(paperFire.gameObject, "Paper",
                new[]
                {
                    new Vector3(-0.38f, 0f, 0.16f),
                    new Vector3(0.34f, 0.01f, -0.20f),
                    new Vector3(0.08f, 0.02f, 0.44f),
                    new Vector3(0.50f, -0.06f, 0.34f)
                },
                new[]
                {
                    new Vector3(0f, 1.15f, 0f),
                    new Vector3(-0.45f, 0.85f, 0.28f)
                }, 0.34f);
            SetupScenario2FireStory(paperFirePos);
            var paperSmoke = EnsureScenarioSmoke("PaperSmoke",
                new Vector3(paperFirePos.x, 1.55f, paperFirePos.z), new Color(0.30f, 0.30f, 0.32f, 0.55f), 18f);
            // 第 40 轮：房间级烟雾从 4 个点、15/秒 扩到 9 个点、24/秒，并往东北方向摊开，
            // 让玩家一进档案室就看到明显的烟层（原来只是火旁边一小团）。
            var paperZone = EnsureRoomSmoke("Stage1Smoke_Paper",
                new Vector3(-2.60f, 1.55f, -3.10f), new Vector3(-5.60f, 1.55f, -5.60f), 9, 20f);
            paperZone.particleSize = 1.30f;
            paperZone.emitterShape = new Vector3(2.8f, 0.45f, 0.9f);
            paperZone.alphaScale = 1.05f;
            paperZone.particleCap = 340;
            paperZone.sizeGrowth = 1.60f;
            paperZone.driftPerSecond = new Vector3(-0.30f, 0.04f, -0.12f);   // 向西窗方向（第 40 轮：烟往窗户流）
            paperZone.autoFollow = true;
            paperZone.followFires = new[] { paperFire };

            var pantryFire = EnsureScenarioFire("PantryFire", pantryFirePos, template, 0.38f,
                "茶水间台面起火！先断电、再灭火，油类火灾不能用水");
            // 第 50 轮：茶水间台面多簇火 + 抽油烟方向的两股烟，和电器/纸张火明显区分。
            AddFireDecor(pantryFire.gameObject, "Pantry",
                new[]
                {
                    new Vector3(-0.40f, 0f, 0.18f),
                    new Vector3(0.30f, 0.02f, -0.22f),
                    new Vector3(0.34f, -0.03f, 0.28f)
                },
                new[]
                {
                    new Vector3(0f, 1.20f, 0f),
                    new Vector3(0.42f, 0.95f, -0.20f)
                }, 0.36f);
            var pantrySmoke = EnsureScenarioSmoke("PantrySmoke",
                new Vector3(pantryFirePos.x, 1.50f, pantryFirePos.z), new Color(0.34f, 0.33f, 0.31f, 0.55f), 18f);
            var pantryZone = EnsureRoomSmoke("Stage1Smoke_Pantry",
                new Vector3(2.20f, 1.55f, 8.00f), new Vector3(6.20f, 1.55f, 9.40f), 9, 20f);
            pantryZone.particleSize = 1.30f;
            pantryZone.emitterShape = new Vector3(2.4f, 0.45f, 0.9f);
            pantryZone.alphaScale = 1.05f;
            pantryZone.particleCap = 340;
            pantryZone.sizeGrowth = 1.60f;
            pantryZone.driftPerSecond = new Vector3(0.34f, 0.04f, 0f);        // 朝新区北侧墙方向
            pantryZone.autoFollow = true;
            pantryZone.followFires = new[] { pantryFire };

            // ---------- 第 40 轮：全局烟雾层（大厅 + 走廊整条，任一火源在烧就起雾） ----------
            var lobbyGo = GameObject.Find("LobbyGlobalSmoke");
            if (lobbyGo == null) lobbyGo = new GameObject("LobbyGlobalSmoke");
            var lobbySmoke = lobbyGo.GetComponent<SmokeZone>();
            if (lobbySmoke == null) lobbySmoke = lobbyGo.AddComponent<SmokeZone>();
            lobbySmoke.start = new Vector3(-1.20f, 1.62f, 0.10f);
            lobbySmoke.end = new Vector3(6.20f, 1.62f, -2.20f);
            lobbySmoke.emitterCount = 10;
            lobbySmoke.floorClearance = 1.10f;
            lobbySmoke.particleSize = 1.60f;
            lobbySmoke.ratePerSecond = 16f;
            lobbySmoke.lifetime = 8f;
            lobbySmoke.emitterShape = new Vector3(3.6f, 1.05f, 1.6f);
            // 第 50 轮：原 2.0 倍浓度 + 2.3 米粒径把整个大厅糊成灰墙，玩家看不清 HUD 与脚下箭头。
            // 改为「一层能看见的薄烟」：0.75 倍、1.6 米、16/秒；近火处的浓烟仍由 Stage1Smoke 局部提供。
            lobbySmoke.alphaScale = 0.75f;
            lobbySmoke.particleCap = 240;
            lobbySmoke.sizeGrowth = 1.45f;
            lobbySmoke.smokeColor = new Color(0.58f, 0.60f, 0.63f, 0.30f);
            lobbySmoke.driftPerSecond = new Vector3(0.22f, 0.06f, 0.10f);
            lobbySmoke.autoFollow = true;
            lobbySmoke.followFires = new[] { fireSource, paperFire, pantryFire };
            Debug.Log("[Setup] ✔ 全局烟雾层 LobbyGlobalSmoke：10 个发射点，覆盖大厅与走廊");


            // ---------------- 每套情景的「灭火点位」（地面青色圆环） ----------------
            // 站在圆环里、正对火焰根部，喷嘴到瞄准点的俯角落在 20° 喷锥内。
            var pointDevice = EnsureExtinguishPoint("ExtinguishPoint_Device",
                new Vector3(devicePos.x, 0.02f, devicePos.z - 1.95f), fireSource);
            var pointPaper = EnsureExtinguishPoint("ExtinguishPoint_Paper",
                new Vector3(paperFirePos.x, 0.02f, paperFirePos.z + 1.95f), paperFire);
            var pointPantry = EnsureExtinguishPoint("ExtinguishPoint_Pantry",
                new Vector3(pantryFirePos.x - 1.95f, 0.02f, pantryFirePos.z), pantryFire);

            // 第37轮：三面采光窗 + 起火时窗外排烟（北→电气、西→纸张、东→茶水间）
            SetupWindowOpenings(fireSource, paperFire, pantryFire);

            // ---------------- 三台灭火器等间距落位 ----------------
            // 原来 01 在西墙 (-6.26,0.83)、02 在 (-3.10,1.15)，两台只隔 3.2 米；03 在 (3.70,1.60)，
            // 与 02 隔 6.9 米 —— 一台挤在角落、一台孤零零。现在改成沿房间对角均匀铺开：
            // 01 ↔ 02 = 5.65 米，02 ↔ 03 = 4.68 米，且每台都在自己情景的起火点 2~2.6 米内。
            var ext01 = GameObject.Find("Extinguisher01");
            var ext02 = GameObject.Find("Extinguisher02");
            var ext03 = GameObject.Find("Extinguisher03");
            var ext04 = GameObject.Find("Extinguisher04");
            // 四台全部竖挂：dropToFloor=false 保持瓶底离地 0.30 米，并关掉刚体重力防止掉地
            foreach (var ext in new[] { ext01, ext02, ext03, ext04 })
            {
                if (ext == null) continue;
                var extPos = ext == ext01 ? ext01Pos
                    : ext == ext02 ? ext02Pos
                    : ext == ext03 ? ext03Pos
                    : ext04Pos;
                PlaceExtinguisher(ext.transform, extPos, false);
                var rb = ext.GetComponent<Rigidbody>();
                if (rb == null) rb = ext.GetComponentInChildren<Rigidbody>();
                if (rb != null)
                {
                    rb.isKinematic = true;
                    rb.useGravity = false;
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
            }

            // 墙面挂钩板：让「贴墙」不只是坐标贴近，而是看起来就挂在墙上
            SetupExtinguisherWallBracket(ext01Pos, Vector3.forward, "Extinguisher01_Bracket");
            SetupExtinguisherWallBracket(ext02Pos, Vector3.left, "Extinguisher02_Bracket");
            SetupExtinguisherWallBracket(ext03Pos, Vector3.right, "Extinguisher03_Bracket");
            SetupExtinguisherWallBracket(ext04Pos, Vector3.forward, "Extinguisher04_Bracket");

            float d12 = Vector3.Distance(new Vector3(ext01Pos.x, 0f, ext01Pos.z), new Vector3(ext02Pos.x, 0f, ext02Pos.z));
            float d23 = Vector3.Distance(new Vector3(ext02Pos.x, 0f, ext02Pos.z), new Vector3(ext03Pos.x, 0f, ext03Pos.z));
            float dPaper = Vector3.Distance(new Vector3(paperFirePos.x, 0f, paperFirePos.z),
                new Vector3(ext02Pos.x, 0f, ext02Pos.z));
            float dPantry = Vector3.Distance(new Vector3(pantryFirePos.x, 0f, pantryFirePos.z),
                new Vector3(ext03Pos.x, 0f, ext03Pos.z));
            float dCase = Vector3.Distance(new Vector3(-1.79f, 0f, 0.29f), new Vector3(ext04Pos.x, 0f, ext04Pos.z));
            Debug.Log("[Setup] ✔ 韩国 NFTC 101 灭火器布置：01" + ext01Pos.ToString("F2") + "（北墙西段）/ 02" + ext02Pos.ToString("F2")
                      + "（西墙中段）/ 03" + ext03Pos.ToString("F2") + "（茶水间东墙南端墙角）/ 04"
                      + ext04Pos.ToString("F2") + "（大厅北墙中段 · 情景 1 专用）"
                      + "；01↔02=" + d12.ToString("F2") + " 米，02↔03=" + d23.ToString("F2") + " 米"
                      + "；纸张火→02=" + dPaper.ToString("F2") + " 米，茶水间火→03=" + dPantry.ToString("F2")
                      + " 米，情景1火→04=" + dCase.ToString("F2") + " 米"
                      + "；瓶体取用高度 0.75 m（≤1.5 m），每台挂「소화기」标识并留 0.3 m 净空"
                      + "（危险半径 1.55 米，取瓶站位留余量）");

            // ---------------- 操作演练用的原地板火 ----------------
            FireSource baseFire = null;
            if (template != null)
            {
                baseFire = template.GetComponent<FireSource>();
                if (baseFire != null)
                {
                    baseFire.startUnlit = true;                 // 未开始演练时不燃烧
                    baseFire.igniteFromStartScreen = false;     // 「开始演练」只点燃设备火
                    baseFire.PrepareAsUnlit();
                    // 第 50 轮：独立情形/第二阶段复燃火也使用多簇火焰 + 双股烟，
                    // 第二阶段运行时克隆 BaseFire000 会自动带上这些装饰。
                    AddFireDecor(template, "Base",
                        new[]
                        {
                            new Vector3(-0.58f, 0f, 0.18f),
                            new Vector3(-0.20f, 0.01f, -0.44f),
                            new Vector3(0.30f, 0.02f, 0.40f),
                            new Vector3(0.58f, 0f, 0.02f),
                            new Vector3(0.02f, 0.03f, 0.55f),
                            new Vector3(-0.30f, 0.02f, -0.10f)
                        },
                        new[]
                        {
                            new Vector3(0f, 1.00f, 0.05f),
                            new Vector3(-0.40f, 0.82f, -0.18f),
                            new Vector3(0.44f, 0.86f, 0.22f)
                        }, 0.55f);
                }
            }

            // ---------------- 第 49 轮：独立情形 1/2 的烟雾 + 出生点 + 灭火点位 ----------------
            // 第 53 轮：独立情形不再复用操作演练的 BaseFire000，而是克隆出自己的 CaseFire，
            // 起火物是「大厅走廊的废纸桶 + 散落打印纸 + 纸箱」，与电气柜、办公桌纸张、茶水间小家电都不同。
            var caseFirePos = new Vector3(-1.79f, 0.02f, 0.29f);
            var caseFireSource = EnsureScenarioFire("CaseFire", caseFirePos, template, 0.78f,
                "情景 1 独立火情：废纸桶 / 纸箱 A 类火，用情景 1 专用 ABC 干粉灭火器");
            if (caseFireSource == null) caseFireSource = baseFire;
            if (caseFireSource != null)
            {
                SetupCaseFireStory(caseFireSource.transform, caseFirePos);
                caseFireSource.gameObject.SetActive(false);
            }
            var caseSmokeGo = GameObject.Find("CaseSmoke");
            if (caseSmokeGo == null) caseSmokeGo = new GameObject("CaseSmoke");
            caseSmokeGo.transform.position = new Vector3(caseFirePos.x, 1.45f, caseFirePos.z);
            var caseSmokePs = caseSmokeGo.GetComponent<ParticleSystem>();
            if (caseSmokePs == null) caseSmokePs = caseSmokeGo.AddComponent<ParticleSystem>();
            // 第 51 轮玩家视角：原来的 1.45 m 大粒径会在火源正上方糊成一团近黑色圆球，
            // 既挡火又不像烟。改为更多、更小、更浅的半透明烟团，配合 CaseSmokeZone 的整体烟层，
            // 近火处看得到翻滚的烟，但不会整块遮死火焰与路线。
            ConfigureSmoke(caseSmokePs, new Color(0.58f, 0.58f, 0.60f, 0.38f),
                rate: 44f, speed: 0.58f, size: 0.92f, life: 3.8f, additive: false, radius: 0.30f);
            var caseZone = EnsureRoomSmoke("CaseSmokeZone",
                new Vector3(-3.20f, 1.55f, 1.60f), new Vector3(-0.40f, 1.55f, -0.90f), 10, 30f);
            caseZone.autoFollow = false;
            // 第 51 轮：烟“看得见”但不把整条逃生路线糊死——
            // 发射区加宽、粒子加大、浓度提高；底部仍留 1.05 m 清晰层，地面箭头与门牌从烟底透出来。
            caseZone.floorClearance = 1.05f;
            caseZone.particleSize = 1.55f;
            caseZone.alphaScale = 1.10f;
            caseZone.particleCap = 420;
            caseZone.sizeGrowth = 1.65f;
            caseZone.emitterShape = new Vector3(1.50f, 0.55f, 1.10f);
            caseZone.driftPerSecond = new Vector3(0.10f, 0.06f, -0.06f);

            var caseSpawnGroup = EnsureGroup(spawnRoot.transform, "SpawnGroup_Case");
            // 第 51 轮：按玩家视角实测重选。西北工位、西南档案区都会被桌板/柜体怼在镜头前，
            // 最终三个点都放在大厅东侧的无遮挡开阔面（火源 4.4~6.4 m），
            // 画面里同时能看到火情、烟雾与东侧出口方向。
            // 初始视角保留第 50 轮「看向火源一侧」的构图：出生点正前方就是火情与烟雾，
            // 转身即可看到东侧安全出口与地面黄/青两条撤离箭头。
            var caseLook = new Vector3(-0.60f, 0.95f, 0.35f);
            var caseS0 = EnsureSpawn(caseSpawnGroup, "CaseSpawn01", new Vector3(0.80f, 0f, 3.50f), caseLook);
            var caseS1 = EnsureSpawn(caseSpawnGroup, "CaseSpawn02", new Vector3(2.80f, 0f, 2.50f), caseLook);
            var caseS2 = EnsureSpawn(caseSpawnGroup, "CaseSpawn03", new Vector3(3.30f, 0f, 3.00f), caseLook);
            var casePoint = EnsureExtinguishPoint("ExtinguishPoint_Case",
                new Vector3(caseFirePos.x, 0.02f, caseFirePos.z - 1.95f), caseFireSource);

            // ---------------- 总控 DrillScenario ----------------
            var scGo = GameObject.Find("DrillScenario");
            if (scGo == null) scGo = new GameObject("DrillScenario");
            var sc = scGo.GetComponent<DrillScenario>();
            if (sc == null) sc = scGo.AddComponent<DrillScenario>();
            sc.startScreen = UnityEngine.Object.FindObjectOfType<StartScreen>();
            sc.stageTwo = UnityEngine.Object.FindObjectOfType<StageTwoFlow>();
            sc.stagePanel = UnityEngine.Object.FindObjectOfType<StageOneCompletePanel>();
            sc.arrows = UnityEngine.Object.FindObjectOfType<GuidanceArrows>();
            sc.countdown = UnityEngine.Object.FindObjectOfType<DrillCountdown>();
            sc.endingScreen = UnityEngine.Object.FindObjectOfType<EndingScreen>();
            sc.hud = UnityEngine.Object.FindObjectOfType<VRDrillHud>();
            sc.tutorialFire = template != null ? template.GetComponent<FireSource>() : null;
            sc.tutorialExtinguisher = ext01 != null ? ext01.GetComponent<Extinguisher>() : null;
            sc.tutorialExtinguisherHome = ext01Pos;
            sc.deviceFire = fireSource;
            sc.deviceSmoke = smokePs;
            sc.powerSwitch = powerSwitch;
            sc.deviceExtinguisher = ext01 != null ? ext01.GetComponent<Extinguisher>() : null;
            sc.stage1Smoke = s1;
            sc.rigRoot = rig != null ? rig.transform : null;

            // 第 49 轮：独立情形 1/2 的专用配置（不进入 scenarios 数组）
            sc.caseFire = caseFireSource;
            sc.caseSmoke = caseSmokePs;
            sc.caseSmokeZone = caseZone;
            sc.caseExtinguisher = ext04 != null ? ext04.GetComponent<Extinguisher>() : null;
            sc.caseExtinguisherHome = ext04Pos;
            sc.caseSpawnPoints = new[] { caseS0, caseS1, caseS2 };
            sc.caseExtinguishPoint = casePoint;

            var e1 = ext01 != null ? ext01.GetComponent<Extinguisher>() : null;
            var e2 = ext02 != null ? ext02.GetComponent<Extinguisher>() : null;
            var e3 = ext03 != null ? ext03.GetComponent<Extinguisher>() : null;
            var e4 = ext04 != null ? ext04.GetComponent<Extinguisher>() : null;
            sc.allExtinguishers = new[] { e1, e2, e3, e4 };

            // ---------------- 三套情景：起火点 / 灭火器 / 题库组 / 出生点 ----------------
            sc.scenarios = new[]
            {
                new DrillScenario.FireScenario
                {
                    title = "情景一 · 电气设备起火（配电柜）",
                    shortName = "电气",
                    intro = "配电柜短路冒烟起火，火焰带电——必须先切断总闸，再用旁边的二氧化碳灭火器扑灭（不留残渣，不导电）。",
                    fire = fireSource,
                    smoke = smokePs,
                    roomSmoke = s1,
                    extinguisher = e1,
                    extinguisherHome = ext01Pos,
                    quizSetIndex = 2,                 // C 组：电气设备起火 · 先断电
                    extinguisherKind = ExtinguisherKind.CO2,   // 第 28 轮：电气火配二氧化碳
                    powerSwitch = powerSwitch,
                    requirePowerCut = true,
                    spawnPoints = new[] { spawn0, spawn1 },
                    extinguishPoint = pointDevice
                },
                new DrillScenario.FireScenario
                {
                    title = "情景二 · 办公桌纸张起火",
                    shortName = "纸张",
                    intro = "西侧档案室南工位上的一摞打印纸和档案袋被引燃，属于 A 类固体火灾——用干粉灭火器对准火焰根部，灭后翻开纸堆防复燃。",
                    fire = paperFire,
                    smoke = paperSmoke,
                    roomSmoke = paperZone,
                    extinguisher = e2,
                    extinguisherHome = ext02Pos,
                    quizSetIndex = 4,                 // E 组：纸张 / 固体可燃物
                    extinguisherKind = ExtinguisherKind.PowderABC,   // 第 28 轮：A 类固体火配 ABC 干粉
                    powerSwitch = null,
                    requirePowerCut = false,
                    skipEvacuation = true,            // 第 25 轮：就近原则，灭火后直奔安全出口门
                    spawnPoints = new[] { spawnP0, spawnP1 },
                    extinguishPoint = pointPaper
                },
                new DrillScenario.FireScenario
                {
                    title = "情景三 · 茶水间小家电起火",
                    shortName = "茶水间",
                    intro = "茶水间的电水壶/微波炉插排过载起火，台面油污被引燃——用湿化学（水基）灭火器从侧面近距离覆盖，靠冷却和皂化压住油火，不能直接泼水。",
                    fire = pantryFire,
                    smoke = pantrySmoke,
                    roomSmoke = pantryZone,
                    extinguisher = e3,
                    extinguisherHome = ext03Pos,
                    quizSetIndex = 5,                 // F 组：茶水间小家电 / 油类
                    extinguisherKind = ExtinguisherKind.WetChemical,  // 第 28 轮：F 类油火配水基/湿化学
                    powerSwitch = null,
                    requirePowerCut = false,
                    skipEvacuation = true,            // 第 25 轮：就近原则，灭火后直奔安全出口门
                    spawnPoints = new[] { spawnK0, spawnK1 },
                    extinguishPoint = pointPantry
                }
            };
            sc.randomScenario = false;   // 第37轮：主按钮固定默认电气起火（按钮已明示），纸张/茶水间走情景快选

            // 兼容字段：默认情景 = 第 1 套
            sc.spawnPoints = new[] { spawn0, spawn1, spawn2 };
            sc.exitExtinguisher = e3;                 // 离安全出口最近的一台（第 2 阶段备用瓶）
            sc.randomSpawn = true;
            sc.requirePowerCutBeforeExtinguish = true;

            // 操作演练站位：站在地板火东侧 3 米，面向西（先看火，再取西墙的火火器）
            var tutGo = GameObject.Find("TutorialSpawn");
            if (tutGo == null) tutGo = new GameObject("TutorialSpawn");
            tutGo.transform.position = new Vector3(0.20f, 0f, 1.40f);
            var lookAtFire = new Vector3(-1.79f, 0.6f, 0.29f);
            Vector3 dir = lookAtFire - tutGo.transform.position; dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f) tutGo.transform.rotation = Quaternion.LookRotation(dir);
            sc.tutorialSpawn = tutGo.transform;

            // 第 2 阶段把头显提示条也接上
            var flow = UnityEngine.Object.FindObjectOfType<StageTwoFlow>();
            if (flow != null)
            {
                flow.hud = sc.hud;
                flow.useSmoke = true;   // 第 45 轮：过道浓烟
                flow.requireCrouch = false;
                flow.spareQuizSetIndex = 3;
                if (ext03 != null) flow.spareExtinguisher = ext03.GetComponent<Extinguisher>();
                // 三台灭火器现在铺开到房间各处，最近的一台离出口门也有 4.3 米；
                // 第 2 阶段开始时把备用瓶搬到门旁空位，玩家到大厅就能顺手拿到。
                flow.autoMoveSpareExtinguisher = true;
                flow.spareExtinguisherSpot = new Vector3(3.75f, 0f, 2.75f);   // 第 39 轮：从书柜死角前移到门北侧通道
                // 第 3 阶段地面火：瞄准点抬到 0.85 米，2 米站位时喷嘴角约 10°，稳定落在 20° 锥内
                flow.stageTwoAimHeight = 0.85f;
                flow.stageThreeStandDistance = 2.00f;
            }

            Debug.Log("[Setup] ✔ 新流程：操作演练 + 正式第 1 阶段（3 个随机出生点 / 设备火 / 电源箱 / 独立烟雾 / 火焰血量条）"
                      + " + 第 2 阶段（安全标识 → 出口火 → Extinguisher03 疏散题 → 开门）");
        }

        /// <summary>出生点分组（每套情景一个父物体）。</summary>
        static Transform EnsureGroup(Transform parent, string name)
        {
            var t = parent.Find(name);
            if (t == null)
            {
                var go = new GameObject(name);
                t = go.transform;
                t.SetParent(parent, false);
            }
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
            return t;
        }

        /// <summary>起火点旁的地面灭火点位（青色圆环，运行时由 ExtinguishPoint 绘制）。</summary>
        static Transform EnsureExtinguishPoint(string name, Vector3 pos, FireSource fire)
        {
            var go = GameObject.Find(name);
            if (go == null) go = new GameObject(name);
            go.transform.SetParent(null, true);
            go.transform.position = new Vector3(pos.x, 0.02f, pos.z);
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            var point = go.GetComponent<ExtinguishPoint>();
            if (point == null) point = go.AddComponent<ExtinguishPoint>();
            point.fire = fire;
            point.radius = 0.45f;
            point.lineWidth = 0.055f;
            Debug.Log("[Setup] ✔ 灭火点位 " + name + " @ " + go.transform.position.ToString("F2")
                      + "（距火 " + (fire != null ? Vector3.Distance(go.transform.position, fire.transform.position).ToString("F2") : "?") + " 米）");
            return go.transform;
        }

        /// <summary>情景火源：克隆 BaseFire000，清进度与事件表、去碰撞体、补瞄准点与血量条。</summary>
        static FireSource EnsureScenarioFire(string name, Vector3 pos, GameObject template, float scale, string lockHint)
        {
            var go = GameObject.Find(name);
            if (go == null)
            {
                if (template != null)
                {
                    go = UnityEngine.Object.Instantiate(template);
                    go.name = name;
                }
                else go = new GameObject(name);
            }
            go.transform.SetParent(null, true);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.identity;
            float ts = template != null ? template.transform.localScale.x : 1f;
            go.transform.localScale = Vector3.one * (ts * scale);

            var fire = PrepareFireClone(go, locked: false, startUnlit: true);
            if (fire != null) fire.lockHint = lockHint;

            var aim = go.transform.Find("Aim");
            if (aim == null)
            {
                var aimGo = new GameObject("Aim").transform;
                aimGo.SetParent(go.transform, false);
                aimGo.localPosition = new Vector3(0f, 0.30f, 0f);
                aim = aimGo;
            }
            if (fire != null) fire.aimTarget = aim;
            if (go.GetComponent<FireHealthBar>() == null) go.AddComponent<FireHealthBar>();
            Debug.Log("[Setup] ✔ 情景火源 " + name + " @ " + pos.ToString("F2") + "（scale×" + scale + "，含血量条）");
            return fire;
        }

        /// <summary>
        /// 第 53 轮：情景 1 的独立起火现场——废纸桶 + 散落打印纸 + 纸箱。
        /// 与电气柜（设备）、办公桌纸张堆、茶水间小家电/油火都不同，这是一处大厅走廊里的 A 类固体火。
        /// 装饰件全部挂在 CaseFire 下面，CaseFire 一关就一起收掉。
        /// </summary>
        static void SetupCaseFireStory(Transform caseFire, Vector3 worldPos)
        {
            if (caseFire == null) return;
            Transform story = caseFire.Find("Story");
            if (story == null)
            {
                var go = new GameObject("Story");
                story = go.transform;
                story.SetParent(caseFire, false);
                story.localPosition = Vector3.zero;
                story.localRotation = Quaternion.identity;
                story.localScale = Vector3.one;
            }

            var metal = EnsureSetupMaterial("Assets/Materials/CaseBinMetalMat.mat",
                new Color(0.15f, 0.16f, 0.18f), 0.22f);
            var paper = EnsureSetupMaterial("Assets/Materials/CasePaperMat.mat",
                new Color(0.86f, 0.82f, 0.70f), 0.02f);
            var charMat = EnsureSetupMaterial("Assets/Materials/CaseCharMat.mat",
                new Color(0.08f, 0.07f, 0.06f), 0.02f);
            var cardboard = EnsureSetupMaterial("Assets/Materials/CaseCardboardMat.mat",
                new Color(0.50f, 0.30f, 0.14f), 0.03f);

            // 废纸桶（主要起火物）：圆柱桶身，瓶口高度约 0.46 m。
            Transform bin = story.Find("WasteBin");
            if (bin == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = "WasteBin";
                bin = go.transform;
                bin.SetParent(story, false);
                var c = go.GetComponent<Collider>();
                if (c != null) UnityEngine.Object.DestroyImmediate(c);
            }
            bin.localPosition = new Vector3(0f, 0.30f, 0f);
            bin.localRotation = Quaternion.Euler(0f, 24f, 0f);
            bin.localScale = new Vector3(0.58f, 0.30f, 0.58f);
            var binMr = bin.GetComponent<MeshRenderer>();
            if (binMr != null) { binMr.sharedMaterial = metal; binMr.shadowCastingMode = ShadowCastingMode.On; }

            // 桶口一圈焦黑沿，读起来像「烧穿的废纸桶」而不是凭空一团火。
            Boxing(story, "BinRim", new Vector3(0f, 0.605f, 0f), new Vector3(0.66f, 0.025f, 0.66f), charMat, false);

            // 纸箱：火源东侧，半开、被引燃。
            Boxing(story, "CardboardBox", new Vector3(-0.62f, 0.19f, 0.46f),
                new Vector3(0.52f, 0.38f, 0.44f), cardboard, false);
            Boxing(story, "CardboardFlap", new Vector3(-0.62f, 0.39f, 0.68f),
                new Vector3(0.48f, 0.03f, 0.30f), cardboard, false);

            // 散落打印纸：靠火源一圈，部分已焦黑。
            Vector3[] paperPos =
            {
                new Vector3(0.44f, 0.012f, 0.20f), new Vector3(0.30f, 0.010f, -0.38f),
                new Vector3(-0.44f, 0.011f, 0.14f), new Vector3(-0.28f, 0.010f, -0.46f),
                new Vector3(0.10f, 0.012f, 0.58f), new Vector3(-0.54f, 0.010f, -0.22f)
            };
            for (int i = 0; i < paperPos.Length; i++)
            {
                Boxing(story, "CasePaper" + i, paperPos[i],
                    new Vector3(0.30f, 0.006f, 0.22f), i % 3 == 0 ? charMat : paper, false);
                story.Find("CasePaper" + i).localRotation = Quaternion.Euler(0f, 12f + i * 27f, 0f);
            }

            // 地面焦痕：不规则的扁平圆盘，强化「这是独立起火点」。
            Transform scorch = story.Find("Scorch");
            if (scorch == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = "Scorch";
                scorch = go.transform;
                scorch.SetParent(story, false);
                var c = go.GetComponent<Collider>();
                if (c != null) UnityEngine.Object.DestroyImmediate(c);
            }
            scorch.localPosition = new Vector3(0f, 0.008f, 0.05f);
            scorch.localRotation = Quaternion.identity;
            scorch.localScale = new Vector3(1.15f, 0.004f, 0.95f);
            var sm = scorch.GetComponent<MeshRenderer>();
            if (sm != null) sm.sharedMaterial = charMat;

            Debug.Log("[Setup] ✔ 情景 1 独立火场：废纸桶 + 纸箱 + 6 张散落打印纸 @ "
                      + worldPos.ToString("F2") + "（与电气/纸张/茶水间三套情景分开）");
        }

        /// <summary>情景起火点的冒烟粒子（开始演练即播放）。</summary>
        static ParticleSystem EnsureScenarioSmoke(string name, Vector3 pos, Color color, float rate)
        {
            var go = GameObject.Find(name);
            if (go == null) go = new GameObject(name);
            go.transform.SetParent(null, true);
            go.transform.position = pos;
            var ps = go.GetComponent<ParticleSystem>();
            if (ps == null) ps = go.AddComponent<ParticleSystem>();
            ConfigureSmoke(ps, color, rate: rate, speed: 0.55f, size: 1.05f, life: 3.2f, additive: false, radius: 0.16f);
            ps.name = name;
            return ps;
        }

        /// <summary>每套情景一条独立的房间烟雾区（SmokeZone 一旦 Build 过就复用旧发射点，不能共用）。</summary>
        static SmokeZone EnsureRoomSmoke(string name, Vector3 start, Vector3 end, int emitters, float rate)
        {
            var go = GameObject.Find(name);
            if (go == null) go = new GameObject(name);
            var zone = go.GetComponent<SmokeZone>();
            if (zone == null) zone = go.AddComponent<SmokeZone>();
            // 第 40 轮：发射点数量/位置改了，先把上一次在 Play 模式里生成的旧发射器清掉，
            // 否则 SmokeZone 会认为「已 Build 过」而一直用旧的 4 个点。
            ClearSmokeEmitters(zone.transform);
            zone.emitterCount = emitters;
            zone.start = start;
            zone.end = end;
            zone.floorClearance = 1.00f;
            zone.particleSize = 0.90f;
            zone.ratePerSecond = rate;
            return zone;
        }

        /// <summary>
        /// 第 40 轮：安全出口「门内 → 门外」烟雾扩散组件（幂等，重复调用只更新引用）。
        /// </summary>
        static void EnsureDoorSmokeSpread()
        {
            var door = UnityEngine.Object.FindFirstObjectByType<ExitDoor>();
            if (door == null)
            {
                Debug.LogWarning("[Setup] 场景里没有 ExitDoor，跳过门口烟雾扩散");
                return;
            }
            var go = GameObject.Find("DoorSmokeSpread");
            if (go == null) go = new GameObject("DoorSmokeSpread");
            var d = go.GetComponent<DoorSmokeSpread>();
            if (d == null) d = go.AddComponent<DoorSmokeSpread>();
            d.door = door;
            // 场景里已有组件会保留旧序列化值，这里显式写一遍，保证「门内 → 门外」覆盖到位
            d.insideStart = -1.6f;
            d.outsideEnd = 7.0f;
            d.emitterCount = 9;
            d.layerHeight = 1.05f;
            d.driftSpeed = 1.60f;
            d.ratePerSecond = 18f;
            d.particleSize = 2.60f;
            for (int i = go.transform.childCount - 1; i >= 0; i--)
            {
                var c = go.transform.GetChild(i);
                if (c != null && c.name.StartsWith("DoorSmoke_"))
                    UnityEngine.Object.DestroyImmediate(c.gameObject);
            }
            UnityEditor.EditorUtility.SetDirty(go);
            Debug.Log("[Setup] ✔ 门口烟雾扩散 DoorSmokeSpread 已挂到 ExitDoor（门解锁后自动起烟）");
        }

        /// <summary>清掉烟雾区里上一次运行留下的发射点子物体。</summary>
        static void ClearSmokeEmitters(Transform zone)
        {
            if (zone == null) return;
            for (int i = zone.childCount - 1; i >= 0; i--)
            {
                var c = zone.GetChild(i);
                if (c != null && (c.name.StartsWith("Smoke_") || c.name.StartsWith("DoorSmoke_")))
                    UnityEngine.Object.DestroyImmediate(c.gameObject);
            }
        }

        /// <summary>出生点：位置 + 朝向设备（yaw 取水平朝向）。</summary>
        static Transform EnsureSpawn(Transform parent, string name, Vector3 pos, Vector3 lookAt)
        {
            var t = parent.Find(name);
            if (t == null)
            {
                var go = new GameObject(name);
                t = go.transform;
                t.SetParent(parent, false);
            }
            Vector3 dir = lookAt - pos;
            dir.y = 0f;
            t.position = pos;
            t.rotation = dir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(dir) : Quaternion.identity;
            return t;
        }

        /// <summary>子物体方块（设备面板、指示灯这类纯装饰件）。</summary>
        static Transform EnsureChildCube(Transform parent, string name, Vector3 localPos, Vector3 localScale,
                                         string matPath, Color color, float smoothness, Color? emission = null)
        {
            var t = parent.Find(name);
            if (t == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                var col = go.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
                t = go.transform;
                t.SetParent(parent, false);
            }
            t.localPosition = localPos;
            t.localRotation = Quaternion.identity;
            t.localScale = localScale;
            var mr = t.GetComponent<MeshRenderer>();
            if (mr != null)
                mr.sharedMaterial = EnsureSetupMaterial(matPath, color, smoothness, emission);
            return t;
        }

        /// <summary>
        /// 第 50 轮：给一个火源克隆添加「多簇火焰 + 多股烟」装饰。
        /// offsets 是世界坐标偏移（米），函数内部按火源根节点缩放换算成局部位移，
        /// 这样同一套参数用在设备火（×0.55）、纸张火（×0.26）、茶水间火（×0.38）都不会挤成一团。
        /// 装饰只复制粒子系统，不复制 FireSource，也不登记到 FireSource.particles；
        /// 主火熄灭时由 ClearFlame 统一停掉全部子粒子。
        /// </summary>
        static void AddFireDecor(GameObject root, string tag, Vector3[] flameOffsets, Vector3[] smokeOffsets,
                                 float flameScale)
        {
            if (root == null) return;
            float s = Mathf.Max(0.01f, root.transform.localScale.x);
            var flameTpl = FindDecorParticle(root, "Fire");
            var smokeTpl = FindDecorParticle(root, "Smoke");

            for (int i = root.transform.childCount - 1; i >= 0; i--)
            {
                var c = root.transform.GetChild(i);
                if (c != null && (c.name.StartsWith("FlameDecor_" + tag) || c.name.StartsWith("SmokeDecor_" + tag)))
                    UnityEngine.Object.DestroyImmediate(c.gameObject);
            }

            if (flameTpl != null && flameOffsets != null)
            {
                for (int i = 0; i < flameOffsets.Length; i++)
                {
                    var off = flameOffsets[i];
                    var go = UnityEngine.Object.Instantiate(flameTpl.gameObject, root.transform);
                    go.name = "FlameDecor_" + tag + "_" + (i + 1);
                    go.transform.localPosition = new Vector3(off.x / s, off.y / s, off.z / s);
                    go.transform.localRotation = Quaternion.identity;
                    go.transform.localScale = flameTpl.transform.localScale * flameScale;
                    var ps = go.GetComponent<ParticleSystem>();
                    if (ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }

            if (smokeTpl != null && smokeOffsets != null)
            {
                for (int i = 0; i < smokeOffsets.Length; i++)
                {
                    var off = smokeOffsets[i];
                    var go = UnityEngine.Object.Instantiate(smokeTpl.gameObject, root.transform);
                    go.name = "SmokeDecor_" + tag + "_" + (i + 1);
                    go.transform.localPosition = new Vector3(off.x / s, off.y / s, off.z / s);
                    go.transform.localRotation = Quaternion.identity;
                    go.transform.localScale = smokeTpl.transform.localScale * (flameScale * 1.15f);
                    var ps = go.GetComponent<ParticleSystem>();
                    if (ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }

            UnityEditor.EditorUtility.SetDirty(root);
            Debug.Log("[Setup] ✔ 火焰装饰 " + tag + "：+" + (flameOffsets != null ? flameOffsets.Length : 0)
                      + " 簇火 / +" + (smokeOffsets != null ? smokeOffsets.Length : 0) + " 股烟");
        }

        static ParticleSystem FindDecorParticle(GameObject root, string keyword)
        {
            foreach (var p in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (p == null || p.transform == root.transform) continue;
                if (p.name.IndexOf(keyword, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (keyword == "Fire" && p.name.IndexOf("Smoke", System.StringComparison.OrdinalIgnoreCase) >= 0) continue;
                return p;
            }
            return null;
        }

        /// <summary>
        /// 第 50 轮：情景一「电气机柜起火」的现场叙事：
        /// 机柜紧贴北墙总闸下方 → 供电电缆从机柜顶部接到总闸 → 柜脚电缆短路引燃纸箱与散落文件 →
        /// 地面留下灼烧痕迹。这样起火点不是凭空摆在走道中间，玩家一眼能读懂「为什么这里起火」。
        /// 所有道具都是纯视觉（无碰撞体），不挡逃生路线。
        /// </summary>
        static void SetupScenario1FireStory(Vector3 devicePos, Transform cabinet)
        {
            // 1) 供电电缆：机柜顶部 → 墙上总闸
            var cableGo = GameObject.Find("PowerCable");
            if (cableGo == null) cableGo = new GameObject("PowerCable");
            var lr = cableGo.GetComponent<LineRenderer>();
            if (lr == null) lr = cableGo.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 3;
            lr.SetPosition(0, new Vector3(devicePos.x + 0.18f, 1.04f, devicePos.z + 0.20f));
            lr.SetPosition(1, new Vector3(devicePos.x + 0.18f, 0.80f, devicePos.z + 0.46f));
            lr.SetPosition(2, new Vector3(devicePos.x + 0.18f, 1.06f, 3.58f));
            lr.widthMultiplier = 0.035f;
            lr.numCapVertices = 4;
            lr.numCornerVertices = 4;
            lr.sharedMaterial = EnsureSetupMaterial("Assets/Materials/PowerCableMat.mat",
                new Color(0.045f, 0.045f, 0.055f), 0.15f);
            lr.shadowCastingMode = ShadowCastingMode.Off;

            // 2) 柜脚灼烧痕迹 + 纸箱残骸
            var scorch = GameObject.Find("CabinetScorch");
            if (scorch == null)
            {
                scorch = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                scorch.name = "CabinetScorch";
                var c = scorch.GetComponent<Collider>();
                if (c != null) UnityEngine.Object.DestroyImmediate(c);
            }
            scorch.transform.position = new Vector3(devicePos.x + 0.12f, 0.022f, devicePos.z + 0.10f);
            scorch.transform.rotation = Quaternion.identity;
            scorch.transform.localScale = new Vector3(0.72f, 0.006f, 0.64f);
            var smr = scorch.GetComponent<MeshRenderer>();
            if (smr != null)
            {
                smr.sharedMaterial = EnsureSetupMaterial("Assets/Materials/ScorchMat.mat",
                    new Color(0.055f, 0.045f, 0.040f), 0.05f);
                smr.shadowCastingMode = ShadowCastingMode.Off;
            }

            var box = GameObject.Find("CharredBox");
            if (box == null)
            {
                box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                box.name = "CharredBox";
                var c = box.GetComponent<Collider>();
                if (c != null) UnityEngine.Object.DestroyImmediate(c);
            }
            box.transform.position = new Vector3(devicePos.x + 0.58f, 0.17f, devicePos.z + 0.10f);
            box.transform.rotation = Quaternion.Euler(0f, 18f, 0f);
            box.transform.localScale = new Vector3(0.40f, 0.32f, 0.34f);
            var bmr = box.GetComponent<MeshRenderer>();
            if (bmr != null)
            {
                bmr.sharedMaterial = EnsureSetupMaterial("Assets/Materials/CharredBoxMat.mat",
                    new Color(0.14f, 0.095f, 0.060f), 0.08f);
                bmr.shadowCastingMode = ShadowCastingMode.On;
            }

            // 3) 散落文件：从桌面被气流吹落到机柜脚边，让「纸张也是燃料」有画面依据
            var debris = GameObject.Find("ScatteredPapers");
            if (debris != null) UnityEngine.Object.DestroyImmediate(debris);
            debris = new GameObject("ScatteredPapers");
            debris.transform.SetParent(null, true);
            var paperMat = EnsureSetupMaterial("Assets/Materials/ScorchPaperMat.mat",
                new Color(0.72f, 0.68f, 0.58f), 0.25f);
            Vector3[] paperPositions =
            {
                new Vector3(devicePos.x + 0.36f, 0.045f, devicePos.z + 0.26f),
                new Vector3(devicePos.x + 0.78f, 0.040f, devicePos.z + 0.02f),
                new Vector3(devicePos.x + 0.42f, 0.038f, devicePos.z - 0.17f),
                new Vector3(devicePos.x + 0.92f, 0.042f, devicePos.z + 0.20f),
                new Vector3(devicePos.x - 0.20f, 0.040f, devicePos.z - 0.28f)
            };
            for (int i = 0; i < paperPositions.Length; i++)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.name = "ScatteredPaper_" + (i + 1);
                var pc = p.GetComponent<Collider>();
                if (pc != null) UnityEngine.Object.DestroyImmediate(pc);
                p.transform.SetParent(debris.transform, true);
                p.transform.position = paperPositions[i];
                p.transform.rotation = Quaternion.Euler(0f, i * 23f - 20f, 0f);
                p.transform.localScale = new Vector3(0.21f, 0.004f, 0.29f);
                var pr = p.GetComponent<MeshRenderer>();
                if (pr != null) pr.sharedMaterial = paperMat;
            }

            // 4) 机柜侧面加一块「线路过载」警示小牌，起火原因可视化
            var tag = GameObject.Find("CabinetWarningTag");
            if (tag == null) tag = new GameObject("CabinetWarningTag");
            tag.transform.position = cabinet != null
                ? cabinet.position + new Vector3(0.22f, 0.35f, -0.30f)
                : new Vector3(devicePos.x + 0.22f, 0.88f, devicePos.z - 0.30f);
            tag.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            var tagText = tag.GetComponent<TextMesh>();
            if (tagText == null) tagText = tag.AddComponent<TextMesh>();
            tagText.text = "线路过载\nOVERLOAD";
            tagText.fontSize = 48;
            tagText.characterSize = 0.012f;
            tagText.anchor = TextAnchor.MiddleCenter;
            tagText.alignment = TextAlignment.Center;
            tagText.color = new Color(0.95f, 0.72f, 0.22f);
            Debug.Log("[Setup] ✔ 情景一火场规划：供电电缆 + 柜脚纸箱 + 散落文件 + 灼烧痕迹 + 过载标牌");
        }

        /// <summary>第 50 轮：情景二纸张火的现场补充——焦黑桌面、散落纸张、烧焦档案夹。</summary>
        static void SetupScenario2FireStory(Vector3 firePos)
        {
            var scorch = GameObject.Find("PaperScorch");
            if (scorch == null)
            {
                scorch = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                scorch.name = "PaperScorch";
                var c = scorch.GetComponent<Collider>();
                if (c != null) UnityEngine.Object.DestroyImmediate(c);
            }
            scorch.transform.position = new Vector3(firePos.x, 0.962f, firePos.z);
            scorch.transform.localScale = new Vector3(0.52f, 0.004f, 0.46f);
            var smr = scorch.GetComponent<MeshRenderer>();
            if (smr != null)
            {
                smr.sharedMaterial = EnsureSetupMaterial("Assets/Materials/PaperScorchMat.mat",
                    new Color(0.075f, 0.052f, 0.038f), 0.05f);
                smr.shadowCastingMode = ShadowCastingMode.Off;
            }

            var debris = GameObject.Find("PaperFireDebris");
            if (debris != null) UnityEngine.Object.DestroyImmediate(debris);
            debris = new GameObject("PaperFireDebris");
            var matWhite = EnsureSetupMaterial("Assets/Materials/PaperFireSheetMat.mat",
                new Color(0.78f, 0.74f, 0.63f), 0.3f);
            var matChar = EnsureSetupMaterial("Assets/Materials/PaperFireCharMat.mat",
                new Color(0.18f, 0.12f, 0.07f), 0.08f);
            for (int i = 0; i < 5; i++)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.name = "PaperFireSheet_" + (i + 1);
                var pc = p.GetComponent<Collider>();
                if (pc != null) UnityEngine.Object.DestroyImmediate(pc);
                p.transform.SetParent(debris.transform, true);
                float ang = i * 31f;
                p.transform.position = new Vector3(firePos.x + Mathf.Cos(ang * Mathf.Deg2Rad) * (0.28f + 0.08f * i),
                    0.958f, firePos.z + Mathf.Sin(ang * Mathf.Deg2Rad) * (0.24f + 0.06f * i));
                p.transform.rotation = Quaternion.Euler(0f, ang, 0f);
                p.transform.localScale = new Vector3(0.20f, 0.004f, 0.28f);
                var pr = p.GetComponent<MeshRenderer>();
                if (pr != null) pr.sharedMaterial = i < 2 ? matChar : matWhite;
            }

            var folder = GameObject.Find("CharredFolder");
            if (folder == null)
            {
                folder = GameObject.CreatePrimitive(PrimitiveType.Cube);
                folder.name = "CharredFolder";
                var fc = folder.GetComponent<Collider>();
                if (fc != null) UnityEngine.Object.DestroyImmediate(fc);
            }
            folder.transform.position = new Vector3(firePos.x + 0.50f, 0.985f, firePos.z - 0.20f);
            folder.transform.rotation = Quaternion.Euler(0f, -22f, 0f);
            folder.transform.localScale = new Vector3(0.30f, 0.045f, 0.24f);
            var fr = folder.GetComponent<MeshRenderer>();
            if (fr != null) fr.sharedMaterial = matChar;
            Debug.Log("[Setup] ✔ 情景二火场规划：焦黑桌面 + 5 张散落纸 + 烧焦档案夹");
        }

        /// <summary>把克隆出来的火焰整理成「可点燃 / 可锁定 / 血量归零」的新火源。</summary>
        static FireSource PrepareFireClone(GameObject go, bool locked, bool startUnlit)
        {
            // 先取组件再删碰撞体：DestroyImmediate 后同帧拿到的是待销毁对象
            var fires = go.GetComponentsInChildren<FireSource>(true);
            var rootFire = go.GetComponent<FireSource>();
            foreach (var extra in fires)
                if (extra != rootFire) UnityEngine.Object.DestroyImmediate(extra);

            int removed = 0;
            foreach (var c in go.GetComponentsInChildren<Collider>(true))
            {
                UnityEngine.Object.DestroyImmediate(c);
                removed++;
            }
            if (removed > 0) Debug.Log("[Setup] 火焰克隆体移除 " + removed + " 个碰撞体（模板的 8.7 米盒子会把刚体顶飞）");

            if (rootFire == null) rootFire = go.AddComponent<FireSource>();
            rootFire.onExtinguished.RemoveAllListeners();       // 不能继承模板的事件表
            rootFire.progress01 = 0f;
            rootFire.extinguishThreshold = 2.2f;
            rootFire.startUnlit = startUnlit;
            rootFire.igniteFromStartScreen = false;
            rootFire.extinguishLocked = locked;
            rootFire.lockHint = "火焰仍带电，先切断电源！";
            if (rootFire.particles == null || rootFire.particles.Length == 0)
                rootFire.particles = go.GetComponentsInChildren<ParticleSystem>(true);

            // 火光：克隆可能没带 Light，补一盏（否则室内火焰只亮一点粒子）
            if (rootFire.fireLight == null)
            {
                var lgo = go.transform.Find("FireLight");
                if (lgo == null)
                {
                    var t = new GameObject("FireLight").transform;
                    t.SetParent(go.transform, false);
                    t.localPosition = new Vector3(0f, 0.18f, 0f);
                    lgo = t;
                }
                var light = lgo.GetComponent<Light>();
                if (light == null) light = lgo.gameObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.45f, 0.15f);
                light.intensity = 1.6f;
                light.range = 3.2f;
                light.shadows = LightShadows.None;
                rootFire.fireLight = light;
            }

            rootFire.PrepareAsUnlit();
            return rootFire;
        }

        /// <summary>配电箱：箱体 + 闸柄 + 指示灯 + 电弧火花 + 世界空间标签。</summary>
        static void BuildPowerBox(GameObject root, PowerSwitch powerSwitch)
        {
            // 箱体
            var body = root.transform.Find("Body");
            if (body == null)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                b.name = "Body";
                var bc = b.GetComponent<Collider>();
                if (bc != null) { bc.isTrigger = false; }
                body = b.transform;
                body.SetParent(root.transform, false);
            }
            body.localPosition = Vector3.zero;
            body.localRotation = Quaternion.identity;
            body.localScale = new Vector3(0.50f, 0.70f, 0.20f);
            var bmr = body.GetComponent<MeshRenderer>();
            if (bmr != null)
                bmr.sharedMaterial = EnsureSetupMaterial("Assets/Materials/PowerBoxMat.mat",
                    new Color(0.55f, 0.57f, 0.60f), 0.45f);

            // 闸柄：pivot 在箱体正面顶部，切断时向下扳
            var leverPivot = root.transform.Find("LeverPivot");
            if (leverPivot == null)
            {
                var lp = new GameObject("LeverPivot").transform;
                lp.SetParent(root.transform, false);
                leverPivot = lp;
            }
            leverPivot.localPosition = new Vector3(0f, 0.16f, -0.115f);
            leverPivot.localRotation = Quaternion.identity;
            var lever = leverPivot.Find("Lever");
            if (lever == null)
            {
                var l = GameObject.CreatePrimitive(PrimitiveType.Cube);
                l.name = "Lever";
                var lc = l.GetComponent<Collider>();
                if (lc != null) UnityEngine.Object.DestroyImmediate(lc);
                lever = l.transform;
                lever.SetParent(leverPivot, false);
            }
            lever.localPosition = new Vector3(0f, -0.13f, 0f);
            lever.localScale = new Vector3(0.075f, 0.26f, 0.075f);
            var lmr = lever.GetComponent<MeshRenderer>();
            if (lmr != null)
                lmr.sharedMaterial = EnsureSetupMaterial("Assets/Materials/PowerLeverMat.mat",
                    new Color(0.92f, 0.55f, 0.16f), 0.5f);

            // 指示灯
            var lampT = root.transform.Find("IndicatorLight");
            if (lampT == null)
            {
                var t = new GameObject("IndicatorLight").transform;
                t.SetParent(root.transform, false);
                lampT = t;
            }
            lampT.localPosition = new Vector3(0.17f, 0.24f, -0.115f);
            var lamp = lampT.GetComponent<Light>();
            if (lamp == null) lamp = lampT.gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.28f, 0.18f);
            lamp.intensity = 1.4f;
            lamp.range = 1.0f;
            lamp.shadows = LightShadows.None;

            // 电弧火花
            var sparkT = root.transform.Find("Sparks");
            if (sparkT == null)
            {
                var t = new GameObject("Sparks").transform;
                t.SetParent(root.transform, false);
                sparkT = t;
            }
            sparkT.localPosition = new Vector3(0.19f, 0.05f, -0.14f);
            var sparkPs = sparkT.GetComponent<ParticleSystem>();
            if (sparkPs == null) sparkPs = sparkT.gameObject.AddComponent<ParticleSystem>();
            ConfigureSmoke(sparkPs, new Color(1f, 0.72f, 0.22f, 0.95f),
                rate: 14f, speed: 0.35f, size: 0.10f, life: 0.55f, additive: true, radius: 0.02f);

            // 世界空间标签（始终朝相机）
            // 注意：给普通 GameObject 加 Canvas 会把 Transform 替换成 RectTransform，
            // 缓存的 Transform 引用当场失效（MissingReferenceException），所以必须一开始就用 RectTransform 创建。
            var canvasGo = root.transform.Find("LabelCanvas");
            GameObject labelGo = canvasGo != null ? canvasGo.gameObject : null;
            if (labelGo == null)
            {
                labelGo = new GameObject("LabelCanvas", typeof(RectTransform));
                labelGo.transform.SetParent(root.transform, false);
            }
            var canvasRt = (RectTransform)labelGo.transform;
            canvasRt.localPosition = new Vector3(0f, 0.52f, -0.16f);
            canvasRt.localScale = Vector3.one * 0.0014f;
            var canvas = labelGo.GetComponent<Canvas>();
            if (canvas == null) canvas = labelGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 12;
            canvasRt.sizeDelta = new Vector2(360f, 110f);

            var bgGo = labelGo.transform.Find("Bg") != null ? labelGo.transform.Find("Bg").gameObject : null;
            if (bgGo == null)
            {
                bgGo = new GameObject("Bg", typeof(RectTransform));
                bgGo.transform.SetParent(labelGo.transform, false);
            }
            var bg = bgGo.GetComponent<Image>();
            if (bg == null) bg = bgGo.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.08f, 0.10f, 0.86f);
            var bgRt = (RectTransform)bgGo.transform;
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            var textGo = labelGo.transform.Find("Label") != null ? labelGo.transform.Find("Label").gameObject : null;
            if (textGo == null)
            {
                textGo = new GameObject("Label", typeof(RectTransform));
                textGo.transform.SetParent(labelGo.transform, false);
            }
            var text = textGo.GetComponent<Text>();
            if (text == null) text = textGo.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null) text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.text = powerSwitch.promptText;
            text.fontSize = 34;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(1f, 0.85f, 0.35f);
            var textRt = (RectTransform)textGo.transform;
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(8f, 4f);
            textRt.offsetMax = new Vector2(-8f, -4f);

            powerSwitch.lever = leverPivot;
            powerSwitch.indicator = lamp;
            powerSwitch.sparks = sparkPs;
            powerSwitch.labelCanvas = canvas;
            powerSwitch.labelText = text;
            powerSwitch.maxInteractDistance = 4f;
            var boxAudio = root.GetComponent<AudioSource>();
            if (boxAudio == null) boxAudio = root.AddComponent<AudioSource>();
            boxAudio.playOnAwake = false;
            powerSwitch.audioSource = boxAudio;
            powerSwitch.cutClip = Resources.Load<AudioClip>("Sounds/SFX/ui_click");
        }

        /// <summary>统一配置一团烟 / 火花（循环、世界空间、柔边贴图资产）。</summary>
        static void ConfigureSmoke(ParticleSystem ps, Color color, float rate, float speed,
                                   float size, float life, bool additive, float radius)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 5f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startColor = color;
            main.maxParticles = 220;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = rate;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 14f;
            shape.radius = radius;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(color.a, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);

            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.7f, 1f, 1.35f));

            string assetName = additive ? "FxSpark" : "FxSmoke";
            var mat = EnsureParticleMaterialAsset(assetName, additive);
            var pr = ps.GetComponent<ParticleSystemRenderer>();
            if (pr == null) pr = ps.gameObject.AddComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.sharedMaterial = mat;
            pr.shadowCastingMode = ShadowCastingMode.Off;
            pr.receiveShadows = false;
        }

        /// <summary>柔边粒子材质 + 贴图存成资产（否则保存场景后引用丢失变成方块/黑块）。</summary>
        static Material EnsureParticleMaterialAsset(string name, bool additive)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials"))
                AssetDatabase.CreateFolder("Assets", "Materials");

            string texPath = "Assets/Materials/" + name + "_Tex.asset";
            string matPath = "Assets/Materials/" + name + ".mat";

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex == null)
            {
                tex = SmokeZone.CreateSoftTexture();
                tex.name = name + "_Tex";
                AssetDatabase.CreateAsset(tex, texPath);
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = SmokeZone.CreateParticleMaterial(tex, additive);
                mat.name = name;
                AssetDatabase.CreateAsset(mat, matPath);
            }
            return mat;
        }

        /// <summary>
        /// 第37轮：三面采光窗。把三处墙面改成「窗洞 + 窗框 + 玻璃 + 窗外天光板」，
        /// 并在窗洞内侧加日光点光源；每个窗再绑一个 WindowSmoke，只有对应火源燃烧时才向外排烟。
        ///   · 北窗 x=-3.65（电气设备上方）
        ///   · 东窗 z=-1.20（茶水间旁，利用第25轮补的走廊东墙开洞）
        /// 第43轮：西窗（纸张火正背后）按玩家反馈改回整块实墙，只剩北/东两扇窗。
        /// </summary>
        static void SetupWindowOpenings(FireSource deviceFire, FireSource paperFire, FireSource pantryFire)
        {
            var old = GameObject.Find("OfficeWindows");
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
            var root = new GameObject("OfficeWindows");
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            var wallMat = EnsureSetupMaterial("Assets/Materials/OfficeWallMat.mat",
                new Color(0.855f, 0.845f, 0.805f), 0.10f);
            var frameMat = EnsureSetupMaterial("Assets/Materials/WindowFrameMat.mat",
                new Color(0.26f, 0.28f, 0.30f), 0.45f);
            var skyMat = EnsureSetupMaterial("Assets/Materials/WindowSkyMat.mat",
                new Color(0.72f, 0.86f, 0.97f), 0.1f,
                emission: new Color(0.78f, 0.90f, 1f) * 1.45f);
            var glassMat = EnsureWindowGlassMaterial();

            // ---- 北窗：第 46 轮按玩家要求「不行就直接删掉」——整扇窗连窗框/玻璃/天光板/日光灯一起去掉 ----
            // 第 43~45 轮四次修这扇窗的闪烁（撤窗烟、改玻璃队列、玻璃改哑光、设备区烟退离窗前）都没让玩家满意。
            // 这扇窗紧挨电源总闸、玩家每次走到北墙都会正对它，任何半透明叠加或高光抖动都会被放大。
            // 本轮直接封成整块实墙：原墙（带窗洞）停用，x -4.75~-2.75 用均匀 OfficeWallMat 补满 0~3 米，
            // 与隔壁墙同厚 0.39 米；不生成 Window_North，因此也不会有玻璃、天光板、Daylight_North 点光。
            var northTarget = GameObject.Find("wall_standard_wood_alt_3 (1)");
            if (northTarget != null) northTarget.SetActive(false);
            Boxing(root.transform, "WindowWall_North_Solid",
                new Vector3(-3.75f, 1.50f, 3.995f), new Vector3(2.0f, 3.0f, 0.39f), wallMat, true);

            // ---- 西墙：第 43 轮按需求改回「实墙」 ----
            // 纸张起火点 (-5.71, 1.06, -4.54) 正好贴着这面西墙，原来是开的窗洞（z -5.15~-4.05），
            // 玩家站到桌前看纸张火时，火背后就是一块灰蓝天光，很容易被当成「墙上缺了一块」。
            // 现在把 z -6~-4 段整块补满（0.39 米厚，与原墙同材质），窗构件（窗框/玻璃/天光板/
            // 采光点光/窗内排烟）一并去掉，纸张火背后的墙面完整连续。
            var westTarget = GameObject.Find("wall_standard_wood_alt_1 (4)");
            MatRef westRef = CaptureWall(westTarget, wallMat);
            BuildSolidWall(root.transform, "WindowWall_West_Solid", westRef.mat,
                Axis.X, xWall: -6.755f, zWall: 0f, thickness: 0.39f,
                uMin: -6.0f, uMax: -4.0f, yMin: 0f, yMax: 3.0f);

            // ---- 第 44 轮补充：西墙 z -4.00~0.00 整段是空的 ----
            // 全向漏光扫描（Round44Gap）发现：玩家站在出生点 Spawn01(-5.95,1.62,-1.95) 朝西/西北看，
            // 屏幕 18%~19% 是天空盒、真透空 95%~100% —— 因为原墙 wall_standard_wood_alt_1 的
            // (1) z -2~0 与 (4) z -6~-4 两段都是 inactive，(4) 已由 WindowWall_West_Solid 覆盖，
            // 但 z -4~0 这 4 米一直没有墙。这里按原墙厚度补齐，让西侧从 z -8 到 +4 连续。
            // 材质用场景通用的 OfficeWallMat（均匀浅灰）。
            // 不能拿 wall_standard_wood_alt_1 的 sharedMaterial —— 那是 palette 调色板贴图，
            // 原墙靠 UV 偏移只显示其中一块颜色，新 cube 铺满整张图会变成一整面彩色格子。
            // 也不能用 CaptureWall：它会 SetActive(false) 把原墙停用，等于又开一个 2 米洞。
            BuildSolidWall(root.transform, "WallWest_MidFill", wallMat,
                Axis.X, xWall: -6.755f, zWall: 0f, thickness: 0.39f,
                uMin: -4.0f, uMax: 0.0f, yMin: 0f, yMax: 3.0f);

            // ---- 第 44 轮：纸张起火点背后的墙只砌到 1.75 米 ----
            // 纸张火 (-5.71, 1.06, -4.54) 背后是 wall_small (2)：x -6.75~-4.75、z≈-5.0、高只有 1.75 米
            // 的半高隔断。火苗上方 1.75~3.00 米整段是透空的，玩家站在桌前看纸火时，
            // 火上方直接透出远处/天光 —— 这就是反复反馈的「纸张起火那块的墙壁缺了」。
            // 这里按同一块隔板的材质把它补到天花板（3.00 米），墙面上沿与原有墙齐平。
            var paperBack = GameObject.Find("wall_small (2)");
            Material paperBackMat = wallMat;
            if (paperBack != null)
            {
                var mr = paperBack.GetComponent<MeshRenderer>();
                if (mr != null && mr.sharedMaterial != null) paperBackMat = mr.sharedMaterial;
            }
            BuildSolidWall(root.transform, "PaperWall_BackUpper", paperBackMat,
                Axis.Z, xWall: 0f, zWall: -5.00f, thickness: 0.12f,
                uMin: -6.75f, uMax: -4.75f, yMin: 1.75f, yMax: 3.00f);

            // 同一道隔断的东半段 wall_small (3)（x -2.75~-0.75、z≈-5.0）也只有 1.75 米高。
            // 玩家从大厅/纸火桌东侧往南看，这段墙顶上同样透出天空盒（实测 g44v_paper_far 右上角
            // 的浅蓝就是它）。两段补齐后，纸张起火房间南侧除中间 2 米通道外整面封到 3 米。
            var paperBackEast = GameObject.Find("wall_small (3)");
            Material paperBackEastMat = paperBackMat;
            if (paperBackEast != null)
            {
                var mr = paperBackEast.GetComponent<MeshRenderer>();
                if (mr != null && mr.sharedMaterial != null) paperBackEastMat = mr.sharedMaterial;
            }
            BuildSolidWall(root.transform, "PaperWall_BackUpperEast", paperBackEastMat,
                Axis.Z, xWall: 0f, zWall: -5.00f, thickness: 0.12f,
                uMin: -2.75f, uMax: -0.75f, yMin: 1.75f, yMax: 3.00f);

            // ---- 东窗：第25轮补的走廊东墙开洞，正对茶水间 ----
            var eastTarget = GameObject.Find("Wall_CorridorEast");
            MatRef eastRef = CaptureWall(eastTarget, wallMat);
            // 第39轮：东墙南段（z -4.00~-2.45）原本是一大片空白灰墙，灭火器 03 挪到这一段后
            // 仍显得空。把南段单独重建，并在 z=-3.33 开第二扇窗（窗台 1.30 米，瓶在窗下 0.16 米），
            // 既封住空白墙面，也给茶水间南侧补一块真实采光。
            BuildWallAroundOpening(root.transform, "WindowWall_East_North", eastRef.mat,
                Axis.X, xWall: 7.15f, zWall: 0f, thickness: 0.20f,
                uMin: -2.45f, uMax: 0.10f, openMin: -1.90f, openMax: -0.55f,
                yMin: 0f, yMax: 3.0f, openBottom: 1.30f, openTop: 2.40f);
            BuildWallAroundOpening(root.transform, "WindowWall_East_South", eastRef.mat,
                Axis.X, xWall: 7.15f, zWall: 0f, thickness: 0.20f,
                uMin: -4.00f, uMax: -2.45f, openMin: -3.68f, openMax: -2.98f,
                yMin: 0f, yMax: 3.0f, openBottom: 1.30f, openTop: 2.40f);
            BuildWindowDressing(root.transform, "East", Axis.X, 7.15f, 0.20f,
                uCenter: -1.20f, width: 1.35f, yCenter: 1.85f, height: 1.10f,
                frameMat, glassMat, skyMat, inward: Vector3.left,
                outdoorBackdrop: false, smokeSource: pantryFire,
                // 第 43 轮：同北窗，排烟起点挪到东墙外表面之外（原 6.86 在窗内侧）。
                smokePos: new Vector3(7.42f, 1.90f, -1.20f), smokeOut: Vector3.right);
            BuildWindowDressing(root.transform, "EastSouth", Axis.X, 7.15f, 0.20f,
                uCenter: -3.33f, width: 0.70f, yCenter: 1.85f, height: 1.10f,
                frameMat, glassMat, skyMat, inward: Vector3.left,
                outdoorBackdrop: false, smokeSource: null,
                smokePos: new Vector3(6.86f, 1.90f, -3.33f), smokeOut: Vector3.right);

            Debug.Log("[Setup] ✔ 窗户/采光：东(x7.15,z-1.20)"
                      + " + 茶水间南侧补窗(x7.15,z-3.33，窗下放 03 号灭火器)"
                      + " + 窗框/玻璃/天光板 + 2 盏日光点光"
                      + "；第43轮西窗(x-6.755,z-4.60)已整面封成实墙"
                      + "；第46轮北窗（电源总闸旁）整扇删除，封成整块实墙(WindowWall_North_Solid)"
                      + "；纸张起火点背后墙(PaperWall_BackUpper)补齐到 3 米"
                      + "，同一道隔断东半段(PaperWall_BackUpperEast)也补齐");
        }

        enum Axis { X, Z }

        struct MatRef { public Material mat; }

        static MatRef CaptureWall(GameObject target, Material fallback)
        {
            Material mat = fallback;
            if (target != null)
            {
                var mr = target.GetComponent<MeshRenderer>();
                if (mr != null && mr.sharedMaterial != null) mat = mr.sharedMaterial;
                target.SetActive(false);   // 原墙整块停用，由下面的四块墙板重建
            }
            return new MatRef { mat = mat };
        }

        /// <summary>把一段墙面整块补成实心（第 43 轮：西墙纸张火一侧不再开窗）。</summary>
        static void BuildSolidWall(Transform parent, string name, Material mat, Axis axis,
            float xWall, float zWall, float thickness, float uMin, float uMax, float yMin, float yMax)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            AddWindowWallBox(root.transform, "Panel", axis, xWall, zWall,
                new Vector2((uMin + uMax) * 0.5f, (yMin + yMax) * 0.5f),
                new Vector2(uMax - uMin, yMax - yMin), thickness, mat);
        }

        /// <summary>把一面墙拆成「洞口四周」四块：下、上、左、右。洞口保持真正通空。</summary>
        static void BuildWallAroundOpening(Transform parent, string name, Material mat, Axis axis,
            float xWall, float zWall, float thickness,
            float uMin, float uMax, float openMin, float openMax,
            float yMin, float yMax, float openBottom, float openTop)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);

            float uMid = (uMin + uMax) * 0.5f;
            float uLen = uMax - uMin;
            float wallMidY = (yMin + yMax) * 0.5f;

            // 下方（从地面到窗台）
            AddWindowWallBox(root.transform, "Bottom", axis, xWall, zWall,
                new Vector2(uMid, (yMin + openBottom) * 0.5f),
                new Vector2(uLen, openBottom - yMin), thickness, mat);
            // 上方（窗顶到墙顶）
            AddWindowWallBox(root.transform, "Top", axis, xWall, zWall,
                new Vector2(uMid, (openTop + yMax) * 0.5f),
                new Vector2(uLen, yMax - openTop), thickness, mat);
            // 左侧（uMin → openMin）
            AddWindowWallBox(root.transform, "Left", axis, xWall, zWall,
                new Vector2((uMin + openMin) * 0.5f, (openBottom + openTop) * 0.5f),
                new Vector2(openMin - uMin, openTop - openBottom), thickness, mat);
            // 右侧（openMax → uMax）
            AddWindowWallBox(root.transform, "Right", axis, xWall, zWall,
                new Vector2((openMax + uMax) * 0.5f, (openBottom + openTop) * 0.5f),
                new Vector2(uMax - openMax, openTop - openBottom), thickness, mat);
        }

        /// <summary>在墙平面内放一块带碰撞的墙板。u 轴 = 墙面横向，v 轴 = 高度。</summary>
        static void AddWindowWallBox(Transform parent, string name, Axis axis,
            float xWall, float zWall, Vector2 uc, Vector2 size, float thickness, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            if (axis == Axis.X)
            {
                go.transform.position = new Vector3(xWall, uc.y, uc.x);
                go.transform.localScale = new Vector3(thickness, size.y, size.x);
            }
            else
            {
                go.transform.position = new Vector3(uc.x, uc.y, zWall);
                go.transform.localScale = new Vector3(size.x, size.y, thickness);
            }
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;
            var col = go.GetComponent<BoxCollider>();
            if (col != null) col.enabled = true;
        }

        /// <summary>窗框 + 玻璃 + 窗外天光板 + 室内日光点光源 + 窗口排烟。</summary>
        static void BuildWindowDressing(Transform parent, string tag, Axis axis,
            float wallPlane, float thickness, float uCenter, float width,
            float yCenter, float height, Material frameMat, Material glassMat, Material skyMat,
            Vector3 inward, bool outdoorBackdrop, FireSource smokeSource,
            Vector3 smokePos, Vector3 smokeOut)
        {
            var root = new GameObject("Window_" + tag);
            root.transform.SetParent(parent, false);

            float outwardSign = (axis == Axis.X)
                ? (inward.x > 0f ? -1f : 1f)     // inward=+X 表示房间在 +X，窗外在 -X
                : (inward.z > 0f ? -1f : 1f);
            float outwardPlane = axis == Axis.X ? wallPlane + outwardSign * thickness * 0.5f
                                                : wallPlane + outwardSign * thickness * 0.5f;

            // 窗框：上下左右四条，略微凸出墙面
            float frameDepth = thickness + 0.10f;
            AddDressingBox(root.transform, "Frame_Top", axis, wallPlane,
                uCenter, yCenter + height * 0.5f + 0.035f, width + 0.16f, 0.07f, frameDepth, frameMat);
            AddDressingBox(root.transform, "Frame_Bottom", axis, wallPlane,
                uCenter, yCenter - height * 0.5f - 0.035f, width + 0.16f, 0.07f, frameDepth, frameMat);
            AddDressingBox(root.transform, "Frame_Left", axis, wallPlane,
                uCenter - width * 0.5f - 0.035f, yCenter, 0.07f, height, frameDepth, frameMat);
            AddDressingBox(root.transform, "Frame_Right", axis, wallPlane,
                uCenter + width * 0.5f + 0.035f, yCenter, 0.07f, height, frameDepth, frameMat);

            // 玻璃：薄薄一片，半透明，能看见窗外天光
            AddDressingBox(root.transform, "Glass", axis, wallPlane,
                uCenter, yCenter, width - 0.04f, height - 0.04f, 0.035f, glassMat, collider: false);

            // 窗外天光板：给北/西窗一个亮的天空背景（东窗外面已有广场）
            if (outdoorBackdrop)
            {
                float backDist = 0.85f;
                if (axis == Axis.X)
                {
                    var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    b.name = "SkyBackdrop";
                    b.transform.SetParent(root.transform, false);
                    b.transform.position = new Vector3(wallPlane + outwardSign * backDist, yCenter, uCenter);
                    b.transform.localScale = new Vector3(0.05f, height + 0.9f, width + 0.9f);
                    var c = b.GetComponent<Collider>();
                    if (c != null) UnityEngine.Object.DestroyImmediate(c);
                    var mr = b.GetComponent<MeshRenderer>();
                    mr.sharedMaterial = skyMat;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                }
                else
                {
                    var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    b.name = "SkyBackdrop";
                    b.transform.SetParent(root.transform, false);
                    b.transform.position = new Vector3(uCenter, yCenter, wallPlane + outwardSign * backDist);
                    b.transform.localScale = new Vector3(width + 0.9f, height + 0.9f, 0.05f);
                    var c = b.GetComponent<Collider>();
                    if (c != null) UnityEngine.Object.DestroyImmediate(c);
                    var mr = b.GetComponent<MeshRenderer>();
                    mr.sharedMaterial = skyMat;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            // 室内日光：不投影，只把窗边一小片提亮
            var lightGo = new GameObject("Daylight_" + tag);
            lightGo.transform.SetParent(root.transform, false);
            Vector3 insidePos = axis == Axis.X
                ? new Vector3(wallPlane - outwardSign * 0.55f, yCenter, uCenter)
                : new Vector3(uCenter, yCenter, wallPlane - outwardSign * 0.55f);
            lightGo.transform.position = insidePos;
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.94f, 0.97f, 1f);
            light.intensity = 1.45f;
            light.range = 5.5f;
            light.shadows = LightShadows.None;

            // 窗洞排烟：粒子从室内侧出发，沿窗外方向飘，火灭后 WindowSmoke 自动停。
            // 第39轮：只有绑定火源的窗才建排烟；茶水间南侧补窗是采光窗，不再复制一套烟粒子。
            if (smokeSource != null)
            {
                var smokeGo = new GameObject("WindowSmoke_" + tag);
                smokeGo.transform.SetParent(root.transform, false);
                smokeGo.transform.position = smokePos;
                smokeGo.transform.rotation = Quaternion.LookRotation(smokeOut, Vector3.up);
                var ps = smokeGo.AddComponent<ParticleSystem>();
                // 第 40 轮：窗外排烟原来是 34/秒、0.24 米/秒 的慢喷，几乎看不出来。
                // 现在加大发射量、初速与粒子尺寸，形成一条明显往窗外抽出去的烟柱。
                // 第 43 轮：粒子尺寸 2.75 米、64/秒 会让窗面明暗剧烈跳动（玩家反馈「窗户闪烁」），
                // 改成 1.65 米、36/秒、更淡的 alpha，并把起点放在墙外（见上游 smokePos），
                // 窗洞里只剩一条慢速上升的淡烟柱，不再忽明忽暗。
                ConfigureSmoke(ps, new Color(0.16f, 0.16f, 0.18f, 0.52f),
                    rate: 36f, speed: 1.05f, size: 1.65f, life: 5.0f, additive: false, radius: 0.55f);
                var ws = smokeGo.AddComponent<WindowSmoke>();
                ws.source = smokeSource;
                ws.smoke = ps;
            }

            // 第 40 轮：室内侧导流烟带 —— 让房间里的烟看得见地「往窗洞方向流」，
            // 而不只是窗外凭空冒一坨。火一灭，导流和排烟同时停。
            if (smokeSource != null)
            {
                var feedGo = GameObject.Find("WindowFeed_" + tag);
                if (feedGo == null) feedGo = new GameObject("WindowFeed_" + tag);
                feedGo.transform.SetParent(root.transform, false);
                var feed = feedGo.GetComponent<SmokeZone>();
                if (feed == null) feed = feedGo.AddComponent<SmokeZone>();
                ClearSmokeEmitters(feed.transform);

                // 第 43 轮：原来 inA→inB 一直铺到墙内 0.35 米、发射高度正好压在窗洞下沿（y 1.15~1.85），
                // 大量半透明粒子在窗洞正前方流动，玩家看到的就是「窗户一直闪」。
                // 现在把烟带压到窗洞以下、并且停在离墙 1.6 米处，窗前不再有流动烟层，
                // 窗面只剩玻璃 + 窗外天光，烟柱统一由墙外的 WindowSmoke 表现。
                Vector3 inA = new Vector3(smokePos.x, 1.02f, smokePos.z) - smokeOut * 3.20f;
                Vector3 inB = new Vector3(smokePos.x, 1.02f, smokePos.z) - smokeOut * 1.60f;
                feed.start = inA;
                feed.end = inB;
                feed.emitterCount = 5;
                feed.floorClearance = 0.60f;
                feed.particleSize = 1.20f;
                feed.ratePerSecond = 14f;
                feed.lifetime = 6f;
                feed.emitterShape = new Vector3(2.4f, 0.55f, 1.0f);
                feed.alphaScale = 0.95f;
                feed.particleCap = 260;
                feed.sizeGrowth = 1.5f;
                feed.smokeColor = new Color(0.34f, 0.35f, 0.38f, 0.60f);
                feed.driftPerSecond = smokeOut * 0.95f + Vector3.up * 0.05f;
                feed.driftJitter = 0.12f;
                feed.countsForDamage = true;
                feed.autoFollow = true;
                feed.followFires = new[] { smokeSource };
                Debug.Log("[Setup] ✔ 窗内导流烟带 WindowFeed_" + tag + "：从室内 3.2 米处向窗洞流动");
            }

            // 第 40 轮：门内 → 门外扩散（挂在大厅出口上，门一解锁就起烟）
            EnsureDoorSmokeSpread();

            Debug.Log("[Setup] ✔ 窗户 " + tag + "：窗洞中心 " + new Vector3(
                axis == Axis.X ? wallPlane : uCenter, yCenter,
                axis == Axis.X ? uCenter : wallPlane).ToString("F2")
                + "，尺寸 " + width.ToString("F2") + "×" + height.ToString("F2") + " 米");
        }

        static void AddDressingBox(Transform parent, string name, Axis axis, float wallPlane,
            float u, float y, float uSize, float ySize, float depth, Material mat, bool collider = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            if (axis == Axis.X)
            {
                go.transform.position = new Vector3(wallPlane, y, u);
                go.transform.localScale = new Vector3(depth, ySize, uSize);
            }
            else
            {
                go.transform.position = new Vector3(u, y, wallPlane);
                go.transform.localScale = new Vector3(uSize, ySize, depth);
            }
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var c = go.GetComponent<Collider>();
            if (c != null)
            {
                if (collider) c.enabled = true;
                else UnityEngine.Object.DestroyImmediate(c);
            }
        }

        /// <summary>URP Lit 的透明玻璃材质（浅蓝、低不透明度、不写深度）。</summary>
        static Material EnsureWindowGlassMaterial()
        {
            const string path = "Assets/Materials/WindowGlassMat.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                mat = new Material(shader);
                mat.name = "WindowGlassMat";
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetOverrideTag("RenderType", "Transparent");
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_SrcBlendAlpha")) mat.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlendAlpha")) mat.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.72f, 0.86f, 0.95f, 0.16f));
            // 第 61 轮：修「折射/双影」。玻璃原来是 Cull Off（正反两面都画），0.035 米厚立方体的背面
            // 相对正面错开 3.5 厘米再叠一层半透明，看起来就是棱面折射/重影；改回 Cull Back，只画朝相机一面。
            // 同时关掉屏幕空间反射（SSR）在透明玻璃上的采样，避免镜面把附近室内景物反成一层糊影。
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 1f);
            if (mat.HasProperty("_ScreenSpaceReflections")) mat.SetFloat("_ScreenSpaceReflections", 0f);
            if (mat.HasProperty("_ScreenSpaceReflectionsContributeTransparent")) mat.SetFloat("_ScreenSpaceReflectionsContributeTransparent", 0f);
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            // 第 45 轮：窗户反复被反馈「闪」（第 4 次）。玻璃原来是 smoothness 0.88 的强高光面，
            // 室内日光点光在玻璃上打出一个很小很亮的白斑，玩家头部轻微一动（VR 里必然有）
            // 高光斑就在窗面上跳；再叠加窗前的半透明烟雾粒子，透明排序逐帧重排 → 看上去就是闪。
            // 现在把玻璃改成哑光低反射（smoothness 0.08、关掉镜面高光与环境反射），
            // 窗面只剩一层均匀的淡蓝，光斑与逐帧重排都不再出现。
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.08f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 0f);
            if (mat.HasProperty("_EnvironmentReflections")) mat.SetFloat("_EnvironmentReflections", 0f);
            mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.08f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            // 预乘关键字必须立刻落盘：仅 SetDirty 不会把内存里的 DisableKeyword 写回 .mat，
            // 下次从磁盘加载时预乘仍会被带上，和 SrcAlpha/OneMinusSrcAlpha 混合状态配错。
            AssetDatabase.SaveAssetIfDirty(mat);
            // 第 43 轮：玻璃固定排在排烟粒子（queue 3000）之前，避免两者同队列时
            // 每帧按距离重排、窗面忽明忽暗（第 43 轮玩家反馈的「窗户闪烁」主因之一）。
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 10;
            // URP 的透明材质会按 _Surface 归一化 renderQueue，额外用 _QueueOffset 把玻璃稳定压到排烟粒子之前
            if (mat.HasProperty("_QueueOffset")) mat.SetFloat("_QueueOffset", -10f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>把灭火器摆到指定地面位置（保持直立、贴地）。</summary>
        static void PlaceExtinguisher(Transform ext, Vector3 pos, bool dropToFloor = true)
        {
            if (ext == null) return;
            ext.position = pos;
            ext.rotation = Quaternion.identity;
            var eb = ext.GetComponent<Extinguisher>();
            if (eb != null) eb.EnsureUprightStanding(dropToFloor);
            EditorUtility.SetDirty(ext.gameObject);
        }

        /// <summary>清理场景中脚本丢失（Missing Mono Script）的组件。</summary>
        static void RemoveMissingScripts()
        {
            int removed = 0;
            var scene = SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    int n = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                    if (n > 0)
                    {
                        removed += n;
                        Debug.LogWarning("[Setup] 清理缺失脚本组件：" + n + " 个 @ " + t.name);
                    }
                }
            }
            if (removed > 0) Debug.Log("[Setup] ✔ 已清理缺失脚本组件共 " + removed + " 个");
        }

        // ================================================================
        // 6. 灭火器装配
        // ================================================================

        /// <summary>第 53 轮：给 Primitive 兜底生成的 Extinguisher04 套稳定的红色瓶身材质。</summary>
        static void EnsureExtinguisher04BodyMaterial(GameObject root)
        {
            if (root == null || !root.name.Contains("04")) return;
            var renderer = root.GetComponent<Renderer>();
            if (renderer == null) return;

            const string path = "Assets/Materials/Extinguisher04_Red.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                if (shader == null) shader = Shader.Find("Unlit/Color");
                mat = new Material(shader);
                mat.color = new Color(0.72f, 0.06f, 0.06f, 1f);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", mat.color);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.15f);
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.45f);
                AssetDatabase.CreateAsset(mat, path);
                AssetDatabase.SaveAssets();
            }
            renderer.sharedMaterial = mat;
            EditorUtility.SetDirty(root);
        }

        static void SetupExtinguisher(string objName, XROrigin rig, Transform leftHand, Transform rightHand)
        {
            var root = GameObject.Find(objName);
            if (root == null && objName == "Extinguisher01")
            {
                // 只有 01 允许按名字兜底（旧场景可能叫 Fire Extinguisher）；
                // 02/03/04 必须精确命中，否则新增的 04 会错抓 01，导致「两台共用一瓶」。
                root = FindObjectByNameContains("Extinguisher");
            }
            if (root == null)
            {
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
                if (fbx != null) root = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
                else
                {
                    root = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    root.transform.localScale = new Vector3(0.16f, 0.35f, 0.16f);
                    var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    if (mat != null) { mat.color = new Color(0.85f, 0.15f, 0.15f); root.GetComponent<Renderer>().sharedMaterial = mat; }
                }
                root.name = objName;
                root.transform.position = objName.Contains("04")
                    ? new Vector3(-1.62f, 0.75f, 3.42f)
                    : objName.EndsWith("03")
                        ? new Vector3(3.70f, 0.5f, 1.60f)
                        : objName.EndsWith("02")
                            ? new Vector3(3.2f, 0.5f, 0.5f)
                            : new Vector3(1.8f, 0.5f, 1.8f);
            }

            // 04 是第 53 轮新建的瓶，若 FBX 缺失会走 Primitive 兜底；兜底材质的 Shader.Find
            // 在部分机器上拿不到 URP Lit，瓶体会变成默认白模。这里统一套一张红色材质资产。
            EnsureExtinguisher04BodyMaterial(root);

            // 刚体 + 碰撞体
            var rb = root.GetComponent<Rigidbody>();
            if (rb == null) rb = root.AddComponent<Rigidbody>();
            rb.mass = 5f;
            rb.isKinematic = false;
            rb.useGravity = true;
            if (root.GetComponent<Collider>() == null)
            {
                var col = root.AddComponent<CapsuleCollider>();
                col.radius = 0.1f;
                col.height = 0.5f;
                col.center = new Vector3(0f, 0.25f, 0f);
            }

            // 抓取
            var grab = root.GetComponent<ToggleGrab>() ?? root.AddComponent<ToggleGrab>();
            grab.grabRange = 0.55f;
            grab.heldLocalPosition = new Vector3(0f, -0.14f, 0.10f);   // 瓶身略微下沉，灭火时别把火焰和血量条糊住
            grab.heldLocalEuler = Vector3.zero;                 // 瓶身保持竖直握住，可在 Inspector 微调
            grab.hands = new[]
            {
                new HandBinding { side = HandSide.Left,  attachPoint = leftHand,  grabAction = GetOrCreateRef("XRI Left Interaction",  "Select") },
                new HandBinding { side = HandSide.Right, attachPoint = rightHand, grabAction = GetOrCreateRef("XRI Right Interaction", "Select") }
            };

            // 音源：一次性音效 + 喷射循环
            var sfx = root.GetComponent<AudioSource>();
            if (sfx == null) sfx = root.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            grab.audioSource = sfx;
            grab.pickupClip = Resources.Load<AudioClip>("Sounds/SFX/grab_pickup");
            grab.dropClip = Resources.Load<AudioClip>("Sounds/SFX/grab_drop");

            var spraySrc = SecondAudioSource(root, sfx);
            spraySrc.loop = true;
            spraySrc.playOnAwake = false;

            // 灭火器主体
            var ext = root.GetComponent<Extinguisher>() ?? root.AddComponent<Extinguisher>();
            ext.grab = grab;
            ext.audioSource = sfx;
            ext.sprayLoopSource = spraySrc;
            ext.pinPullClip = Resources.Load<AudioClip>("Sounds/SFX/pin_pull");
            ext.sprayLoopClip = Resources.Load<AudioClip>("Sounds/SFX/spray_loop");
            ext.blockedClip = Resources.Load<AudioClip>("Sounds/SFX/quiz_wrong");   // 未拔销就喷射的提示音
            ext.leftActivateAction = GetOrCreateRef("XRI Left Interaction", "Activate");
            ext.rightActivateAction = GetOrCreateRef("XRI Right Interaction", "Activate");
            // 第 44 轮：灭火器上的答题环节取消 —— 拿起即可拔销/喷射，不再弹问答面板。
            // 组件仍挂在根上（旧存档/结算统计兼容），但对象保持 inactive，永远不会被打开。
            ext.quizRequired = false;
            ext.sprayRange = 3f;
            ext.sprayAngle = 20f;
            ext.extinguishRate = 1f;                 // 火焰 extinguishThreshold=2.5 → 连续喷射约 2.5 秒扑灭

            // 喷嘴（喷射方向 = Z 轴）
            var nozzle = root.transform.Find("Nozzle");
            if (nozzle == null)
            {
                var n = new GameObject("Nozzle");
                n.transform.SetParent(root.transform, false);
                n.transform.localPosition = new Vector3(0f, 0.42f, 0.12f);
                nozzle = n.transform;
            }
            ext.nozzle = nozzle;

            // 常识问答面板（挂在灭火器根上；第 44 轮取消答题环节 → 组件保留但不启用）
            var quiz = root.GetComponent<ExtinguisherQuizPanel>() ?? root.AddComponent<ExtinguisherQuizPanel>();
            // 第 53 轮：四台灭火器各 5 题，前三台守三套情景；04 是情景 1 独立火情的专用瓶。
            // Extinguisher01 → C 组（2）电气设备起火·先断电（同时兼任操作演练的取瓶，运行时切 A 组）
            // Extinguisher02 → E 组（4）纸张 / 固体可燃物起火
            // Extinguisher03 → F 组（5）茶水间小家电 / 油类起火（第 2 阶段再切 D 组疏散）
            // Extinguisher04 → A 组（0）通用初期灭火 / 情景 1 独立火情
            quiz.questionSetIndex = root.name.Contains("04") ? 0
                : root.name.Contains("03") ? 5 : (root.name.Contains("02") ? 4 : 2);
            quiz.ResetToDefaultQuestions();                 // 只刷本组 5 题，A/B/C 三选项
            quiz.timePerQuestion = 10f;                     // 每题 10 秒
            quiz.advanceDelay = 5f;                         // 第 50 轮：答完停留 5 秒可读讲解
            quiz.resultDwell = 5f;                          // 第 50 轮：结果页停留 5 秒
            quiz.passRatio = 0.6f;                          // 答对 60%（3/5）才可通过
            quiz.distanceFromCamera = 1.15f;                // 一臂外阅读距离：字够大、按钮不挡手
            quiz.verticalOffset = -0.05f;                   // 略低于视线，不用仰头
            quiz.followCamera = true;                       // 玩家站起走动后自动回到正前方
            quiz.gameObject.SetActive(true);                // 组件挂在灭火器根上，不能关对象
            quiz.enabled = false;                           // 第 44 轮：答题环节取消，组件禁用（不再更新/不会弹面板）
            ext.quizPanel = quiz;

            // 手部姿态匹配（抓握时手指贴合瓶身）
            if (root.GetComponent<GrabPoseMatcher>() == null) root.AddComponent<GrabPoseMatcher>();

            // 第 35 轮：删除旧的「视线高亮 + 光环 + 光柱」标识
            var oldHighlight = root.GetComponent<ExtinguisherHighlight>();
            if (oldHighlight != null) UnityEngine.Object.DestroyImmediate(oldHighlight, true);

            // 第 35 轮：距离/拾取/灭火失败教练（鼠标与手柄共用）
            var coach = root.GetComponent<ExtinguisherCoach>() ?? root.AddComponent<ExtinguisherCoach>();
            coach.pickupRange = 2.2f;
            coach.pickupTooClose = 0.15f;
            coach.safeMinDistance = 1.2f;
            coach.goodMaxDistance = 3.0f;
            coach.checkOcclusion = true;
            coach.repeatInterval = 2.6f;
            coach.evaluateInterval = 0.35f;

            // 保险销
            SetupSafetyPin(root, ext, leftHand, rightHand);

            // 压把（按下压把 → 喷射）+ 粒子喷射效果
            SetupHandleAndSpray(root, ext, nozzle, sfx, leftHand, rightHand);

            // 保险销兜底：个别瓶体（如 04）若首遍未挂上保险销，这里补装并反填引用。
            if (ext.pin == null) SetupSafetyPin(root, ext, leftHand, rightHand);

            // 第 28 轮：灭火剂类型（CO₂ / ABC 干粉 / 水基）+ 瓶身上方的类型标签
            SetupExtinguisherKind(root, ext);

            Debug.Log("[Setup] ✔ 灭火器：" + objName + "（抓取/问答/拔销/压把/粒子喷射/手型匹配已装配）");
        }

        /// <summary>
        /// 第 28 轮：给这一瓶定灭火剂类型，并在瓶身上方挂一块类型标签。
        /// 01 = 二氧化碳（情景一电气）、02 = ABC 干粉（情景二纸张）、03 = 水基/湿化学（情景三小家电油火）。
        /// </summary>
        static void SetupExtinguisherKind(GameObject root, Extinguisher ext)
        {
            // 第 53 轮：04 是情景 1 独立火情的 ABC 干粉瓶，不能被默认成 CO₂。
            ExtinguisherKind kind = root.name.Contains("04")
                ? ExtinguisherKind.PowderABC
                : root.name.Contains("03")
                    ? ExtinguisherKind.WetChemical
                    : root.name.Contains("02") ? ExtinguisherKind.PowderABC : ExtinguisherKind.CO2;

            ext.kind = kind;
            ext.sprayLoopClip = null;          // 运行期按类型合成喷射音（四瓶声音不同）

            // 喷射组件也同步写好类型与整套参数，存档即一致（运行期 Awake 还会再 ApplyKind 一次）
            var spray = root.GetComponentInChildren<ExtinguisherSpray>(true);
            if (spray != null)
            {
                spray.kind = kind;
                var p = ExtinguisherKindInfo.Profile(kind);
                spray.rate = p.rate;
                spray.startSpeed = p.startSpeed;
                spray.coneAngle = p.coneAngle;
                spray.lifetime = p.lifetime;
                spray.startSize = p.startSize;
                spray.sizeGrowth = p.sizeGrowth;
                spray.gravity = p.gravity;
                spray.noiseStrength = p.noiseStrength;
                spray.sprayColor = ExtinguisherKindInfo.SprayColor(kind);
            }

            // 标签挂在瓶身上方：按渲染包围盒高度定位，避免不同 prefab 尺寸下悬空或穿模
            float top = 0.5f;
            bool has = false;
            Bounds b = new Bounds(root.transform.position, Vector3.zero);
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                if (!has) { b = r.bounds; has = true; }
                else b.Encapsulate(r.bounds);
            }
            if (has) top = Mathf.Max(0f, b.max.y - root.transform.position.y);

            // 第 35 轮：删除旧的瓶身大标签，换成「瓶顶箭头 + 信息牌 + 地面双环」指导标识
            var oldTag = root.GetComponent<ExtinguisherKindTag>();
            if (oldTag != null) UnityEngine.Object.DestroyImmediate(oldTag, true);

            var guide = root.GetComponent<ExtinguisherGuideMarker>() ?? root.AddComponent<ExtinguisherGuideMarker>();
            guide.kind = kind;
            guide.labelRise = 0.34f;
            guide.sizeMeters = new Vector2(0.90f, 0.34f);
            guide.ringRadius = 0.40f;
            guide.pushFromWall = 0.28f;
            guide.guideColor = new Color(0.18f, 0.92f, 0.98f);

            Debug.Log("[Setup] ✔ 灭火剂类型：" + root.name + " → " + ExtinguisherKindInfo.Name(kind)
                      + "（适用 " + ExtinguisherKindInfo.SuitableFor(kind) + "），新建指导标识，瓶顶 "
                      + top.ToString("F2") + " 米、地面双环半径 " + guide.ringRadius.ToString("F2") + " 米");
        }

        /// <summary>装配压把（HandleLever）与喷射粒子（ExtinguisherSpray）。</summary>
        static void SetupHandleAndSpray(GameObject root, Extinguisher ext, Transform nozzle,
                                        AudioSource sfx, Transform leftHand, Transform rightHand)
        {
            // ---------- 压把 ----------
            var pivotT = root.transform.Find("HandlePivot");
            if (pivotT == null)
            {
                var pivot = new GameObject("HandlePivot");
                pivot.transform.SetParent(root.transform, false);
                pivot.transform.localPosition = new Vector3(0f, 0.33f, 0.07f);
                pivotT = pivot.transform;
            }

            var leverT = pivotT.Find("Handle");
            if (leverT == null)
            {
                var lever = GameObject.CreatePrimitive(PrimitiveType.Cube);
                lever.name = "Handle";
                lever.transform.SetParent(pivotT, false);
                lever.transform.localPosition = new Vector3(0f, 0f, 0.08f);
                lever.transform.localScale = new Vector3(0.09f, 0.03f, 0.18f);
                UnityEngine.Object.DestroyImmediate(lever.GetComponent<Collider>());

                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                if (mat != null)
                {
                    mat.color = new Color(0.78f, 0.10f, 0.10f);
                    lever.GetComponent<Renderer>().sharedMaterial = mat;
                }
                leverT = lever.transform;
            }

            var handle = root.GetComponent<HandleLever>() ?? root.AddComponent<HandleLever>();
            handle.owner = ext;
            handle.lever = leverT;
            handle.handPoints = new[] { leftHand, rightHand };
            handle.touchRadius = 0.09f;          // 另一只手按到压把即触发
            handle.allowTrigger = true;          // 也可用扳机代替按压
            handle.pressAngle = 22f;
            handle.smoothSpeed = 12f;
            handle.audioSource = sfx;
            handle.pressClip = Resources.Load<AudioClip>("Sounds/SFX/ui_click");
            handle.blockedClip = Resources.Load<AudioClip>("Sounds/SFX/quiz_wrong");
            handle.leftActivateAction = GetOrCreateRef("XRI Left Interaction", "Activate");
            handle.rightActivateAction = GetOrCreateRef("XRI Right Interaction", "Activate");
            ext.handleLever = handle;

            // ---------- 喷射粒子 ----------
            var sprayT = nozzle.Find("SprayVFX");
            if (sprayT == null)
            {
                var vfx = new GameObject("SprayVFX");
                vfx.transform.SetParent(nozzle, false);
                vfx.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);   // 略微朝下喷
                sprayT = vfx.transform;
            }

            var ps = sprayT.GetComponent<ParticleSystem>();
            if (ps == null) ps = sprayT.gameObject.AddComponent<ParticleSystem>();
            var psMain = ps.main;
            psMain.playOnAwake = false;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var spray = sprayT.GetComponent<ExtinguisherSpray>() ?? sprayT.gameObject.AddComponent<ExtinguisherSpray>();
            spray.owner = ext;
            spray.nozzle = nozzle;
            spray.rate = 280f;
            spray.startSpeed = 3.4f;
            spray.coneAngle = 9f;
            spray.lifetime = 1.2f;
            spray.startSize = 0.05f;
            spray.sizeGrowth = 5.5f;
            spray.gravity = 0.45f;
            spray.noiseStrength = 0.45f;
            spray.spinUpTime = 0.12f;
            spray.sprayColor = new Color(0.94f, 0.96f, 0.98f, 0.75f);

            ext.sprayParticles = ps;

            // 喷射粒子的材质在运行期由 ExtinguisherSpray 自己生成（贴图是运行时画的，不能存进场景，
            // 存进去会变成丢失引用 → 洋红）。这里只确保渲染器存在且材质字段会在 Play 时补上。

            Debug.Log("[Setup] ✔ 压把 + 粒子喷射：" + root.name + "（HandleLever · ExtinguisherSpray）");
        }

        static void SetupSafetyPin(GameObject root, Extinguisher ext, Transform leftHand, Transform rightHand)
        {
            var pinT = root.transform.Find("SafetyPin");
            if (pinT == null)
            {
                var existing = root.GetComponentInChildren<SafetyPin>(true);
                if (existing != null) pinT = existing.transform;
            }
            if (pinT == null)
            {
                var pinGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                pinGo.name = "SafetyPin";
                pinGo.transform.SetParent(root.transform, false);
                pinGo.transform.localPosition = new Vector3(0f, 0.55f, 0f);
                pinGo.transform.localScale = new Vector3(0.06f, 0.06f, 0.12f);
                UnityEngine.Object.DestroyImmediate(pinGo.GetComponent<Collider>());
                var col = pinGo.AddComponent<CapsuleCollider>();
                col.direction = 2;
                col.radius = 0.03f;
                col.height = 0.12f;
                pinT = pinGo.transform;
            }

            var rb = pinT.GetComponent<Rigidbody>();
            if (rb == null) rb = pinT.gameObject.AddComponent<Rigidbody>();
            rb.mass = 0.2f;

            var grab = pinT.GetComponent<ToggleGrab>() ?? pinT.gameObject.AddComponent<ToggleGrab>();
            grab.grabRange = 0.5f;
            grab.heldLocalPosition = new Vector3(0f, 0f, 0.06f);
            grab.heldLocalEuler = Vector3.zero;
            grab.lockAfterRelease = true;                       // 拔出后不能再抓回
            grab.hands = new[]
            {
                new HandBinding { side = HandSide.Left,  attachPoint = leftHand,  grabAction = GetOrCreateRef("XRI Left Interaction",  "Select") },
                new HandBinding { side = HandSide.Right, attachPoint = rightHand, grabAction = GetOrCreateRef("XRI Right Interaction", "Select") }
            };

            var pin = pinT.GetComponent<SafetyPin>() ?? pinT.gameObject.AddComponent<SafetyPin>();
            pin.owner = ext;
            pin.grab = grab;
            pin.pullDistance = 0.12f;
            pin.dropAfterPull = true;
            pin.hideDelay = 2f;
            ext.pin = pin;                    // 关键：反填到灭火器，鼠标拔销（PullByInput）依赖该引用
        }

        // ================================================================
        // 7. EventSystem + XR UI 输入
        // ================================================================

        static void SetupEventSystem()
        {
            var es = GameObject.Find("EventSystem");
            if (es == null) es = new GameObject("EventSystem");
            if (es.GetComponent<EventSystem>() == null) es.AddComponent<EventSystem>();
            if (es.GetComponent<XRUIInputModule>() == null) es.AddComponent<XRUIInputModule>();
            Debug.Log("[Setup] ✔ EventSystem + XRUIInputModule（手柄射线点按 UI）");
        }

        // ================================================================
        // 8. 桌面鼠标调试输入
        // ================================================================

        static void SetupDesktopInput(XROrigin rig)
        {
            var go = GameObject.Find("DesktopInput") ?? new GameObject("DesktopInput");
            var input = go.GetComponent<DesktopDrillInput>() ?? go.AddComponent<DesktopDrillInput>();

            var cam = rig.Camera != null ? rig.Camera.transform : Camera.main != null ? Camera.main.transform : null;
            input.cameraTransform = cam;
            input.doubleClickWindow = 0.25f;
            input.handOffset = new Vector3(0.33f, -0.24f, 0.7f);   // 0.7 米：既不糊镜头又能看清瓶身
            input.handEuler = new Vector3(0f, -12f, 0f);
            input.mouseLookSensitivity = 0.018f;                    // 第 33 轮：度/像素（1080p 基准），比上一版 0.06 慢 3 倍
            input.mouseLookPitchSensitivity = 0.012f;               // 垂直更低，减少点头频率
            input.mouseDeltaClamp = 40f;                            // 单帧位移上限，防切窗口甩头
            input.mouseDeadzone = 1.5f;                             // 手抖死区，防画面缓慢漂移
            input.pitchClamp = 80f;                                 // 俯仰限幅，防翻转
            input.lookSmoothing = 0.05f;                            // 位移低通，抑制高 DPI 鼠标一格一格跳
            input.lookReferenceHeight = 1080f;                      // 4K 下同一手部动作不会转得更快
            input.lockCameraPosition = true;                        // 桌面锁住相机本地位置，防 XR/角色控制器推走

            // 桌面手部锚点：挂在相机下，随视角移动
            Transform anchor = null;
            if (cam != null)
            {
                var existing = cam.Find("DesktopHand");
                if (existing == null)
                {
                    var h = new GameObject("DesktopHand");
                    h.transform.SetParent(cam, false);
                    h.transform.localPosition = input.handOffset;
                    h.transform.localRotation = Quaternion.Euler(input.handEuler);
                    existing = h.transform;
                }
                anchor = existing;
            }
            input.handAnchor = anchor;

            // 主灭火器：优先按名字取 Extinguisher01，保证每次装配结果一致
            Extinguisher primary = null;
            var all = UnityEngine.Object.FindObjectsByType<Extinguisher>(FindObjectsSortMode.None);
            foreach (var e in all)
                if (e.gameObject.name == "Extinguisher01") { primary = e; break; }
            if (primary == null && all.Length > 0) primary = all[0];

            // 两台都要能走桌面喷射（避免玩家拿起另一台时压把自动喷射/右键失效）
            foreach (var e in all)
            {
                e.desktopMode = true;
                if (e.pin == null) e.pin = e.GetComponentInChildren<SafetyPin>(true);
            }

            input.extinguisher = primary;
            input.extinguishers = all;
            if (primary != null) input.quizPanel = primary.quizPanel;

            input.startScreen = UnityEngine.Object.FindObjectOfType<StartScreen>();
            input.stagePanel = UnityEngine.Object.FindObjectOfType<StageOneCompletePanel>();

            Debug.Log("[Setup] ✔ 桌面鼠标输入：右键单击灭火器答题/拿起 / 左键单击拔销 / 左键双击压把 / 右键双击喷射 / P 放下"
                      + "（主灭火器：" + (primary != null ? primary.gameObject.name : "未找到") + "）"
                      + " · 视角 " + input.mouseLookSensitivity + "/" + input.mouseLookPitchSensitivity + " 度/px"
                      + " · 死区 " + input.mouseDeadzone + "px · 平滑 " + input.lookSmoothing + "s");
        }

        // ================================================================
        // 9. 头显输入层（Trigger 拔销/压把 · A/B/X 问答 · 摇杆按下蹲起 · VR 提示条）
        // ================================================================

        static void SetupVrInput(XROrigin rig, Transform cam)
        {
            var host = rig.Origin != null ? rig.Origin : rig.gameObject;
            var vr = host.GetComponent<VRDrillInput>();
            if (vr == null) vr = host.AddComponent<VRDrillInput>();

            var all = UnityEngine.Object.FindObjectsByType<Extinguisher>(FindObjectsSortMode.None);
            vr.extinguishers = all;
            vr.startScreen = UnityEngine.Object.FindObjectOfType<StartScreen>();
            vr.onboarding = UnityEngine.Object.FindObjectOfType<OnboardingScreen>();
            vr.stagePanel = UnityEngine.Object.FindObjectOfType<StageOneCompletePanel>();
            vr.stageTwo = UnityEngine.Object.FindObjectOfType<StageTwoFlow>();
            vr.leftHand = GameObject.Find(LeftHandName) != null ? GameObject.Find(LeftHandName).transform : null;
            vr.rightHand = GameObject.Find(RightHandName) != null ? GameObject.Find(RightHandName).transform : null;
            vr.rightTriggerAction = GetOrCreateRef("XRI Right Interaction", "Activate");
            vr.leftTriggerAction = GetOrCreateRef("XRI Left Interaction", "Activate");

            var hudGo = GameObject.Find("VRDrillHud") ?? new GameObject("VRDrillHud");
            hudGo.transform.SetParent(host.transform, false);
            var hud = hudGo.GetComponent<VRDrillHud>();
            if (hud == null) hud = hudGo.AddComponent<VRDrillHud>();
            hud.head = cam;
            hud.distance = 0.9f;               // 与玩家视角判图后调好的场景值保持一致
            hud.verticalOffset = -0.34f;      // 第 30 轮：面板加高后往上提一点，底部不被视野边缘切掉
            hud.canvasScale = 0.00046f;      // 第 30 轮：字号放大后同步放大面板，720p 离屏出图里字才不糊
            hud.holdSeconds = 5f;
            hud.idleAlpha = 0.55f;
            vr.hud = hud;

            // 触觉反馈：抓取/拔销/压把/答题各一次短脉冲
            vr.hapticGrab = 0.22f;
            vr.hapticPin = 0.75f;
            vr.hapticPress = 0.42f;
            vr.hapticAnswer = 0.30f;
            vr.hapticDuration = 0.07f;

            // 场景里默认关掉：桌面模式不看这块面板，头显接通后由 VRDrillInput 打开
            hudGo.SetActive(true);

            // ---- 第 38 轮：玩家生命值（20 点）+ 烟雾/火源伤害 HUD ----
            var vitalsGo = GameObject.Find("PlayerVitals") ?? new GameObject("PlayerVitals");
            vitalsGo.transform.SetParent(host.transform, false);
            var vitals = vitalsGo.GetComponent<PlayerVitals>();
            if (vitals == null) vitals = vitalsGo.AddComponent<PlayerVitals>();
            vitals.head = cam;
            vitals.maxHp = 20;
            vitals.currentHp = 20;
            vitals.smokeDamageInterval = 10f;
            vitals.crouchSmokeInterval = 25f;   // 第 58 轮：低姿（烟层下方）伤害减半以上，但仍非无伤
            vitals.fireDangerRadius = 1.55f;
            vitals.fireRepeatInterval = 2f;
            vitals.distance = 0.78f;
            vitals.rightOffset = -0.30f;
            vitals.downOffset = -0.30f;
            vitals.canvasScale = 0.00052f;
            vitalsGo.SetActive(true);

            // ---- 第 58 轮：소화기 배치 적합성 HUD（NFTC 101：보행거리 20 m / 거치 1.5 m 이하）----
            var compGo = GameObject.Find("ExtinguisherComplianceHud");
            if (compGo == null) compGo = new GameObject("ExtinguisherComplianceHud");
            compGo.transform.SetParent(host.transform, false);
            var comp = compGo.GetComponent<ExtinguisherCompliance>();
            if (comp == null) comp = compGo.AddComponent<ExtinguisherCompliance>();
            comp.head = cam;
            comp.standardWalkDistance = 20f;
            comp.mountHeightLimit = 1.5f;
            comp.detourFactor = 1.25f;
            comp.distance = 0.78f;
            comp.rightOffset = -0.40f;  // 第 58 轮实测：-0.30 时右侧会被中下方的系统判定浮层压住，往左再让开
            comp.downOffset = -0.18f;   // 第 58 轮实测：-0.46 落到视野下沿之外，玩家看不见这块 HUD；提到生命值条上方
            comp.canvasScale = 0.00052f;
            compGo.SetActive(true);

            // ---- 第 30 轮：操作帮助 / 输入诊断面板（Y 或 F5 开关） ----
            var helpGo = GameObject.Find("VRHelpPanel");
            if (helpGo == null) helpGo = new GameObject("VRHelpPanel");
            helpGo.transform.SetParent(host.transform, false);
            var help = helpGo.GetComponent<VRHelpPanel>();
            if (help == null) help = helpGo.AddComponent<VRHelpPanel>();
            help.head = cam;
            help.distance = 1.0f;             // 第 30 轮：面板 0.70 米宽，正前方 1 米、略低于视线
            help.verticalOffset = -0.12f;
            help.startsOpen = false;
            vr.helpPanel = help;

            // ---- 第 30 轮：右手射线可视化（激光 + 命中点 + 悬停变绿） ----
            Transform right = vr.rightHand;
            if (right != null)
            {
                var pointer = right.GetComponent<VRPointerVisual>();
                if (pointer == null) pointer = right.gameObject.AddComponent<VRPointerVisual>();
                pointer.source = right;
                pointer.drillInput = vr;
                pointer.maxDistance = 6f;
            }

            Debug.Log("[Setup] ✔ 头显输入层：VRDrillInput（统一输入源 InputSystem/XR.Input/键盘三级 · Trigger 拔销/压把/喷射 · "
                      + "A 开始/翻页 · A/B/X 选答 · Y 操作帮助 · 右摇杆按下重定位）"
                      + " + VRDrillHud + VRHelpPanel（输入诊断） + VRPointerVisual（右手激光/悬停反馈）");
        }

        // ================================================================
        // 9.1 运行环境识别 + 操作模式切换（第 29 轮）
        // ================================================================

        static void SetupRuntimeDeviceMode(XROrigin rig, Transform cam)
        {
            var host = rig.Origin != null ? rig.Origin : rig.gameObject;
            var mode = host.GetComponent<RuntimeDeviceMode>();
            if (mode == null) mode = host.AddComponent<RuntimeDeviceMode>();

            mode.vrInput = host.GetComponent<VRDrillInput>();
            mode.desktopInput = UnityEngine.Object.FindObjectOfType<DesktopDrillInput>(true);
            mode.locomotion = host.GetComponent<XRDrillLocomotion>();
            mode.vrHud = UnityEngine.Object.FindObjectOfType<VRDrillHud>(true);
            mode.cam = cam;
            mode.rigRoot = rig.transform;
            mode.autoDetect = true;
            mode.pollInterval = 1f;
            mode.allowHotkeys = true;

            // 头显输入层拿一份移动层引用，右摇杆按下才能做"原地重定位"
            if (mode.vrInput != null) mode.vrInput.locomotion = mode.locomotion;

            Debug.Log("[Setup] ✔ 设备检测层：RuntimeDeviceMode（真机头显=手柄+摇杆 · XR 模拟器/桌面=键鼠；"
                      + "F2 强制键鼠 / F3 强制手柄 / F4 回到自动检测）");
        }

        // ================================================================
        // 工具
        // ================================================================

        static InputAction FindAction(string map, string action)
        {
            if (_asset == null) return null;
            var m = _asset.FindActionMap(map, false);
            return m != null ? m.FindAction(action, false) : null;
        }

        /// <summary>创建可持久化的 InputActionReference 资源（场景序列化需要真实资源）。</summary>
        static InputActionReference GetOrCreateRef(string map, string action)
        {
            var a = FindAction(map, action);
            if (a == null)
            {
                Debug.LogError("[Setup] 找不到动作 " + map + "/" + action);
                return null;
            }
            if (!AssetDatabase.IsValidFolder(RefDir))
                AssetDatabase.CreateFolder("Assets/Scripts/FireSafety", "InputRefs");

            string path = RefDir + "/" + map.Replace(" ", "") + "_" + action.Replace(" ", "") + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<InputActionReference>(path);
            if (existing != null) return existing;

            var r = InputActionReference.Create(a);
            AssetDatabase.CreateAsset(r, path);
            AssetDatabase.SaveAssets();
            return r;
        }

        // ================================================================
        // 第 55 轮：纸张档案情景的双路线随机火情
        // ================================================================
        static void SetupPaperRoutes()
        {
            var template = GameObject.Find("BaseFire000");
            var root = GameObject.Find("PaperRouteScenario");
            if (root == null) root = new GameObject("PaperRouteScenario");
            var route = root.GetComponent<PaperRouteScenario>();
            if (route == null) route = root.AddComponent<PaperRouteScenario>();

            route.scenario = UnityEngine.Object.FindFirstObjectByType<DrillScenario>();
            route.stageTwo = UnityEngine.Object.FindFirstObjectByType<StageTwoFlow>();
            route.arrows = UnityEngine.Object.FindFirstObjectByType<GuidanceArrows>();
            route.roomDoor = UnityEngine.Object.FindFirstObjectByType<RoomDoor>();
            route.exitDoor = UnityEngine.Object.FindFirstObjectByType<ExitDoor>();

            var anchors = GameObject.Find("PaperRouteAnchors");
            if (anchors == null) anchors = new GameObject("PaperRouteAnchors");

            route.splitPoint = EnsurePaperRouteAnchor(anchors.transform, "PaperRouteSplit",
                new Vector3(-2.40f, 0.02f, -2.55f));
            route.doorRouteAnchors = new[]
            {
                EnsurePaperRouteAnchor(anchors.transform, "PaperRouteDoor_1", new Vector3(2.15f, 0.02f, -1.55f)),
                EnsurePaperRouteAnchor(anchors.transform, "PaperRouteDoor_2", new Vector3(2.15f, 0.02f, -0.50f)),
                EnsurePaperRouteAnchor(anchors.transform, "PaperRouteDoor_3", new Vector3(2.15f, 0.02f, 0.65f)),
                EnsurePaperRouteAnchor(anchors.transform, "PaperRouteDoor_4", new Vector3(4.85f, 0.02f, 1.00f))
            };
            route.bypassRouteAnchors = new[]
            {
                EnsurePaperRouteAnchor(anchors.transform, "PaperRouteBypass_1", new Vector3(-2.35f, 0.02f, -0.55f)),
                EnsurePaperRouteAnchor(anchors.transform, "PaperRouteBypass_2", new Vector3(-2.35f, 0.02f, 0.60f)),
                EnsurePaperRouteAnchor(anchors.transform, "PaperRouteBypass_3", new Vector3(2.00f, 0.02f, 1.30f))
            };

            var doorFirePos = new Vector3(2.15f, 0.04f, -0.55f);
            var bypassFirePos = new Vector3(-2.35f, 0.04f, -0.45f);
            var doorFire = EnsureScenarioFire("PaperRouteFire_Door", doorFirePos, template, 0.30f,
                "门边堆放的纸箱正在燃烧！这是 A 类固体火灾，也是疏散通道上的障碍物");
            var bypassFire = EnsureScenarioFire("PaperRouteFire_Bypass", bypassFirePos, template, 0.30f,
                "绕行通道上的废纸正在燃烧！这是 A 类固体火灾，也是疏散通道上的障碍物");
            SetupRouteFireStory(doorFire.transform, "门边废纸箱");
            SetupRouteFireStory(bypassFire.transform, "通道废纸");

            var doorSmoke = EnsureScenarioSmoke("PaperRouteSmoke_Door",
                doorFirePos + new Vector3(0f, 0.95f, 0f), new Color(0.26f, 0.26f, 0.28f, 0.72f), 9f);
            var bypassSmoke = EnsureScenarioSmoke("PaperRouteSmoke_Bypass",
                bypassFirePos + new Vector3(0f, 0.95f, 0f), new Color(0.26f, 0.26f, 0.28f, 0.72f), 9f);
            doorSmoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            bypassSmoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var doorPointT = EnsureExtinguishPoint("ExtinguishPoint_PaperRoute_Door",
                new Vector3(2.15f, 0.02f, -2.35f), doorFire);
            var bypassPointT = EnsureExtinguishPoint("ExtinguishPoint_PaperRoute_Bypass",
                new Vector3(-2.35f, 0.02f, -2.35f), bypassFire);
            var doorPoint = doorPointT.GetComponent<ExtinguishPoint>();
            var bypassPoint = bypassPointT.GetComponent<ExtinguishPoint>();
            doorPoint.gameObject.SetActive(false);
            bypassPoint.gameObject.SetActive(false);

            var doorBlocker = EnsurePaperRouteBlocker("PaperRouteBlocker_Door",
                new Vector3(2.15f, 1.10f, -0.55f), new Vector3(1.70f, 2.20f, 0.46f));
            var bypassBlocker = EnsurePaperRouteBlocker("PaperRouteBlocker_Bypass",
                new Vector3(-2.35f, 1.10f, -0.45f), new Vector3(1.55f, 2.20f, 0.42f));
            doorBlocker.enabled = false;
            bypassBlocker.enabled = false;

            route.routeFires = new[] { doorFire, bypassFire };
            route.routeSmokes = new[] { doorSmoke, bypassSmoke };
            route.routePoints = new[] { doorPoint, bypassPoint };
            route.routeBlockers = new[] { doorBlocker, bypassBlocker };

            var ext04 = GameObject.Find("Extinguisher04");
            if (ext04 != null)
            {
                route.routeExtinguisher = ext04.GetComponent<Extinguisher>();
                var home = EnsurePaperRouteAnchor(anchors.transform, "Extinguisher04_Home",
                    new Vector3(ext04.transform.position.x, ext04.transform.position.y, ext04.transform.position.z));
                home.rotation = ext04.transform.rotation;
                route.routeExtinguisherHome = home;
            }

            var stand = GameObject.Find("Extinguisher04_RouteStand");
            if (stand == null) stand = new GameObject("Extinguisher04_RouteStand");
            stand.transform.position = new Vector3(-0.55f, 0.75f, -2.55f);
            stand.transform.rotation = Quaternion.identity;
            EnsureRouteExtinguisherStand(stand.transform);
            route.routeExtinguisherStand = stand.transform;

            var doorSign = BuildPaperRouteSign("PaperRouteSign_Door",
                new Vector3(2.95f, 0f, -1.62f), 0f, new Color(1f, 0.74f, 0.12f), "路线 1 · 经门直达");
            var bypassSign = BuildPaperRouteSign("PaperRouteSign_Bypass",
                new Vector3(-3.05f, 0f, -1.62f), 0f, new Color(0.10f, 0.82f, 0.96f), "路线 2 · 绕行通道");
            route.doorSignText = doorSign;
            route.bypassSignText = bypassSign;

            // 知识牌放在纸张区出口与分叉之间的西侧空位，避开 z=-4 的短墙与两条撤离路线。
            BuildPaperRouteKnowledgePlaque(new Vector3(-1.40f, 0f, -3.55f));
            BuildPaperRouteDashes("PaperRouteLine_Door", new[]
            {
                new Vector3(-2.40f, 0.02f, -2.55f),
                new Vector3(2.15f, 0.02f, -1.55f),
                new Vector3(2.15f, 0.02f, -0.50f),
                new Vector3(2.15f, 0.02f, 0.65f),
                new Vector3(4.85f, 0.02f, 1.00f),
                new Vector3(5.25f, 0.02f, 1.02f)
            }, new Color(1f, 0.72f, 0.10f), "PaperRouteDoorLine");
            BuildPaperRouteDashes("PaperRouteLine_Bypass", new[]
            {
                new Vector3(-2.40f, 0.02f, -2.55f),
                new Vector3(-2.35f, 0.02f, -0.55f),
                new Vector3(-2.35f, 0.02f, 0.60f),
                new Vector3(2.00f, 0.02f, 1.30f),
                new Vector3(5.25f, 0.02f, 1.02f)
            }, new Color(0.10f, 0.82f, 0.96f), "PaperRouteBypassLine");

            var lobby = GameObject.Find("LobbyGlobalSmoke");
            if (lobby != null)
            {
                var lz = lobby.GetComponent<SmokeZone>();
                if (lz != null)
                {
                    var old = lz.followFires ?? new FireSource[0];
                    var merged = new FireSource[old.Length + 2];
                    for (int i = 0; i < old.Length; i++) merged[i] = old[i];
                    merged[old.Length] = doorFire;
                    merged[old.Length + 1] = bypassFire;
                    lz.followFires = merged;
                }
            }

            var flow = UnityEngine.Object.FindFirstObjectByType<DrillFlowDirector>();
            if (flow != null) flow.scenario = route.scenario;
            if (route.scenario != null) route.scenario.paperRoute = route;
            if (route.stageTwo != null) route.stageTwo.paperRoute = route;

            EditorUtility.SetDirty(root);
            Debug.Log("[Setup] ✔ 第 55 轮纸张双路线：路线1经门=" + doorFirePos.ToString("F2")
                      + "，路线2绕行=" + bypassFirePos.ToString("F2")
                      + "，专用干粉瓶=" + (route.routeExtinguisher != null ? route.routeExtinguisher.name : "null")
                      + "，路径线=2 条");
        }

        /// <summary>
        /// 第 57 轮：把「双路线随机火情」从纸张情景扩到电气（配电柜）与茶水间（小家电）。
        ///   电气  ：路线 1「北廊直行」/ 路线 2「中庭绕行」，两条都在北侧大厅内、各自被真实家具夹成一条通道；
        ///   茶水间：路线 1「经门直达」穿 door_b / 路线 2「西侧绕行」走西侧开口，靠墙分隔，阻挡成立。
        /// 所有坐标按第 57 轮场景侦查（Logs/r57_recon.txt）的家具包围盒避开桌椅，火源不会陷进模型里。
        /// </summary>
        static void SetupRound57Routes()
        {
            var template = GameObject.Find("BaseFire000");
            var root = GameObject.Find("PaperRouteScenario");
            if (root == null)
            {
                Debug.LogWarning("[Setup] 缺少 PaperRouteScenario，跳过第 57 轮路线装配");
                return;
            }
            var route = root.GetComponent<PaperRouteScenario>();
            if (route == null) route = root.AddComponent<PaperRouteScenario>();

            var anchors = GameObject.Find("RouteAnchors57");
            if (anchors == null) anchors = new GameObject("RouteAnchors57");

            // ---------- 电气：分叉在配电柜正前方，两条通道分别走北侧与中部 ----------
            var elSplit = EnsurePaperRouteAnchor(anchors.transform, "Route57Electrical_Split", new Vector3(-2.40f, 0.02f, 2.05f));
            var elA = new[]
            {
                EnsurePaperRouteAnchor(anchors.transform, "Route57Electrical_A1", new Vector3(-1.45f, 0.02f, 2.42f)),
                EnsurePaperRouteAnchor(anchors.transform, "Route57Electrical_A2", new Vector3(1.60f, 0.02f, 2.30f)),
                EnsurePaperRouteAnchor(anchors.transform, "Route57Electrical_A3", new Vector3(3.90f, 0.02f, 2.28f)),
                EnsurePaperRouteAnchor(anchors.transform, "Route57Electrical_A4", new Vector3(4.45f, 0.02f, 1.58f))
            };
            var elB = new[]
            {
                EnsurePaperRouteAnchor(anchors.transform, "Route57Electrical_B1", new Vector3(-1.30f, 0.02f, 1.22f)),
                EnsurePaperRouteAnchor(anchors.transform, "Route57Electrical_B2", new Vector3(1.60f, 0.02f, 1.15f)),
                EnsurePaperRouteAnchor(anchors.transform, "Route57Electrical_B3", new Vector3(3.95f, 0.02f, 1.08f)),
                EnsurePaperRouteAnchor(anchors.transform, "Route57Electrical_B4", new Vector3(4.50f, 0.02f, 1.03f))
            };

            var elFireA = EnsureScenarioFire("Route57ElectricalFire_A", new Vector3(1.60f, 0.04f, 2.30f), template, 0.30f,
                "北侧通道的电缆盘与纸箱在燃烧！这是 E 类电气火灾，只能用 CO₂（不导电、无残留）");
            var elFireB = EnsureScenarioFire("Route57ElectricalFire_B", new Vector3(1.60f, 0.04f, 1.15f), template, 0.30f,
                "大厅中部通道的插排与纸箱在燃烧！这是 E 类电气火灾，只能用 CO₂（不导电、无残留）");
            SetupRouteFireStory(elFireA.transform, "电缆盘");
            SetupRouteFireStory(elFireB.transform, "插排纸箱");

            var elSmokeA = EnsureScenarioSmoke("Route57ElectricalSmoke_A",
                new Vector3(1.60f, 1.00f, 2.30f), new Color(0.20f, 0.20f, 0.22f, 0.70f), 9f);
            var elSmokeB = EnsureScenarioSmoke("Route57ElectricalSmoke_B",
                new Vector3(1.60f, 1.00f, 1.15f), new Color(0.20f, 0.20f, 0.22f, 0.70f), 9f);

            var elPointA = EnsureExtinguishPoint("ExtinguishPoint_Route57Electrical_A",
                new Vector3(-0.20f, 0.02f, 2.30f), elFireA).GetComponent<ExtinguishPoint>();
            var elPointB = EnsureExtinguishPoint("ExtinguishPoint_Route57Electrical_B",
                new Vector3(-0.20f, 0.02f, 1.15f), elFireB).GetComponent<ExtinguishPoint>();

            var elBlockA = EnsurePaperRouteBlocker("Route57ElectricalBlocker_A",
                new Vector3(1.60f, 1.10f, 2.30f), new Vector3(1.50f, 2.20f, 0.95f));
            var elBlockB = EnsurePaperRouteBlocker("Route57ElectricalBlocker_B",
                new Vector3(1.60f, 1.10f, 1.15f), new Vector3(1.50f, 2.20f, 0.85f));

            // ---------- 茶水间（第65轮迁到北侧新区）：分叉在新茶水间，两条路线分别穿东门 / 走北侧备用门 ----------
            var panSplit = EnsurePaperRouteAnchor(anchors.transform, "Route57Pantry_Split", new Vector3(3.60f, 0.02f, 8.20f));
            var panA = new[]
            {
                EnsurePaperRouteAnchor(anchors.transform, "Route57Pantry_A1", new Vector3(2.60f, 0.02f, 8.00f)),
                EnsurePaperRouteAnchor(anchors.transform, "Route57Pantry_A2", new Vector3(1.20f, 0.02f, 6.40f)),
                EnsurePaperRouteAnchor(anchors.transform, "Route57Pantry_A3", new Vector3(0.60f, 0.02f, 4.20f)),
                EnsurePaperRouteAnchor(anchors.transform, "Route57Pantry_A4", new Vector3(2.40f, 0.02f, 1.20f))
            };
            var panB = new[]
            {
                EnsurePaperRouteAnchor(anchors.transform, "Route57Pantry_B1", new Vector3(3.00f, 0.02f, 8.20f)),
                EnsurePaperRouteAnchor(anchors.transform, "Route57Pantry_B2", new Vector3(2.00f, 0.02f, 7.00f)),
                EnsurePaperRouteAnchor(anchors.transform, "Route57Pantry_B3", new Vector3(1.00f, 0.02f, 5.60f)),
                EnsurePaperRouteAnchor(anchors.transform, "Route57Pantry_B4", new Vector3(2.40f, 0.02f, 9.20f))
            };

            var panFireA = EnsureScenarioFire("Route57PantryFire_A", new Vector3(1.20f, 0.04f, 6.40f), template, 0.28f,
                "门洞里堆放的包装纸箱在燃烧！这是 A 类固体火灾，也是撤离通道上的直接障碍");
            var panFireB = EnsureScenarioFire("Route57PantryFire_B", new Vector3(1.00f, 0.04f, 5.60f), template, 0.28f,
                "北侧过道的垃圾袋与纸箱在燃烧！这是 A 类固体火灾，也是撤离通道上的直接障碍");
            SetupRouteFireStory(panFireA.transform, "门洞纸箱");
            SetupRouteFireStory(panFireB.transform, "北侧垃圾");

            var panSmokeA = EnsureScenarioSmoke("Route57PantrySmoke_A",
                new Vector3(1.20f, 0.95f, 6.40f), new Color(0.24f, 0.24f, 0.26f, 0.70f), 9f);
            var panSmokeB = EnsureScenarioSmoke("Route57PantrySmoke_B",
                new Vector3(1.00f, 0.95f, 5.60f), new Color(0.24f, 0.24f, 0.26f, 0.70f), 9f);

            var panPointA = EnsureExtinguishPoint("ExtinguishPoint_Route57Pantry_A",
                new Vector3(1.20f, 0.02f, 6.40f), panFireA).GetComponent<ExtinguishPoint>();
            var panPointB = EnsureExtinguishPoint("ExtinguishPoint_Route57Pantry_B",
                new Vector3(1.00f, 0.02f, 5.60f), panFireB).GetComponent<ExtinguishPoint>();

            var panBlockA = EnsurePaperRouteBlocker("Route57PantryBlocker_A",
                new Vector3(1.20f, 1.10f, 6.40f), new Vector3(1.05f, 2.20f, 0.62f));
            var panBlockB = EnsurePaperRouteBlocker("Route57PantryBlocker_B",
                new Vector3(1.00f, 1.10f, 5.60f), new Vector3(2.60f, 2.20f, 0.60f));

            foreach (var p in new[] { elPointA, elPointB, panPointA, panPointB })
                if (p != null) p.gameObject.SetActive(false);
            foreach (var b in new[] { elBlockA, elBlockB, panBlockA, panBlockB })
                if (b != null) b.enabled = false;
            foreach (var s in new[] { elSmokeA, elSmokeB, panSmokeA, panSmokeB })
                if (s != null) s.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            // ---------- 灭火器：电气沿用 CO₂ 瓶 01，茶水间沿用水基瓶 03，都不搬设备架 ----------
            Transform elHome = null, panHome = null;
            var ext01 = GameObject.Find("Extinguisher01");
            if (ext01 != null)
                elHome = EnsurePaperRouteAnchor(anchors.transform, "Extinguisher01_Home57",
                    new Vector3(ext01.transform.position.x, ext01.transform.position.y, ext01.transform.position.z));
            var ext03 = GameObject.Find("Extinguisher03");
            if (ext03 != null)
                panHome = EnsurePaperRouteAnchor(anchors.transform, "Extinguisher03_Home57",
                    new Vector3(ext03.transform.position.x, ext03.transform.position.y, ext03.transform.position.z));
            if (elHome != null && ext01 != null) elHome.rotation = ext01.transform.rotation;
            if (panHome != null && ext03 != null) panHome.rotation = ext03.transform.rotation;

            // ---------- 路线状态牌 ----------
            var elSignA = BuildPaperRouteSign("Route57Sign_Electrical_A",
                new Vector3(-1.95f, 0f, 2.55f), 90f, new Color(1f, 0.74f, 0.12f), "路线 1 · 北廊直行");
            var elSignB = BuildPaperRouteSign("Route57Sign_Electrical_B",
                new Vector3(-1.95f, 0f, 1.00f), 90f, new Color(0.10f, 0.82f, 0.96f), "路线 2 · 中庭绕行");
            var panSignA = BuildPaperRouteSign("Route57Sign_Pantry_A",
                new Vector3(2.70f, 0f, -2.05f), -90f, new Color(1f, 0.74f, 0.12f), "路线 1 · 经门直达");
            var panSignB = BuildPaperRouteSign("Route57Sign_Pantry_B",
                new Vector3(0.55f, 0f, -2.05f), -90f, new Color(0.10f, 0.82f, 0.96f), "路线 2 · 西侧绕行");

            // ---------- 韩国官方口径知识牌 ----------
            BuildRouteKnowledgePlaque("Route57Plaque_Electrical", new Vector3(-3.30f, 0f, 1.15f), -90f,
                "电气火灾 · 韩国 NFTC 101\n① 先断总闸再灭火\n② CO₂ 不导电、无残留，适用配电柜/电缆\n③ 通道与出口前禁止堆放纸箱");
            BuildRouteKnowledgePlaque("Route57Plaque_Pantry", new Vector3(3.95f, 0f, -2.45f), 180f,
                "食用油·小家电火 · NFTC 101\n① 先断电，锅盖/灭火毯覆盖断氧\n② 湿化学（K급）灭火器：冷却+皂化，禁止泼水\n③ 出口前保持 1.2 m 净宽");

            // ---------- 地面路线虚线 ----------
            BuildPaperRouteDashes("Route57Line_Electrical_A", new[]
            {
                new Vector3(-2.40f, 0.02f, 2.05f),
                new Vector3(-1.45f, 0.02f, 2.42f),
                new Vector3(1.60f, 0.02f, 2.30f),
                new Vector3(3.90f, 0.02f, 2.28f),
                new Vector3(4.45f, 0.02f, 1.58f),
                new Vector3(5.25f, 0.02f, 1.02f)
            }, new Color(1f, 0.72f, 0.10f), "Route57ElectricalLineA");
            BuildPaperRouteDashes("Route57Line_Electrical_B", new[]
            {
                new Vector3(-2.40f, 0.02f, 2.05f),
                new Vector3(-1.30f, 0.02f, 1.22f),
                new Vector3(1.60f, 0.02f, 1.15f),
                new Vector3(3.95f, 0.02f, 1.08f),
                new Vector3(4.50f, 0.02f, 1.03f),
                new Vector3(5.25f, 0.02f, 1.02f)
            }, new Color(0.10f, 0.82f, 0.96f), "Route57ElectricalLineB");
            BuildPaperRouteDashes("Route57Line_Pantry_A", new[]
            {
                new Vector3(3.30f, 0.02f, -1.30f),
                new Vector3(2.35f, 0.02f, -1.25f),
                new Vector3(2.20f, 0.02f, -0.45f),
                new Vector3(2.20f, 0.02f, 0.80f),
                new Vector3(4.40f, 0.02f, 1.05f),
                new Vector3(5.25f, 0.02f, 1.02f)
            }, new Color(1f, 0.72f, 0.10f), "Route57PantryLineA");
            BuildPaperRouteDashes("Route57Line_Pantry_B", new[]
            {
                new Vector3(3.30f, 0.02f, -1.30f),
                new Vector3(2.35f, 0.02f, -1.28f),
                new Vector3(0.20f, 0.02f, -1.40f),
                new Vector3(-2.40f, 0.02f, -1.30f),
                new Vector3(-2.40f, 0.02f, 0.35f),
                new Vector3(0.60f, 0.02f, 1.30f),
                new Vector3(3.60f, 0.02f, 1.28f),
                new Vector3(4.45f, 0.02f, 1.05f),
                new Vector3(5.25f, 0.02f, 1.02f)
            }, new Color(0.10f, 0.82f, 0.96f), "Route57PantryLineB");

            // ---------- 写回路线表 ----------
            var paperSet = new RouteSet
            {
                scenarioKey = "纸张",
                labelA = "路线 1「经门直达」",
                labelB = "路线 2「绕行通道」",
                headA = "路线 1 · 经门直达",
                headB = "路线 2 · 绕行通道",
                splitPoint = route.splitPoint,
                routeAAnchors = route.doorRouteAnchors,
                routeBAnchors = route.bypassRouteAnchors,
                fires = route.routeFires,
                smokes = route.routeSmokes,
                points = route.routePoints,
                blockers = route.routeBlockers,
                signA = route.doorSignText,
                signB = route.bypassSignText,
                extinguisher = route.routeExtinguisher,
                extinguisherHome = route.routeExtinguisherHome,
                extinguisherStand = route.routeExtinguisherStand,
                extinguisherKind = ExtinguisherKind.PowderABC,
                quizSetIndex = 4,
                doorRouteIndex = 0,
                fireTip = "A 类固体火灾（纸箱 / 废纸）",
                knowledgeTip = "初期灭火只对火焰未及顶棚的小火有效；通道与出口前不得堆物"
            };

            var elSet = new RouteSet
            {
                scenarioKey = "电气",
                labelA = "路线 1「北廊直行」",
                labelB = "路线 2「中庭绕行」",
                headA = "路线 1 · 北廊直行",
                headB = "路线 2 · 中庭绕行",
                splitPoint = elSplit,
                routeAAnchors = elA,
                routeBAnchors = elB,
                fires = new[] { elFireA, elFireB },
                smokes = new[] { elSmokeA, elSmokeB },
                points = new[] { elPointA, elPointB },
                blockers = new Collider[] { elBlockA, elBlockB },
                signA = elSignA,
                signB = elSignB,
                extinguisher = ext01 != null ? ext01.GetComponent<Extinguisher>() : null,
                extinguisherHome = elHome,
                extinguisherStand = null,
                extinguisherKind = ExtinguisherKind.CO2,
                quizSetIndex = 4,
                doorRouteIndex = -1,
                fireTip = "E 类电气火灾（电缆盘 / 插排）",
                knowledgeTip = "电气火灾先断电；CO₂ 不导电、无残留，禁止用水"
            };

            var panSet = new RouteSet
            {
                scenarioKey = "茶水间",
                labelA = "路线 1「经门直达」",
                labelB = "路线 2「西侧绕行」",
                headA = "路线 1 · 经门直达",
                headB = "路线 2 · 西侧绕行",
                splitPoint = panSplit,
                routeAAnchors = panA,
                routeBAnchors = panB,
                fires = new[] { panFireA, panFireB },
                smokes = new[] { panSmokeA, panSmokeB },
                points = new[] { panPointA, panPointB },
                blockers = new Collider[] { panBlockA, panBlockB },
                signA = panSignA,
                signB = panSignB,
                extinguisher = ext03 != null ? ext03.GetComponent<Extinguisher>() : null,
                extinguisherHome = panHome,
                extinguisherStand = null,
                extinguisherKind = ExtinguisherKind.WetChemical,
                quizSetIndex = 4,
                doorRouteIndex = 0,
                fireTip = "A 类固体火灾（包装纸箱 / 垃圾袋）",
                knowledgeTip = "水基（湿化学）灭火器对 A 类固体火同样有效；出口前保持 1.2 m 净宽"
            };

            route.routeSets = new[] { elSet, paperSet, panSet };

            // 第 57 轮修复：六团路线火在场景里必须默认关掉。
            //   火源仍是 active 时，FireHealthBar 会在「未点燃」状态把 100 的血条画在房间中央，
            //   玩家一进场景就看到六个凭空悬浮的血条。火源只在 BeginRoutePhase 里才被打开。
            foreach (var s in route.routeSets)
            {
                if (s == null || s.fires == null) continue;
                foreach (var f in s.fires)
                    if (f != null) f.gameObject.SetActive(false);
            }

            route.scenario = UnityEngine.Object.FindFirstObjectByType<DrillScenario>();
            route.stageTwo = UnityEngine.Object.FindFirstObjectByType<StageTwoFlow>();
            if (route.scenario != null) route.scenario.paperRoute = route;
            if (route.stageTwo != null) route.stageTwo.paperRoute = route;

            // 全局烟：把四条新路线火并入跟随列表，火灭后烟自然减弱
            var lobby = GameObject.Find("LobbyGlobalSmoke");
            if (lobby != null)
            {
                var lz = lobby.GetComponent<SmokeZone>();
                if (lz != null)
                {
                    var old = lz.followFires ?? new FireSource[0];
                    var add = new[] { elFireA, elFireB, panFireA, panFireB };
                    var merged = new FireSource[old.Length + add.Length];
                    for (int i = 0; i < old.Length; i++) merged[i] = old[i];
                    for (int i = 0; i < add.Length; i++) merged[old.Length + i] = add[i];
                    lz.followFires = merged;
                }
            }

            EditorUtility.SetDirty(root);
            Debug.Log("[Setup] ✔ 第 57 轮三情景双路线：电气(北廊/中庭) + 纸张(经门/绕行) + 茶水间(经门/西侧)，共 6 条路线、6 个火源");
        }

        /// <summary>第 57 轮：可自定义文案的立柱知识牌。</summary>
        static void BuildRouteKnowledgePlaque(string name, Vector3 pos, float yaw, string text)
        {
            // 第 57 轮：22 号在 0.86 m 的牌面上只占中间一小条，1.2 米外读起来吃力；
            //   按 56 轮求助牌（34 号）的实测口径放大到 30 号。
            BuildPaperRouteBoard(name, pos, yaw, new Color(0.96f, 0.72f, 0.18f), 0.86f, 0.54f, 30, true,
                text, 1.46f, 1.34f);
        }

        /// <summary>
        /// 第 56 轮：把教授批注里「未实现」的三项补进场景
        ///   ① 请求支援呼叫点（通道受阻 → 注视 1 秒 → 记录并获得处置口径）
        ///   ② 分级危险反馈（注意 / 危险 / 危急：视觉描边 + 顶部横幅 + 提示音）
        ///   ③ 集合点引导锚点（离开建筑后箭头指向集合点，报到才算结束）
        /// </summary>
        static void SetupRound56()
        {
            // ① 请求支援呼叫点：第 62 轮按截图反馈删除室内这块绿色边框立式立牌。
            //    旧场景里若还残留 HelpRequestSign 实例（及其 HelpRequestPoint 接线），一并销毁；
            //    请求支援的判定链仍由其他疏散提示承载，不再保留这块立式面板。
            var staleSign = GameObject.Find("HelpRequestSign");
            if (staleSign != null) UnityEngine.Object.DestroyImmediate(staleSign.gameObject);
            foreach (var staleHelp in UnityEngine.Object.FindObjectsByType<HelpRequestPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (staleHelp != null) UnityEngine.Object.DestroyImmediate(staleHelp.gameObject);
            }

            // ② 分级危险反馈：挂在流程编排对象上，读 PlayerVitals 判定三级
            var flow = UnityEngine.Object.FindFirstObjectByType<DrillFlowDirector>();
            if (flow != null)
            {
                var danger = flow.GetComponent<DangerFeedback>();
                if (danger == null) danger = flow.gameObject.AddComponent<DangerFeedback>();
                danger.vitals = UnityEngine.Object.FindFirstObjectByType<PlayerVitals>();
                danger.cautionFireDistance = 4.0f;
                danger.warningHpRatio = 0.60f;
                danger.criticalHpRatio = 0.30f;
                EditorUtility.SetDirty(danger);

                // ③ 集合点引导锚点：离开建筑后箭头指向它
                var anchorGo = GameObject.Find("AssemblyPointAnchor");
                if (anchorGo == null) anchorGo = new GameObject("AssemblyPointAnchor");
                anchorGo.transform.position = flow.assemblyPoint;
                anchorGo.transform.rotation = Quaternion.identity;
                flow.assemblyTarget = anchorGo.transform;
                EditorUtility.SetDirty(flow);
            }

            // ④ 出口到广场之间的接驳地面：门口（x≈5.25）到广场西缘（x=7.25）原本有约 2 米没有碰撞地面，
//    玩家按新流程「走出出口 → 去集合点报到」时会直接掉出世界（第 56 轮玩家视角实测 y 掉到 -254）。
            var plazaRoot = GameObject.Find("OutdoorPlaza");
            if (plazaRoot != null)
            {
                var walkMat = EnsureSetupMaterial("Assets/Materials/PlazaGroundMat.mat",
                    new Color(0.46f, 0.47f, 0.45f), 0.06f);
                // 顶面比室内地砖低 4 mm，避免与 Floor 0 共面闪烁；范围覆盖门口到广场西缘
                Boxing(plazaRoot.transform, "PlazaWalkway",
                    new Vector3(6.00f, -0.054f, 1.05f), new Vector3(2.90f, 0.10f, 3.90f), walkMat, true);
            }

            // ⑤ 情景知识板从 x 10.60 后退到 x 12.30：集合点圆盘在 (9.20, 0)，
            //    板面原来几乎贴在集合点上，玩家报到时正对一整墙字（第 56 轮玩家视角实测）。
            //    后退后集合点前留出约 3 米净空，展板作为报到后的阅读背景。
            var kbBoards = UnityEngine.Object.FindFirstObjectByType<ScenarioKnowledgeBoards>();
            if (kbBoards != null && kbBoards.boards != null)
            {
                for (int i = 0; i < kbBoards.boards.Length; i++)
                {
                    var c = kbBoards.boards[i].center;
                    kbBoards.boards[i].center = new Vector3(12.30f, c.y, c.z);
                }
                EditorUtility.SetDirty(kbBoards);
            }

            Debug.Log("[Setup] ✔ 第 56/62 轮：室内请求支援立式立牌已移除，分级危险反馈已挂到流程对象，"
                      + "集合点引导锚点已就位（圆盘中心 9.20/0.00），出口接驳地面已补，情景展板后退到 x 12.30");
        }

        /// <summary>
        /// 第 58 轮：把两条韩国官方口径写成「可判定的规则」，不只是墙上文字。
        ///   ① 국민재난안전포털「화재 대처」：연기층 아래에는 맑은 공기층 → 呼吸带低于烟层底面（1.15 m）时
        ///      烟雾扣血间隔由 10 s 放宽到 25 s；站着把脸埋在烟层里仍按 10 s 扣。
        ///   ② NFTC 101 2.1.1.4.2 / 2.1.1.6：소형소화기 보행거리 20 m 以内、거치 높이 1.5 m 以下 →
        ///      跟随头部的实时读数（ExtinguisherCompliance），超限立刻红字提醒「不要折返取灭火器」。
        /// </summary>
        static void SetupRound58()
        {
            int zones = 0;
            foreach (var z in UnityEngine.Object.FindObjectsByType<SmokeZone>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (z == null) continue;
                z.cleanAirHeight = 1.15f;
                EditorUtility.SetDirty(z);
                zones++;
            }

            var vitals = UnityEngine.Object.FindFirstObjectByType<PlayerVitals>(FindObjectsInactive.Include);
            if (vitals != null)
            {
                vitals.smokeDamageInterval = 10f;
                vitals.crouchSmokeInterval = 25f;
                EditorUtility.SetDirty(vitals);
            }

            var comp = UnityEngine.Object.FindFirstObjectByType<ExtinguisherCompliance>(FindObjectsInactive.Include);
            if (comp == null && vitals != null)
            {
                var go = new GameObject("ExtinguisherComplianceHud");
                go.transform.SetParent(vitals.transform.parent, false);
                comp = go.AddComponent<ExtinguisherCompliance>();
            }
            if (comp != null)
            {
                comp.standardWalkDistance = ExtinguisherCompliance.StandardWalkDistance;
                comp.mountHeightLimit = ExtinguisherCompliance.MountHeightLimit;
                comp.detourFactor = 1.25f;
                if (comp.head == null && Camera.main != null) comp.head = Camera.main.transform;
                EditorUtility.SetDirty(comp);
            }

            // 关键点核对（装配时就算一遍，日志里留数）：出口 / 集合点 / 六个起火点
            if (comp != null)
            {
                var pts = new[]
                {
                    new Vector3(5.25f, 0.02f, 1.02f), new Vector3(9.20f, 0f, 0f),
                    new Vector3(1.60f, 0.04f, 2.30f), new Vector3(1.60f, 0.04f, 1.15f),
                    new Vector3(2.15f, 0.04f, -0.55f), new Vector3(-2.35f, 0.04f, -0.45f),
                    new Vector3(2.20f, 0.04f, -0.45f), new Vector3(-2.40f, 0.04f, 0.30f)
                };
                comp.RefreshRegistry();
                bool ok = comp.Audit(pts, out float worst, out string detail);
                Debug.Log("[Setup] 第 58 轮 소화기 배치核对：满足 20 m = " + ok
                          + "，最差步行距离 " + worst.ToString("0.0") + " m；明细 " + detail);
            }

            Debug.Log("[Setup] ✔ 第 58 轮：烟层底面 1.15 m（" + zones + " 个烟区），低姿烟雾伤害 10 s→25 s，"
                      + "소화기 적합성 HUD=" + (comp != null ? comp.name : "missing"));
        }

        // ------------------------------------------------------------
        // 第 59 轮：第二安全出口 + 南侧集合平台、双出口各两条走廊、路线牌弹窗化
        // ------------------------------------------------------------
        static void SetupRound59()
        {
            // ① 出口统筹组件
            var hubGo = GameObject.Find("ExitHubManager");
            if (hubGo == null) hubGo = new GameObject("ExitHubManager");
            var hub = hubGo.GetComponent<ExitHub>();
            if (hub == null) hub = hubGo.AddComponent<ExitHub>();

            // ② 北侧备用出口门（第 64 轮：原南门迁到北侧新区；仿照东门克隆同一真实门扇，铰链独立开关）
            var doorB = GameObject.Find("ExitDoorB");
            if (doorB == null) doorB = new GameObject("ExitDoorB");
            doorB.transform.position = new Vector3(3.60f, 0f, 9.60f);
            doorB.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var doorBComp = doorB.GetComponent<ExitDoor>();
            if (doorBComp == null) doorBComp = doorB.AddComponent<ExitDoor>();
            doorBComp.exitIndex = 1;
            doorBComp.exitLabel = "北侧备用出口";
            doorBComp.signText = "安全出口 ②";
            doorBComp.signHeight = 2.42f;
            doorBComp.enterDistance = 0.9f;

            // 清掉上一轮装配遗留的自建门框 / 门板子物体（复用真实门扇后不再需要基本体门扇）
            string[] builtinLeafNames = { "FrameLeft", "FrameRight", "FrameTop", "DoorPanel", "DoorHandle" };
            for (int i = doorB.transform.childCount - 1; i >= 0; i--)
            {
                var ch = doorB.transform.GetChild(i);
                if (ch != null && Array.IndexOf(builtinLeafNames, ch.name) >= 0)
                    UnityEngine.Object.DestroyImmediate(ch.gameObject);
            }

            // 复用既有克隆（重复装配不再叠加第二扇门）；否则从 door_b_variant 预制体克隆
            var leafB = GameObject.Find("ExitDoorBLeaf");
            if (leafB == null)
            {
                var doorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DoorVariantPrefabPath);
                if (doorPrefab != null)
                    leafB = (GameObject)PrefabUtility.InstantiatePrefab(doorPrefab);
            }
            if (leafB != null)
            {
                leafB.name = "ExitDoorBLeaf";
                leafB.transform.SetParent(null, true);
                leafB.transform.position = new Vector3(3.60f, 0f, 9.60f);
                leafB.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

                // 第 67 轮：按东门（安全出口①）1:1 对齐——克隆体绕 180° 后门板相对铰链横向偏移。
                // 根节点保留在门洞中线 x=3.60、北墙 z=9.60（铰链支点与自检口径一致），
                // 仅把门板子对象整体平移，使渲染包围盒中心对齐到门洞中线。
                var rbLeaf = leafB.GetComponentsInChildren<Renderer>(true);
                if (rbLeaf.Length > 0)
                {
                    var lb = rbLeaf[0].bounds;
                    for (int i = 1; i < rbLeaf.Length; i++) lb.Encapsulate(rbLeaf[i].bounds);
                    var lc = lb.center;
                    Vector3 shift = new Vector3(3.60f - lc.x, 0f, 9.60f - lc.z);
                    foreach (Transform ch in leafB.transform) ch.position += shift;
                }

                // 北门朝北朝向室外，铰链开向与东门镜像（+95°）
                doorBComp.existingDoorRoot = leafB.transform;
                doorBComp.existingOpenAngle = 95f;
            }
            else
            {
                Debug.LogWarning("[Setup] 第 64 轮：找不到 door_b_variant 预制体，北门回退为自建门体。");
            }

            var lampB = doorB.transform.Find("ExitDoorBLamp");
            if (lampB == null)
            {
                lampB = new GameObject("ExitDoorBLamp").transform;
                lampB.SetParent(doorB.transform, false);
            }
            lampB.localPosition = new Vector3(0f, 2.30f, 0.30f);
            var lamp = lampB.GetComponent<Light>();
            if (lamp == null) lamp = lampB.gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.90f, 0.72f);
            lamp.intensity = 1.8f;
            lamp.range = 4.2f;
            lamp.shadows = LightShadows.None;

            hub.exitB = doorBComp;
            // 集合平台坐标：东侧圆盘 (9.20, 0, 0) + 北侧备用出口圆盘 (3.60, 0, 11.80)。
            // 场景实例里序列化的旧南侧坐标必须在这里显式覆盖，否则退出装配后仍读到旧值。
            hub.assemblyPoints = new List<Vector3>
            {
                new Vector3(9.20f, 0f, 0f),
                new Vector3(3.60f, 0f, 11.80f)
            };
            EditorUtility.SetDirty(hub);
            var doorA = GameObject.Find("ExitDoor");
            if (doorA != null)
            {
                var a = doorA.GetComponent<ExitDoor>();
                if (a != null) { a.exitIndex = 0; hub.exitA = a; }
            }

            // ③ 南侧集合平台（与东侧平台内容一致：地面 + 三面矮墙 + 圆盘 + 立牌 + 灯 + 花箱）
            BuildSouthPlaza();

            // ④ 备用走廊锚点 / 状态牌 / 地面虚线，并写回路线表
            var route = GameObject.Find("PaperRouteScenario")?.GetComponent<PaperRouteScenario>();
            if (route == null)
            {
                Debug.LogWarning("[Setup] 第59轮：找不到 PaperRouteScenario，跳过走廊装配");
                return;
            }
            var anchors = GameObject.Find("RouteAnchors57");
            if (anchors == null) anchors = new GameObject("RouteAnchors57");
            ApplyExitBCorridors(route, anchors.transform);

            // ⑤ 路线牌 / 知识牌弹窗化
            AttachSignPopups(route);

            // 流程与箭头挂上出口统筹
            var flow = UnityEngine.Object.FindFirstObjectByType<DrillFlowDirector>();
            if (flow != null) flow.hub = hub;
            var stageTwo = UnityEngine.Object.FindFirstObjectByType<StageTwoFlow>();
            if (stageTwo != null) stageTwo.hub = hub;
            route.hub = hub;

            EditorUtility.SetDirty(route);
            Debug.Log("[Setup] ✔ 第 59 轮：南侧备用出口 + 集合平台（圆盘 -1.50/-10.20），双出口走廊，路线牌弹窗化");
        }

        // ================================================================
        // 第 60 轮：删除竖排路线牌 / 双出口封堵闸 / 双广场知识板 / 两出生点两出口路线 / 纸张避火
        // ================================================================
        static void SetupRound60()
        {
            // ① 删除场景中原有的竖排路线指示牌与走廊立式知识牌（知识点统一放到两门后的广场展板）
            string[] signPrefixes = { "Route57Sign_", "Route59Sign_", "PaperRouteSign_Door", "PaperRouteSign_Bypass" };
            string[] plaqueNames = { "PaperRouteKnowledgePlaque", "Route57Plaque_Electrical", "Route57Plaque_Pantry" };
            foreach (var go in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            {
                if (go == null) continue;
                bool kill = false;
                foreach (var p in signPrefixes) if (go.name.StartsWith(p)) { kill = true; break; }
                foreach (var n in plaqueNames) if (go.name == n) { kill = true; break; }
                if (kill) UnityEngine.Object.DestroyImmediate(go);
            }

            // 路线表里的旧牌引用清空（运行时 UpdateSigns 已做空值守卫）
            var route = GameObject.Find("PaperRouteScenario")?.GetComponent<PaperRouteScenario>();
            if (route != null && route.routeSets != null)
            {
                foreach (var s in route.routeSets)
                {
                    if (s == null) continue;
                    s.signA = null; s.signB = null; s.signC = null; s.signD = null;
                }
            }

            // ② 两个出口各挂封堵闸：推荐出口解封，另一出口在门洞用火/烟/实体阻挡封堵
            var exits = UnityEngine.Object.FindObjectsByType<ExitDoor>(FindObjectsSortMode.None);
            foreach (var d in exits)
            {
                if (d == null) continue;
                var gate = d.GetComponent<ExitGate>();
                if (gate == null) gate = d.gameObject.AddComponent<ExitGate>();
                gate.EnsureBuilt();
                gate.SetBlocked(false);
            }

            // ③ 路线 2 改指北侧备用出口（路线 1 仍指东侧主出口）；纸张路线保留东侧出口
            var anchors = GameObject.Find("RouteAnchors57");
            if (anchors == null) anchors = new GameObject("RouteAnchors57");
            Vector3 doorB = new Vector3(3.60f, 0.02f, 9.60f);
            if (route != null && route.routeSets != null)
            {
                foreach (var s in route.routeSets)
                {
                    if (s == null) continue;
                    if (s.scenarioKey.Contains("电气"))
                    {
                        s.exitIndexB = 1;
                        var b = MakeAnchors(anchors.transform, "Route60Electrical_B", new[]
                        {
                            new Vector3(-1.60f, 0.02f, 1.20f), new Vector3(-1.20f, 0.02f, 4.60f),
                            new Vector3(-0.40f, 0.02f, 6.60f), new Vector3(1.60f, 0.02f, 8.40f)
                        });
                        s.routeBAnchors = b;
                        BuildPaperRouteDashes("Route57Line_Electrical_B",
                            DashLine(new Vector3(-2.40f, 0.02f, 2.05f), b, doorB),
                            new Color(0.10f, 0.82f, 0.96f), "Route60ElectricalLineB");
                    }
                    else if (s.scenarioKey.Contains("茶水间"))
                    {
                        s.exitIndexB = 1;
                        var b = MakeAnchors(anchors.transform, "Route60Pantry_B", new[]
                        {
                            new Vector3(1.60f, 0.02f, 7.00f), new Vector3(1.20f, 0.02f, 6.00f),
                            new Vector3(1.00f, 0.02f, 5.60f), new Vector3(2.40f, 0.02f, 9.20f)
                        });
                        s.routeBAnchors = b;
                        BuildPaperRouteDashes("Route57Line_Pantry_B",
                            DashLine(new Vector3(3.60f, 0.02f, 8.20f), b, doorB),
                            new Color(0.10f, 0.82f, 0.96f), "Route60PantryLineB");
                    }
                }
            }

            // ④ 南侧平台复制一套通用知识墙 + 三情景专属展板，面朝北（对着南侧备用出口）
            BuildSouthPlazaKnowledgeBoards();

            Debug.Log("[Setup] ✔ 第 60 轮：竖排路线牌已删、双出口封堵闸装配、双广场知识板、两出生点/两出口路线、纸张避火位");
        }

        /// <summary>南侧集合平台后的通用知识墙 + 三情景展板（与东侧广场内容一致，朝向室内）。</summary>
        static void BuildSouthPlazaKnowledgeBoards()
        {
            var plazaB = GameObject.Find("OutdoorPlazaB");
            if (plazaB == null) return;

            // 通用知识墙：中心 (3.60, 13.30)，面朝南（yaw 180，画布正面 -Z 对着从北侧出口走出来的玩家）
            var wallGo = plazaB.transform.Find("SouthPlazaKnowledgeWall")?.gameObject;
            if (wallGo == null)
            {
                wallGo = new GameObject("SouthPlazaKnowledgeWall");
                wallGo.transform.SetParent(plazaB.transform, false);
            }
            var wall = wallGo.GetComponent<PlazaKnowledgeBoard>();
            if (wall == null) wall = wallGo.AddComponent<PlazaKnowledgeBoard>();
            wall.boardCenter = new Vector3(3.60f, 0f, 13.30f);
            wall.facingYaw = 180f;
            wall.reverseOrder = false;
            wall.panelBottom = 0.62f;
            wall.floorTextCenter = new Vector3(3.60f, 0.02f, 11.40f);
            wall.floorTextYaw = 180f;

            // 三情景专属展板：沿北墙排开，面朝南
            var kbGo = plazaB.transform.Find("SouthScenarioKnowledgeBoards")?.gameObject;
            if (kbGo == null)
            {
                kbGo = new GameObject("SouthScenarioKnowledgeBoards");
                kbGo.transform.SetParent(plazaB.transform, false);
            }
            var kb = kbGo.GetComponent<ScenarioKnowledgeBoards>();
            if (kb == null) kb = kbGo.AddComponent<ScenarioKnowledgeBoards>();
            kb.EnsureDefaults();
            if (kb.boards != null && kb.boards.Length >= 3)
            {
                kb.boards[0].center = new Vector3(2.10f, 0f, 13.30f);
                kb.boards[0].yaw = 180f;
                kb.boards[1].center = new Vector3(3.60f, 0f, 13.30f);
                kb.boards[1].yaw = 180f;
                kb.boards[2].center = new Vector3(5.10f, 0f, 13.30f);
                kb.boards[2].yaw = 180f;
            }
        }

        static void BuildSouthPlaza()
        {
            var root = GameObject.Find("OutdoorPlazaB");
            if (root == null) root = new GameObject("OutdoorPlazaB");
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            // 第 91 轮：北翼空地与东翼统一放大到 8.50 × 11.00 m（x -0.65~7.85，z 9.60~20.60），
            // 南缘接北门 z=9.60，北缘 z=20.60；东北角由 PlazaConnector 与东翼连通。
            const float cx = 3.60f, cz = 15.10f, w = 8.50f, d = 11.00f;
            var groundMat = EnsureSetupMaterial("Assets/Materials/PlazaGroundMat.mat",
                new Color(0.46f, 0.47f, 0.45f), 0.06f);
            var lowWallMat = EnsureSetupMaterial("Assets/Materials/PlazaFenceMat.mat",
                new Color(0.70f, 0.69f, 0.66f), 0.08f);
            var yellowMat = EnsureSetupMaterial("Assets/Materials/PlazaMarkMat.mat",
                new Color(0.92f, 0.78f, 0.16f), 0.20f, new Color(0.30f, 0.24f, 0.02f));
            var greenMat = EnsureSetupMaterial("Assets/Materials/PlazaSignMat.mat",
                new Color(0.10f, 0.48f, 0.24f), 0.20f, new Color(0.12f, 0.42f, 0.18f));

            Boxing(root.transform, "PlazaBGround", new Vector3(cx, -0.05f, cz), new Vector3(w, 0.10f, d), groundMat, true);
            // 北门（z=9.60）到广场南缘（z=9.60）之间补一条带碰撞体的门槛接驳地面，玩家出门不悬空。
            Boxing(root.transform, "PlazaBThreshold", new Vector3(3.60f, -0.054f, 9.68f),
                new Vector3(1.50f, 0.10f, 0.34f), groundMat, true);
            Boxing(root.transform, "PlazaBFence_South", new Vector3(cx, 0.55f, cz + d * 0.5f - 0.05f), new Vector3(w, 1.10f, 0.10f), lowWallMat, true);
            Boxing(root.transform, "PlazaBFence_West", new Vector3(cx - w * 0.5f + 0.05f, 0.55f, cz), new Vector3(0.10f, 1.10f, d), lowWallMat, true);
            Boxing(root.transform, "PlazaBFence_East", new Vector3(cx + w * 0.5f - 0.05f, 0.55f, cz), new Vector3(0.10f, 1.10f, d), lowWallMat, true);

            Transform ring = root.transform.Find("PlazaBRing");
            if (ring != null && (ring.GetComponent<MeshFilter>() == null || ring.GetComponent<MeshFilter>().sharedMesh == null))
                UnityEngine.Object.DestroyImmediate(ring.gameObject);
            if (ring == null)
            {
                var rg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                rg.name = "PlazaBRing";
                ring = rg.transform;
                ring.SetParent(root.transform, false);
                var rc = rg.GetComponent<Collider>();
                if (rc != null) UnityEngine.Object.DestroyImmediate(rc);
            }
            ring.localPosition = new Vector3(3.60f, 0.005f, 11.80f);
            ring.localRotation = Quaternion.identity;
            ring.localScale = new Vector3(2.60f, 0.005f, 2.60f);
            var rmr = ring.GetComponent<MeshRenderer>();
            if (rmr != null) { rmr.sharedMaterial = yellowMat; rmr.shadowCastingMode = ShadowCastingMode.Off; }

            Boxing(root.transform, "PlazaBSign", new Vector3(4.90f, 1.05f, 13.10f), new Vector3(0.06f, 1.80f, 1.20f), greenMat, true);
            Boxing(root.transform, "PlazaBSign_POST", new Vector3(4.90f, 0.45f, 13.10f), new Vector3(0.10f, 0.90f, 0.10f), lowWallMat, false);

            for (int i = 0; i < 2; i++)
            {
                float lx = i == 0 ? 2.00f : 5.40f;
                float lz = i == 0 ? 10.40f : 16.80f;
                Boxing(root.transform, "PlazaBLampPost_" + (i + 1), new Vector3(lx, 1.60f, lz), new Vector3(0.12f, 3.20f, 0.12f), lowWallMat, false);
                Boxing(root.transform, "PlazaBLampHead_" + (i + 1), new Vector3(lx, 3.28f, lz), new Vector3(0.34f, 0.20f, 0.34f), yellowMat, false);
                var lightGo = root.transform.Find("PlazaBLamp_" + (i + 1));
                if (lightGo == null)
                {
                    var lg = new GameObject("PlazaBLamp_" + (i + 1));
                    lightGo = lg.transform;
                    lightGo.SetParent(root.transform, false);
                    var l = lg.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.color = new Color(1.0f, 0.95f, 0.82f);
                    l.intensity = 1.6f;
                    l.range = 7.0f;
                    l.shadows = LightShadows.None;
                }
                lightGo.position = new Vector3(lx, 3.05f, lz);
            }

            Boxing(root.transform, "PlazaBPlanter_1", new Vector3(1.50f, 0.28f, 10.30f), new Vector3(0.90f, 0.55f, 0.55f), lowWallMat, true);
            Boxing(root.transform, "PlazaBPlanter_2", new Vector3(5.70f, 0.28f, 16.60f), new Vector3(0.90f, 0.55f, 0.55f), lowWallMat, true);
        }

        // 第 64 轮：向北扩区。原房间 z∈[-8.0,4.0]，新区 z∈[4.0,9.6]：
        //  z[4.0,5.4] 过道 → z[5.4,7.8] 三个办公工位 → z[7.8,9.6] 东侧新茶水间；
        //  北墙 z=9.60 开 1.5 m 门洞（中心 x=3.60）接北侧备用出口与镜像广场。
        static void SetupRound64Wing()
        {
            var root = GameObject.Find("FireSafety");
            if (root == null) root = new GameObject("FireSafety");

            var groundMat = EnsureSetupMaterial("Assets/Materials/PlazaGroundMat.mat",
                new Color(0.46f, 0.47f, 0.45f), 0.06f);
            var wallMat = EnsureSetupMaterial("Assets/Materials/OfficeWallMat.mat",
                new Color(0.62f, 0.50f, 0.38f), 0.05f);
            var deskMat = EnsureSetupMaterial("Assets/Materials/OfficeDeskMat.mat",
                new Color(0.42f, 0.30f, 0.20f), 0.08f);
            var seatMat = EnsureSetupMaterial("Assets/Materials/OfficeSeatMat.mat",
                new Color(0.30f, 0.34f, 0.38f), 0.10f);

            // 新区地板（x -6.75~7.25，z 4.0~9.6），顶面与室内地砖齐平
            Boxing(root.transform, "WingNFloor", new Vector3(0.25f, -0.05f, 6.80f),
                new Vector3(14.00f, 0.10f, 5.60f), groundMat, true);

            // 与旧房间之间的分隔墙，中央留 2.0 m 过道门洞（x -1.00~1.00）
            Boxing(root.transform, "WingNDivider_West", new Vector3(-3.875f, 1.50f, 4.00f),
                new Vector3(5.75f, 3.00f, 0.20f), wallMat, true);
            Boxing(root.transform, "WingNDivider_East", new Vector3(4.125f, 1.50f, 4.00f),
                new Vector3(6.25f, 3.00f, 0.20f), wallMat, true);

            // 旧房间北侧原有一整条美术墙（wall_standard_wood_alt_3 等，z≈3.80~4.19），
            // 会把过道门洞 x∈[-1.00,1.00] 封住。门洞范围内的美术墙段在这里拆除，
            // 门洞两侧由上面两段分隔墙收口；门洞之外的美术墙被分隔墙遮挡，不影响通行。
            foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r == null) continue;
                string n = r.name;
                bool northArt = n.StartsWith("wall_standard_wood_alt_3")
                    || n.StartsWith("wall_standard_wood_alt_1");
                if (!northArt) continue;
                var b = r.bounds;
                bool inDoorway = b.min.x < 1.05f && b.max.x > -1.05f && b.min.z > 3.4f && b.max.z < 4.6f;
                if (inDoorway) UnityEngine.Object.DestroyImmediate(r.gameObject);
            }

            // 新区西、东两侧外墙
            Boxing(root.transform, "WingNWestWall", new Vector3(-6.755f, 1.50f, 6.80f),
                new Vector3(0.20f, 3.00f, 5.60f), wallMat, true);
            Boxing(root.transform, "WingNEastWall", new Vector3(7.155f, 1.50f, 6.80f),
                new Vector3(0.20f, 3.00f, 5.60f), wallMat, true);

            // 北墙，门洞 x 2.85~4.35（1.5 m），接北门
            Boxing(root.transform, "WingNNorthWall_West", new Vector3(-1.95f, 1.50f, 9.60f),
                new Vector3(9.60f, 3.00f, 0.20f), wallMat, true);
            Boxing(root.transform, "WingNNorthWall_East", new Vector3(5.80f, 1.50f, 9.60f),
                new Vector3(2.90f, 3.00f, 0.20f), wallMat, true);

            // 两个办公工位（z≈6.60，分列东西两侧）；第 72 轮移除压在中央逃生过道的中桌，
            // 保证 x∈[-1,1]、z 4.0~9.6 主过道净空（韩国「대피로 확보 / 통로 적치물 금지」）。
            var pods = new (float x, string name)[]
            {
                (-4.75f, "WingNDesk_1"),
                (4.75f, "WingNDesk_3"),
            };
            foreach (var pod in pods)
            {
                Boxing(root.transform, pod.name, new Vector3(pod.x, 0.40f, 6.60f),
                    new Vector3(1.60f, 0.08f, 0.80f), deskMat, true);
            }

            // 新茶水间（z 7.80~9.60，东侧 x 1.60~6.80）：隔断 + 台面 + 茶几 + 书柜 + 凳
            Boxing(root.transform, "WingNBreakPart", new Vector3(1.60f, 1.50f, 8.70f),
                new Vector3(0.12f, 3.00f, 1.80f), wallMat, true);
            Boxing(root.transform, "WingNCounter", new Vector3(4.20f, 0.45f, 9.10f),
                new Vector3(3.60f, 0.90f, 0.60f), deskMat, true);
            Boxing(root.transform, "WingNCoffeeTable", new Vector3(3.60f, 0.35f, 8.45f),
                new Vector3(1.20f, 0.06f, 0.80f), deskMat, true);
            Boxing(root.transform, "WingNBookshelf", new Vector3(6.30f, 0.90f, 8.90f),
                new Vector3(0.50f, 1.80f, 1.00f), deskMat, true);
            Boxing(root.transform, "WingNStool", new Vector3(2.40f, 0.30f, 8.55f),
                new Vector3(0.40f, 0.60f, 0.40f), seatMat, true);

            Debug.Log("[Setup] ✔ 第 64 轮：北侧新区装配完成（过道 / 三工位 / 新茶水间 / 北墙门洞）。");
        }

        // 5.8c 第 66 轮：按韩国消防「대피로 확보 / 通行로 적치물 금지」清理挡道座椅。
        // 保留工位配套滚轮办公椅（office_chair / simple_office_chair_variant / standard_office_chair_1 / stool_2）；
        // 清除散落在走道与大厅的访客椅（modern_chair / simple_chair_1）以及新区遗留的 WingNChair_1/2/3。
        static void ClearR66VisitorChairs()
        {
            int removed = 0;
            var all = UnityEngine.Object.FindObjectsOfType<Transform>(true);
            foreach (var t in all)
            {
                if (t == null) continue;
                string n = t.name;
                bool legacy = n == "WingNChair_1" || n == "WingNChair_2" || n == "WingNChair_3";
                bool visitor = n.StartsWith("modern_chair") || n.StartsWith("simple_chair_1");
                if (!legacy && !visitor) continue;
                var p = t.position;
                Debug.Log($"[Setup] R66 清除座椅 {n} @({p.x:0.00},{p.z:0.00})");
                UnityEngine.Object.DestroyImmediate(t.gameObject, true);
                removed++;
            }
            Debug.Log($"[Setup] ✔ 第 66 轮：清理走道 / 大厅访客椅 {removed} 把，保障대피로净空。");
        }

        // 5.8d 第 67 轮：北侧新区（z 4.0~9.6）原本只有门灯与室外广场灯，室内整体偏暗。
        // 按「顶灯照亮房间、台灯/落地灯/壁灯补光」分层补齐：吸顶灯（顶灯）+ 工位台灯 + 茶水间落地灯 + 墙面壁灯。
        // 光源统一为暖白光、无阴影；灯体造型与旧室吸顶灯保持同一套材质口径。
        static void SetupRound67WingLighting()
        {
            var root = GameObject.Find("WingLighting");
            if (root == null)
            {
                root = new GameObject("WingLighting");
                root.transform.position = Vector3.zero;
                root.transform.rotation = Quaternion.identity;
                root.transform.localScale = Vector3.one;
            }

            var shadeMat = EnsureSetupMaterial("Assets/Materials/WingLampShadeMat.mat",
                new Color(1f, 0.96f, 0.88f), 0.6f, emission: new Color(1f, 0.92f, 0.78f) * 1.2f);
            var bodyMat = EnsureSetupMaterial("Assets/Materials/WingLampBodyMat.mat",
                new Color(0.24f, 0.23f, 0.21f), 0.45f);

            Color warmWhite = new Color(1f, 0.94f, 0.84f);

            // ① 顶灯：三工位正上方各一盏吸顶灯 + 一盏覆盖茶水间，范围 6 m，暖白 1.1
            var ceilingPts = new[]
            {
                new Vector3(-4.75f, 2.92f, 6.60f),
                new Vector3(0.00f, 2.92f, 6.60f),
                new Vector3(4.75f, 2.92f, 6.60f),
                new Vector3(4.20f, 2.92f, 8.70f)
            };
            for (int i = 0; i < ceilingPts.Length; i++)
            {
                Transform disc = root.transform.Find("WingCeiling_" + (i + 1));
                if (disc == null)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    go.name = "WingCeiling_" + (i + 1);
                    var c = go.GetComponent<Collider>();
                    if (c != null) UnityEngine.Object.DestroyImmediate(c);
                    disc = go.transform;
                    disc.SetParent(root.transform, false);
                }
                disc.position = ceilingPts[i];
                disc.localScale = new Vector3(0.30f, 0.015f, 0.30f);
                var mr = disc.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = shadeMat;
                AddPointLight(disc, "WingCeilingLight_" + (i + 1), warmWhite, 1.1f, 6.0f, -0.02f);
            }

            // ② 工位台灯：桌面右侧小台灯（底座 + 灯杆 + 灯头），暖白 0.45、范围 3 m，补桌面照度
            float[] podXs = { -4.75f, 0.00f, 4.75f };
            for (int i = 0; i < podXs.Length; i++)
            {
                Transform desk = root.transform.Find("WingDeskLamp_" + (i + 1));
                if (desk == null)
                {
                    var go = new GameObject("WingDeskLamp_" + (i + 1));
                    desk = go.transform;
                    desk.SetParent(root.transform, false);
                }
                desk.position = new Vector3(podXs[i] + 0.90f, 0f, 6.60f);
                desk.localRotation = Quaternion.identity;
                desk.localScale = Vector3.one;
                Boxing(desk, "Base", new Vector3(0f, 0.03f, 0f), new Vector3(0.18f, 0.06f, 0.18f), bodyMat, false);
                Boxing(desk, "Stem", new Vector3(0f, 0.26f, 0f), new Vector3(0.05f, 0.44f, 0.05f), bodyMat, false);
                Boxing(desk, "Head", new Vector3(0f, 0.50f, 0f), new Vector3(0.22f, 0.10f, 0.22f), shadeMat, false);
                AddPointLight(desk, "DeskLight", warmWhite, 0.45f, 3.0f, 0.50f);
            }

            // ③ 茶水间落地灯：角落立柱 + 灯头，暖白 0.5、范围 3.5 m
            Transform floor = root.transform.Find("WingFloorLamp");
            if (floor == null)
            {
                var go = new GameObject("WingFloorLamp");
                floor = go.transform;
                floor.SetParent(root.transform, false);
            }
            floor.position = new Vector3(2.20f, 0f, 8.70f);
            floor.localRotation = Quaternion.identity;
            floor.localScale = Vector3.one;
            Boxing(floor, "Post", new Vector3(0f, 0.75f, 0f), new Vector3(0.10f, 1.50f, 0.10f), bodyMat, false);
            Boxing(floor, "Head", new Vector3(0f, 1.52f, 0f), new Vector3(0.30f, 0.18f, 0.30f), shadeMat, false);
            AddPointLight(floor, "FloorLight", warmWhite, 0.5f, 3.5f, 1.50f);

            // ④ 壁灯：东西墙各两盏贴墙发光灯座，暖白 0.5、范围 4 m，消除墙角暗区
            var sconcePts = new[]
            {
                new Vector3(-6.65f, 2.15f, 5.40f),
                new Vector3(-6.65f, 2.15f, 8.20f),
                new Vector3(7.15f, 2.15f, 5.40f),
                new Vector3(7.15f, 2.15f, 8.20f)
            };
            for (int i = 0; i < sconcePts.Length; i++)
            {
                Transform sconce = root.transform.Find("WingSconce_" + (i + 1));
                if (sconce == null)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = "WingSconce_" + (i + 1);
                    var c = go.GetComponent<Collider>();
                    if (c != null) UnityEngine.Object.DestroyImmediate(c);
                    sconce = go.transform;
                    sconce.SetParent(root.transform, false);
                }
                sconce.position = sconcePts[i];
                sconce.localScale = new Vector3(0.12f, 0.30f, 0.12f);
                var mr = sconce.GetComponent<MeshRenderer>();
                if (mr != null) mr.sharedMaterial = shadeMat;
                AddPointLight(sconce, "SconceLight", warmWhite, 0.5f, 4.0f, 0f);
            }

            // ⑤ 纸张档案区顶灯（R98）：火桌与北侧来路线正上方一盏吸顶灯，暖白 1.25、范围 6 m，
            //    未起火（火灾初起之前）时保证纸张区照度可供人正常行走；起火后再由 FireLight 转昏暗氛围。
            Transform paperDisc = root.transform.Find("PaperCeilingDisc");
            if (paperDisc == null)
            {
                var pgo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pgo.name = "PaperCeilingDisc";
                var pc = pgo.GetComponent<Collider>();
                if (pc != null) UnityEngine.Object.DestroyImmediate(pc);
                paperDisc = pgo.transform;
                paperDisc.SetParent(root.transform, false);
            }
            paperDisc.position = new Vector3(-4.50f, 2.92f, -4.30f);
            paperDisc.localScale = new Vector3(0.32f, 0.015f, 0.32f);
            var paperMr = paperDisc.GetComponent<MeshRenderer>();
            if (paperMr != null) paperMr.sharedMaterial = shadeMat;
            AddPointLight(paperDisc, "PaperCeilingLight", warmWhite, 1.25f, 6.0f, -0.02f);

            Debug.Log("[Setup] ✔ 第 67 轮：新区照明补齐（吸顶灯 4 / 工位台灯 3 / 落地灯 1 / 壁灯 4）；R98 纸张区补顶灯 1，暖白光分层照亮房间。");
        }

        // ================================================================
        // 第 68 轮：新区清障 / 茶水间复制 / 休闲区 / 北门门体 / 知识板文字翻正
        // 依据：NFPC 101  소형소화기 보행거리 ≤20 m·거치 높이 ≤1.5 m·표지 부착；
        //       NFTC 303  유도등·유도표지 상시 점등；대피로 적치물 금지（국민안전24 / 재난안전포털）。
        // ================================================================
        static void SetupRound68Wing()
        {
            BuildR68PantryCopy();
            BuildR68Lounge();
            // 清障与北门门体重置放在所有路线/门体装配（SetupRound59/60）之后执行，避免被后续流程覆盖。
            Debug.Log("[Setup] ✔ 第 68 轮：新区清障 / 茶水间复制 / 休闲区 / 北门门体 / 知识板翻正完成。");
        }

        // ① 清除新区（z 4.0~9.6）地面横放的散落杂物：纸箱 RouteBox_*、烧焦纸片 RoutePaper_*。
        //    保留路线虚线箭头、立柱、灯具、固定家具、火情/烟雾 VFX、灭火器、出生点、路线 blocker 与室外广场件。
        static void ClearR68WingDebris()
        {
            int removed = 0;
            var all = UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var tr in all)
            {
                if (tr == null) continue;
                var p = tr.position;
                if (p.z <= 4.0f || p.z >= 9.6f) continue;
                string n = tr.name;
                bool loose = n.StartsWith("RouteBox_") || n.StartsWith("RoutePaper_");
                if (!loose) continue;
                Debug.Log($"[Setup] R68 清除新区散落杂物 {n} @({p.x:0.00},{p.z:0.00})");
                UnityEngine.Object.DestroyImmediate(tr.gameObject, true);
                removed++;
            }
            Debug.Log($"[Setup] ✔ 第 68 轮：新区地面散落杂物清除 {removed} 件，保障대피로净空。");
        }

        // ② 把旧区域茶水间（两台台面 + 微波炉 + 水杯）1:1 复制到新区东侧，相对布局与旧室一致。
        static void BuildR68PantryCopy()
        {
            var root = GameObject.Find("FireSafety") ?? new GameObject("FireSafety");

            // 清掉上一轮装配遗留的复制组，保证幂等
            var oldGroup = root.transform.Find("PantryCopy");
            if (oldGroup != null) UnityEngine.Object.DestroyImmediate(oldGroup.gameObject, true);
            var group = new GameObject("PantryCopy");
            group.transform.SetParent(root.transform, false);

            // 旧室茶水间源对象（旧室 z<0）：两台台面 + 微波炉 + 桌面水杯
            Transform FindOld(string exact)
            {
                foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (tr != null && tr.name == exact && tr.position.z < 0f) return tr;
                }
                return null;
            }

            // 旧室台面沿东墙南北排布：x≈6.68，z=-0.74 / -1.74。
            // 新区东侧镜像排布：x≈6.55，z=8.20 / 7.20；统一平移量。
            Vector3 counterAOld = new Vector3(6.68f, 0f, -0.74f);
            Vector3 counterANew = new Vector3(6.55f, 0f, 8.20f);
            Vector3 delta = counterANew - counterAOld;

            Transform[] sources =
            {
                FindOld("counter_b_3"), FindOld("counter_b_3 (1)"),
                FindOld("microwave_old")
            };
            foreach (var src in sources)
            {
                if (src == null) continue;
                var copy = UnityEngine.Object.Instantiate(src.gameObject);
                copy.name = src.name + "_Copy";
                copy.transform.SetParent(group.transform, false);
                copy.transform.position = src.position + delta;
                copy.transform.localRotation = src.localRotation;
                copy.transform.localScale = src.localScale;
            }

            // 桌面上的水杯（coffee_cup / coffee_cup_f）随台面一起平移
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || tr.position.z >= 0f) continue;
                string n = tr.name;
                if (!n.StartsWith("coffee_cup")) continue;
                var copy = UnityEngine.Object.Instantiate(tr.gameObject);
                copy.name = n + "_Copy";
                copy.transform.SetParent(group.transform, false);
                copy.transform.position = tr.position + delta;
                copy.transform.localRotation = tr.localRotation;
                copy.transform.localScale = tr.localScale;
            }
        }

        // ③ 新区西侧休闲区：小圆桌 + 两把休闲椅（仿旧室家具口径，不挡中央过道）。
        static void BuildR68Lounge()
        {
            var root = GameObject.Find("FireSafety") ?? new GameObject("FireSafety");
            var oldGroup = root.transform.Find("WingLounge");
            if (oldGroup != null) UnityEngine.Object.DestroyImmediate(oldGroup.gameObject, true);
            var group = new GameObject("WingLounge");
            group.transform.SetParent(root.transform, false);

            string tablePath = "Assets/VNB - Office Set/Prefabs/Furniture/table_circular.prefab";
            string chairPath = "Assets/VNB - Office Set/Prefabs/Furniture/modern_chair.prefab";

            var table = AssetDatabase.LoadAssetAtPath<GameObject>(tablePath);
            if (table != null)
            {
                var t = UnityEngine.Object.Instantiate(table);
                t.name = "LoungeTable";
                t.transform.SetParent(group.transform, false);
                t.transform.position = new Vector3(-5.20f, 0f, 8.50f);
                t.transform.localRotation = Quaternion.identity;
            }

            var chair = AssetDatabase.LoadAssetAtPath<GameObject>(chairPath);
            if (chair != null)
            {
                Vector3[] chairPos = { new Vector3(-5.20f, 0f, 7.95f), new Vector3(-5.20f, 0f, 9.05f) };
                for (int i = 0; i < chairPos.Length; i++)
                {
                    var c = UnityEngine.Object.Instantiate(chair);
                    c.name = "LoungeChair_" + (i + 1);
                    c.transform.SetParent(group.transform, false);
                    c.transform.position = chairPos[i];
                    c.transform.localRotation = Quaternion.Euler(0f, i == 0 ? 0f : 180f, 0f);
                }
            }
        }

        // ④ 北门门体重置：上一轮把门扇相对铰链居中，导致开门绕中轴、门洞被挡住。
        //    这里从 door_b_variant 预制体重新克隆自然铰链，摆到北门门洞，与东门同一套门扇与开关方式。
        static void ApplyR68NorthDoorFix()
        {
            var doorB = GameObject.Find("ExitDoorB");
            if (doorB == null) return;
            var comp = doorB.GetComponent<ExitDoor>();
            if (comp == null) comp = doorB.AddComponent<ExitDoor>();

            // 拆掉旧的居中克隆体
            var oldLeaf = GameObject.Find("ExitDoorBLeaf");
            if (oldLeaf != null) UnityEngine.Object.DestroyImmediate(oldLeaf.gameObject, true);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DoorVariantPrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning("[Setup] R68：找不到 door_b_variant 预制体，北门保留回退门体。");
                return;
            }

            var leaf = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            leaf.name = "ExitDoorBLeaf";
            leaf.transform.SetParent(doorB.transform, false);
            // 北门朝北朝向室外（yaw 180），铰链落在门洞西侧边（x≈2.85），门板向东侧闭合门洞。
            leaf.transform.position = new Vector3(2.85f, 0f, 9.60f);
            leaf.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            leaf.transform.localScale = Vector3.one;

            comp.existingDoorRoot = leaf.transform;
            comp.existingOpenAngle = 95f;
            EditorUtility.SetDirty(doorB);
        }

        // ================================================================
        // 第 69 轮：拆除北门门洞正前遮挡物 / 清理残留木板杂物 / 门洞上方封楣 / 地面字翻正
        // 依据：NFTC 303 대피로·비상구 앞 적치물 금지；국민안전24 대피로 확보·유지。
        // ================================================================
        static void SetupRound69Wing()
        {
            // ① 拆除挡在北门（出口②）正前的旧茶水间台面 / 茶几 / 凳，把门洞与门前通道完全暴露。
            string[] remove = { "WingNCounter", "WingNCoffeeTable", "WingNStool" };
            foreach (var name in remove)
            {
                var t = FindTransformExact(name);
                if (t == null) continue;
                Debug.Log($"[Setup] R69 拆除北门遮挡 {name} @({t.position.x:0.00},{t.position.z:0.00})");
                UnityEngine.Object.DestroyImmediate(t.gameObject, true);
            }

            // ② 清理新区（z 4.0~9.6）残留的横放木板 / 散箱 / 废纸；路线虚线箭头、灯具、固定家具、火情 VFX 保留。
            int debris = 0;
            var all = UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var tr in all)
            {
                if (tr == null) continue;
                var p = tr.position;
                if (p.z <= 4.0f || p.z >= 9.6f) continue;
                string n = tr.name;
                bool loose = n.StartsWith("RouteBox_") || n.StartsWith("RoutePaper_")
                          || n.StartsWith("Plank_") || n.StartsWith("Debris_");
                if (!loose) continue;
                Debug.Log($"[Setup] R69 清理新区残留杂物 {n} @({p.x:0.00},{p.z:0.00})");
                UnityEngine.Object.DestroyImmediate(tr.gameObject, true);
                debris++;
            }

            // ③ 北门门洞上方补门楣封板（与北墙同色），避免门缝上方透光 / 穿帮；门自身小窗保留。
            var root = GameObject.Find("FireSafety") ?? new GameObject("FireSafety");
            var existingLintel = root.transform.Find("WingNNorthLintel");
            if (existingLintel == null)
            {
                var wallMat = EnsureSetupMaterial("Assets/Materials/OfficeWallMat.mat",
                    new Color(0.62f, 0.50f, 0.38f), 0.05f);
                Boxing(root.transform, "WingNNorthLintel", new Vector3(3.60f, 2.55f, 9.60f),
                    new Vector3(1.50f, 0.90f, 0.20f), wallMat, true);
            }

            Debug.Log($"[Setup] ✔ 第 69 轮：北门遮挡拆除、残留杂物 {debris} 件、门洞封楣完成。");
        }

        /// <summary>
        /// 第 70 轮：① 封北门（出口②）门扇与东侧墙体之间的透光缝隙；
        /// ② 电气 / 纸张路线 2 重指北侧备用出口并补全锚点链（穿分隔门洞进入新区折向北门）；
        /// ③ 茶水间路线 2 保持直出北侧备用出口，路线 1 保留原东侧通道。
        /// 韩国 NFTC 101 / NFPC 101 口径：疏散通道净宽保持、出口前不得堆物、两条独立疏散路线分别通向不同安全出口。
        /// </summary>
        static void SetupRound70()
        {
            // ① 北门门洞 x 2.85~4.35，门扇覆盖 2.85~3.82；右侧 3.82~4.35（0.53 m）用与北墙同色的
            //    固定侧封板补到门楣底（y 0~2.10），带实体碰撞体，杜绝透光 / 侧隙穿行。
            var root = GameObject.Find("FireSafety") ?? new GameObject("FireSafety");
            var wallMat = EnsureSetupMaterial("Assets/Materials/OfficeWallMat.mat",
                new Color(0.62f, 0.50f, 0.38f), 0.05f);
            if (root.transform.Find("WingNNorthJambRight") == null)
            {
                Boxing(root.transform, "WingNNorthJambRight",
                    new Vector3(4.085f, 1.05f, 9.60f),
                    new Vector3(0.53f, 2.10f, 0.20f), wallMat, true);
            }

            var route = GameObject.Find("PaperRouteScenario")?.GetComponent<PaperRouteScenario>();
            if (route == null || route.routeSets == null)
            {
                Debug.LogWarning("[Setup] R70：缺少 PaperRouteScenario，跳过路线重配");
                return;
            }
            var anchors = GameObject.Find("RouteAnchors57");
            if (anchors == null) anchors = new GameObject("RouteAnchors57");
            Vector3 doorB = new Vector3(3.60f, 0.02f, 9.60f);

            foreach (var s in route.routeSets)
            {
                if (s == null || string.IsNullOrEmpty(s.scenarioKey)) continue;

                if (s.scenarioKey.Contains("电气"))
                {
                    // 路线 2：西侧过道北上 → 穿分隔门洞（x -1.00~1.00）→ 新区 → 北门。
                    s.exitIndexB = 1;
                    var b = MakeAnchors(anchors.transform, "Route70Electrical_B", new[]
                    {
                        new Vector3(-1.60f, 0.02f, 1.20f), new Vector3(-1.40f, 0.02f, 3.00f),
                        new Vector3(-0.50f, 0.02f, 4.30f), new Vector3(-1.20f, 0.02f, 6.20f),
                        new Vector3(1.60f, 0.02f, 8.40f), new Vector3(3.00f, 0.02f, 9.10f)
                    });
                    s.routeBAnchors = b;
                    BuildPaperRouteDashes("Route57Line_Electrical_B",
                        DashLine(new Vector3(-2.40f, 0.02f, 2.05f), b, doorB),
                        new Color(0.10f, 0.82f, 0.96f), "Route70ElectricalLineB");
                }
                else if (s.scenarioKey.Contains("纸张"))
                {
                    // 路线 2：西侧通道北上 → 穿分隔门洞 → 新区 → 北门（与电气同走北侧备用出口）。
                    s.exitIndexB = 1;
                    var b = MakeAnchors(anchors.transform, "Route70Paper_B", new[]
                    {
                        new Vector3(-2.35f, 0.02f, -0.55f), new Vector3(-2.35f, 0.02f, 0.60f),
                        new Vector3(-1.20f, 0.02f, 2.60f), new Vector3(-0.50f, 0.02f, 4.30f),
                        new Vector3(-0.80f, 0.02f, 6.20f), new Vector3(1.60f, 0.02f, 8.00f),
                        new Vector3(3.00f, 0.02f, 9.10f)
                    });
                    s.routeBAnchors = b;
                    BuildPaperRouteDashes("PaperRouteLine_Bypass",
                        DashLine(new Vector3(-2.40f, 0.02f, -2.55f), b, doorB),
                        new Color(0.10f, 0.82f, 0.96f), "Route70PaperLineB");
                }
                else if (s.scenarioKey.Contains("茶水间"))
                {
                    // 路线 2：新茶水间直出北侧备用出口（末段贴近门扇）；路线 1 保留原东侧通道。
                    s.exitIndexB = 1;
                    var b = MakeAnchors(anchors.transform, "Route70Pantry_B", new[]
                    {
                        new Vector3(1.60f, 0.02f, 7.00f), new Vector3(1.20f, 0.02f, 6.00f),
                        new Vector3(1.00f, 0.02f, 5.60f), new Vector3(2.40f, 0.02f, 9.20f),
                        new Vector3(3.00f, 0.02f, 9.10f)
                    });
                    s.routeBAnchors = b;
                    BuildPaperRouteDashes("Route57Line_Pantry_B",
                        DashLine(new Vector3(3.60f, 0.02f, 8.20f), b, doorB),
                        new Color(0.10f, 0.82f, 0.96f), "Route70PantryLineB");
                }
            }

            Debug.Log("[Setup] ✔ 第 70 轮：北门右侧缝隙封板完成；电气 / 纸张 / 茶水间北侧出口路线锚点与虚线重配。");
        }

        // ================================================================
        // 第 71 轮：封北门上缝；拆除旧室内门并封洞；新区补装饰与第二组休闲家具；
        //           电气总闸迁出配电区；茶水间火源迁到新区西侧休闲区方位。
        // 依据：NFTC 101（小型灭火器步行距离 ≤20 m、取用高度 ≤1.5 m、前方净空）；
        //       NFPC 303（유도등·유도표지 상시 점등·방향 식별 가능）；
        //       대피로·비상구 앞 적치물 금지（대피로 확보·유지）。
        // ================================================================
        static void SetupRound71()
        {
            var root = GameObject.Find("FireSafety") ?? new GameObject("FireSafety");
            var wallMat = EnsureSetupMaterial("Assets/Materials/OfficeWallMat.mat",
                new Color(0.62f, 0.50f, 0.38f), 0.05f);

            // ① 北门门洞上方缝：原门楣下沿 y=2.10、门扇顶 y=2.02，残留约 0.08 m 透光缝；
            //    门楣封板下沿降到 y=1.98，与门扇顶 / 右侧封板叠压，封死缝隙。
            var lintel = root.transform.Find("WingNNorthLintel");
            if (lintel == null)
            {
                Boxing(root.transform, "WingNNorthLintel",
                    new Vector3(3.60f, 2.49f, 9.60f),
                    new Vector3(1.50f, 1.02f, 0.20f), wallMat, true);
            }
            else
            {
                lintel.localPosition = new Vector3(3.60f, 2.49f, 9.60f);
                lintel.localRotation = Quaternion.identity;
                lintel.localScale = new Vector3(1.50f, 1.02f, 0.20f);
            }

            // ② 删除旧室内门（door_b）及其门框，只动 z≈0、x 1.5~3.5 的那一组，
            //    保护东侧出口门框与北门隔断门框；门洞用同色墙封板补满，消除暗色高反光面。
            string[] removeNames = { "door_b", "Door Frame", "wall_medium_door_frame" };
            var allTransforms = UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var tr in allTransforms)
            {
                if (tr == null || System.Array.IndexOf(removeNames, tr.name) < 0) continue;
                Vector3 p = tr.position;
                if (p.z < -0.25f || p.z > 0.25f || p.x < 1.5f || p.x > 3.5f) continue;
                UnityEngine.Object.DestroyImmediate(tr.gameObject, true);
            }
            Boxing(root.transform, "R71RoomDoorSeal",
                new Vector3(2.515f, 1.05f, 0.00f),
                new Vector3(1.47f, 2.10f, 0.12f), wallMat, true);

            // ③ 电气总闸从机柜正后方挪到北墙西段（与配电柜拉开间隔，不再叠在同一立面）；
            //    供电电缆随新闸位重接，不悬空。距配电柜 ≤2.5 m（NFTC 101 取用可达性）。
            var powerBox = GameObject.Find("PowerBox");
            if (powerBox != null)
            {
                powerBox.transform.position = new Vector3(-3.60f, 1.35f, 3.68f);
                powerBox.transform.rotation = Quaternion.identity;
            }
            var cable = GameObject.Find("PowerCable");
            if (cable != null)
            {
                var lr = cable.GetComponent<LineRenderer>();
                if (lr != null)
                {
                    lr.useWorldSpace = true;
                    lr.positionCount = 3;
                    lr.SetPosition(0, new Vector3(-2.22f, 1.04f, 3.10f));
                    lr.SetPosition(1, new Vector3(-2.90f, 0.95f, 3.55f));
                    lr.SetPosition(2, new Vector3(-3.52f, 1.30f, 3.68f));
                }
            }

            // ④ 第 94 轮确认茶水间起火点：东侧电器台面（微波炉/饮水机）上方，与「台面电器起火」剧情一致；
            //    局部烟区 / 全局烟区按 followFires 自动跟随。西侧保留为休息区，不放火源。
            var pantryFirePos = new Vector3(6.44f, 1.30f, 8.20f);
            var pantryFire = GameObject.Find("PantryFire");
            if (pantryFire != null) pantryFire.transform.position = pantryFirePos;
            var pantrySmoke = GameObject.Find("PantrySmoke");
            if (pantrySmoke != null)
                pantrySmoke.transform.position = pantryFirePos + new Vector3(0f, 0.44f, 0f);
            var pantryPoint = GameObject.Find("ExtinguishPoint_Pantry");
            if (pantryPoint != null)
                pantryPoint.transform.position = new Vector3(4.55f, 0.02f, 8.20f);

            // 03 号灭火器就近挂东墙（NFTC 101：步行距离 ≤20 m、取用高度 ≤1.5 m、前方净空；
            // 距火源 2.15~3.6 m（超出危险半径 +0.6 m 安全余量），避开台面 B/C 家具碰撞体；东墙内面 x≈7.06，
            // 墙内法线指向房间为 -X，故「瓶心指向墙面」的 wallNormal 取 +X（背板在瓶身后侧朝墙）。
            // 第 95 轮：灭火器与东墙报警点沿墙分开 ≥1.5 m（瓶近电器台面，报警点靠隔断门一侧）。
            var ext03Pos = new Vector3(6.92f, 0.75f, 6.05f);
            var ext03 = GameObject.Find("Extinguisher03");
            if (ext03 != null)
            {
                ext03.transform.position = ext03Pos;
                ext03.transform.rotation = Quaternion.identity;
            }
            SetupExtinguisherWallBracket(ext03Pos, Vector3.right, "Extinguisher03_Bracket");

            var sc = GameObject.Find("DrillScenario")?.GetComponent<DrillScenario>();
            if (sc != null && sc.scenarios != null && sc.scenarios.Length >= 3)
                sc.scenarios[2].extinguisherHome = ext03Pos;

            // 情景三出生点朝向新火源（出生即面向起火点，不背对）。
            var spawnGroup3 = GameObject.Find("SpawnGroup03");
            if (spawnGroup3 != null)
            {
                foreach (Transform sp in spawnGroup3.transform)
                {
                    if (sp == null) continue;
                    Vector3 dir = pantryFirePos - sp.position; dir.y = 0f;
                    if (dir.sqrMagnitude > 0.001f) sp.rotation = Quaternion.LookRotation(dir);
                }
            }

            // ⑤ 新区装饰 + 第二组休闲家具：挂画 / 绿植 / 小圆桌 + 两椅 / 小柜；
            //    中央过道（x -1.00~1.00）与三条疏散虚线全部净空，家具贴边摆放。
            BuildR71WingDecor(root.transform);

            Debug.Log("[Setup] ✔ 第 71 轮：北门上缝封板；旧室内门拆除并封洞；新区装饰与第二组休闲家具；总闸迁北墙西段；茶水间火源迁西休闲区。");
        }

        // ⑤ 新区贴边装饰与第二组休闲桌椅（不占中央逃生过道）。
        static void BuildR71WingDecor(Transform parent)
        {
            var old = parent.Find("WingDecorR71");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject, true);
            var group = new GameObject("WingDecorR71");
            group.transform.SetParent(parent, false);

            string paintingBig = "Assets/VNB - Office Set/Prefabs/Deco/big_painting.prefab";
            string paintingSmall = "Assets/VNB - Office Set/Prefabs/Deco/small_painting.prefab";
            string plantPath = "Assets/VNB - Office Set/Prefabs/Deco/nature_deco_plant.prefab";
            string tablePath = "Assets/VNB - Office Set/Prefabs/Furniture/table_circular.prefab";
            string chairPath = "Assets/VNB - Office Set/Prefabs/Furniture/modern_chair.prefab";
            string cabinetPath = "Assets/VNB - Office Set/Prefabs/Furniture/file_cabinet_small.prefab";

            Transform Spawn(string prefabPath, string name, Vector3 pos, Quaternion rot)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefab == null) return null;
                var go = UnityEngine.Object.Instantiate(prefab);
                go.name = name;
                go.transform.SetParent(group.transform, false);
                go.transform.position = pos;
                go.transform.rotation = rot;
                return go.transform;
            }

            // 西墙挂画（朝 +X）
            Spawn(paintingBig, "R71PaintingWest", new Vector3(-6.62f, 1.65f, 5.60f), Quaternion.Euler(0f, -90f, 0f));
            // 南隔断墙挂画（朝 +Z）
            Spawn(paintingSmall, "R71PaintingSouth", new Vector3(4.60f, 1.65f, 4.08f), Quaternion.Euler(0f, 180f, 0f));
            // 两盆绿植贴角
            Spawn(plantPath, "R71PlantNW", new Vector3(-6.20f, 0f, 9.10f), Quaternion.identity);
            Spawn(plantPath, "R71PlantNE", new Vector3(6.50f, 0f, 5.20f), Quaternion.identity);
            // 东侧第二组休闲桌椅（贴东墙偏南，不压中央过道与工位）
            Spawn(tablePath, "R71LoungeTable2", new Vector3(5.90f, 0f, 5.40f), Quaternion.identity);
            Spawn(chairPath, "R71LoungeChair2_1", new Vector3(5.90f, 0f, 4.85f), Quaternion.Euler(0f, 180f, 0f));
            Spawn(chairPath, "R71LoungeChair2_2", new Vector3(5.90f, 0f, 5.95f), Quaternion.identity);
            // 西墙小文件柜
            Spawn(cabinetPath, "R71FileCabinet", new Vector3(-6.20f, 0f, 6.40f), Quaternion.identity);
        }

        // ================================================================
        // 第 72 轮：新翼区两侧墙面补壁挂手动报警按钮。
        // 依据：NFTC 201 비상경보설비·수동발신기 —— 各部分到最近 발신기水平距离 ≤25 m，
        //       操作开关离地 0.8~1.5 m；贴墙安装，不占中央逃生过道。
        // ================================================================
        static void SetupRound72()
        {
            // —— 布局清障（韩国「대피로 확보 / 통로 적치물 금지」）——
            // 1) 拆除压在中央逃生过道的旧中桌 WingNDesk_2（x=0、z=6.60）。
            var oldDesk = FindTransformExact("WingNDesk_2");
            if (oldDesk != null)
            {
                Debug.Log("[Setup] R72 移除挡道中桌 WingNDesk_2");
                UnityEngine.Object.DestroyImmediate(oldDesk.gameObject, true);
            }

            // 2) 拆除门洞 / 主过道内残留的木纹装饰板（prefab 自带 MeshCollider，会压到过道净空判定）。
            int decoRemoved = 0;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                if (!tr.name.StartsWith("wall_standard_s-deco_wood")) continue;
                var col = tr.GetComponentInChildren<Collider>(true);
                if (col == null) continue;
                var b = col.bounds;
                bool inDoorway = b.min.x < 1.05f && b.max.x > -1.05f && b.min.z > 3.4f && b.max.z < 4.6f;
                if (!inDoorway) continue;
                Debug.Log($"[Setup] R72 移除门洞装饰板 {tr.name} @({tr.position.x:0.00},{tr.position.z:0.00})");
                UnityEngine.Object.DestroyImmediate(tr.gameObject, true);
                decoRemoved++;
            }

            // 西墙（WingNWestWall 内表面 x≈-6.66）：朝 +X 面向房间；z=7.40 落在文件柜(6.40)与 03 瓶(8.60)之间。
            var btnWingW = BuildAlarmCallButton("AlarmCallButton_WingWest",
                new Vector3(-6.56f, 0f, 7.40f), 90f);
            // 东墙（WingNEastWall 内表面 x≈7.06）：朝 -X 面向房间；z=7.40 落在休闲椅(5.95)与书架(8.90)之间。
            var btnWingE = BuildAlarmCallButton("AlarmCallButton_WingEast",
                new Vector3(7.00f, 0f, 7.40f), -90f);

            // 汇总场景内全部壁挂报警点，接入 DrillScenario（含既有北 / 西 / 南 / 东 / 纸张五点）。
            var sc = GameObject.Find("DrillScenario")?.GetComponent<DrillScenario>();
            if (sc != null)
            {
                var all = UnityEngine.Object.FindObjectsByType<AlarmCallButton>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None);
                sc.alarmButtons = all;
                if (sc.alarmButton == null && all.Length > 0) sc.alarmButton = all[0];
            }

            Debug.Log($"[Setup] ✔ 第 72 轮：布局清障（中桌 1 张 / 门洞装饰板 {decoRemoved} 块）；"
                + "新翼区西墙 / 东墙壁挂报警按钮各一处；报警点共 7 处。");
        }

        // ================================================================
        // 第 73 轮：分隔门洞 approach 清障 + 新区摆设复核。
        // 依据：NFTC 101 / NFPC 101 대피로·비상구 앞 적치물 금지；국민안전24 대피로 확보·유지。
        //   · 分隔门洞（x -1.00~1.00、z≈4.00）approach 范围内不得残留圆桌 / 绿植等静态家具；
        //   · 新区（z 4.0~9.6）散落木板 / 纸箱 / 废纸再次兜底清除；
        //   · 门洞范围内的木纹装饰板再次清除（与第 72 轮同口径）。
        // ================================================================
        static void SetupRound73()
        {
            // ① 分隔门洞 approach：x[-1.20,1.20]、z[2.80,4.20] 内的静态家具（圆桌 / 绿植等）一律拆除。
            int approachRemoved = 0;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                var col = tr.GetComponentInChildren<Collider>(true);
                if (col == null) continue;
                var b = col.bounds;
                bool inApproach = b.min.x < 1.20f && b.max.x > -1.20f
                               && b.min.z < 4.20f && b.max.z > 2.80f;
                if (!inApproach) continue;
                string n = tr.name;
                // 保护场景根节点（FireSafety）：不能仅凭子级碰撞体包围盒把整棵根树拆掉。
                if (tr.parent == null || n == "FireSafety") continue;
                bool keep = n.StartsWith("Route") || n.Contains("Blocker")
                    || n.Contains("Floor") || n.Contains("floor")
                    || n.Contains("Wall") || n.Contains("Divider")
                    || n.Contains("Door") || n.Contains("Lintel") || n.Contains("Jamb");
                if (keep) continue;
                Debug.Log($"[Setup] R73 清除分隔门洞 approach 摆设 {n} @({tr.position.x:0.00},{tr.position.z:0.00})");
                UnityEngine.Object.DestroyImmediate(tr.gameObject, true);
                approachRemoved++;
            }

            // ② 新区散落杂物兜底：木板 / 纸箱 / 废纸 / 烧焦盒（剧情路由构件、灯具、固定家具保留）。
            int debris = 0;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                var p = tr.position;
                if (p.z <= 4.0f || p.z >= 9.6f) continue;
                string n = tr.name;
                bool loose = n.StartsWith("RouteBox_") || n.StartsWith("RoutePaper_")
                          || n.StartsWith("Plank_") || n.StartsWith("Debris_")
                          || n.StartsWith("Scattered") || n.StartsWith("Charred")
                          || n.StartsWith("CasePaper") || n.StartsWith("Cardboard");
                if (!loose) continue;
                Debug.Log($"[Setup] R73 清除新区散落杂物 {n} @({p.x:0.00},{p.z:0.00})");
                UnityEngine.Object.DestroyImmediate(tr.gameObject, true);
                debris++;
            }

            // ③ 门洞范围内的木纹装饰板再次清除（R72 同口径）。
            int decoRemoved = 0;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                if (!tr.name.StartsWith("wall_standard_s-deco_wood")) continue;
                var col = tr.GetComponentInChildren<Collider>(true);
                if (col == null) continue;
                var b = col.bounds;
                bool inDoorway = b.min.x < 1.05f && b.max.x > -1.05f && b.min.z > 3.4f && b.max.z < 4.6f;
                if (!inDoorway) continue;
                Debug.Log($"[Setup] R73 清除门洞装饰板 {tr.name} @({tr.position.x:0.00},{tr.position.z:0.00})");
                UnityEngine.Object.DestroyImmediate(tr.gameObject, true);
                decoRemoved++;
            }

            Debug.Log($"[Setup] ✔ 第 73 轮：分隔门洞 approach 摆设 {approachRemoved} 件；新区散落杂物 {debris} 件；门洞装饰板 {decoRemoved} 块。");
        }

        static void SetupRound74()
        {
            // ① 清除地面路线虚线（{line}_Dash 立方块及其线根）。运行时路线引导只依赖 Route 锚点链，
            //    不引用虚线根节点；虚线无碰撞体，拆除不影响通行与灭火交互。
            int dashRoots = 0;
            var dashRootSet = new HashSet<GameObject>();
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || !tr.name.EndsWith("_Dash")) continue;
                var root = tr.parent != null ? tr.parent.gameObject : tr.gameObject;
                if (dashRootSet.Add(root))
                {
                    Debug.Log($"[Setup] R74 清除地面路线虚线根 {root.name}");
                    UnityEngine.Object.DestroyImmediate(root, true);
                    dashRoots++;
                }
            }

            // ② 情景火源道具（烧焦纸箱 / 散落文件 / 纸箱 / 纸张残骸等）归属各起火现场，
            //    停用情景变体的隐藏副本（父级未激活）一律保留；本轮不清地面剧情道具。
            int debris = 0;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                if (!tr.gameObject.activeInHierarchy) continue;
                string n = tr.name;
                bool underFire = false;
                for (var up = tr.parent; up != null; up = up.parent)
                {
                    string un = up.name;
                    if (un.Contains("Fire") || un.Contains("Story") || un.Contains("Scenario") || un.Contains("Route"))
                    { underFire = true; break; }
                }
                // 仅兜底拆除遗留的木板 / 碎片命名杂物；火源剧情道具与隐藏变体保留。
                bool loose = !underFire && (n.StartsWith("Plank_") || n.StartsWith("Debris_"));
                if (!loose) continue;
                Debug.Log($"[Setup] R74 清除地面遗留杂物 {n} @({tr.position.x:0.00},{tr.position.z:0.00})");
                UnityEngine.Object.DestroyImmediate(tr.gameObject, true);
                debris++;
            }

            // ③ 杯子 / 马克杯：有桌椅 / 台面支撑的保留；悬空无支撑的悬浮杯件移除。
            //    支撑面取碰撞体边界；台面无碰撞体时退化为渲染器边界；挂在家具层级内的视为有支撑。
            bool IsFurniture(string n)
            {
                return n.Contains("desk") || n.Contains("table") || n.Contains("counter")
                    || n.Contains("cabinet") || n.Contains("cupboard") || n.Contains("workbench")
                    || n.Contains("sideboard") || n.Contains("credenza") || n.Contains("lounge")
                    || n.Contains("shelf") || n.Contains("microwave");
            }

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

            int cupKept = 0, cupRemoved = 0;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                if (!tr.gameObject.activeInHierarchy) continue;
                string n = tr.name.ToLowerInvariant();
                if (!n.Contains("cup") && !n.Contains("mug")) continue;
                var p = tr.position;

                bool supported = false;
                // R68 随台面一起平移过来的 _Copy 杯件保留（与茶水间台面同组迁移）。
                if (n.Contains("_copy")) supported = true;
                for (var up = tr.parent; up != null && !supported; up = up.parent)
                {
                    if (IsFurniture(up.name.ToLowerInvariant())) { supported = true; break; }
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

                if (supported)
                {
                    cupKept++;
                    Debug.Log($"[Setup] R74 保留台面支撑杯件 {tr.name} @({p.x:0.00},{p.z:0.00})");
                }
                else
                {
                    cupRemoved++;
                    Debug.Log($"[Setup] R74 移除悬浮杯件 {tr.name} @({p.x:0.00},{p.z:0.00})");
                    UnityEngine.Object.DestroyImmediate(tr.gameObject, true);
                }
            }

            Debug.Log($"[Setup] ✔ 第 74 轮：路线虚线根 {dashRoots} 个；地面散落杂物 {debris} 件；杯子保留 {cupKept} / 移除悬浮 {cupRemoved}。");
        }

        // ================================================================
        // 第 75 轮：东侧出口门装回 + 墙顶间隙封板；拆除隔断室内门并补墙。
        // 口径：NFTC 101 / NFPC 101 疏散通道与出口前净空；门楣 / 封板到天花板 y=3.00，不留透光缝。
        // ================================================================
        static void SetupRound75()
        {
            var root = GameObject.Find("FireSafety") ?? new GameObject("FireSafety");
            var wallMat = EnsureSetupMaterial("Assets/Materials/OfficeWallMat.mat",
                new Color(0.62f, 0.50f, 0.38f), 0.05f);

            // ① 东侧出口门（ExitDoor, exitIndex 0，existingDoorRoot=door_b_variant @5.25,1.50）：
            //    复核门扇 / 门框渲染器与材质，保证门体完整落在门框内；门楣封板补到天花板。
            ExitDoor eastExit = null;
            foreach (var d in UnityEngine.Object.FindObjectsByType<ExitDoor>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (d != null && d.exitIndex == 0) { eastExit = d; break; }
            }

            GameObject eastLeaf = null;
            if (eastExit != null && eastExit.existingDoorRoot != null)
                eastLeaf = eastExit.existingDoorRoot.gameObject;
            if (eastLeaf == null) eastLeaf = GameObject.Find("door_b_variant");

            int leafRestored = 0;
            if (eastLeaf != null)
            {
                eastLeaf.SetActive(true);
                foreach (var mr in eastLeaf.GetComponentsInChildren<MeshRenderer>(true))
                {
                    mr.enabled = true;
                    if (mr.sharedMaterial == null) mr.sharedMaterial = wallMat;
                }
                leafRestored++;
                Debug.Log($"[Setup] R75 东侧出口门复核就位：{eastLeaf.name} @({eastLeaf.transform.position.x:0.00},{eastLeaf.transform.position.z:0.00})");
            }
            else
            {
                Debug.LogWarning("[Setup] R75 未找到东侧出口门扇（door_b_variant），仅补门楣封板。");
            }

            // 门楣封板：覆盖门洞上方 2.04~3.00，与左右墙体同色叠压，消除门楣到天花板的透光缝。
            Boxing(root.transform, "R75EastDoorLintel",
                new Vector3(5.25f, 2.52f, 1.00f),
                new Vector3(0.12f, 0.96f, 1.20f), wallMat, true);

            // ② 拆除隔断室内门（door_a_variant @6.75,4.00）及其门框；洞口用同色墙封板补到天花板。
            //    只动 z≈4.00、x≈6.2~7.3 这一组，保护东侧出口门框与北门隔断门框。
            int removed = 0;
            Vector3 dividerCenter = new Vector3(6.75f, 0f, 4.00f);
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                Vector3 p = tr.position;
                bool isLeaf = tr.name == "door_a_variant";
                bool isFrame = tr.name == "Door Frame"
                    && Mathf.Abs(p.z - 4.00f) < 0.30f && Mathf.Abs(p.x - 6.75f) < 0.70f;
                if (!isLeaf && !isFrame) continue;
                Debug.Log($"[Setup] R75 拆除隔断室内门体 {tr.name} @({p.x:0.00},{p.z:0.00})");
                UnityEngine.Object.DestroyImmediate(tr.gameObject, true);
                removed++;
            }

            // 洞口封板：宽 1.20（覆盖门洞 x 6.15~7.35）、高 3.00、厚 0.12，与隔断墙同色。
            Boxing(root.transform, "R75DividerSeal",
                new Vector3(6.75f, 1.50f, 4.00f),
                new Vector3(1.20f, 3.00f, 0.12f), wallMat, true);

            Debug.Log($"[Setup] ✔ 第 75 轮：东侧出口门就位 {leafRestored} 樘；拆除隔断室内门体 / 门框 {removed} 件；门楣与洞口封板已补到天花板。");
        }

        // ================================================================
        // 第 76 轮：隔断室内门复位 + 门楣补到天花板；消除新区分隔墙共面叠压导致的 Z-fighting 闪烁。
        // 口径：NFTC 101 / NFPC 101 疏散通道净空；分隔墙到天花板 y=3.00 不留透光缝；不削弱两条对外出口。
        // ================================================================
        static void SetupRound76()
        {
            var root = GameObject.Find("FireSafety") ?? new GameObject("FireSafety");
            var wallMat = EnsureSetupMaterial("Assets/Materials/OfficeWallMat.mat",
                new Color(0.62f, 0.50f, 0.38f), 0.05f);

            // ① 隔断门复位：先移除第 75 轮加的洞口封板，再从 door_a_variant 预制体克隆门扇到原门洞 (6.75,0,4.00)。
            var oldSeal = GameObject.Find("R75DividerSeal");
            if (oldSeal != null)
            {
                Debug.Log("[Setup] R76 移除 R75DividerSeal，复位隔断门洞");
                UnityEngine.Object.DestroyImmediate(oldSeal, true);
            }

            GameObject leaf = GameObject.Find("door_a_variant");
            int restored = 0;
            if (leaf == null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DoorAVariantPrefabPath);
                if (prefab != null)
                    leaf = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            }
            if (leaf != null)
            {
                leaf.SetActive(true);
                leaf.transform.SetParent(null, true);
                leaf.transform.position = new Vector3(6.75f, 0f, 4.00f);
                // 预制体默认即为宽 X、薄 Z 的门扇（平面与分隔墙平行，法向 z），保持单位旋转。
                leaf.transform.rotation = Quaternion.identity;
                foreach (var mr in leaf.GetComponentsInChildren<MeshRenderer>(true))
                {
                    mr.enabled = true;
                    if (mr.sharedMaterial == null) mr.sharedMaterial = wallMat;
                }
                // 按门洞中线对齐门扇（铰链偏置在一侧，整体平移使包围盒中心落在门洞中心）。
                var rbs = leaf.GetComponentsInChildren<Renderer>(true);
                if (rbs.Length > 0)
                {
                    var lb = rbs[0].bounds;
                    for (int i = 1; i < rbs.Length; i++) lb.Encapsulate(rbs[i].bounds);
                    var lc = lb.center;
                    Vector3 shift = new Vector3(6.75f - lc.x, 0f, 4.00f - lc.z);
                    foreach (Transform ch in leaf.transform) ch.position += shift;
                }
                restored++;
                Debug.Log($"[Setup] R76 隔断室内门复位：{leaf.name} @(6.75,0,4.00)");
            }
            else
            {
                Debug.LogWarning("[Setup] R76 未找到 door_a_variant 预制体，隔断门仅保留门楣封板。");
            }

            // 门楣封板：覆盖门洞上方 2.10~3.00，与分隔墙同色叠压，封死门扇到天花板的透光缝。
            Boxing(root.transform, "R76DividerDoorLintel",
                new Vector3(6.75f, 2.55f, 4.00f),
                new Vector3(1.20f, 0.90f, 0.12f), wallMat, true);

            // ② 新区消闪烁：定制 WingNDivider_West/East 已覆盖分隔墙整面；
            //    原始美术墙段与定制墙在同一平面（z≈4.00）叠压，运行时出现 Z-fighting 锯齿闪烁。
            //    停用落在定制墙 x 跨度内的原始整面墙；保留凸出墙面的装饰木柱（s-deco）、
            //    两条对外出口门框、报警按钮与挂画。
            // 注意：OfficeWindows 父节点同时承载东窗与纸张区补墙，不能整包停用；
            // 只停用其子级中与定制分隔墙共面的 WindowWall_North_Solid 实体。
            var dividerSpans = new List<Vector2>();
            foreach (var cn in new[] { "WingNDivider_West", "WingNDivider_East" })
            {
                var cd = GameObject.Find(cn);
                var cr = cd != null ? cd.GetComponentInChildren<Renderer>(true) : null;
                if (cr != null)
                    dividerSpans.Add(new Vector2(cr.bounds.min.x, cr.bounds.max.x));
            }
            bool InsideDividerSpan(float x)
            {
                foreach (var s in dividerSpans)
                    if (x >= s.x - 0.05f && x <= s.y + 0.05f) return true;
                return false;
            }

            // 显式保留：自定义分隔墙、隔断门扇/门楣、木装饰柱、东出口门框。
            bool KeepName(string n)
            {
                return n.StartsWith("WingNDivider") || n.StartsWith("R76") ||
                    n.StartsWith("door_a_variant") || n.Contains("s-deco_wood") ||
                    n.Contains("door_frame (1)") || n.StartsWith("Alarm") ||
                    n.StartsWith("R71Painting") || n.StartsWith("R71Lounge") ||
                    n.StartsWith("R71Plant");
            }

            int hidden = 0;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                if (KeepName(tr.name)) continue;
                var rend = tr.GetComponentInChildren<Renderer>(true);
                if (rend == null) continue;
                var b = rend.bounds;
                if (Mathf.Abs(b.center.z - 4.00f) > 0.18f) continue;   // 分隔墙平面
                if (b.size.y < 2.0f) continue;                          // 整面高墙，排除矮件
                if (b.size.z < 0.16f) continue;                          // 排除薄装饰柱/挂画
                if (!InsideDividerSpan(b.center.x)) continue;
                // 仅处理原始美术墙段命名；自定义与家具不命中。
                // 注意：WindowWall_North_Solid 是原北窗封成的实墙（第 46 轮口径，x −4.75~−2.75），
                // 必须保留为活动面，不能并入共面冗余墙停用集合。
                bool artWall = tr.name.StartsWith("wall_standard_wood_alt_3") ||
                    tr.name.StartsWith("wall_standard (") ||
                    tr.name == "wall_standard_door_frame";
                if (!artWall) continue;
                tr.gameObject.SetActive(false);
                hidden++;
                Debug.Log($"[Setup] R76 停用共面冗余墙段 {tr.name} @({b.center.x:0.00},{b.center.z:0.00})，消除 Z-fighting");
            }

            Debug.Log($"[Setup] ✔ 第 76 轮：隔断室内门复位 {restored} 樘；门楣封板补到天花板；停用共面冗余墙段 {hidden} 件。");
        }

        static void SetupRound77()
        {
            // 第 77 轮：门外空地的通用知识墙与情景展板，在玩家穿出安全出口之前保持隐藏，
            // 由 ExitHub.onAnyEntered 触发后再显示；此处把显隐开关显式写进场景序列化字段。
            int walls = 0;
            foreach (var w in UnityEngine.Object.FindObjectsByType<PlazaKnowledgeBoard>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (w == null) continue;
                w.revealAfterExit = true;
                walls++;
            }
            int scenarios = 0;
            foreach (var s in UnityEngine.Object.FindObjectsByType<ScenarioKnowledgeBoards>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (s == null) continue;
                s.revealAfterExit = true;
                scenarios++;
            }
            Debug.Log($"[Setup] ✔ 第 77 轮：空地知识板出门显隐开关已置位（通用墙 {walls}，情景展板 {scenarios}）。");
        }

        static void SetupRound78()
        {
            // 第 78 轮：大厅桌腿旁错置的白色小垃圾桶（截图红框标记）。
            // 按名称 + 位置双重匹配精确删除；其余活动垃圾桶与 Story 模板内隐藏件一律保留。
            const string targetName = "small_trash_bin (2)";
            const float tx = -4.67f, tz = 1.78f;
            int removed = 0;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || tr.name != targetName) continue;
                float dx = tr.position.x - tx;
                float dz = tr.position.z - tz;
                if (Mathf.Abs(dx) > 0.15f || Mathf.Abs(dz) > 0.25f) continue;
                UnityEngine.Object.DestroyImmediate(tr.gameObject);
                removed++;
            }
            Debug.Log($"[Setup] ✔ 第 78 轮：错置小垃圾桶已删除 {removed} 个（目标位置 x≈{tx}, z≈{tz}）。");
        }

        // ================================================================
        // 第 79 轮：北侧第二出口（安全出口②）门扇重装与门洞对齐。
        // 口径：NFTC 303 유도등·유도표지 / NFSC 101 비상구 적치물 금지；门扇样式与东门同一套 door_b_variant。
        // ================================================================
        static void SetupRound79NorthDoor()
        {
            var doorB = GameObject.Find("ExitDoorB");
            if (doorB == null)
            {
                doorB = new GameObject("ExitDoorB");
                var comp0 = doorB.AddComponent<ExitDoor>();
                comp0.exitIndex = 1;
                comp0.exitLabel = "北侧备用出口";
                comp0.signText = "安全出口 ②";
                comp0.enterDistance = 0.9f;
            }
            doorB.transform.position = new Vector3(3.60f, 0f, 9.60f);
            doorB.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var compB = doorB.GetComponent<ExitDoor>() ?? doorB.AddComponent<ExitDoor>();
            compB.exitIndex = 1;
            compB.existingOpenAngle = 95f;

            var wallMat = EnsureSetupMaterial("Assets/Materials/OfficeWallMat.mat",
                new Color(0.62f, 0.50f, 0.38f), 0.05f);

            // 复用既有门扇；缺失则从 door_b_variant 预制体重新克隆（与东门同一套门扇）。
            // 为保证装配幂等，上一轮装配留下的重建门扇直接销毁，再从预制体全新克隆。
            var leaf = GameObject.Find("ExitDoorBLeaf");
            if (leaf != null) UnityEngine.Object.DestroyImmediate(leaf);
            var prefabLeaf = AssetDatabase.LoadAssetAtPath<GameObject>(DoorVariantPrefabPath);
            if (prefabLeaf != null) leaf = (GameObject)PrefabUtility.InstantiatePrefab(prefabLeaf);
            if (leaf == null)
            {
                Debug.LogWarning("[Setup] R79 找不到 door_b_variant 预制体，北门保留现状。");
                return;
            }
            leaf.name = "ExitDoorBLeaf";
            leaf.SetActive(true);
            leaf.transform.SetParent(doorB.transform, false);
            // 沿用 R68/R69 验收口径：铰链落在门洞西侧边 x≈2.85，门板向东侧闭合门洞，yaw 180 朝室外。
            leaf.transform.position = new Vector3(2.85f, 0f, 9.60f);
            leaf.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            leaf.transform.localScale = Vector3.one;

            // 强制开启全部渲染器 / 碰撞体，补回空材质，避免子件被停用导致门扇从内侧看不见。
            foreach (var mr in leaf.GetComponentsInChildren<MeshRenderer>(true))
            {
                mr.enabled = true;
                if (mr.sharedMaterial == null) mr.sharedMaterial = wallMat;
            }
            foreach (var col in leaf.GetComponentsInChildren<Collider>(true)) col.enabled = true;

            var rbs = leaf.GetComponentsInChildren<Renderer>(true);
            if (rbs.Length > 0)
            {
                var lb = rbs[0].bounds;
                for (int i = 1; i < rbs.Length; i++) lb.Encapsulate(rbs[i].bounds);
                Debug.Log($"[Setup] R79 北门门扇就位：中心=({lb.center.x:0.00},{lb.center.y:0.00},{lb.center.z:0.00}) " +
                    $"尺寸=({lb.size.x:0.00},{lb.size.y:0.00},{lb.size.z:0.00}) 根位置=({leaf.transform.position.x:0.00},{leaf.transform.position.z:0.00})");
            }
            compB.existingDoorRoot = leaf.transform;
            EditorUtility.SetDirty(doorB);

            // 场景守护：第 46 轮北窗封成的实墙 WindowWall_North_Solid 必须挂在活动 OfficeWindows 下并保持开启，
            // 避免历史重复节点 / 中断装配导致该墙段被停用、自检按活动层级找不到。
            var activeRoot = GameObject.Find("OfficeWindows");
            if (activeRoot != null)
            {
                foreach (var t in activeRoot.GetComponentsInChildren<Transform>(true))
                {
                    if (t != null && t.name == "WindowWall_North_Solid" && !t.gameObject.activeSelf)
                    {
                        t.gameObject.SetActive(true);
                        Debug.Log("[Setup] R79 场景守护：北墙实墙 WindowWall_North_Solid 已恢复为活动态。");
                    }
                }
            }
            Debug.Log("[Setup] ✔ 第 79 轮：北侧第二出口门扇已按既有样式重装并对齐门洞。");
        }

        // ================================================================
        // 第 80 轮：北侧第二出口门扇按东门同款场景叶片复刻复位；清除无台面支撑的悬浮杯 / 书 / 纸堆并排查同类。
        // 口径：NFTC 101 / NFSC 101 비상구·대피로 앞 적치물 금지；门扇样式与东门 door_b_variant 统一。
        // ================================================================
        static void SetupRound80()
        {
            SetupRound80NorthDoor();
            SetupRound80ClearFloating();
        }

        static void SetupRound80NorthDoor()
        {
            // 定位 / 创建北门根节点。
            var doorB = GameObject.Find("ExitDoorB");
            if (doorB == null)
            {
                doorB = new GameObject("ExitDoorB");
                var comp0 = doorB.AddComponent<ExitDoor>();
                comp0.exitIndex = 1;
                comp0.exitLabel = "北侧备用出口";
                comp0.signText = "安全出口 ②";
                comp0.enterDistance = 0.9f;
            }
            doorB.transform.position = new Vector3(3.60f, 0f, 9.60f);
            doorB.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var compB = doorB.GetComponent<ExitDoor>() ?? doorB.AddComponent<ExitDoor>();
            compB.exitIndex = 1;
            compB.existingOpenAngle = 95f;

            // 东门场景叶片（door_b_variant）是已在场景中验证双侧可见、可命中的同款门扇。
            // 本轮以北门叶片复刻该场景叶片的层级结构（场景根层级、渲染器 / 把手 / 碰撞体完整保留），
            // 避免再次从预制体直接挂载到旋转根节点下造成面板偏移 / 内侧不可见。
            var eastDoor = UnityEngine.Object.FindObjectsByType<ExitDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(d => d != null && d.exitIndex == 0);
            Transform eastLeaf = eastDoor != null ? eastDoor.existingDoorRoot : null;

            var oldLeaf = GameObject.Find("ExitDoorBLeaf");
            if (oldLeaf != null) UnityEngine.Object.DestroyImmediate(oldLeaf);

            GameObject leaf;
            if (eastLeaf != null)
            {
                leaf = (GameObject)UnityEngine.Object.Instantiate(eastLeaf.gameObject);
            }
            else
            {
                var prefabLeaf = AssetDatabase.LoadAssetAtPath<GameObject>(DoorVariantPrefabPath);
                if (prefabLeaf != null) leaf = (GameObject)PrefabUtility.InstantiatePrefab(prefabLeaf);
                else { Debug.LogWarning("[Setup] R80 找不到东门叶片与门扇预制体，北门保留现状。"); return; }
            }
            leaf.name = "ExitDoorBLeaf";
            leaf.SetActive(true);
            // 场景根层级（与东门叶片 parent=Floor 0 一致），不挂到旋转根节点下，避免局部偏移。
            leaf.transform.SetParent(null, true);
            leaf.transform.position = new Vector3(2.85f, 0f, 9.60f);
            leaf.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            leaf.transform.localScale = Vector3.one;

            var wallMat = EnsureSetupMaterial("Assets/Materials/OfficeWallMat.mat",
                new Color(0.62f, 0.50f, 0.38f), 0.05f);
            foreach (var mr in leaf.GetComponentsInChildren<MeshRenderer>(true))
            {
                mr.enabled = true;
                if (mr.sharedMaterial == null) mr.sharedMaterial = wallMat;
            }
            foreach (var col in leaf.GetComponentsInChildren<Collider>(true)) col.enabled = true;

            compB.existingDoorRoot = leaf.transform;
            EditorUtility.SetDirty(doorB);

            var rbs = leaf.GetComponentsInChildren<Renderer>(true);
            if (rbs.Length > 0)
            {
                var lb = rbs[0].bounds;
                for (int i = 1; i < rbs.Length; i++) lb.Encapsulate(rbs[i].bounds);
                Debug.Log($"[Setup] R80 北门场景叶片就位：中心=({lb.center.x:0.00},{lb.center.y:0.00},{lb.center.z:0.00}) " +
                    $"尺寸=({lb.size.x:0.00},{lb.size.y:0.00},{lb.size.z:0.00}) 根位置=(2.85,9.60)");
            }
            Debug.Log("[Setup] ✔ 第 80 轮：北侧第二出口门扇已按东门同款场景叶片复刻复位。");
        }

        static void SetupRound80ClearFloating()
        {
            bool IsFurniture(string n)
            {
                return n.Contains("desk") || n.Contains("table") || n.Contains("counter")
                    || n.Contains("cabinet") || n.Contains("cupboard") || n.Contains("workbench")
                    || n.Contains("sideboard") || n.Contains("credenza") || n.Contains("lounge")
                    || n.Contains("shelf") || n.Contains("bookshelf") || n.Contains("microwave");
            }
            // 剧情 / 路线 / 锚点 / 报警 / 火源 / 烟雾 / 残骸类物件一律保留，不得作为悬浮小物件清除。
            bool IsStoryAnchor(string n)
            {
                return n.Contains("route") || n.Contains("scenario") || n.Contains("story") || n.Contains("smoke") ||
                    n.Contains("anchor") || n.Contains("blocker") || n.Contains("debris") || n.Contains("extinguish") ||
                    n.Contains("alarm") || n.Contains("callpoint") || n.Contains("fire") || n.Contains("bypass") ||
                    n.Contains("scattered") || n.Contains("pencil_holder");
            }

            // 台面支撑包围盒。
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

            var floatingKeys = new[] { "cup", "mug", "coffee", "book", "glass", "bottle", "pile_of", "paper" };

            int removed = 0, kept = 0;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || !tr.gameObject.activeInHierarchy) continue;
                string n = tr.name.ToLowerInvariant();
                bool hit = false;
                foreach (var k in floatingKeys) if (n.Contains(k)) { hit = true; break; }
                if (!hit) continue;

                // 家具本体（coffee_table / bookshelf 等）与剧情锚点先判为保留。
                if (IsFurniture(n) || IsStoryAnchor(n)) { kept++; continue; }

                // 保留：茶水间 _Copy 复制件、家具 / 剧情 / 笔筒层级内、落在台面包围盒内。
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

                if (supported) { kept++; continue; }

                // 仅清理挂在 Floor 0 顶层、无家具 / 剧情父级的悬浮小物件；其下级书本 / 杯子随父件一并拆除。
                bool topLevelFloor = tr.parent == null || tr.parent.name == "Floor 0";
                if (!topLevelFloor) { kept++; continue; }

                Debug.Log($"[Setup] R80 移除悬浮无支撑小物件 {tr.name} @({tr.position.x:0.00},{tr.position.z:0.00})");
                UnityEngine.Object.DestroyImmediate(tr.gameObject, true);
                removed++;
            }
            Debug.Log($"[Setup] ✔ 第 80 轮：悬浮无支撑杯 / 书 / 纸堆移除 {removed} 件，台面 / 剧情支撑件保留 {kept} 件。");
        }

        // ================================================================
        // 第 81 轮：北侧第二出口门扇按东门同款复刻复位（双侧可见、对齐门洞、补门框收口）；
        //          隔断门扇双面渲染；天花底板与墙顶轻微叠压，消除墙—天花拼接透光缝。
        // 口径：NFTC 303 비상구 식별 가능 / NFSC 101 피난방향 개방 / 방화문 항상 닫힘 구조；
        //        비상구 문 실내→외부 개방，문폭 ≥0.75 m，문높이 ≥1.50 m。
        // ================================================================
        static void SetupRound81()
        {
            var root = GameObject.Find("FireSafety") ?? new GameObject("FireSafety");
            var wallMat = EnsureSetupMaterial("Assets/Materials/OfficeWallMat.mat",
                new Color(0.62f, 0.50f, 0.38f), 0.05f);
            var frameMat = EnsureSetupMaterial("Assets/Materials/DoorFrameMat.mat",
                new Color(0.22f, 0.24f, 0.27f), 0.06f);

            // ---------- ① 定位东门已验证门扇作为复刻来源 ----------
            ExitDoor eastDoor = null;
            ExitDoor northDoor = null;
            foreach (var d in UnityEngine.Object.FindObjectsByType<ExitDoor>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (d == null) continue;
                if (d.exitIndex == 0) eastDoor = d;
                else if (d.exitIndex == 1) northDoor = d;
            }
            Transform eastLeaf = eastDoor != null ? eastDoor.existingDoorRoot : null;
            Material eastMat = null;
            if (eastLeaf != null)
            {
                var er = eastLeaf.GetComponentInChildren<Renderer>(true);
                if (er != null) eastMat = er.sharedMaterial;
            }

            // ---------- ② 北侧第二出口（ExitDoorB，门洞 2.85~3.83 / z=9.60）门扇重建 ----------
            GameObject northGo = northDoor != null ? northDoor.gameObject : new GameObject("ExitDoorB");
            if (northDoor == null)
            {
                var comp = northGo.AddComponent<ExitDoor>();
                comp.exitIndex = 1;
                comp.exitLabel = "北侧备用出口";
                comp.signText = "安全出口 ②";
                comp.enterDistance = 0.9f;
                northDoor = comp;
            }
            northGo.transform.position = new Vector3(3.60f, 0f, 9.60f);
            northGo.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var compB = northDoor.GetComponent<ExitDoor>() ?? northGo.AddComponent<ExitDoor>();
            compB.exitIndex = 1;
            compB.existingOpenAngle = 95f;

            var oldLeaf = GameObject.Find("ExitDoorBLeaf");
            if (oldLeaf != null) UnityEngine.Object.DestroyImmediate(oldLeaf);

            GameObject leaf;
            if (eastLeaf != null)
            {
                leaf = (GameObject)UnityEngine.Object.Instantiate(eastLeaf.gameObject);
            }
            else
            {
                var prefabLeaf = AssetDatabase.LoadAssetAtPath<GameObject>(DoorVariantPrefabPath);
                if (prefabLeaf != null) leaf = (GameObject)PrefabUtility.InstantiatePrefab(prefabLeaf);
                else { Debug.LogWarning("[Setup] R81 找不到东门叶片与门扇预制体，北门保留现状。"); return; }
            }
            leaf.name = "ExitDoorBLeaf";
            leaf.SetActive(true);
            // 场景根层级（与东门叶片一致），不挂旋转根节点，避免局部偏移。
            leaf.transform.SetParent(null, true);
            leaf.transform.position = new Vector3(2.85f, 0f, 9.60f);
            leaf.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            leaf.transform.localScale = Vector3.one;

            // 包围盒中心对齐门洞中心（开口 2.85~3.83，中心 x≈3.34；z=9.60）。
            var rbs = leaf.GetComponentsInChildren<Renderer>(true);
            if (rbs.Length > 0)
            {
                var lb = rbs[0].bounds;
                for (int i = 1; i < rbs.Length; i++) lb.Encapsulate(rbs[i].bounds);
                Vector3 shift = new Vector3(3.34f - lb.center.x, 0f, 9.60f - lb.center.z);
                if (shift.sqrMagnitude > 1e-6f)
                    foreach (Transform ch in leaf.transform) ch.position += shift;
            }

            foreach (var mr in leaf.GetComponentsInChildren<MeshRenderer>(true))
            {
                mr.enabled = true;
                mr.sharedMaterial = eastMat != null ? eastMat : wallMat;
                MakeDoubleSided(mr.sharedMaterial);   // 双侧可见，暗光 / 斜角下不被背面剔除
            }
            foreach (var col in leaf.GetComponentsInChildren<Collider>(true)) col.enabled = true;
            compB.existingDoorRoot = leaf.transform;
            EditorUtility.SetDirty(northGo);

            // 北门门框收口：左侧竖框 + 上横框（与东门深色细框一致），消除门边外露缺口。
            Boxing(root.transform, "R81NorthJambLeft",
                new Vector3(2.85f, 1.05f, 9.60f), new Vector3(0.12f, 2.10f, 0.20f), frameMat, true);
            Boxing(root.transform, "R81NorthFrameTop",
                new Vector3(3.34f, 2.13f, 9.60f), new Vector3(1.10f, 0.12f, 0.20f), frameMat, true);

            // ---------- ③ 隔断门扇（door_a_variant）双面渲染并对齐门洞 ----------
            var divLeaf = GameObject.Find("door_a_variant");
            if (divLeaf != null)
            {
                divLeaf.SetActive(true);
                var drbs = divLeaf.GetComponentsInChildren<Renderer>(true);
                if (drbs.Length > 0)
                {
                    var lb = drbs[0].bounds;
                    for (int i = 1; i < drbs.Length; i++) lb.Encapsulate(drbs[i].bounds);
                    Vector3 shift = new Vector3(6.75f - lb.center.x, 0f, 4.00f - lb.center.z);
                    if (shift.sqrMagnitude > 1e-6f)
                        foreach (Transform ch in divLeaf.transform) ch.position += shift;
                }
                foreach (var mr in divLeaf.GetComponentsInChildren<MeshRenderer>(true))
                {
                    mr.enabled = true;
                    if (mr.sharedMaterial == null) mr.sharedMaterial = wallMat;
                    MakeDoubleSided(mr.sharedMaterial);
                }
                foreach (var col in divLeaf.GetComponentsInChildren<Collider>(true)) col.enabled = true;
            }

            // ---------- ④ 墙—天花无缝：天花底板下沉与墙顶轻微叠压，消除竖向透光缝 ----------
            var ceiling = GameObject.Find("Ceiling");
            if (ceiling != null)
            {
                ceiling.transform.position = new Vector3(0.25f, 3.03f, 0.80f);
                ceiling.transform.localScale = new Vector3(14.00f, 0.14f, 17.60f);
            }

            // 半高窗下墙（WindowWall_East_* / WindowWall_West_*）先复位到基线 y=0.65，
            // 避免上一轮误抬高把窗下墙封成整墙。
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                string n = tr.name;
                if (!n.StartsWith("WindowWall_East_") && !n.StartsWith("WindowWall_West_")) continue;
                var r = tr.GetComponentInChildren<Renderer>(true);
                if (r == null) continue;
                if (r.bounds.size.y < 2.0f && Mathf.Abs(tr.position.y - 0.65f) > 0.02f)
                {
                    tr.position = new Vector3(tr.position.x, 0.65f, tr.position.z);
                    Debug.Log($"[Setup] R81 窗下墙复位：{n} y=0.65");
                }
            }

            // 主整墙（高度 >2 m）顶沿低于 3.00 m 的统一抬到 3.00，与天花底面叠压。
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                string n = tr.name;
                bool isMainWall = n.StartsWith("WingNNorthWall") || n.StartsWith("WingNDivider") ||
                    n.StartsWith("WingNWestWall") || n.StartsWith("WingNEastWall") ||
                    n.StartsWith("Wall_") || n.StartsWith("WallWest") || n == "OfficeWalls" ||
                    n == "WingNBreakPart" || n.StartsWith("WindowWall_North");
                if (!isMainWall) continue;
                var r = tr.GetComponentInChildren<Renderer>(true);
                if (r == null || !tr.gameObject.activeInHierarchy) continue;
                var b = r.bounds;
                if (b.size.y > 2.0f && b.max.y < 2.99f)
                {
                    float raise = 3.00f - b.max.y;
                    tr.position += new Vector3(0f, raise, 0f);
                    Debug.Log($"[Setup] R81 墙体顶沿补到 3.00：{n} 抬高 {raise:0.00} m");
                }
            }
            Debug.Log("[Setup] ✔ 第 81 轮：北侧第二出口门扇复位对齐、门框收口、隔断门扇双面渲染；天花与墙顶无缝叠压。");
        }

        static void MakeDoubleSided(Material mat)
        {
            if (mat == null) return;
            if (mat.HasProperty("_Cull")) mat.SetInt("_Cull", 0); // Off：双面渲染
            EditorUtility.SetDirty(mat);
        }

        /// <summary>
        /// 递归把门扇所有子件整体平移，使渲染器包围盒中心落在 targetCenter（修正铰链偏置 / 嵌套节点导致的左偏）。
        /// </summary>
        static void RecenterLeaf(Transform leaf, Vector3 targetCenter)
        {
            if (leaf == null) return;
            var rbs = leaf.GetComponentsInChildren<Renderer>(true);
            if (rbs.Length == 0) return;
            var b = rbs[0].bounds;
            for (int i = 1; i < rbs.Length; i++) b.Encapsulate(rbs[i].bounds);
            Vector3 delta = targetCenter - b.center;
            if (delta.sqrMagnitude < 1e-6f) return;
            foreach (Transform ch in leaf.GetComponentsInChildren<Transform>(true))
                ch.position += delta;
        }

        static void SetupRound82()
        {
            var root = GameObject.Find("FireSafety") ?? new GameObject("FireSafety");
            var wallMat = EnsureSetupMaterial("Assets/Materials/OfficeWallMat.mat",
                new Color(0.62f, 0.50f, 0.38f), 0.05f);
            var frameMat = EnsureSetupMaterial("Assets/Materials/DoorFrameMat.mat",
                new Color(0.22f, 0.24f, 0.27f), 0.06f);

            // ---------- ① 北侧第二出口（ExitDoorB，门洞 2.85~3.83 / z=9.60）门扇对位与完整门框 ----------
            ExitDoor north = null, east = null;
            foreach (var d in UnityEngine.Object.FindObjectsByType<ExitDoor>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (d == null) continue;
                if (d.exitIndex == 1) north = d; else east = d;
            }
            Material eastMat = null;
            if (east != null && east.existingDoorRoot != null)
            {
                var er = east.existingDoorRoot.GetComponentInChildren<Renderer>(true);
                if (er != null) eastMat = er.sharedMaterial;
            }

            if (north != null && north.existingDoorRoot != null)
            {
                var leaf = north.existingDoorRoot;
                RecenterLeaf(leaf, new Vector3(3.34f, 1.01f, 9.60f));
                foreach (var mr in leaf.GetComponentsInChildren<MeshRenderer>(true))
                {
                    mr.enabled = true;
                    mr.sharedMaterial = eastMat != null ? eastMat : wallMat;
                    MakeDoubleSided(mr.sharedMaterial);
                }
                foreach (var col in leaf.GetComponentsInChildren<Collider>(true)) col.enabled = true;

                // 完整门框收口：左竖框 / 右竖框 / 上横梁，覆盖门洞两侧与顶部外露缺口。
                Boxing(root.transform, "R82NorthJambLeft",
                    new Vector3(2.85f, 1.05f, 9.60f), new Vector3(0.12f, 2.10f, 0.20f), frameMat, true);
                Boxing(root.transform, "R82NorthJambRight",
                    new Vector3(3.825f, 1.05f, 9.60f), new Vector3(0.12f, 2.10f, 0.20f), frameMat, true);
                Boxing(root.transform, "R82NorthFrameTop",
                    new Vector3(3.34f, 2.13f, 9.60f), new Vector3(1.10f, 0.12f, 0.20f), frameMat, true);
            }

            // ---------- ② 隔断室内门（door_a_variant，门洞中心 6.75,1.01,4.00）递归对位 + 两侧收口 ----------
            var divLeaf = GameObject.Find("door_a_variant");
            if (divLeaf != null)
            {
                divLeaf.SetActive(true);
                RecenterLeaf(divLeaf.transform, new Vector3(6.75f, 1.01f, 4.00f));
                foreach (var mr in divLeaf.GetComponentsInChildren<MeshRenderer>(true))
                {
                    mr.enabled = true;
                    if (mr.sharedMaterial == null) mr.sharedMaterial = wallMat;
                    MakeDoubleSided(mr.sharedMaterial);
                }
                foreach (var col in divLeaf.GetComponentsInChildren<Collider>(true)) col.enabled = true;

                // 两侧竖框收口，门楣沿用 R76DividerDoorLintel。
                Boxing(root.transform, "R82DividerJambLeft",
                    new Vector3(6.15f, 1.05f, 4.00f), new Vector3(0.12f, 2.10f, 0.20f), frameMat, true);
                Boxing(root.transform, "R82DividerJambRight",
                    new Vector3(7.35f, 1.05f, 4.00f), new Vector3(0.12f, 2.10f, 0.20f), frameMat, true);
            }

            // ---------- ③ 墙顶—天花无缝：主整墙顶沿补到 3.00，天花底板下沉叠压 ----------
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                string n = tr.name;
                bool isMainWall = n.StartsWith("WingNNorthWall") || n.StartsWith("WingNDivider") ||
                    n.StartsWith("WingNWestWall") || n.StartsWith("WingNEastWall") ||
                    n.StartsWith("Wall_") || n.StartsWith("WallWest") || n == "OfficeWalls" ||
                    n.StartsWith("WindowWall_North");
                if (!isMainWall) continue;
                var r = tr.GetComponentInChildren<Renderer>(true);
                if (r == null || !tr.gameObject.activeInHierarchy) continue;
                var b = r.bounds;
                if (b.size.y > 2.0f && b.max.y < 2.99f)
                {
                    float raise = 3.00f - b.max.y;
                    tr.position += new Vector3(0f, raise, 0f);
                }
            }
            var ceiling = GameObject.Find("Ceiling");
            if (ceiling != null)
            {
                ceiling.transform.position = new Vector3(0.25f, 3.03f, 0.80f);
                ceiling.transform.localScale = new Vector3(14.00f, 0.14f, 17.60f);
            }

            // 场景守护：第 46 轮北窗封实墙挂在 OfficeWindows 下；若历史会话把根节点停用，
            // 重新激活根节点与该实墙段，避免自检按活动层级找不到北墙。
            var winRoot = GameObject.Find("OfficeWindows");
            if (winRoot == null)
            {
                foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (tr != null && tr.name == "OfficeWindows") { winRoot = tr.gameObject; break; }
                }
            }
            if (winRoot != null)
            {
                if (!winRoot.activeSelf) winRoot.SetActive(true);
                foreach (var t in winRoot.GetComponentsInChildren<Transform>(true))
                    if (t != null && t.name == "WindowWall_North_Solid" && !t.gameObject.activeSelf)
                        t.gameObject.SetActive(true);
            }

            Debug.Log("[Setup] ✔ 第 82 轮：北门门扇递归对位 + 完整门框收口；隔断门扇对位 + 两侧收口；墙顶与天花无缝叠压。");
        }

        static void SetupRound83()
        {
            var root = GameObject.Find("FireSafety") ?? new GameObject("FireSafety");

            // ① 安全出口①旁侧门洞：原室内门（door_b）已在第 71 轮拆除，封板仅 2.10 m 高、偏薄、
            //    与邻墙有色差且左侧留有 0.53 m 缺口。本轮按“能装回则装回、装不回就恢复连续实墙”的口径，
            //    将封板重构为与左右两段原始隔墙齐平的整面实墙：
            //      x 1.25~3.25（填满 wall_medium(1) 与 wall_medium 之间的门洞），
            //      高 3.00 m 顶到天花底面，厚 0.08 与邻墙一致；材质取左邻隔墙，双面渲染。
            Material neighborMat = null;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || tr.name != "wall_medium (1)") continue;
                var nr = tr.GetComponentInChildren<Renderer>(true);
                if (nr != null) neighborMat = nr.sharedMaterial;
            }
            if (neighborMat == null)
                neighborMat = EnsureSetupMaterial("Assets/Materials/OfficeWallMat.mat",
                    new Color(0.62f, 0.50f, 0.38f), 0.05f);

            Boxing(root.transform, "R71RoomDoorSeal",
                new Vector3(2.25f, 1.50f, 0.00f),
                new Vector3(2.00f, 3.00f, 0.08f), neighborMat, true);

            var sealMr = root.transform.Find("R71RoomDoorSeal")?.GetComponent<MeshRenderer>();
            if (sealMr != null && sealMr.sharedMaterial != null)
                MakeDoubleSided(sealMr.sharedMaterial);

            // ② 墙顶—天花无缝：所有活动高墙（含原始美术隔墙 wall_medium / wall_standard 与定制翼楼墙）
            //    顶沿统一到 3.00 m，与天花底面（y≈2.96）叠压，消除上方透光缝与拼接黑带。
            //    注意：原始隔墙仅 2.50 m 高，纯上抬会把底面抬离地面；这里改为沿竖直方向补足高度，
            //    并把墙体重锚到地面（min.y=0、center.y=1.50），避免墙底悬空透光。
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                string n = tr.name;
                bool tall = n.StartsWith("WingN") || n.StartsWith("Wall_") || n.StartsWith("WallWest") ||
                    n == "OfficeWalls" || n.StartsWith("wall_medium") || n.StartsWith("wall_standard (") ||
                    n.StartsWith("WindowWall_North");
                if (!tall) continue;
                var r = tr.GetComponentInChildren<Renderer>(true);
                if (r == null || !tr.gameObject.activeInHierarchy) continue;
                var b = r.bounds;
                if (b.size.y <= 2.0f) continue;
                bool topShort = b.max.y < 2.99f;
                bool floating = b.min.y > 0.05f;
                if (!topShort && !floating) continue;
                // 高度不足时沿 localScale.y 补足到 3.00 m（保持底面/顶面比例），再锚回地面
                if (b.size.y < 2.99f)
                {
                    float sy = tr.localScale.y * (3.00f / b.size.y);
                    tr.localScale = new Vector3(tr.localScale.x, sy, tr.localScale.z);
                }
                tr.position = new Vector3(tr.position.x, 1.50f, tr.position.z);
                Debug.Log($"[Setup] R83 墙体补高并锚地：{n}（原高 {b.size.y:0.00} m，底 {b.min.y:0.00} m）");
            }

            // ③ 新区消闪烁：WindowWall_North_Solid 与定制分隔墙共面叠压（详见 RunSetup 内守卫块），
            //    停用冗余原始墙；保留定制分隔墙、木门装饰柱、两条对外出口门框与报警按钮。
            int hidden = 0;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || tr.name != "WindowWall_North_Solid") continue;
                if (tr.gameObject.activeSelf) { tr.gameObject.SetActive(false); hidden++; }
            }

            // ④ R81 北门左竖框 / 上横梁已被 R82 完整门框（左竖框 / 右竖框 / 上横梁）逐件同位复刻，
            //    两套盒体完全叠合 → 同位置双共面盒体产生 Z-fighting 闪烁。停用 R81 旧件，保留 R82。
            int dupHidden = 0;
            foreach (var nm in new[] { "R81NorthJambLeft", "R81NorthFrameTop" })
            {
                var go = GameObject.Find(nm);
                if (go != null && go.activeSelf) { go.SetActive(false); dupHidden++; }
            }

            // ⑤ 西侧 z=0 墙段上，wall_standard_s-deco_wood (7) 与 (10) 为同一预制体、同位置同朝向的
            //    完全重复实例（中心 -0.75,0,0，yaw 90），叠合导致双面板 Z-fighting；停用后挂的 (10)。
            int dupPanel = 0;
            var keep = GameObject.Find("wall_standard_s-deco_wood (7)");
            var extra = GameObject.Find("wall_standard_s-deco_wood (10)");
            if (keep != null && extra != null && keep.activeSelf && extra.activeSelf)
            {
                var kr = keep.GetComponentInChildren<Renderer>(true);
                var er = extra.GetComponentInChildren<Renderer>(true);
                if (kr != null && er != null)
                {
                    var kb = kr.bounds; var eb = er.bounds;
                    if (Vector3.Distance(kb.center, eb.center) < 0.02f &&
                        (kb.size - eb.size).sqrMagnitude < 0.001f)
                    {
                        extra.SetActive(false); dupPanel++;
                    }
                }
            }

            Debug.Log($"[Setup] ✔ 第 83 轮：侧门封板重构为 3.00 m 连续实墙；墙顶与天花无缝叠压；停用共面冗余原始墙 {hidden} 件；停用 R81 叠合旧门框 {dupHidden} 件；停用重复装饰面板 {dupPanel} 件。");
        }

        static Bounds Round84Bounds(Transform tr)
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

        static bool Round84IsTallWall(Transform tr, out Bounds local)
        {
            local = default;
            if (tr == null) return false;
            string n = tr.name;
            bool tall = n.StartsWith("WingN") || n.StartsWith("Wall_") || n.StartsWith("WallWest") ||
                n == "OfficeWalls" || n.StartsWith("wall_medium") || n.StartsWith("wall_standard (") ||
                n.StartsWith("WindowWall_North");
            if (!tall) return false;
            local = Round84MeshLocal(tr);
            float worldH = local.size.y * tr.localScale.y;
            return worldH > 2.0f;
        }

        static void SetupRound84()
        {
            // ① R83 锚地逻辑假设墙件枢轴在包围盒中心；wall_medium / wall_medium (1) 网格局部 min.y=1.25，
            //    枢轴在底部以外，世界包围盒 center.y=3.00、min.y=1.50，墙底悬空约 1.5 m、下方留空。
            //    本轮按网格局部包围盒反算 localPosition.y = -局部min.y×localScale.y，把墙底贴到地面 y=0；
            //    局部包围盒在编辑模式稳定（renderer.bounds 在网格未上传时可能为零，不能作为依据）。
            int grounded = 0;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || !tr.gameObject.activeInHierarchy) continue;
                if (!Round84IsTallWall(tr, out var local)) continue;
                float localMinY = local.min.y * tr.localScale.y;
                float desiredLocalY = -localMinY;
                if (Mathf.Abs(tr.localPosition.y - desiredLocalY) > 0.05f)
                {
                    tr.localPosition = new Vector3(tr.localPosition.x, desiredLocalY, tr.localPosition.z);
                    grounded++;
                    Debug.Log($"[Setup] R84 墙底贴地：{tr.name} localY={desiredLocalY:0.00} m（局部底 {local.min.y:0.00} m）");
                }
                // 贴地后沿 localScale.y 补高到 3.00 m（保持底面/顶面比例）。
                var b = Round84Bounds(tr);
                if (b.size.y > 0.01f && b.max.y < 2.99f)
                {
                    float sy = tr.localScale.y * (3.00f / b.size.y);
                    tr.localScale = new Vector3(tr.localScale.x, sy, tr.localScale.z);
                }
            }

            // ② 共面冗余扫描：同区域内两个活动高墙包围盒中心/尺寸几乎一致即判定叠压，停用后一个；
            //    排除门、门框、门扇、标识牌与定制分隔墙，避免误拆出口构件。
            var actives = new System.Collections.Generic.List<Transform>();
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || !tr.gameObject.activeInHierarchy) continue;
                string n = tr.name;
                if (n.Contains("door") || n.Contains("Door") || n.Contains("jamb") || n.Contains("Jamb") ||
                    n.Contains("Frame") || n.Contains("Leaf") || n.Contains("Sign") || n.Contains("Label"))
                    continue;
                if (!Round84IsTallWall(tr, out _)) continue;
                actives.Add(tr);
            }
            int dupHidden = 0;
            for (int i = 0; i < actives.Count; i++)
            for (int j = i + 1; j < actives.Count; j++)
            {
                var bi = Round84Bounds(actives[i]);
                var bj = Round84Bounds(actives[j]);
                if (Vector3.Distance(bi.center, bj.center) < 0.02f &&
                    (bi.size - bj.size).sqrMagnitude < 0.001f)
                {
                    actives[j].gameObject.SetActive(false);
                    dupHidden++;
                    Debug.Log($"[Setup] R84 停用共面冗余墙：{actives[j].name}（与 {actives[i].name} 叠合）");
                }
            }

            Debug.Log($"[Setup] ✔ 第 84 轮：墙底贴地 {grounded} 件；停用共面冗余墙 {dupHidden} 件。");
        }

        static Transform FindTransformExact(string exact)
        {
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr != null && tr.name == exact) return tr;
            }
            return null;
        }

        static void SetupRound85()
        {
            // ① 悬浮杯 / 书 / 小物件：复核支撑面。
            //    茶水间 _Copy 台面复制件随台面一起平移（属合理摆设，保留）；
            //    仅移除侦查确认无桌椅 / 台面支撑、且漂移出台面的悬浮复制杯。
            bool IsFurniture85(string n)
            {
                n = n.ToLowerInvariant();
                return n.Contains("desk") || n.Contains("table") || n.Contains("counter")
                    || n.Contains("cabinet") || n.Contains("cupboard") || n.Contains("workbench")
                    || n.Contains("sideboard") || n.Contains("credenza") || n.Contains("lounge")
                    || n.Contains("shelf") || n.Contains("microwave") || n.Contains("holder")
                    || n.Contains("pencil");
            }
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

            // 侦查（R85 杯件支撑分析）确认的两处真正漂移、无台面支撑的悬浮复制杯。
            bool IsDriftedFloat85(Transform tr, Vector3 pos)
            {
                if (tr.name == "coffee_cup_f (1)_Copy" && Mathf.Abs(pos.x + 1.55f) < 0.3f && Mathf.Abs(pos.z - 1.74f) < 0.3f) return true;
                if (tr.name == "coffee_cup_f (2)_Copy" && Mathf.Abs(pos.x + 4.98f) < 0.3f && Mathf.Abs(pos.z - 6.49f) < 0.3f) return true;
                return false;
            }

            int propKept85 = 0, propRemoved85 = 0;
            var propToRemove85 = new List<GameObject>();
            var propKeys85 = new[] { "cup", "mug", "coffee", "book", "glass", "bottle", "pile_of", "paper" };
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || !tr.gameObject.activeInHierarchy) continue;
                string n = tr.name.ToLowerInvariant();
                bool hit = false;
                foreach (var k in propKeys85) if (n.Contains(k)) { hit = true; break; }
                if (!hit) continue;
                if (IsFurniture85(n)) { propKept85++; continue; }

                // 情景火源 / 疏散路线装饰纸堆、书本等剧情锚点（按命名前缀识别）随情景保留。
                bool IsScenarioAnchor85(string nm)
                {
                    return nm.StartsWith("paperroute") || nm.StartsWith("flamedecor") || nm.StartsWith("smokedecor")
                        || nm.StartsWith("route") || nm.StartsWith("scatteredpaper") || nm.StartsWith("paperroute")
                        || nm.Contains("scenario") || nm.Contains("alarmcallbutton") || nm.Contains("books_")
                        || nm.Contains("pile_of_books") || nm.Contains("glass");
                }
                if (IsScenarioAnchor85(n)) { propKept85++; continue; }

                // 先判定侦查确认的漂移悬浮复制杯（即使是 _Copy 也拆除）。
                if (IsDriftedFloat85(tr, tr.position))
                {
                    propRemoved85++;
                    propToRemove85.Add(tr.gameObject);
                    Debug.Log($"[Setup] R85 移除漂移悬浮杯件 {tr.name} @({tr.position.x:0.00},{tr.position.z:0.00})");
                    continue;
                }

                // 家具 / 笔筒 / 剧情层级内的物件随父件保留。
                bool supported = false;
                for (var up = tr.parent; up != null; up = up.parent)
                {
                    string un = up.name.ToLowerInvariant();
                    if (IsFurniture85(un) || un.Contains("pencil_holder") || un.Contains("story")) { supported = true; break; }
                }
                if (!supported)
                {
                    var rend = tr.GetComponentInChildren<Renderer>(true);
                    if (rend != null)
                    {
                        var b = rend.bounds;
                        foreach (var sb in surfaces85)
                        {
                            float top = sb.max.y;
                            if (top < b.min.y - 0.09f || top > b.min.y + 0.04f) continue;
                            float ix = Mathf.Max(0f, Mathf.Min(b.max.x, sb.max.x) - Mathf.Max(b.min.x, sb.min.x));
                            float iz = Mathf.Max(0f, Mathf.Min(b.max.z, sb.max.z) - Mathf.Max(b.min.z, sb.min.z));
                            if (ix * iz > 0.4f * b.size.x * b.size.z) { supported = true; break; }
                        }
                    }
                }

                // 非悬浮漂移的 _Copy 复制件（茶水间台面摆设）保留。
                if (supported || n.Contains("_copy")) { propKept85++; continue; }

                // 其余无支撑件先记录，避免误删。
                propKept85++;
                Debug.Log($"[Setup] R85 保留待核无支撑小物件 {tr.name} @({tr.position.x:0.00},{tr.position.z:0.00})");
            }
            foreach (var go in propToRemove85)
            {
                if (go != null) UnityEngine.Object.DestroyImmediate(go, true);
            }

            // ② 北门（安全出口②）门框共面叠压：R81 旧版左右立柱 / 顶框与 R82 副本包围盒完全重合，
            //    停用 R81 冗余件，消除左立柱 Z-fighting 毛边闪烁；保留 R82 门框与门扇。
            int jambHidden85 = 0;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                if (tr.name == "R81NorthJambLeft" || tr.name == "R81NorthFrameTop")
                {
                    if (tr.gameObject.activeSelf) { tr.gameObject.SetActive(false); jambHidden85++; }
                }
            }

            // ②b R82 木门框（左右立柱 / 上横框）与北侧封墙侧封板 / 门楣共面叠压，
            //    将门框整体向室内（-z）前移 0.02 m，使门框立面突出于墙面，消除叠压条带的 Z-fighting。
            int frameOffset85 = 0;
            foreach (var nm in new[] { "R82NorthJambLeft", "R82NorthJambRight", "R82NorthFrameTop" })
            {
                var tr = FindTransformExact(nm);
                if (tr == null) continue;
                var lp = tr.localPosition;
                lp.z = 9.58f;
                tr.localPosition = lp;
                frameOffset85++;
            }

            // ③ 东门旁墙面色差：把门洞两侧相邻的定制高墙统一为同一墙材（OfficeWallMat 暖米色），
            //    保留门扇、门框、装饰木柱不变。
            var wallMat85 = EnsureSetupMaterial("Assets/Materials/OfficeWallMat.mat",
                new Color(0.62f, 0.50f, 0.38f), 0.05f);
            int wallUnified85 = 0;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || !tr.gameObject.activeInHierarchy) continue;
                string n = tr.name;
                if (!(n.StartsWith("wall_medium") || n.StartsWith("wall_standard ("))) continue;
                if (n.Contains("frame") || n.Contains("deco") || n.Contains("wood") || n.Contains("door")) continue;
                var rb = Round84Bounds(tr);
                if (rb.center.x < 3.5f || rb.center.x > 6.8f || rb.center.z < -0.5f || rb.center.z > 3.5f) continue;
                var rends = tr.GetComponentsInChildren<Renderer>(true);
                bool changed = false;
                foreach (var r in rends)
                {
                    r.sharedMaterial = wallMat85;
                    changed = true;
                }
                if (changed) { wallUnified85++; Debug.Log($"[Setup] R85 东门墙面统一墙材：{n}"); }
            }

            // ④ 电源总闸（配电箱）由大厅穿模位置迁入茶水间东翼，贴东墙、朝向室内，脱离灭火器 / 立柱穿模。
            var power85 = UnityEngine.Object.FindObjectsByType<PowerSwitch>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            int powerMoved85 = 0;
            foreach (var ps in power85)
            {
                if (ps == null) continue;
                var old = ps.transform.position;
                ps.transform.SetParent(null, true);
                ps.transform.localPosition = new Vector3(7.00f, 1.35f, 5.60f);
                ps.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                powerMoved85++;
                Debug.Log($"[Setup] R85 电源总闸迁入茶水间：({old.x:0.00},{old.y:0.00},{old.z:0.00}) -> (7.00,1.35,5.60)");
            }

            // ⑤ 复核持久布局根节点在编辑模式下保持激活（情景火源变体除外），避免未运行时看不到整体布局。
            var persistentRoots85 = new[] { "Floor 0", "ExitDoor", "ExitDoorB", "OfficeWalls", "Ceiling", "DeviceCabinet", "PowerBox" };
            int rootReactivated85 = 0;
            foreach (var name in persistentRoots85)
            {
                foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (tr != null && tr.name == name && tr.parent == null && !tr.gameObject.activeSelf)
                    {
                        tr.gameObject.SetActive(true);
                        rootReactivated85++;
                        Debug.Log($"[Setup] R85 重新激活持久布局根节点：{name}");
                    }
                }
            }

            Debug.Log($"[Setup] ✔ 第 85 轮：悬浮小物件保留 {propKept85} / 移除 {propRemoved85}；北门冗余门框停用 {jambHidden85}；" +
                $"东门统一墙面 {wallUnified85}；电源总闸迁入茶水间 {powerMoved85}；持久根节点补激活 {rootReactivated85}。");
        }

        // 第 88 轮：纸张情景两个出生点移到西侧过道净空，不再压在办公工位 / 抽屉 / 柜包围盒内。
        static void SetupRound88()
        {
            var spawnRoot = GameObject.Find("DrillSpawnPoints");
            if (spawnRoot == null) spawnRoot = new GameObject("DrillSpawnPoints");
            var g2 = EnsureGroup(spawnRoot.transform, "SpawnGroup02");

            // 收集纸张区（x<1.5、z<0.5）内激活的工位/柜/桌/抽屉包围盒。
            var furniture = new List<Bounds>();
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || !tr.gameObject.activeInHierarchy) continue;
                string n = tr.name.ToLowerInvariant();
                bool isFurn = n.Contains("desk") || n.Contains("cabinet") || n.Contains("drawer")
                    || n.Contains("table") || n.Contains("counter") || n.Contains("bookshelf")
                    || n.Contains("sofa") || n.Contains("stool");
                if (!isFurn) continue;
                var b = Round84Bounds(tr);
                if (b.size.sqrMagnitude < 0.001f) continue;
                if (b.center.x > 1.5f || b.center.z > 0.5f) continue;
                furniture.Add(b);
            }

            bool PointClear(Vector3 p)
            {
                foreach (var b in furniture)
                {
                    if (p.x > b.min.x - 0.25f && p.x < b.max.x + 0.25f
                        && p.z > b.min.z - 0.25f && p.z < b.max.z + 0.25f
                        && p.y > b.min.y - 0.1f && p.y < b.max.y + 0.1f) return false;
                }
                return true;
            }

            var targets88 = new (string name, Vector3 pos)[]
            {
                ("Spawn01", new Vector3(0.20f, 0f, -2.20f)),
                ("Spawn02", new Vector3(-2.00f, 0f, -4.00f)),
            };
            int moved88 = 0;
            var paperLook88 = new Vector3(-6.10f, 1.0f, -4.70f);
            foreach (var t in targets88)
            {
                if (g2.Find(t.name) == null) continue;
                if (PointClear(t.pos))
                {
                    EnsureSpawn(g2, t.name, t.pos, paperLook88);
                    moved88++;
                    Debug.Log($"[Setup] R88 纸张出生点外移：{t.name} -> ({t.pos.x:0.00},{t.pos.z:0.00})");
                }
                else
                {
                    Debug.LogWarning($"[Setup] R88 目标过道与家具包围盒相交，保留 {t.name} 原位。");
                }
            }

            Debug.Log($"[Setup] ✔ 第 88 轮：纸张出生点外移 {moved88}/2（家具包围盒 {furniture.Count} 件）。");
        }

        // 第 89 轮：电气总闸迁到电气柜后方隔墙另一侧并穿墙走线；茶水间电器侧 / 休息侧分区、过道净空。
        static void SetupRound89()
        {
            // ① 总闸：从茶水间东翼迁出，贴在电气柜后方隔墙（WingNDivider_West）的北翼面，
            //    电缆从柜体后顶穿墙到总闸背面；箱体正面（本地 -Z）朝北翼室内。
            var box = GameObject.Find("PowerBox");
            var cabinet = GameObject.Find("DeviceCabinet");
            Vector3 cabPos = cabinet != null ? cabinet.transform.position : new Vector3(-2.40f, 0.53f, 2.90f);
            var boxPos = new Vector3(cabPos.x, 1.35f, 4.20f);
            if (box != null)
            {
                box.transform.SetParent(null, true);
                box.transform.localPosition = boxPos;
                box.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }

            // 电缆：机柜后顶 → 穿墙隔墙（z≈4.00）→ 总闸背面（z=4.10）。
            var cable = GameObject.Find("PowerCable");
            if (cable == null) cable = new GameObject("PowerCable");
            var lr = cable.GetComponent<LineRenderer>();
            if (lr == null) lr = cable.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 3;
            lr.SetPosition(0, new Vector3(cabPos.x, 1.00f, cabPos.z + 0.28f));
            lr.SetPosition(1, new Vector3(cabPos.x, 0.95f, 4.00f));
            lr.SetPosition(2, new Vector3(cabPos.x, 1.05f, 4.10f));
            lr.widthMultiplier = 0.035f;
            lr.numCapVertices = 4;
            lr.numCornerVertices = 4;
            lr.sharedMaterial = EnsureSetupMaterial("Assets/Materials/PowerCableMat.mat",
                new Color(0.045f, 0.045f, 0.055f), 0.15f);
            lr.shadowCastingMode = ShadowCastingMode.Off;

            // ② 茶水间分区：清除错落在电器侧（东翼）的第二组休闲桌椅与绿植；移除中央过道残留台灯。
            string[] pantryRemove =
            {
                "R71LoungeTable2", "R71LoungeChair2_1", "R71LoungeChair2_2", "R71PlantNE",
                "WingDeskLamp_2"
            };
            foreach (var nm in pantryRemove)
            {
                var tr = FindTransformExact(nm);
                if (tr != null)
                {
                    Debug.Log($"[Setup] R89 移除茶水间错位/过道残留件 {nm} @({tr.position.x:0.00},{tr.position.z:0.00})");
                    UnityEngine.Object.DestroyImmediate(tr.gameObject, true);
                }
            }

            // ③ 电器侧（东墙台面）补一台饮水机（咖啡机预制体充当饮水 / 冲泡设备）。
            var dispPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/VNB - Office Set/Prefabs/Office/coffee_machine.prefab");
            if (dispPrefab != null)
            {
                var oldDisp = FindTransformExact("R89WaterDispenser");
                if (oldDisp != null) UnityEngine.Object.DestroyImmediate(oldDisp.gameObject, true);
                var disp = UnityEngine.Object.Instantiate(dispPrefab);
                disp.name = "R89WaterDispenser";
                var dispRoot = GameObject.Find("FireSafety");
                disp.transform.SetParent(dispRoot != null ? dispRoot.transform : null, false);
                disp.transform.position = new Vector3(6.30f, 0.95f, 7.20f);
                disp.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                disp.transform.localScale = Vector3.one;
            }

            Debug.Log("[Setup] ✔ 第 89 轮：总闸迁到电气柜后方隔墙另一侧并穿墙走线；茶水间电器/休息分区，过道残留台灯清除，电器侧补饮水机。");
        }

        // 第 90 轮：电气情景出生点避开家具包围盒；清理茶水电器台面叠放的水杯副本；饮水机居中落位。
        static void SetupRound90()
        {
            var cabinet = GameObject.Find("DeviceCabinet");
            Vector3 cabPos = cabinet != null ? cabinet.transform.position : new Vector3(-2.40f, 0.53f, 2.90f);
            var look = new Vector3(cabPos.x, 1.0f, cabPos.z);

            // ① 电气情景出生点：Spawn02 原点位压在低桌 Shelf 上，移到主办公区净空地；朝向配电柜。
            var g1 = GameObject.Find("SpawnGroup01");
            if (g1 != null)
            {
                var sp02 = g1.transform.Find("Spawn02");
                if (sp02 != null)
                {
                    var p = new Vector3(-1.50f, 0f, 0.50f);
                    sp02.position = p;
                    Vector3 dir = look - p; dir.y = 0f;
                    sp02.rotation = dir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(dir) : Quaternion.identity;
                }
                var sp01 = g1.transform.Find("Spawn01");
                if (sp01 != null)
                {
                    Vector3 d1 = look - sp01.position; d1.y = 0f;
                    sp01.rotation = d1.sqrMagnitude > 0.001f ? Quaternion.LookRotation(d1) : Quaternion.identity;
                }
                // 清理旧场景遗留、未挂入情景出生点数组的孤儿 Spawn03。
                var orphan = g1.transform.Find("Spawn03");
                if (orphan != null)
                {
                    Debug.Log("[Setup] R90 移除电气情景孤儿出生点 Spawn03");
                    UnityEngine.Object.DestroyImmediate(orphan.gameObject, true);
                }
            }

            // ② 茶水间电器台面：清除随台面复制过来、与饮水机/微波炉叠放的水杯副本（z>4 茶水间翼）。
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                string n = tr.name;
                if (!n.StartsWith("coffee_cup")) continue;
                if (!n.EndsWith("_Copy")) continue;
                if (tr.position.z <= 4.0f) continue;
                Debug.Log($"[Setup] R90 移除茶水电器台面叠放水杯副本 {n} @({tr.position.x:0.00},{tr.position.z:0.00})");
                UnityEngine.Object.DestroyImmediate(tr.gameObject, true);
            }

            // ③ 饮水机在台面 B（z=7.20）居中落位，避开台面门体与电器边界。
            var disp = FindTransformExact("R89WaterDispenser");
            if (disp != null)
            {
                disp.position = new Vector3(6.45f, 0.95f, 7.20f);
                disp.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }

            Debug.Log("[Setup] ✔ 第 90 轮：电气出生点避开家具包围盒并朝向配电柜；清理茶水电器台面叠放水杯副本；饮水机居中落位。");
        }

        // 第 92 轮：解除书架对微波炉的遮挡/穿插，把书架移到茶水间东北角贴北墙；
        // 微波炉完整落在台面 A 上并与东墙保留净距；清扫电器侧与新区共面叠压的冗余墙，消除 Z-fighting 闪烁。
        static void SetupRound92()
        {
            Bounds R92Bounds(Transform tr)
            {
                var r = tr.GetComponentsInChildren<Renderer>(true);
                if (r.Length == 0) return new Bounds(tr.position, Vector3.zero);
                var b = r[0].bounds;
                for (int i = 1; i < r.Length; i++) b.Encapsulate(r[i].bounds);
                return b;
            }

            // ① 书架：原先压在微波炉后右侧，遮挡并与微波炉侧面穿插。移到东北角贴北墙、横放（进深沿 x），
            //    避开北门门洞（x≤4.35）、台面 A（z≤8.70）与微波炉。
            var shelf = FindTransformExact("WingNBookshelf");
            if (shelf != null)
            {
                shelf.localRotation = Quaternion.Euler(0f, 90f, 0f);
                shelf.position = new Vector3(5.85f, 0.90f, 9.30f);
                Debug.Log("[Setup] R92 书架移至东北角贴北墙，避开微波炉与台面 A。");
            }

            // ② 微波炉：定位实体包围盒，确认完整落在台面 A 上、与东墙保留 ≥0.12 m 净距，前端朝过道。
            Transform mw = null;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr != null && tr.name.ToLowerInvariant().Contains("microwave")) { mw = tr; break; }
            }
            Transform counterA = FindTransformExact("counter_b_3_Copy");
            if (mw != null && counterA != null)
            {
                var mb = R92Bounds(mw);
                var cb = R92Bounds(counterA);
                // 若微波炉东侧穿到东墙内（内面 x≈7.06），沿 x 内收；若未落在台面 A 上，平移回台面 A 中心。
                float eastInner = 7.06f;
                if (mb.max.x > eastInner - 0.12f)
                {
                    float pull = mb.max.x - (eastInner - 0.12f);
                    mw.position = new Vector3(mw.position.x - pull, mw.position.y, mw.position.z);
                    mb = R92Bounds(mw);
                }
                bool onCounter = mb.min.x >= cb.min.x - 0.05f && mb.max.x <= cb.max.x + 0.05f
                    && mb.min.z >= cb.min.z - 0.05f && mb.max.z <= cb.max.z + 0.05f;
                if (!onCounter)
                {
                    mw.position = new Vector3(cb.center.x, 0.958f, cb.center.z);
                    Debug.Log("[Setup] R92 微波炉归位到台面 A 中心。");
                }
            }

            // ③ 共面冗余墙清扫：新区（z>4）墙高≈3 m，若两面墙大面距 ≤0.02 m 且在另外两轴重叠 >0.10 m，
            //    停用其中非定制 WingN* 的原始美术墙副本（Z-fighting 闪烁源）；定制分隔墙保留。
            var walls = new List<(Transform tr, Bounds b)>();
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null) continue;
                string n = tr.name.ToLowerInvariant();
                bool wallish = n.Contains("wall") || n.Contains("part") || n.Contains("divider");
                if (!wallish) continue;
                var b = R92Bounds(tr);
                if (b.size.magnitude < 0.05f || b.center.z <= 4.0f || b.size.y < 2.0f) continue;
                walls.Add((tr, b));
            }
            for (int i = 0; i < walls.Count; i++)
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
                    bool overlap = xPlane ? oz > 0.10f : ox > 0.10f;
                    if (!overlap) continue;
                    // 停用非定制（非 WingN 前缀）的冗余副本，保留定制墙。
                    Transform redundant = ta.name.StartsWith("WingN") ? (tb.name.StartsWith("WingN") ? null : tb) : ta;
                    if (redundant != null && redundant.gameObject.activeInHierarchy)
                    {
                        Debug.Log($"[Setup] R92 停用共面冗余墙 {redundant.name}（与 {ta.name} / {tb.name} 叠压消闪烁）");
                        redundant.gameObject.SetActive(false);
                    }
                }
            }

            Debug.Log("[Setup] ✔ 第 92 轮：书架避开微波炉、微波炉完整落位台面 A、电器侧共面冗余墙清扫完成。");
        }

        // 第 93 轮：茶水间电器侧报警点/灭火器合理布置；北翼邻墙墙色统一；消除共面冗余 Z-fighting 闪烁。
        // 依据：NFTC 203（手动报警点显眼、不被遮挡、近疏散通道）；NFTC 101（灭火器近风险点、取用高度 0.75~1.5 m）；
        // 墙色统一沿用 OfficeWallMat 暖米色；共面冗余停用沿用 R82/R83/R92 口径（保留定制 WingN*，停用原始重复副本）。
        static void SetupRound93()
        {
            var wallMat93 = EnsureSetupMaterial("Assets/Materials/OfficeWallMat.mat",
                new Color(0.62f, 0.50f, 0.38f), 0.05f);

            // ① 电器侧手动报警点（AlarmCallButton_WingEast）：第 95 轮与东墙灭火器沿墙分开 ≥1.5 m ——
            //    报警点靠隔断门一侧（z≈4.30），灭火器靠电器台面（z≈6.05）；醒目、可达、不压台面/灯具。
            var btnE93 = FindTransformExact("AlarmCallButton_WingEast");
            if (btnE93 != null)
            {
                btnE93.localPosition = new Vector3(6.96f, 0f, 4.30f);
                btnE93.localRotation = Quaternion.Euler(0f, -90f, 0f);
                Debug.Log("[Setup] R95 电器侧报警点移到东墙隔断侧：(6.96,0,4.30) yaw -90；与灭火器间距 ≥1.5 m。");
            }

            // ② 北翼（z≥3.6）墙色统一：活动的原始高墙/隔断若仍挂调色板纹理（palette_*），统一换成 OfficeWallMat；
            //    门扇/门框/书架/绿植/定制墙/家具一律保留不动。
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
            int repaint93 = 0;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || !tr.gameObject.activeInHierarchy) continue;
                if (IsExcluded93(tr.name)) continue;
                var b = Round84Bounds(tr);
                if (b.size.magnitude < 0.05f || b.center.z < 3.6f || b.size.y < 2.0f) continue;
                var mesh = tr.GetComponent<MeshFilter>() != null && tr.GetComponent<MeshFilter>().sharedMesh != null
                    ? tr.GetComponent<MeshFilter>().sharedMesh.name : "";
                bool wallish = mesh.StartsWith("Wall_") || mesh.StartsWith("wall_")
                    || tr.name.StartsWith("wall_") || tr.name.StartsWith("wall_medium")
                    || tr.name == "Building" || tr.name == "Floor 0" || tr.name == "FireSafety";
                if (!wallish) continue;
                var rends = tr.GetComponentsInChildren<Renderer>(true);
                bool changed = false;
                foreach (var r in rends)
                {
                    if (r == null || r.sharedMaterial == null) continue;
                    if (r.sharedMaterial.name.StartsWith("palette"))
                    {
                        r.sharedMaterial = wallMat93;
                        changed = true;
                    }
                }
                if (changed) { repaint93++; Debug.Log($"[Setup] R93 邻墙统一墙材：{tr.name} mesh={mesh}"); }
            }

            // ③ 共面冗余清扫：北翼内高≈3 m 的墙/隔断，活动共面（距 ≤0.02 m、平面内重叠 >0.10 m）时，
            //    保留定制 WingN*，停用原始 Building / Floor 0 / wall_* 重复副本，消除 Z-fighting 闪烁。
            var walls93 = new List<(Transform tr, Bounds b, bool custom)>();
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr == null || !tr.gameObject.activeInHierarchy) continue;
                var n = tr.name;
                bool wallish = n.ToLowerInvariant().Contains("wall") || n.ToLowerInvariant().Contains("part")
                    || n.ToLowerInvariant().Contains("divider") || n == "Building" || n == "Floor 0"
                    || n.StartsWith("wall_") || n.StartsWith("wall_medium");
                if (!wallish) continue;
                var b = Round84Bounds(tr);
                if (b.size.magnitude < 0.05f || b.center.z < 3.6f || b.size.y < 2.0f) continue;
                walls93.Add((tr, b, n.StartsWith("WingN")));
            }
            int hidden93 = 0;
            bool Protected93(string n)
            {
                return n.StartsWith("R81") || n.StartsWith("R82") || n.StartsWith("R71")
                    || n.StartsWith("R83") || n.StartsWith("WingN");
            }
            for (int i = 0; i < walls93.Count; i++)
            {
                for (int j = i + 1; j < walls93.Count; j++)
                {
                    var (ta, ba, ca) = walls93[i];
                    var (tb, bb, cb) = walls93[j];
                    bool xPlane = Mathf.Abs(ba.center.x - bb.center.x) < 0.02f && ba.size.x < 0.35f && bb.size.x < 0.35f;
                    bool zPlane = Mathf.Abs(ba.center.z - bb.center.z) < 0.02f && ba.size.z < 0.35f && bb.size.z < 0.35f;
                    if (!xPlane && !zPlane) continue;
                    float ox = Mathf.Min(ba.max.x, bb.max.x) - Mathf.Max(ba.min.x, bb.min.x);
                    float oz = Mathf.Min(ba.max.z, bb.max.z) - Mathf.Max(ba.min.z, bb.min.z);
                    if ((xPlane && oz <= 0.10f) || (zPlane && ox <= 0.10f)) continue;
                    // 保留本轮/历史定制门框与 WingN*；仅停用原始预制体重复副本（Building / Floor 0 / wall_*）。
                    Transform victim = null;
                    if (ca && !cb && !Protected93(tb.name)) victim = tb;
                    else if (!ca && cb && !Protected93(ta.name)) victim = ta;
                    if (victim != null && victim.gameObject.activeSelf)
                    {
                        victim.gameObject.SetActive(false);
                        hidden93++;
                        Debug.Log($"[Setup] R93 停用共面冗余原始墙：{victim.name}");
                    }
                }
            }

            // 保护项兜底：R82 隔断门两侧竖框必须保持激活（R82 收口断言），不因共面清扫被停用。
            // 同时把竖框向茶水间一侧（+z）外挑 0.03 m，避免与分隔墙大面共面叠压产生 Z-fighting。
            foreach (var jambName in new[] { "R82DividerJambLeft", "R82DividerJambRight" })
            {
                var jamb = FindTransformExact(jambName);
                if (jamb != null)
                {
                    if (!jamb.gameObject.activeSelf) jamb.gameObject.SetActive(true);
                    var p = jamb.localPosition;
                    p.z = 4.03f;
                    jamb.localPosition = p;
                    Debug.Log($"[Setup] R93 隔断竖框保持激活并外挑：{jambName} z=4.03");
                }
            }

            Debug.Log($"[Setup] ✔ 第 93 轮：电器侧报警点重排 1 处；邻墙统一墙材 {repaint93}；共面冗余停用 {hidden93}。");
        }

        // ================================================================
        // 第 94 轮：茶水间火源确认到电器台面 / 四台灭火器外观统一 / 工位桌补腿消悬浮 /
        // 隔断竖框收回墙内 / 出口指示牌外移不穿墙。
        // ================================================================
        static void SetupRound94()
        {
            // ① 四台灭火器瓶身统一为同一标准红（NFTC 101 灭火器外观一致，便于识别）；
            //    保留压把 / 保险销 / 喷嘴不变。
            var bodyRed = EnsureSetupMaterial("Assets/Materials/Extinguisher04_Red.mat",
                new Color(0.72f, 0.06f, 0.06f), 0.25f);
            var extNames = new[] { "Extinguisher01", "Extinguisher02", "Extinguisher03", "Extinguisher04" };
            foreach (var en in extNames)
            {
                var ext = FindTransformExact(en);
                if (ext == null) continue;
                foreach (var r in ext.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    string matName = r.sharedMaterial == null ? "" : r.sharedMaterial.name;
                    // 瓶身（FBX Fire_Extinguisher 网格 / 旧版 Fire Extinguisher 材质）统一套标准红；
                    // 压把 Handle、保险销 Pin、喷嘴 Nozzle 保持原色。
                    bool isBody = matName == "Fire Extinguisher" || matName.StartsWith("Fire_Extinguisher")
                        || r.name.Contains("Body") || r.name == ext.name;
                    if (!isBody) continue;
                    r.sharedMaterial = bodyRed;
                }
            }

            // ② 工位桌 / 茶几补四条腿，消除台面悬浮（R64 只建了台面板，桌腿未建模）。
            var legMat = EnsureSetupMaterial("Assets/Materials/OfficeDeskMat.mat",
                new Color(0.36f, 0.26f, 0.18f), 0.10f);
            var desks = new (string name, float cx, float cz, float topY, float sx, float sz)[]
            {
                ("WingNDesk_1", -4.75f, 6.60f, 0.40f, 1.60f, 0.80f),
                ("WingNDesk_3", 4.75f, 6.60f, 0.40f, 1.60f, 0.80f),
            };
            foreach (var d in desks)
            {
                var desk = FindTransformExact(d.name);
                if (desk == null) continue;
                // 先清掉上一轮可能遗留的旧腿（局部坐标口径不同），再按新口径重建。
                var oldLegs = new List<Transform>();
                foreach (Transform c in desk)
                    if (c.name.StartsWith(d.name + "_Leg")) oldLegs.Add(c);
                if (desk.parent != null)
                    foreach (Transform c in desk.parent)
                        if (c.name.StartsWith(d.name + "_Leg")) oldLegs.Add(c);
                foreach (var ol in oldLegs) UnityEngine.Object.DestroyImmediate(ol.gameObject);
                float legH = d.topY - 0.04f; // 台面下沿到地板
                float insetX = d.sx * 0.5f - 0.10f;
                float insetZ = d.sz * 0.5f - 0.10f;
                int leg = 0;
                var legParent = desk.parent != null ? desk.parent : desk;
                foreach (var sx in new[] { -1f, 1f })
                {
                    foreach (var sz in new[] { -1f, 1f })
                    {
                        string legName = d.name + "_Leg" + (++leg);
                        if (FindTransformExact(legName) != null) continue;
                        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        go.name = legName;
                        go.transform.SetParent(legParent, false);
                        // 台面自身是非均匀缩放（1.60×0.08×0.80），腿不能挂在台面节点下，
                        // 也不能用 TransformPoint（会被台面缩放压扁）；直接按世界坐标独立摆放。
                        go.transform.position = new Vector3(
                            desk.position.x + sx * insetX, legH * 0.5f,
                            desk.position.z + sz * insetZ);
                        go.transform.localRotation = Quaternion.identity;
                        go.transform.localScale = new Vector3(0.08f, legH, 0.08f);
                        var col = go.GetComponent<Collider>();
                        if (col != null) UnityEngine.Object.DestroyImmediate(col);
                        var mr = go.GetComponent<MeshRenderer>();
                        if (mr != null) mr.sharedMaterial = legMat;
                    }
                }
            }

            // ③ R82 隔断门右竖框收回东墙内面以内（原中心 x7.35、越出东墙 7.26 形成穿墙；
            //    同时内移到 x6.95，与东墙大面错开 x 平面，避免共面 Z-fighting）。
            var divRight = FindTransformExact("R82DividerJambRight");
            if (divRight != null)
            {
                var p = divRight.localPosition;
                p.x = 6.95f;
                p.z = 4.03f; // 与 R93 外挑口径一致
                divRight.localPosition = p;
            }

            Debug.Log("[Setup] ✔ 第 94 轮：灭火器瓶身统一；工位桌/茶几补腿；隔断右竖框收回墙内。");
        }

        static void AddPointLight(Transform parent, string lightName, Color color,
            float intensity, float range, float localY)
        {
            Transform lightT = parent.Find(lightName);
            if (lightT == null)
            {
                var lgo = new GameObject(lightName);
                lgo.transform.SetParent(parent, false);
                lightT = lgo.transform;
            }
            lightT.localPosition = new Vector3(0f, localY, 0f);
            var lamp = lightT.GetComponent<Light>();
            if (lamp == null) lamp = lightT.gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = color;
            lamp.intensity = intensity;
            lamp.range = range;
            lamp.shadows = LightShadows.None;
            lamp.enabled = true;
        }

        static Transform[] MakeAnchors(Transform parent, string prefix, Vector3[] pts)
        {
            var arr = new Transform[pts.Length];
            for (int i = 0; i < pts.Length; i++)
                arr[i] = EnsurePaperRouteAnchor(parent, prefix + "_" + (i + 1), pts[i]);
            return arr;
        }

        static void ApplyExitBCorridors(PaperRouteScenario route, Transform parent)
        {
            Vector3 doorB = new Vector3(3.60f, 0.02f, 9.60f);

            // 电气：分叉 (-2.40, 2.05)，备用走廊向北穿新区过道折向北门
            var elSplit = new Vector3(-2.40f, 0.02f, 2.05f);
            var elC = MakeAnchors(parent, "Route59Electrical_C", new[]
            {
                new Vector3(-3.30f, 0.02f, 1.20f), new Vector3(-3.30f, 0.02f, 3.40f),
                new Vector3(-3.00f, 0.02f, 5.60f), new Vector3(-1.60f, 0.02f, 7.20f),
                new Vector3(0.80f, 0.02f, 8.60f)
            });
            var elD = MakeAnchors(parent, "Route59Electrical_D", new[]
            {
                new Vector3(-0.90f, 0.02f, 1.50f), new Vector3(-0.60f, 0.02f, 3.40f),
                new Vector3(-0.80f, 0.02f, 5.60f), new Vector3(0.60f, 0.02f, 7.20f),
                new Vector3(2.40f, 0.02f, 8.60f)
            });
            var elSignC = BuildPaperRouteSign("Route59Sign_Electrical_C", new Vector3(-3.60f, 0f, 5.60f), 0f,
                new Color(0.10f, 0.82f, 0.96f), "备用走廊 · 西线");
            var elSignD = BuildPaperRouteSign("Route59Sign_Electrical_D", new Vector3(-0.30f, 0f, 5.60f), 0f,
                new Color(0.30f, 0.82f, 0.55f), "备用走廊 · 中线");
            BuildPaperRouteDashes("Route59Line_Electrical_C", DashLine(elSplit, elC, doorB),
                new Color(0.10f, 0.82f, 0.96f), "Route59ElectricalLineC");
            BuildPaperRouteDashes("Route59Line_Electrical_D", DashLine(elSplit, elD, doorB),
                new Color(0.30f, 0.82f, 0.55f), "Route59ElectricalLineD");

            // 茶水间：分叉 (3.60, 8.20)，备用走廊向北穿新区折向北门
            var panSplit = new Vector3(3.60f, 0.02f, 8.20f);
            var panC = MakeAnchors(parent, "Route59Pantry_C", new[]
            {
                new Vector3(2.60f, 0.02f, 8.00f), new Vector3(1.60f, 0.02f, 6.60f),
                new Vector3(1.00f, 0.02f, 5.60f), new Vector3(2.40f, 0.02f, 9.20f)
            });
            var panD = MakeAnchors(parent, "Route59Pantry_D", new[]
            {
                new Vector3(3.00f, 0.02f, 8.20f), new Vector3(2.00f, 0.02f, 7.00f),
                new Vector3(1.00f, 0.02f, 5.60f), new Vector3(2.40f, 0.02f, 9.20f)
            });
            var panSignC = BuildPaperRouteSign("Route59Sign_Pantry_C", new Vector3(1.60f, 0f, 6.60f), 0f,
                new Color(0.10f, 0.82f, 0.96f), "备用走廊 · 西线");
            var panSignD = BuildPaperRouteSign("Route59Sign_Pantry_D", new Vector3(1.00f, 0f, 5.60f), 0f,
                new Color(0.30f, 0.82f, 0.55f), "备用走廊 · 东线");
            BuildPaperRouteDashes("Route59Line_Pantry_C", DashLine(panSplit, panC, doorB),
                new Color(0.10f, 0.82f, 0.96f), "Route59PantryLineC");
            BuildPaperRouteDashes("Route59Line_Pantry_D", DashLine(panSplit, panD, doorB),
                new Color(0.30f, 0.82f, 0.55f), "Route59PantryLineD");

            // 纸张：分叉 (-2.40, -2.55)，备用走廊向北穿新区折向北门
            var papSplit = new Vector3(-2.40f, 0.02f, -2.55f);
            var papC = MakeAnchors(parent, "Route59Paper_C", new[]
            {
                new Vector3(-3.30f, 0.02f, -1.40f), new Vector3(-3.20f, 0.02f, -0.40f),
                new Vector3(-2.60f, 0.02f, 3.60f), new Vector3(-0.60f, 0.02f, 6.40f)
            });
            var papD = MakeAnchors(parent, "Route59Paper_D", new[]
            {
                new Vector3(-0.90f, 0.02f, -1.80f), new Vector3(-0.50f, 0.02f, -0.60f),
                new Vector3(-0.80f, 0.02f, 3.60f), new Vector3(1.60f, 0.02f, 6.40f)
            });
            var papSignC = BuildPaperRouteSign("Route59Sign_Paper_C", new Vector3(-3.60f, 0f, 3.60f), 0f,
                new Color(0.10f, 0.82f, 0.96f), "备用走廊 · 西线");
            var papSignD = BuildPaperRouteSign("Route59Sign_Paper_D", new Vector3(-0.30f, 0f, 3.60f), 0f,
                new Color(0.30f, 0.82f, 0.55f), "备用走廊 · 中线");
            BuildPaperRouteDashes("Route59Line_Paper_C", DashLine(papSplit, papC, doorB),
                new Color(0.10f, 0.82f, 0.96f), "Route59PaperLineC");
            BuildPaperRouteDashes("Route59Line_Paper_D", DashLine(papSplit, papD, doorB),
                new Color(0.30f, 0.82f, 0.55f), "Route59PaperLineD");

            foreach (var s in route.routeSets)
            {
                if (s == null || string.IsNullOrEmpty(s.scenarioKey)) continue;
                if (s.scenarioKey.Contains("电气"))
                {
                    s.routeCAnchors = elC; s.routeDAnchors = elD; s.signC = elSignC; s.signD = elSignD;
                    s.exitIndexB = 1; s.headC = "备用走廊 · 西线"; s.headD = "备用走廊 · 中线";
                }
                else if (s.scenarioKey.Contains("茶水间"))
                {
                    s.routeCAnchors = panC; s.routeDAnchors = panD; s.signC = panSignC; s.signD = panSignD;
                    s.exitIndexB = 1; s.headC = "备用走廊 · 西线"; s.headD = "备用走廊 · 东线";
                }
                else if (s.scenarioKey.Contains("纸张"))
                {
                    s.routeCAnchors = papC; s.routeDAnchors = papD; s.signC = papSignC; s.signD = papSignD;
                    s.exitIndexB = 1; s.headC = "备用走廊 · 西线"; s.headD = "备用走廊 · 中线";
                }
            }
        }

        static Vector3[] DashLine(Vector3 split, Transform[] anchors, Vector3 end)
        {
            var pts = new Vector3[anchors.Length + 2];
            pts[0] = split;
            for (int i = 0; i < anchors.Length; i++) pts[i + 1] = anchors[i].position;
            pts[pts.Length - 1] = end;
            return pts;
        }

        static Text FindBoardText(string name)
        {
            var go = GameObject.Find(name);
            return go != null ? go.GetComponentInChildren<Text>() : null;
        }

        static void AttachPopup(Text sign, string title, string body)
        {
            if (sign == null) return;
            var pop = sign.GetComponent<SignPopup>();
            if (pop == null) pop = sign.gameObject.AddComponent<SignPopup>();
            pop.title = title;
            pop.body = body;
            pop.openDistance = 2.0f;
            pop.closeDistance = 3.4f;
            pop.autoOpen = true;
        }

        static void AttachSignPopups(PaperRouteScenario route)
        {
            if (route.routeSets == null) return;
            foreach (var s in route.routeSets)
            {
                if (s == null) continue;
                string body = (s.fireTip ?? "") + "\n" + (s.knowledgeTip ?? "");
                AttachPopup(s.signA, s.headA, body);
                AttachPopup(s.signB, s.headB, body);
                AttachPopup(s.signC, s.headC, body);
                AttachPopup(s.signD, s.headD, body);
            }
            AttachPopup(FindBoardText("Route57Plaque_Electrical"), "电气火灾 · 韩国 NFTC 101",
                "① 先断总闸再灭火\n② CO₂ 不导电、无残留，适用配电柜 / 电缆\n③ 通道与出口前禁止堆放纸箱");
            AttachPopup(FindBoardText("Route57Plaque_Pantry"), "食用油·小家电火 · NFTC 101",
                "① 先断电，锅盖 / 灭火毯覆盖断氧\n② 湿化学（K급）灭火器：冷却 + 皂化，禁止泼水\n③ 出口前保持 1.2 m 净宽");
            AttachPopup(FindBoardText("PaperRouteKnowledgePlaque"), "初期灭火 · 先判断再行动",
                "ABC 干粉 · 火焰未及顶棚才可扑救\n安全出口与楼梯前禁止堆物");
        }

        static Transform EnsurePaperRouteAnchor(Transform parent, string name, Vector3 pos)
        {
            var go = parent.Find(name);
            if (go == null)
            {
                go = new GameObject(name).transform;
                go.SetParent(parent, false);
            }
            go.position = pos;
            go.rotation = Quaternion.identity;
            return go;
        }

        static BoxCollider EnsurePaperRouteBlocker(string name, Vector3 center, Vector3 size)
        {
            var go = GameObject.Find(name);
            if (go == null) go = new GameObject(name);
            go.transform.position = center;
            var box = go.GetComponent<BoxCollider>();
            if (box == null) box = go.AddComponent<BoxCollider>();
            box.center = Vector3.zero;
            box.size = size;
            box.enabled = false;
            return box;
        }

        static void EnsureRouteExtinguisherStand(Transform root)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
                UnityEngine.Object.DestroyImmediate(root.GetChild(i).gameObject);

            var shelf = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shelf.name = "Shelf";
            shelf.transform.SetParent(root, false);
            shelf.transform.localPosition = new Vector3(0f, -0.16f, 0f);
            shelf.transform.localScale = new Vector3(0.48f, 0.05f, 0.34f);
            UnityEngine.Object.DestroyImmediate(shelf.GetComponent<Collider>());
            Tint(shelf, new Color(0.28f, 0.30f, 0.32f));

            var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.name = "Post";
            post.transform.SetParent(root, false);
            post.transform.localPosition = new Vector3(0f, -0.43f, 0.02f);
            post.transform.localScale = new Vector3(0.08f, 0.86f, 0.08f);
            UnityEngine.Object.DestroyImmediate(post.GetComponent<Collider>());
            Tint(post, new Color(0.28f, 0.30f, 0.32f));

            var foot = GameObject.CreatePrimitive(PrimitiveType.Cube);
            foot.name = "Foot";
            foot.transform.SetParent(root, false);
            foot.transform.localPosition = new Vector3(0f, -0.74f, 0f);
            foot.transform.localScale = new Vector3(0.52f, 0.05f, 0.38f);
            UnityEngine.Object.DestroyImmediate(foot.GetComponent<Collider>());
            Tint(foot, new Color(0.20f, 0.21f, 0.23f));
        }

        static void SetupRouteFireStory(Transform fire, string label)
        {
            if (fire == null) return;
            var old = fire.Find("Story");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var story = new GameObject("Story").transform;
            story.SetParent(fire, false);
            story.localPosition = Vector3.zero;

            var cardboard = EnsureSetupMaterial("Assets/Materials/RouteCardboardMat.mat",
                new Color(0.46f, 0.29f, 0.13f), 0.15f);
            var paper = EnsureSetupMaterial("Assets/Materials/RouteCharPaperMat.mat",
                new Color(0.80f, 0.76f, 0.63f), 0.10f);
            for (int i = 0; i < 2; i++)
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                box.name = "RouteBox_" + i;
                box.transform.SetParent(story, false);
                box.transform.localPosition = new Vector3(i == 0 ? -0.36f : 0.34f, 0.10f, i == 0 ? 0.10f : -0.08f);
                box.transform.localRotation = Quaternion.Euler(0f, 8f + i * 18f, 0f);
                box.transform.localScale = new Vector3(0.68f, 0.16f, 0.46f);
                UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>());
                box.GetComponent<Renderer>().sharedMaterial = cardboard;
            }
            for (int i = 0; i < 3; i++)
            {
                var sheet = GameObject.CreatePrimitive(PrimitiveType.Cube);
                sheet.name = "RoutePaper_" + i;
                sheet.transform.SetParent(story, false);
                sheet.transform.localPosition = new Vector3(-0.28f + i * 0.28f, 0.035f, 0.28f);
                sheet.transform.localRotation = Quaternion.Euler(0f, 12f + i * 23f, 0f);
                sheet.transform.localScale = new Vector3(0.40f, 0.012f, 0.28f);
                UnityEngine.Object.DestroyImmediate(sheet.GetComponent<Collider>());
                sheet.GetComponent<Renderer>().sharedMaterial = paper;
            }
        }

        static void BuildPaperRouteDashes(string name, Vector3[] points, Color color, string materialName)
        {
            var old = GameObject.Find(name);
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
            var root = new GameObject(name);
            var mat = EnsureSetupMaterial("Assets/Materials/" + materialName + ".mat", color, 0.25f, color * 0.65f);
            for (int s = 0; s < points.Length - 1; s++)
            {
                Vector3 a = points[s];
                Vector3 b = points[s + 1];
                a.y = 0.022f; b.y = 0.022f;
                Vector3 d = b - a;
                float len = d.magnitude;
                if (len < 0.2f) continue;
                d /= len;
                int count = Mathf.Max(1, Mathf.FloorToInt(len / 0.72f));
                for (int i = 0; i < count; i++)
                {
                    float t = (i + 0.5f) / count;
                    var dash = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    dash.name = name + "_Dash";
                    dash.transform.SetParent(root.transform, false);
                    dash.transform.position = a + d * (len * t);
                    dash.transform.rotation = Quaternion.LookRotation(d, Vector3.up);
                    dash.transform.localScale = new Vector3(0.38f, 0.012f, 0.10f);
                    UnityEngine.Object.DestroyImmediate(dash.GetComponent<Collider>());
                    dash.GetComponent<Renderer>().sharedMaterial = mat;
                }
            }
        }

        static Text BuildPaperRouteSign(string name, Vector3 pos, float yaw, Color accent, string initialText)
        {
            // 路线牌抬到 1.86 m 并缩到 0.92×0.54 m：玩家低头看火/出口时不会被整块牌子挡住。
            return BuildPaperRouteBoard(name, pos, yaw, accent, 0.92f, 0.54f, 42, true, initialText, 1.86f, 1.80f);
        }

        static Text BuildPaperRouteBoard(string name, Vector3 pos, float yaw, Color accent,
            float width, float height, int fontSize, bool withPole, string initialText,
            float centerY = 1.42f, float postHeight = 1.34f)
        {
            var old = GameObject.Find(name);
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
            var root = new GameObject(name);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            if (withPole)
            {
                var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = "Post";
                post.transform.SetParent(root.transform, false);
                post.transform.localPosition = new Vector3(0f, postHeight * 0.5f, 0f);
                post.transform.localScale = new Vector3(0.055f, postHeight, 0.055f);
                UnityEngine.Object.DestroyImmediate(post.GetComponent<Collider>());
                Tint(post, new Color(0.26f, 0.28f, 0.30f));
            }

            var border = GameObject.CreatePrimitive(PrimitiveType.Cube);
            border.name = "Border";
            border.transform.SetParent(root.transform, false);
            border.transform.localPosition = new Vector3(0f, centerY, 0f);
            border.transform.localScale = new Vector3(width, height, 0.045f);
            UnityEngine.Object.DestroyImmediate(border.GetComponent<Collider>());
            border.GetComponent<Renderer>().sharedMaterial = EnsureSetupMaterial(
                "Assets/Materials/PaperRouteSign_" + name + "_Border.mat", accent, 0.2f, accent * 0.4f);

            var face = GameObject.CreatePrimitive(PrimitiveType.Cube);
            face.name = "Face";
            face.transform.SetParent(root.transform, false);
            face.transform.localPosition = new Vector3(0f, centerY, -0.030f);
            face.transform.localScale = new Vector3(width - 0.07f, height - 0.07f, 0.035f);
            UnityEngine.Object.DestroyImmediate(face.GetComponent<Collider>());
            face.GetComponent<Renderer>().sharedMaterial = EnsureSetupMaterial(
                "Assets/Materials/PaperRouteSignBoard.mat", new Color(0.06f, 0.075f, 0.085f), 0.35f);

            var canvasGo = new GameObject("Text", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(root.transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, centerY, -0.055f);
            // 世界空间 Canvas 的正面朝本地 -Z；面板正面也朝 -Z（face 在 z=-0.030）。
            // 之前再转 180° 会把文字翻到背面，玩家从南侧看到的是镜像字。
            canvasGo.transform.localRotation = Quaternion.identity;
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 280;
            var rt = canvasGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(1000f, 620f);
            float s = (width - 0.10f) / 1000f;
            rt.localScale = new Vector3(s, s, s);

            var textGo = new GameObject("Label", typeof(RectTransform), typeof(UnityEngine.UI.Text));
            textGo.transform.SetParent(canvasGo.transform, false);
            var trt = textGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(28f, 20f);
            trt.offsetMax = new Vector2(-28f, -20f);
            var text = textGo.GetComponent<UnityEngine.UI.Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null) text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = fontSize;
            text.lineSpacing = 1.0f;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = accent;
            text.raycastTarget = false;
            text.text = initialText;

            var outline = textGo.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);
            return text;
        }

        static void BuildPaperRouteKnowledgePlaque(Vector3 pos)
        {
            // 立柱式知识牌：牌心 1.42 m，中文短句保证默认字库可读，不出现缺字方块。
            BuildPaperRouteBoard("PaperRouteKnowledgePlaque", pos, 0f,
                new Color(0.96f, 0.72f, 0.18f), 0.80f, 0.50f, 26, true,
                "初期灭火 · 先判断再行动\nABC 干粉 · 火焰未及顶棚才可扑救\n安全出口与楼梯前禁止堆物",
                1.42f, 1.30f);
        }


        static GameObject FindObjectByNameContains(string token)
        {
            foreach (var go in UnityEngine.Object.FindObjectsOfType<GameObject>())
                if (go.name.Contains(token, StringComparison.OrdinalIgnoreCase)) return go;
            return null;
        }

        static AudioSource SecondAudioSource(GameObject root, AudioSource first)
        {
            foreach (var s in root.GetComponents<AudioSource>())
                if (s != first) return s;
            return root.AddComponent<AudioSource>();
        }
    }
}
#endif

