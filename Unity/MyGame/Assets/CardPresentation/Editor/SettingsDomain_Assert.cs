// SettingsDomain_Assert.cs — 会话447 · 账号界面域：设置窗「操作 → 生效 → 持久化 / 启动还原」接线断言（2026-12-26）
//
// 口径：只断**本次新增/修正的接线**（静态类型检查之外的第一层证据）；⛔ 不跑游戏、不写玩家真设置。
//   · 画质档：`GraphicsQualityRuntime.TierOf` / `Apply` 必须真把 URP 资产调到原版四份资产的逐档真值
//     （HDR / Depth / 主光阴影 / 阴影图分辨率 / ShadowDistance），并回读对象上的值；
//     批处理下产品默认**跳过**共享资产写入（保护工程），所以本断言临时置 `BatchApplyForTest = true`，
//     收尾 `RestoreBaselineForTest` 写回首次 Apply 前捕获的基线 —— 这一段只在自检里走。
//   · 画质下拉产品路径：点开列表 → 选一档 ⇒ `GameStaticData.graphicsQuality` 写入 + 置脏；关窗那一下才写渲染设置。
//   · 窗口模式：原版 `noFullScreen`（0=全屏 / 1=窗口化）编解码；启动还原走 `FullScreenSetter` 注入只记参数。
//   · 启动显示还原：`GameStaticData.vsync / FPSLimit` → `VSyncSetterOverride` / `Application.targetFrameRate`
//     （0→30 · 1→60 · 2→−1；与 `DataPlayerManager.ApplyGraphicsQuality` 同一映射）。
//   · `GameStaticData` 活镜像：AutoZoom / GeneralFlags / TextInHand / SuperSampling 的真源写入必须同步镜像。
//   · General 页外那颗「画质帽字」：换语言后 `RefreshTexts()` 必须把 `Quality DropDown > Label` 重新本地化。
//
// 宿主：`B1VanillaSettings_Assert.Run` 末尾调用（同一 CheckSink，计入 B106 宿主）。所有静态态在 finally 里按原值还原。
using System;
using System.Reflection;
using CardPresentation;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class SettingsDomain_Assert
{
    static void Eq<X>(CheckSink s, X got, X want, string msg) { MenuCheck.Check(s, got, want, msg); }
    static void Ok(CheckSink s, bool c, string msg) { MenuCheck.True(s, c, msg); }

    static bool Click(Transform t)
    {
        if (t == null) return false;
        var wb = t.GetComponentInChildren<WindowButton>(true);
        if (wb == null || wb.onClick == null) return false;
        wb.onClick.Invoke();
        return true;
    }

    static Transform Child(Transform parent, string name)
    {
        return parent != null ? MenuCheck.FindChild(parent, name) : null;
    }

    static void SetStaticField(Type t, string name, object value)
    {
        var f = t.GetField(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (f != null) f.SetValue(null, value);
    }

    static string OfficialEnQuality(GameStaticData.EverguildQualitySetting q)
    {
        switch (q)
        {
            case GameStaticData.EverguildQualitySetting.VeryLow: return "Very low";
            case GameStaticData.EverguildQualitySetting.Low: return "Low";
            case GameStaticData.EverguildQualitySetting.Medium: return "Medium";
            case GameStaticData.EverguildQualitySetting.High: return "High";
            default: return "Ultra";
        }
    }

    public static void Run(SettingsWindow win, CheckSink s)
    {
        MenuCheck.Section(s, "⑦ 会话447 · 账号界面域：设置控件「操作 → 生效 → 持久化/启动还原」接线");
        Ok(s, win != null, "（前提）拿到设置窗");
        if (win == null) return;

        // ---- 原值快照（finally 按原值放回）----
        var tabWas = win.Current;
        var langWas = Loc.Current;
        bool locPersistWas = Loc.PersistOverride;

        bool azPWas = AutoZoom.PersistOverride;
        bool azWas = AutoZoom.Enabled, azChosenWas = AutoZoom.ChosenManually;

        bool gfPWas = SettingsWindow.GeneralFlags.PersistOverride;
        bool gfBotsWas = SettingsWindow.GeneralFlags.DisableBots;
        bool gfNotifWas = SettingsWindow.GeneralFlags.DisableNotifications;
        bool gfTouchWas = SettingsWindow.GeneralFlags.TouchInput;

        bool tihPWas = SettingsWindow.TextInHand.PersistOverride;
        int tihWas = SettingsWindow.TextInHand.Value;

        bool ssPWas = SuperSampling.PersistOverride;
        bool ssEnabledWas = SuperSampling.Enabled, ssDirtyWas = SuperSampling.Dirty;

        bool gqPWas = GraphicQuality.PersistOverride;
        var qualityWas = GameStaticData.graphicsQuality;
        bool gfxDirtyWas = SettingsWindow.ApplyGraphicsChangesOnClose;

        bool vsyncWas = GameStaticData.vsync;
        int fpsWas = GameStaticData.FPSLimit;
        int targetWas = Application.targetFrameRate;
        Action<int> vsOverrideWas = SettingsWindow.VSyncSetterOverride;
        Func<bool> fsGetterWas = SettingsWindow.FullScreenGetter;
        Action<bool> fsSetterWas = SettingsWindow.FullScreenSetter;
        bool wmPWas = SettingsWindow.WindowModePersistOverride;
        bool batchApplyWas = GraphicsQualityRuntime.BatchApplyForTest;

        try
        {
            // ---- ① 画质档 → 运行时 URP 资产的逐档真值（原版四份资产表；只读回读对象上的值）----
            var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            Ok(s, rp != null, "（前提）`GraphicsSettings.currentRenderPipeline` 是 `UniversalRenderPipelineAsset`（能读到桌面 URP 资产）");
            if (rp != null)
            {
                bool baseHdr = rp.supportsHDR, baseDepth = rp.supportsCameraDepthTexture, baseMain = rp.supportsMainLightShadows;
                int baseRes = rp.mainLightShadowmapResolution;
                float baseDist = rp.shadowDistance;

                GraphicsQualityRuntime.BatchApplyForTest = true;
                var tiers = new[]
                {
                    new { Q = GameStaticData.EverguildQualitySetting.VeryLow, Hdr = false, Depth = false, Main = false, Res = 1024 },
                    new { Q = GameStaticData.EverguildQualitySetting.Low,     Hdr = false, Depth = false, Main = false, Res = 512  },
                    new { Q = GameStaticData.EverguildQualitySetting.Medium,  Hdr = false, Depth = false, Main = false, Res = 512  },
                    new { Q = GameStaticData.EverguildQualitySetting.High,    Hdr = true,  Depth = true,  Main = true,  Res = 2048 },
                    new { Q = GameStaticData.EverguildQualitySetting.Ultra,   Hdr = true,  Depth = true,  Main = true,  Res = 4096 },
                };
                for (int i = 0; i < tiers.Length; i++)
                {
                    var t = tiers[i];
                    bool ok = GraphicsQualityRuntime.Apply(t.Q);
                    Ok(s, ok, $"画质档 {t.Q}：`GraphicsQualityRuntime.Apply` 真写到运行时对象（LastAppliedOk）");
                    Eq(s, rp.supportsHDR, t.Hdr, $"…{t.Q}：URP `supportsHDR` 回读 = {t.Hdr}（原版四份资产表）");
                    Eq(s, rp.supportsCameraDepthTexture, t.Depth, $"…{t.Q}：URP `supportsCameraDepthTexture` 回读 = {t.Depth}");
                    Eq(s, rp.supportsMainLightShadows, t.Main, $"…{t.Q}：URP `supportsMainLightShadows` 回读 = {t.Main}");
                    Eq(s, rp.mainLightShadowmapResolution, t.Res, $"…{t.Q}：URP `mainLightShadowmapResolution` 回读 = {t.Res}");
                    Ok(s, Mathf.Abs(rp.shadowDistance - 15f) < 0.001f, $"…{t.Q}：URP `shadowDistance` = 15（原版四份资产同值）");
                    Eq(s, QualitySettings.GetQualityLevel(), GraphicsQualityRuntime.DesktopQualityLevel(),
                       $"…{t.Q}：`QualitySettings.GetQualityLevel()` = 桌面档号 {GraphicsQualityRuntime.DesktopQualityLevel()}（本工程两档 Mobile/PC 的 PC 档）");
                }

                Ok(s, GraphicsQualityRuntime.RestoreBaselineForTest(), "画质档自检收尾：`RestoreBaselineForTest()` 写回基线");
                Eq(s, rp.supportsHDR, baseHdr, "…收尾后 URP `supportsHDR` = 进段前基线");
                Eq(s, rp.supportsCameraDepthTexture, baseDepth, "…收尾后 URP `supportsCameraDepthTexture` = 进段前基线");
                Eq(s, rp.supportsMainLightShadows, baseMain, "…收尾后 URP `supportsMainLightShadows` = 进段前基线");
                Eq(s, rp.mainLightShadowmapResolution, baseRes, "…收尾后 URP `mainLightShadowmapResolution` = 进段前基线");
                Ok(s, Mathf.Abs(rp.shadowDistance - baseDist) < 0.001f, "…收尾后 URP `shadowDistance` = 进段前基线");
                GraphicsQualityRuntime.BatchApplyForTest = batchApplyWas;
            }

            // ---- ② 画质下拉产品路径：点开列表 → 选一档 ⇒ 写值 + 置脏；关窗那一下真应用 ----
            {
                SettingsWindow.ApplyGraphicsChangesOnClose = false;
                GraphicQuality.PersistOverride = true;
                SuperSampling.PersistOverride = true;                 // 关窗链里 `SuperSampling.Apply` 可能清开关 ⇒ 自检不写 PlayerPrefs
                SettingsWindow.VSyncSetterOverride = c => { };        // 拦下 `QualitySettings.vSyncCount` 的写入（⛔ 不写脏工程设置）
                SuperSampling.ResetForTest();                         // 从「关」起跑，结果只由本节控制（finally 还原进段前状态）
                int want = (qualityWas == GameStaticData.EverguildQualitySetting.Medium)
                    ? (int)GameStaticData.EverguildQualitySetting.High
                    : (int)GameStaticData.EverguildQualitySetting.Medium;
                win.OpenTab(SettingsTab.Graphics);
                var gtab = Child(win.transform, "Graphics Tab");
                bool opened = Click(Child(gtab, "QualityHit"));
                Ok(s, opened && win.DropdownOpen(SettingsWindow.DdQuality), "画质下拉：点行 ⇒ 列表打开（QualityHit → DropdownOpen）");
                bool picked = Click(win.DropdownRowHit(SettingsWindow.DdQuality, want));
                Ok(s, picked, $"（前提）点到画质下拉第 {want} 行");
                Eq(s, (int)GameStaticData.graphicsQuality, want, $"选第 {want} 行 ⇒ `GameStaticData.graphicsQuality` 写成 {(GameStaticData.EverguildQualitySetting)want}");
                Ok(s, SettingsWindow.ApplyGraphicsChangesOnClose, "…并置「关窗才生效」脏位（原版 `ApplyGraphicsChangesOnClose`）");
                Eq(s, win.QualityLabel != null ? win.QualityLabel.Text : null, Loc.T("Settings/Graphics/" + (GameStaticData.EverguildQualitySetting)want),
                   "…画质帽字立刻显示新档的本地化名");
                if (rp != null)
                {
                    GraphicsQualityRuntime.BatchApplyForTest = true;   // 自检：批处理里也让它真写，收尾还原
                    SettingsWindow.ApplyGraphicsQualityOnClose();                     // = 原版 `SettingsMenu.Close` 的脏位支
                    var tt = GraphicsQualityRuntime.TierOf((GameStaticData.EverguildQualitySetting)want);
                    Ok(s, GraphicsQualityRuntime.LastAppliedOk, "关窗：`ApplyGraphicsQualityOnClose` 调到了 `GraphicsQualityRuntime.Apply`（LastAppliedOk）");
                    Eq(s, rp.supportsHDR, tt.Hdr, $"...关窗后 URP `supportsHDR` = {tt.Hdr}（档 {want}）");
                    Eq(s, rp.mainLightShadowmapResolution, tt.ShadowmapResolution, $"...关窗后 URP 阴影图分辨率 = {tt.ShadowmapResolution}（档 {want}）");
                    Ok(s, !SettingsWindow.ApplyGraphicsChangesOnClose, "…脏位已清 0（原版 `SettingsMenu__Close.c` 末尾）");
                    GraphicsQualityRuntime.BatchApplyForTest = batchApplyWas;
                    GraphicsQualityRuntime.RestoreBaselineForTest();
                }
                SettingsWindow.ApplyGraphicsChangesOnClose = gfxDirtyWas;
            }

            // ---- ③ 活镜像：真源写入 → GameStaticData 同名格同步 ----
            {
                AutoZoom.PersistOverride = true;
                AutoZoom.RestoreForTest(false, false);
                AutoZoom.Set(true);
                Ok(s, AutoZoom.Enabled && GameStaticData.useCombatAutoZoom, "AutoZoom.Set(true) ⇒ 真源开启 + `GameStaticData.useCombatAutoZoom` 镜像 = true");
                AutoZoom.Set(false);
                Ok(s, !AutoZoom.Enabled && !GameStaticData.useCombatAutoZoom, "AutoZoom.Set(false) ⇒ 真源关闭 + 镜像 = false");

                SettingsWindow.GeneralFlags.PersistOverride = true;
                SettingsWindow.GeneralFlags.RestoreForTest(false, false, false);
                SettingsWindow.GeneralFlags.TouchInput = true;
                Ok(s, SettingsWindow.GeneralFlags.TouchInput && GameStaticData.touchInput, "GeneralFlags.TouchInput = true ⇒ 真源 + `GameStaticData.touchInput` 镜像 = true（手牌拖拽消费它）");
                SettingsWindow.GeneralFlags.TouchInput = false;
                Ok(s, !SettingsWindow.GeneralFlags.TouchInput && !GameStaticData.touchInput, "GeneralFlags.TouchInput = false ⇒ 真源 + 镜像 = false");
                SettingsWindow.GeneralFlags.DisableNotifications = true;
                Ok(s, SettingsWindow.GeneralFlags.DisableNotifications && GameStaticData.notificationsOn, "GeneralFlags.DisableNotifications = true ⇒ 镜像 `GameStaticData.notificationsOn` = true");
                SettingsWindow.GeneralFlags.DisableNotifications = false;
                Ok(s, !GameStaticData.notificationsOn, "…关回去 ⇒ 镜像 = false");

                SettingsWindow.TextInHand.PersistOverride = true;
                SettingsWindow.TextInHand.RestoreForTest(0);
                SettingsWindow.TextInHand.Value = 2;
                Ok(s, SettingsWindow.TextInHand.Value == 2 && CardView.HandTextFormat == 2 && GameStaticData.cardsTextInHandFormat == GameStaticData.CardTextsInHandOptions.OnlyName,
                   "TextInHand.Value = 2 ⇒ CardView.HandTextFormat = 2 + 镜像 `cardsTextInHandFormat` = OnlyName");
                SettingsWindow.TextInHand.Value = 1;
                Ok(s, SettingsWindow.TextInHand.Value == 1 && CardView.HandTextFormat == 1 && GameStaticData.cardsTextInHandFormat == GameStaticData.CardTextsInHandOptions.OnlyDescription,
                   "TextInHand.Value = 1 ⇒ CardView 真消费者 = 1 + 镜像 = OnlyDescription");

                SuperSampling.PersistOverride = true;
                SuperSampling.ResetForTest();
                SuperSampling.Set(true);
                Ok(s, SuperSampling.Enabled && GameStaticData.useSuperSampling, "SuperSampling.Set(true) ⇒ 真源开启 + `GameStaticData.useSuperSampling` 镜像 = true");
                SuperSampling.ResetForTest();
                Ok(s, !SuperSampling.Enabled && !GameStaticData.useSuperSampling, "SuperSampling 复位 ⇒ 真源 + 镜像 = false");
            }

            // ---- ④ 窗口模式：原版 `noFullScreen` 编码 + 启动还原落窗路径 ----
            {
                Eq(s, SettingsWindow.EncodeNoFullScreen(true), 0, "窗口模式编码：全屏 ⇒ `noFullScreen = 0`（原版 `MediaTab.SetupVideoSettings` 的 `!noFullScreen`）");
                Eq(s, SettingsWindow.EncodeNoFullScreen(false), 1, "窗口模式编码：窗口化 ⇒ `noFullScreen = 1`");
                Ok(s, SettingsWindow.DecodeNoFullScreen(0) && !SettingsWindow.DecodeNoFullScreen(1), "窗口模式解码：0 ⇒ 全屏 · 1 ⇒ 窗口化");

                bool? got = null;
                SettingsWindow.FullScreenSetter = v => got = v;
                SettingsWindow.ApplySavedWindowModeForTest(true);
                Ok(s, got == true, "启动还原：存的是全屏 ⇒ `FullScreenSetter` 收到 true");
                got = null;
                SettingsWindow.ApplySavedWindowModeForTest(false);
                Ok(s, got == false, "启动还原：存的是窗口化 ⇒ `FullScreenSetter` 收到 false");
            }

            // ---- ⑤ 启动显示还原：`GameStaticData.vsync / FPSLimit` → vSyncCount / targetFrameRate ----
            {
                int asked = -12345;
                SettingsWindow.VSyncSetterOverride = c => asked = c;
                SettingsWindow.FullScreenSetter = v => { };   // 若有存盘窗口模式也只记参数，不动真实窗口

                GameStaticData.vsync = false; GameStaticData.FPSLimit = 0;
                SettingsWindow.ApplySavedDisplayForTest();
                Eq(s, asked, 0, "启动还原：`vsync=false` ⇒ vSyncCount 写入 0");
                Eq(s, Application.targetFrameRate, 30, "启动还原：`FPSLimit=0` ⇒ targetFrameRate = 30（原版 `SetTargetFramerate(0x1e)`）");

                asked = -12345; GameStaticData.vsync = true; GameStaticData.FPSLimit = 1;
                SettingsWindow.ApplySavedDisplayForTest();
                Eq(s, asked, 1, "启动还原：`vsync=true` ⇒ vSyncCount 写入 1");
                Eq(s, Application.targetFrameRate, 60, "启动还原：`FPSLimit=1` ⇒ targetFrameRate = 60");

                asked = -12345; GameStaticData.FPSLimit = 2;
                SettingsWindow.ApplySavedDisplayForTest();
                Eq(s, Application.targetFrameRate, -1, "启动还原：`FPSLimit=2` ⇒ targetFrameRate = −1（不限帧）");
                Eq(s, asked, 1, "…vsync 仍按 `GameStaticData.vsync=true` 写 1");
            }

            // ---- ⑥ 🆕 会话448 追修：真实指针路径（PressAt→ReleaseAt，与 PointerLayer.Update 的 down/up 同一段状态机）----
            //   症状：Player 真鼠标点「超采样」行，一次 down/up 后 `ToggleSuperSampling` 日志连续两条（开→关），
            //   勾与 `SuperSampling.Enabled` 净不变。根因 = MainMenu 场景里烘着一台序列化 `PointerLayer`，与启动期
            //   `Instance` 建的 DDOL 那一台同时 `Update()`，各派发一次 `WindowButton.Click()`；页签因
            //   `allowClickWhenAlreadySelected=false + isOn` 把第二下吃掉才只记一条。`PointerLayer.OnEnable` 已改为真 Play 认首领航、
            //   重复台自停自摘。本段断「一次 down/up 恰好翻一次」：⛔ 不直调 `ToggleSuperSampling` / `wb.onClick`。
            {
                Loc.PersistOverride = true;
                GraphicQuality.PersistOverride = true;
                SuperSampling.PersistOverride = true;
                GameStaticData.graphicsQuality = GameStaticData.EverguildQualitySetting.Ultra;
                GraphicQuality.Save(GameStaticData.EverguildQualitySetting.Ultra);
                SuperSampling.ResetForTest();
                win.RebuildGfxRows();                       // Ultra ⇒ `Use super sampling` 行建出来且 active；CheckMark 初态按 Enabled=false
                win.OpenTab(SettingsTab.Graphics);
                Transform row = win.GfxContent != null ? MenuCheck.FindChild(win.GfxContent, "Use super sampling") : null;
                Transform chkTr = row != null ? MenuCheck.FindChild(row, "CheckMark") : null;
                ImageQuad chk = chkTr != null ? chkTr.GetComponentInChildren<ImageQuad>(true) : null;
                Ok(s, row != null && row.gameObject.activeInHierarchy && chkTr != null && chk != null,
                   "（前提）Graphics 页 `Use super sampling` 行可见，且有 `CheckMark`（当前档 Ultra）");
                if (row != null && chkTr != null && chk != null)
                {
                    Ok(s, !chkTr.gameObject.activeSelf && !SuperSampling.Enabled, "（前提）指针测试开始：超采样未勾、`SuperSampling.Enabled=false`");
                    var pl = PointerLayer.Instance;
                    Vector2 pp = MenuCheck.PointerFramePx(chkTr);
                    WindowButton at = pl != null ? pl.ButtonAt(pp.x, pp.y) : null;
                    Ok(s, at != null && at.transform.IsChildOf(row),
                       "（前提）勾框中心在指针帧的命中 = 本行 `Hit` 上的 `WindowButton`（走真 `CollectHits`，不是直调 onClick）");
                    if (pl != null && at != null)
                    {
                        pl.PressAt(pp.x, pp.y);
                        bool fired1 = pl.ReleaseAt(pp.x, pp.y);
                        Ok(s, fired1, "真实指针路径：`PressAt → ReleaseAt` 同一处 ⇒ 判定为一次点击并派发");
                        Ok(s, SuperSampling.Enabled,
                           "★ 一次 down/up 后 `SuperSampling.Enabled == true`（改坏法：一次点击被派发两次 ⇒ 开→关净为 false ⇒ 红）");
                        Ok(s, chkTr.gameObject.activeSelf, "★ `CheckMark` 已显示（改坏法：同一 click 翻两次回关 ⇒ 不显示 ⇒ 红）");

                        pl.PressAt(pp.x, pp.y);
                        bool fired2 = pl.ReleaseAt(pp.x, pp.y);
                        Ok(s, fired2 && !SuperSampling.Enabled,
                           "★ 第二次 down/up：`SuperSampling.Enabled == false`（一次点击恰好切一次；开、关两向都验）");
                        Ok(s, !chkTr.gameObject.activeSelf, "★ 第二次后 `CheckMark` 已收起");
                    }
                }
            }

            // ---- ⑦ 语言：换语言后画质下拉 caption 跟着重算（`_onLabels` 漏登记修复）----
            {
                Loc.PersistOverride = true;
                GraphicQuality.PersistOverride = true;
                GameStaticData.graphicsQuality = qualityWas;
                GraphicQuality.Save(qualityWas);
                win.OpenTab(SettingsTab.Graphics);
                Loc.SetLanguage(AvailableLanguages.Chinese);
                win.RefreshTexts();
                string zh = win.QualityLabel != null ? win.QualityLabel.Text : null;
                Loc.SetLanguage(AvailableLanguages.English);
                win.RefreshTexts();
                string en = win.QualityLabel != null ? win.QualityLabel.Text : null;
                string expectEn = OfficialEnQuality(qualityWas);
                Ok(s, !string.IsNullOrEmpty(zh), $"（前提）中文档画质帽字非空（实得「{zh}」，档 {qualityWas}）");
                Eq(s, en, expectEn, $"切英文 + RefreshTexts ⇒ 画质帽字 = 官方 EN「{expectEn}」（改坏法：不登记 `_onLabels` ⇒ 停在中文 ⇒ 红）");
                Ok(s, zh != en, $"…且与中文档帽字「{zh}」不同（证明确实换了语言）");
            }

            // ---- ⑧ 🆕 2026-12-27（会话449 真机残余）：启动读档后 `LoadSharedDefaultValues` 把三格音量活镜像打回出厂 1 ----
            //   真机顺序：AutoInit(BeforeSceneLoad) → LocalPlayerDataStore.LoadAtStartup→Apply 已按总档还原 _music/_fx/_vo 与 mixer
            //   → MainMenuRuntime.Awake 又 `GameStaticData.LoadSharedDefaultValues()` 把镜像写回 1/1/1。修法 = Awake 随后
            //   `SettingsStartup.ResyncAfterDefaults()`，其中调用 `WarpforgeAudio.ResyncGameStaticMirrors()`。本段直接验该方法：先用真 setter 造非出厂真值（模拟读档后）→ 调默认值快照（复现被冲掉）
            //   → 调 Resync（产品 Awake 紧跟的那一句）→ 三镜像必须等于 WarpforgeAudio 真值；并断 Resync 不动 mixer/Prefs/真源。
            {
                float aM = WarpforgeAudio.Music, aFx = WarpforgeAudio.SoundFx, aVo = WarpforgeAudio.VoiceOver;
                float m0 = GameStaticData.MusicVolume, fx0 = GameStaticData.SoundFxVolume, vo0 = GameStaticData.VoiceOversVolume;
                bool hfWas = GameStaticData.hiFPS, dpWas = GameStaticData._disableParticles;
                long lrsWas = GameStaticData.lastRegistrationShowTime, ltaWas = GameStaticData.lastTimeAskedForNotifications;
                bool hadMusicPref = PlayerPrefs.HasKey(WarpforgeAudio.MusicPrefKey);
                float oldMusicPref = hadMusicPref ? PlayerPrefs.GetFloat(WarpforgeAudio.MusicPrefKey, 1f) : 1f;
                try
                {
                    WarpforgeAudio.SetMusic(0.37f);
                    WarpforgeAudio.SetSoundFx(0.23f);
                    WarpforgeAudio.SetVoiceOver(0.61f);
                    Ok(s, Mathf.Abs(WarpforgeAudio.Music - 0.37f) < 1e-4f && Mathf.Abs(WarpforgeAudio.SoundFx - 0.23f) < 1e-4f && Mathf.Abs(WarpforgeAudio.VoiceOver - 0.61f) < 1e-4f,
                       "（前提）真源 `_music/_fx/_vo` = .37/.23/.61（经真 setter，等同拖完三条滑杆/读档 Apply 后）");
                    Ok(s, Mathf.Abs(GameStaticData.MusicVolume - WarpforgeAudio.Music) < 1e-5f
                        && Mathf.Abs(GameStaticData.SoundFxVolume - WarpforgeAudio.SoundFx) < 1e-5f
                        && Mathf.Abs(GameStaticData.VoiceOversVolume - WarpforgeAudio.VoiceOver) < 1e-5f,
                       "（前提）setter 当刻三镜像跟随真值 .37/.23/.61");
                    string mixerBefore = WarpforgeAudio.Dump();
                    float prefBefore = PlayerPrefs.GetFloat(WarpforgeAudio.MusicPrefKey, -1f);

                    GameStaticData.LoadSharedDefaultValues();      // = MainMenuRuntime.Awake 里那一句（原版默认值快照语义照旧）
                    Ok(s, Mathf.Abs(GameStaticData.MusicVolume - 1f) < 1e-6f && Mathf.Abs(GameStaticData.SoundFxVolume - 1f) < 1e-6f
                        && Mathf.Abs(GameStaticData.VoiceOversVolume - 1f) < 1e-6f,
                       "（复现）`LoadSharedDefaultValues()` 本身仍把三格音量**默认值快照**写成 1/1/1（⛔ 不改它的原版语义）");

                    bool changed = WarpforgeAudio.ResyncGameStaticMirrors();   // = MainMenuRuntime.Awake 紧随其后的那一句
                    Ok(s, changed, "★ `ResyncGameStaticMirrors()` 检测到镜像偏差并返回 true（改坏法：删 Awake 里的调用 ⇒ 镜像停在 1 ⇒ 下三条红）");
                    Ok(s, Mathf.Abs(GameStaticData.MusicVolume - WarpforgeAudio.Music) < 1e-6f && Mathf.Abs(GameStaticData.MusicVolume - 0.37f) < 1e-4f,
                       "★ 重对齐后 `GameStaticData.MusicVolume` == `WarpforgeAudio.Music`（.37，不再被出厂 1 覆盖）");
                    Ok(s, Mathf.Abs(GameStaticData.SoundFxVolume - WarpforgeAudio.SoundFx) < 1e-6f && Mathf.Abs(GameStaticData.SoundFxVolume - 0.23f) < 1e-4f,
                       "★ 重对齐后 `GameStaticData.SoundFxVolume` == `WarpforgeAudio.SoundFx`（.23）");
                    Ok(s, Mathf.Abs(GameStaticData.VoiceOversVolume - WarpforgeAudio.VoiceOver) < 1e-6f && Mathf.Abs(GameStaticData.VoiceOversVolume - 0.61f) < 1e-4f,
                       "★ 重对齐后 `GameStaticData.VoiceOversVolume` == `WarpforgeAudio.VoiceOver`（.61）");
                    Ok(s, !WarpforgeAudio.ResyncGameStaticMirrors(), "…幂等：已对齐后再调返回 false（不重复打日志）");
                    Ok(s, WarpforgeAudio.Dump() == mixerBefore, "…Resync **不动 mixer**：`Dump()` 前后逐字相同");
                    Ok(s, PlayerPrefs.GetFloat(WarpforgeAudio.MusicPrefKey, -2f) == prefBefore, "…Resync **不写 PlayerPrefs**：`MusicVolume` 键前后同值");
                    Ok(s, Mathf.Abs(WarpforgeAudio.Music - 0.37f) < 1e-4f && Mathf.Abs(WarpforgeAudio.SoundFx - 0.23f) < 1e-4f && Mathf.Abs(WarpforgeAudio.VoiceOver - 0.61f) < 1e-4f,
                       "…Resync 不反写真源：`_music/_fx/_vo` 仍是 .37/.23/.61");
                }
                finally
                {
                    // 还原进段前真值/mixer/Prefs/镜像（自检不把 Editor 的音频或玩家偏好留在测试值上）
                    WarpforgeAudio.SetMusic(aM);
                    WarpforgeAudio.SetSoundFx(aFx);
                    WarpforgeAudio.SetVoiceOver(aVo);
                    if (hadMusicPref) PlayerPrefs.SetFloat(WarpforgeAudio.MusicPrefKey, oldMusicPref);
                    else PlayerPrefs.DeleteKey(WarpforgeAudio.MusicPrefKey);
                    PlayerPrefs.Save();
                    GameStaticData.MusicVolume = m0; GameStaticData.SoundFxVolume = fx0; GameStaticData.VoiceOversVolume = vo0;
                    GameStaticData.hiFPS = hfWas; GameStaticData._disableParticles = dpWas;
                    GameStaticData.lastRegistrationShowTime = lrsWas; GameStaticData.lastTimeAskedForNotifications = ltaWas;
                }
            }

            // ---- ⑨ 🆕 2026-12-27（会话449 g003_restart 真机确认）：选「中」→ 重启 → MainMenuRuntime.Awake 的 LoadSharedDefaultValues
            //   把 graphicsQuality 写回 Ultra（下拉回超高、超采样行多出来、再关窗静默写回 Ultra）；同理 AutoZoom/Touch/Notifications/TextInHand
            //   公共镜像也被打回出厂。修法 = Awake 随后调 `SettingsStartup.ResyncAfterDefaults()` 从各自真源恢复。本段走完整顺序：
            //   保存 Medium（chosenManually）→ 真源各置非出厂态 → 模拟 Awake reset（断确实写回默认）→ Resync → 断全部恢复真值且 vsync/FPS 未被 reset。
            {
                bool hfWas = GameStaticData.hiFPS, dpWas = GameStaticData._disableParticles;
                long lrsWas = GameStaticData.lastRegistrationShowTime, ltaWas = GameStaticData.lastTimeAskedForNotifications;
                bool ssTruthWas = SuperSampling.Enabled;
                try
                {
                    // ① 画质：经产品 Save（与下拉 `ChooseQualityOption` / `LocalPlayerDataStore.Apply` 同一出口）保存 Medium（= 存档 chosenManually 真值）
                    GraphicQuality.PersistOverride = true;
                    GameStaticData.graphicsQuality = GameStaticData.EverguildQualitySetting.Medium;
                    GraphicQuality.Save(GameStaticData.EverguildQualitySetting.Medium);
                    Eq(s, GraphicQuality.Resolved, GameStaticData.EverguildQualitySetting.Medium, "（前提）画质真值 Resolved = Medium（Save 记下，等同存档 graphicsQuality:2 chosenManually:true）");
                    Eq(s, GameStaticData.graphicsQuality, GameStaticData.EverguildQualitySetting.Medium, "（前提）Awake reset 之前 `GameStaticData.graphicsQuality` = Medium");
                    Ok(s, !SuperSampling.AllowedByQuality && !SuperSampling.RowVisible, "（前提）Medium ⇒ `SuperSampling.AllowedByQuality=false` / 超采样行不应显示");

                    // ② 其余同类公共格的真源都设成非出厂值（自检注入：全部 PersistOverride / RestoreForTest，不写玩家 Prefs）
                    AutoZoom.PersistOverride = true;
                    AutoZoom.RestoreForTest(false, false);
                    AutoZoom.Set(true);                                            // 真源 AutoZoom.Enabled=true
                    SettingsWindow.GeneralFlags.PersistOverride = true;
                    SettingsWindow.GeneralFlags.RestoreForTest(false, false, false);
                    SettingsWindow.GeneralFlags.TouchInput = true;                 // 真源 TouchInput=true
                    SettingsWindow.GeneralFlags.DisableNotifications = true;       // 真源 DisableNotifications=true
                    SettingsWindow.TextInHand.PersistOverride = true;
                    SettingsWindow.TextInHand.RestoreForTest(0);
                    SettingsWindow.TextInHand.Value = 2;                           // 真源 / 消费者 CardView.HandTextFormat=2 (OnlyName)
                    GameStaticData.vsync = false; GameStaticData.FPSLimit = 1;     // 监视：LoadSharedDefaultValues 不应写这两格

                    // ③ 模拟 MainMenuRuntime.Awake 第 2 句：原版默认值快照照旧写回出厂
                    GameStaticData.LoadSharedDefaultValues();
                    Eq(s, GameStaticData.graphicsQuality, GameStaticData.EverguildQualitySetting.Ultra, "（复现 g003）`LoadSharedDefaultValues()` 把 `graphicsQuality` 写回出厂 Ultra —— 默认值快照语义原样保留");
                    Ok(s, SuperSampling.AllowedByQuality, "（复现 g003）被写回 Ultra 后 `SuperSampling.AllowedByQuality` 变 true（超采样行会多出来）—— 尚未 Resync 时的错误中间态");
                    Ok(s, !GameStaticData.useCombatAutoZoom && !GameStaticData.touchInput && !GameStaticData.notificationsOn
                        && GameStaticData.cardsTextInHandFormat == GameStaticData.CardTextsInHandOptions.Default,
                       "（复现）同一 reset 也把 useCombatAutoZoom / touchInput / notificationsOn / cardsTextInHandFormat 公共格写回默认");
                    Ok(s, !GameStaticData.vsync && GameStaticData.FPSLimit == 1, "（核对）`LoadSharedDefaultValues()` 不写 `vsync/FPSLimit` ⇒ Post 钩子已应用的值未被这次 reset 覆盖");

                    // ④ 模拟 Awake 紧随其后的统一重对齐
                    GameStaticData.useSuperSampling = !ssTruthWas;                 // 故意先摆成与真源相反，验证统一方法也回填该镜像
                    bool anyChanged = SettingsStartup.ResyncAfterDefaults();
                    Ok(s, anyChanged && SettingsStartup.LastGraphicsRestored, "★ `SettingsStartup.ResyncAfterDefaults()` 报告发生了偏差对齐（LastGraphicsRestored=true）");
                    Eq(s, GameStaticData.graphicsQuality, GameStaticData.EverguildQualitySetting.Medium, "★★ Resync 后 `GameStaticData.graphicsQuality` = Medium（g003 探针 graphicsQualityInt 应为 2，不再是 Ultra/4）");
                    Eq(s, (int)GraphicQuality.Resolved, 2, "…`GraphicQuality.Resolved` 仍为 2（真值没被默认快照吃掉）");
                    Ok(s, !SuperSampling.AllowedByQuality && !SuperSampling.RowVisible, "★★ Resync 后 `SuperSampling.AllowedByQuality=false` / `RowVisible=false`（下拉应印「中」、超采样行隐藏）");
                    var tierMedium = GraphicsQualityRuntime.TierOf(GameStaticData.graphicsQuality);
                    Ok(s, !tierMedium.Hdr && !tierMedium.DepthTexture && !tierMedium.MainLightShadows && tierMedium.ShadowmapResolution == 512,
                       "★★ 按恢复后的档位取运行时档表 = Medium（hdr=False depth=False mainShadows=False shadowmap=512 —— 与 g002 已应用的 URP 字段一致；reset/Resync 都不改资产）");
                    Ok(s, AutoZoom.Enabled && GameStaticData.useCombatAutoZoom, "★ Resync 后镜像 `GameStaticData.useCombatAutoZoom` == 真源 `AutoZoom.Enabled` == true");
                    Ok(s, SettingsWindow.GeneralFlags.TouchInput && GameStaticData.touchInput, "★ Resync 后镜像 `GameStaticData.touchInput` == 真源 `GeneralFlags.TouchInput` == true");
                    Ok(s, SettingsWindow.GeneralFlags.DisableNotifications && GameStaticData.notificationsOn, "★ Resync 后镜像 `GameStaticData.notificationsOn` == 真源 `GeneralFlags.DisableNotifications` == true");
                    Ok(s, SettingsWindow.TextInHand.Value == 2 && CardView.HandTextFormat == 2 && GameStaticData.cardsTextInHandFormat == GameStaticData.CardTextsInHandOptions.OnlyName,
                       "★ Resync 后 `cardsTextInHandFormat` 镜像 == 真源 `TextInHand.Value` == CardView.HandTextFormat == 2 (OnlyName)");
                    Ok(s, GameStaticData.useSuperSampling == ssTruthWas && GameStaticData.useSuperSampling == SuperSampling.Enabled, "★ Resync 后 `useSuperSampling` 镜像 == 真源 `SuperSampling.Enabled`");
                    Ok(s, !GameStaticData.vsync && GameStaticData.FPSLimit == 1, "…Resync 之后 `vsync/FPSLimit` 仍是 Post 钩子应用的那组值（false / 1），未被重置");
                }
                finally
                {
                    // 外层 finally 会还原画质档/AutoZoom/GeneralFlags/TextInHand/SuperSampling/vsync/FPS；这里只补 LoadSharedDefaultValues 顺带写的这几格。
                    GameStaticData.hiFPS = hfWas; GameStaticData._disableParticles = dpWas;
                    GameStaticData.lastRegistrationShowTime = lrsWas; GameStaticData.lastTimeAskedForNotifications = ltaWas;
                }
            }
        }
        catch (Exception e)
        {
            // 不把异常抛回宿主：记一条红，finally 照常还原静态态（失败原因与栈都在消息里）。
            Ok(s, false, "设置域接线自检抛异常（上面已过的断言仍计数；此项为红）：" + e.GetType().Name + ": " + e.Message);
        }
        finally
        {
            // ---- 原值放回（顺序：先写真源，再同步镜像）----
            Loc.SetLanguage(langWas);
            Loc.PersistOverride = locPersistWas;

            AutoZoom.PersistOverride = azPWas;
            AutoZoom.RestoreForTest(azWas, azChosenWas);

            SettingsWindow.GeneralFlags.PersistOverride = gfPWas;
            SettingsWindow.GeneralFlags.RestoreForTest(gfBotsWas, gfNotifWas, gfTouchWas);

            SettingsWindow.TextInHand.PersistOverride = tihPWas;
            SettingsWindow.TextInHand.RestoreForTest(tihWas);
            CardView.SetHandTextFormat(tihWas);

            SuperSampling.PersistOverride = ssPWas;
            SetStaticField(typeof(SuperSampling), "_loaded", true);
            SetStaticField(typeof(SuperSampling), "_enabled", ssEnabledWas);
            SetStaticField(typeof(SuperSampling), "_dirty", ssDirtyWas);
            GameStaticData.useSuperSampling = ssEnabledWas;

            GameStaticData.graphicsQuality = qualityWas;
            GraphicQuality.PersistOverride = true;               // 只回写内存镜像，⛔ 不为自检新增/改写玩家的 PlayerPrefs 键
            GraphicQuality.Save(qualityWas);
            GraphicQuality.PersistOverride = gqPWas;
            SettingsWindow.ApplyGraphicsChangesOnClose = gfxDirtyWas;
            SuperSampling.ApplyCardAntiAliasingKeyword();      // 档位关键字回到进段前那一档

            GameStaticData.vsync = vsyncWas;
            GameStaticData.FPSLimit = fpsWas;
            Application.targetFrameRate = targetWas;
            SettingsWindow.VSyncSetterOverride = vsOverrideWas;
            SettingsWindow.FullScreenGetter = fsGetterWas;
            SettingsWindow.FullScreenSetter = fsSetterWas;
            SettingsWindow.WindowModePersistOverride = wmPWas;
            GraphicsQualityRuntime.BatchApplyForTest = batchApplyWas;
            GraphicsQualityRuntime.RestoreBaselineForTest();

            if (win != null) { try { win.RebuildGfxRows(); win.RefreshTexts(); win.OpenTab(tabWas); } catch { } }
        }
    }
}
