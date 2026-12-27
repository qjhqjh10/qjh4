// AllianceCreationPriceLayout.cs — 建盟价钮「费用图标 + 文本」的原版 HorizontalLayoutGroup 运行期重排
// （会话453 · N-08a；配套 `AllianceCreationPrice.cs` 的离线免费价）
//
// ============================ 原版证据（静态，逐处可读） ============================
//  ① `d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/PriceDisplay.cs`：
//       `Setup(string buttonText, Sprite iconSprite = null)` → 先 `text.text = buttonText`，
//       再 `icon.gameObject.SetActive(iconSprite != null)`（免费支 iconSprite=null ⇒ 隐藏），
//       末尾 **`if (contentFixer) contentFixer.FixLayout();`**。
//       `Setup(CurrencyValue)` 的免费支由 Ghidra `d:/2/tools/decomp_full/PriceDisplay__Setup.c` +
//       `PriceDisplay__SetupFree.c` 实证：`currency==null || type==0x28(free)` ⇒ `SetupFree()` →
//       官方词条 `MainMenu/Free` → `Setup(translation, null)`。
//       `PriceDisplayButton.Setup(Price)`（ILSpy `PriceDisplayButton.cs:152`）先置 Interactable 再转发 `priceDisplay.Setup(currencyValue)`；
//       `CreateAllianceMenu.Initialize`（ILSpy `CreateAllianceMenu.cs:149`）首句 `createButton.Setup(config.createAlliancePrice)`。
//  ② `d:/2/tools/decomp_full/LayoutGroupContentFixer__FixLayout.c` + ILSpy `LayoutGroupContentFixer.cs`：
//       `FixLayout()` 遍历 `layouts[]`，对每项 `LayoutRebuilder.ForceRebuildLayoutImmediate(它的 RectTransform)`。
//  ③ `d:/2/tools/assetripper_out/ExportedProject/Assets/Social Submenu Variant.prefab`（原版 `MessagePopupWindowDuel` 同库同法）：
//       `Price Display` GO 1855482821919830：`HorizontalLayoutGroup`(114881636460547337) +
//       `LayoutGroupContentFixer`(114713896698343571，`layouts=[114881636460547337]`、`fixOnEnable=1`) +
//       `AspectRatioFitter`(114477976340575665 宽控高4.884803) + `PriceDisplay`(114359389490549736)。
//       HLG：`m_Padding=0` · `m_ChildAlignment=4`(MiddleCenter) · `m_Spacing=0` ·
//       `m_ChildForceExpandWidth=0` · `m_ChildForceExpandHeight=1` · `m_ChildControlWidth=0` · `m_ChildControlHeight=1` ·
//       `m_ChildScaleWidth=1` · `m_ChildScaleHeight=1`。
//       `icon`：LayoutElement 全 −1 · `m_LocalScale=(1.2,1.2,1)` · `m_SizeDelta=(46.91326,46.91326)` · pivot(.5,.5)。
//       `text`：TMP `1000` auto[13.46~40] base39 Center/Capline NoWrap · **`ContentSizeFitter.m_HorizontalFit=2(PreferredSize)`** ·
//       `m_SizeDelta=(67.06,46.91326)` · `m_LocalScale=(1,1,1)` · pivot(.5,.5)。
//       `Price Display` 自身 RectTransform：`anchorMin=(0.037843835,0.108476974)` · `anchorMax=(0.9543087,0.876549)` ·
//       `m_AnchoredPosition=(0,0)` · `m_SizeDelta=(0,-13.596216)` · `m_Pivot=(.5,.5)`；父 = `Price Display Button`。
//  ④ 重排算法 = 本机 `Unity/MyGame/Library/PackageCache/com.unity.ugui@27635d171b1a/Runtime/UGUI/UI/Core/Layout/`
//       `HorizontalOrVerticalLayoutGroup.cs` 的 `CalcAlongAxis` / `SetChildrenAlongAxis` / `GetChildSizes`
//       + `LayoutGroup.cs` 的 `GetStartOffset` / `GetAlignmentOnAxis` / `SetChildAlongAxisWithScale`（逐行现读）。
//       主轴水平（controlSize=false）：`GetChildSizes` 直接取 **`child.sizeDelta.x`**（文字那格由 ContentSizeFitter 写成它的首选宽），
//       `childForceExpand=false` ⇒ flexible=0；`useScale=true` ⇒ 图标占位宽 = `46.91326 × 1.2 = 56.295912`。
//       全部子件 totalPreferred ≤ 组宽 时 `pos = (组宽 − totalPreferred) × 0.5`；否则 pos 保持 padding.left=0。
//       图标格左沿 = `pos + 46.91326×(1.2−1)÷2`（模板 = 52.903+4.690 → 绝对 495.147）；
//       文字格左沿 = 图标格之后 `pos += 46.91326×1.2`（模板 = 109.199 → 绝对 546.752）。
//       ⇒ **模板态（icon 可见 + "1000" 宽67.06）算出 icon 布局框 495.147..542.060、text 546.752..613.812**，
//         与 `工具/menu_dump.py bundle_menus_assets_all "Social Submenu Variant" --depth 16 --md` 的原始读数
//         `icon 495.15..542.06` / `text 546.75..613.81` 逐位吻合（误差 < 0.01px，仅 dump 两位小数取整）
//         ⇒ 模型 = 原版 prefab 的那套布局，不是照复刻旧常量倒推。
//  ⑤ **免费态（icon  inactive）**：HLG 只排仍激活的 `text` 一个子件（uGUI `LayoutGroup.rectChildren` 只含 active 子件，
//       `SetChildrenAlongAxis` 循环也不会遇到隐藏图标）。文字格首选宽 = ContentSizeFitter 量出的「Free/免费」宽（< 组宽 229.16）；
//       `pos=(229.16−w)×0.5` ⇒ 锚点 x(local) = pos + w×0.5 = **组宽的一半 = 114.58** ⇒
//       **文字中心 = `Price Display` 组中心 = 绝对 x 552.134（六位：552.13387）**，与语言/字宽无关；
//       左/右 = 552.134 ∓ w/2。纵向 HLG 不管（`m_ChildControlHeight=1` 只改高，不改 x/y锚点），文字仍 Center/Capline，
//       高度仍 46.913（y 730.73..777.65）。
//       ⇒ **原版运行期一定会重排：免费态文字重心从模板「1000」的 x≈580.28 左移约 28.15px 到 552.13**；
//         「保留原矩形不动」与 ④⑤ 的静态判据矛盾，不是原版行为。
//
// ============================ 复刻侧怎么做（只动这一处价格文本） ============================
//  复刻的 Shell 版面是「绝对 PxRect + 世界空间 Label」，没有挂真的 uGUI LayoutGroup（见 MenuDraw）。
//  这里不新增 GameObject/组件，只把 ④ 的主轴算式落成纯函数 `Compute(iconActive, textWidthPx)` 供断言对拍，
//  并在**免费默认价**（`ShowsCurrencyIcon==false`，即当前离线占位 C1×0）时把复刻价签排成 ⑤：
//    a. 文字宽度：原版那格的宽度是 ContentSizeFitter 量出来的**首选宽**。复刻借 `Label` 自己的公开口
//       `SetAutoFitBox`（与 `MenuDraw.TextBox` 建它时同一组实参 40 / auto[13.46~40] / base39 / 框高 priceTextR.H）
//       先把 TMP 的排版框放宽到足以容纳最大字号，再 `SetWrapping(false)`（原版 NoWrap），
//       然后读 `Label.WorldW`（TMP `textBounds` 真测量）与 `TMP_Text.preferredWidth` 取宽（px）。
//    b. 按 `Compute(false, w)` 得最终左/右；把 Label 根节点挪到该矩形的中心（`MenuDraw.Local`，与建它时同一换算）。
//    c. 若量到了有效宽 w：把 TMP 排版框收窄到 `w + 0.5px` 余量（对齐原版 ContentSizeFitter 把 sizeDelta.x 写成首选宽；
//       余量是 🔶 自设计的浮点保险，防边界舍入把最大字号误缩一档；视觉居中只由 a/b 的宽度与根节点中心决定）。
//       没量到有效宽（TMP 在但读数无效/未就绪）：**仍然**把根节点放到 HLG 组中心（单子件中心 = 组中心，与宽度无关；
//       模型里只用模板宽 67.06 占位算出对称的左右读数），排版框保留放宽后的尺寸 ⇒ 激活后仍按最大字号居中渲染；
//       `LastMeasureValid=false` 如实记账。点阵后端（根本没有 TMP，`_tmp==null`）⇒ 返回 false、不移动并 `LogWarning` 出声。
//  付费/测试注入价（icon 可见）不在运行期重排：离线生产价恒为默认 C1×0 免费；`SetPriceForTest` 只换模型不改 UI。
//  `Compute(true, 67.06)` 仍可断模板态两格 = 原版 dump 读数，旧模板几何证据保留为纯函数断言。
//
// ============================ 🔶 自己设计的部分（服务器/运行期替代，非原版资产值） ============================
//  · 用 `Label.WorldW/preferredWidth` 复现 ContentSizeFitter 的「首选宽」读数、用 0.5px 余量护最大字号：
//    原版真实宽度由 TMP 在原字体资产上算，本地未启动原版动态采集 ⇒ 逐语言具体像素宽可能差零点几 px；
//    **中心 552.134 是布局恒等式，不依赖该测量**。剩余仅「具体像素宽/字距」待原版动态截图或运行期探针复核。
using System;
using TMPro;
using UnityEngine;

