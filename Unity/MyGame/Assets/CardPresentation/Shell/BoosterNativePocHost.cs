// BoosterNativePocHost.cs — 会话462 · 原版开包「原生宿主」最小 PoC（实验；只在 WF_BOOSTER_NATIVE_POC=1 的 D4 Player 启用）
//
// 目标（只此一片）：把**真正的 uGUI Canvas + 原版窗口扁平骨架 + 原版 3D 卡包实物 Open + 原版底幕 Nebula + 五张原版卡背落定**跑起来，
// 证明宿主路径，不是完成品。没有重写五张正面原版卡面、翻牌粒子、真实相机抖；这些缺口如实打在启动日志与交付文档里。
//
// 用的都是 D4 仓库内已有/随包的原版原料：
//   · 窗口骨架：Assets/CardPresentation/Resources/BoosterNative/Booster Pack Open Window.prefab（现有 WarpforgeBooster 原生副本逐字节拷贝，仅换 .meta）
//     —— 313 GameObject 原树、Image/TMP 重映射到 D4 UGUI/TMP、7 个 legacy Animation 接回真 .anim；自定义行为由 BoosterPackExporter 导出时剥掉（本 PoC 只挂两个最小补件）。
//     若 Resources 副本缺失，回退尝试 StreamingAssets 的 wf_menus_extra.bundle 原件（预计 UGUI/TMP 无脚本映射会失败 → 出声回退旧窗）。
//   · 底幕：BoosterPackAssets.TryCloneBoosterBackgroundMaterial()（原版 Nebula 真 shader+材质）+ Resources/BoosterBg 两张真贴图，经 uGUI Image/CanvasRenderer 画（不再走 MeshRenderer quad）。
//     原版 Gradient2 尚未重写；用 D4 已有的原版 `UICornersGradient` 按 s461 CanvasRenderer.GetMesh 实测极值近似（一个角 0.7647、三个角 0.1569），标为差异。
//   · 卡包实物：wf_boosters_extra.bundle 的 `Booster Pack Standard …` 原件 + D4 已有全局类 `BoosterPackVisualItem`（补一个 nativeStartHook 只转调本宿主）。
//   · 动画：根/五格原生 `Animation.Play(clip名)` 真节点播放；原 Event 由 BoosterNativePocWindowEvents 接收，另设计时兜底。
//   · 卡背：原生 `Cardback` / `Cardback Shadow SDF` 的 Image，Sprite 由 D4 CardArt.CardBack/CardBackSdf 真贴图运行时生成；正面 Front 关、角标关（未灌卡数据）。
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace CardPresentation
{
    /// <summary>默认关的原生开包宿主 PoC。只被开启的实验路径 AddComponent；旧窗开关关时不实例化。</summary>
    public class BoosterNativePocHost : MonoBehaviour
    {
        // ---------------------------------------------------------------- 常量（原版真值；出处见 booster_fullport_audit.md）
        const string Tag = BoosterNativePocRuntime.LogTag;
        // 原版运行期实测（s461 trace）：整窗连 3D 卡包/粒子/星星**全部 layer=5(UI)**，由 UI 相机 cullingMask=1<<5=32 画。
        // BN2 曾用 layer31 → mask=0x80000000（有符号负数；且旧离屏 uGUI 试验同层失败过）。这里改回原版层的正值 5；整棵仍由 SetLayerRec 统一成 5。
        const int NativeLayer = 5;
        public const string ResourcePath = "BoosterNative/Booster Pack Open Window";
        const string IdleClip = "Booster Opening - Card Idle";
        const string OpenClip = "Booster Window Open";
        const string BgShakeClip = "Booster Window - Background Shake On Open";
        const string CloseClip = "Booster Window Close";
        const float OpenDuration = 0.6166667f;
        // legacy AnimationEvent 在 clip 末帧的动画评估之后才派发；计时只作兜底，给事件留 0.15s 宽限（BN1 曾因同帧抢先 timer 而 why=timer）。
        const float OpenEventGrace = 0.15f;
        const float IdleDuration = 8f;
        const float HelpDelay = 10f;
        const float PackEventFallback = 2.35f;
        static readonly float[] InitialIdleTime = { 2f, 0f, 1f, 3f, 2f };   // s461 τ0 实测五格 Idle curTime 约 2/0/1/3/2
        static readonly string[] SlotNames = { "CardInBoosterPack UI 1", "CardInBoosterPack UI 2", "CardInBoosterPack UI 3", "CardInBoosterPack UI 4", "CardInBoosterPack UI 5" };

        // ---------------------------------------------------------------- 状态
        BoosterPackOpenWindow _window;
        bool _ready;
        bool _bootOk;
        float _t;                                            // 自宿主建好起（≈原版 τ0）
        bool _openRequested;
        bool _openDone;
        bool _helperShown;
        float _openT;
        float _idleSinceOpenDone;
        bool _fallbackWarned;
        string _prefabSource = "<none>";
        string _mode = "camera";
        UniversalAdditionalCameraData _uad;
        bool _rtProbeEnabled;
        bool _rtBootProbed;
        bool _rtLandProbed;
        float _landedProbeT;

        // ---------------------------------------------------------------- 独立 rig root（场景根，绝不挂在 D4 任何 Canvas/窗口下）
        GameObject _rigRoot;
        bool _tornDown;

        // ---------------------------------------------------------------- 宿主 uGUI / 相机
        GameObject _canvasGo;
        Canvas _canvas;
        CanvasScaler _scaler;
        GraphicRaycaster _raycaster;
        Camera _cam;
        GameObject _windowRoot;
        RectTransform _windowRt;

        // ---------------------------------------------------------------- 原树节点
        Transform _bgTf, _anchorTf, _cardsTf, _discoverTf, _closeTf, _starsTf;
        Image _bgImage;
        Animation _rootAnim, _bgAnim;
        readonly Animation[] _slotAnim = new Animation[5];
        readonly Transform[] _slots = new Transform[5];
        readonly Transform[] _contents = new Transform[5];
        readonly GameObject[] _front = new GameObject[5];
        readonly GameObject[] _backContainers = new GameObject[5];
        readonly Image[] _cardbacks = new Image[5];
        readonly Image[] _cardbackSdfs = new Image[5];
        readonly Visibility[] _vis = new Visibility[5];
        readonly Sprite[] _ownedSprites = new Sprite[5];
        readonly Material[] _ownedSdfMats = new Material[5];
        ParticleSystem _stars;
        BoosterNativePocWindowEvents _windowEvents;

        // ---------------------------------------------------------------- 卡包实物
        GameObject _packGo;
        BoosterPackVisualItem _packItem;
        Animation _packAnim;
        Renderer _packRenderer;
        bool _packReady;
        string _packPrefabName = "<none>";

        struct Visibility
        {
            public GameObject cardUi, twoDCard, readyBadge, newBadge, banIcon, createdBy, createdByOld;
        }

        // ================================================================ 入口

        public bool Boot(BoosterPackOpenWindow window)
        {
            _window = window;
            _bootOk = false;
            try
            {
                _mode = BoosterNativePocRuntime.Mode;
                _rtProbeEnabled = BoosterNativePocRuntime.RtProbeEnabled;
                Debug.Log(Tag + " boot begin（实验路径；默认关时才走旧窗） mode=" + _mode + " rtProbe=" + _rtProbeEnabled);
                if (!Application.isPlaying)
                {
                    Debug.LogWarning(Tag + "[FAIL] 非 Play 模式（Editor 批处理/自检）⇒ 不开原生 PoC，旧窗自检路径原样");
                    return false;
                }
                if (window == null) { Debug.LogError(Tag + "[FAIL] window=null"); return false; }
                if (!BuildRig()) { Abort(); return false; }
                GameObject prefab = LoadSkeleton(out _prefabSource);
                if (prefab == null) { Debug.LogError(Tag + "[FAIL] 取不到原版窗口骨架（Resources=" + ResourcePath + " 且 wf_menus_extra.bundle 回退也失败）"); Abort(); return false; }
                _windowRoot = Instantiate(prefab, _canvasGo.transform, false);
                _windowRoot.name = "Booster Pack Open Window(NativePoC)";
                SetLayerRec(_windowRoot, NativeLayer);
                try { Canvas.ForceUpdateCanvases(); } catch { }   // 让根 Canvas 的屏幕尺寸/世界缩放立刻算出，下面的 rect/world 日志才是运行时真值
                if (!BindSkeleton())
                {
                    Debug.LogError(Tag + "[FAIL] 骨架节点/组件不满足最小集（见上一条）⇒ 回退旧窗");
                    Abort(); return false;
                }
                LogRenderDiagnostics("post-bind(pre-config)");
                ConfigureBackground();
                ConfigureSlotsStatic();
                LogRenderDiagnostics("post-static");
                ConfigureAnimationsAndHints();
                TryBuildPackVisual();
                AttachWindowEvents();
                _ready = true;
                _bootOk = true;
                LogBootSummary();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError(Tag + "[FAIL] Boot 异常 " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
                Abort();
                return false;
            }
        }

        void Abort()
        {
            TeardownRig("Abort");
        }

        /// <summary>窗口被 base.Close() 置灰（子件 Host 随之 OnDisable）→ 立刻隐藏并销毁独立 rig root（相机/Canvas/原树），绝不把黑相机留在场景里。
        /// 下次开包是新建窗+新 Host；本对象若被重新激活也不会复活半座 rig（_tornDown 闸）。</summary>
        void OnDisable()
        {
            if (_rigRoot != null || _ready || _bootOk) TeardownRig("OnDisable");
        }

        void OnDestroy()
        {
            TeardownRig("OnDestroy");
            for (int i = 0; i < _ownedSprites.Length; i++)
                if (_ownedSprites[i] != null) { try { Destroy(_ownedSprites[i]); } catch { } _ownedSprites[i] = null; }
            for (int i = 0; i < _ownedSdfMats.Length; i++)
                if (_ownedSdfMats[i] != null) { try { Destroy(_ownedSdfMats[i]); } catch { } _ownedSdfMats[i] = null; }
        }

        void TeardownRig(string why)
        {
            if (_tornDown) return;
            _tornDown = true;
            bool had = _rigRoot != null;
            _ready = false;
            _bootOk = false;
            if (_rigRoot != null)
            {
                try { _rigRoot.SetActive(false); } catch { }
                try { Destroy(_rigRoot); } catch { }
                _rigRoot = null;
            }
            _windowRoot = null;
            _canvasGo = null;
            _canvas = null;
            _scaler = null;
            _raycaster = null;
            _cam = null;
            _windowEvents = null;
            _packGo = null;
            _packItem = null;
            _packAnim = null;
            _packRenderer = null;
            for (int i = 0; i < _ownedSdfMats.Length; i++)
                if (_ownedSdfMats[i] != null) { try { Destroy(_ownedSdfMats[i]); } catch { } _ownedSdfMats[i] = null; }   // 每格 clone 的 SDF 材质随 rig 释放
            if (had) Debug.Log(Tag + " rig torn down (" + why + ")：独立相机/Canvas/原树已失活并销毁，D4 原画面/旧路径不受残留遮挡");
        }

        // ================================================================ 宿主 Canvas / 相机（原版式）

        bool BuildRig()
        {
            // 🔴 BN1 实跑订正（会话462）：Camera/Canvas **不能**挂在 `BoosterNativePocHost`（它是 D4 开包窗的子件，窗又在 D4 菜单 Canvas 层级里）——
            //    那样 ScreenSpaceCamera Canvas 变成 D4 根 Canvas 的子 Canvas（根 RectTransform.rect 实测 0×0）、相机还继承 D4 窗口的带缩放/位移世界位姿，
            //    拍不到任何东西又 depth500 清黑 = 整屏黑。现改为**场景根独立 rig root**：位置0/旋转恒等/缩放1，Camera+Canvas 只做它的子件；
            //    原版窗口实例挂独立 Canvas 下 → 它才是真正的根 Canvas，ScreenSpaceCamera plane100 由 Unity 自己定 Rect/世界缩放（对照 s461 原版根 wp=(0,0,100)、
            //    Booster Animation Parent wp=(0,0,86.3848)）。Host 仅留作 D4 window 的寿命监视子件（OnDisable/OnDestroy 销毁 rig root）。
            TeardownRig_ResetFlagsForBoot();
            _rigRoot = new GameObject("BoosterNativePocRigRoot");
            _rigRoot.layer = NativeLayer;
            _rigRoot.transform.SetParent(null, false);       // 场景根；父 Canvas 链 = 无
            _rigRoot.transform.position = Vector3.zero;
            _rigRoot.transform.rotation = Quaternion.identity;
            _rigRoot.transform.localScale = Vector3.one;

            // 专用相机：原版 UI 相机面参数（perspective、fov≈40、near.3 far300）；位于 rig root 原点/恒等朝向，depth 取最高清黑后自绘整窗，关窗由 TeardownRig 销毁。
            var camGo = new GameObject("BoosterNativePocUiCamera");
            camGo.layer = NativeLayer;
            camGo.transform.SetParent(_rigRoot.transform, false);
            camGo.transform.localPosition = Vector3.zero;
            camGo.transform.localRotation = Quaternion.identity;
            camGo.transform.localScale = Vector3.one;
            _cam = camGo.AddComponent<Camera>();
            _cam.orthographic = false;
            _cam.fieldOfView = 40f;
            _cam.nearClipPlane = 0.3f;
            _cam.farClipPlane = 300f;
            _cam.cullingMask = 1 << NativeLayer;
            _cam.depth = 500f;                               // 压过 D4 世界空间主相机；开窗期间它就是满屏开包画面
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = Color.black;
            _cam.allowHDR = false;
            _cam.allowMSAA = false;
            _cam.useOcclusionCulling = false;
            _cam.allowDynamicResolution = false;
            _cam.stereoTargetEye = StereoTargetEyeMask.None;
            _cam.enabled = true;
            // 🔴 会话462 BN2 下一刀：URP 下**显式**补 UniversalAdditionalCameraData（Base、默认 renderer0、关后处理/阴影）。不能只靠 GetComponent 期望 URP 延迟自动加。
            try
            {
                _uad = camGo.GetComponent<UniversalAdditionalCameraData>();
                if (_uad == null) _uad = camGo.AddComponent<UniversalAdditionalCameraData>();
                _uad.renderType = CameraRenderType.Base;
                _uad.renderPostProcessing = false;
                _uad.renderShadows = false;
                try { _uad.antialiasing = AntialiasingMode.None; } catch { }
                try { _uad.dithering = false; } catch { }
                try { _uad.stopNaN = false; } catch { }
                try { _uad.volumeLayerMask = 0; } catch { }
                try { _uad.allowXRRendering = false; } catch { }
                try { _uad.cameraStack.Clear(); } catch { }
                _uad.SetRenderer(0);
                Debug.Log(Tag + " URP camera data: explicitly attached " + _uad.GetType().FullName + " renderType=" + _uad.renderType + " renderPostProcessing=" + _uad.renderPostProcessing + " renderShadows=" + _uad.renderShadows + " renderer=SetRenderer(0) requested scriptableRenderer=" + (_uad.scriptableRenderer != null ? _uad.scriptableRenderer.GetType().Name : "<null>"));
            }
            catch (Exception e) { Debug.LogError(Tag + "[FAIL] URP UniversalAdditionalCameraData 配置异常 " + e.GetType().Name + ": " + e.Message); }

            _canvasGo = new GameObject("BoosterNativePocCanvas", typeof(RectTransform));
            _canvasGo.layer = NativeLayer;
            _canvasGo.transform.SetParent(_rigRoot.transform, false);
            _canvas = _canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = _cam;
            _canvas.planeDistance = 100f;                    // 原版主菜单根 Canvas planeDistance=100
            _canvas.pixelPerfect = false;
            _canvas.overrideSorting = false;
            _canvas.sortingOrder = 0;
            _canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1
                                               | AdditionalCanvasShaderChannels.Normal
                                               | AdditionalCanvasShaderChannels.Tangent
                                               | AdditionalCanvasShaderChannels.TexCoord2
                                               | AdditionalCanvasShaderChannels.TexCoord3;   // 值25，与原版 m_AdditionalShaderChannelsFlag=25 一致
            var crt = (RectTransform)_canvasGo.transform;
            crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.one; crt.pivot = new Vector2(0.5f, 0.5f);
            crt.anchoredPosition = Vector2.zero; crt.sizeDelta = Vector2.zero; crt.localScale = Vector3.one; crt.localRotation = Quaternion.identity;

            _scaler = _canvasGo.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = new Vector2(1920f, 1080f);
            _scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            _scaler.referencePixelsPerUnit = 100f;
            _scaler.dynamicPixelsPerUnit = 1f;

            _raycaster = _canvasGo.AddComponent<GraphicRaycaster>();
            _raycaster.ignoreReversedGraphics = true;
            _raycaster.blockingObjects = GraphicRaycaster.BlockingObjects.None;

            if (_mode == "overlay")
            {
                // 仅诊断对照：ScreenSpaceOverlay 不依赖相机/URP，若此模式能看到底幕/卡背 ⇒ uGUI 资产与 CanvasRenderer 正常，黑屏问题在相机；若仍黑 ⇒ 查材质/顶点/Graphic。
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _canvas.worldCamera = null;
                _canvas.overrideSorting = false;
                _canvas.sortingOrder = 100;
            }

            Debug.Log(Tag + " rig: mode=" + _mode + " independent rigRoot='" + _rigRoot.name + "' parent=" + (_rigRoot.transform.parent != null ? _rigRoot.transform.parent.name : "<scene root>")
                      + " rootPos=" + _rigRoot.transform.position.ToString("F3") + " rootRot=" + _rigRoot.transform.rotation.eulerAngles.ToString("F1") + " rootScale=" + _rigRoot.transform.localScale.ToString("F3")
                      + " | canvas.parent=" + (_canvasGo.transform.parent != null ? _canvasGo.transform.parent.name : "<null>")
                      + " canvas.renderMode=" + _canvas.renderMode + " plane=" + _canvas.planeDistance + " sortOrder=" + _canvas.sortingOrder
                      + " scaler=" + _scaler.uiScaleMode + " ref=" + _scaler.referenceResolution + " match=" + _scaler.screenMatchMode
                      + " cam.parent=" + (_cam.transform.parent != null ? _cam.transform.parent.name : "<null>") + " camWorldPos=" + _cam.transform.position.ToString("F3") + " camWorldEuler=" + _cam.transform.rotation.eulerAngles.ToString("F1")
                      + " cam=" + (_cam.orthographic ? "ortho" : "persp") + " fov=" + _cam.fieldOfView + " depth=" + _cam.depth + " mask=0x" + _cam.cullingMask.ToString("X")
                      + " screen=" + Screen.width + "x" + Screen.height + " dppu=" + _scaler.dynamicPixelsPerUnit);
            return _rigRoot != null && _canvas != null && _cam != null;
        }

        void TeardownRig_ResetFlagsForBoot()
        {
            if (_rigRoot != null) TeardownRig("RebuildRig");
            _tornDown = false;
        }

        static void SetLayerRec(GameObject go, int layer)
        {
            if (go == null) return;
            go.layer = layer;
            var t = go.transform;
            for (int i = 0; i < t.childCount; i++) SetLayerRec(t.GetChild(i).gameObject, layer);
        }

        GameObject LoadSkeleton(out string source)
        {
            GameObject prefab = null;
            try { prefab = Resources.Load<GameObject>(ResourcePath); } catch (Exception e) { Debug.LogWarning(Tag + " Resources.Load 异常：" + e.Message); }
            if (prefab != null) { source = "Resources/" + ResourcePath; return prefab; }
            // 回退：D4 已随包的 wf_menus_extra.bundle 里的原版 unprefab（原对象数据；但脚本/依赖预计不完整，失败会由 BindSkeleton 报出）
            source = "wf_menus_extra.bundle";
            try
            {
                string path = Path.Combine(Application.streamingAssetsPath, "WarpforgeVFX/wf_menus_extra.bundle");
                if (!File.Exists(path)) return null;
                AssetBundle b = AssetBundle.LoadFromFile(path);
                if (b == null)
                {
                    foreach (var loaded in AssetBundle.GetAllLoadedAssetBundles())
                    {
                        if (loaded == null) continue;
                        try { if (loaded.LoadAsset<GameObject>("Booster Pack Open Window") != null) { b = loaded; break; } } catch { }
                    }
                }
                if (b != null) prefab = b.LoadAsset<GameObject>("Booster Pack Open Window");
            }
            catch (Exception e) { Debug.LogWarning(Tag + " wf_menus_extra.bundle 回退加载异常：" + e.Message); }
            return prefab;
        }

        // ================================================================ 绑定原树

        static Transform Child(Transform parent, string name)
        {
            if (parent == null) return null;
            for (int i = 0; i < parent.childCount; i++)
            {
                var c = parent.GetChild(i);
                if (c != null && c.name == name) return c;
            }
            return null;
        }

        static Transform FindDeep(Transform root, string name)
        {
            if (root == null) return null;
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var hit = FindDeep(root.GetChild(i), name);
                if (hit != null) return hit;
            }
            return null;
        }

        bool BindSkeleton()
        {
            if (_windowRoot == null) return false;
            Transform root = _windowRoot.transform;
            _windowRt = _windowRoot.GetComponent<RectTransform>();
            _bgTf = Child(root, "Booster pack Background");
            _anchorTf = Child(root, "Booster Animation Parent");
            _cardsTf = Child(_anchorTf, "Cards");
            _discoverTf = Child(root, "Tap to discover");
            _closeTf = Child(root, "Tap to close");
            _starsTf = Child(root, "Booster pack stars");
            if (_bgTf == null || _anchorTf == null || _cardsTf == null)
            {
                Debug.LogError(Tag + "[FAIL] 原树关键路径缺失 bg=" + (_bgTf != null) + " anchor=" + (_anchorTf != null) + " cards=" + (_cardsTf != null)
                               + " source=" + _prefabSource + " children=" + root.childCount);
                return false;
            }
            _bgImage = _bgTf.GetComponent<Image>();
            _rootAnim = _windowRoot.GetComponent<Animation>();
            _bgAnim = _bgTf.GetComponent<Animation>();
            if (_bgImage == null || _rootAnim == null)
            {
                Debug.LogError(Tag + "[FAIL] 关键引擎组件缺失 Image=" + (_bgImage != null) + " rootAnimation=" + (_rootAnim != null) + " source=" + _prefabSource
                               + "（wf_menus_extra 原始 bundle 的 UGUI/TMP 脚本未重映射时这一条会失败，属预期：请用 Resources 原生骨架）");
                return false;
            }
            for (int i = 0; i < 5; i++)
            {
                _slots[i] = Child(_cardsTf, SlotNames[i]);
                if (_slots[i] == null) { Debug.LogError(Tag + "[FAIL] 缺槽节点 " + SlotNames[i]); return false; }
                _contents[i] = Child(_slots[i], "Content");
                _slotAnim[i] = _slots[i].GetComponent<Animation>();
                if (_slotAnim[i] == null) Debug.LogWarning(Tag + " slot " + (i + 1) + " 没有 legacy Animation ⇒ 该格 Card Idle 不会播");
            }
            _stars = _starsTf != null ? _starsTf.GetComponent<ParticleSystem>() : null;
            var canvas = _cardsTf.GetComponent<Canvas>();
            var canvasRt = _canvasGo.GetComponent<RectTransform>();
            Debug.Log(Tag + " bind: source=" + _prefabSource + " rootRT=" + (_windowRt != null) + " rect=" + (_windowRt != null ? _windowRt.rect.ToString() : "<null>")
                      + " worldPos=" + (_windowRt != null ? _windowRt.position.ToString("F4") : "<null>") + " worldScale=" + (_windowRt != null ? _windowRt.lossyScale.ToString("F4") : "<null>")
                      + " canvasRect=" + (canvasRt != null ? canvasRt.rect.ToString() : "<null>") + " canvasWorldPos=" + (canvasRt != null ? canvasRt.position.ToString("F4") : "<null>")
                      + " anchorWorldPos=" + (_anchorTf != null ? _anchorTf.position.ToString("F4") : "<null>")
                      + " nodes(all)=" + _windowRoot.GetComponentsInChildren<Transform>(true).Length
                      + " cardsCanvas=" + (canvas != null ? (canvas.renderMode + "/ovr=" + canvas.overrideSorting + "/order=" + canvas.sortingOrder) : "<none>")
                      + " rootAnim=" + _rootAnim.GetClipCount() + " bgAnim=" + (_bgAnim != null ? _bgAnim.GetClipCount() : -1) + " stars=" + (_stars != null));
            return canvas != null && _bgImage != null && _rootAnim != null;
        }

        // ================================================================ 底幕：真 Nebula + uGUI Image/CanvasRenderer

        void ConfigureBackground()
        {
            if (_bgImage == null) return;
            _bgImage.color = Color.white;                     // 原版 Image.color 恒白；渐变在顶点色
            _bgImage.raycastTarget = true;
            Material mat = null;
            try
            {
                if (!BoosterPackAssets.TryCloneBoosterBackgroundMaterial(out mat) || mat == null)
                {
                    Debug.LogWarning(Tag + "[DEGRADED] 取不到原版 Nebula 材质克隆（保留骨架自带近似材质）→ 底幕非原版；旧窗不受影响");
                    mat = null;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning(Tag + "[DEGRADED] TryCloneBoosterBackgroundMaterial 异常：" + e.GetType().Name + " " + e.Message + " → 保留骨架自带近似材质");
                mat = null;
            }
            if (mat != null)
            {
                var noise = Resources.Load<Texture2D>("BoosterBg/Noise Combined");
                var ripple = Resources.Load<Texture2D>("BoosterBg/RippleSubtle");
                if (noise != null) mat.SetTexture("_MainTex", noise);
                if (ripple != null) mat.SetTexture("_DistortTex", ripple);
                // 不改 _Intensity_Multiplier 等任何原版参数、不覆盖 renderQueue（原版探针 queue=3000）。
                _bgImage.material = mat;
                bool kw = mat.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT");
                if (kw != true) { try { mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); } catch { } }
                Debug.Log(Tag + " bg material: " + mat.name + " shader=" + (mat.shader != null ? mat.shader.name : "<null>") + " supported=" + (mat.shader != null && mat.shader.isSupported)
                          + " queue=" + mat.renderQueue + " IM=" + mat.GetFloat("_Intensity_Multiplier") + " SI=" + mat.GetFloat("_StarsIntensity") + " SS=" + mat.GetFloat("_StarScale")
                          + " SM=" + mat.GetFloat("_Stars_Movement") + " SQ=" + mat.GetFloat("_Stars_Quantity") + " ST=" + mat.GetFloat("_Stars_Twirl")
                          + " DS=" + mat.GetFloat("_Distort_Scale") + " DSt=" + mat.GetFloat("_Distort_Strength")
                          + " texMain=" + (noise != null ? noise.name + " " + noise.width + "x" + noise.height : "<null>") + " texDistort=" + (ripple != null ? ripple.name + " " + ripple.width + "x" + ripple.height : "<null>"));
            }
            // 原版 Background 上是 Gradient2（线性带分停点），本 PoC 没重写它；用 D4 已有原版 UICornersGradient 作顶点乘色近似。
            // BN3 实拍（SDF白块未除时量左区空底）：idle 区域均值≈(70.9,9.7,72.9)，原版 s461 直拍≈(45.5,5.3,55.2)，上一版「左下亮0.7647/其余0.1569」的亮角方向是猜的、左区偏亮偏粉。
            // 沿革：s461 原版7顶点灰度实测6×0.1569+1×0.7647，顶点均值≈0.2437 → BN4 先用该均值作 uniform，实拍左区仅(34.9,4.5,37.3)比原版(45.5,5.3,55.2)偏暗；
            // BN5 同一构建实拍标定 WF_BOOSTER_NATIVE_POC_GRAY=0.32：左区(45.0,5.5,52.2) vs 原版(45.5,5.3,55.2)，R/G几乎精确、B略低3 ⇒ 默认常量定为0.32。
            // ⚠️ 0.32 是 D4 自设近似件（4顶点均匀乘色）的实拍标定常数，**不是原版 Gradient2 的顶点灰度、不是原版值**；真 Gradient2（7顶点梯度）仍列后续。
            // env WF_BOOSTER_NATIVE_POC_GRAD=corners 仍可复现更早的猜角版本；env WF_BOOSTER_NATIVE_POC_GRAY=0.05..1 可覆盖近似件标定。不写回任何原版材质参数。
            var grad = _bgTf.GetComponent<UICornersGradient>();
            if (grad == null) grad = _bgTf.gameObject.AddComponent<UICornersGradient>();
            bool cornersMode = BoosterNativePocRuntime.GradientCornersMode;
            string gradMode;
            if (cornersMode)
            {
                Color dark = new Color(0.1569f, 0.1569f, 0.1569f, 1f);
                Color bright = new Color(0.7647f, 0.7647f, 0.7647f, 1f);
                grad.m_bottomLeftColor = bright;
                grad.m_bottomRightColor = dark;
                grad.m_topLeftColor = dark;
                grad.m_topRightColor = dark;
                gradMode = "corners(previous BN3: BL bright 0.7647 others 0.1569; orientation guessed)";
            }
            else
            {
                float g = BoosterNativePocRuntime.GradientGray;
                Color u = new Color(g, g, g, 1f);
                grad.m_bottomLeftColor = u; grad.m_bottomRightColor = u; grad.m_topLeftColor = u; grad.m_topRightColor = u;
                gradMode = "uniform gray=" + g.ToString("F4") + " (D4-calibrated APPROX constant, NOT original Gradient2 value: BN5 empirical; default 0.32; s461 7-vertex mean was 0.2437 but looked too dark; env override WF_BOOSTER_NATIVE_POC_GRAY; real Gradient2 still TODO)";
            }
            grad.enabled = true;
            try { _bgImage.SetVerticesDirty(); _bgImage.SetMaterialDirty(); } catch { }
            Debug.Log(Tag + " bg gradient: UICornersGradient approx=" + gradMode + " [4 verts vs original 7; Nebula material params untouched IM=" + (_bgImage.material != null ? _bgImage.material.GetFloat("_Intensity_Multiplier").ToString("F2") : "<null>") + "]");
        }

        // ================================================================ 五格静态：原版卡背 + 隐藏正面/角标

        void ConfigureSlotsStatic()
        {
            string army = _window != null ? _window.Army : null;
            Texture2D backTex = null, sdfTex = null;
            try { backTex = CardArt.CardBack(army); } catch (Exception e) { Debug.LogWarning(Tag + " CardArt.CardBack(" + (army ?? "<null>") + ") 异常：" + e.Message); }
            try { sdfTex = CardArt.CardBackSdf(army); } catch (Exception e) { Debug.LogWarning(Tag + " CardArt.CardBackSdf(" + (army ?? "<null>") + ") 异常：" + e.Message); }
            Sprite backSprite = MakeSprite(backTex, "NativePoC_Cardback");
            Sprite sdfSprite = MakeSprite(sdfTex, "NativePoC_CardbackSdf");
            if (backSprite == null) Debug.LogWarning(Tag + "[DEGRADED] 卡背真图取不到 army=" + (army ?? "<null>") + " ⇒ 该格只有原 SDF/材质，无图");
            if (sdfSprite == null) Debug.LogWarning(Tag + "[DEGRADED] 卡背 SDF 图取不到 army=" + (army ?? "<null>"));

            // 🆕 BN3 黑屏修好后的白块修复：原生参考骨架把 Cardback Shadow SDF 的 Image.m_Material 导成了 D4 近似 `Card Backs SDF.mat`
            // （shader=URP/Particles/Unlit + 空贴图 ⇒ 在 uGUI 里画成 348×452 的不透明白矩形，不是原版阴影）。
            // 原版那份材质 shader = `Everguild/FX/Card Highlight And Shadow`（原件在 D4 wf_shaders.bundle；D4 CardView.CardbackSdfMaterialBase()
            // 已按原版 `Card Backs SDF` 逐值建好基材质）。这里每格克隆一份、绑真 SDF 掩码 _MainTex + Noise，再交给原 uGUI Image.material；
            // 取不到原件 / env WF_BOOSTER_NATIVE_POC_SDF=0/hide/off ⇒ **明示降级隐藏** SDF 层（不画白块），卡背本体照常。
            bool wantSdfMat = BoosterNativePocRuntime.SdfMaterialEnabled;
            Material sdfBase = null;
            if (wantSdfMat && sdfTex != null)
            {
                try { sdfBase = CardView.CardbackSdfMaterialBase(); }
                catch (Exception e) { Debug.LogWarning(Tag + "[DEGRADED] Cardview.CardbackSdfMaterialBase 异常：" + e.GetType().Name + " " + e.Message); sdfBase = null; }
            }
            if (!wantSdfMat) Debug.Log(Tag + " SDF: WF_BOOSTER_NATIVE_POC_SDF=hide ⇒ Cardback Shadow SDF 整层隐藏（明示降级；只留原版卡背 Image）");
            else if (sdfBase == null || sdfBase.shader == null) Debug.LogWarning(Tag + "[DEGRADED] 原版 SDF shader `Everguild/FX/Card Highlight And Shadow` 取不到（sdfBase=" + (sdfBase != null) + "）⇒ 自动隐藏 Cardback Shadow SDF，不出白块");
            else Debug.Log(Tag + " SDF: base=CardView.CardbackSdfMaterialBase shader=" + sdfBase.shader.name + " supported=" + sdfBase.shader.isSupported + " queue=" + sdfBase.renderQueue
                            + " mask=" + sdfTex.name + " " + sdfTex.width + "x" + sdfTex.height + " kwR=" + sdfBase.IsKeywordEnabled("_ALPHACHANNEL_R") + " kwB=" + sdfBase.IsKeywordEnabled("_NOISE_CHANNEL_B"));

            for (int i = 0; i < 5; i++)
            {
                Transform content = _contents[i];
                if (content == null) continue;
                var vis = new Visibility();
                Transform cardUiTf = Child(content, "CardUI");
                if (cardUiTf == null) cardUiTf = FindDeep(content, "CardUI");
                vis.cardUi = cardUiTf != null ? cardUiTf.gameObject : null;
                Transform twoD = null, frontTf = null, backTf = null, sdfTf = null;
                if (cardUiTf != null)
                {
                    twoD = Child(cardUiTf, "2DCard");
                    if (twoD == null) twoD = FindDeep(cardUiTf, "2DCard");
                    vis.readyBadge = Obj(Child(cardUiTf, "Card Ready for level up"));
                    vis.newBadge = Obj(Child(cardUiTf, "New Card Badge"));
                    vis.banIcon = Obj(Child(cardUiTf, "Ban Icon"));
                }
                vis.twoDCard = Obj(twoD);
                if (twoD != null)
                {
                    frontTf = Child(twoD, "Front");
                    Transform backContainerTf = Child(twoD, "Cardback Container");
                    if (backContainerTf != null)
                    {
                        _backContainers[i] = backContainerTf.gameObject;
                        sdfTf = Child(backContainerTf, "Cardback Shadow SDF");
                        backTf = Child(backContainerTf, "Cardback");
                    }
                }
                _front[i] = Obj(frontTf);
                _cardbackSdfs[i] = sdfTf != null ? sdfTf.GetComponent<Image>() : null;
                _cardbacks[i] = backTf != null ? backTf.GetComponent<Image>() : null;
                _vis[i] = vis;

                // 与原版运行期实测一致：初始正面关、卡背容器开；New/Ban/LevelUp 角标由 SetRawCardData 关；CreatedByText inactive。
                if (vis.cardUi != null) vis.cardUi.SetActive(true);
                if (vis.twoDCard != null) vis.twoDCard.SetActive(true);
                if (_front[i] != null) _front[i].SetActive(false);
                if (_backContainers[i] != null) _backContainers[i].SetActive(true);
                if (vis.readyBadge != null) vis.readyBadge.SetActive(false);
                if (vis.newBadge != null) vis.newBadge.SetActive(false);
                if (vis.banIcon != null) vis.banIcon.SetActive(false);
                if (twoD != null)
                {
                    var created = Child(twoD, "CreatedByText"); if (created != null) created.gameObject.SetActive(false);
                }
                if (cardUiTf != null)
                {
                    var created2 = Child(cardUiTf, "CreatedByText"); if (created2 != null) created2.gameObject.SetActive(false);
                }
                if (_cardbacks[i] != null)
                {
                    _cardbacks[i].color = Color.white;
                    if (backSprite != null) { _cardbacks[i].sprite = backSprite; _cardbacks[i].type = Image.Type.Simple; _cardbacks[i].preserveAspect = false; }
                    _cardbacks[i].enabled = true;
                }
                string sdfState = "<no Image>";
                if (_cardbackSdfs[i] != null)
                {
                    var sdfImg = _cardbackSdfs[i];
                    if (wantSdfMat && sdfBase != null && sdfBase.shader != null && sdfTex != null)
                    {
                        // ⚠️ 每格一份 clone（共享会让五格抢同一张掩码）；_MainTex = 原版卡背 SDF 掩码；_Noise 由基材质绑 Noise Combined。
                        var m = new Material(sdfBase);
                        m.name = "BoosterNativePoC_CardBacksSDF_" + (i + 1);
                        m.mainTexture = sdfTex;
                        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", sdfTex);
                        try { var nz = CardArt.CardbackSdfNoise(); if (nz != null && m.HasProperty("_Noise")) m.SetTexture("_Noise", nz); } catch { }
                        m.EnableKeyword("_ALPHACHANNEL_R");
                        m.EnableKeyword("_NOISE_CHANNEL_B");
                        m.renderQueue = 3000;
                        _ownedSdfMats[i] = m;
                        sdfImg.color = Color.white;
                        if (sdfSprite != null) { sdfImg.sprite = sdfSprite; sdfImg.type = Image.Type.Simple; sdfImg.preserveAspect = false; }
                        sdfImg.material = m;
                        sdfImg.enabled = true;
                        sdfImg.gameObject.SetActive(true);
                        sdfState = "material=" + m.name + " shader=" + m.shader.name + " queue=" + m.renderQueue + " mainTex=" + (m.mainTexture != null ? m.mainTexture.name : "<null>") + " sprite=" + (sdfImg.sprite != null ? sdfImg.sprite.name : "<null>");
                    }
                    else
                    {
                        // 明示降级：不画 SDF 层。原生 Image 的错误 D4 近似材质会出白块，绝不保留 enabled。
                        sdfImg.enabled = false;
                        sdfImg.gameObject.SetActive(false);
                        sdfState = "HIDDEN(Material not used; wrong D4 Card Backs SDF.mat would draw opaque white) reason=" + (!wantSdfMat ? "env_hide" : (sdfTex == null ? "no_mask" : "no_original_shader"));
                    }
                }
                string cbState = _cardbacks[i] != null
                    ? ("sprite=" + (_cardbacks[i].sprite != null ? _cardbacks[i].sprite.name + " " + _cardbacks[i].sprite.rect.width + "x" + _cardbacks[i].sprite.rect.height : "<null>") + " mat=" + (_cardbacks[i].material != null ? _cardbacks[i].material.name : "<default>") + " rect=" + ((RectTransform)_cardbacks[i].transform).rect)
                    : "<no Image>";
                Debug.Log(Tag + " slot" + (i + 1) + " static: front=" + (_front[i] != null ? _front[i].activeSelf.ToString() : "<null>") + " backContainer=" + (_backContainers[i] != null ? _backContainers[i].activeSelf.ToString() : "<null>") + " cardback{" + cbState + "} sdf{" + sdfState + "}");
            }
        }

        static GameObject Obj(Component c) { return c != null ? c.gameObject : null; }
        static GameObject Obj(Transform t) { return t != null ? t.gameObject : null; }

        Sprite MakeSprite(Texture2D tex, string name)
        {
            if (tex == null) return null;
            try
            {
                var s = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                s.name = name + "_" + tex.name;
                for (int i = 0; i < _ownedSprites.Length; i++) if (_ownedSprites[i] == null) { _ownedSprites[i] = s; break; }
                return s;
            }
            catch (Exception e) { Debug.LogWarning(Tag + " Sprite.Create(" + tex.name + ") 异常：" + e.GetType().Name + " " + e.Message); return null; }
        }

        // ================================================================ 真 legacy Animation（根/五格）+ 提示

        void ConfigureAnimationsAndHints()
        {
            // Tap 提示：原生骨架带 TMPUGUI/I2 已剥；文字由 D4 词条写回，初始关（原版 OnEnable 关 discover；close 仅在翻完后出现，PoC 不翻）。
            ConfigureHint(_discoverTf, BoosterPackOpenWindow.DiscoverText);
            ConfigureHint(_closeTf, BoosterPackOpenWindow.CloseText);
            if (_discoverTf != null) _discoverTf.gameObject.SetActive(false);
            if (_closeTf != null) _closeTf.gameObject.SetActive(false);

            _rootAnim.playAutomatically = false;
            _rootAnim.wrapMode = WrapMode.ClampForever;
            int clips = _rootAnim.GetClipCount();
            var sb = new System.Text.StringBuilder();
            int seenClips = 0;
            foreach (AnimationState cs in _rootAnim)
            {
                if (cs == null) continue;
                if (seenClips > 0) sb.Append(",");
                sb.Append(cs.name).Append("(").Append(cs.length.ToString("F3")).Append(")");
                seenClips++;
            }
            Debug.Log(Tag + " rootAnimation clips[" + clips + "]=" + sb);

            // 原版 τ0：五格 `Card Idle` 已经在播（约 2/0/1/3/2 s 的错相）；这里在真正的槽节点上直接 Play，不再建隐藏代理骨架。
            for (int i = 0; i < 5; i++) StartIdle(i, InitialIdleTime[i], "boot");

            if (_stars != null)
            {
                try
                {
                    if (!_stars.isPlaying) _stars.Play(true);
                    Debug.Log(Tag + " stars: playing=" + _stars.isPlaying + " looping=" + _stars.main.loop + " count=" + _stars.particleCount
                              + " material=" + (_stars.GetComponent<ParticleSystemRenderer>() != null && _stars.GetComponent<ParticleSystemRenderer>().sharedMaterial != null ? _stars.GetComponent<ParticleSystemRenderer>().sharedMaterial.name : "<null>"));
                }
                catch (Exception e) { Debug.LogWarning(Tag + " stars 读取异常：" + e.Message); }
            }
            else Debug.LogWarning(Tag + "[DEGRADED] 原树里没有 Booster pack stars ParticleSystem");
        }

        static void ConfigureHint(Transform node, string text)
        {
            if (node == null) return;
            var tmp = node.GetComponent<TMPro.TextMeshProUGUI>();
            if (tmp == null) tmp = node.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
            if (tmp != null && !string.IsNullOrEmpty(text)) tmp.text = text;
        }

        void AttachWindowEvents()
        {
            if (_windowRoot == null) return;
            _windowEvents = _windowRoot.GetComponent<BoosterNativePocWindowEvents>();
            if (_windowEvents == null) _windowEvents = _windowRoot.AddComponent<BoosterNativePocWindowEvents>();
            _windowEvents.host = this;
            Debug.Log(Tag + " window events attached (AnimationEndEvent / CloseAnimaFinishEvent)");
        }

        // ================================================================ 原版 3D 卡包实物（复用 D4 已验证的 bundle 原件 + 全局类）

        void TryBuildPackVisual()
        {
            _packReady = false;
            string army = _window != null ? _window.Army : null;
            try
            {
                string prefabName;
                if (!BoosterPackAssets.TryGetPrefabForArmy(army, out prefabName))
                {
                    Debug.LogWarning(Tag + "[DEGRADED] 认不出阵营 `" + (army ?? "<null>") + "` 该用哪棵卡包实物 prefab ⇒ 本次只有窗口骨架/卡背，无包体 Open");
                    return;
                }
                _packPrefabName = prefabName;
                GameObject prefab;
                if (!BoosterPackAssets.TryGetPrefab(prefabName, out prefab) || prefab == null)
                {
                    Debug.LogWarning(Tag + "[DEGRADED] wf_boosters_extra 取不到 `" + prefabName + "` ⇒ 无包体 Open");
                    return;
                }
                // 关键差异 vs 旧窗：这里直接 Instantiate 到原版 RectTransform `Booster Animation Parent` 下（局部姿态用 prefab 原值，不套 1/108 世界 rig）。
                _packGo = Instantiate(prefab, _anchorTf, false);
                _packGo.name = "BoosterPackVisualItem(NativePoC)";
                SetLayerRec(_packGo, NativeLayer);
                _packRenderer = _packGo.GetComponent<MeshRenderer>();
                if (_packRenderer == null) _packRenderer = _packGo.GetComponentInChildren<MeshRenderer>(true);
                _packAnim = _packGo.GetComponent<Animation>();
                var item = _packGo.GetComponent<BoosterPackVisualItem>();
                if (item == null) item = _packGo.AddComponent<BoosterPackVisualItem>();
                _packItem = item;
                var texts = BoosterPackOpenWindow.EnsureArmyTexts(_packGo.transform);
                item.Bind(_packRenderer, texts, WindowSounds.BoosterOpenCue(army), BoosterPackOpenWindow.BoosterTermOf(army), BoosterPackOpenWindow.OriginalShakePresets());
                item.nativeStartHook = OnOriginalPackStart;          // 只改这一格：原 AnimationEvent StartCardAnimationEvent 转到本宿主，不再调旧窗 StartOpenAnimations
                item.Initialize(null, _window);                       // 原版：写阵营字 + 播 openBoosterPack 音 + 转交 shakePresets（旧窗的 _bursts 此时不 Update，PoC 不抖）
                _packReady = _packAnim != null && _packAnim.clip != null;
                if (_packReady && !_packAnim.isPlaying) _packAnim.Play();
                Debug.Log(Tag + " pack visual: prefab=`" + prefabName + "` active=" + _packGo.activeInHierarchy + " layer=" + _packGo.layer
                          + " renderer=" + (_packRenderer != null ? _packRenderer.GetType().Name + "/enabled=" + _packRenderer.enabled : "<null>")
                          + " anim=" + (_packAnim != null ? (_packAnim.clip != null ? _packAnim.clip.name + " len=" + _packAnim.clip.length.ToString("F4") + " playing=" + _packAnim.isPlaying + " auto=" + _packAnim.playAutomatically : "<clip null>") : "<no Animation>")
                          + " item[" + item.Dump() + "] localScale=" + _packGo.transform.localScale.ToString("F3") + " localPos=" + _packGo.transform.localPosition.ToString("F3"));
                // 原版包 prefab 的内层粒子由 root Animation 的 m_IsActive 曲线开关；这里只读记录初始 renderer 数。
                var rs = _packGo.GetComponentsInChildren<ParticleSystemRenderer>(true);
                int on = 0; for (int i = 0; i < rs.Length; i++) if (rs[i] != null && rs[i].enabled) on++;
                Debug.Log(Tag + " pack particles: systems=" + _packGo.GetComponentsInChildren<ParticleSystem>(true).Length + " renderers(enabled)=" + on + "/" + rs.Length);
            }
            catch (Exception e)
            {
                _packReady = false;
                Debug.LogError(Tag + "[DEGRADED] 卡包实物构建异常 " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace + " ⇒ 本次只有窗口骨架/卡背，无包体 Open");
            }
        }

        /// <summary>由 `BoosterPackVisualItem.StartCardAnimationEvent` 的 nativeStartHook 调（原版 clip t=2.0 AnimationEvent）。</summary>
        void OnOriginalPackStart()
        {
            try
            {
                Debug.Log(Tag + " event StartCardAnimationEvent(t=" + _t.ToString("F3") + "s, renderer=" + (_packRenderer != null ? _packRenderer.enabled.ToString() : "<null>") + ") ⇒ 原版 BoosterPackOpen");
                BeginOpen("pack_event");
            }
            catch (Exception e)
            {
                Debug.LogError(Tag + " OnOriginalPackStart 异常 " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
            }
        }

        // ================================================================ 原版窗口时间线（只有 Open → 落定；不接翻牌）

        void Update()
        {
            if (!_ready || _window == null) return;
            float dt = Time.deltaTime;
            _t += dt;

            // 可选 RT 自证（默认关）：包显形段 t≈0.35s 与落定后各抓一张临时相机的像素；不改变屏幕输出路径。
            if (_rtProbeEnabled)
            {
                if (!_rtBootProbed && _t >= 0.35f) { _rtBootProbed = true; ProbeCameraToRt("boot_t" + _t.ToString("F2")); }
                if (_openDone && !_rtLandProbed)
                {
                    if (_landedProbeT <= 0f) _landedProbeT = _t;
                    if (_t - _landedProbeT >= 0.15f) { _rtLandProbed = true; ProbeCameraToRt("landed_t" + _t.ToString("F2")); }
                }
            }

            // PoC 测试退出口（非原版行为，只为实机录完一片能回商店）：Esc 或右键 ⇒ 复用现役 facade 的 CloseFromTap→Close（含关窗音/摘表/ShowPreviousWindow）。
            // 原版 `Tap to close` 只在五张全翻后出现；本 PoC 没接翻牌，所以不伪装那张提示，仅留这个开发热键。
            if (_t > 0.25f && (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)))
            {
                Debug.Log(Tag + " PoC exit hotkey (Esc/右键) t=" + _t.ToString("F3") + "s openDone=" + _openDone + " ⇒ facade.CloseFromTap()");
                _ready = false;
                if (_window != null) _window.CloseFromTap();
                return;
            }

            if (!_openRequested)
            {
                float eventAt = _packReady ? PackEventFallback : 0.15f;
                if (_t >= eventAt)
                {
                    if (!_fallbackWarned)
                    {
                        _fallbackWarned = true;
                        Debug.LogWarning(Tag + " pack_event 未在 " + eventAt.ToString("F2") + "s 内到达（packReady=" + _packReady + "）⇒ 计时兜底调 BeginOpen（原版走包 clip t=2.0 的 AnimationEvent）");
                    }
                    BeginOpen("timer_fallback");
                }
            }
            else if (!_openDone)
            {
                _openT += dt;
                // 先让 legacy AnimationEvent 在 clip 末帧派发；只在其后 0.15s 仍没来才计时兜底（BN1 旧阈值=OpenDuration 同帧抢先，误记 why=timer）。
                if (_openT >= OpenDuration + OpenEventGrace) HandleOpenEnd("timer");
            }

            if (_openDone && !_helperShown)
            {
                _idleSinceOpenDone += dt;
                if (_idleSinceOpenDone >= HelpDelay && _discoverTf != null)
                {
                    _discoverTf.gameObject.SetActive(true);
                    _helperShown = true;
                    Debug.Log(Tag + " Tap to discover 显示（落定后静置 " + _idleSinceOpenDone.ToString("F2") + "s；原版 timeToShowHelpText=10）");
                }
            }
        }

        void BeginOpen(string why)
        {
            if (_openRequested) return;
            _openRequested = true;
            _openT = 0f;
            // 原版 BoosterPackOpen()：windowAnimation.Play() + backgroundAnimation.Play("Booster Window - Background Shake On Open")
            if (_bgAnim != null)
            {
                try
                {
                    bool bgOk = _bgAnim.Play(BgShakeClip, PlayMode.StopSameLayer);
                    var bst = _bgAnim[BgShakeClip];
                    Debug.Log(Tag + " bg shake clip: play=" + bgOk + " " + (bst != null ? bst.name + " len=" + bst.length.ToString("F4") : "<state null>"));
                }
                catch (Exception e) { Debug.LogWarning(Tag + " bg shake Play 异常：" + e.Message); }
            }
            // 原版实验：t2.04 五格 Card Idle 同拍停并重置，然后由根 clip 接管槽位姿。
            for (int i = 0; i < 5; i++)
            {
                if (_slotAnim[i] != null) { try { _slotAnim[i].Stop(); } catch { } }
                ResetContent(i);
            }
            bool played = false;
            AnimationState st = null;
            try { played = _rootAnim.Play(OpenClip, PlayMode.StopSameLayer); st = _rootAnim[OpenClip]; }
            catch (Exception e) { Debug.LogWarning(Tag + " root Animation.Play(" + OpenClip + ") 异常：" + e.Message); }
            if (played && st != null)
            {
                st.wrapMode = WrapMode.ClampForever;
                st.speed = 1f;
                Debug.Log(Tag + " OPEN_BEGIN why=" + why + " t=" + _t.ToString("F3") + "s clip=`" + st.name + "` len=" + st.length.ToString("F4") + " rootAnim.playing=" + _rootAnim.isPlaying + " renderer.enabled=" + (_packRenderer != null ? _packRenderer.enabled.ToString() : "<null>"));
            }
            else
            {
                Debug.LogWarning(Tag + " root Animation 找不到 `" + OpenClip + "`（played=" + played + " state=" + (st != null) + "；原生骨架的 .anim 引用/导入未就绪）⇒ 槽位不会动，计时收尾仅打日志");
            }
        }

        void ResetContent(int i)
        {
            var c = _contents[i];
            if (c == null) return;
            c.localPosition = Vector3.zero;
            c.localRotation = Quaternion.identity;
            c.localScale = Vector3.one;
        }

        /// <summary>由 BoosterNativePocWindowEvents 转来的 legacy AnimationEvent。</summary>
        public void OnAnimationEvent(string eventName)
        {
            if (!_ready) return;
            switch (eventName)
            {
                case "AnimationEndEvent":
                    if (_openRequested && !_openDone) HandleOpenEnd("event");
                    break;
                case "CloseAnimaFinishEvent":
                    Debug.Log(Tag + " event CloseAnimaFinishEvent t=" + _t.ToString("F3") + "s（PoC 未启用关闭时间线）");
                    break;
            }
        }

        void HandleOpenEnd(string why)
        {
            if (_openDone) return;
            _openDone = true;
            _idleSinceOpenDone = 0f;
            float at = _openT;
            if (why == "timer" && _rootAnim != null)
            {
                try { _rootAnim.Sample(); } catch { }
            }
            Debug.Log(Tag + " OPEN_DONE why=" + why + " t=" + _t.ToString("F3") + "s openT=" + at.ToString("F3") + "s rootAnim.playing=" + (_rootAnim != null && _rootAnim.isPlaying));
            // 原版 AnimationEndEvent：五格 ChangeState(2) 可交互；之后 Card Idle 从 0 重新循环做 Content 微晃。
            for (int i = 0; i < 5; i++)
            {
                ResetContent(i);
                StartIdle(i, 0f, "landed");
                RectTransform rt = _slots[i] as RectTransform;
                Debug.Log(Tag + " LANDED slot" + (i + 1) + " anchored=" + (rt != null ? rt.anchoredPosition.ToString("F2") : "<no RT>") + " scale=" + (_slots[i] != null ? _slots[i].localScale.ToString("F2") : "<null>")
                          + " worldPos=" + (_slots[i] != null ? _slots[i].position.ToString("F2") : "<null>") + " idle=" + (_slotAnim[i] != null && _slotAnim[i].isPlaying));
            }
            if (_packRenderer != null) Debug.Log(Tag + " after-landing pack renderer.enabled=" + _packRenderer.enabled + " packAnim.playing=" + (_packAnim != null && _packAnim.isPlaying));
        }

        void StartIdle(int i, float offset, string why)
        {
            var a = _slotAnim[i];
            if (a == null) return;
            try
            {
                a.playAutomatically = false;
                a.wrapMode = WrapMode.Loop;
                bool played = a.Play(IdleClip, PlayMode.StopSameLayer);
                var st = a[IdleClip];
                if (!played || st == null)
                {
                    Debug.LogWarning(Tag + " slot" + (i + 1) + " Animation 找不到 `" + IdleClip + "`（played=" + played + " state=" + (st != null) + "）⇒ 该格无 Idle 微晃（why=" + why + "）");
                    return;
                }
                st.wrapMode = WrapMode.Loop;
                st.speed = 1f;
                st.time = Mathf.Repeat(offset, IdleDuration);
                if (why == "boot")
                {
                    Debug.Log(Tag + " idle slot" + (i + 1) + " clip=`" + st.name + "` len=" + st.length.ToString("F3") + " time=" + st.time.ToString("F3") + " playing=" + a.isPlaying + " content=" + (_contents[i] != null ? _contents[i].name : "<null>"));
                }
            }
            catch (Exception e) { Debug.LogWarning(Tag + " slot" + (i + 1) + " idle Play 异常：" + e.Message); }
        }

        // ================================================================ 黑屏自证诊断（只读；不影响旧窗）

        void LogRenderDiagnostics(string when)
        {
            try
            {
                int layer31 = 0, otherLayer = 0;
                var all = _windowRoot != null ? _windowRoot.GetComponentsInChildren<Transform>(true) : new Transform[0];
                for (int i = 0; i < all.Length; i++) { if (all[i].gameObject.layer == NativeLayer) layer31++; else otherLayer++; }
                var graphics = _windowRoot != null ? _windowRoot.GetComponentsInChildren<Graphic>(true) : new Graphic[0];
                int gTotal = graphics.Length, gEnabled = 0, gActive = 0, gRay = 0, imgTotal = 0, imgEnabled = 0, tmpEnabled = 0;
                for (int i = 0; i < graphics.Length; i++)
                {
                    var g = graphics[i]; if (g == null) continue;
                    if (g is Image) imgTotal++;
                    if (g.enabled) { gEnabled++; if (g is Image) imgEnabled++; if (g is TMPro.TMP_Text) tmpEnabled++; }
                    if (g.gameObject.activeInHierarchy) gActive++;
                    if (g.raycastTarget) gRay++;
                }
                var crs = _windowRoot != null ? _windowRoot.GetComponentsInChildren<CanvasRenderer>(true) : new CanvasRenderer[0];
                int crTotal = crs.Length, crCull = 0, crAlphaPos = 0; float crAlphaMax = 0f;
                for (int i = 0; i < crs.Length; i++)
                {
                    var cr = crs[i]; if (cr == null) continue;
                    if (cr.cull) crCull++;
                    float a = cr.GetAlpha(); if (a > 0.001f) crAlphaPos++; if (a > crAlphaMax) crAlphaMax = a;
                }
                string cmr = "<none>", uadInfo = "<none>";
                try
                {
                    var c = Camera.main;
                    if (c != null) cmr = c.name + "/depth=" + c.depth + "/enabled=" + c.enabled + "/ortho=" + c.orthographic + "/mask=" + c.cullingMask + "/clear=" + c.clearFlags + "/target=" + (c.targetTexture != null ? c.targetTexture.name : "<screen>");
                }
                catch { }
                try
                {
                    var d = _cam != null ? _cam.GetComponent<UniversalAdditionalCameraData>() : null;
                    if (d != null) uadInfo = d.GetType().FullName + "/renderType=" + d.renderType + "/post=" + d.renderPostProcessing + "/shadows=" + d.renderShadows + "/depthOpt=" + d.requiresDepthOption + "/renderer=" + (d.scriptableRenderer != null ? d.scriptableRenderer.GetType().Name : "<null>") + "/volumeMask=" + d.volumeLayerMask;
                }
                catch (Exception e) { uadInfo = "<err " + e.GetType().Name + ": " + e.Message + ">"; }
                string canvasInfo = "<none>";
                try
                {
                    if (_canvas != null)
                    {
                        canvasInfo = "enabled=" + _canvas.enabled + " isRootCanvas=" + _canvas.isRootCanvas + " renderMode=" + _canvas.renderMode + " pixelRect=" + _canvas.pixelRect + " scaleFactor=" + _canvas.scaleFactor.ToString("F4")
                                     + " worldCamera=" + (_canvas.worldCamera != null ? _canvas.worldCamera.name : "<null>") + " targetDisplay=" + _canvas.targetDisplay + " overrideSorting=" + _canvas.overrideSorting + " sortingOrder=" + _canvas.sortingOrder + " layer=" + _canvas.gameObject.layer;
                    }
                }
                catch (Exception e) { canvasInfo = "<err " + e.GetType().Name + ": " + e.Message + ">"; }
                string camInfo = "<null>";
                try
                {
                    if (_cam != null) camInfo = "name=" + _cam.name + " enabled=" + _cam.enabled + " targetTexture=" + (_cam.targetTexture != null ? _cam.targetTexture.name : "<screen>") + " pixel=" + _cam.pixelWidth + "x" + _cam.pixelHeight + " pos=" + _cam.transform.position.ToString("F3") + " fwd=" + _cam.transform.forward.ToString("F2") + " fov=" + _cam.fieldOfView + " depth=" + _cam.depth + " mask=" + _cam.cullingMask + " clear=" + _cam.clearFlags + " bg=" + _cam.backgroundColor + " near=" + _cam.nearClipPlane + " far=" + _cam.farClipPlane + " HDR=" + _cam.allowHDR + " rect=" + _cam.rect;
                }
                catch { }
                Debug.Log(Tag + " DIAG[" + when + "] canvas{" + canvasInfo + "} cam{" + camInfo + "} uad{" + uadInfo + "} main{" + cmr + "}"
                          + " tree{transforms=" + all.Length + " layer" + NativeLayer + "=" + layer31 + " other=" + otherLayer + " graphics=" + gTotal + " enabled=" + gEnabled + " active=" + gActive + " raycast=" + gRay + " images=" + imgEnabled + "/" + imgTotal + " tmpEnabled=" + tmpEnabled
                          + " canvasRenderers=" + crTotal + " alpha>0=" + crAlphaPos + " cull=" + crCull + " alphaMax=" + crAlphaMax.ToString("F3") + "}}"
                          + " renderpipeline=" + (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null ? UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.GetType().Name : "<builtin>"));
            }
            catch (Exception e) { Debug.LogWarning(Tag + " DIAG 异常：" + e.GetType().Name + " " + e.Message); }
        }

        /// <summary>把当前相机临时渲进小 RT 并读回中心/四角/均值；只在 WF_BOOSTER_NATIVE_POC_RT=1 时由 Update 调一次/两次。</summary>
        void ProbeCameraToRt(string label)
        {
            RenderTexture rt = null; Texture2D tex = null; RenderTexture prevActive = RenderTexture.active; RenderTexture prevTarget = null;
            try
            {
                if (_cam == null) { Debug.LogWarning(Tag + " RT[" + label + "] 无相机"); return; }
                int w = 320, h = 180;
                rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
                rt.name = "BoosterNativePocProbeRT"; rt.Create();
                prevTarget = _cam.targetTexture;
                _cam.targetTexture = rt;
                _cam.Render();
                RenderTexture.active = rt;
                tex = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(false, false);
                RenderTexture.active = prevActive;
                _cam.targetTexture = prevTarget;
                Color32[] px = tex.GetPixels32();
                Color32 center = px[(h / 2) * w + w / 2];
                Color32 tl = px[(h - 2) * w + 2], tr = px[(h - 2) * w + w - 3], bl = px[1 * w + 2], br = px[1 * w + w - 3];
                double sr = 0, sg = 0, sb = 0, sa = 0; int nonBlack = 0;
                for (int i = 0; i < px.Length; i++) { sr += px[i].r; sg += px[i].g; sb += px[i].b; sa += px[i].a; if (px[i].r + px[i].g + px[i].b > 6) nonBlack++; }
                double n = px.Length;
                Debug.Log(Tag + " RT[" + label + "] " + w + "x" + h + " targetRestored=" + (_cam.targetTexture == prevTarget) + " mean=(" + (sr / n).ToString("F1") + "," + (sg / n).ToString("F1") + "," + (sb / n).ToString("F1") + "," + (sa / n).ToString("F1") + ")"
                          + " center=" + Fmt(center) + " TL=" + Fmt(tl) + " TR=" + Fmt(tr) + " BL=" + Fmt(bl) + " BR=" + Fmt(br) + " nonBlack=" + nonBlack + "/" + px.Length + " mode=" + _canvas.renderMode);
            }
            catch (Exception e)
            {
                Debug.LogWarning(Tag + " RT[" + label + "] 异常 " + e.GetType().Name + ": " + e.Message);
                try { if (_cam != null) _cam.targetTexture = prevTarget; } catch { }
                try { RenderTexture.active = prevActive; } catch { }
            }
            finally
            {
                try { if (tex != null) Destroy(tex); } catch { }
                try { if (rt != null) { rt.Release(); Destroy(rt); } } catch { }
            }
        }

        static string Fmt(Color32 c) { return "(" + c.r + "," + c.g + "," + c.b + "," + c.a + ")"; }

        void LogBootSummary()
        {
            try
            {
                var all = _windowRoot.GetComponentsInChildren<Transform>(true);
                int images = 0, tmps = 0, anims = 0, canvases = 0, crs = 0, ps = 0, psrs = 0, sgs = 0, missing = 0;
                for (int i = 0; i < all.Length; i++)
                {
                    var t = all[i];
                    images += t.GetComponents<Image>().Length;
                    tmps += t.GetComponents<TMPro.TMP_Text>().Length;
                    anims += t.GetComponents<Animation>().Length;
                    canvases += t.GetComponents<Canvas>().Length;
                    crs += t.GetComponents<CanvasRenderer>().Length;
                    ps += t.GetComponents<ParticleSystem>().Length;
                    psrs += t.GetComponents<ParticleSystemRenderer>().Length;
                    sgs += t.GetComponents<UnityEngine.Rendering.SortingGroup>().Length;
                    var ms = t.GetComponents<MonoBehaviour>();
                    for (int k = 0; k < ms.Length; k++) if (ms[k] == null) missing++;
                }
                Debug.Log(Tag + " BOOT_OK source=" + _prefabSource + " transforms=" + all.Length + " images=" + images + " tmp=" + tmps + " animations=" + anims + " canvases=" + canvases
                          + " canvasRenderers=" + crs + " particleSystems=" + ps + " psRenderers=" + psrs + " sortingGroups=" + sgs + " missingScripts=" + missing
                          + " packReady=" + _packReady + " packPrefab=" + _packPrefabName);
                Debug.Log(Tag + " DEGRADED_SCOPE: face=original card back Image only (no original front card UI behaviour); flip=none; cameraShake=stored only not applied; originalCloseClip=none(only debug Esc/right-click via facade.CloseFromTap); gradient=UICorners approx; click/hover=false");
                LogRenderDiagnostics("boot-done");
            }
            catch (Exception e) { Debug.LogWarning(Tag + " LogBootSummary 异常：" + e.Message); }
        }
    }
}
