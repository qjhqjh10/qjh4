// B474_BattleSwapOrder_Assert.cs — 会话474 · **战斗**卡片展示窗「相关卡换位」的**第一帧层级 / 槽位 / 着色起点**断言
//
// 承接会话473（菜单窗 `Shell/CardDetailPopup.SwapToFront` 已改，`Editor/B473_SwapOrder_Assert.cs` 钉着）：
// 交接473 §一/§四 明确「战斗窗 `Battle/CardDisplayWindow.cs` 同款旧时序仍未改」。本件把它改成同一时序后钉住：
//   · 原版 `d:/2/tools/decomp_full/CardDisplayWindow__ChangeCardPosition.c`（两扇窗共用同一脚本，只读）：
//     ① `BasicCardUI__SetImageOverDraw(旧前台, 0)` → `SetImageOverDraw(被点卡, 它的 useOverDraw)`；
//     ② `DOTween.Sequence()` + 六条位姿补间 `Join`（时长 `relatedCardSwapTime` 0.25 s，OutQuad）；
//     ③ 🔴 **同一个同步调用里**（⛔ 不是 `OnComplete`）：`GetSiblingIndex(a)` / `GetSiblingIndex(b)` → `a.SetSiblingIndex(旧b)` /
//        `b.SetSiblingIndex(旧a)` 两两互换（反编译 :182-199）；
//     ④ 紧接着对 b、a 各起一条着色补间：b → 前台白 (1,1,1,1)，a → `cardInBackGroundColorTint` (0.65,0.65,0.65,1)
//        （反编译 :203-221 两条 vtable+600）；
//     ⑤ 补间跑完才 `OnComplete` → `CardSwapFinished`（只做 `SetCardLore(新前台)` / `SetCardVoiceOver(新前台)`，反编译 :18-19）。
//   · D4 等价物（`Battle/CardDisplayWindow.SwapToFront`）：六条位姿补间 = 两条 `CardView.TweenPose(…, OutQuad)`；
//     本窗各格挂在同一父 `_cards` 下 ⇒ sibling 真的两两互换；前后还由**显式 renderQueue** 决定 ⇒ 同步段再
//     `_slotDefs[0] ⇄ _slotDefs[idx]`、`SlotViews[0] ⇄ SlotViews[idx]`、`CardFan.ApplyQueues(SlotViews, SlotCount, QCardBase)`（排在 `TweenTint` 之前：
//     `StampQueue` 会换材质克隆，起步色必须写在新队列那份上）。`FinishSwap`（OnComplete）只剩收尾 + `_swapSeq` 代次幂等闸。
//
// 判绿红：`grep "^\[B474SWAP\]"`；末尾 `B474 战斗窗换位层级 合计：✓ N / ✗ M`。
// 用法（⚠️ 要主对话跑 —— 子代理不许 `-executeMethod`，也⛔ 不跑 Unity）：
//   unset ELECTRON_RUN_AS_NODE && "D:/Unity/Hub/Editor/6000.3.23f1/Editor/Unity.exe" -batchmode -quit \
//     -projectPath "D:\4\Unity\MyGame" -executeMethod B474_BattleSwapOrder_Assert.Run -logFile -
// ⚠️ 本宿主自包含：`LayoutSpace.Cam` 为空时自带一台相机（口径同 `Editor/NodeDump.BuildCameraOnly`：正交 / DesignAspect / `LayoutSpace.Apply`），
//    再 `CardDisplayWindow.Create(null)`；收尾销毁窗 / 世界壳 / 相机 / 本次新建的 HudCanvas 根并恢复静态开关。
// ⚠️ 真 Player 的 hover/观感、既有大组（`BattleScene` / `CardFaceAssertE5`）仍由主对话实跑；本件只验本时序与状态。
using System;
using System.Collections.Generic;
using System.IO;
using DG.Tweening;
using UnityEngine;
using RuleEngine;
using CardPresentation;
using WarpforgeVFX;

public static class B474_BattleSwapOrder_Assert
{
    const string Tag = "[B474SWAP] ";
    static int _pass, _fail;
    public static int Pass { get { return _pass; } }
    public static int Fail { get { return _fail; } }

    static void Check(bool ok, string msg)
    {
        if (ok) { _pass++; Debug.Log(Tag + "PASS " + msg); }
        else { _fail++; Debug.LogError(Tag + "FAIL " + msg); }
    }

    static void Near(float got, float want, float tol, string msg)
    {
        Check(Mathf.Abs(got - want) <= tol, msg + $"（实得 {got:F4} · 期望 {want:F4} ± {tol:F4}）");
    }

    /// <summary>一格卡**卡面各层**的队列区间（全部 `MeshRenderer.sharedMaterial.renderQueue`；卡内所有卡面层应同属本格那一段 ⇒ `mn == mx`）。
    /// ⚠️ 排除 `ImageQuad`（`CardDisplayEffects` 光效图件不是卡面层；战斗窗今天不建光效层，仍照 B473 口径排除以免将来误伤）。</summary>
    static bool QueueSpan(CardView v, out int mn, out int mx)
    {
        mn = int.MaxValue; mx = int.MinValue;
        if (v == null) return false;
        int n = 0;
        foreach (var mr in v.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (mr == null || mr.sharedMaterial == null) continue;
            if (mr.GetComponent<ImageQuad>() != null) continue;
            int q = mr.sharedMaterial.renderQueue;
            if (q < mn) mn = q;
            if (q > mx) mx = q;
            n++;
        }
        return n > 0;
    }