namespace CardPresentation
{
    public static class AllianceCreationPriceLayout
    {
        // ---- 原版 prefab 实读（见文件头 ③④）----
        /// <summary>复刻为 `Price Display Button` 取的按钮设计矩形（与 `AllianceSearchTab.BuildCreateView` 同一个值，原版 prefab 的按钮布局框）。</summary>
        public const float ButtonLeftPx = 428.09f;
        public const float ButtonWidthPx = 250.05f;
        /// <summary>`Price Display` 子 RectTransform 的横向锚（相对父按钮的拉伸锚）。</summary>
        public const float GroupAnchorMinX = 0.037843835f;
        public const float GroupAnchorMaxX = 0.9543087f;
        /// <summary>`Price Display` 组在画布 px 下的左沿/宽/中心（由 ③ 的锚 + 父按钮矩形算出；模板 dump = 437.56..666.72）。</summary>
        public const float GroupLeftPx = ButtonLeftPx + ButtonWidthPx * GroupAnchorMinX;
        public const float GroupWidthPx = ButtonWidthPx * (GroupAnchorMaxX - GroupAnchorMinX);
        public const float GroupCenterPx = GroupLeftPx + GroupWidthPx * 0.5f;

        /// <summary>`icon` 的 `m_SizeDelta.x`（布局框宽；视觉宽再乘 `m_LocalScale.x`）。</summary>
        public const float IconSizeDeltaPx = 46.91326f;
        public const float IconScaleX = 1.2f;
        /// <summary>HLG 主轴里图标实际占的推进量 = `child.sizeDelta.x × child.localScale.x`（`m_ChildScaleWidth=1`）。</summary>
        public const float IconAdvancePx = IconSizeDeltaPx * IconScaleX;
        /// <summary>`m_Spacing = 0` · `m_Padding = (0,0,0,0)` · `m_ChildAlignment = 4 (MiddleCenter)` ⇒ 主轴对齐系数 `(4 % 3) × 0.5 = 0.5`。</summary>
        public const float SpacingPx = 0f;
        public const float AlignmentOnAxis = 0.5f;
        /// <summary>原版模板 `text` 的 `m_SizeDelta.x`（"1000" 时 ContentSizeFitter 后的宽）；只用于模板态对拍。</summary>
        public const float TextTemplateWidthPx = 67.06f;
        /// <summary>原版模板 `text` 布局框的纵向两条边（dump：730.73..777.65）。HLG 水平轴不改 y。</summary>
        public const float TextRectY1Px = 730.73f;
        public const float TextRectY2Px = 777.65f;
        public const float TextRectHeightPx = TextRectY2Px - TextRectY1Px;

