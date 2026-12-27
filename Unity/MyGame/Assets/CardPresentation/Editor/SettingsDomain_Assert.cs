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
using System.IO;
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
        bool tihChosenWas = SettingsWindow.TextInHand.ChosenManually;

        bool ssPWas = SuperSampling.PersistOverride;
        bool ssEnabledWas = SuperSampling.Enabled, ssDirtyWas = SuperSampling.Dirty, ssChosenWas = SuperSampling.ChosenManually;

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

            // ---- ⑩..⑬ 🆕 2026-12-27（会话450 · 设置整块实机验收 BUG-1..5 的防回归断言）----
            RunPointerIsolation(win, s);
            RunGfxPersistenceRoundTrip(win, s);
            RunWindowModeCaption(win, s);
            RunInputTextLayout(win, s);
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
            SettingsWindow.TextInHand.RestoreForTest(tihWas, tihChosenWas);
            CardView.SetHandTextFormat(tihWas);

            SuperSampling.PersistOverride = ssPWas;
            SuperSampling.RestoreForTest(ssEnabledWas, ssDirtyWas, ssChosenWas);   // 值 / 脏位 / 手动标记一起放回（⛔ 不动 Prefs）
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

    // ====================================================================================================================
    //  🆕 2026-12-27（会话450 · 设置整块实机验收 BUG-1..5）：防回归断言
    // ====================================================================================================================
    static bool IsUnder(Transform t, Transform root)
    {
        while (t != null) { if (t == root) return true; t = t.parent; }
        return false;
    }

    static Label CaptionOf(SettingsWindow win, int which)
    {
        var f = win.DropdownFieldNode(which);
        var n = f != null ? MenuCheck.FindChild(f, "Label") : null;
        return n != null ? n.GetComponent<Label>() : null;
    }

    static void TypeChars(PointerLayer pl, string text)
    {
        for (int i = 0; i < text.Length; i++) pl.TypeChar(text[i]);
    }

    // ---- ⑩ BUG-1：隐藏的媒体页滑条 / 浮层下面的滑条不接指针 ----
    static void RunPointerIsolation(SettingsWindow win, CheckSink s)
    {
        MenuCheck.Section(s, "⑩ 会话450 · BUG-1 防回归：非当前页控件不接指针（隐藏媒体页滑条 / 下拉 Blocker）");
        var tabWas = win.Current;
        var sliders = win.AudioSliders;
        bool have = sliders != null && sliders.Length == 3 && sliders[0] != null && sliders[1] != null && sliders[2] != null
                    && sliders[0].Node != null && sliders[1].Node != null && sliders[2].Node != null;
        Ok(s, have, "（前提）媒体页三根音量滑条的节点都在");
        if (!have) return;
        float m0 = WarpforgeAudio.Music, fx0 = WarpforgeAudio.SoundFx, vo0 = WarpforgeAudio.VoiceOver;
        bool changed = false;
        try
        {
            win.OpenTab(SettingsTab.Graphics);
            var gtab = Child(win.transform, "Graphics Tab");
            var mtab = Child(win.transform, "Media Tab");
            Ok(s, gtab != null && gtab.gameObject.activeInHierarchy && mtab != null && !mtab.gameObject.activeInHierarchy,
               "（前提）当前页 = 图形页：Graphics Tab 激活、Media Tab 未激活");

            bool allHidden = true;
            for (int i = 0; i < sliders.Length; i++)
            {
                var n = sliders[i].Node;
                bool hidden = n != null && !n.gameObject.activeInHierarchy;
                allHidden &= hidden;
                Vector3 wp = sliders[i].WorldPos;
                int over = win.AudioSliderPointerAt(wp, true, true);       // = UpdateAudioSliders 每帧喂的真实指针路径
                Eq(s, over, -1, $"图形页上把真实指针「按下」喂给隐藏的第 {i} 根音量滑条 ⇒ 返回 -1（改坏法：只看 WfSlider.Visible=activeSelf ⇒ 返回 {i} 并改音量）");
                win.AudioSliderPointerAt(wp, false, false);                 // 松手（旧实现下这一步也不会撤销已经改掉的音量）
            }
            Ok(s, allHidden, "三根音量滑条节点 activeInHierarchy 全 false（随 Media Tab 的 SetActive(false) 一起关）");
            changed = Mathf.Abs(WarpforgeAudio.Music - m0) > 1e-6f || Mathf.Abs(WarpforgeAudio.SoundFx - fx0) > 1e-6f || Mathf.Abs(WarpforgeAudio.VoiceOver - vo0) > 1e-6f;
            Ok(s, !changed, $"★ 图形页上三次按下后 music/soundFx/voiceOver 一个都没变（仍 {m0:0.###}/{fx0:0.###}/{vo0:0.###}）");

            var pl = PointerLayer.Instance;
            Ok(s, pl != null, "（前提）PointerLayer.Instance 在场（GraphicRaycaster 等价命中口）");
            int badRay = 0;
            if (pl != null)
            {
                for (int i = 0; i < sliders.Length; i++)
                {
                    Vector2 pp = MenuCheck.PointerFramePx(sliders[i].Node);
                    var hits = PointerLayer.ButtonsAtForTest(pp.x, pp.y);
                    if (hits != null)
                        for (int k = 0; k < hits.Count; k++)
                            if (hits[k] != null && IsUnder(hits[k].transform, mtab)) badRay++;
                    var winner = pl.ButtonAt(pp.x, pp.y);
                    if (winner != null && IsUnder(winner.transform, mtab)) badRay++;
                }
            }
            Eq(s, badRay, 0, "图形页上 PointerLayer 射线扫三根隐藏滑条中心：候选表 / 赢家里属于 Media Tab 的 WindowButton = 0（非当前页不可命中）");

            win.OpenTab(SettingsTab.Audio);
            bool shown = true;
            for (int i = 0; i < sliders.Length; i++) shown &= sliders[i].Node.gameObject.activeInHierarchy;
            Ok(s, shown, "（对照）切到媒体页后三根滑条节点 activeInHierarchy 全 true（不是把媒体页控件整体禁掉）");
            Vector3 visWp = sliders[1].WorldPos;
            int overVis = win.AudioSliderPointerAt(visWp, false, false);
            Eq(s, overVis, 1, "（非回归）媒体页是当前页：同一指针位置悬停命中第 2 根音量滑条 = 1");

            var winSel = mtab != null ? MenuCheck.FindChild(mtab, "WindowMode Selector") : null;
            // ⚠️ 只取行自己的直接子件 `Hit`（递归找会先命中已经建过的 `Dropdown List` 里某个选项行）。
            var rowHit = winSel != null ? winSel.Find("Hit") : null;
            var rowWb = rowHit != null ? rowHit.GetComponent<WindowButton>() : null;
            bool opened = rowWb != null && rowWb.onClick != null;
            if (opened) rowWb.onClick.Invoke();
            opened = opened && win.DropdownOpen(SettingsWindow.DdWindowMode);
            Ok(s, opened, "（前提）媒体页点开窗口模式下拉（全屏 Blocker 盖住下层内容）");
            if (opened)
            {
                int underBlocker = win.AudioSliderPointerAt(visWp, true, true);
                Eq(s, underBlocker, -1, "下拉列表开着时把按下喂给下层滑条的位置 ⇒ 返回 -1（原版 Blocker 吞指针；raw polling 不得越过浮层）");
                win.AudioSliderPointerAt(visWp, false, false);
                bool esc = win.ESCPressed();
                Ok(s, esc && !win.DropdownOpen(SettingsWindow.DdWindowMode), "（收尾）ESC 只收下拉列表、不关窗");
                int after = win.AudioSliderPointerAt(visWp, false, false);
                Eq(s, after, 1, "（非回归）收起下拉后悬停命中恢复 = 1");
                win.AudioSliderPointerAt(new Vector3(9999f, 9999f, 0f), false, false);   // 把悬停态挪出三根滑条
            }
        }
        finally
        {
            if (changed) { WarpforgeAudio.SetMusic(m0); WarpforgeAudio.SetSoundFx(fx0); WarpforgeAudio.SetVoiceOver(vo0); }
            try { win.OpenTab(tabWas); } catch { }
        }
    }

    // ---- ⑪ BUG-2 / BUG-3：超采样 + 手牌文本「落盘 → 新进程读档 → Awake 默认快照 → Resync → URP 应用」----
    static void RunGfxPersistenceRoundTrip(SettingsWindow win, CheckSink s)
    {
        MenuCheck.Section(s, "⑪ 会话450 · BUG-2/3 防回归：超采样 & 手牌文本 落盘→新进程 Apply→Resync→URP");
        var langWas = Loc.Current; bool locPWas = Loc.PersistOverride;
        bool lpdPWas = LocalPlayerDataStore.PersistOverride;
        string rootWas = SaveCenter.OverrideRoot;
        bool azPWas = AutoZoom.PersistOverride, ssPWas = SuperSampling.PersistOverride, tihPWas = SettingsWindow.TextInHand.PersistOverride;
        bool gqPWas = GraphicQuality.PersistOverride, gfPWas = SettingsWindow.GeneralFlags.PersistOverride, smPWas = SmallScreenUI.PersistOverride;
        Action<int> vsWas = SettingsWindow.VSyncSetterOverride;
        bool batchWas = GraphicsQualityRuntime.BatchApplyForTest;
        bool autoWas = AutoZoom.Enabled, autoChWas = AutoZoom.ChosenManually;
        bool gBotsWas = SettingsWindow.GeneralFlags.DisableBots, gNotifWas = SettingsWindow.GeneralFlags.DisableNotifications, gTouchWas = SettingsWindow.GeneralFlags.TouchInput;
        int tihWas = SettingsWindow.TextInHand.Value; bool tihChWas = SettingsWindow.TextInHand.ChosenManually;
        bool ssWas = SuperSampling.Enabled, ssDirtyWas = SuperSampling.Dirty, ssChWas = SuperSampling.ChosenManually;
        var qualityWas = GameStaticData.graphicsQuality;
        float musicWas = WarpforgeAudio.Music, fxWas = WarpforgeAudio.SoundFx, voWas = WarpforgeAudio.VoiceOver;
        bool hadMusicPref = PlayerPrefs.HasKey(WarpforgeAudio.MusicPrefKey);
        float oldMusicPref = hadMusicPref ? PlayerPrefs.GetFloat(WarpforgeAudio.MusicPrefKey, 1f) : 1f;
        int targetWas = Application.targetFrameRate;
        LocalPlayerData lastWas = null;
        string dir = Path.Combine(Path.GetTempPath(), "wf_s450_settings_" + Guid.NewGuid().ToString("N"));
        var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        float baseScale = rp != null ? rp.renderScale : -1f;
        try
        {
            LocalPlayerDataStore.PersistOverride = true;
            lastWas = LocalPlayerDataStore.CopyOf(LocalPlayerDataStore.Collect());
            Directory.CreateDirectory(dir);
            SaveCenter.OverrideRoot = dir;

            // 自检隔离：所有持久化注入点打开（只改内存），URP 写入在批处理里由 BatchApplyForTest 允许（收尾还原）。
            Loc.PersistOverride = true;
            AutoZoom.PersistOverride = true; SuperSampling.PersistOverride = true; SettingsWindow.TextInHand.PersistOverride = true;
            GraphicQuality.PersistOverride = true; SettingsWindow.GeneralFlags.PersistOverride = true; SmallScreenUI.PersistOverride = true;
            SettingsWindow.VSyncSetterOverride = c => { };
            GraphicsQualityRuntime.BatchApplyForTest = true;

            // ---- 起点：首装未选过 ----
            GameStaticData.graphicsQuality = GameStaticData.EverguildQualitySetting.Ultra;
            GraphicQuality.Save(GameStaticData.EverguildQualitySetting.Ultra);
            SuperSampling.ResetForTest();
            SettingsWindow.TextInHand.ResetForTest();
            Ok(s, !SuperSampling.Enabled && !SuperSampling.Dirty && !SuperSampling.ChosenManually && SuperSampling.TargetRenderScale() == 1f,
               "（前提·首装）超采样关、dirty=false、未手动改过（ChosenManually=false）、目标 renderScale=1");
            Ok(s, SettingsWindow.TextInHand.Value == 0 && !SettingsWindow.TextInHand.ChosenManually && CardView.HandTextFormat == 0
                && GameStaticData.cardsTextInHandFormat == GameStaticData.CardTextsInHandOptions.Default,
               "（前提·首装）手牌文本未手动选过：值 0 / ChosenManually=false / CardView=0 / 镜像 Default（全文）");

            // ---- ⑪-A BUG-3：三档（仅描述 1 / 仅名称 2 / 选回全文 0）逐个「选择 → Collect → 模拟新进程静态复位 → RestoreFromSaved」----
            int[] fmts = { 1, 2, 0 };
            for (int k = 0; k < fmts.Length; k++)
            {
                int v = fmts[k];
                SettingsWindow.TextInHand.Value = v;
                var dSel = LocalPlayerDataStore.Collect();
                Ok(s, (int)dSel.cardsTextInHandFormat == v && dSel.cardsTextInHandFormatChosenManually && SettingsWindow.TextInHand.ChosenManually,
                   $"BUG-3 选第 {v} 档 ⇒ Collect 落盘格式 format={v} 且 cardsTextInHandFormatChosenManually=true（改坏法：chosen 恒 false ⇒ 红）");
                SettingsWindow.TextInHand.RestoreForTest(0, false); CardView.SetHandTextFormat(0); GameStaticData.cardsTextInHandFormat = GameStaticData.CardTextsInHandOptions.Default;
                SettingsWindow.TextInHand.RestoreFromSaved((int)dSel.cardsTextInHandFormat);
                Ok(s, SettingsWindow.TextInHand.Value == v && SettingsWindow.TextInHand.ChosenManually && CardView.HandTextFormat == v
                    && (int)GameStaticData.cardsTextInHandFormat == v,
                   $"BUG-3 新进程还原第 {v} 档 ⇒ TextInHand.Value / ChosenManually=true / CardView.HandTextFormat / 镜像 全为 {v}");
            }
            SettingsWindow.TextInHand.ResetForTest();
            var dFresh = LocalPlayerDataStore.Collect();
            Ok(s, (int)dFresh.cardsTextInHandFormat == 0 && !dFresh.cardsTextInHandFormatChosenManually && !SettingsWindow.TextInHand.ChosenManually,
               "BUG-3 首装未选过 ⇒ Collect 的 format=Default 且 chosen=false（不被上面测试污染；原版默认支 = 全文）");

            // ---- ⑪-B BUG-2 + BUG-3 一起：在「Ultra + 开超采样 + 仅名称」状态下关窗写总档 ----
            SettingsWindow.TextInHand.Value = 2;
            SuperSampling.Set(true);
            Ok(s, SuperSampling.Enabled && SuperSampling.Dirty && SuperSampling.ChosenManually && SuperSampling.TargetRenderScale() == 2f && GameStaticData.useSuperSampling,
               "（前提）点开超采样：Enabled=true / dirty=true / ChosenManually=true（原版手动闸）/ 目标 renderScale=2 / 镜像 true");
            var saved = LocalPlayerDataStore.Collect();
            Ok(s, saved.useSuperSampling, "BUG-2 Collect ⇒ 总档 useSuperSampling=true");
            Ok(s, saved.graphicsQualityChosenManually, "BUG-2 Collect ⇒ 总档 graphicsQualityChosenManually=true（只点超采样也留下手动证据；原版 LoadPlayerData 靠这一位才读存档里的 useSuperSampling）");
            Ok(s, saved.cardsTextInHandFormatChosenManually && (int)saved.cardsTextInHandFormat == 2, "BUG-3 Collect ⇒ 总档 format=2(OnlyName) 且 chosen=true");
            bool wrote = LocalPlayerDataStore.SavePlayerData();                  // PersistOverride=true：只写临时总档、不重放音频
            Ok(s, wrote, "（前提）SavePlayerData 写进临时档根成功（不碰玩家真档）");
            var disk = LocalPlayerDataStore.ReadDataFromFile();
            Ok(s, disk != null && disk.useSuperSampling && disk.graphicsQualityChosenManually && disk.cardsTextInHandFormatChosenManually && (int)disk.cardsTextInHandFormat == 2,
               "（前提）从临时档 JSON 读回：useSuperSampling=true · graphicsQualityChosenManually=true · format=2 · cardsText…ChosenManually=true");

            // ---- ⑪-C 模拟新进程：静态全回出厂 → Apply(读回的档)（走产品真支 PersistOverride=false）----
            LocalPlayerDataStore.ResetForTest();
            SuperSampling.ResetForTest();
            SettingsWindow.TextInHand.ResetForTest();
            Eq(s, SuperSampling.Enabled, false, "（复现起点）新进程出厂：SuperSampling.Enabled=false");
            Eq(s, SettingsWindow.TextInHand.Value, 0, "（复现起点）新进程出厂：TextInHand.Value=0（全文）");
            if (disk != null)
            {
                // 只把与这两条 BUG 无关、但会牵动别的子系统的 chosen 闸清掉（本段只验超采样 / 手牌文本；其余真源由本例自检还原）。
                var dIn = LocalPlayerDataStore.CopyOf(disk);
                dIn.autoCombatChosenManually = false; dIn.smallUIChosenManually = false; dIn.touchInputChosenManually = false;
                LocalPlayerDataStore.PersistOverride = false;
                LocalPlayerDataStore.Apply(dIn);

                Ok(s, SuperSampling.Enabled && GameStaticData.useSuperSampling && !SuperSampling.Dirty,
                   "★ BUG-2 Apply(新进程读档) ⇒ SuperSampling.Enabled=true / 镜像 true / dirty=false（改坏法：只灌镜像不写真源 ⇒ false ⇒ 红）");
                Ok(s, Mathf.Abs(SuperSampling.TargetRenderScale() - 2f) < 1e-4f,
                   $"★ BUG-2 …三层门目标 renderScale = 2（实得 {SuperSampling.TargetRenderScale():0.###}）");
                Ok(s, SettingsWindow.TextInHand.Value == 2 && SettingsWindow.TextInHand.ChosenManually && CardView.HandTextFormat == 2
                    && GameStaticData.cardsTextInHandFormat == GameStaticData.CardTextsInHandOptions.OnlyName,
                   "★ BUG-3 Apply(新进程读档) ⇒ TextInHand.Value=2 / ChosenManually=true / CardView.HandTextFormat=2 / 镜像 OnlyName（改坏法：只调 CardView.SetHandTextFormat ⇒ 真源仍 0 ⇒ 红）");

                // ---- ⑪-D MainMenuRuntime.Awake：LoadSharedDefaultValues 打回出厂 → ResyncAfterDefaults 统一重对齐 ----
                GameStaticData.LoadSharedDefaultValues();
                bool any = SettingsStartup.ResyncAfterDefaults();
                Ok(s, any == (SettingsStartup.LastGraphicsRestored || SettingsStartup.LastAudioRestored),
                   $"…ResyncAfterDefaults 已执行；返回值 {any} = LastGraphicsRestored({SettingsStartup.LastGraphicsRestored}) ‖ LastAudioRestored({SettingsStartup.LastAudioRestored})（这两格之外的对齐不计入返回值）");
                Ok(s, SettingsWindow.TextInHand.Value == 2 && CardView.HandTextFormat == 2
                    && GameStaticData.cardsTextInHandFormat == GameStaticData.CardTextsInHandOptions.OnlyName,
                   "★★ BUG-3 reset→Resync 后手牌文本仍 = 仅名称（2）：真源 / 消费者 / 镜像一致（改坏法：Value 读 Prefs 回 0 ⇒ 红）");
                Ok(s, SuperSampling.Enabled && GameStaticData.useSuperSampling,
                   "★★ BUG-2 reset→Resync 后超采样仍开：Enabled=true / 镜像 useSuperSampling=true");
                Ok(s, Mathf.Abs(SuperSampling.TargetRenderScale() - 2f) < 1e-4f, "…Resync 后目标 renderScale 仍 = 2");

                // ---- ⑪-E 启动 Post 拍 / 空关窗：SuperSampling.Apply 真写 URP renderScale；无改动再存不回退 ----
                Ok(s, rp != null, "（前提）拿到当前 URP 资产（UniversalRenderPipelineAsset）以回读 renderScale");
                if (rp != null)
                {
                    SuperSampling.Apply();
                    Ok(s, Mathf.Abs(rp.renderScale - 2f) < 1e-4f, $"★★★ BUG-2 SuperSampling.Apply ⇒ URP `renderScale` 回读 {rp.renderScale:0.###} == 2（超采样真的应用到渲染资产）");
                    Ok(s, !SuperSampling.Dirty, "…Apply 后 dirty 已清 false");
                    LocalPlayerDataStore.PersistOverride = true;                 // 下面的「空关窗保存」只写临时档、不重放音频
                    bool savedAgain = LocalPlayerDataStore.SavePlayerData();
                    Ok(s, savedAgain && SuperSampling.Enabled && SettingsWindow.TextInHand.Value == 2 && Mathf.Abs(rp.renderScale - 2f) < 1e-4f,
                       "★ BUG-2 空关窗（无改动再存一次总档 + ApplyIfDirty）不回退：超采样仍开、URP renderScale 仍 2");
                    SuperSampling.ApplyIfDirty();
                    Ok(s, SuperSampling.Enabled && Mathf.Abs(rp.renderScale - 2f) < 1e-4f, "…空关窗 ApplyIfDirty 后仍开 / renderScale 2");
                    var diskAgain = LocalPlayerDataStore.ReadDataFromFile();
                    Ok(s, diskAgain != null && diskAgain.useSuperSampling && diskAgain.cardsTextInHandFormatChosenManually && (int)diskAgain.cardsTextInHandFormat == 2,
                       "…空关窗重写后的总档仍 useSuperSampling=true / chosen=true / format=2（没有被 Collect 冲回 false）");

                    // ---- ⑪-F BUG-2 反向：关闭超采样 → 落盘 false → 新进程（故意先留脏 true）Apply → 必须保持关 / renderScale 1 ----
                    //      同时把 BUG-3 的手牌文本选回「全文(0)」一起落盘，验「选回全文也正确」且仍记手动=true。
                    SuperSampling.Set(false);
                    SettingsWindow.TextInHand.Value = 0;
                    Ok(s, !SuperSampling.Enabled && SuperSampling.Dirty && SuperSampling.TargetRenderScale() == 1f, "（前提）点关超采样：Enabled=false / dirty=true / 目标 1");
                    var savedOff = LocalPlayerDataStore.Collect();
                    Ok(s, !savedOff.useSuperSampling, "BUG-2 关闭后 Collect ⇒ 总档 useSuperSampling=false");
                    Ok(s, savedOff.cardsTextInHandFormatChosenManually && (int)savedOff.cardsTextInHandFormat == 0
                        && SettingsWindow.TextInHand.ChosenManually && SettingsWindow.TextInHand.Value == 0,
                       "BUG-3 选回「全文(0)」⇒ 值 0 且 chosen 仍 true（重启不会被当首装未选过）");
                    bool wroteOff = LocalPlayerDataStore.SavePlayerData();
                    var diskOff = LocalPlayerDataStore.ReadDataFromFile();
                    Ok(s, wroteOff && diskOff != null && !diskOff.useSuperSampling, "（前提）关闭态写进临时总档并读回：useSuperSampling=false");
                    SuperSampling.RestoreForTest(true, false, false);            // 模拟新进程内存里残留一个错误的「开」（未手动改过）
                    if (diskOff != null)
                    {
                        var dOff = LocalPlayerDataStore.CopyOf(diskOff);
                        dOff.autoCombatChosenManually = false; dOff.smallUIChosenManually = false; dOff.touchInputChosenManually = false;
                        LocalPlayerDataStore.PersistOverride = false;
                        LocalPlayerDataStore.Apply(dOff);
                        Ok(s, !SuperSampling.Enabled && !GameStaticData.useSuperSampling && Mathf.Abs(SuperSampling.TargetRenderScale() - 1f) < 1e-4f,
                           "★★ BUG-2 关闭后重启（Apply）⇒ Enabled=false / 镜像 false / 目标 renderScale=1（保持关）");
                        SuperSampling.Apply();
                        Ok(s, Mathf.Abs(rp.renderScale - 1f) < 1e-4f, $"★★★ …URP `renderScale` 回读 {rp.renderScale:0.###} == 1（超采样确实已关）");
                        Ok(s, SettingsWindow.TextInHand.Value == 0 && SettingsWindow.TextInHand.ChosenManually && CardView.HandTextFormat == 0,
                           "★ BUG-3 选回全文(0) 后重启 ⇒ Value=0 / chosen=true（手动选过全文，不会被当未选过）/ CardView=0");
                    }
                }
            }
        }
        catch (Exception e)
        {
            Ok(s, false, "⑪ 超采样/手牌文本持久化断言抛异常：" + e.GetType().Name + ": " + e.Message);
        }
        finally
        {
            LocalPlayerDataStore.PersistOverride = lpdPWas;
            LocalPlayerDataStore.SetLastForTest(lastWas);
            SaveCenter.OverrideRoot = rootWas;

            WarpforgeAudio.SetMusic(musicWas); WarpforgeAudio.SetSoundFx(fxWas); WarpforgeAudio.SetVoiceOver(voWas);
            if (hadMusicPref) PlayerPrefs.SetFloat(WarpforgeAudio.MusicPrefKey, oldMusicPref); else PlayerPrefs.DeleteKey(WarpforgeAudio.MusicPrefKey);
            PlayerPrefs.Save();
            Loc.SetLanguage(langWas); Loc.PersistOverride = locPWas;

            AutoZoom.PersistOverride = azPWas; AutoZoom.RestoreForTest(autoWas, autoChWas);
            SettingsWindow.GeneralFlags.PersistOverride = gfPWas; SettingsWindow.GeneralFlags.RestoreForTest(gBotsWas, gNotifWas, gTouchWas);
            SmallScreenUI.PersistOverride = smPWas;

            SettingsWindow.TextInHand.PersistOverride = tihPWas;
            SettingsWindow.TextInHand.RestoreForTest(tihWas, tihChWas);
            CardView.SetHandTextFormat(tihWas);

            SuperSampling.PersistOverride = ssPWas;
            SuperSampling.RestoreForTest(ssWas, ssDirtyWas, ssChWas);

            if (rp != null && baseScale >= 0f)
            {
                if (Mathf.Abs(rp.renderScale - baseScale) > 1e-5f) rp.renderScale = baseScale;
                UnityEditor.EditorUtility.ClearDirty(rp);
            }
            GraphicQuality.PersistOverride = true; GraphicQuality.Save(qualityWas); GraphicQuality.PersistOverride = gqPWas;
            SettingsWindow.VSyncSetterOverride = vsWas;
            GraphicsQualityRuntime.BatchApplyForTest = batchWas;
            Application.targetFrameRate = targetWas;
            try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch { }
        }
    }

    // ---- ⑫ BUG-4：窗口模式下拉 caption 跟选择走（真实切换是异步的）----
    static void RunWindowModeCaption(SettingsWindow win, CheckSink s)
    {
        MenuCheck.Section(s, "⑫ 会话450 · BUG-4 防回归：窗口模式下拉 caption / 选中索引随选择立即更新（不等滞后的 Screen.fullScreen）");
        var tabWas = win.Current;
        var gWas = SettingsWindow.FullScreenGetter; var setWas = SettingsWindow.FullScreenSetter; bool pWas = SettingsWindow.WindowModePersistOverride;
        bool reported = false, requested = false; int setCalls = 0;
        try
        {
            SettingsWindow.WindowModePersistOverride = true;
            SettingsWindow.FullScreenGetter = () => reported;                 // 模拟真实 OS：SetResolution 之后这一拍仍报旧值
            SettingsWindow.FullScreenSetter = v => { requested = v; setCalls++; };
            win.ResetWindowModeUiCacheForTest();
            win.OpenTab(SettingsTab.Audio);
            var cap = CaptionOf(win, SettingsWindow.DdWindowMode);
            Ok(s, cap != null, "（前提）媒体页窗口模式下拉的 caption Label 取得到");
            if (cap == null) return;
            string fullLabel = Loc.T("Settings/Media/WindowMode/Fullscreen");
            string windowedLabel = Loc.T("Settings/Media/WindowMode/Windowed");
            Ok(s, !string.IsNullOrEmpty(fullLabel) && !string.IsNullOrEmpty(windowedLabel) && fullLabel != windowedLabel,
               $"（前提）两条官方词条不同：全屏「{fullLabel}」/ 窗口化「{windowedLabel}」");
            Eq(s, cap.Text, windowedLabel, "（前提）初始实时窗口化（reported=false）⇒ caption = 窗口化");

            var mtab = Child(win.transform, "Media Tab");
            var winSel = mtab != null ? MenuCheck.FindChild(mtab, "WindowMode Selector") : null;
            var rowHit = winSel != null ? winSel.Find("Hit") : null;               // 直接子件 = 行自己的 Hit（不是 Dropdown List 里的选项行）
            var rowWb = rowHit != null ? rowHit.GetComponent<WindowButton>() : null;
            Ok(s, rowWb != null && rowWb.onClick != null, "（前提）窗口模式行 Hit 绑了 WindowButton");
            if (rowWb == null || rowWb.onClick == null) return;

            rowWb.onClick.Invoke();
            Ok(s, win.DropdownOpen(SettingsWindow.DdWindowMode), "（前提）点行 ⇒ 下拉列表打开");
            bool picked = Click(win.DropdownRowHit(SettingsWindow.DdWindowMode, 0));
            Ok(s, picked && setCalls == 1 && requested, "选「全屏」⇒ 真实切换请求 SetFullScreen(true) 恰好一次（注入 Setter 收到 true）");
            Eq(s, reported, false, "（复现实机异步）此刻 OS 实时上报仍是旧值 false —— 修复前 caption 就是在这拍被印回旧档");
            Eq(s, cap.Text, fullLabel, "★★ 选完全屏 caption 立即 = 官方「全屏」（改坏法：按滞后实时值重算 ⇒ 印回「窗口化」⇒ 红）");

            reported = true;                                                  // OS 追上
            win.RefreshTexts();
            Eq(s, cap.Text, fullLabel, "OS 追上（reported=true）后再 RefreshTexts：caption 仍 = 全屏，不会闪回");

            rowWb.onClick.Invoke();
            Ok(s, win.DropdownOpen(SettingsWindow.DdWindowMode), "（前提）全屏态再次点开下拉");
            picked = Click(win.DropdownRowHit(SettingsWindow.DdWindowMode, 1));
            Ok(s, picked && setCalls == 2 && !requested, "选回「窗口化」⇒ 真实切换请求 SetFullScreen(false)（Setter 收到 false）");
            Eq(s, reported, true, "（复现实机异步）此刻实时上报仍是旧值 true");
            Eq(s, cap.Text, windowedLabel, "★★ 选回窗口化 caption 立即 = 官方「窗口化」");
            reported = false; win.RefreshTexts();
            Eq(s, cap.Text, windowedLabel, "OS 追上（reported=false）后 RefreshTexts：caption 仍 = 窗口化");

            reported = true; win.RefreshTexts();
            Eq(s, cap.Text, fullLabel, "（灭自证）缓存与实时追平后自动清空：外部 reported=true ⇒ caption 重新跟实时值印全屏（不是锁死上次选择）");
        }
        catch (Exception e)
        {
            Ok(s, false, "⑫ 窗口模式 caption 断言抛异常：" + e.GetType().Name + ": " + e.Message);
        }
        finally
        {
            SettingsWindow.FullScreenGetter = gWas; SettingsWindow.FullScreenSetter = setWas; SettingsWindow.WindowModePersistOverride = pWas;
            try { win.ResetWindowModeUiCacheForTest(); win.OpenTab(tabWas); } catch { }
        }
    }

    // ---- ⑬ BUG-5：账户页 / 登录窗输入框从首字符可见；聚焦超框宽才左滚；失焦回左 ----
    static void RunInputTextLayout(SettingsWindow win, CheckSink s)
    {
        MenuCheck.Section(s, "⑬ 会话450 · BUG-5 防回归：账户页 / 登录窗输入框文字排布（首字符可见 · 超宽左滚 · 光标对齐）");
        var pl = PointerLayer.Instance;
        Ok(s, pl != null, "（前提）PointerLayer.Instance 在场（Keyboard 文本焦点唯一入口）");
        if (pl == null) return;
        var tabWas = win.Current;
        bool lwWasOpen = win.LoginWindowOpen;
        string oAccE = win.AccountEmail != null ? win.AccountEmail.Text : null;
        string oAccP = win.AccountPassword != null ? win.AccountPassword.Text : null;
        string oLwE = win.LoginWindowEmail != null ? win.LoginWindowEmail.Text : null;
        string oLwP = win.LoginWindowPassword != null ? win.LoginWindowPassword.Text : null;
        try
        {
            if (pl.TextEditing) pl.EndText(false);
            win.OpenTab(SettingsTab.Account);
            var em = win.AccountEmail; var pw = win.AccountPassword;
            Ok(s, em != null && pw != null && em.Root != null && pw.Root != null
                && em.Root.gameObject.activeInHierarchy && pw.Root.gameObject.activeInHierarchy,
               "（前提）账户页两颗输入框已建且在当前页激活");
            if (em == null || pw == null || em.Root == null || pw.Root == null) return;

            // ---- 账户页 · 邮箱 a@b.co ----
            em.SetText("");
            em.Focus();
            Ok(s, em.Focused, "（前提）点账户邮箱 ⇒ 进入 PointerLayer 文本焦点");
            TypeChars(pl, "a@b.co");
            Eq(s, em.Text, "a@b.co", "账户邮箱真实值 = a@b.co（完整）");
            Eq(s, em.ValueLabel.Text, "a@b.co_", "★ 焦点中 Label 显示 `a@b.co_`（全部 7 字符 + 光标下划线；改坏法=只在 Create 对齐一次 ⇒ 印出 `b.co_`）");
            var emTmp = em.ValueLabel.transform.Find("text");
            var emTmpText = emTmp != null ? emTmp.GetComponent<TMPro.TMP_Text>() : null;
            Ok(s, emTmpText != null && emTmpText.textInfo != null && emTmpText.textInfo.characterCount >= em.ValueLabel.Text.Length,
               $"…TMP 实排字符数 {((emTmpText != null && emTmpText.textInfo != null) ? emTmpText.textInfo.characterCount : 0)} ≥ 显示串 {em.ValueLabel.Text.Length}（不是只改了 value 字段）");
            float emW = em.ValueLabel.WorldW * LayoutSpace.PxPerWorldX;
            Ok(s, emW > 0f && emW < em.TextAreaWidthPx, $"（前提）`a@b.co_` 实宽 {emW:F1}px < Text Area 宽 {em.TextAreaWidthPx:F1}px ⇒ 不该滚动");
            Ok(s, Mathf.Abs(em.ScrollOffsetPx) < 0.01f, $"未超框宽 ⇒ ScrollOffsetPx = 0（实得 {em.ScrollOffsetPx:F3}）");
            Ok(s, Mathf.Abs(em.ValueInkLeftPx - em.TextAreaLeftPx) <= 0.75f,
               $"★★ 邮箱首字符 'a' 的左沿落在 Text Area 左沿（墨迹左沿 {em.ValueInkLeftPx:F2} vs 文本框左沿 {em.TextAreaLeftPx:F2} px；容差 0.75px）");
            Ok(s, em.ValueInkRightPx <= em.TextAreaRightPx + 0.75f,
               $"…尾字符+光标完整落在框内（墨迹右沿 {em.ValueInkRightPx:F2} ≤ 框右沿 {em.TextAreaRightPx:F2}）");

            pl.EndText(false);                                                // 失焦（取消编辑，值保留）
            Ok(s, !em.Focused && em.ValueLabel.Text == "a@b.co", "失焦后 Label 不再画光标：文本 = a@b.co");
            Ok(s, Mathf.Abs(em.ScrollOffsetPx) < 0.01f && Mathf.Abs(em.ValueInkLeftPx - em.TextAreaLeftPx) <= 0.75f,
               "…失焦仍从首字符起显示（ScrollOffsetPx≈0、墨迹左沿=框左沿）");

            // ---- 账户页 · 密码 secret123（明文显示语义照原版不改）----
            pw.SetText("");
            pw.Focus();
            Ok(s, pw.Focused, "（前提）账户密码框进入文本焦点");
            TypeChars(pl, "secret123");
            Eq(s, pw.Text, "secret123", "账户密码真实值 = secret123（原文保存，不改语义）");
            Eq(s, pw.ValueLabel.Text, "secret123_", "★ 密码框焦点中显示 `secret123_`（全部 9 字符 + 光标；改坏法 ⇒ 只见 `et123_`）");
            float pwW = pw.ValueLabel.WorldW * LayoutSpace.PxPerWorldX;
            Ok(s, pwW > 0f && pwW < pw.TextAreaWidthPx, $"（前提）`secret123_` 实宽 {pwW:F1}px < Text Area 宽 {pw.TextAreaWidthPx:F1}px");
            Ok(s, Mathf.Abs(pw.ScrollOffsetPx) < 0.01f && Mathf.Abs(pw.ValueInkLeftPx - pw.TextAreaLeftPx) <= 0.75f,
               $"★★ 密码首字符 's' 左沿=框左沿（墨迹 {pw.ValueInkLeftPx:F2} vs 框 {pw.TextAreaLeftPx:F2} px）且未滚动（offset {pw.ScrollOffsetPx:F3}）");
            Ok(s, pw.ValueInkRightPx <= pw.TextAreaRightPx + 0.75f, $"…尾字符+光标完整落在框内（墨迹右沿 {pw.ValueInkRightPx:F2} ≤ 框右沿 {pw.TextAreaRightPx:F2}）");

            // ---- 继续打到 64 字符上限：超框宽 ⇒ 正常左滚，右端（含光标）停在框右沿 ----
            TypeChars(pl, new string('x', 55));                               // 9 + 55 = 64 = PointerLayer.BeginText 的 maxLen
            Eq(s, pw.Text.Length, 64, "继续键入到上限：真实值长度 = 64");
            Eq(s, pw.ValueLabel.Text, pw.Text + "_", "焦点中 Label = 全部 64 字符 + 光标 `_`");
            var pwTmp = pw.ValueLabel.transform.Find("text");
            var pwTmpText = pwTmp != null ? pwTmp.GetComponent<TMPro.TMP_Text>() : null;
            float pwLongW = pw.ValueLabel.WorldW * LayoutSpace.PxPerWorldX;
            Ok(s, pwTmpText != null && pwTmpText.textInfo != null && pwTmpText.textInfo.characterCount >= 65 && pwLongW > pw.TextAreaWidthPx,
               $"（前提）TMP 实排 {(pwTmpText != null && pwTmpText.textInfo != null ? pwTmpText.textInfo.characterCount : 0)} 字符、实宽 {pwLongW:F1}px > 框宽 {pw.TextAreaWidthPx:F1}px ⇒ 进入溢出档");
            Ok(s, pw.ScrollOffsetPx > 0.5f && Mathf.Abs(pw.ScrollOffsetPx - (pwLongW - pw.TextAreaWidthPx)) <= 1.0f,
               $"★★ 超框宽：已左滚 {pw.ScrollOffsetPx:F1}px ≈ 溢出量 {pwLongW - pw.TextAreaWidthPx:F1}px");
            Ok(s, Mathf.Abs(pw.ValueInkRightPx - pw.TextAreaRightPx) <= 0.75f,
               $"★★ 溢出后右端（第 64 字符+光标）停在框右沿（墨迹右沿 {pw.ValueInkRightPx:F2} vs 框右沿 {pw.TextAreaRightPx:F2} px）");
            Ok(s, pw.ValueInkLeftPx < pw.TextAreaLeftPx - 1f, $"…首字符已滚出左沿（墨迹左沿 {pw.ValueInkLeftPx:F2} < 框左沿 {pw.TextAreaLeftPx:F2}；由 Text Area 的 RectMask2D 等效件裁掉）");

            pl.EndText(false);
            Ok(s, !pw.Focused && pw.ValueLabel.Text == pw.Text && Mathf.Abs(pw.ScrollOffsetPx) < 0.01f
                && Mathf.Abs(pw.ValueInkLeftPx - pw.TextAreaLeftPx) <= 0.75f,
               "★★ 失焦（长文本仍在）：ScrollOffsetPx 归 0、标签回到从首字符起显示；溢出尾部由框裁切");
            pw.SetText("");

            // ---- 登录弹窗 · 邮箱 / 密码 ----
            win.ShowLoginWindow();
            var le = win.LoginWindowEmail; var lp = win.LoginWindowPassword;
            Ok(s, win.LoginWindowOpen && le != null && lp != null && le.Root != null && lp.Root != null && le.Root.gameObject.activeInHierarchy,
               "（前提）登录弹窗已打开、两颗输入框激活");
            if (le != null && lp != null && le.Root != null && lp.Root != null && le.Root.gameObject.activeInHierarchy)
            {
                le.SetText("");
                le.Focus();
                Ok(s, le.Focused, "（前提）登录窗邮箱框进入文本焦点");
                TypeChars(pl, "abc@ib.co");
                Eq(s, le.Text, "abc@ib.co", "登录窗邮箱真实值 = abc@ib.co（完整）");
                Eq(s, le.ValueLabel.Text, "abc@ib.co_", "★ 登录窗邮箱焦点中显示 `abc@ib.co_`（首字符 a 起；改坏法 ⇒ 只见 `ib.co_`/`b.co_`）");
                Ok(s, Mathf.Abs(le.ScrollOffsetPx) < 0.01f && Mathf.Abs(le.ValueInkLeftPx - le.TextAreaLeftPx) <= 0.75f
                    && le.ValueInkRightPx <= le.TextAreaRightPx + 0.75f,
                   $"★★ 登录窗邮箱墨迹 [左 {le.ValueInkLeftPx:F2}, 右 {le.ValueInkRightPx:F2}] ⊂ 文本框 [{le.TextAreaLeftPx:F2}, {le.TextAreaRightPx:F2}]，offset {le.ScrollOffsetPx:F3}");
                pl.EndText(false);
                Ok(s, !le.Focused && le.ValueLabel.Text == "abc@ib.co", "失焦后显示完整 abc@ib.co（无光标）");

                lp.SetText("");
                lp.Focus();
                TypeChars(pl, "secret123");
                Eq(s, lp.Text, "secret123", "登录窗密码真实值 = secret123（完整）");
                Eq(s, lp.ValueLabel.Text, "secret123_", "★ 登录窗密码焦点中显示 `secret123_`（全部 9 字符 + 光标；改坏法 ⇒ 只见 `et123_`）");
                Ok(s, Mathf.Abs(lp.ScrollOffsetPx) < 0.01f && Mathf.Abs(lp.ValueInkLeftPx - lp.TextAreaLeftPx) <= 0.75f
                    && lp.ValueInkRightPx <= lp.TextAreaRightPx + 0.75f,
                   $"★★ 登录窗密码墨迹 [左 {lp.ValueInkLeftPx:F2}, 右 {lp.ValueInkRightPx:F2}] ⊂ 文本框 [{lp.TextAreaLeftPx:F2}, {lp.TextAreaRightPx:F2}]，offset {lp.ScrollOffsetPx:F3}");
                pl.EndText(false);
                Ok(s, !lp.Focused && lp.ValueLabel.Text == "secret123", "失焦后显示完整 secret123（无光标）");
            }
            // 官方失败红字 = 输入框外独立 Label（_acError/_lwError，各自 ShowAccountErrorText/ShowLoginErrorText 里 SetText 后重新 AlignLeft）；
            // 本段只改输入框内 `_value` 的排布，不共享其节点/遮罩 —— 红字文案·颜色仍由 B1VanillaSettings_Assert ⑥ 既有断言覆盖。
            Ok(s, win.AccountError != null && win.AccountError.transform != null && !IsUnder(win.AccountError.transform, em.Root)
                && win.LoginWindowError != null && win.LoginWindowError.transform != null && !IsUnder(win.LoginWindowError.transform, lp.Root),
               "（结构）账户页/登录窗的官方错误行是输入框外的独立 Label，不挂输入框 Text Area 的 RectMask2D 等效件 ⇒ 不被输入框滚动裁切");
        }
        catch (Exception e)
        {
            Ok(s, false, "⑬ 输入框排布断言抛异常：" + e.GetType().Name + ": " + e.Message);
        }
        finally
        {
            try { if (pl.TextEditing) pl.EndText(false); } catch { }
            try
            {
                if (win.AccountEmail != null && oAccE != null) win.AccountEmail.SetText(oAccE);
                if (win.AccountPassword != null && oAccP != null) win.AccountPassword.SetText(oAccP);
                if (win.LoginWindowEmail != null && oLwE != null) win.LoginWindowEmail.SetText(oLwE);
                if (win.LoginWindowPassword != null && oLwP != null) win.LoginWindowPassword.SetText(oLwP);
                if (win.LoginWindowOpen != lwWasOpen) { if (lwWasOpen) win.ShowLoginWindow(); else win.HideLoginWindow(); }
                win.OpenTab(tabWas);
            }
            catch { }
        }
    }
}
