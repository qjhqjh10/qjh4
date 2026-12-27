// BoosterOriginalClips.cs — 会话459（2026-12-28）：开包窗直接采样**原版导出的 AnimationClip**。
//
// 背景：`Assets/WarpforgeVFX/Animations/Booster *.anim` 是 `BoosterPackExporter` 从原版 `bundle_menus_assets_all`
//   的 AnimationClip 逐曲线重建的原件（m_Legacy=1）。以前 `BoosterPackAnim` / `BoosterPackOpenWindow` 把它们再抄成人肉采样表
//   （Open 位移逐键 Hermite、Idle 0.25 s 线性采样、翻牌 yaw 30 Hz 线性 + 近似 squash/jitter）。会话459 起改为：
//   把这 6 份 .anim 原样放进 `Resources/BoosterAnim/`，运行时 `Resources.Load<AnimationClip>` → 在**隐藏的代理骨架**上用
//   `AnimationClip.SampleAnimation` 让 Unity 自己按原始关键帧/切线求值，再把值映射到本窗的绝对 px 渲染节点。
//
// 为什么用代理骨架而不是把 clip 直接挂到渲染节点：
//   原 clip 的 path 按原版 prefab 烘焙（`Booster Animation Parent/Cards/CardInBoosterPack UI 1..5`、`Content`），
//   原节点 scale = 0.87626 / 151，而本窗渲染节点是 scale 1 的绝对 px 布局。代理骨架完全照原版层级/名字建（Root 下同名路径），
//   clip 的 localScale=151、anchoredPosition 卡单位等全部原样得到；调用方只做已有换算：slot scale ÷151、anchored × AnchorScale/×CardK → px。
//   ⛔ 不改原 `.anim`，不把代理骨架挂进 Canvas；取不到 clip / SampleAnimation 抛错 ⇒ 返回 false，调用方保留原采样表兜底并出声。
//
// 资源副本（与 `Assets/WarpforgeVFX/Animations/` 原件逐字节一致）：
//   Booster Window Open · Booster Window Close · Booster Opening - Card Idle ·
//   Booster Opening - Card Open Normal / Rare / Legendary（卡片翻牌的 3 档）。
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CardPresentation
{
    /// <summary>原版开包动画 clip 的直接采样口（仅主线程；静态代理骨架懒建一次，不销毁、不进 Canvas）。</summary>
    public static class BoosterOriginalClips
    {
        public const string ResourceDir = "BoosterAnim/";
        static bool _initTried;
        static AnimationClip _open, _close, _idle;
        static readonly AnimationClip[] _flip = new AnimationClip[3];
        static GameObject _windowRig, _cardRig;
        static Transform _cardsTf;
        static RectTransform[] _slots;
        static RectTransform _content;
        static bool _failOpen, _failClose, _failIdle;
        static readonly bool[] _failFlip = new bool[3];
        static bool _logOpen, _logClose, _logIdle;
        static readonly bool[] _logFlip = new bool[3];

        /// <summary>自检/诊断：6 份 clip 实际加载到几份（0..6）。</summary>
        public static int LoadedClips
        {
            get
            {
                Ensure();
                int n = 0;
                if (_open != null) n++; if (_close != null) n++; if (_idle != null) n++;
                for (int i = 0; i < 3; i++) if (_flip[i] != null) n++;
                return n;
            }
        }

        static RectTransform Child(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.hideFlags = HideFlags.HideAndDontSave;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        static void Ensure()
        {
            if (_initTried) return;
            _initTried = true;
            try
            {
                _open = Resources.Load<AnimationClip>(ResourceDir + "Booster Window Open");
                _close = Resources.Load<AnimationClip>(ResourceDir + "Booster Window Close");
                _idle = Resources.Load<AnimationClip>(ResourceDir + "Booster Opening - Card Idle");
                _flip[0] = Resources.Load<AnimationClip>(ResourceDir + "Booster Opening - Card Open Normal");
                _flip[1] = Resources.Load<AnimationClip>(ResourceDir + "Booster Opening - Card Open Rare");
                _flip[2] = Resources.Load<AnimationClip>(ResourceDir + "Booster Opening - Card Open Legendary");

                // 原版窗口动画代理：Root → Booster Animation Parent → Cards → CardInBoosterPack UI 1..5
                _windowRig = new GameObject("WfBoosterClipRig_Window", typeof(RectTransform));
                _windowRig.hideFlags = HideFlags.HideAndDontSave;
                var bp = Child(_windowRig.transform, "Booster Animation Parent");
                var cards = Child(bp, "Cards");
                _cardsTf = cards;
                _slots = new RectTransform[5];
                for (int i = 0; i < 5; i++) _slots[i] = Child(cards, "CardInBoosterPack UI " + (i + 1));

                // 卡面动画代理：Root → Content（原版 Card Open * / Card Idle 的曲线 path 都是 Content）
                _cardRig = new GameObject("WfBoosterClipRig_Card", typeof(RectTransform));
                _cardRig.hideFlags = HideFlags.HideAndDontSave;
                _content = Child(_cardRig.transform, "Content");

                Debug.Log("[BoosterClip] 原版 AnimationClip 资源载入 " + LoadedClips + "/6：open=" + (_open != null) + " close=" + (_close != null)
                    + " idle=" + (_idle != null) + " flip=" + (_flip[0] != null) + "/" + (_flip[1] != null) + "/" + (_flip[2] != null));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BoosterClip] 初始化原版 clip 代理骨架异常：" + e.GetType().Name + " " + e.Message);
            }
        }

        static int Clamp(int slot) { return slot < 0 ? 0 : (slot > 4 ? 4 : slot); }

        // ---------------------------------------------------------------- ① Booster Window Open / Close（共用窗口代理）

        /// <summary>让 Unity 按原版 `Booster Window Open.anim` 求值到时刻 <paramref name="t"/>。成功后可读 Open* 系列。</summary>
        public static bool SampleWindowOpen(float t)
        {
            Ensure();
            if (_open == null || _failOpen || _windowRig == null) return false;
            try
            {
                _open.SampleAnimation(_windowRig, t);
                if (!_logOpen)
                {
                    _logOpen = true;
                    Debug.Log("[BoosterClip] 直接采样原版 AnimationClip `Booster Window Open` t=" + t.ToString("F4")
                        + " · slot1 anchored=" + _slots[0].anchoredPosition.ToString("F2") + " scale=" + _slots[0].localScale.ToString("F2"));
                }
                return true;
            }
            catch (Exception e)
            {
                _failOpen = true;
                Debug.LogWarning("[BoosterClip] 采样 `Booster Window Open` 失败 ⇒ 回退采样表：" + e.GetType().Name + " " + e.Message);
                return false;
            }
        }

        public static Vector2 OpenSlotAnchored(int slot) { Ensure(); return _slots != null ? _slots[Clamp(slot)].anchoredPosition : Vector2.zero; }
        public static Vector3 OpenSlotScale(int slot) { Ensure(); return _slots != null ? _slots[Clamp(slot)].localScale : Vector3.one; }
        public static Quaternion OpenSlotRotation(int slot) { Ensure(); return _slots != null ? _slots[Clamp(slot)].localRotation : Quaternion.identity; }
        /// <summary>原版 clip 的 `Cards.m_IsActive` 曲线（前 1/60 s 关）。</summary>
        public static bool OpenCardsActive { get { Ensure(); return _cardsTf != null && _cardsTf.gameObject.activeSelf; } }

        /// <summary>让 Unity 按原版 `Booster Window Close.anim` 求值到时刻 <paramref name="t"/>。</summary>
        public static bool SampleWindowClose(float t)
        {
            Ensure();
            if (_close == null || _failClose || _windowRig == null) return false;
            try
            {
                _close.SampleAnimation(_windowRig, t);
                if (!_logClose)
                {
                    _logClose = true;
                    Debug.Log("[BoosterClip] 直接采样原版 AnimationClip `Booster Window Close` t=" + t.ToString("F4")
                        + " · slot1 anchored=" + _slots[0].anchoredPosition.ToString("F2") + " slot5=" + _slots[4].anchoredPosition.ToString("F2"));
                }
                return true;
            }
            catch (Exception e)
            {
                _failClose = true;
                Debug.LogWarning("[BoosterClip] 采样 `Booster Window Close` 失败 ⇒ 回退采样表：" + e.GetType().Name + " " + e.Message);
                return false;
            }
        }

        public static Vector2 CloseSlotAnchored(int slot) { Ensure(); return _slots != null ? _slots[Clamp(slot)].anchoredPosition : Vector2.zero; }
        public static Vector3 CloseSlotScale(int slot) { Ensure(); return _slots != null ? _slots[Clamp(slot)].localScale : Vector3.one; }

        // ---------------------------------------------------------------- ② 翻牌 / Idle（共用 Content 代理）

        /// <summary>按原版 `Booster Opening - Card Open Normal/Rare/Legendary.anim` 求值。返回 Content 的 anchoredPosition(卡单位) / localRotation / localScale。</summary>
        public static bool SampleFlip(BoosterFlipKind kind, float t, out Vector2 anchored, out Quaternion rotation, out Vector3 scale)
        {
            anchored = Vector2.zero; rotation = Quaternion.identity; scale = Vector3.one;
            Ensure();
            int k = (int)kind; if (k < 0 || k > 2) k = 0;
            if (_flip[k] == null || _failFlip[k] || _cardRig == null) return false;
            try
            {
                // 每次从出厂位姿起采样，避免上一张卡/上一帧的代理残值。
                _content.localScale = Vector3.one; _content.localRotation = Quaternion.identity; _content.anchoredPosition = Vector2.zero;
                _flip[k].SampleAnimation(_cardRig, t);
                anchored = _content.anchoredPosition; rotation = _content.localRotation; scale = _content.localScale;
                if (!_logFlip[k])
                {
                    _logFlip[k] = true;
                    Debug.Log("[BoosterClip] 直接采样原版 AnimationClip `" + _flip[k].name + "` t=" + t.ToString("F4")
                        + " · pos=" + anchored.ToString("F4") + " euler=" + rotation.eulerAngles.ToString("F1") + " scale=" + scale.ToString("F3"));
                }
                return true;
            }
            catch (Exception e)
            {
                _failFlip[k] = true;
                Debug.LogWarning("[BoosterClip] 采样 `" + (_flip[k] != null ? _flip[k].name : "flip") + "` 失败 ⇒ 回退采样表：" + e.GetType().Name + " " + e.Message);
                return false;
            }
        }

        /// <summary>按原版 `Booster Opening - Card Idle.anim`（8 s Loop）求值。返回 Content 的 anchoredPosition(卡单位) / localRotation / localScale。</summary>
        public static bool SampleIdle(float t, out Vector2 anchored, out Quaternion rotation, out Vector3 scale)
        {
            anchored = Vector2.zero; rotation = Quaternion.identity; scale = Vector3.one;
            Ensure();
            if (_idle == null || _failIdle || _cardRig == null) return false;
            try
            {
                float tt = Mathf.Repeat(t, 8f);
                // Idle clip 只动旋转与 anchoredPosition；先把手性归零，别把上一次翻牌代理残留的 -1 镜像/压扁带进来。
                _content.localScale = Vector3.one; _content.localRotation = Quaternion.identity; _content.anchoredPosition = Vector2.zero;
                _idle.SampleAnimation(_cardRig, tt);
                anchored = _content.anchoredPosition; rotation = _content.localRotation; scale = _content.localScale;
                if (!_logIdle)
                {
                    _logIdle = true;
                    Debug.Log("[BoosterClip] 直接采样原版 AnimationClip `" + _idle.name + "` t=" + tt.ToString("F3")
                        + " · pos=" + anchored.ToString("F4") + " euler=" + rotation.eulerAngles.ToString("F1"));
                }
                return true;
            }
            catch (Exception e)
            {
                _failIdle = true;
                Debug.LogWarning("[BoosterClip] 采样 `Booster Opening - Card Idle` 失败 ⇒ 回退采样表：" + e.GetType().Name + " " + e.Message);
                return false;
            }
        }
    }
}