        /// <summary>🔶 自设计（复刻测量用）：量首选宽时先把 TMP 排版框放宽到这么大（px），保证 auto-size 不因旧模板框 67.06 偏窄而缩字号。</summary>
        public const float MeasureBoxPx = 512f;
        /// <summary>🔶 自设计（复刻测量用）：收窄到首选宽时给排版框留的浮点余量（px）；不参与居中。</summary>
        public const float FitCushionPx = 0.5f;
        const float MinSaneWidthPx = 1f;

        /// <summary>一次 HLG 主轴布局的结果（全部为画布 px、绝对坐标；图标给「布局框」与「×1.2 视觉框」两套）。</summary>
        public struct Result
        {
            public bool IconActive;
            public float TextWidthPx;
            public float TotalPreferredPx;
            /// <summary>`SetChildrenAlongAxis` 里的起始 `pos`（相对组左沿、已乘缩放前的布局单位）。</summary>
            public float StartLocalPx;
            /// <summary>图标布局框（`RectTransform` 的 sizeDelta 宽 46.913，dump 的「绝对矩形」即此）。</summary>
            public float IconLeftPx, IconRightPx, IconCenterPx;
            /// <summary>图标视觉框（布局框 × `m_LocalScale.x = 1.2`，居中于锚点）。</summary>
            public float IconVisualLeftPx, IconVisualRightPx;
            /// <summary>文字布局框（scale=1 ⇒ 布局框 = 视觉框）。</summary>
            public float TextLeftPx, TextRightPx, TextCenterPx;
        }

