// B475_BigArtOverflow_Assert.cs — 会话475 · 大图单位卡「未裁整板 + ArtOverflow」几何/材质/状态轴回归
//
// 背景（原版一手判据全文见 `Core/CardView.cs` 的 `BigArtScreenScale` 上方会话475订正 与 `_tmp_view/s475_bigart/notes.md`）：
//   · 原版 `CardUI.prefab`：`2DCard/Front/CardImage` RectTransform 2.7484²、anchor/pivot 居中、anchoredPosition (0,−0.044)（Front 局部；Front 自持 +0.08）。
//     `CardImageController.ChangeState(Big)` 只把 `localScale = originalImageScale(1,1,1) × bigSizeMultiplier(1.27)`，**不动 localPosition**；
//     原版没有任何把立绘几何裁进卡体的 Mask：`Everguild/Card ImageUI` 的 `_Clamp_Range` 只在 UV 矩形内把 α 顶到 1（`mad_sat`），矩形外沿用贴图 α。
//     `art_um47.png` 671×1024 RGBA：RGB 是整幅插画，alpha 只在剑/光环/肩甲/披风等剪影处为实（alpha≥128 的 bbox x7..604,y5..472，顶在纹素 y=5 附近、x≈15..20）。
//     ⇒ 剑尖超出卡体上沿是**板自身的像素**，不是被任何矩形放出来的。
//   · D4 会话473/474 的近似：`ArtMeshInFrame` 无条件把板几何裁到 Front 局部 ±Width/2×±Height/2 再反算 UV ⇒ 越框顶点/UV 被丢掉 → 剑尖被平切成一条直线；
//     `BigArtScreenDy=0.039` 又把整幅抬高了 0.039×F≈8.1px。会话475 实测订正：Dy=0、Scale 保持 1.224；大图单位卡改走 `ArtFullBoardMesh`（未裁整板、全幅 UV）。
//
// 本宿主覆盖（⚠️ 子代理只做 Roslyn 类型检查；下列「预期通过」由主对话 Unity 实跑确认，不是本代理宣称已通过）：
//   G 几何：大图单位卡（Uriel Ventris · UM47 · 671×1024）的 `_artFront` 与框下 `_art` = 同一块未裁整板；bounds / 四顶点 / UV / 越框方向 / 剑尖纹素落点。
//   M 材质/α 分工：`_art` = `CardPresentation/ArtOverflow` + `_ClampOn=1` + BIG `_ClampUv`（贴图局部 uv）；`_artFront` = `CardPresentation/CardSprite` 真 α 压框。
//   S 状态轴（批处理瞬时支）：ArtOverdraw / UseOverDraw 关→小图档老路径；开→未裁整板；缓存幂等。
//   T 补间（CardTween Manual）：起手/中间/终态；收尾恢复小图档 Opaque；再进 Big 回到原网格；再循环幂等。
//   X 总开关/出生轴：BigCardOverdraw=false 不建 `_artFront`；useOverDraw:false / artOverdraw:false 出生即小图档。
//   N 非单位卡：战术/防御大图生产网格仍 = 旧 `ArtMeshInFrame` 参考（逐顶点）；灭自证 gate 关闭时同样走旧裁剪路径。
//   W 小卡：`UseFrontLayer=false` 出厂、不建 `_artFront`、`_art` 仍是 `ArtOpaque` 的小卡板（无任何未裁整板/前景层外溢）。
//
// 用法（⚠️ 主对话跑；子代理不跑 Unity）：
//   unset ELECTRON_RUN_AS_NODE && "D:/Unity/Hub/Editor/6000.3.23f1/Editor/Unity.exe" -batchmode -quit \
//     -projectPath "D:\4\Unity\MyGame" -executeMethod B475_BigArtOverflow_Assert.Run -logFile -
using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using CardPresentation;
using RuleEngine;

public static class B475_BigArtOverflow_Assert
{
    const string Tag = "[B475] ";
    static int _pass, _fail;
    public static int Pass { get { return _pass; } }
    public static int Fail { get { return _fail; } }

    static void Check(bool ok, string msg)
    {
        if (ok) { _pass++; Debug.Log(Tag + "PASS " + msg); }
        else { _fail++; Debug.LogError(Tag + "FAIL " + msg); }
    }

    // ---- 独立真值（不读产品常量）----
    // 原版 prefab：CardImage 方板 2.7484；bigSizeMultiplier 1.27；Minion/Hero 的 cardScales=1 ⇒ 单位卡 Big 整板 2.7484×1.27。
    const float OrigSquare = 2.7484f;
    const float OrigBigMul = 1.27f;
    const float ArtPngW = 671f, ArtPngH = 1024f;   // art_um47.png 实测尺寸（原版 sprite rect 670.5×1024 @1024² 画布裁块）
    const float Cover = 1.04f;                     // D4 ArtCoverMargin（ArtBoard 的留白系数）
    const float SExpect = 1.224f;                  // 会话475 实测保留：屏上 px/纹素与原版同值
    // 由 ArtBoard(art, S, 1, dy=0) 纯算术：w = 2.7484×(671/1024)×1.04×1.224；h = 2.7484×1.04×1.224；cy=−0.044
    const float ExpW = 2.292542f, ExpH = 3.498603f, ExpCy = -0.044f;
    const float ExpRoleY = 0.0f;                   // 会话475：Big 不再抬升

    static CardDef FindByName(List<CardDef> pool, string name)
    {
        foreach (var d in pool) if (d != null && d.Name == name) return d;
        return null;
    }

    static MeshRenderer LayerMr(CardView v, string layerName)
    {
        if (v == null) return null;
        foreach (var mr in v.GetComponentsInChildren<MeshRenderer>(true))
            if (mr != null && mr.gameObject.name == layerName) return mr;
        return null;
    }

    static Material MatOf(CardView v, string layerName)
    {
        var mr = LayerMr(v, layerName);
        return mr != null ? mr.sharedMaterial : null;
    }

