// B469_BoosterRender_Assert.cs — 会话469 · 开包/卡面渲染子代理的 Editor 断言（SHELL-SHOP-015 / 012 / 016 / COLL-009 余项 + 探针工具只读化）。
//
// 入口（主对话实跑；本施工代理**只做过 Roslyn typecheck**，没有跑 Unity/Player）：
//     Unity.exe -batchmode -quit -projectPath d:/4/Unity/MyGame -executeMethod B469_BoosterRender_Assert.Run -logFile <日志>
//   日志筛 `[B469-BOOSTER]`；末行 `=== B469_BOOSTER 合计：N 通过 / M 失败 ===`，M 必须为 0。
//   纯静态值 + 源码接线 + 两个 env 开关取值；不建窗口/CardView、不写盘、不启服务、不读存档。
//
// ============================ 被测（只列会话469 新增/修正） ============================
//   A 翻开那一拍立刻重盖（SHELL-SHOP-015）
//     · 真机证据 `_tmp_view/s461_d4run10/trace_flip3.jsonl`：GSC 第 3 格翻开时，s111（Face 刚激活的可见第一帧）
//       `Content/2DCard/CardUI/2DCard/Front/keywords/New Game Object`（TMP `<sprite>` 子网格，Sprite 材质）的
//       `sharedMaterial.renderQueue = 3000`，s112 才被 `Update → RestampQueuesAfterEnable` 盖回整卡队列 3135。
//       ⇒ 带行内关键词图标的卡在翻开第一帧图标会跌到整卡之下；与「数值/图标闪」同族（材质队列/层序逐帧不稳）。
//     · 修：`CardView.RestampAfterActivationNow()`（公开，只调既有 `RestampQueuesAfterEnable`）+
//       `BoosterPackOpenWindow.SwapToFace` 在 `FaceNodes[i].SetActive(true)` **返回后**当场调用（此时子件 TMP 的
//       OnEnable 已跑完；ForceMeshUpdate 清脏位并重建后 SetQueue 盖回）。
//   B 探针只读化（WfReplicaAgent）
//     · 旧 `RendererJson`：`var mi = r.material;` 每快照每渲染器实例化并替换 sharedMaterial（trace 名字 (q3125)→(Instance)；
//       让基于旧材质引用的 `SetOutline` 补间写到不再渲染的副本上）；`MatJson` 的 float 表里混入 Color `_Outline`，
//       `GetFloat("_Outline")` 刷 Unity 警告。
//     · 新：`inst` 直接读 `r.sharedMaterial` 快照；float 表去掉 `_Outline`（`col:_Outline` 仍在 cols 表）。字段契约不变。
//   C 只读闪烁诊断（`BoosterPackOpenWindow.FlickerProbeTick`，默认关 env `WF_BOOSTER_FLICKER_PROBE=1`）
//     · 逐帧盯：开包卡面 MeshRenderer 的 enabled/active、sortingOrder、sharedMaterial.renderQueue、材质实例 ID；
//       启用渲染器队列 ≠ 本格卡面队列 `QCard + i*CardStride + 2`；同队列同 sortingOrder 的可见层平局组。
//     · 只读约束：只用 sharedMaterial，不写任何材质/层号/文本。
//   D Nebula 不可用时的纯色回退（SHELL-SHOP-012 余项）
//     · 旧：克隆失败/shader 不支持/缺 MeshRenderer 直接 return ⇒ BgQuad 保留出厂白底。
//     · 新：`NebulaFallbackColor` = 原版 idle 实拍左区均值 RGB(45.5,5.3,55.2)/255（报告461 §8.5，Gamma 显示口径）；
//       仅白 tint 替换，传奇橙 tint 原样保留；成功路径的 Nebula 材质/灰度标定 0.30 一字未动。
//   E 原生 PoC（SHELL-SHOP-016）仍默认关
//     · `WF_BOOSTER_NATIVE_POC` 未设/空/0/乱值 ⇒ false；只有 1/true/on/yes ⇒ true；Build 仍只在 Enabled 时 TryInstall。
//
// ============================ 鉴别力（改坏哪里会红） ============================
//   · 删 `RestampAfterActivationNow` 调用 / 改成激活前调用 ⇒ A3/A4/A5 红。
//   · RendererJson 改回 `r.material` ⇒ B1/B2 红；float 表加回 `_Outline` ⇒ B4b 红；删契约键 ⇒ B3/B4 红。
//   · FlickerProbeTick 默认开 / 去 early return / 写 sortingOrder ⇒ C1/C4/C6 红。
//   · 回退改回白底或把传奇 tint 也覆盖 ⇒ D2/D3/D4 红。
//   · PoC 默认改为开 ⇒ E1/E2/E3 红。

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CardPresentation;
using UnityEngine;