        /// <summary>= 原版 `HorizontalOrVerticalLayoutGroup.SetChildrenAlongAxis(axis=0)` 的主轴那一段（参数 = prefab ③）。
        /// <paramref name="iconActive"/> = `icon.gameObject.activeSelf`（免费支被 `PriceDisplay.Setup` 关掉 ⇒ false）；
        /// <paramref name="textWidthPx"/> = 文字子件当时的 `sizeDelta.x`（原版 = ContentSizeFitter 首选宽）。</summary>
        public static Result Compute(bool iconActive, float textWidthPx)
        {
            if (float.IsNaN(textWidthPx) || float.IsInfinity(textWidthPx) || textWidthPx < 0f) textWidthPx = 0f;

            float total = (iconActive ? IconAdvancePx : 0f) + textWidthPx;
            float pos = 0f;                                              // padding.left
            float surplus = GroupWidthPx - total;
            if (surplus > 0f)
            {
                // totalFlexible == 0（expandW=0 且 controlW=0 ⇒ flexible 恒 0）⇒ GetStartOffset(0, total − padding.horizontal)
                float required = total;                                  // padding.horizontal = 0
                pos = (GroupWidthPx - required) * AlignmentOnAxis;       // padding.left + surplus * 0.5
            }

            var r = new Result
            {
                IconActive = iconActive,
                TextWidthPx = textWidthPx,
                TotalPreferredPx = total,
                StartLocalPx = pos,
            };
            if (iconActive)
            {
                // SetChildAlongAxisWithScale(child, 0, pos, 1.2):
                // anchoredPosition.x = pos + sizeDelta.x * pivot.x(0.5) * scale(1.2)；矩形中心即 pivot 所在的锚点位置。
                float anchorLocal = pos + IconSizeDeltaPx * 0.5f * IconScaleX;
                r.IconCenterPx = GroupLeftPx + anchorLocal;
                r.IconLeftPx = r.IconCenterPx - IconSizeDeltaPx * 0.5f;
                r.IconRightPx = r.IconCenterPx + IconSizeDeltaPx * 0.5f;
                r.IconVisualLeftPx = r.IconCenterPx - IconSizeDeltaPx * IconScaleX * 0.5f;
                r.IconVisualRightPx = r.IconCenterPx + IconSizeDeltaPx * IconScaleX * 0.5f;
                pos += IconAdvancePx + SpacingPx;                        // pos += childSize * scaleFactor + spacing
            }
            // text: scale=1 · pivot.x=0.5 · 非拉伸锚 ⇒ 布局框左沿 = pos，锚点/中心 = pos + w/2。
            r.TextLeftPx = GroupLeftPx + pos;
            r.TextRightPx = r.TextLeftPx + textWidthPx;
            r.TextCenterPx = GroupLeftPx + pos + textWidthPx * 0.5f;
            return r;
        }

