// B473_SwapOrder_Assert.cs — 会话473 · 菜单卡片详情窗「相关卡换位」的**第一帧层级 / 槽位 / 着色起点**断言
//
// 用户 2026-12-29 报：「相关卡切换查看的时候的动画（感觉和原版有点差异）」。
// 主对话原版离线客户端 ↔ D4 真 Player 录屏逐帧对照后定位到 —— 换位过程中两张卡的前后层次（谁盖谁）时机：
//   · 原版（`d:/4/_tmp_view/s473_main/rec_orig_swap3/cap_0024.jpg` → `cap_0025.jpg`）：点击后**从第一帧起**被点的那张
//     相关卡就在最上层、立刻是前台外观（大立绘压框、颜色按前台）；旧前台从第一帧起在它下面变暗 (0.65) 并向被点卡的槽位滑。
//   · D4 旧实现（`rec_d4_swap1/`）：0.25 s 内旧前台仍盖在被点卡上面、仍是前台外观，补间结束才突然翻层。
//
// 原版判据（只读 `d:/2/tools/decomp_full/CardDisplayWindow__ChangeCardPosition.c`）：
//   ① `BasicCardUI__SetImageOverDraw(旧前台, false)` → `SetImageOverDraw(被点卡, 它的 useOverDraw)`；
//   ② `DOTween.Sequence()` + 六条位姿补间 `Join`（position / rotation / scale，时长 `relatedCardSwapTime` 0.25 s）；
//   ③ 🔴 **同一个同步调用里**（⛔ 不是 `OnComplete`）：`GetSiblingIndex(a)` / `GetSiblingIndex(b)` → `a.SetSiblingIndex(旧b)` /
//      `b.SetSiblingIndex(旧a)` 两两互换；
//   ④ 紧接着对 b、a 各起一条着色补间：b → 前台白 (1,1,1,1)，a → `cardInBackGroundColorTint` (0.65,0.65,0.65,1)；
//   ⑤ 补间跑完才 `OnComplete` → `CardSwapFinished`（lore / 语音 / 按钮刷新）。
// D4 的等价物（`Shell/CardDetailPopup.SwapToFront`）：
//   六条位姿补间 = 两条 `CardView.TweenPose(…, OutQuad)`；原版 UGUI 的 sibling 绘制序在我们这套由**显式 renderQueue** 决定
//   （每格一段：`CardFan.ApplyQueues`）⇒ 同步段里还要 ① `_slotDefs[0] ⇄ _slotDefs[idx]`、`SlotViews[0] ⇄ SlotViews[idx]` 对调
//   ② `CardFan.ApplyQueues(SlotViews, SlotCount, QCardStack)` 按新槽位重排；`FinishSwap`（OnComplete）只剩收尾 + 幂等闸。
//
// 判绿红：`grep "^\[B473SWAP\]"`；末尾 `B473 换位层级 合计：✓ N / ✗ M`。
// 用法（⚠️ 要主对话跑 —— 子代理不许 `-executeMethod`）：
//   unset ELECTRON_RUN_AS_NODE && "D:/Unity/Hub/Editor/6000.3.23f1/Editor/Unity.exe" -batchmode -quit \
//     -projectPath "D:\4\Unity\MyGame" -executeMethod B473_SwapOrder_Assert.Run -logFile -
// ⚠️ 本宿主只建一个临时窗 + 关掉落盘审计（`CardProgress` 不参与），收尾 `DestroyImmediate`、恢复 `CardTween.Mode` 等静态开关。
using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using RuleEngine;
using CardPresentation;
using WarpforgeVFX;

public static class B473_SwapOrder_Assert
{
    const string Tag = "[B473SWAP] ";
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

