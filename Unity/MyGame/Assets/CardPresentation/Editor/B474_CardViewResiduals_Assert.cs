// B474_CardViewResiduals_Assert.cs — 会话474 · `Core/CardView.cs` 两项残余的**源码/常量级**守卫（只读，不建窗、不跑游戏）
//
//   R3（已改）：`[CardView][BigArtProbe]` 一次性诊断日志默认不再刷 —— 只在显式环境变量 `WF_BIGART_PROBE=1`（或 `true`）时打。
//                ⚠️ **会话475 订正旧 R3c/R3d**：474 曾把 `BigArtScreenDy=0.039` 锁住；475 读到原版 `ChangeState(Big)` 只乘 localScale 不改位置
//                （中心留 Front 局部 −0.044），且 1600×900 截图逐块亚像素配准：原版 ty=27.98、D4 最终 ty=19.60（D4 高 8.38px ≈ 0.039×208.66），
//                px/纹素同为 0.71281 ⇒ **Dy 改 0、Scale 保持 1.224**；同时大图单位卡改用未裁整板 `ArtFullBoardMesh`（见 B475）。
//                R3d 的预期板中心从 −0.005 订正为 −0.044（板尺寸不变），不再把 `ArtMeshInFrame` 的裁后 bounds 当产品读数。
//   R2（未改，留观）：小卡（收藏张牌/异画格 `CardView.Create(cellT,data,"CollectionCard_i")`，默认 `CardUse.Standard`）
//                `_bigImage=false` + `UseFrontLayer` 出厂 false ⇒ `Build` 里 `_artFront` 条件不成立（不建前景抠图层）。
//                `SetHoverHighlight` 只写 SDF 软光/影层材质的 `_Outline` 颜色，不切层、不动网格/队列。故当前树没有能让
//                小卡 hover 露出前景立绘的路径；`new_03/new_06/d4_02` 旧截图的蓝块在最终 `r2_01_cards_default.png`
//                与 `s474_main/z_d4_card1_full.png` 不复现（r2 首卡左上为原版蓝金花纹）。未改产品；本件只锁当前默认值，防回归。
//
// 用法（⚠️ 主对话跑；子代理不跑 Unity）：
//   unset ELECTRON_RUN_AS_NODE && "D:/Unity/Hub/Editor/6000.3.23f1/Editor/Unity.exe" -batchmode -quit \
//     -projectPath "D:\4\Unity\MyGame" -executeMethod B474_CardViewResiduals_Assert.Run -logFile -
using System;
using System.IO;
using UnityEngine;
using CardPresentation;

public static class B474_CardViewResiduals_Assert
{
    const string Tag = "[B474RES] ";
    static int _pass, _fail;
    public static int Pass { get { return _pass; } }
    public static int Fail { get { return _fail; } }

    static void Check(bool ok, string msg)
    {
        if (ok) { _pass++; Debug.Log(Tag + "PASS " + msg); }
        else { _fail++; Debug.LogError(Tag + "FAIL " + msg); }
    }