        // ---- 运行期读数（诊断/断言；进程内主线程静态）----
        /// <summary>最近一次 `ApplyFreeTextReflow` 是否量到有效首选宽（false = 走未就绪保底、没有移动）。</summary>
        public static bool LastMeasureValid { get; private set; }
        /// <summary>最近一次量到的文字首选宽（px；未量到为 0）。</summary>
        public static float LastMeasuredWidthPx { get; private set; }
        /// <summary>最近一次实际写回的 TMP 排版框宽（px；未量到 = 放宽后的测量框宽）。</summary>
        public static float LastBoxWidthPx { get; private set; }
        /// <summary>最近一次是否真的把 Label 根节点排到了免费态中心。</summary>
        public static bool LastReflowApplied { get; private set; }

        static void Note(bool applied, bool measured, float measuredPx, float boxPx)
        {
            LastReflowApplied = applied; LastMeasureValid = measured; LastMeasuredWidthPx = measuredPx; LastBoxWidthPx = boxPx;
        }

        /// <summary>免费价（原版 icon 隐藏）时把 PriceDisplay 的 text 排成 ⑤（HLG 单子件 MiddleCenter）。
        /// 参数 = 建模签时同一组数（`MenuDraw.TextBox` 的 fontPx / autoMin / autoMax / autoBase 与框高 px）。
        /// 返回 true = 已按免费态搬根节点（`LastMeasureValid` 另记宽度是否量到；没量到时仍居中、排版框留宽）；
        /// false = 没动（label 空 / 点阵后端没有 TMP），后者 `Debug.LogWarning` 出声。</summary>
        public static bool ApplyFreeTextReflow(Label label, float fontPx, float autoMinPx, float autoMaxPx, float autoBasePx, float boxHeightPx)
        {
            if (label == null) { Note(false, false, 0f, 0f); return false; }
            TMP_Text tmp = label.GetComponentInChildren<TMP_Text>(true);
            if (tmp == null)
            {
                Note(false, false, 0f, 0f);
                Debug.LogWarning("[AlliancePrice] 免费态重排：价签不是 TMP 后端（点阵/未建）⇒ 保留模板位，未重排（不假装已排）。");
                return false;
            }
            if (boxHeightPx <= 0f) boxHeightPx = TextRectHeightPx;

            float pxPerWorld = 1f / LayoutSpace.Px(1f);
            float worldH = LayoutSpace.Px(boxHeightPx);
            float wideWorld = LayoutSpace.Px(MeasureBoxPx);

            // a. 先放宽排版框 → 与原版一样在最大字号下量这段文字的首选宽（SetAutoFitBox 的实参 = 建价签时那组）。
            label.SetAutoFitBox(wideWorld, worldH, autoMinPx, autoMaxPx, autoBasePx);
            label.SetWrapping(false);                    // 原版 m_TextWrappingMode=0；SetAutoFitBox 内部会写回 Normal ⇒ 这里显式还原

            float measuredPx = 0f;
            float boundsWorld = label.WorldW;            // TMP textBounds 真测量（世界单位）
            if (IsSane(boundsWorld)) measuredPx = Mathf.Max(measuredPx, boundsWorld * pxPerWorld);
            float prefWorld = tmp.preferredWidth;        // TMP 自己的首选宽（原版 ContentSizeFitter 读的就是它，世界单位）
            if (IsSane(prefWorld)) measuredPx = Mathf.Max(measuredPx, prefWorld * pxPerWorld);

            bool measured = measuredPx >= MinSaneWidthPx && measuredPx <= MeasureBoxPx;
            float boxPx = MeasureBoxPx;
            if (measured)
            {
                // c. 收窄到首选宽（+ 🔶 余量），等价于 ContentSizeFitter 把子件 sizeDelta.x 写成首选宽。
                boxPx = measuredPx + FitCushionPx;
                label.SetAutoFitBox(LayoutSpace.Px(boxPx), worldH, autoMinPx, autoMaxPx, autoBasePx);
                label.SetWrapping(false);
            }

            // b. 自由价 = icon inactive ⇒ HLG 只排一个 text 子件；中心 = 组中心 552.134。
            //    未量到宽度时：排版框保留放宽后的宽（激活后最大字号居中），模型暂用模板宽 67.06 仅算出对称的左右读数；
            //    单子件且宽 ≤ 组宽时中心恒为组中心，不依赖这个保底宽（LastMeasureValid=false 如实记账）。
            Result lay = Compute(false, measured ? measuredPx : TextTemplateWidthPx);
            Transform parent = label.transform.parent;
            if (parent != null)
                label.transform.localPosition = MenuDraw.Local(parent, lay.TextLeftPx, TextRectY1Px, lay.TextRightPx, TextRectY2Px);

            Note(true, measured, measured ? measuredPx : 0f, boxPx);
            return true;
        }