    /// <summary>一格卡**卡面各层**的队列区间（全部 `MeshRenderer.sharedMaterial.renderQueue`）。
    /// 卡内所有卡面层应同属本格那一段 ⇒ 判据 = `mn == mx`（⛔ 不是只抽一颗渲染器）。
    /// ⚠️ **排除 `ImageQuad`**：`BuildCardStack` 把 `CardDisplayEffects.BuildUnder2DCard(主卡 2DCard)` 直接挂在槽 0 卡的 `2DCard` 下
    /// （主菜单展示窗光效层：图件 3115 / 粒子 3116，刻意在整叠卡之上）；它挂在卡子树里但不是卡面层，
    /// `CardView.SubtreeQueues()` 会把它们算进来（前台卡区间被拉成 3107..3116）。</summary>
    static bool QueueSpan(CardView v, out int mn, out int mx)
    {
        mn = int.MaxValue; mx = int.MinValue;
        if (v == null) return false;
        int n = 0;
        foreach (var mr in v.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (mr == null || mr.sharedMaterial == null) continue;
            if (mr.GetComponent<ImageQuad>() != null) continue;      // `CardDisplayEffects` 光效图件 —— 不是卡面层
            int q = mr.sharedMaterial.renderQueue;
            if (q < mn) mn = q;
            if (q > mx) mx = q;
            n++;
        }
        return n > 0;
    }

    static string Span(int mn, int mx) { return mn == int.MaxValue ? "<空>" : (mn + ".." + mx); }

    /// <summary>找一张带相关卡的样本（优先：主卡与第一张相关卡都是 `useOverDraw=1` 的单位卡 —— 压框层也参与换位）。</summary>
    static CardDef PickSample(List<CardDef> pool)
    {
        CardDef any = null;
        if (pool == null) return null;
        for (int i = 0; i < pool.Count; i++)
        {
            var d = pool[i];
            if (d == null || string.IsNullOrEmpty(d.Id)) continue;
            var rel = RelatedCards.Find(d, CardDetailPopup.Slots - 1);
            if (rel == null || rel.Count == 0 || rel[0] == null) continue;
            if (any == null) any = d;
            if (d.UseOverDraw && rel[0].UseOverDraw) return d;
        }
        return any;
    }