    static string Span(int mn, int mx) { return mn == int.MaxValue ? "<空>" : (mn + ".." + mx); }

    /// <summary>找一张带相关卡的样本（优先：主卡与第一张相关卡都是 `unit` 且 `UseOverDraw=1` —— 压框层也参与换位）。</summary>
    static CardDef PickSample(List<CardDef> pool)
    {
        CardDef any = null;
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++)
        {
            var d = pool[i];
            if (d == null || string.IsNullOrEmpty(d.Id)) continue;
            var rel = RelatedCards.Find(d, CardFan.OriginalSlots - 1);
            if (rel == null || rel.Count == 0 || rel[0] == null) continue;
            if (any == null) any = d;
            if (d.Type == "unit" && rel[0].Type == "unit" && d.UseOverDraw && rel[0].UseOverDraw) return d;
        }
        return any;
    }

    // ======================================================================================
    //  S · 源码级顺序锁（不依赖运行期；读 `Battle/CardDisplayWindow.cs` 的 `SwapToFront` 方法体 —— 全部非注释行）
    // ======================================================================================
    static void CheckSourceOrder()
    {
        string path = Path.Combine(Application.dataPath, "CardPresentation/Battle/CardDisplayWindow.cs");
        if (!File.Exists(path))
        {
            Check(false, "S0 找不到源码 `" + path + "` ⇒ 源码级顺序锁**没有验到**（⛔ 不是「验过没问题」）");
            return;
        }
        var lines = File.ReadAllLines(path);
        int iMethod = -1, iSeqField = -1, iSwapTrue = -1, iPlay = -1, iOverdraw = -1, nPlay = 0;
        int iSeqLine = -1, iFinishDecl = -1, iGuard = -1;
        int iPoseFirst = -1, iPoseLast = -1, nPose = 0;
        int iSibFirst = -1, iSibLast = -1, nSibSet = 0;
        int iSlotDefSwap = -1, nSlotDefSwap = 0, iSlotViewSwap = -1, nSlotViewSwap = 0;
        int iApplyQ = -1, nApplyQ = 0;
        int iTintFirst = -1, iTintLast = -1, nTint = 0;
        for (int i = 0; i < lines.Length; i++)
        {
            string s = lines[i].Trim();
            if (s == "int _swapSeq;") iSeqField = i;
            if (iMethod < 0)
            {
                if (s.StartsWith("public void SwapToFront(int idx)")) iMethod = i;
                continue;
            }
            // 出了这个方法就停（下一个成员带 XML 文档注释；`void FinishSwap()` 是方法内的局部函数 ⇒ 不能当界）
            if (s.StartsWith("/// <summary>") || s.StartsWith("public ")) break;
            if (s.StartsWith("//") || s.StartsWith("*") || s.StartsWith("/*")) continue;   // 注释行不算
            if (s == "_swapping = true;") iSwapTrue = i;
            if (s.Contains("WindowSounds.PlayFx(SwapSoundCue")) { nPlay++; if (iPlay < 0) iPlay = i; }
            if (s.StartsWith("b.ArtOverdraw = true;")) iOverdraw = i;
            if (s.Contains("int swapSeq = ++_swapSeq;")) iSeqLine = i;
            if (s.StartsWith("void FinishSwap()")) iFinishDecl = i;
            if (s.Contains("if (!_swapping || swapSeq != _swapSeq) return;")) iGuard = i;
            if (s.Contains(".TweenPose(")) { nPose++; if (iPoseFirst < 0) iPoseFirst = i; iPoseLast = i; }
            if (s.Contains(".SetSiblingIndex(")) { nSibSet++; if (iSibFirst < 0) iSibFirst = i; iSibLast = i; }
            if (s.Contains("_slotDefs[0] = _slotDefs[idx]")) { nSlotDefSwap++; if (iSlotDefSwap < 0) iSlotDefSwap = i; }
            if (s.Contains("SlotViews[0] = SlotViews[idx]")) { nSlotViewSwap++; if (iSlotViewSwap < 0) iSlotViewSwap = i; }
            if (s.Contains("CardFan.ApplyQueues(")) { nApplyQ++; if (iApplyQ < 0) iApplyQ = i; }
            if (s.Contains("CardFan.TweenTint(")) { nTint++; if (iTintFirst < 0) iTintFirst = i; iTintLast = i; }
        }

        Check(iMethod >= 0 && iSeqField >= 0 && iSeqField < iMethod,
              $"S1 战斗窗 `SwapToFront(int idx)`（行 {(iMethod >= 0 ? iMethod + 1 : -1)}）与换位代次字段 `int _swapSeq;`（行 {(iSeqField >= 0 ? iSeqField + 1 : -1)}）都在");
        Check(nPlay == 1 && iSwapTrue >= 0 && iPlay >= 0 && iOverdraw >= 0 && iSwapTrue < iPlay && iPlay < iOverdraw && iOverdraw < iPoseFirst,
              $"S2 换位音位置不变：`_swapping = true;`（行 {iSwapTrue + 1}） < `WindowSounds.PlayFx(SwapSoundCue…)`（行 {iPlay + 1}，恰 {nPlay} 处） < `b.ArtOverdraw = true;`（行 {iOverdraw + 1}） < 首条 `TweenPose`（行 {iPoseFirst + 1}）—— 原版 `ChangeCardPosition.c:68-79` 的先后");
        bool syncOrderOk =
               nPose == 2 && nSibSet == 2 && nSlotDefSwap == 1 && nSlotViewSwap == 1 && nApplyQ == 1 && nTint == 2
            && iFinishDecl >= 0 && iGuard > iFinishDecl
            && iPoseFirst > iFinishDecl && iPoseFirst < iPoseLast
            && iPoseLast < iSibFirst && iSibFirst < iSibLast
            && iSibLast < iSlotDefSwap && iSlotDefSwap < iSlotViewSwap
            && iSlotViewSwap < iApplyQ && iApplyQ < iTintFirst && iTintFirst < iTintLast;
        Check(syncOrderOk,
              "S3 ★ 换位**第一帧的同步顺序** = 原版 `ChangeCardPosition.c`：两条位姿补间（行 " + (iPoseFirst + 1) + "/" + (iPoseLast + 1)
            + "）→ sibling 两两互换（行 " + (iSibFirst + 1) + "/" + (iSibLast + 1)
            + "）→ `_slotDefs` 对调（行 " + (iSlotDefSwap + 1) + "）→ `SlotViews` 对调（行 " + (iSlotViewSwap + 1)
            + "）→ `CardFan.ApplyQueues`（行 " + (iApplyQ + 1) + "）→ 两条 `CardFan.TweenTint`（行 " + (iTintFirst + 1) + "/" + (iTintLast + 1)
            + "）；实测计数 TweenPose=" + nPose + " SetSiblingIndex=" + nSibSet + " slotDefs=" + nSlotDefSwap
            + " slotViews=" + nSlotViewSwap + " ApplyQueues=" + nApplyQ + " TweenTint=" + nTint
            + "；`FinishSwap` 声明在行 " + (iFinishDecl + 1) + "（以上动作全在它之后 = 不在回调函数体里）"
            + "｜🧨 把 sibling 互换 / 槽位对调 / `ApplyQueues` 挪回 `FinishSwap`（旧的 `OnComplete` 写法）⇒ 顺序不成立 ⇒ 红；"
            + "🧨 两处都写（重复交换 / 重复重排）⇒ 计数 ≠ 1/2 ⇒ 红；"
            + "🧨 `ApplyQueues` 挪到 `TweenTint` 之后 ⇒ 起步色写进旧队列那份材质 ⇒ 红");
        Check(iSeqLine > iSwapTrue && iSeqLine < iFinishDecl && iGuard > iFinishDecl && iGuard < iPoseFirst,
              "S4 `FinishSwap` 幂等闸：换位代次 `int swapSeq = ++_swapSeq;`（行 " + (iSeqLine + 1)
            + "）在发起处、`if (!_swapping || swapSeq != _swapSeq) return;`（行 " + (iGuard + 1)
            + "）在 `FinishSwap` 函数体里 ⇒ 晚到 / 重复的回调空转"
            + "｜🧨 删掉这道闸 ⇒ 行号 −1 ⇒ 红（`WF_NO_SETLINK=1` 下关窗重建后旧回调会去碰新树 / 新换位）");
    }

    // ======================================================================================
    //  Run
    // ======================================================================================
    public static void Run()
    {
        _pass = 0; _fail = 0;
        var keepMode = CardTween.Mode;
        var keepTier = CardView.DebugFrameTier;
        bool keepBig = CardView.BigCardOverdraw;
        bool keepSound = WFSoundPlayer.Enabled;
        var keepCam = LayoutSpace.Cam;
        GameObject camGo = null;
        CardDisplayWindow win = null;
        bool hadHudRoot = false;
        Debug.Log(Tag + "===== B474 战斗窗相关卡换位：第一帧层级 / 槽位 / 队列 / 着色起点 =====");
        try
        {
            CheckSourceOrder();

            CardView.DebugFrameTier = 0;            // 正常口径（框档 = 卡等级）
            CardView.BigCardOverdraw = true;        // 大图档「角色压框」总开关
            var pool = CardDatabase.Load();
            var sample = PickSample(pool);
            Check(sample != null, "A0 前提：卡池里找到一张带相关卡的样本（否则本条之后的运行期断言全都验不到）");
            if (sample == null) return;

            // ---- 无头相机（同 `Editor/NodeDump.BuildCameraOnly` 的口径；宿主已给活相机就复用）----
            if (LayoutSpace.Cam == null)
            {
                camGo = new GameObject("B474_Main Camera");
                camGo.tag = "MainCamera";
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                cam.aspect = LayoutSpace.DesignAspect;
                LayoutSpace.Apply(cam);
                camGo.AddComponent<AudioListener>();
            }
            Check(LayoutSpace.Cam != null, "A1 前提：`LayoutSpace.Cam` 有一台活相机（`CardDisplayWindow.Create` → `HudCanvas.Ensure(LayoutSpace.Cam)` 需要它）");
            if (LayoutSpace.Cam == null) return;

            hadHudRoot = HudCanvas.RootRect != null;
            win = CardDisplayWindow.Create(null);
            Check(win != null, "A2 前提：战斗 `CardDisplayWindow.Create(null)` 建出真窗");
            if (win == null) return;

            WFSoundPlayer.Enabled = false;          // 自检：不建 AudioSource、不出声（同 B473 D 组）
            CardTween.Mode = UpdateType.Manual;     // 批处理没有帧循环 ⇒ 补间只能手动推进
            WindowSounds.ResetCounters();

            var d = BattleDriver.ToCardData(sample, sample.Faction);
            win.Show(d, sample, null);
            CardTween.Advance(CardFan.OpenTime + 0.05f);          // 开窗那一拍推到头（闸③ `_opening` 才放行）
            Check(win.Visible && win.SlotCount >= 2 && win.SlotView(1) != null,
                  $"A3 前提：开窗并推完开窗动画（{CardFan.OpenTime:F4}s）⇒ `Visible`、`SlotCount`={win.SlotCount} ≥ 2、槽 1 有卡；`IsOpening`={win.IsOpening}");
            if (win.SlotCount < 2 || win.SlotView(1) == null) return;
            Check(!win.IsOpening, "A4 前提：开窗补间已收尾 ⇒ `_opening` = false（换位闸③ 放行）");

            var a0 = win.SlotView(0);               // 点击前的前台（主卡）
            var b0 = win.SlotView(1);               // 点击前的相关卡（将被点）
            var defA0 = win.SlotDef(0);
            var defB0 = win.SlotDef(1);
            Check(a0 != null && b0 != null && defA0 != null && defB0 != null,
                  $"A5 前提：槽 0「{(defA0 != null ? defA0.Name : "?")}」与槽 1「{(defB0 != null ? defB0.Name : "?")}」的 CardView / CardDef 都在");
            if (a0 == null || b0 == null || defA0 == null || defB0 == null) return;
            Check(object.ReferenceEquals(a0.transform.parent, b0.transform.parent) && a0.transform.parent != null,
                  "A6 前提：两格挂在**同一个父件**下（战斗窗 `_cards`）⇒ sibling 两两互换在本窗是有意义的（同原版 UGUI `cardUIs` 同父）");

            // ------------------------------------------------------------------ A · 点击前
            Transform par0 = a0.transform.parent;
            int aSib0 = a0.transform.GetSiblingIndex(), bSib0 = b0.transform.GetSiblingIndex();
            Vector3 posFront0 = a0.transform.localPosition, posBack0 = b0.transform.localPosition;
            float aBase0 = a0.BaseScale, bBase0 = b0.BaseScale;
            float aRot0 = a0.transform.localEulerAngles.z, bRot0 = b0.transform.localEulerAngles.z;
            string oldTitle = win.ShownTitle, oldBody = win.ShownBody;
            int qf0, qf1, qb0, qb1;
            bool okF = QueueSpan(a0, out qf0, out qf1), okB = QueueSpan(b0, out qb0, out qb1);
            Check(okF && okB && qf0 == qf1 && qb0 == qb1 && qf0 > qb0,
                  $"A7 点击前：前台整档队列 {Span(qf0, qf1)} > 相关卡整档 {Span(qb0, qb1)}（卡内每层同档）");
            Check(a0.ArtOverdraw && !b0.ArtOverdraw, "A8 点击前：只有前台有压框权（`ArtOverdraw` 前台 true / 相关卡 false）");
            Check(a0.TooltipsEnabled && !b0.TooltipsEnabled, "A9 点击前：tooltip 只在前台（`TooltipsEnabled` 前台 true / 相关卡 false —— 原版 `ToggleTooltips(index == 0)`）");
            Check(win.FrontDef == defA0 && object.ReferenceEquals(win.Card, a0)
                  && Mathf.Abs(a0.Tint.r - CardFan.FrontTint.r) <= 0.01f && Mathf.Abs(b0.Tint.r - CardFan.BackTint.r) <= 0.01f,
                  $"A10 点击前：`FrontDef`/`Card`=主卡；前台白 Tint.r={a0.Tint.r:F3}、相关卡压暗 Tint.r={b0.Tint.r:F3}");
            Check(win.ShownTitle == oldTitle && !string.IsNullOrEmpty(oldTitle) && oldTitle == a0.Data.title
                  && win.ShownTitle != b0.Data.title,
                  $"A11 前提：点击前 `ShownTitle`「{oldTitle}」= 前台主卡的标题（≠ 相关卡「{b0.Data.title}」⇒ 收尾换标题可观测）");
            Check(Vector3.Distance(posFront0, posBack0) > 0.5f, $"A12 前提：两格局部位置不同（相距 {Vector3.Distance(posFront0, posBack0):F4} 世界单位；换位位移可观测）");

            // ------------------------------------------------------------------ B · 点击 → 同步返回点（补间一条都还没推进）
            WindowSounds.ResetCounters();
            win.SwapToFront(1);

            Check(win.IsSwapping, "B0 点击后（补间尚未推进）：`_swapping` = true（原版闸① `swappingCards`）");
            Check(WindowSounds.Played == 1 && WindowSounds.LastCue == CardDisplayWindow.SwapSoundCue,
                  $"B0b 换位音恰一声 cue `{CardDisplayWindow.SwapSoundCue}`（Played={WindowSounds.Played} · LastCue=`{WindowSounds.LastCue}`）");
            Check(win.FrontDef == defB0 && !object.ReferenceEquals(win.FrontDef, defA0) && object.ReferenceEquals(win.Card, b0),
                  $"B1 ★★ **第一帧同步**：槽位记账已对调 —— `FrontDef`/`Card` 立刻是刚点的「{(win.FrontDef != null ? win.FrontDef.Name : "?")}」（旧前台「{defA0.Name}」让位）"
                + "｜🧨 把 `_slotDefs` 对调留在 `FinishSwap`/`OnComplete` ⇒ 这里仍是主卡 ⇒ 红");
            Check(object.ReferenceEquals(win.SlotView(0), b0) && object.ReferenceEquals(win.SlotView(1), a0),
                  "B2 ★★ `SlotViews[0] ⇄ SlotViews[1]` 已同步对调：`SlotView(0)` = 被点卡 b0、`SlotView(1)` = 旧前台 a0（`SlotViews[0]` 恒 = 当前前台）"
                + "｜🧨 只换位姿不换槽位记账 ⇒ 红");
            Check(b0.transform.GetSiblingIndex() == aSib0 && a0.transform.GetSiblingIndex() == bSib0
                  && object.ReferenceEquals(a0.transform.parent, par0) && object.ReferenceEquals(b0.transform.parent, par0),
                  $"B3 ★ 第一帧：sibling index 已两两互换（被点卡 {bSib0}→{b0.transform.GetSiblingIndex()} · 旧前台 {aSib0}→{a0.transform.GetSiblingIndex()}；父节点不变）"
                + " —— 原版 `ChangeCardPosition.c:182-199` 同一同步调用里的 `GetSiblingIndex`/`SetSiblingIndex`");

            int qf0b, qf1b, qb0b, qb1b;
            bool okFb = QueueSpan(b0, out qf0b, out qf1b), okBb = QueueSpan(a0, out qb0b, out qb1b);
            Check(okFb && okBb && qf0b == qf1b && qb0b == qb1b && qf0b > qb0b,
                  $"B4 ★★ **第一帧**：被点卡整棵子树的渲染队列 {Span(qf0b, qf1b)} **已高于**旧前台 {Span(qb0b, qb1b)} —— 画在最上层的是刚点的那张（原版 sibling 互换的等价物）"
                + "｜🧨 把 `CardFan.ApplyQueues` 挪回 `FinishSwap`/`OnComplete` ⇒ 第一帧被点卡仍是后排低号、旧前台仍高 ⇒ 红");
            Check(qf0b == qf0 && qf1b == qf1 && qb0b == qb0 && qb1b == qb1,
                  $"B5 ★★ 两张卡拿的正是对方点击前那一档队列（被点 {qb0}→{qf0b} · 旧前台 {qf0}→{qb0b}）—— 前后角色对调，不是把谁提到新档");
            Check(b0.ArtOverdraw && !a0.ArtOverdraw,
                  "B6 ★ 第一帧：压框权同步交接（被点卡 ArtOverdraw=true、旧前台 ArtOverdraw=false —— 原版 `SetImageOverDraw` 那两句在补间之前）");
            // ⚠️ 2026-12-29 主对话首跑订正（断言笔误，非产品）：`b0` = 被点卡 = 新前台、`a0` = 旧前台；产品 `a.TooltipsEnabled=false; b.TooltipsEnabled=true;` 正确。
            //   旧断言布尔写反（`!b0 && a0`）与文案/产品相反；A9 已证点击前 a0=true,b0=false，B6 同用 b0 true/a0 false 已过。改为正向断言并打印两值。
            Check(b0.TooltipsEnabled && !a0.TooltipsEnabled,
                  $"B6b ★ 第一帧：tooltip 开关同步交接（被点卡 b0 TooltipsEnabled={b0.TooltipsEnabled} 应为 true、旧前台 a0 TooltipsEnabled={a0.TooltipsEnabled} 应为 false —— 原版 `ChangeCardPosition` 两条 `ToggleTooltips` 在补间之前）");
            Near(b0.Tint.r, CardFan.BackTint.r, 0.01f,
                 "B7 ★ 第一帧着色起点：被点卡（新前台）从它原来的相关卡色 `CardFan.BackTint` 0.65 起步（目标前台白 1.0）—— 方向 0.65→1");
            Near(a0.Tint.r, CardFan.FrontTint.r, 0.01f,
                 "B8 ★ 第一帧着色起点：旧前台（让位卡）从白 `CardFan.FrontTint` 1.0 起步（目标 0.65）—— 方向 1→0.65");
            Check(Vector3.Distance(b0.transform.localPosition, posBack0) < 0.01f && Vector3.Distance(a0.transform.localPosition, posFront0) < 0.01f,
                  "B9 （读数自证）同步返回点补间确实一条都还没推进：两卡局部位置仍停在各自原槽位 —— B1–B8 读的是真正的「第 0 帧」");
            Check(win.ShownTitle == oldTitle && win.ShownBody == oldBody,
                  $"B10 ★ 第一帧 `_shown`/`ShownTitle`/`ShownBody` 仍是旧前台（「{win.ShownTitle}」）—— 照原版 `CardSwapFinished`（反编译 :18-19）在 `FinishSwap` 才更新；"
                + "点击这一拍同步换的是层级 / 槽位 / 队列 / 压框");

            // ------------------------------------------------------------------ B' · 换位中再点 ⇒ 闸① 挡掉（什么都不做）
            win.SwapToFront(2);
            int qf0c, qf1c, qb0c, qb1c;
            QueueSpan(b0, out qf0c, out qf1c); QueueSpan(a0, out qb0c, out qb1c);
            Check(win.IsSwapping && win.FrontDef == defB0 && object.ReferenceEquals(win.SlotView(0), b0) && object.ReferenceEquals(win.SlotView(1), a0)
                  && qf0c == qf0 && qf1c == qf0 && qb0c == qb0 && qb1c == qb0
                  && Mathf.Abs(b0.Tint.r - CardFan.BackTint.r) <= 0.01f && Mathf.Abs(a0.Tint.r - CardFan.FrontTint.r) <= 0.01f
                  && WindowSounds.Played == 1,
                  "B11 换位中再点第 2 格 ⇒ 闸①（`_swapping`）挡掉：前台指针 / 槽位 / 队列 / 着色起点一项没变、也不出第二声换位音");

            // ------------------------------------------------------------------ C · 半程（t = 0.125s）
            CardTween.Advance(CardFan.SwapTime * 0.5f);
            Check(win.IsSwapping && win.FrontDef == defB0
                  && object.ReferenceEquals(win.SlotView(0), b0) && object.ReferenceEquals(win.SlotView(1), a0),
                  "C1 半程：`_swapping` 仍为 true、前台指针 / 槽位仍是第一帧换好的（没有中途翻回去）");
            {
                float moveSpan = Vector3.Distance(posFront0, posBack0);                 // 全程 = 两槽局部间距
                float movedB = Vector3.Distance(b0.transform.localPosition, posBack0);  // 被点卡：从后排槽出发走了多远
                float movedA = Vector3.Distance(a0.transform.localPosition, posFront0); // 让位卡：从前台槽出发走了多远
                float wantMove = 0.75f * moveSpan;                                      // 半程 OutQuad(0.5) = 0.75
                float moveTol = Mathf.Max(0.03f, moveSpan * 0.03f);
                Check(Mathf.Abs(movedB - wantMove) <= moveTol && Mathf.Abs(movedA - wantMove) <= moveTol,
                      $"C2 ★ 半程两卡**都在**滑、且进度同为 OutQuad(0.5)=0.75：被点卡 b0 已走 {movedB:F4}、让位卡 a0 已走 {movedA:F4}；全程间距 {moveSpan:F4} × 0.75 = 期望 {wantMove:F4} ± {moveTol:F4}"
                    + "｜🧨 任一张没建补间/被覆盖（停在原槽）或只有一张在动 ⇒ 红");
            }
            int qfm0, qfm1, qbm0, qbm1;
            QueueSpan(b0, out qfm0, out qfm1); QueueSpan(a0, out qbm0, out qbm1);
            Check(qfm0 == qf0 && qfm1 == qf0 && qbm0 == qb0 && qbm1 == qb0,
                  $"C3 ★★ 半程队列不回退：被点卡（前台）整档仍 {Span(qfm0, qfm1)} > 旧前台 {Span(qbm0, qbm1)}");
            float wantUp = Mathf.Lerp(CardFan.BackTint.r, CardFan.FrontTint.r, 0.75f);       // OutQuad(0.5) = 0.75
            float wantDown = Mathf.Lerp(CardFan.FrontTint.r, CardFan.BackTint.r, 0.75f);
            Near(b0.Tint.r, wantUp, 0.01f, "C4 ★ 半程着色（OutQuad(0.5)=0.75）：被点卡 0.65→白（Tint 已开始补间，不是补间完才突然变白）");
            Near(a0.Tint.r, wantDown, 0.01f, "C5 ★ 半程着色：让位卡 白→0.65（着色补间与位姿同一拍起步，不是补间完才突然变暗）");
            Check(win.ShownTitle == oldTitle, "C6 半程 `ShownTitle` 未中途更新（仍等 `FinishSwap` 收尾）");

            // ------------------------------------------------------------------ D · 补间完成（FinishSwap / OnComplete）
            CardTween.Advance(CardFan.SwapTime * 0.5f + 0.05f);
            Check(!win.IsSwapping, "D0 补间跑完（累计 0.30s > 0.25s）：`FinishSwap` 收尾把 `_swapping` 清为 false（开闸）");
            Check(win.FrontDef == defB0 && object.ReferenceEquals(win.Card, b0)
                  && object.ReferenceEquals(win.SlotView(0), b0) && object.ReferenceEquals(win.SlotView(1), a0),
                  "D1 ★★ 完成回调**不会二次交换槽位**：前台仍是第一帧换好的被点卡、`SlotView(0/1)` 仍是 b0/a0（⛔ 若 `FinishSwap` 里又对调一次 ⇒ 复原回旧前台 ⇒ 红）");
            Check(b0.transform.GetSiblingIndex() == aSib0 && a0.transform.GetSiblingIndex() == bSib0,
                  "D2 ★★ 完成回调**不会二次交换 sibling**：两卡下标仍停在第一帧互换后的值");
            int qfe0, qfe1, qbe0, qbe1;
            QueueSpan(b0, out qfe0, out qfe1); QueueSpan(a0, out qbe0, out qbe1);
            Check(qfe0 == qf0 && qfe1 == qf0 && qbe0 == qb0 && qbe1 == qb0 && qfe0 > qbe0,
                  $"D3 ★★ 完成回调**不会二次重排 / 回退队列**：被点卡整棵子树仍全是前台档 {Span(qfe0, qfe1)}、旧前台仍全是后排档 {Span(qbe0, qbe1)}（收尾只做 `_shown` / lore / 语音钮 / 日志 / 清 `_swapping`）");
            Near(b0.Tint.r, CardFan.FrontTint.r, 0.01f, "D4 ★ 收尾着色：被点卡（前台）到白 1.0");
            Near(a0.Tint.r, CardFan.BackTint.r, 0.01f, "D5 ★ 收尾着色：让位卡到 `cardInBackGroundColorTint` 0.65");
            Check(Vector3.Distance(b0.transform.localPosition, posFront0) <= 0.02f && Vector3.Distance(a0.transform.localPosition, posBack0) <= 0.02f,
                  $"D6 收尾位姿：被点卡站到原来的前台位（距 {Vector3.Distance(b0.transform.localPosition, posFront0):F4}）、旧前台让到被点卡的槽位（距 {Vector3.Distance(a0.transform.localPosition, posBack0):F4}）");
            Check(Mathf.Abs(b0.BaseScale - aBase0) <= 1e-3f && Mathf.Abs(a0.BaseScale - bBase0) <= 1e-3f
                  && Mathf.Abs(Mathf.DeltaAngle(b0.transform.localEulerAngles.z, aRot0)) <= 0.05f
                  && Mathf.Abs(Mathf.DeltaAngle(a0.transform.localEulerAngles.z, bRot0)) <= 0.05f,
                  $"D7 收尾缩放 / 转角：被点卡 BaseScale={b0.BaseScale:F4}（应 {aBase0:F4}）· z={b0.transform.localEulerAngles.z:F3}°（应 {aRot0:F3}°）；旧前台 BaseScale={a0.BaseScale:F4}（应 {bBase0:F4}）· z={a0.transform.localEulerAngles.z:F3}°（应 {bRot0:F3}°）");
            Check(win.ShownTitle == b0.Data.title && win.ShownBody == b0.Data.keywords && win.ShownTitle != oldTitle,
                  $"D8 ★ 收尾 `FinishSwap` 把 `_shown`/`ShownTitle`/`ShownBody` 更新为新前台「{win.ShownTitle}」（原「{oldTitle}」）—— 原版 `CardSwapFinished` 的 `SetCardLore` / `SetCardVoiceOver` 时机");
            // 已经收尾后再推几帧：OnComplete 不得被重复触发（状态一个都不许变）
            CardTween.Advance(0.05f);
            int qfx0, qfx1, qbx0, qbx1;
            QueueSpan(b0, out qfx0, out qfx1); QueueSpan(a0, out qbx0, out qbx1);
            Check(!win.IsSwapping && object.ReferenceEquals(win.SlotView(0), b0) && win.FrontDef == defB0
                  && qfx0 == qf0 && qfx1 == qf0 && qbx0 == qb0 && qbx1 == qb0
                  && Mathf.Abs(b0.Tint.r - CardFan.FrontTint.r) <= 0.01f && Mathf.Abs(a0.Tint.r - CardFan.BackTint.r) <= 0.01f
                  && win.ShownTitle == b0.Data.title,
                  "D9 完成后再推 0.05s：无重复回调 —— 槽位 / 队列 / 着色 / 标题 / `_swapping` 全部保持收尾态");

            // ------------------------------------------------------------------ E · 点回原来那张（同一对卡第二趟：走队列材质克隆缓存）
            win.SwapToFront(1);                     // SlotView(1) 现在是 a0（原主卡，原在后台 0.65）
            Check(win.IsSwapping && win.FrontDef == defA0 && object.ReferenceEquals(win.Card, a0)
                  && object.ReferenceEquals(win.SlotView(0), a0) && object.ReferenceEquals(win.SlotView(1), b0),
                  "E1 第二趟（点回原主卡）：槽位/前台指针再次同步对调（0→a0、1→b0）");
            int qe2f0, qe2f1, qe2b0, qe2b1;
            QueueSpan(a0, out qe2f0, out qe2f1); QueueSpan(b0, out qe2b0, out qe2b1);
            Check(qe2f0 == qf0 && qe2f1 == qf0 && qe2b0 == qb0 && qe2b1 == qb0 && qe2f0 > qe2b0,
                  $"E2 ★ 第二趟第一帧：队列按新槽位重排回来（a0 = 前台档 {Span(qe2f0, qe2f1)}、b0 = 后排档 {Span(qe2b0, qe2b1)}）—— 缓存里的队列材质克隆重新挂回后仍逐层同档");
            Check(a0.ArtOverdraw && !b0.ArtOverdraw, "E3 第二趟第一帧：压框权再一次同步交接（a0 接前台 true、b0 让位 false）");
            Near(a0.Tint.r, CardFan.BackTint.r, 0.01f,
                 "E4 ★ 第二趟第一帧着色起点：a0（原主卡、上次收尾在后台 0.65）被点后从 0.65 起步 → 目标白（⛔ 若换队列换回旧克隆里的陈色 / 没写起点色 ⇒ 读数不对）");
            Near(b0.Tint.r, CardFan.FrontTint.r, 0.01f,
                 "E5 ★ 第二趟第一帧着色起点：b0（上次的前台、收尾在白 1.0）让位后从 1.0 起步 → 目标 0.65");
            Check(win.ShownTitle == b0.Data.title, "E6 第二趟第一帧 `ShownTitle` 仍是上一趟收尾后的 b0 标题（等这一趟 `FinishSwap` 才换回 a0）");
            CardTween.Advance(CardFan.SwapTime + 0.05f);
            int qe3f0, qe3f1, qe3b0, qe3b1;
            QueueSpan(a0, out qe3f0, out qe3f1); QueueSpan(b0, out qe3b0, out qe3b1);
            Check(!win.IsSwapping && win.FrontDef == defA0 && object.ReferenceEquals(win.Card, a0)
                  && object.ReferenceEquals(win.SlotView(0), a0) && object.ReferenceEquals(win.SlotView(1), b0)
                  && qe3f0 == qf0 && qe3f1 == qf0 && qe3b0 == qb0 && qe3b1 == qb0
                  && Mathf.Abs(a0.Tint.r - CardFan.FrontTint.r) <= 0.01f && Mathf.Abs(b0.Tint.r - CardFan.BackTint.r) <= 0.01f
                  && Vector3.Distance(a0.transform.localPosition, posFront0) <= 0.02f && Vector3.Distance(b0.transform.localPosition, posBack0) <= 0.02f
                  && win.ShownTitle == a0.Data.title && win.ShownBody == a0.Data.keywords,
                  "E7 ★ 第二趟收尾：前台回到原主卡 a0、队列 / 着色 / 位姿各回原位、标题回 a0 —— 来回换位可重复且无残留");

            // ------------------------------------------------------------------ F · 换位播到一半 ⇒ 关窗重建（`_swapping` 复位 + 旧补间不能污染新树）
            win.SwapToFront(1);                     // 第三趟：换到 b0
            CardTween.Advance(CardFan.SwapTime * 0.5f);
            Check(win.IsSwapping && win.FrontDef == defB0, "F0 前提：第三趟换位正播到半程（`_swapping`=true，前台=b0）");
            win.Hide();
            Check(!win.Visible && !win.IsSwapping && win.SlotCount == 0 && win.SlotView(0) == null && win.FrontDef == null,
                  "F1 换位半程关窗：`HideCore` 收干净 —— `Visible=false`、`_swapping=false`、槽位/`FrontDef` 清空（原版关窗即收）");
            CardTween.Advance(CardFan.SwapTime + 0.05f);            // 若有旧回调晚到：`!_swapping` / 代次闸 ⇒ 空转
            Check(!win.Visible && !win.IsSwapping && win.SlotView(0) == null && win.FrontDef == null && win.ShownTitle == null,
                  "F2 关窗后再推完整个换位时长：晚到的旧 `OnComplete` 被幂等闸挡掉 —— 不访问已清空的槽位 / 不写回标题（不抛异常、状态不变）");
            win.Show(d, sample, null);
            CardTween.Advance(CardFan.OpenTime + 0.05f);
            var na = win.SlotView(0); var nb = win.SlotView(1);
            Check(win.Visible && !win.IsSwapping && !win.IsOpening && win.SlotCount >= 2
                  && win.FrontDef == defA0 && win.ShownTitle == oldTitle && win.ShownBody == oldBody
                  && na != null && nb != null && !object.ReferenceEquals(na, a0) && !object.ReferenceEquals(nb, b0),
                  $"F3 重新开窗（同一窗实例重建）：新树干净 —— 前台「{win.ShownTitle}」、`IsSwapping`=false、`IsOpening`=false、槽位是新建的 CardView、标题/正文回主卡");
            var na2 = win.SlotView(0); var nb2 = win.SlotView(1);
            int qnf, qnf2, qnb, qnb2;
            bool okNF = QueueSpan(na2, out qnf, out qnf2), okNB = QueueSpan(nb2, out qnb, out qnb2);
            float ta = na2 != null ? na2.Tint.r : -1f, tb = nb2 != null ? nb2.Tint.r : -1f;
            Check(na2 != null && nb2 != null && okNF && okNB && qnf == qnf2 && qnb == qnb2 && qnf > qnb
                  && na2.ArtOverdraw && !nb2.ArtOverdraw
                  && Mathf.Abs(ta - CardFan.FrontTint.r) <= 0.01f && Mathf.Abs(tb - CardFan.BackTint.r) <= 0.01f,
                  $"F4 重建后的新树恢复出厂：队列 {Span(qnf, qnf2)} / {Span(qnb, qnb2)}、压框权、着色（{ta:F2}/{tb:F2}）—— 旧换位无残留");
        }
        catch (Exception e)
        {
            _fail++;
            Debug.LogError(Tag + "FAIL 宿主抛异常（后面的断言没跑到，⛔ 别读成通过）：" + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            try
            {
                if (win != null)
                {
                    var shell = win.CardsShell;
                    var winGo = win.gameObject;
                    if (winGo != null) UnityEngine.Object.DestroyImmediate(winGo);
                    if (shell != null) UnityEngine.Object.DestroyImmediate(shell.gameObject);
                }
                if (!hadHudRoot && HudCanvas.Root != null) UnityEngine.Object.DestroyImmediate(HudCanvas.Root.gameObject);
                if (camGo != null) UnityEngine.Object.DestroyImmediate(camGo);
                LayoutSpace.Cam = keepCam;
            }
            catch (Exception ce) { Debug.LogWarning(Tag + "收尾清理抛了（不影响断言计数，但宿主可能有残留）：" + ce.Message); }
            WindowSounds.ResetCounters();
            CardTween.Mode = keepMode;
            CardView.DebugFrameTier = keepTier;
            CardView.BigCardOverdraw = keepBig;
            WFSoundPlayer.Enabled = keepSound;
        }
        Debug.Log("B474 战斗窗换位层级 合计：✓ " + _pass + " / ✗ " + _fail + "（共 " + (_pass + _fail) + " 条）");
    }
}