    public static void Run()
    {
        _pass = 0; _fail = 0;
        Debug.Log(Tag + "===== B474 CardView 残余：R3 探针默认静音 + 常量保持 + R2 小卡不建前景层 =====");
        try
        {
            string path = Path.Combine(Application.dataPath, "CardPresentation/Core/CardView.cs");
            Check(File.Exists(path), "S0 前提：读得到 `" + path + "`");
            if (!File.Exists(path)) return;
            var lines = File.ReadAllLines(path);
            int iGateCond = -1, iEnvRead = -1, iGateMethod = -1, iLog = -1, nLog = 0;
            int iBigFront = -1, iFrontCreate = -1, iOutlineOnly = -1;
            for (int i = 0; i < lines.Length; i++)
            {
                string s = lines[i].Trim();
                if (s.StartsWith("//") || s.StartsWith("*") || s.StartsWith("/*")) continue;
                if (s.Contains("!_bigArtProbeLogged && BigArtProbeEnabled()")) iGateCond = i;
                if (s.StartsWith("static bool BigArtProbeEnabled()")) iGateMethod = i;
                if (s.Contains("GetEnvironmentVariable(\"WF_BIGART_PROBE\")")) iEnvRead = i;
                if (s.Contains("Debug.Log($\"[CardView][BigArtProbe]")) { nLog++; if (iLog < 0) iLog = i; }
                // R2：小卡前景层判据（默认 `UseFrontLayer=false`）—— 两行必须同时在且是「或」关系
                if (s.Contains("bool bigFront = !board && hasRealArt && _bigImage && BigCardOverdraw;")) iBigFront = i;
                if (s.Contains("if (bigFront || (!board && cut && UseFrontLayer))")) iFrontCreate = i;
                // 菜单悬停只碰 SDF 材质的 `_Outline` 颜色（不碰 `_artFront` / 网格 / 队列）
                if (s.StartsWith("public void SetHoverHighlight(bool on)")) iOutlineOnly = i;
            }

            // ---- R3a：默认静音 + 显式开关 ----
            Check(iGateCond >= 0 && iGateMethod >= 0 && iEnvRead >= 0 && iGateCond < iGateMethod && iEnvRead > iGateMethod,
                  $"R3a 探针闸接线：`if (bigUnder && !_bigArtProbeLogged && BigArtProbeEnabled())`（行 {iGateCond + 1}）→ `BigArtProbeEnabled()`（行 {iGateMethod + 1}）→ `GetEnvironmentVariable(\"WF_BIGART_PROBE\")`（行 {iEnvRead + 1}）");
            Check(nLog == 1 && iLog > iGateCond && iLog - iGateCond <= 8,
                  $"R3b 非注释代码里 `[CardView][BigArtProbe]` 的 `Debug.Log` **恰一处**（行 {iLog + 1}，非注释 {nLog} 处）且在闸后 {iLog - iGateCond} 行内 ⇒ 未设 `WF_BIGART_PROBE=1` 时整段不打；"
                + "🧨 把条件删掉/把 Debug.Log 挪出 if ⇒ 行序或计数 ⇒ 红");

            // ---- R3c：常量 —— ⚠️ 会话475 按原版 prefab + 1600×900 像素配准订正（旧锁 1.224/0.039 是裁剪后可见框的近似口径）----
            //   原版 `ChangeState(Big)` 只乘 localScale（×1.27），不动 localPosition（中心维持 Front 局部 −0.044）；
            //   实测 D4 最终 e000a812 的立绘整幅比原版高 8.38px，而 0.039×208.66=8.14px ⇒ Dy 应为 0（不是 0.039）。
            //   缩放实测与原版同 px/纹素（0.71281 vs 0.71281）⇒ S=1.224 保持。详见 `_tmp_view/s475_bigart/notes.md`。
            Check(CardView.BigArtScreenScale == 1.224f && CardView.BigArtScreenDy == 0f,
                  $"R3c 大图常量 = `BigArtScreenScale=1.224f` / `BigArtScreenDy=0f`（会话475 订正；实得 {CardView.BigArtScreenScale}f / {CardView.BigArtScreenDy}f）"
                + " —— 旧锁的 0.039 是裁剪后可见框反推的误抬（D4 实测高 8.38px = 0.039×F）");
            // 仅用公共常量做几何复核（不需建卡）：671×1024 单位卡在最终常量下 ArtBoard = 1.8727×S 宽、2.8583×S 高、中心 y=−0.044+D
            float wBoard = 2.7484f * (671f / 1024f) * 1.04f * CardView.BigArtScreenScale;
            float hBoard = 2.7484f * 1.04f * CardView.BigArtScreenScale;
            float cy = -0.044f + CardView.BigArtScreenDy;
            bool finalOutsideWH = wBoard > CardView.Width && hBoard > CardView.Height
                                  && cy - hBoard * 0.5f < -CardView.Height * 0.5f && cy + hBoard * 0.5f > CardView.Height * 0.5f;
            Check(finalOutsideWH && Mathf.Abs(wBoard - 2.2925f) < 0.001f && Mathf.Abs(hBoard - 3.4986f) < 0.001f && Mathf.Abs(cy + 0.044f) < 1e-5f,
                  $"R3d 订正后板：宽 {wBoard:F4} × 高 {hBoard:F4}、中心 y={cy:F4}（Front 局部）卡单位 —— 宽>卡体 {CardView.Width}、高>卡体 {CardView.Height}、中心在 −0.044（原版 prefab）"
                + "；会话475 起大图单位卡走 `ArtFullBoardMesh` 保留整块板（旧 `ArtMeshInFrame` 的 `meshBounds=2.0927x3.3313@y0` 是几何裁切近似，已弃用）；S=1.224 的整高比原版名义 2.7484×1.27 仅 +0.233%（屏上 px/纹素实测同值）");

            // ---- R2：小卡默认不建前景抠图层 ----
            Check(!CardView.UseFrontLayer,
                  "R2a 出厂 `CardView.UseFrontLayer` = false（小卡档不走 opt-in 前景层；原版小卡=立绘在框下由框 alpha 剪出，不越框）");
            Check(iBigFront >= 0 && iFrontCreate > iBigFront && iFrontCreate - iBigFront < 200,
                  $"R2b 小卡前景层建层条件仍在：`bool bigFront = !board && hasRealArt && _bigImage && BigCardOverdraw;`（行 {iBigFront + 1}）→ `if (bigFront || (!board && cut && UseFrontLayer))`（行 {iFrontCreate + 1}）；"
                + "收藏张牌/异画格 `CardView.Create(cellT,data,\"CollectionCard_i\")` 默认 `CardUse.Standard` ⇒ `_bigImage=false` ∧ `UseFrontLayer=false` ⇒ **不建 `_artFront`**");
            Check(iOutlineOnly >= 0,
                  $"R2c 菜单悬停入口 `SetHoverHighlight(bool on)` 在（行 {iOutlineOnly + 1}）—— 它只 `SetOutline(#0080FF)` 写 SDF 软光/影层的 `_Outline` 颜色，不切 `_artFront` 显隐、不换网格/队列；当前树没有「小卡 hover 露出前景立绘」的路径（旧截图蓝块在最终构建不复现，见 notes §R2）");
        }
        catch (Exception e)
        {
            _fail++;
            Debug.LogError(Tag + "FAIL 宿主抛异常（后面的断言没跑到，⛔ 别读成通过）：" + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        Debug.Log("B474 CardView 残余 合计：✓ " + _pass + " / ✗ " + _fail + "（共 " + (_pass + _fail) + " 条）");
    }
}