    public static void Run()
    {
        _pass = 0; _fail = 0;
        var keepMode = CardTween.Mode;
        var keepTier = CardView.DebugFrameTier;
        bool keepBig = CardView.BigCardOverdraw;
        bool keepSound = WFSoundPlayer.Enabled;
        GameObject go = null;
        Debug.Log(Tag + "===== B473 相关卡换位：第一帧层级 / 槽位 / 着色起点 =====");
        try
        {
            CardView.DebugFrameTier = 0;            // 正常口径（框档 = 卡等级）
            CardView.BigCardOverdraw = true;        // 大图档「角色压框」总开关
            var pool = CardDatabase.Load();
            var sample = PickSample(pool);
            Check(sample != null, "A0 前提：卡池里找到一张带相关卡的样本（否则本条之后的断言全都验不到）");
            if (sample == null) return;

            go = new GameObject("B473_swap_popup");
            var pop = go.AddComponent<CardDetailPopup>();
            pop.ShowCard(sample);                   // 自检支：无 WindowsManager ⇒ SetActive(true) + Build()
            Check(pop.SlotCount >= 2, "A1 前提：扇形至少 2 格（1 主卡 + ≥1 相关卡；实得 " + pop.SlotCount + "）");
            if (pop.SlotCount < 2) return;

            var a0 = pop.SlotView(0);               // 点击前的前台（主卡）
            var b0 = pop.SlotView(1);               // 点击前的相关卡（将被点）
            var defA0 = pop.SlotDef(0);
            var defB0 = pop.SlotDef(1);
            Check(a0 != null && b0 != null && defA0 != null && defB0 != null,
                  $"A2 前提：槽 0「{(defA0 != null ? defA0.Name : "?")}」与槽 1「{(defB0 != null ? defB0.Name : "?")}」的 CardView / CardDef 都在");
            if (a0 == null || b0 == null || defA0 == null || defB0 == null) return;

            // ------------------------------------------------------------------ A · 点击前
            int aSib0 = a0.transform.GetSiblingIndex(), bSib0 = b0.transform.GetSiblingIndex();
            Transform aPar0 = a0.transform.parent, bPar0 = b0.transform.parent;
            Vector3 posFront0 = a0.transform.position, posBack0 = b0.transform.position;
            float aBase0 = a0.BaseScale, bBase0 = b0.BaseScale;
            float aRot0 = a0.transform.localEulerAngles.z, bRot0 = b0.transform.localEulerAngles.z;
            int qf0, qf1, qb0, qb1;
            bool okF = QueueSpan(a0, out qf0, out qf1), okB = QueueSpan(b0, out qb0, out qb1);
            Check(okF && okB && qf0 == qf1 && qb0 == qb1 && qf0 > qb0,
                  $"A3 点击前：前台整档队列 {Span(qf0, qf1)} > 相关卡整档 {Span(qb0, qb1)}（卡内每层同档）");
            Check(a0.ArtOverdraw && !b0.ArtOverdraw, "A4 点击前：只有前台有压框权（`ArtOverdraw` 前台 true / 相关卡 false）");
            Check(pop.FrontDef == defA0 && Mathf.Abs(a0.Tint.r - 1f) <= 0.01f && Mathf.Abs(b0.Tint.r - 0.65f) <= 0.01f,
                  $"A5 点击前：`FrontDef`=主卡；前台白 Tint.r={a0.Tint.r:F3}、相关卡压暗 Tint.r={b0.Tint.r:F3}");
            Check(Vector3.Distance(posFront0, posBack0) > 1f, "A6 前提：两格位置不同（换位位移可观测）");

            // ------------------------------------------------------------------ B · 点击 → 同步返回点（补间一条都还没推进）
            WFSoundPlayer.Enabled = false;          // 自检：不建 AudioSource、不出声
            WindowSounds.ResetCounters();
            CardTween.Mode = UpdateType.Manual;     // 批处理没有帧循环 ⇒ 补间只能手动推进
            pop.SwapToFront(1);

            Check(pop.IsSwapping, "B0 点击后（补间尚未推进）：`_swapping` = true（原版闸① `swappingCards`）");
            Check(pop.FrontDef == defB0 && !object.ReferenceEquals(pop.FrontDef, defA0),
                  $"B1 ★★ **第一帧同步**：槽位记账已对调 —— `FrontDef` 立刻是刚点的「{(pop.FrontDef != null ? pop.FrontDef.Name : "?")}」（旧前台「{defA0.Name}」让位）"
                + "｜🧨 把 `_slotDefs` 对调留在 `FinishSwap`/`OnComplete` ⇒ 这里仍是主卡 ⇒ 红");
            Check(object.ReferenceEquals(pop.SlotView(0), b0) && object.ReferenceEquals(pop.SlotView(1), a0),
                  "B2 ★★ `SlotViews[0] ⇄ SlotViews[1]` 已同步对调：`SlotView(0)` = 被点卡、`SlotView(1)` = 旧前台（`SlotViews[0]` 恒 = 当前前台）"
                + "｜🧨 只换位姿不换槽位记账 ⇒ 红");
            Check(b0.transform.GetSiblingIndex() == aSib0 && a0.transform.GetSiblingIndex() == bSib0
                  && a0.transform.parent == aPar0 && b0.transform.parent == bPar0,
                  $"B3 ★ 第一帧：sibling index 已两两互换（被点卡 {bSib0}→{b0.transform.GetSiblingIndex()} · 旧前台 {aSib0}→{a0.transform.GetSiblingIndex()}；各拿对方点击前的下标，父节点不变）"
                + "｜⚠️ 两卡各居自己的槽节点下、下标今日同为 1 ⇒ 真正决定画面谁盖谁的是 B4 的渲染队列；sibling 同步那半另由 CardFaceAssertE5 D5 读源码锁「同步段恰好两次 SetSiblingIndex」");

            int qf0b, qf1b, qb0b, qb1b;
            bool okFb = QueueSpan(b0, out qf0b, out qf1b), okBb = QueueSpan(a0, out qb0b, out qb1b);
            Check(okFb && okBb && qf0b == qf1b && qb0b == qb1b && qf0b > qb0b,
                  $"B4 ★★ **第一帧**：被点卡整棵子树的渲染队列 {Span(qf0b, qf1b)} **已高于**旧前台 {Span(qb0b, qb1b)} —— 画在最上层的是刚点的那张（原版 sibling 互换的等价物）"
                + "｜🧨 把 `CardFan.ApplyQueues` 挪回 `FinishSwap`/`OnComplete` ⇒ 第一帧被点卡仍是后排低号、旧前台仍高 ⇒ 红");
            Check(qf0b == qf0 && qf1b == qf1 && qb0b == qb0 && qb1b == qb1,
                  $"B5 ★★ 两张卡拿的正是对方点击前那一档队列（被点 {qb0}→{qf0b} · 旧前台 {qf0}→{qb0b}）—— 前后角色对调，不是把谁提到新档");
            Check(b0.ArtOverdraw && !a0.ArtOverdraw,
                  "B6 ★ 第一帧：压框权同步交接（被点卡 ArtOverdraw=true、旧前台 ArtOverdraw=false —— 原版 `SetImageOverDraw` 那两句在补间之前）");
            Near(b0.Tint.r, CardFan.BackTint.r, 0.01f,
                 "B7 ★ 第一帧着色起点：被点卡（新前台）从它原来的相关卡色 `CardFan.BackTint` 0.65 起步（目标前台白 1.0）—— 方向 0.65→1");
            Near(a0.Tint.r, CardFan.FrontTint.r, 0.01f,
                 "B8 ★ 第一帧着色起点：旧前台（让位卡）从白 `CardFan.FrontTint` 1.0 起步（目标 0.65）—— 方向 1→0.65");
            Check(Vector3.Distance(b0.transform.position, posBack0) < 0.01f && Vector3.Distance(a0.transform.position, posFront0) < 0.01f,
                  "B9 （读数自证）同步返回点补间确实一条都还没推进：两卡位姿仍停在各自原槽位 —— B1–B8 读的是真正的「第 0 帧」");

            // ------------------------------------------------------------------ C · 半程（t = 0.125s）
            CardTween.Advance(CardFan.SwapTime * 0.5f);
            Check(pop.IsSwapping && pop.FrontDef == defB0
                  && object.ReferenceEquals(pop.SlotView(0), b0) && object.ReferenceEquals(pop.SlotView(1), a0),
                  "C1 半程：`_swapping` 仍为 true、前台指针 / 槽位仍是第一帧换好的（没有中途翻回去）");
            // ⚠️ 2026-12-29（会话473 主对话实跑订正）：旧 C2 写绝对阈值 `位移 > 1f` 是**断言口径错**，不是产品缺陷。
            //    本样本（Spiritseer→Wraithguard）两槽世界坐标间距只有 `CardFan` 的槽位差：设计 px Δ=(121, −7) ÷108 ≈ **1.1223** 世界单位；
            //    半程 t=0.5 → OutQuad(0.5)=0.75 ⇒ 两卡各自只走 0.75 × 1.1223 ≈ **0.84** 世界单位 < 1.0 ⇒ 两卡都正常滑动也会被旧阈值判红。
            //    真值改成**相对各自全程位移**：`|已走距离 − 0.75 × 两槽间距| ≤ max(0.03, 3% 间距)`，两卡分别断（任一张停住/只走一张都会红），
            //    日志明细同时打出两个实测位移、全程间距、期望位移。
            {
                float moveSpan = Vector3.Distance(posFront0, posBack0);                 // 全程 = 两槽世界间距
                float movedB = Vector3.Distance(b0.transform.position, posBack0);       // 被点卡：从它是后排槽出发走了多远
                float movedA = Vector3.Distance(a0.transform.position, posFront0);      // 让位卡：从它是前台槽出发走了多远
                float wantMove = 0.75f * moveSpan;                                      // 半程 OutQuad(0.5)=0.75
                float moveTol = Mathf.Max(0.03f, moveSpan * 0.03f);
                Check(Mathf.Abs(movedB - wantMove) <= moveTol && Mathf.Abs(movedA - wantMove) <= moveTol,
                      $"C2 ★ 半程两卡**都在**滑、且进度同为 OutQuad(0.5)=0.75：被点卡 b0 已走 {movedB:F4}、让位卡 a0 已走 {movedA:F4}；全程间距 {moveSpan:F4} × 0.75 = 期望 {wantMove:F4} ± {moveTol:F4}"
                    + "｜🧨 任一张没建补间/被覆盖（停在原槽 0）或只有一张在动 ⇒ 对不上期望 ⇒ 红；"
                    + "⚠️ 旧写法 `> 1f` 是绝对阈值大于本样本半程实际位移（≈0.8417）⇒ 误红，已订正为相对判据");
            }
            int qfm0, qfm1, qbm0, qbm1;
            QueueSpan(b0, out qfm0, out qfm1); QueueSpan(a0, out qbm0, out qbm1);
            Check(qfm0 == qf0 && qfm1 == qf0 && qbm0 == qb0 && qbm1 == qb0,
                  $"C3 ★★ 半程队列不回退：被点卡（前台）整档仍 {Span(qfm0, qfm1)} > 旧前台 {Span(qbm0, qbm1)}");
            float wantUp = Mathf.Lerp(CardFan.BackTint.r, CardFan.FrontTint.r, 0.75f);       // OutQuad(0.5) = 0.75
            float wantDown = Mathf.Lerp(CardFan.FrontTint.r, CardFan.BackTint.r, 0.75f);
            Near(b0.Tint.r, wantUp, 0.01f, "C4 ★ 半程着色（OutQuad(0.5)=0.75）：被点卡 0.65→白");
            Near(a0.Tint.r, wantDown, 0.01f, "C5 ★ 半程着色：让位卡 白→0.65（着色补间与位姿同一拍起步，不是补间完才突然变暗）");

            // ------------------------------------------------------------------ D · 补间完成（FinishSwap / OnComplete）
            CardTween.Advance(CardFan.SwapTime * 0.5f + 0.05f);
            Check(!pop.IsSwapping, "D0 补间跑完（累计 0.30s > 0.25s）：`FinishSwap` 收尾把 `_swapping` 清为 false（开闸）");
            Check(pop.FrontDef == defB0
                  && object.ReferenceEquals(pop.SlotView(0), b0) && object.ReferenceEquals(pop.SlotView(1), a0),
                  "D1 ★★ 完成回调**不会二次交换槽位**：前台仍是第一帧换好的被点卡、`SlotView(0/1)` 仍是 b0/a0（⛔ 若 `FinishSwap` 里又对调一次 ⇒ 复原回旧前台 ⇒ 红）");
            Check(b0.transform.GetSiblingIndex() == aSib0 && a0.transform.GetSiblingIndex() == bSib0,
                  "D2 ★★ 完成回调**不会二次交换 sibling**：两卡下标仍停在第一帧互换后的值");
            int qfe0, qfe1, qbe0, qbe1;
            QueueSpan(b0, out qfe0, out qfe1); QueueSpan(a0, out qbe0, out qbe1);
            Check(qfe0 == qf0 && qfe1 == qf0 && qbe0 == qb0 && qbe1 == qb0 && qfe0 > qbe0,
                  $"D3 ★★ 完成回调**不会二次重排 / 回退队列**：被点卡整棵子树仍全是前台档 {Span(qfe0, qfe1)}、旧前台仍全是后排档 {Span(qbe0, qbe1)}（收尾只做 lore / 按钮 / 日志 / 清 `_swapping`）");
            Near(b0.Tint.r, CardFan.FrontTint.r, 0.01f, "D4 ★ 收尾着色：被点卡（前台）到白 1.0");
            Near(a0.Tint.r, CardFan.BackTint.r, 0.01f, "D5 ★ 收尾着色：让位卡到 `cardInBackGroundColorTint` 0.65");
            Check(Vector3.Distance(b0.transform.position, posFront0) <= 0.02f && Vector3.Distance(a0.transform.position, posBack0) <= 0.02f,
                  $"D6 收尾位姿：被点卡站到原来的前台位（距 {Vector3.Distance(b0.transform.position, posFront0):F4}）、旧前台让到被点卡的槽位（距 {Vector3.Distance(a0.transform.position, posBack0):F4}）");
            Check(Mathf.Abs(b0.BaseScale - aBase0) <= 1e-4f && Mathf.Abs(a0.BaseScale - bBase0) <= 1e-4f
                  && Mathf.Abs(b0.transform.localEulerAngles.z - aRot0) <= 0.05f && Mathf.Abs(a0.transform.localEulerAngles.z - bRot0) <= 0.05f,
                  $"D7 收尾缩放 / 转角：被点卡 BaseScale={b0.BaseScale:F4}（应 {aBase0:F4}）· z={b0.transform.localEulerAngles.z:F3}°（应 {aRot0:F3}°）；旧前台 BaseScale={a0.BaseScale:F4}（应 {bBase0:F4}）· z={a0.transform.localEulerAngles.z:F3}°（应 {bRot0:F3}°）");
            // 已经收尾后再推几帧：OnComplete 不得被重复触发（状态一个都不许变）
            CardTween.Advance(0.05f);
            int qfx0, qfx1, qbx0, qbx1;
            QueueSpan(b0, out qfx0, out qfx1); QueueSpan(a0, out qbx0, out qbx1);
            Check(!pop.IsSwapping && object.ReferenceEquals(pop.SlotView(0), b0) && pop.FrontDef == defB0
                  && qfx0 == qf0 && qfx1 == qf0 && qbx0 == qb0 && qbx1 == qb0
                  && Mathf.Abs(b0.Tint.r - 1f) <= 0.01f && Mathf.Abs(a0.Tint.r - 0.65f) <= 0.01f,
                  "D8 完成后再推 0.05s：无重复回调 —— 槽位 / 队列 / 着色 / `_swapping` 全部保持收尾态");

            // ------------------------------------------------------------------ E · 点回原来那张（同一对卡第二趟：走队列材质克隆缓存）
            pop.SwapToFront(1);                     // SlotView(1) 现在是 a0（原主卡，原在后台 0.65）
            Check(pop.IsSwapping && pop.FrontDef == defA0
                  && object.ReferenceEquals(pop.SlotView(0), a0) && object.ReferenceEquals(pop.SlotView(1), b0),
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
            CardTween.Advance(CardFan.SwapTime + 0.05f);
            int qe3f0, qe3f1, qe3b0, qe3b1;
            QueueSpan(a0, out qe3f0, out qe3f1); QueueSpan(b0, out qe3b0, out qe3b1);
            Check(!pop.IsSwapping && pop.FrontDef == defA0
                  && object.ReferenceEquals(pop.SlotView(0), a0) && object.ReferenceEquals(pop.SlotView(1), b0)
                  && qe3f0 == qf0 && qe3f1 == qf0 && qe3b0 == qb0 && qe3b1 == qb0
                  && Mathf.Abs(a0.Tint.r - 1f) <= 0.01f && Mathf.Abs(b0.Tint.r - 0.65f) <= 0.01f
                  && Vector3.Distance(a0.transform.position, posFront0) <= 0.02f && Vector3.Distance(b0.transform.position, posBack0) <= 0.02f,
                  $"E6 ★ 第二趟收尾：前台回到原主卡 a0、队列 {Span(qe3f0, qe3f1)} / {Span(qe3b0, qe3b1)}、着色 a0={a0.Tint.r:F3} / b0={b0.Tint.r:F3}、位姿各回原槽 —— 来回换位可重复且无残留");
        }
        catch (Exception e)
        {
            _fail++;
            Debug.LogError(Tag + "FAIL 宿主抛异常（后面的断言没跑到，⛔ 别读成通过）：" + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            if (go != null) UnityEngine.Object.DestroyImmediate(go);
            WindowSounds.ResetCounters();
            CardTween.Mode = keepMode;
            CardView.DebugFrameTier = keepTier;
            CardView.BigCardOverdraw = keepBig;
            WFSoundPlayer.Enabled = keepSound;
        }
        Debug.Log("B473 换位层级 合计：✓ " + _pass + " / ✗ " + _fail + "（共 " + (_pass + _fail) + " 条）");
    }
}