        static bool IsSane(float world)
        {
            return !float.IsNaN(world) && !float.IsInfinity(world) && world > 0f && world < 1000f;
        }

        /// <summary>纯函数自检（两态都断）：模板态复现原版 dump 两格；免费态中心 = 组中心；阈值两侧换位（证明不是常量）。</summary>
        public static bool SelfCheck(out string why)
        {
            why = null;
            Result tpl = Compute(true, TextTemplateWidthPx);
            if (Mathf.Abs(tpl.IconLeftPx - 495.15f) > 0.02f || Mathf.Abs(tpl.IconRightPx - 542.06f) > 0.02f)
            { why = "模板态 icon 布局框应 ≈495.15..542.06，实得 " + tpl.IconLeftPx.ToString("F3") + ".." + tpl.IconRightPx.ToString("F3"); return false; }
            if (Mathf.Abs(tpl.TextLeftPx - 546.75f) > 0.02f || Mathf.Abs(tpl.TextRightPx - 613.81f) > 0.02f)
            { why = "模板态 text 布局框应 ≈546.75..613.81，实得 " + tpl.TextLeftPx.ToString("F3") + ".." + tpl.TextRightPx.ToString("F3"); return false; }
            if (Mathf.Abs(tpl.IconVisualLeftPx - 490.456f) > 0.02f || Mathf.Abs(tpl.IconVisualRightPx - 546.752f) > 0.02f)
            { why = "模板态 icon 视觉框（×1.2）应 ≈490.456..546.752，实得 " + tpl.IconVisualLeftPx.ToString("F3") + ".." + tpl.IconVisualRightPx.ToString("F3"); return false; }

            Result free88 = Compute(false, 88f);
            if (!free88.IconActive && Mathf.Abs(free88.TextCenterPx - GroupCenterPx) > 1e-4f)
            { why = "免费态文字中心应 = 组中心 " + GroupCenterPx.ToString("F3") + "，实得 " + free88.TextCenterPx.ToString("F3"); return false; }
            if (Mathf.Abs(free88.TextLeftPx - (GroupCenterPx - 44f)) > 1e-4f || Mathf.Abs(free88.TextRightPx - (GroupCenterPx + 44f)) > 1e-4f)
            { why = "免费态宽88应左右各 44px 对称于中心（实得 " + free88.TextLeftPx.ToString("F3") + ".." + free88.TextRightPx.ToString("F3") + "）"; return false; }
            // 灭自证：两态/两宽结果必须不同（若有人把位置写成常量，这里必红）
            if (Mathf.Abs(tpl.TextCenterPx - free88.TextCenterPx) < 10f)
            { why = "模板态（双件）与免费态（纯文本）中心不应相同"; return false; }
            Result free67 = Compute(false, TextTemplateWidthPx);
            if (Mathf.Abs(free67.TextLeftPx - free88.TextLeftPx) < 1f)
            { why = "免费态宽 67.06 与 88 的左沿不应相同（宽度没参与换算）"; return false; }
            return true;
        }
    }
}