    static string ShaderName(Material m) { return (m != null && m.shader != null) ? m.shader.name : "<null>"; }

    /// <summary>逐顶点 + 逐 UV 比较（容差 tol）。</summary>
    static bool MeshNear(Mesh a, Mesh b, float tol = 1e-4f)
    {
        if (a == null || b == null) return object.ReferenceEquals(a, b);
        var va = a.vertices; var vb = b.vertices;
        var ua = a.uv; var ub = b.uv;
        if (va.Length != vb.Length || ua.Length != ub.Length) return false;
        float t2 = tol * tol;
        for (int i = 0; i < va.Length; i++) if ((va[i] - vb[i]).sqrMagnitude > t2) return false;
        for (int i = 0; i < ua.Length; i++) if ((ua[i] - ub[i]).sqrMagnitude > t2) return false;
        return true;
    }

    static bool Near(float a, float b, float tol) { return Mathf.Abs(a - b) <= tol; }

    static string SizeText(Mesh m)
    {
        if (m == null) return "<null>";
        var b = m.bounds;
        return $"{b.size.x:F4}×{b.size.y:F4}@({b.center.x:F4},{b.center.y:F4}) verts={m.vertexCount}";
    }

    public static void Run()
    {
        _pass = 0; _fail = 0;
        bool keepBig = CardView.BigCardOverdraw;
        bool keepGate = CardView.DebugDisableBigArtScaleGate;
        bool keepClamp = CardView.DebugDisableArtClamp;
        bool keepFront = CardView.UseFrontLayer;
        var keepMode = CardTween.Mode;
        var root = new GameObject("B475_root");
        try
        {
            Debug.Log(Tag + "===== B475 大图单位卡未裁整板 + ArtOverflow：几何 / 材质α / 状态轴 / 补间 / 非单位与小卡不回归 =====");
            CardView.BigCardOverdraw = true;
            CardView.DebugDisableBigArtScaleGate = false;
            CardView.DebugDisableArtClamp = false;

            var pool = CardDatabase.Load();
            var defU = FindByName(pool, "Uriel Ventris");
            var art = defU != null ? CardArt.Portrait(BattleDriver.ArtKey(defU)) : null;
            Check(defU != null && art != null,
                  "G0 前提：卡池里找得到 `Uriel Ventris` 且 `CardArt.Portrait` 取到立绘（实得 def=" + (defU != null) + " art=" + (art != null) + "）");
            if (defU == null || art == null) return;
            Check(art.width == 671 && art.height == 1024,
                  $"G0b 前提：立绘 PNG = 671×1024（原版单位卡 sprite rect 裁块；实得 {art.width}×{art.height}）");
            var udata = BattleDriver.ToCardData(defU, defU.Faction);
            Check(udata.isUnit && udata.artOverride == null,
                  $"G0c 前提：样本是单位卡（isUnit={udata.isUnit}）且无异画覆盖（artOverride={(udata.artOverride != null)}）");

            // ============================================================
            //  G + M · 大图单位卡（ZoomWindow 默认两轴 true ⇒ BigImageState）
            // ============================================================
            var dataU = udata;
            var vBig = CardView.Create(root.transform, dataU, "B475_big_unit", use: CardUse.ZoomWindow);
            Check(vBig != null && vBig.BigImage && vBig.ArtOverdraw && vBig.UseOverDraw,
                  "G1 前提：`Create(use: ZoomWindow)` 返回非 null、BigImage=true、两条轴出厂 true ⇒ BigImageState=true");
            if (vBig == null) return;
            Check(!vBig.BigStateTweenActive, "G1b 出生一次到位：没有在播的补间（_bigStateBaked 应记 true）");

            Mesh mFront = vBig.ArtFrontMeshForTest;
            Mesh mUnder = vBig.ArtLayerMeshForTest;
            Check(mFront != null && mUnder != null, "G2 大图单位卡建出了 `_artFront` 与 `_art` 两层网格（实得 " + (mFront != null) + " / " + (mUnder != null) + "）");
            if (mFront == null || mUnder == null) return;
            Check(object.ReferenceEquals(mFront, mUnder),
                  "G3 `_artFront` 与框下 `_art` 交给渲染器的是**同一份**网格实例（单层整幅放大立绘的几何；不是一大一小两块）");
            Check(vBig.ArtFrontShown && vBig.ArtLayerShown,
                  "G3b `_artFront` 亮着且框下 `_art` 仍显示（_artFront 压框剪影 + _art 框下整幅 = 同一块放大板）");

            var bb = mFront.bounds;
            Check(Near(bb.size.x, ExpW, 0.001f) && Near(bb.size.y, ExpH, 0.001f),
                  $"G4 新网格 bounds ≈ **未裁放大整板**：期望 {ExpW:F4}×{ExpH:F4} 卡单位（= 2.7484×(671/1024)×1.04×1.224 / 2.7484×1.04×1.224），实得 {bb.size.x:F4}×{bb.size.y:F4}");
            Check(Near(bb.center.x, 0f, 1e-4f) && Near(bb.center.y, ExpCy, 5e-4f),
                  $"G5 板中心 = (0, {ExpCy:F3})（原版 prefab CardImage.localPosition 的 Front 局部 y=−0.044；Big 只放大不改中心；实得 ({bb.center.x:F4},{bb.center.y:F4})）");

            var vv = mFront.vertices;
            var uu = mFront.uv;
            float hw = ExpW * 0.5f, cy = bb.center.y, hh = ExpH * 0.5f;
            bool vertsOk = vv.Length == 4 && uu.Length == 4
                && Near(vv[0].x, -hw, 0.001f) && Near(vv[0].y, cy - hh, 0.001f)
                && Near(vv[1].x, hw, 0.001f) && Near(vv[1].y, cy - hh, 0.001f)
                && Near(vv[2].x, hw, 0.001f) && Near(vv[2].y, cy + hh, 0.001f)
                && Near(vv[3].x, -hw, 0.001f) && Near(vv[3].y, cy + hh, 0.001f);
            Check(vertsOk,
                  "G6 四顶点 BL/BR/TR/TL = ±w/2、cy±h/2（未裁：不再被夹到 ±Width/2×±Height/2）—— 实得 "
                  + (vv.Length == 4 ? $"({vv[0].x:F3},{vv[0].y:F3})({vv[1].x:F3},{vv[1].y:F3})({vv[2].x:F3},{vv[2].y:F3})({vv[3].x:F3},{vv[3].y:F3})" : "verts=" + vv.Length));
            Check(uu.Length == 4 && Near(uu[0].x, 0f, 1e-5f) && Near(uu[0].y, 0f, 1e-5f)
                  && Near(uu[1].x, 1f, 1e-5f) && Near(uu[1].y, 0f, 1e-5f)
                  && Near(uu[2].x, 1f, 1e-5f) && Near(uu[2].y, 1f, 1e-5f)
                  && Near(uu[3].x, 0f, 1e-5f) && Near(uu[3].y, 1f, 1e-5f),
                  "G7 UV = 全幅 0..1（BL(0,0) BR(1,0) TR(1,1) TL(0,1)）—— 不再按裁后矩形反算成 u[0.0436,0.9564] v[0.0253,0.9774] 之类");

            // 旧 `ArtMeshInFrame` 参考（保留给其它调用/非单位卡；此处仅作「旧近似会裁成什么」的对照）
            var mOld = CardView.ArtMeshForTest(art, SExpect, null, false, 0, 1f, ExpRoleY);
            Check(mOld != null && Near(mOld.bounds.size.x, 2.0927f, 0.001f) && Near(mOld.bounds.size.y, 3.3313f, 0.001f)
                  && Near(mOld.bounds.center.y, 0f, 0.001f),
                  $"G8 对照：旧 `ArtMeshInFrame` 路径（ArtMeshForTest）仍把同一张板裁成卡体 {2.0927f}×{3.3313f}@y0（实得 {SizeText(mOld)}）—— 新生产网格与它不同（宽 {bb.size.x:F4} vs {mOld.bounds.size.x:F4}），且 `ArtMeshInFrame` 本身未被改动、其它调用照旧拿到裁后网格");

            // 越框方向（Front 局部坐标；Width/Height 是 2DCard 尺寸，而 D4 层挂在 Front(+0.08) 下，旧裁剪窗口是 Front 局部 ±W/2×±H/2）
            float clipHalfW = CardView.Width * 0.5f;       // 1.04635
            float clipHalfH = CardView.Height * 0.5f;      // 1.66565（旧硬裁上沿）
            float top = bb.max.y, bottom = bb.min.y, left = bb.min.x, right = bb.max.x;
            Check(top - clipHalfH > 0.03f,
                  $"G9 整板上沿越出卡体上沿：板顶 y={top:F4} > Height/2={clipHalfH:F4}，越出 {top - clipHalfH:F4} 卡单位（≈{(top - clipHalfH) * 208.66f:F1}px@1600×900）—— 旧几何在这里被平切");
            Check(hw - clipHalfW > 0.09f && right - clipHalfW > 0.09f,
                  $"G10 整板左右两侧都越出卡体：±{hw:F4} vs ±Width/2=±{clipHalfW:F4}，每侧越出 {hw - clipHalfW:F4} 卡单位（≈{(hw - clipHalfW) * 208.66f:F1}px）—— 旧几何同时被左右竖线切");
            Check(clipHalfH - bottom > 0.12f,
                  $"G11 整板下沿也越出：板底 y={bottom:F4} < −Height/2={-clipHalfH:F4}，越出 {clipHalfH - bottom:F4} 卡单位（≈{(clipHalfH - bottom) * 208.66f:F1}px）");
            float realBodyTopLocal = clipHalfH - CardView.FrontAposY;   // Front 局部里的 2DCard 实际上沿 = 1.58565
            Check(top - realBodyTopLocal > 0.11f,
                  $"G12 相对 2DCard 真实卡体上沿（Front 局部 y={realBodyTopLocal:F4} = Height/2 − FrontAposY 0.08）：板顶越出 {top - realBodyTopLocal:F4} 卡单位（≈{(top - realBodyTopLocal) * 208.66f:F1}px）");
            Check(vBig.ArtFrontZ < vBig.FrameZ && Near(vBig.ArtFrontZ, -0.008f, 1e-4f) && Near(vBig.ArtZ, 0.03f, 1e-4f),
                  $"G13 层序不变：`_artFront` z={vBig.ArtFrontZ:F3}（−0.008，比卡框 FrameZ={vBig.FrameZ:F1} 更靠相机 → 剪影压在框上）· 框下 `_art` z={vBig.ArtZ:F3}（+0.03，被框盖着）");

            // 剑尖纹素落点：art_um47 alpha≥128 的最顶一行 y=5、x≈15..20；取 (16.5,5.5) 纹素中心（离线 alpha 分析，见 notes）
            float tu = (16.5f / ArtPngW);                 // 纹素中心 x=16.5
            float tv = 1f - (5.5f / ArtPngH);             // 贴图 v 自下往上；顶部纹素 y=5.5
            Vector3 tipLocal = vv[0] + (vv[1] - vv[0]) * tu + (vv[3] - vv[0]) * tv;
            Check(tipLocal.x >= bb.min.x && tipLocal.x <= bb.max.x && tipLocal.y >= bb.min.y && tipLocal.y <= bb.max.y,
                  $"G14 剑尖纹素落点仍在网格内：纹素(16.5,5.5) → 局部 ({tipLocal.x:F4},{tipLocal.y:F4})，板范围 x[{bb.min.x:F3},{bb.max.x:F3}] y[{bb.min.y:F3},{bb.max.y:F3}]");
            Check(tipLocal.y - clipHalfH > 0.015f && -clipHalfW - tipLocal.x > 0.03f,
                  $"G15 剑尖方向：该纹素局部 y={tipLocal.y:F4} 高出旧裁剪上沿 +{clipHalfH:F4} 达 {tipLocal.y - clipHalfH:F4} 卡单位（>{0.015f}）；x={tipLocal.x:F4} 在旧裁剪左沿 {-clipHalfW:F4} 外侧 {(-clipHalfW - tipLocal.x):F4} 卡单位（>{0.03f}）—— 旧方案里被平切的正是这块越框圆环内的剪影，新未裁整板把它保留在网格内（G14）");

            // ---- 材质 / α 分工 ----
            var matUnder = MatOf(vBig, "art");
            var matFront = MatOf(vBig, "artFront");
            Check(matUnder != null && matFront != null, "M0 前提：取得到 `art` / `artFront` 两层的 MeshRenderer 材质");
            Check(ShaderName(matUnder) == "CardPresentation/ArtOverflow" && matUnder.HasProperty("_ClampOn") && matUnder.HasProperty("_ClampUv"),
                  "M1 框下 `_art` 材质 = `CardPresentation/ArtOverflow` 且带 `_ClampOn`/`_ClampUv`（原版 `_Clamp_Range` 的 α 提升语义；实得 " + ShaderName(matUnder) + "）");
            float clampOn = matUnder != null && matUnder.HasProperty("_ClampOn") ? matUnder.GetFloat("_ClampOn") : -1f;
            Check(Near(clampOn, 1f, 1e-3f) && vBig.ArtFrontClampOnForTest > 0.5f,
                  $"M2 大图档 `_ClampOn` = 1（矩形内 α=saturate(tex.a+1)=1 整幅不透明；实得 mat={clampOn:F3} probe={vBig.ArtFrontClampOnForTest:F3}）");
            Vector4 uvB = matUnder != null && matUnder.HasProperty("_ClampUv") ? matUnder.GetVector("_ClampUv") : Vector4.zero;
            // 独立算术：原版 _Clamp_Range BIG=(x0.75,y0.89,z0.25,w0.1) 作用于 1024² 全贴图的 u∈(0.25,0.75]、v∈(0.10,0.89]；
            // 本 PNG = 原贴图水平居中裁块 spanU=671/1024、uMin=(1−spanU)/2 ⇒ 局部 u0=(0.25−uMin)/spanU=0.11848, u1=0.88152；v 满高不缩。
            const float EU0 = 0.118480f, EU1 = 0.881520f, EV0 = 0.10f, EV1 = 0.89f;
            Check(Near(uvB.x, EU0, 0.002f) && Near(uvB.y, EU1, 0.002f) && Near(uvB.z, EV0, 0.002f) && Near(uvB.w, EV1, 0.002f),
                  $"M3 `_ClampUv`（贴图局部 uv，v 自下往上）= ({EU0:F5},{EU1:F5},{EV0:F2},{EV1:F2}) 期望；实得 ({uvB.x:F5},{uvB.y:F5},{uvB.z:F4},{uvB.w:F4})；探针读口={vBig.ArtFrontClampUvForTest.ToString("F5")}");
            // 该矩形在卡面局部（Front 局部）里的位置 —— 与旧裁剪下看到的一致（提升区不因 Unclip 改变）
            float rx0 = bb.min.x + uvB.x * bb.size.x, rx1 = bb.min.x + uvB.y * bb.size.x;
            float ry0 = bb.min.y + uvB.z * bb.size.y, ry1 = bb.min.y + uvB.w * bb.size.y;
            float noH = OrigSquare * OrigBigMul;
            float nx0 = -0.25f * noH, nx1 = 0.25f * noH;
            float ny0 = ExpCy + (0.10f - 0.5f) * noH, ny1 = ExpCy + (0.89f - 0.5f) * noH;
            Check(Near(rx0, nx0, 0.01f) && Near(rx1, nx1, 0.01f) && Near(ry0, ny0, 0.01f) && Near(ry1, ny1, 0.01f),
                  $"M4 α 提升矩形换算回卡面局部 x[{rx0:F4},{rx1:F4}] y[{ry0:F4},{ry1:F4}] ≈ 原版 prefab 真值 x[{nx0:F4},{nx1:F4}] y[{ny0:F4},{ny1:F4}]（差 <0.01 卡单位≈2px；原版按整张 1024² 方板×1.27 算，D4 用 671 裁块×1.04×1.224）");
            Check(ShaderName(matFront) == "CardPresentation/CardSprite" && matFront.HasProperty("_GreyScale"),
                  $"M5 框上 `_artFront` 材质 = `CardPresentation/CardSprite`（带 `_GreyScale`，`Blend One OneMinusSrcAlpha` 乘贴图真 α，**不是** ArtOpaque 忽略 α、也不是再用 ArtOverflow 顶 α；实得 {ShaderName(matFront)}）");
            Check(vBig.ArtFrontTexture == art && vBig.ArtLayerTexture == art,
                  "M6 `_artFront` 与 `_art` 的 mainTexture 都是这张 671×1024 立绘（同一份贴图；_art 的 mainTexture 在切 ArtOverflow 时由 SetArtUnderOverflow 从原 Opaque 材质接过来）");
            Check(vBig.ArtFrontShaderName == "CardPresentation/ArtOverflow" && MatOf(vBig, "art") != null && MatOf(vBig, "art").HasProperty("_ClampUv"),
                  "M7 探针读口 `ArtFrontShaderName`/`ArtFrontClampOnForTest`（读 `_art` 材质）与实况一致：ArtOverflow + ClampOn=" + vBig.ArtFrontClampOnForTest.ToString("F3"));

            // ============================================================
            //  S · 状态轴（非 play、Mode=Normal ⇒ 瞬时支）：关→老小图档；开→未裁整板
            // ============================================================
            CardTween.Mode = UpdateType.Normal;
            Mesh expBig = CardView.ArtFullBoardMeshForTest(art, SExpect, 1f, ExpRoleY);
            Mesh expSmallFront = CardView.ArtMeshForTest(art, 1f, vBig.FrameTexture, false, 1, 1f, 0f);
            Mesh expSmallUnder = CardView.ArtMeshForTest(art, 1f, vBig.FrameTexture, false, 0, 1f, 0f);
            Check(expBig != null && expSmallFront != null && expSmallUnder != null
                  && expBig.bounds.size.y > expSmallUnder.bounds.size.y + 0.05f
                  && !MeshNear(expSmallFront, expSmallUnder),
                  $"S0 参考网格齐且可区分：expBig {SizeText(expBig)}（未裁整板）· expSmallFront {SizeText(expSmallFront)}（小图档 clampKind1 裁后）· expSmallUnder {SizeText(expSmallUnder)}（小图档 clampKind0 裁后）");
            Check(MeshNear(mFront, expBig, 1e-4f) && object.ReferenceEquals(mFront, expBig),
                  $"S1 生产大图网格 = 未裁整板参考（逐顶点/逐 UV 相同且同一缓存实例）：生产 {SizeText(mFront)} vs 参考 {SizeText(expBig)}");

            vBig.ArtOverdraw = false;
            Check(!vBig.BigStateTweenActive && !vBig.ArtFrontShown && vBig.ArtLayerShown,
                  "S2 前台轴 `ArtOverdraw=false`（相关卡）⇒ 瞬时落小图档：补间不启、`_artFront` 隐藏、框下 `_art` 仍亮");
            Check(ShaderName(MatOf(vBig, "art")) == "CardPresentation/ArtOpaque" && vBig.ArtFrontClampOnForTest < 0.5f,
                  $"S2b 退出 BIG ⇒ 框下 `_art` 恢复 `CardPresentation/ArtOpaque`、`_ClampOn`=0（实得 {ShaderName(MatOf(vBig, "art"))} / {vBig.ArtFrontClampOnForTest:F3}）");
            Check(MeshNear(vBig.ArtFrontMeshForTest, expSmallFront) && MeshNear(vBig.ArtLayerMeshForTest, expSmallUnder),
                  $"S2c 两层网格均回到**旧路径**参考（前景=clampKind1 裁后，实得 {SizeText(vBig.ArtFrontMeshForTest)}；框下=ArtLayerMeshFor 小卡板，实得 {SizeText(vBig.ArtLayerMeshForTest)}）");

            vBig.ArtOverdraw = true;
            Check(!vBig.BigStateTweenActive && vBig.ArtFrontShown && MeshNear(vBig.ArtFrontMeshForTest, expBig) && object.ReferenceEquals(vBig.ArtFrontMeshForTest, vBig.ArtLayerMeshForTest),
                  "S3 置回 `ArtOverdraw=true` ⇒ 瞬时回大图：`_artFront` 亮、两层共用同一块未裁整板、补间不启");

            vBig.UseOverDraw = false;
            Check(!vBig.ArtFrontShown && ShaderName(MatOf(vBig, "art")) == "CardPresentation/ArtOpaque" && vBig.ArtFrontClampOnForTest < 0.5f
                  && MeshNear(vBig.ArtLayerMeshForTest, expSmallUnder) && MeshNear(vBig.ArtFrontMeshForTest, expSmallFront),
                  "S4 逐卡轴 `UseOverDraw=false` ⇒ 同样瞬时退出 BIG：前景隐藏、框下 Opaque、网格回旧小图档两份参考");
            vBig.UseOverDraw = true;
            Check(vBig.ArtFrontShown && ShaderName(MatOf(vBig, "art")) == "CardPresentation/ArtOverflow" && vBig.ArtFrontClampOnForTest > 0.5f
                  && object.ReferenceEquals(vBig.ArtFrontMeshForTest, expBig) && object.ReferenceEquals(vBig.ArtLayerMeshForTest, expBig),
                  "S5 置回 `UseOverDraw=true` ⇒ 回未裁整板（同一缓存实例）、_art 回 ArtOverflow+ClampOn=1、两轴均可逆");

            // ============================================================
            //  X · 出生轴 / 总开关（都必须是老的小图档路径）
            // ============================================================
            var vUseFalse = CardView.Create(root.transform, dataU, "B475_birth_useOff", use: CardUse.ZoomWindow, artOverdraw: true, useOverDraw: false);
            Check(vUseFalse != null && !vUseFalse.ArtFrontShown && vUseFalse.ArtFrontTexture != null
                  && ShaderName(MatOf(vUseFalse, "art")) == "CardPresentation/ArtOpaque" && vUseFalse.ArtFrontClampOnForTest < 0.5f
                  && MeshNear(vUseFalse.ArtLayerMeshForTest, expSmallUnder) && MeshNear(vUseFalse.ArtFrontMeshForTest, expSmallFront)
                  && !vUseFalse.BigStateTweenActive,
                  "X1 出生带 `useOverDraw:false`（大图层仍建但藏）⇒ 不放大不压框：前景不显示、框下 Opaque、网格=旧小图档两份参考（与 473 前一致）");

            var vArtFalse = CardView.Create(root.transform, dataU, "B475_birth_artOff", use: CardUse.ZoomWindow, artOverdraw: false, useOverDraw: true);
            Check(vArtFalse != null && !vArtFalse.ArtFrontShown && vArtFalse.ArtFrontTexture != null
                  && ShaderName(MatOf(vArtFalse, "art")) == "CardPresentation/ArtOpaque" && vArtFalse.ArtFrontClampOnForTest < 0.5f
                  && MeshNear(vArtFalse.ArtLayerMeshForTest, expSmallUnder) && MeshNear(vArtFalse.ArtFrontMeshForTest, expSmallFront),
                  "X2 出生带 `artOverdraw:false`（相关卡位）⇒ 同样落回旧小图档：隐藏前景、Opaque、网格=旧参考");

            CardView.BigCardOverdraw = false;
            var vGlobalOff = CardView.Create(root.transform, dataU, "B475_global_off", use: CardUse.ZoomWindow);
            CardView.BigCardOverdraw = true;
            Check(vGlobalOff != null && vGlobalOff.ArtFrontMeshForTest == null && !vGlobalOff.ArtFrontShown && vGlobalOff.ArtFrontTexture == null && float.IsNaN(vGlobalOff.ArtFrontZ),
                  "X3 建卡前 `BigCardOverdraw=false` ⇒ 根本不建 `_artFront`（ArtFrontMeshForTest=null、ArtFrontTexture=null、ArtFrontZ=NaN、不显示）");
            Check(vGlobalOff != null && vGlobalOff.ArtLayerShown && ShaderName(MatOf(vGlobalOff, "art")) == "CardPresentation/ArtOpaque" && vGlobalOff.ArtFrontClampOnForTest < 0.5f
                  && MeshNear(vGlobalOff.ArtLayerMeshForTest, expSmallUnder),
                  "X3b 总开关关 ⇒ 框下 `_art` 仍老路径：ArtOpaque、ClampOn=0、网格=1.0 倍小卡板（未裁整板/ArtOverflow 均未接线）");

            // ============================================================
            //  T · 补间（Manual 模式推进）：缩小 → 收尾；再变大 → 回原网格；再循环幂等
            // ============================================================
            CardTween.Mode = UpdateType.Manual;
            var vTw = CardView.Create(root.transform, dataU, "B475_tween", use: CardUse.ZoomWindow);
            Check(vTw != null && !vTw.BigStateTweenActive && object.ReferenceEquals(vTw.ArtFrontMeshForTest, expBig),
                  "T0 前提：补间样本出生即 BIG（未裁整板）、无补间在播");
            if (vTw == null) return;
            vTw.UseOverDraw = false;
            Check(vTw.BigStateTweenActive && Near(vTw.BigStateTweenProgress, 0f, 1e-4f),
                  $"T1 切小起补间：BigStateTweenActive=true、进度=0（实得 active={vTw.BigStateTweenActive} progress={vTw.BigStateTweenProgress:F4}）");
            Check(vTw.ArtFrontShown && MeshNear(vTw.ArtFrontMeshForTest, expBig) && object.ReferenceEquals(vTw.ArtFrontMeshForTest, vTw.ArtLayerMeshForTest)
                  && ShaderName(MatOf(vTw, "art")) == "CardPresentation/ArtOverflow",
                  "T2 补间起点仍保留**未裁整板**（两层同一实例）+ ArtOverflow（原版 DOScale 从 ×1.27 起缩，不会瞬间裁掉剪影）");
            Vector4 twUv0 = vTw.ArtFrontClampUvForTest;
            Check(Near(twUv0.z, EV0, 0.02f) && Near(twUv0.w, EV1, 0.02f), $"T2b 起点 `_ClampUv` 仍是 BIG 档（v {twUv0.z:F3}..{twUv0.w:F3}）");

            CardTween.Advance(0.02f);
            Check(vTw.BigStateTweenActive && vTw.BigStateTweenProgress > 0.05f && vTw.BigStateTweenProgress < 0.95f,
                  $"T3 推进 0.02s/0.3s ⇒ 进度落在 (0.05,0.95)（实得 {vTw.BigStateTweenProgress:F4}）");
            Mesh twMid = vTw.ArtFrontMeshForTest;
            float hSmall = ExpH / SExpect;   // 2.858336
            Check(twMid != null && twMid.bounds.size.y > hSmall + 0.005f && twMid.bounds.size.y < ExpH - 0.005f
                  && Near(twMid.bounds.size.x / twMid.bounds.size.y, ArtPngW / ArtPngH, 0.002f)
                  && twMid.uv.Length == 4 && Near(twMid.uv[2].x, 1f, 1e-5f) && Near(twMid.uv[2].y, 1f, 1e-5f) && Near(twMid.uv[0].x, 0f, 1e-5f) && Near(twMid.uv[0].y, 0f, 1e-5f),
                  $"T4 中间态网格 = 未裁整板在插值倍率（高 {twMid.bounds.size.y:F4} 严格落在 1.0 档 {hSmall:F4} 与 1.224 档 {ExpH:F4} 之间；宽高比保持 671:1024；UV 仍全幅 0..1）—— 旧几何会按新倍率重裁成卡体矩形 ⇒ 这里必红");
            Check(object.ReferenceEquals(vTw.ArtFrontMeshForTest, vTw.ArtLayerMeshForTest),
                  "T4b 中间态框下 `_art` 与 `_artFront` 仍共用同一块插值网格实例（ApplyArtFrontClampRange 同步）");
            Vector4 twUvM = vTw.ArtFrontClampUvForTest;
            Check(vTw.ArtFrontShaderName == "CardPresentation/ArtOverflow" && vTw.ArtFrontClampOnForTest > 0.5f
                  && twUvM.z > 0.002f && twUvM.z < 0.098f && twUvM.z < twUv0.z - 0.002f,
                  $"T5 中间态 `_ClampUv` 真在从 BIG 向 SMALL 插值：v 下沿 {twUvM.z:F4} ∈ (0.002,0.098) 且 < 起点 {twUv0.z:F4}；ArtOverflow/ClampOn 保持");

            CardTween.Advance(CardView.BigStateTweenDuration + 0.05f);
            Check(!vTw.BigStateTweenActive && Near(vTw.BigStateTweenProgress, 1f, 1e-4f),
                  $"T6 推完 ⇒ 补间结束、进度=1（实得 active={vTw.BigStateTweenActive} progress={vTw.BigStateTweenProgress:F4}）");
            Check(!vTw.ArtFrontShown && vTw.ArtLayerShown && ShaderName(MatOf(vTw, "art")) == "CardPresentation/ArtOpaque" && vTw.ArtFrontClampOnForTest < 0.5f
                  && MeshNear(vTw.ArtFrontMeshForTest, expSmallFront) && MeshNear(vTw.ArtLayerMeshForTest, expSmallUnder),
                  $"T7 终态（小图档）恢复：前景藏、框下 Opaque、ClampOn=0、两层网格=旧小图档参考（实得前景 {SizeText(vTw.ArtFrontMeshForTest)} / 框下 {SizeText(vTw.ArtLayerMeshForTest)}）");

            vTw.UseOverDraw = true;
            Check(vTw.BigStateTweenActive && vTw.BigStateTweenProgress < 0.05f, "T8 再切大起补间（起手进度≈0）且 `_artFront` 先亮（目标态）");
            Check(vTw.ArtFrontShown, "T8b 变大起手 `_artFront` 已显示（补间中要看到缩放的剪影）");
            CardTween.Advance(CardView.BigStateTweenDuration + 0.05f);
            Check(!vTw.BigStateTweenActive && Near(vTw.BigStateTweenProgress, 1f, 1e-4f) && vTw.ArtFrontShown && vTw.ArtLayerShown,
                  "T9 变大推完：补间结束、进度=1、两层都亮");
            Check(object.ReferenceEquals(vTw.ArtFrontMeshForTest, expBig) && object.ReferenceEquals(vTw.ArtLayerMeshForTest, expBig)
                  && ShaderName(MatOf(vTw, "art")) == "CardPresentation/ArtOverflow" && Near(vTw.ArtFrontClampOnForTest, 1f, 1e-3f),
                  $"T9b 终态（大图档）= 回到未裁整板**同一缓存实例**、框下回 ArtOverflow、ClampOn=1（实得 {SizeText(vTw.ArtFrontMeshForTest)} / {ShaderName(MatOf(vTw, "art"))} / ClampOn={vTw.ArtFrontClampOnForTest:F3}）");
            Vector4 twUvEnd = vTw.ArtFrontClampUvForTest;
            Check(Near(twUvEnd.x, EU0, 0.002f) && Near(twUvEnd.y, EU1, 0.002f) && Near(twUvEnd.z, EV0, 0.002f) && Near(twUvEnd.w, EV1, 0.002f),
                  $"T9c 终态 `_ClampUv` 精确回 BIG 局部 uv（实得 {twUvEnd.ToString("F5")}）");

            // Restore 幂等：再关一次（瞬时，Mode 仍 Manual 但 Application.isPlaying=false？→ Manual 会起补间；用推进收尾）
            vTw.ArtOverdraw = false; CardTween.Advance(CardView.BigStateTweenDuration + 0.05f);
            Check(!vTw.ArtFrontShown && ShaderName(MatOf(vTw, "art")) == "CardPresentation/ArtOpaque" && object.ReferenceEquals(vTw.ArtLayerMeshForTest, expSmallUnder),
                  "T10 Restore 第一趟：ArtOverdraw=false → 收尾后前景藏/Opaque/框下回到同一份旧小卡板实例");
            vTw.ArtOverdraw = true; CardTween.Advance(CardView.BigStateTweenDuration + 0.05f);
            Check(vTw.ArtFrontShown && object.ReferenceEquals(vTw.ArtFrontMeshForTest, expBig) && object.ReferenceEquals(vTw.ArtLayerMeshForTest, expBig)
                  && ShaderName(MatOf(vTw, "art")) == "CardPresentation/ArtOverflow",
                  "T10b Restore 第二趟：再置回 → 仍是同一份未裁整板实例 + ArtOverflow（缓存命中、无新 Mesh/材质累积）");
            CardTween.Mode = UpdateType.Normal;

            // ============================================================
            //  N · 非单位卡（战术/防御）大图：仍走旧 ArtMeshInFrame，不是未裁整板新支
            // ============================================================
            var defT = FindByName(pool, "Armoured Offensive");
            var artT = defT != null ? CardArt.Portrait(BattleDriver.ArtKey(defT)) : null;
            Check(defT != null && artT != null, "N0 前提：战术样本 `Armoured Offensive` 与其立绘在（实得 def=" + (defT != null) + " art=" + (artT != null) + "）");
            if (defT != null && artT != null)
            {
                var tdata = BattleDriver.ToCardData(defT, defT.Faction);
                var vT = CardView.Create(root.transform, tdata, "B475_big_tactic", use: CardUse.ZoomWindow);
                var tFront = vT != null ? vT.ArtFrontMeshForTest : null;
                var tUnder = vT != null ? vT.ArtLayerMeshForTest : null;
                var tLegacy = CardView.ArtMeshForTest(artT, 1f, null, false, 0, CardView.TacticArtScale, CardView.TacticArtDy);
                Check(!tdata.isUnit && vT != null && tFront != null && tUnder != null, "N1 前提：战术卡 isUnit=false 且 `_artFront`/`_art` 都建出来了");
                if (vT != null && tFront != null && tUnder != null)
                {
                    Check(MeshNear(tFront, tLegacy) && object.ReferenceEquals(tFront, tLegacy) && object.ReferenceEquals(tFront, tUnder),
                          $"N2 战术卡大图网格仍 = 旧 `ArtMeshInFrame(art,1.0,null,false,0,null,0.61,+0.5)` 参考（逐顶点/UV + 同一缓存实例；不是未裁整板新支）：生产 {SizeText(tFront)} / 参考 {SizeText(tLegacy)}");
                }

                // 灭自证：把类型门控拆掉（DebugDisableBigArtScaleGate）⇒ 战术仍走旧 ArtMeshInFrame(×1.27) 被卡体裁切，与新支 ArtFullBoardMesh 可区分
                CardView.DebugDisableBigArtScaleGate = true;
                var vGate = CardView.Create(root.transform, tdata, "B475_big_tactic_gateoff", use: CardUse.ZoomWindow);
                CardView.DebugDisableBigArtScaleGate = false;
                var gFront = vGate != null ? vGate.ArtFrontMeshForTest : null;
                var gLegacy = CardView.ArtMeshForTest(artT, CardView.BigArtScale, null, false, 0, CardView.TacticArtScale, CardView.TacticArtDy);
                var gNewBoard = CardView.ArtFullBoardMeshForTest(artT, CardView.BigArtScale, CardView.TacticArtScale, CardView.TacticArtDy);
                Check(gFront != null && MeshNear(gFront, gLegacy) && !MeshNear(gFront, gNewBoard),
                      $"N3 灭自证（非单位不走新支）：`DebugDisableBigArtScaleGate=true` 时战术大图网格 = 旧 `ArtMeshInFrame(×1.27)` 裁后参考 {SizeText(gLegacy)}（实得 {SizeText(gFront)}），且 ≠ 未裁整板 {SizeText(gNewBoard)} —— 若战术也误接 ArtFullBoardMesh 则与后者相同 ⇒ 红");
            }

            var defD = FindByName(pool, "Aspect Shrine");
            var artD = defD != null ? CardArt.Portrait(BattleDriver.ArtKey(defD)) : null;
            if (defD != null && artD != null)
            {
                var ddata = BattleDriver.ToCardData(defD, defD.Faction);
                var vD = CardView.Create(root.transform, ddata, "B475_big_defence", use: CardUse.ZoomWindow);
                var dFront = vD != null ? vD.ArtFrontMeshForTest : null;
                var dLegacy = CardView.ArtMeshForTest(artD, 1f, null, false, 0, CardView.TacticArtScale, CardView.TacticArtDy);
                Check(dFront != null && MeshNear(dFront, dLegacy) && object.ReferenceEquals(dFront, vD.ArtLayerMeshForTest),
                      $"N4 防御卡（isUnit=false）大图网格同样保持旧路径参考、两层同一实例：生产 {SizeText(dFront)} / 参考 {SizeText(dLegacy)}");
            }
            else Check(false, "N4 前提不足：找不到 `Aspect Shrine` 或其立绘 ⇒ 防御卡这一条没验到（⛔ 不静默跳过）");

            // ============================================================
            //  W · 小卡（收藏张牌/卡池格）：绝不能长出前景层或用未裁大板
            // ============================================================
            Check(!CardView.UseFrontLayer, "W0 出厂 `CardView.UseFrontLayer` 仍为 false（小卡 opt-in 前景层未打开）");
            var vSmall = CardView.Create(root.transform, dataU, "B475_small_unit");
            Check(vSmall != null && !vSmall.BigImage && vSmall.ArtFrontMeshForTest == null && vSmall.ArtFrontTexture == null && !vSmall.ArtFrontShown && float.IsNaN(vSmall.ArtFrontZ),
                  "W1 小卡单位（默认 CardUse.Standard）⇒ 不建 `_artFront`（ArtFrontMeshForTest/Texture=null、ArtFrontZ=NaN、不显示；不会长出前景层）");
            Check(vSmall != null && vSmall.ArtLayerShown && ShaderName(MatOf(vSmall, "art")) == "CardPresentation/ArtOpaque" && vSmall.ArtFrontClampOnForTest < 0.5f
                  && MeshNear(vSmall.ArtLayerMeshForTest, expSmallUnder),
                  $"W2 小卡单位 `_art` 仍 `ArtOpaque`、ClampOn=0、网格 = 1.0 倍小卡板参考 {SizeText(expSmallUnder)}（实得 {SizeText(vSmall != null ? vSmall.ArtLayerMeshForTest : null)}）");
            var smallMesh = vSmall != null ? vSmall.ArtLayerMeshForTest : null;
            Check(smallMesh != null && Near(smallMesh.bounds.size.x, 1.87299f, 0.003f) && Near(smallMesh.bounds.size.y, 2.858336f, 0.003f) && Near(smallMesh.bounds.center.y, -0.044f, 0.001f),
                  $"W3 小卡单位网格 bounds 仍是 1.04 倍 1.0 档板（≈1.873×2.858@y−0.044，未放大、未裁切；实得 {SizeText(smallMesh)}）—— 与 expSmallUnder 同实例：{object.ReferenceEquals(smallMesh, expSmallUnder)}");
            if (defT != null && artT != null)
            {
                var tdataS = BattleDriver.ToCardData(defT, defT.Faction);
                var vSmallT = CardView.Create(root.transform, tdataS, "B475_small_tactic");
                var frT = vSmallT != null ? vSmallT.FrameTexture : null;
                var tRef = CardView.ArtMeshForTest(artT, 1f, frT, true, 0, CardView.TacticArtScale, CardView.TacticArtDy);
                Check(vSmallT != null && !vSmallT.BigImage && vSmallT.ArtFrontMeshForTest == null && vSmallT.ArtFrontTexture == null
                      && ShaderName(MatOf(vSmallT, "art")) == "CardPresentation/ArtOpaque" && MeshNear(vSmallT.ArtLayerMeshForTest, tRef),
                      $"W4 小卡战术（Standard）⇒ 不建前景层、`_art` 仍 ArtOpaque、网格 = 旧 `ArtMeshInFrame(clipWindow:true, typeScale0.61, typeDy+0.5)` 参考 {SizeText(tRef)}（实得 {SizeText(vSmallT != null ? vSmallT.ArtLayerMeshForTest : null)}）");
            }
        }
        catch (Exception e)
        {
            _fail++;
            Debug.LogError(Tag + "FAIL 宿主抛异常（后面的断言没跑到，⛔ 别读成通过）：" + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            CardView.BigCardOverdraw = keepBig;
            CardView.DebugDisableBigArtScaleGate = keepGate;
            CardView.DebugDisableArtClamp = keepClamp;
            CardView.UseFrontLayer = keepFront;
            CardTween.Mode = keepMode;
            if (root != null) UnityEngine.Object.DestroyImmediate(root);
        }
        Debug.Log("B475 大图未裁整板+ArtOverflow 合计：✓ " + _pass + " / ✗ " + _fail + "（共 " + (_pass + _fail) + " 条）");
    }
}
