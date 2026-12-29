// B478_BoosterFlipFx_Assert.cs — 会话478 · SHELL-SHOP-013/014 翻牌粒子队列与寿命（开包窗）。
//
// 入口：Unity.exe -batchmode -quit -projectPath d:/4/Unity/MyGame -executeMethod B478_BoosterFlipFx_Assert.Run -logFile <日志>
// 只读源码接线 + 常量区间；不建窗口、不跑 Player。真机视觉/trace 证据见 _tmp_view/s478_main（s478 主对话实跑）。
//
// 被测缺陷（会话477 trace + 会话478 D4 trace 双证）：
//   · PlayCardFx 旧码 `Play(fx, VfxAnchors[i], zero, 1f, -1f)`：-1 ⇒ AutoLifetime 按翻牌 clip 0.667/1.167 s 销毁整个特效根。
//     Rarity2 trace：粒子 playing=true/count=26/visible=true，却在点后 ≈0.685 s 全部消失；Rarity3/4 原版常亮 Glow lingering 同理不可能存活。
//   · 粒子 prefab 自带材质 queue=3000；本窗底幕 QShade=3122 后画 ⇒ 粒子被整块盖住，只剩 CardView SDF 硬描边（无径向爆闪）。
// 修：显式长寿 FlipFxKeepAliveSeconds（随窗销毁）+ LiftFlipFx 换实例材质并把队列提到本格卡面之上、下一格之下（q0+3）。
using System;
using System.IO;
using System.Text;
using CardPresentation;
using UnityEngine;

public static class B478_BoosterFlipFx_Assert
{
    const string P = "[B478BFX] ";
    public static int Pass { get; private set; }
    public static int Fail { get; private set; }

    public static void Run()
    {
        Pass = 0; Fail = 0;
        Debug.Log(P + "=== 会话478 · 开包翻牌粒子：队列提到本格卡面之上 + 显式长寿随窗销毁 ===");
        try { Body(); }
        catch (Exception e) { Fail++; Debug.LogError(P + "抛异常：" + e.GetType().Name + ": " + e.Message); }
        Debug.Log(P + "TOTAL pass=" + Pass + " fail=" + Fail);
    }

    static void Ok(bool ok, string name, string detail)
    {
        if (ok) { Pass++; Debug.Log(P + "PASS " + name + " | " + detail); }
        else { Fail++; Debug.LogError(P + "FAIL " + name + " | " + detail); }
    }

    static string Code(string src)
    {
        if (string.IsNullOrEmpty(src)) return "";
        var sb = new StringBuilder(src.Length);
        bool line = false, block = false, str = false, chr = false;
        for (int i = 0; i < src.Length; i++)
        {
            char c = src[i], n = i + 1 < src.Length ? src[i + 1] : '\0';
            if (line) { if (c == '\n') { line = false; sb.Append(c); } continue; }
            if (block) { if (c == '*' && n == '/') { block = false; i++; } continue; }
            if (str) { sb.Append(c); if (c == '\\' && i + 1 < src.Length) { sb.Append(src[++i]); continue; } if (c == '"') str = false; continue; }
            if (chr) { sb.Append(c); if (c == '\\' && i + 1 < src.Length) { sb.Append(src[++i]); continue; } if (c == '\'') chr = false; continue; }
            if (c == '/' && n == '/') { line = true; i++; continue; }
            if (c == '/' && n == '*') { block = true; i++; continue; }
            sb.Append(c);
            if (c == '"') str = true;
            else if (c == '\'') chr = true;
        }
        return sb.ToString();
    }

    static void Body()
    {
        string path = Path.Combine(Application.dataPath, "CardPresentation", Path.Combine("Shell", "BoosterPackOpenWindow.cs"));
        string raw = File.Exists(path) ? File.ReadAllText(path) : null;
        if (string.IsNullOrEmpty(raw)) { Ok(false, "SRC.read", path); return; }
        string c = Code(raw);

        int iConst = c.IndexOf("const float FlipFxKeepAliveSeconds = 3600f;", StringComparison.Ordinal);
        Ok(iConst > 0, "SOURCE.keepAliveConst", "idx=" + iConst + " (3600 s 显式寿命，Object.Destroy 不会在 clip 末带走常亮粒子；关窗随父件销毁)");

        int iPlay = c.IndexOf("void PlayCardFx(int i)", StringComparison.Ordinal);
        int iLift = c.IndexOf("static int LiftFlipFx(Transform root, int queue)", StringComparison.Ordinal);
        string play = iPlay > 0 && iLift > iPlay ? c.Substring(iPlay, iLift - iPlay) : "";
        Ok(play.Length > 0, "SOURCE.playCardFx.found", "len=" + play.Length);
        Ok(play.Contains("WarpforgeVFX.WarpforgeEffectPlayer.Play(fx, VfxAnchors[i], Vector3.zero, 1f, FlipFxKeepAliveSeconds)")
           && !play.Contains("VfxAnchors[i], Vector3.zero, 1f, -1f"), "PLAY.explicitKeepAlive.notMinusOne",
           "不再传 -1（AutoLifetime 按 clip 销毁）");
        Ok(play.Contains("int fxQueue = QCard + i * CardStride + 3;") && play.Contains("LiftFlipFx(player.transform, fxQueue)"),
           "PLAY.liftAtSlotFacePlusOne", "队列 = 本格卡面(q0+2)+1；克隆材质后写各自 renderer.sharedMaterial");

        int qCard = BoosterPackOpenWindow.QCard, qHint = BoosterPackOpenWindow.QHint, qShade = BoosterPackOpenWindow.QShade;
        int qMin = qCard + 3, qMax = qCard + 4 * 5 + 3;
        Ok(qShade == 3122 && qCard == 3123 && qMin == 3126 && qMax == 3146 && qHint == 3148,
           "RANGE.q0plus3.aboveFaceBelowNextSlotAndHint", "QShade=" + qShade + " QCard=" + qCard + " first=" + qMin + " last=" + qMax + " QHint=" + qHint);
        Ok(qMin > qCard + 2 && qMax < qHint && qMax + 1 < qHint, "RANGE.noCollisionWithHints", "max " + qMax + " < QHint " + qHint);

        string lift = iLift > 0 ? c.Substring(iLift) : "";
        int iEnd = lift.IndexOf("public static readonly string[] CardFxNames", StringComparison.Ordinal);
        if (iEnd > 0) lift = lift.Substring(0, iEnd);
        Ok(lift.Contains("root.GetComponentsInChildren<ParticleSystemRenderer>(true)"), "LIFT.iteratesAllParticleRenderers", "含 inactive");
        Ok(lift.Contains("r.sharedMaterial == null") && lift.Contains("var m = new Material(r.sharedMaterial);") && lift.Contains("m.renderQueue = queue;") && lift.Contains("r.sharedMaterial = m;"),
           "LIFT.cloneInstanceMaterial.setQueue.assign", "与 LiftPackParticles 同口径：不写共享资产原件");
        Ok(!lift.Contains(".material.") && !lift.Contains(".material ="), "LIFT.noDirectAssetMutation", "只用 new Material(sharedMaterial) 后赋回");
        Ok(lift.Contains("return n;"), "LIFT.reportsCount", "日志 renderers=N 可核对 Rarity2 应有 4 颗");
    }
}