public static class B469_BoosterRender_Assert
{
    const string P = "[B469-BOOSTER] ";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }

    public static void Run()
    {
        Pass = 0; Fail = 0;
        Debug.Log(P + "=== 会话469 · 开包/卡面渲染：翻开即时重盖 + 探针只读 + 闪烁诊断 + Nebula 回退 + PoC 默认关 ===");
        RunSafe("A 翻开即时重盖", SectionActivationRestamp);
        RunSafe("B 探针只读化", SectionProbeReadOnly);
        RunSafe("C 闪烁诊断", SectionFlickerProbe);
        RunSafe("D Nebula 回退", SectionNebulaFallback);
        RunSafe("E 原生 PoC 默认关", SectionNativePocDefaultOff);
        Debug.Log(P + "=== B469_BOOSTER 合计：" + Pass + " 通过 / " + Fail + " 失败 ===");
    }

    static void RunSafe(string name, Action body)
    {
        try { body(); }
        catch (Exception e) { Fail++; Debug.LogError(P + name + " 抛异常：" + e.GetType().Name + ": " + e.Message); }
    }

    static void Check(bool ok, string msg)
    {
        if (ok) { Pass++; Debug.Log(P + "✓ " + msg); }
        else { Fail++; Debug.LogError(P + "✗ " + msg); }
    }

    static bool Near(float a, float b, float eps = 1e-6f) { return Mathf.Abs(a - b) < eps; }
    static bool Near(Color a, Color b, float eps = 1e-6f) { return Near(a.r, b.r, eps) && Near(a.g, b.g, eps) && Near(a.b, b.b, eps) && Near(a.a, b.a, eps); }

    static string ReadAsset(string rel)
    {
        try
        {
            string root = Application.dataPath;
            if (string.IsNullOrEmpty(root)) return null;
            string p = Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar));
            return File.Exists(p) ? File.ReadAllText(p) : null;
        }
        catch { return null; }
    }

    /// <summary>把 C# 源码里的 // 与 /* */ 注释去掉（字符串/字符字面量内不动），供「生产代码里有没有这个写法」检查用。</summary>
    static string Code(string src)
    {
        if (string.IsNullOrEmpty(src)) return "";
        var sb = new StringBuilder(src.Length);
        bool line = false, block = false, str = false, chr = false, verb = false;
        for (int i = 0; i < src.Length; i++)
        {
            char c = src[i], n = i + 1 < src.Length ? src[i + 1] : '\0';
            if (line) { if (c == '\n') { line = false; sb.Append(c); } continue; }
            if (block) { if (c == '*' && n == '/') { block = false; i++; } continue; }
            if (verb) { sb.Append(c); if (c == '"') { if (n == '"') { sb.Append(n); i++; } else verb = false; } continue; }
            if (str) { sb.Append(c); if (c == '\\' && i + 1 < src.Length) { sb.Append(src[++i]); continue; } if (c == '"') str = false; continue; }
            if (chr) { sb.Append(c); if (c == '\\' && i + 1 < src.Length) { sb.Append(src[++i]); continue; } if (c == '\'') chr = false; continue; }
            if (c == '/' && n == '/') { line = true; i++; continue; }
            if (c == '/' && n == '*') { block = true; i++; continue; }
            if (c == '@' && n == '"') { verb = true; sb.Append(c).Append(n); i++; continue; }
            if (c == '"') { str = true; sb.Append(c); continue; }
            if (c == '\'') { chr = true; sb.Append(c); continue; }
            sb.Append(c);
        }
        return sb.ToString();
    }

    static string Between(string s, string startToken, string endToken)
    {
        if (s == null) return "";
        int a = s.IndexOf(startToken, StringComparison.Ordinal);
        if (a < 0) return "";
        int b = s.IndexOf(endToken, a + startToken.Length, StringComparison.Ordinal);
        if (b < 0) return "";
        return s.Substring(a, b - a);
    }

    // ==================================================================
    //  A · 翻开那一拍立刻重盖（SHELL-SHOP-015）
    // ==================================================================
    static void SectionActivationRestamp()
    {
        string cvRaw = ReadAsset("CardPresentation/Core/CardView.cs");
        string bpRaw = ReadAsset("CardPresentation/Shell/BoosterPackOpenWindow.cs");
        if (cvRaw == null || bpRaw == null) { Check(false, "A 读不到 CardView.cs / BoosterPackOpenWindow.cs（源码接线检查前提不成立）"); return; }
        string cv = Code(cvRaw), bp = Code(bpRaw);

        Check(cv.Contains("public void RestampAfterActivationNow()"), "A1 `CardView.RestampAfterActivationNow()` 公开存在（激活完成后立刻收口的唯一入口）");
        string restamp = Between(cv, "public void RestampAfterActivationNow()", "\n        }");
        Check(restamp.Contains("if (!_built) return;") && restamp.Contains("RestampQueuesAfterEnable();") && !restamp.Contains("SetQueue("),
              "A2 `RestampAfterActivationNow` 只做 `if (!_built) return; RestampQueuesAfterEnable();` —— 没有另写第二份盖章/重建逻辑");
        string rq = Between(cv, "public void RestampQueuesAfterEnable()", "\n        }");
        Check(rq.Contains("ForceMeshUpdate();") && rq.Contains("SetQueue(_queue); _enableRestampPending = false;"),
              "A3 既有 `RestampQueuesAfterEnable` 仍是「先 ForceMeshUpdate 逼子网格重建（materialCount>1 的 TMP）→ SetQueue 盖章 → 清挂起位」");

        int iCreate = bp.IndexOf("var v = CardView.Create(faceGo.transform, cd, \"CardUI\");", StringComparison.Ordinal);
        int iStore = bp.IndexOf("FaceViews[i] = v;", StringComparison.Ordinal);
        int iDeactivate = bp.IndexOf("faceGo.SetActive(false);", StringComparison.Ordinal);
        Check(iCreate > 0 && iStore > iCreate && iDeactivate > iStore,
              "A4 ★ BuildSlot：CardView 建出后立刻存进 `FaceViews[i]`（在 `faceGo.SetActive(false)` 之前；idx " + iCreate + "/" + iStore + "/" + iDeactivate + "）");
        Check(bp.Contains("public readonly CardView[] FaceViews = new CardView[5];") && bp.Contains("FaceNodes[i] = null; FaceViews[i] = null;"),
              "A5 `FaceViews[5]` 字段存在，且 `Build` 归零循环把每格一并清空（重开一包不持有上一包已销毁的 CardView）");

        string swapRaw = Between(bpRaw, "void SwapToFace(int i)", "void FinishFlip(int i)");
        string swap = Code(swapRaw);
        int iSwapped = swap.IndexOf("_swapped[i] = true;", StringComparison.Ordinal);
        int iBackOff = swap.IndexOf("BackNodes[i].SetActive(false);", StringComparison.Ordinal);
        int iFaceOn = swap.IndexOf("FaceNodes[i].SetActive(true);", StringComparison.Ordinal);
        int iRestamp = swap.IndexOf("fv.RestampAfterActivationNow();", StringComparison.Ordinal);
        Check(iSwapped >= 0 && iBackOff > iSwapped && iFaceOn > iBackOff && iRestamp > iFaceOn,
              "A6 ★ `SwapToFace` 次序：`_swapped=true` → 关卡背 → `FaceNodes[i].SetActive(true)` → `FaceViews[i].RestampAfterActivationNow()`（在 SetActive **返回之后**，不是 OnEnable 里；idx " + iSwapped + "/" + iBackOff + "/" + iFaceOn + "/" + iRestamp + "）");
        string swapGuard = swap.Substring(iRestamp, Mathf.Min(80, swap.Length - iRestamp));
        Check(swap.Contains("var fv = FaceViews[i];") && swap.Contains("if (fv != null) fv.RestampAfterActivationNow();"),
              "A6b 调用带 null 守卫（CardView 建不出来/非单位卡等情形不抛）");
        // 旧路（OnEnable 挂起 → 下一帧 Update 重盖）仍保留作兜底：真机 s111 就是它晚了一帧。
        Check(cv.Contains("if (_enableRestampPending && Time.frameCount > _enableRestampFrame) RestampQueuesAfterEnable();"),
              "A7 下一帧 `Update` 的挂起重盖仍原样保留（其它窗口/形态的既有兜底不被拿走；开包只是提前到激活当刻）");
    }

    // ==================================================================
    //  B · WfReplicaAgent.RendererJson / MatJson 只读化
    // ==================================================================
    static void SectionProbeReadOnly()
    {
        string raw = ReadAsset("CardPresentation/Core/WfReplicaAgent.cs");
        if (raw == null) { Check(false, "B 读不到 Core/WfReplicaAgent.cs"); return; }
        string c = Code(raw);
        string rj = Between(c, "string RendererJson(Renderer r)", "string MatJson(Material m)");
        string mj = Between(c, "string MatJson(Material m)", "string PsJson(ParticleSystem ps)");
        Check(rj.Length > 100 && mj.Length > 100, "B0 能截出 RendererJson / MatJson 方法体（长度 " + rj.Length + "/" + mj.Length + "）");

        Check(!rj.Contains("r.material") && !rj.Contains(".material;") && !rj.Contains("r.materials"),
              "B1 ★ RendererJson 不再读 `r.material` / `r.materials`（每次访问都会实例化并替换渲染器材质 ⇒ 污染采证）");
        Check(rj.Contains("var m = r.sharedMaterial;") && rj.Contains("MatJson(m)") && !rj.Contains("MatJson(r."),
              "B2 ★ `inst` 的对象来源 = 同一颗只读 `r.sharedMaterial` 快照（m），不是新实例");
        Check(rj.Contains(",\\\"inst\\\":") && rj.Contains("if (m != null) sb.Append("),
              "B2b `inst` 键仍只在 sharedMaterial 非空时输出（字段有无的条件与旧码 mi != null 对齐）");

        string[] rjKeys = { "\\\"en\\\"", "\\\"active\\\"", "\\\"sort\\\"", "\\\"mat\\\"", "\\\"matBase\\\"", "\\\"shader\\\"", "\\\"queue\\\"", "\\\"visible\\\"", "\\\"bounds\\\"", "\\\"mesh\\\"", "\\\"verts\\\"", "\\\"inst\\\"" };
        bool rjAll = true; string rjMiss = "";
        foreach (var k in rjKeys) if (!rj.Contains(k)) { rjAll = false; rjMiss += k + " "; }
        Check(rjAll, "B3 RendererJson 字段契约 keys 全在：en/active/sort/mat/matBase/shader/queue/visible/bounds/mesh/verts/inst" + (rjMiss.Length > 0 ? "｜缺 " + rjMiss : ""));

        string[] mjKeys = { "\\\"name\\\"", "\\\"baseName\\\"", "\\\"shader\\\"", "\\\"queue\\\"", "\\\"kw\\\"", "\\\"props\\\"" };
        bool mjAll = true; string mjMiss = "";
        foreach (var k in mjKeys) if (!mj.Contains(k)) { mjAll = false; mjMiss += k + " "; }
        Check(mjAll, "B4 MatJson 字段契约 keys 全在：name/baseName/shader/queue/kw/props" + (mjMiss.Length > 0 ? "｜缺 " + mjMiss : ""));

        string floats = Between(mj, "string[] floats = {", "};");
        string cols = Between(mj, "string[] cols = {", "};");
        Check(floats.Length > 20 && !floats.Contains("\"_Outline\""),
              "B5 ★ MatJson 的 float 表不再含 Color 属性 `_Outline`（旧码 `GetFloat(\"_Outline\")` 每次刷 Unity 警告且从不产出浮点键）");
        Check(cols.Contains("\"_Outline\"") && cols.Contains("\"_Color\"") && cols.Contains("\"_FaceColor\"") && mj.Contains("m.GetColor(p)"),
              "B5b `_Outline` 仍走 cols 表 `m.GetColor` 读成 `col:_Outline`（契约键保留）");
        Check(floats.Contains("\"_FaceDilate\"") && floats.Contains("\"_OutlineWidth\"") && floats.Contains("\"_GradientScale\"") && floats.Contains("\"_Intensity_Multiplier\"") && floats.Contains("\"_ExplodeRange\""),
              "B5c 其它 float 属性（TMP _FaceDilate/_OutlineWidth/_GradientScale、Nebula _Intensity_Multiplier、卡包 _ExplodeRange 等）一项未动");
        Check(!mj.Contains("GetMaterial(") && !mj.Contains("renderer.material") && !mj.Contains("new Material("),
              "B6 MatJson 自身不取实例材质、不 new Material（纯读）");
    }

    // ==================================================================
    //  C · 只读闪烁诊断（默认关）
    // ==================================================================
    static void SectionFlickerProbe()
    {
        const string Env = "WF_BOOSTER_FLICKER_PROBE";
        string old = null; try { old = Environment.GetEnvironmentVariable(Env); } catch { }
        try
        {
            Environment.SetEnvironmentVariable(Env, null); BoosterPackOpenWindow.ResetFlickerProbeEnvForTest();
            bool dflt = BoosterPackOpenWindow.FlickerProbeEnabled();
            Environment.SetEnvironmentVariable(Env, "1"); BoosterPackOpenWindow.ResetFlickerProbeEnvForTest();
            bool on = BoosterPackOpenWindow.FlickerProbeEnabled();
            Environment.SetEnvironmentVariable(Env, "0"); BoosterPackOpenWindow.ResetFlickerProbeEnvForTest();
            bool off = BoosterPackOpenWindow.FlickerProbeEnabled();
            Check(!dflt && on && !off, "C1 ★ env 未设 ⇒ 诊断关；=1 ⇒ 开；=0 ⇒ 关（实读 " + dflt + "/" + on + "/" + off + "；默认零开销）");
        }
        finally
        {
            try { Environment.SetEnvironmentVariable(Env, old); BoosterPackOpenWindow.ResetFlickerProbeEnvForTest(); } catch { }
        }

        string raw = ReadAsset("CardPresentation/Shell/BoosterPackOpenWindow.cs");
        if (raw == null) { Check(false, "C 读不到 Shell/BoosterPackOpenWindow.cs"); return; }
        string c = Code(raw);
        int iTick = c.IndexOf("void FlickerProbeTick()", StringComparison.Ordinal);
        Check(iTick > 0, "C0 能定位 `void FlickerProbeTick()`");
        string body = iTick > 0 ? c.Substring(iTick, Mathf.Min(7000, c.Length - iTick)) : "";
        int iEnd = body.IndexOf("struct FlickerSnap", StringComparison.Ordinal);
        if (iEnd < 0) { int k = body.IndexOf("Debug.Log(\"[BoosterFlicker] ARMED", StringComparison.Ordinal); if (k > 0) iEnd = k; }
        // 只截到本方法末尾（ARMED 日志之后）
        int iArmedEnd = body.IndexOf(");", body.IndexOf("env WF_BOOSTER_FLICKER_PROBE=1", StringComparison.Ordinal) >= 0 ? body.IndexOf("env WF_BOOSTER_FLICKER_PROBE=1", StringComparison.Ordinal) : 0, StringComparison.Ordinal);
        if (iArmedEnd > 0) body = body.Substring(0, iArmedEnd + 2);

        Check(body.Contains("if (!FlickerProbeEnabled()) return;") && body.Contains("if (_nativePocActive || _cardsNode == null || Cards == null) return;"),
              "C2 诊断主体第一行即 `if (!FlickerProbeEnabled()) return;`（默认关零扫描）；原生 PoC/未建卡时不跑");
        Check(body.Contains("mr.sharedMaterial;") && body.Contains("sm.GetInstanceID()") && body.Contains("sm.renderQueue") && body.Contains("mr.sortingOrder"),
              "C3 逐帧采样字段 = sharedMaterial / GetInstanceID / renderQueue / sortingOrder / enabled / activeInHierarchy");
        Check(!body.Contains("mr.material") && !body.Contains("r.material") && !body.Contains("GetComponent<MeshRenderer>().material"),
              "C4 ★ 诊断全程不读 `.material`（只读 sharedMaterial 引用，不实例化、不替换材质）");
        Check(!body.Contains("sortingOrder =") && !body.Contains("renderQueue =") && !body.Contains("SetColor(") && !body.Contains("SetFloat(") && !body.Contains("SetTexture(") && !body.Contains(".text =") && !body.Contains("SetActive("),
              "C5 ★ 诊断不写 sortingOrder / renderQueue / 材质属性 / TMP 文本 / 激活态（纯观察）");
        Check(body.Contains("Debug.Log(\"[BoosterFlicker] CHANGE") && body.Contains("Debug.Log(\"[BoosterFlicker] APPEAR") && body.Contains("Debug.Log(\"[BoosterFlicker] QUEUE-MISMATCH") && body.Contains("Debug.Log(\"[BoosterFlicker] TIES") && body.Contains("Debug.Log(\"[BoosterFlicker] ARMED"),
              "C6 五类一行日志齐全：ARMED / CHANGE（enabled/sort/queue/材质实例 ID 变化）/ APPEAR / QUEUE-MISMATCH / TIES");
        Check(body.Contains("int expect = QCard + i * CardStride + 2;") && body.Contains("if (q == expect) continue;"),
              "C7 ★ QUEUE-MISMATCH 判据 = 启用卡面渲染器 `sharedMaterial.renderQueue` 必须等于本格整卡队列 `QCard + i*CardStride + 2`（与 BuildSlot 的 `q0 + 2` 同一式）");
        Check(body.Contains("prev.queue + \"→\" + cur.queue") && body.Contains("prev.matId + \"→'\" + cur.mat") && body.Contains("prev.sort + \"→\" + cur.sort"),
              "C7b CHANGE 行带前后 queue / 材质实例 ID+名 / sortingOrder / on 值（能直接看到「退回 3000 又回来」的逐帧变化）");
        Check(c.Contains("AddTime(Time.deltaTime); Tick(Time.deltaTime); Advance(Time.deltaTime); FlickerProbeTick();"),
              "C8 `Update` 同一拍在 `Advance` 之后调 `FlickerProbeTick()`（逐帧覆盖，非抽样）");
        Check(c.Contains("MenuDraw.ClearChildren(transform); ResetFlickerProbe();"),
              "C9 每次 `Build` 清空上一包渲染器的对照表（重开不拿已销毁渲染器当基线）");
        Check(c.Contains("if (!_flickerArmed) { _flickerArmed = true;") || c.Contains("if (!_flickerArmed)"),
              "C10 首帧只立基线（ARMED）；之后才把新出现/变化的渲染器记成 APPEAR/CHANGE");
    }

    // ==================================================================
    //  D · Nebula 不可用时的纯色回退（SHELL-SHOP-012 余项）
    // ==================================================================
    static void SectionNebulaFallback()
    {
        Color fb = BoosterPackOpenWindow.NebulaFallbackColor;
        Check(Near(fb.r, 45.5f / 255f) && Near(fb.g, 5.3f / 255f) && Near(fb.b, 55.2f / 255f) && Near(fb.a, 1f),
              "D1 ★ `NebulaFallbackColor` = 原版 idle 实拍左区均值 RGB(45.5,5.3,55.2)/255、α1｜实得 (" + fb.r + "," + fb.g + "," + fb.b + "," + fb.a + ")");
        Check(!Near(fb, Color.white) && fb.r < 0.25f && fb.g < 0.25f && fb.b < 0.25f,
              "D2 ★ 回退色是深紫暗色、不是旧的白底（三分量均 <0.25）");

        string raw = ReadAsset("CardPresentation/Shell/BoosterPackOpenWindow.cs");
        if (raw == null) { Check(false, "D 读不到 Shell/BoosterPackOpenWindow.cs"); return; }
        string c = Code(raw);
        string neb = Between(c, "void TryUseOriginalNebula()", "void AttachNebulaOverlayCanvas(");
        int calls = CountOf(neb, "ApplyNebulaSolidFallback(");
        Check(calls == 3, "D3 ★ TryUseOriginalNebula 的 3 条失败出口（材质克隆失败 / shader 不支持 / 缺 MeshRenderer）都改走 ApplyNebulaSolidFallback（实得调用 " + calls + " 处）");
        Check(!neb.Contains("底幕保留白底") && !neb.Contains("保留白底。"),
              "D3b 旧的「⇒ 保留白底」静默出口文本不再出现");
        string apply = Between(c, "void ApplyNebulaSolidFallback(string why)", "public string BackgroundShaderName");
        Check(apply.Contains("bool plain = tint.r > 0.999f && tint.g > 0.999f && tint.b > 0.999f && tint.a > 0.999f;") && apply.Contains("if (plain) BgQuad.SetTint(NebulaFallbackColor);"),
              "D4 ★ 只有常态白 tint 被换成实测均值色；传奇橙（BgLegendary HDR，非白）原样保留 —— 不编造未采过的传奇底幕均值");
        Check(apply.Contains("BackgroundNebulaFallbackActive = true;") && c.Contains("public bool BackgroundNebulaFallbackActive { get; private set; }") && apply.Contains("Debug.LogWarning(\"[BoosterPack][NEB] 回退"),
              "D5 回退有诊断读口 `BackgroundNebulaFallbackActive` + 一行出声日志（不静默）");
        Check(!apply.Contains("SetFloat(") && !apply.Contains("_Intensity_Multiplier") && !apply.Contains("_StarsIntensity") && !apply.Contains("SetColor("),
              "D6 回退只改 BgQuad 自己的顶点/材质色，不写 Nebula 参数（不伪装成 Nebula）");
        Check(c.Contains("const float NebulaVertexGray = 0.30f;") && c.Contains("Color nebTint = new Color(tint.r * NebulaVertexGray, tint.g * NebulaVertexGray, tint.b * NebulaVertexGray, tint.a);") && c.Contains("BgQuad.SetTint(nebTint);"),
              "D7 成功路径的会话461 标定（顶点灰度 0.30 × tint）一字未动");
        Check(c.Contains("void StepBgShake(float dt)") && c.Contains("if (s1.value != 0f) { s1.value = 0f;") && c.Contains("if (s2.value != 0f) { s2.value = 0f;"),
              "D8 底幕扭曲两槽仍按原版运行期真值钉 0（未被本批误改回曲线）");
    }

    static int CountOf(string s, string needle)
    {
        if (string.IsNullOrEmpty(s) || string.IsNullOrEmpty(needle)) return 0;
        int n = 0, i = 0;
        while ((i = s.IndexOf(needle, i, StringComparison.Ordinal)) >= 0) { n++; i += needle.Length; }
        return n;
    }

    // ==================================================================
    //  E · 原生 PoC（SHELL-SHOP-016）保持默认关
    // ==================================================================
    static void SectionNativePocDefaultOff()
    {
        const string Env = "WF_BOOSTER_NATIVE_POC";
        string oldEnv = null; try { oldEnv = Environment.GetEnvironmentVariable(Env); } catch { }
        try
        {
            Environment.SetEnvironmentVariable(Env, null); bool unset = BoosterNativePocRuntime.Enabled;
            Environment.SetEnvironmentVariable(Env, ""); bool empty = BoosterNativePocRuntime.Enabled;
            Environment.SetEnvironmentVariable(Env, "0"); bool zero = BoosterNativePocRuntime.Enabled;
            Environment.SetEnvironmentVariable(Env, "banana"); bool junk = BoosterNativePocRuntime.Enabled;
            Environment.SetEnvironmentVariable(Env, "1"); bool one = BoosterNativePocRuntime.Enabled;
            Environment.SetEnvironmentVariable(Env, "true"); bool tru = BoosterNativePocRuntime.Enabled;
            Environment.SetEnvironmentVariable(Env, "on"); bool on = BoosterNativePocRuntime.Enabled;
            Environment.SetEnvironmentVariable(Env, " YES "); bool yes = BoosterNativePocRuntime.Enabled;
            Check(!unset && !empty && !zero && !junk && one && tru && on && yes,
                  "E1 ★ `BoosterNativePocRuntime.Enabled` 实读：未设/空/0/乱值 ⇒ false；1/true/on/yes ⇒ true（" + unset + "/" + empty + "/" + zero + "/" + junk + "/" + one + "/" + tru + "/" + on + "/" + yes + "）");
        }
        finally
        {
            try { Environment.SetEnvironmentVariable(Env, oldEnv); } catch { }
        }

        string rt = ReadAsset("CardPresentation/Shell/BoosterNativePocRuntime.cs");
        string bp = ReadAsset("CardPresentation/Shell/BoosterPackOpenWindow.cs");
        if (rt == null || bp == null) { Check(false, "E 读不到 BoosterNativePocRuntime.cs / BoosterPackOpenWindow.cs"); return; }
        string rc = Code(rt), bc = Code(bp);
        Check(rc.Contains("public const string EnvName = \"WF_BOOSTER_NATIVE_POC\";") && rc.Contains("if (string.IsNullOrEmpty(v)) return false;") && rc.Contains("return v == \"1\" || v == \"true\" || v == \"on\" || v == \"yes\";"),
              "E2 Runtime 源码：env 名仍 WF_BOOSTER_NATIVE_POC，白名单 1/true/on/yes，其余 false（默认关）");
        int iFlag = bc.IndexOf("_nativePocActive = false;", StringComparison.Ordinal);
        int iEnabled = bc.IndexOf("if (BoosterNativePocRuntime.Enabled)", StringComparison.Ordinal);
        int iInstall = bc.IndexOf("BoosterNativePocRuntime.TryInstall(this)", StringComparison.Ordinal);
        int iWarn = bc.IndexOf("原生开包 PoC 启用但宿主建立失败", StringComparison.Ordinal);
        Check(iFlag > 0 && iEnabled > iFlag && iInstall > iEnabled && iWarn > iInstall,
              "E3 ★ Build 分叉仍钉死：`_nativePocActive = false;` → `if (BoosterNativePocRuntime.Enabled)` → `TryInstall(this)`；失败 warning + 回退旧实现（idx " + iFlag + "/" + iEnabled + "/" + iInstall + "/" + iWarn + "）");
        Check(bc.Contains("if (_nativePocActive) return;"), "E4 原生 PoC 激活时旧 `Update` 时钟整体不跑（两套时钟不双推）");
        Check(rc.Contains("public const float DefaultGradientGray = 0.32f") && rt.Contains("不是原版 Gradient2"),
              "E5 PoC 的底幕灰度仍是明示的 D4 近似件常量 0.32（非原版 Gradient2），真 Gradient2 仍列后续 —— 本批不把近似件冒充原版");
    }
}
