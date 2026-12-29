// B469_AccountSocialPolish_Assert.cs — 会话469 · 账号/社交收尾补丁自检（纯 Editor 进程内 + 临时目录 + 独立 PlayerPrefs 测试命名空间；不触网、不写真实存档 / 真实用户键）
//
// 入口（Editor 批处理）：-executeMethod CardPresentation.B469_AccountSocialPolish_Assert.Run
// 覆盖：
//   A. TutorialPrefScope 纯键规则：生产键格式 WfProfile.<activeKey>.<原逻辑键>；自检改写为 null 时旧全局键逐字不变；逻辑键常量稳定。
//   B. WildcardTutorial 完成位（WfWildcardTutorial.Done）：guest / acct-A / acct-B 三分档互不继承；旧全局键只有 guest 首次读时一次性迁入 guest 分档键；
//      写路径（TutorialPrefScope.SetInt，= WildcardTutorial.Update 完成时那一句）按档写；ResetProgressForTest 只清当前档；Editor 旧宿主仍走旧逻辑键。
//   C. MenuTutorialFlow.Skipped：账号不继承旧全局跳过位；guest 一次性迁移；SetSkippedForDebug(true) / SkipAll 写分档键；
//      ResetProgress：账号档只清自己的分档键、不碰设备级旧键（guest 的旧值留给 guest），guest 档清分档键 + 旧全局键（含 v1），不碰账号分档键。
//   D. MenuTutorialFlow 完成位（WfMenuTutorial.Done.*）：随档 DemoData.tutorialsCompleted 优先（显式 false 也优先）；旧 Prefs 兜底按档隔离（账号不继承旧全局键，
//      guest 一次性迁移）；AllTutorialsCompleted / FirstTwoTutorialCompleted / IsTutorialIndexCompleted 走同一读口；Editor 旧宿主仍走旧逻辑键。
//   E. WfReplicaAgent 绑定重试常量契约（仅诊断桥；真实线程行为由主对话真 Player 受控重启验证）。
//   F. 账号页红字口径：AccountSessionController.UiConnectionHint 的 retry_wait / relogin_required 新文案（SettingsWindow.RefreshAccount → ApplyAccountConnectionHint
//      与探针 connectionHint 同源读取）；两态旧常量 AccountGuestPolicy.ConnectionHint 保持原样。
//
// ⛔ 不污染真实用户键：所有 PlayerPrefs 键都落在一个本次运行唯一的测试命名空间（WfT469_<guid8>.S.* / .L.*）——由 TutorialPrefScope 的两个 *OverrideForTest 注入；
//    finally 逐个 DeleteKey + Save，并还原两个 override、SaveCenter.OverrideRoot、SaveRoot.ProductProfilesForTest、AccountIdentityStore.RootOverrideForTest、
//    AccountSessionController.CloudSessionState 与 DemoDataStore 内存态。
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using UnityEngine;

namespace CardPresentation
{
    public static class B469_AccountSocialPolish_Assert
    {
        static int _pass, _fail;
        const string Tag = "[B469_AcctSocialPolish] ";
        const string PidA = "OFFLINE4690000101";
        const string PidB = "OFFLINE4690000102";

        static string _root;        // 临时身份基根（AccountIdentityStore.RootOverrideForTest）
        static string _saveRoot;    // 临时 SaveCenter.OverrideRoot（DemoData 落盘只在临时目录）
        static readonly HashSet<string> _touched = new HashSet<string>();

        static void Check(bool ok, string name, string detail = "")
        {
            if (ok) { _pass++; Debug.Log(Tag + "PASS " + name); }
            else { _fail++; Debug.LogError(Tag + "FAIL " + name + (string.IsNullOrEmpty(detail) ? "" : " :: " + detail)); }
        }

        static void Section(string s) { Debug.Log(Tag + "==== " + s + " ===="); }

        // ---- 键名助手：全部经生产 TutorialPrefScope（自检 override 生效中）----
        static string L(string logical) { return TutorialPrefScope.LegacyKey(logical); }
        static string G(string logical) { return TutorialPrefScope.ScopedKey(logical, AccountIdentityStore.GuestKey); }
        static string A(string logical) { return TutorialPrefScope.ScopedKey(logical, "acct-" + PidA); }
        static string Bk(string logical) { return TutorialPrefScope.ScopedKey(logical, "acct-" + PidB); }

        static void SetLegacy(string logical, int v) { string k = L(logical); _touched.Add(k); PlayerPrefs.SetInt(k, v); PlayerPrefs.Save(); }
        static void DelKeys(params string[] ks)
        {
            for (int i = 0; i < ks.Length; i++) { if (!string.IsNullOrEmpty(ks[i])) { _touched.Add(ks[i]); PlayerPrefs.DeleteKey(ks[i]); } }
            PlayerPrefs.Save();
        }
        static bool Has(string k) { return !string.IsNullOrEmpty(k) && PlayerPrefs.HasKey(k); }
        static int Get(string k) { return PlayerPrefs.GetInt(k, 0); }

        static void UseGuest() { Check(AccountIdentityStore.WriteForTest(_root, false, "", ""), "（夹具）写游客身份"); }
        static void UseAccount(string pid, string name) { Check(AccountIdentityStore.WriteForTest(_root, true, pid, name), "（夹具）写账号身份 " + pid); }

        static string DoneLogicalKey(MenuTutorialStageDef d)
        {
            if (d == null) return null;
            return MenuTutorialFlow.PrefDonePrefix + (string.IsNullOrEmpty(d.StageId) ? "#" + d.ClassName : d.StageId);
        }

        static void RemoveDir(string d) { try { if (Directory.Exists(d)) Directory.Delete(d, true); } catch (Exception) { } }

        /// <summary>把本次可能被产品代码写到/删到的全部键（4 个身份 × 全部逻辑键）预先登记，finally 一律 DeleteKey。</summary>
        static void RegisterTouchedKeys()
        {
            var logical = new List<string> { MenuTutorialFlow.PrefSkip, MenuTutorialFlow.PrefStageLegacy, MenuTutorialFlow.PrefDoneLegacy, WildcardTutorial.PrefDone };
            for (int i = 0; i < MenuTutorialStages.Count; i++)
            {
                string k = DoneLogicalKey(MenuTutorialStages.At(i));
                if (!string.IsNullOrEmpty(k)) logical.Add(k);
            }
            for (int i = 0; i < logical.Count; i++)
            {
                string s = logical[i];
                _touched.Add(L(s));
                _touched.Add(TutorialPrefScope.ScopedKey(s, AccountIdentityStore.GuestKey));
                _touched.Add(TutorialPrefScope.ScopedKey(s, "acct-" + PidA));
                _touched.Add(TutorialPrefScope.ScopedKey(s, "acct-" + PidB));
            }
        }

        // ============================================================ 入口

        public static void Run()
        {
            _pass = 0; _fail = 0; _touched.Clear();
            string tmp = Path.Combine(Path.GetTempPath(), "wf_b469_acctsocial_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            string oldRootOverride = AccountIdentityStore.RootOverrideForTest;
            string oldLegacyPrefix = TutorialPrefScope.LegacyPrefixOverrideForTest;
            string oldScopedPrefix = TutorialPrefScope.ScopedPrefixOverrideForTest;
            bool oldForce = SaveRoot.ProductProfilesForTest;
            string oldSaveCenterOverride = SaveCenter.OverrideRoot;
            string oldCloudState = AccountSessionController.CloudSessionState;
            try
            {
                _root = Path.Combine(tmp, "base");
                _saveRoot = Path.Combine(tmp, "savecenter");
                Directory.CreateDirectory(_root);
                Directory.CreateDirectory(_saveRoot);
                string ns = "WfT469_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".";
                AccountIdentityStore.RootOverrideForTest = _root;
                SaveCenter.OverrideRoot = _saveRoot;
                TutorialPrefScope.LegacyPrefixOverrideForTest = ns + "L.";
                TutorialPrefScope.ScopedPrefixOverrideForTest = ns + "S.";
                RegisterTouchedKeys();
                DemoDataStore.ResetForTest();

                TestKeyFormatPure();

                SaveRoot.ProductProfilesForTest = true;
                SaveRoot.ResetProfileBindingForTest();
                AccountIdentityStore.ResetCacheForTest();
                UseGuest();
                Debug.Log(Tag + "独立测试命名空间 = " + ns + "（旧全局键样例 `" + L(MenuTutorialFlow.PrefSkip) + "`；分档键样例 `" + G(MenuTutorialFlow.PrefSkip) + "`）");

                TestWildcardIsolation();
                TestSkippedIsolation();
                TestDoneIsolation();
                TestUiHintMapping();
                TestAgentRetryContract();
                TestAgentHandoffSourceOrder();
                TestAgentHandoffBehavior();
            }
            catch (Exception e)
            {
                _fail++;
                Debug.LogError(Tag + "EXCEPTION " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
            }
            finally
            {
                try
                {
                    foreach (string k in _touched) { try { if (!string.IsNullOrEmpty(k)) PlayerPrefs.DeleteKey(k); } catch (Exception) { } }
                    PlayerPrefs.Save();
                }
                catch (Exception) { }
                _touched.Clear();
                try { AccountSessionController.CloudSessionState = oldCloudState; } catch (Exception) { }
                TutorialPrefScope.LegacyPrefixOverrideForTest = oldLegacyPrefix;
                TutorialPrefScope.ScopedPrefixOverrideForTest = oldScopedPrefix;
                SaveRoot.ProductProfilesForTest = oldForce;
                SaveCenter.OverrideRoot = oldSaveCenterOverride;
                try { SaveRoot.ResetProfileBindingForTest(); } catch (Exception) { }
                try { AccountIdentityStore.RootOverrideForTest = oldRootOverride; } catch (Exception) { }
                try { AccountIdentityStore.ResetCacheForTest(); } catch (Exception) { }
                try { DemoDataStore.ResetForTest(); } catch (Exception) { }
                RemoveDir(tmp);
            }
            Debug.Log(Tag + "结果：通过 " + _pass + " / 失败 " + _fail);
        }

        // ============================================================ A. 纯键规则

        static void TestKeyFormatPure()
        {
            Section("A. TutorialPrefScope 生产键格式（纯字符串；临时清掉自检改写）");
            string sv = TutorialPrefScope.ScopedPrefixOverrideForTest, lv = TutorialPrefScope.LegacyPrefixOverrideForTest;
            TutorialPrefScope.ScopedPrefixOverrideForTest = null; TutorialPrefScope.LegacyPrefixOverrideForTest = null;
            try
            {
                Check(TutorialPrefScope.ProfilePrefix == "WfProfile.", "A1 分档前缀 = WfProfile.");
                Check(TutorialPrefScope.ScopedKey(MenuTutorialFlow.PrefSkip, "guest") == "WfProfile.guest.WfMenuTutorial.Skipped",
                      "A2 guest 跳过键 = WfProfile.guest.WfMenuTutorial.Skipped", TutorialPrefScope.ScopedKey(MenuTutorialFlow.PrefSkip, "guest"));
                Check(TutorialPrefScope.ScopedKey(WildcardTutorial.PrefDone, "guest") == "WfProfile.guest.WfWildcardTutorial.Done",
                      "A3 guest 万能牌教程完成键 = WfProfile.guest.WfWildcardTutorial.Done", TutorialPrefScope.ScopedKey(WildcardTutorial.PrefDone, "guest"));
                Check(TutorialPrefScope.ScopedKey(MenuTutorialFlow.PrefDonePrefix + "SelectArmy", "acct-OFFLINE1234567890") == "WfProfile.acct-OFFLINE1234567890.WfMenuTutorial.Done.SelectArmy",
                      "A4 账号档完成位键 = WfProfile.acct-<pid>.WfMenuTutorial.Done.<stageId>", TutorialPrefScope.ScopedKey(MenuTutorialFlow.PrefDonePrefix + "SelectArmy", "acct-OFFLINE1234567890"));
                Check(TutorialPrefScope.LegacyKey(MenuTutorialFlow.PrefSkip) == "WfMenuTutorial.Skipped" && TutorialPrefScope.LegacyKey(WildcardTutorial.PrefDone) == "WfWildcardTutorial.Done",
                      "A5 无自检改写时旧全局键名逐字不变（迁移源键与历史版本一致）");
                Check(MenuTutorialFlow.PrefDonePrefix == "WfMenuTutorial.Done." && MenuTutorialFlow.PrefSkip == "WfMenuTutorial.Skipped" && WildcardTutorial.PrefDone == "WfWildcardTutorial.Done",
                      "A6 逻辑键常量保持原值（既有断言/工具引用的名字稳定）");
            }
            finally { TutorialPrefScope.ScopedPrefixOverrideForTest = sv; TutorialPrefScope.LegacyPrefixOverrideForTest = lv; }
        }

        // ============================================================ B. WildcardTutorial 完成位

        static void TestWildcardIsolation()
        {
            Section("B. WildcardTutorial 完成位：按活动档隔离 + guest 一次性迁移 + 复位只清当前档 + 旧宿主兼容");
            string logical = WildcardTutorial.PrefDone;
            DelKeys(G(logical), A(logical), Bk(logical), L(logical));
            Check(TutorialPrefScope.IsProductScoped, "B1 前提：产品档模式生效（SaveRoot.ProductProfilesForTest=true）");
            UseGuest();
            Check(TutorialPrefScope.ActiveProfileKey() == AccountIdentityStore.GuestKey, "B2 guest 身份 → 活动档键 guest", TutorialPrefScope.ActiveProfileKey());
            Check(!WildcardTutorial.IsDone && !Has(G(logical)) && !Has(L(logical)), "B3 guest 无任何键 ⇒ 未完成；只读不建键、不写盘");

            // 旧设备级全局键只有 guest 可迁；账号 A/B 绝不继承
            SetLegacy(logical, 1);
            UseAccount(PidA, "甲");
            Check(TutorialPrefScope.ActiveProfileKey() == "acct-" + PidA, "B4 账号 A 身份 → 活动档键 acct-<pidA>", TutorialPrefScope.ActiveProfileKey());
            Check(!WildcardTutorial.IsDone, "B5 ★ 账号 A 不继承旧全局 WfWildcardTutorial.Done=1");
            Check(!Has(A(logical)) && Has(L(logical)), "B6 账号 A 只读不写：A 分档键不存在、旧全局键原样保留（未被账号消费）");
            UseAccount(PidB, "乙");
            Check(!WildcardTutorial.IsDone && !Has(Bk(logical)), "B7 账号 B 同样不继承旧全局键");
            UseGuest();
            Check(WildcardTutorial.IsDone, "B8 ★ guest 首次读：旧全局键=1 ⇒ 迁移后 IsDone=true");
            Check(Has(G(logical)) && Get(G(logical)) == 1 && !Has(L(logical)), "B9 ★ 迁移一次性：写 guest 分档键=1、删旧全局键",
                  "guest=" + (Has(G(logical)) ? Get(G(logical)).ToString() : "<none>") + " legacy=" + (Has(L(logical)) ? "still" : "deleted"));
            Check(WildcardTutorial.IsDone && Has(G(logical)), "B10 第二次读直接命中 guest 分档键");

            // 写路径（= WildcardTutorial.Update 完成时那一句 TutorialPrefScope.SetInt）：各档互不可见、互不覆盖
            UseAccount(PidA, "甲");
            Check(!WildcardTutorial.IsDone, "B11 guest 已完成不影响账号 A");
            TutorialPrefScope.SetInt(logical, 1); PlayerPrefs.Save();
            Check(WildcardTutorial.IsDone && Get(A(logical)) == 1 && Get(G(logical)) == 1, "B12 ★ 账号 A 完成只写 A 分档键；guest 分档键保持=1 互不覆盖");
            UseAccount(PidB, "乙");
            Check(!WildcardTutorial.IsDone && !Has(Bk(logical)), "B13 账号 B 不继承 A / guest 的完成位");
            UseGuest();
            Check(WildcardTutorial.IsDone, "B14 回 guest 仍是自己的完成位");

            // ResetProgressForTest：只清当前档
            UseAccount(PidA, "甲");
            WildcardTutorial.ResetProgressForTest();
            Check(!WildcardTutorial.IsDone && !Has(A(logical)), "B15 账号 A 复位 → A 完成位清空");
            Check(Has(G(logical)) && Get(G(logical)) == 1, "B16 账号 A 复位不动 guest 分档键");
            UseGuest();
            Check(WildcardTutorial.IsDone, "B17 guest 仍完成");
            UseAccount(PidA, "甲");
            TutorialPrefScope.SetInt(logical, 1); PlayerPrefs.Save();   // A 重新完成（下面验 guest 复位不碰它）
            UseGuest();
            WildcardTutorial.ResetProgressForTest();
            Check(!WildcardTutorial.IsDone && !Has(G(logical)) && !Has(L(logical)), "B18 guest 复位 → guest 分档键清空，且旧全局键不存在（不会复活）");
            UseAccount(PidA, "甲");
            Check(WildcardTutorial.IsDone, "B19 A 仍完成（guest 复位不碰 A 分档键）");
            UseAccount(PidB, "乙");
            TutorialPrefScope.SetInt(logical, 1); PlayerPrefs.Save();
            Check(WildcardTutorial.IsDone && Get(Bk(logical)) == 1, "B20 账号 B 完成写 B 分档键");
            UseGuest();
            Check(!WildcardTutorial.IsDone, "B21 guest 复位后未被 A / B 的完成位污染");
            TutorialPrefScope.SetInt(logical, 1); PlayerPrefs.Save();
            WildcardTutorial.ResetProgressForTest();
            UseAccount(PidA, "甲");
            Check(WildcardTutorial.IsDone && Has(A(logical)), "B22 guest 复位不碰账号 A 的分档键（A 仍完成）");
            UseAccount(PidB, "乙");
            WildcardTutorial.ResetProgressForTest();
            Check(!WildcardTutorial.IsDone && !Has(Bk(logical)), "B23 账号 B 复位只清 B（B 之前=1）");

            // Editor 旧宿主（产品档模式关 ⇒ 原逻辑键，既有 CollectionScene/其它断言路径不变）；经自检前缀仍不碰真实键
            SaveRoot.ProductProfilesForTest = false;
            try
            {
                DelKeys(L(logical), G(logical), A(logical), Bk(logical));
                SetLegacy(logical, 1);
                Check(!TutorialPrefScope.IsProductScoped && WildcardTutorial.IsDone, "B24 旧宿主（产品档模式关）仍读旧逻辑键=1 ⇒ IsDone（既有 Editor 自检路径不变）");
                WildcardTutorial.ResetProgressForTest();
                Check(!WildcardTutorial.IsDone && !Has(L(logical)) && !Has(G(logical)), "B25 旧宿主复位删旧逻辑键，不凭空建分档键");
            }
            finally { SaveRoot.ProductProfilesForTest = true; }
            DelKeys(G(logical), A(logical), Bk(logical), L(logical));
        }

        // ============================================================ C. MenuTutorialFlow.Skipped

        static void TestSkippedIsolation()
        {
            Section("C. MenuTutorialFlow.Skipped：按档写入/读取 + guest 迁移 + 重置清理边界");
            string skip = MenuTutorialFlow.PrefSkip;
            UseGuest();
            DelKeys(G(skip), A(skip), Bk(skip), L(skip));
            bool mg; string uk;
            int v = TutorialPrefScope.GetIntWithGuestLegacyMigration(skip, 0, out mg, out uk);
            Check(v == 0 && uk == G(skip) && !mg && !Has(G(skip)) && !Has(L(skip)), "C1 guest 无键 ⇒ 未跳过（读口 = StartFlow :238 同一条），不写键", uk + " v=" + v);

            // 旧全局跳过位：账号不继承；guest 迁一次
            SetLegacy(skip, 1);
            UseAccount(PidA, "甲");
            v = TutorialPrefScope.GetIntWithGuestLegacyMigration(skip, 0, out mg, out uk);
            Check(v == 0 && uk == A(skip) && !mg, "C2 ★ 账号 A 不继承旧全局 WfMenuTutorial.Skipped=1", uk + " v=" + v + " mg=" + mg);
            Check(!Has(A(skip)) && Has(L(skip)), "C3 账号 A 读后不建键、不消费旧全局键");
            UseAccount(PidB, "乙");
            v = TutorialPrefScope.GetIntWithGuestLegacyMigration(skip, 0, out mg, out uk);
            Check(v == 0 && uk == Bk(skip) && !mg && !Has(Bk(skip)), "C4 账号 B 同样不受旧全局跳过位影响", uk + " v=" + v);
            UseGuest();
            v = TutorialPrefScope.GetIntWithGuestLegacyMigration(skip, 0, out mg, out uk);
            Check(v == 1 && mg && uk == G(skip), "C5 ★ guest 首次读 ⇒ 迁入 guest 分档键并返回 1（migrated=true）", uk + " v=" + v + " mg=" + mg);
            Check(Has(G(skip)) && Get(G(skip)) == 1 && !Has(L(skip)), "C6 迁移一次性：guest 分档键=1、旧全局键已删");
            v = TutorialPrefScope.GetIntWithGuestLegacyMigration(skip, 0, out mg, out uk);
            Check(v == 1 && !mg && uk == G(skip), "C7 再读走 guest 分档键（migrated=false，不再迁）", uk + " v=" + v + " mg=" + mg);

            // 写路径①：SetSkippedForDebug(true) = PlayerBoot -wfskipftue 用的生产调试口
            MenuTutorialFlow.ResetInstanceForTest();
            DelKeys(G(skip), A(skip), Bk(skip), L(skip));
            UseGuest();
            MenuTutorialFlow.SetSkippedForDebug(true);
            Check(Has(G(skip)) && Get(G(skip)) == 1 && !Has(L(skip)) && !Has(A(skip)) && !Has(Bk(skip)), "C8 ★ guest 跳过（-wfskipftue 路径）⇒ 只写 WfProfile.guest.WfMenuTutorial.Skipped=1，不写旧全局键/其它档");

            // 写路径②：实例 SkipAll()（= 快捷键跳过整链；写同一把分档键；FinishAll 仍写随档 DemoData）
            //   保留上一步 guest 刚写的 G(skip)=1，直接验账号 A 读不到 guest 分档键、写入也不覆盖它。
            UseAccount(PidA, "甲");
            DelKeys(A(skip), Bk(skip), L(skip));
            DemoDataStore.ResetForTest();
            v = TutorialPrefScope.GetIntWithGuestLegacyMigration(skip, 0, out mg, out uk);
            Check(v == 0 && uk == A(skip) && !mg, "C9 ★ 账号 A 无键 ⇒ 未跳过（guest 分档键=1 不串到 A）", uk + " v=" + v + " guest=" + (Has(G(skip)) ? Get(G(skip)).ToString() : "<none>"));
            var go = new GameObject("B469_SkipAll_Test");
            try
            {
                var flow = go.AddComponent<MenuTutorialFlow>();
                flow.SkipAll();
                Check(Has(A(skip)) && Get(A(skip)) == 1, "C10 ★ 账号 A 调 SkipAll() ⇒ 写 A 分档键=1");
                Check(Has(G(skip)) && Get(G(skip)) == 1 && !Has(Bk(skip)) && !Has(L(skip)), "C11 SkipAll 只写 A 分档键：guest 自己的位仍=1 未被覆盖，B 分档键/旧全局键均未写");
                Check(DemoDataStore.TryGetTutorial(DoneLogicalKey(MenuTutorialStages.At(0)), out _), "C12 SkipAll 的 FinishAll 仍把完成位写进随档 DemoData（键=原逻辑键，未改形状）");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
                MenuTutorialFlow.ResetInstanceForTest();
                DemoDataStore.ResetForTest();
                DemoDataStore.ResetTutorial();
                DemoDataStore.ResetForTest();
            }

            // 重置清理边界
            UseAccount(PidA, "甲");
            SetLegacy(skip, 1);
            SetLegacy(MenuTutorialFlow.PrefStageLegacy, 1);
            SetLegacy(MenuTutorialFlow.PrefDoneLegacy, 1);
            MenuTutorialFlow.ResetProgress();
            Check(!Has(A(skip)), "C13 账号 A ResetProgress ⇒ 清 A 自己的分档跳过位");
            Check(Has(L(skip)) && Has(L(MenuTutorialFlow.PrefStageLegacy)) && Has(L(MenuTutorialFlow.PrefDoneLegacy)), "C14 ★ 账号 A 复位不碰设备级旧全局键（留给 guest 自己迁/清）");
            UseAccount(PidA, "甲"); MenuTutorialFlow.SetSkippedForDebug(true);
            UseGuest(); MenuTutorialFlow.SetSkippedForDebug(true);
            Check(Has(A(skip)) && Has(G(skip)) && Has(L(skip)), "C15 前置：A 分档=1 / guest 分档=1 / 旧全局=1 同时存在");
            MenuTutorialFlow.ResetProgress();
            Check(!Has(G(skip)) && !Has(L(skip)) && !Has(L(MenuTutorialFlow.PrefStageLegacy)) && !Has(L(MenuTutorialFlow.PrefDoneLegacy)), "C16 ★ guest ResetProgress ⇒ 清 guest 分档键 + 旧全局键（含 v1 死键），不会重置后又被迁回");
            Check(Has(A(skip)) && Get(A(skip)) == 1, "C17 guest 复位不碰账号 A 的分档键");
            v = TutorialPrefScope.GetIntWithGuestLegacyMigration(skip, 0, out mg, out uk);
            Check(v == 0 && !mg && !Has(G(skip)), "C18 guest 复位后读口 = 未跳过，且没有重新建键", uk + " v=" + v);
            DelKeys(G(skip), A(skip), Bk(skip), L(skip), L(MenuTutorialFlow.PrefStageLegacy), L(MenuTutorialFlow.PrefDoneLegacy));
        }

        // ============================================================ D. MenuTutorialFlow 完成位

        static void TestDoneIsolation()
        {
            Section("D. MenuTutorialFlow 完成位：DemoData 随档优先；旧 Prefs 兜底按活动档隔离");
            int n = MenuTutorialStages.Count;
            Check(n >= 2, "D0 前提：教程阶段表至少 2 条", n.ToString());
            if (n < 2) return;
            var d0 = MenuTutorialStages.At(0); var d1 = MenuTutorialStages.At(1);
            string k0 = DoneLogicalKey(d0), k1 = DoneLogicalKey(d1);
            Check(k0 != null && k1 != null && k0 != k1 && k0.StartsWith(MenuTutorialFlow.PrefDonePrefix, StringComparison.Ordinal), "D1 前提：阶段 0/1 逻辑键非空、不同、前缀=PrefDonePrefix", k0 + " / " + k1);

            Func<int, string> keyAt = delegate(int i) { return DoneLogicalKey(MenuTutorialStages.At(i)); };
            void ClearAllKeys()
            {
                for (int i = 0; i < n; i++)
                {
                    string k = keyAt(i); if (k == null) continue;
                    DelKeys(G(k), A(k), Bk(k), L(k));
                }
            }
            void ResetDemo()
            {
                DemoDataStore.ResetForTest();
                DemoDataStore.ResetTutorial();
                DemoDataStore.ResetForTest();
            }

            ClearAllKeys();
            UseGuest();
            ResetDemo();
            Check(!MenuTutorialFlow.IsStageCompleted(d0) && !MenuTutorialFlow.IsTutorialIndexCompleted(0), "D2 前提：DemoData 空 + 无键 ⇒ 阶段 0 未完成");

            // 旧全局完成位：账号不继承；guest 首次读迁一次（逐键）
            SetLegacy(k0, 1);
            UseAccount(PidA, "甲");
            Check(!MenuTutorialFlow.IsStageCompleted(d0) && !MenuTutorialFlow.IsTutorialIndexCompleted(0), "D3 ★ 账号 A 不继承旧全局 WfMenuTutorial.Done.<stage0>=1（DemoData 无记录）");
            Check(!Has(A(k0)) && Has(L(k0)), "D4 账号 A 读后不建分档键、不消费旧全局键");
            UseAccount(PidB, "乙");
            Check(!MenuTutorialFlow.IsStageCompleted(d0), "D5 账号 B 同样不继承旧全局完成位");
            UseGuest();
            Check(MenuTutorialFlow.IsStageCompleted(d0) && MenuTutorialFlow.IsTutorialIndexCompleted(0), "D6 ★ guest 首次读 ⇒ 旧全局完成位迁入 guest 分档键并判完成");
            Check(Has(G(k0)) && Get(G(k0)) == 1 && !Has(L(k0)), "D7 旧全局键已删、guest 分档键=1");
            Check(!MenuTutorialFlow.IsStageCompleted(d1) && !Has(G(k1)), "D8 同批另一阶段无旧值 ⇒ 仍未完成（逐键迁移、不串位）");

            // 随档 DemoData 优先（真实进度），显式 false 也优先；清空后才回落到本档旧 Prefs 兜底
            UseAccount(PidA, "甲");
            Check(!MenuTutorialFlow.IsStageCompleted(d0), "D9 账号 A 仍未完成（不继承 guest 分档键）");
            DemoDataStore.SetTutorial(k1, true);
            Check(MenuTutorialFlow.IsStageCompleted(d1) && MenuTutorialFlow.IsTutorialIndexCompleted(1), "D10 ★ 账号 A：随档 DemoData.tutorialsCompleted 记 true ⇒ 读口完成（无需 Prefs 键）");
            Check(!Has(A(k1)), "D11 完成位仍只写 DemoData，不额外写 PlayerPrefs");
            TutorialPrefScope.SetInt(k1, 1); PlayerPrefs.Save();     // A 分档旧兜底键=1
            DemoDataStore.SetTutorial(k1, false);                    // DemoData 显式 false
            Check(!MenuTutorialFlow.IsStageCompleted(d1), "D12 ★ DemoData 优先：显式 false 盖过 A 分档 Prefs=1");
            DemoDataStore.ResetTutorial();
            Check(MenuTutorialFlow.IsStageCompleted(d1) && Has(A(k1)), "D13 DemoData 清空后回落到 A 自己的分档兜底键=1");
            UseGuest();
            Check(!MenuTutorialFlow.IsStageCompleted(d1), "D14 guest 不继承账号 A 的兜底状态（DemoData 已空、guest 无键）");

            // All / FirstTwo 等谓词走同一读口
            UseAccount(PidA, "甲");
            ResetDemo();
            for (int i = 0; i < n; i++) { string k = keyAt(i); if (k != null) DemoDataStore.SetTutorial(k, true); }
            Check(MenuTutorialFlow.AllTutorialsCompleted() && MenuTutorialFlow.FirstTwoTutorialCompleted() && MenuTutorialFlow.IsTutorialIndexCompleted(n - 1), "D15 全阶段 DemoData=true ⇒ AllTutorialsCompleted / FirstTwoTutorialCompleted / IsTutorialIndexCompleted 仍成立");
            DemoDataStore.SetTutorial(k0, false);
            Check(!MenuTutorialFlow.AllTutorialsCompleted() && !MenuTutorialFlow.FirstTwoTutorialCompleted() && !MenuTutorialFlow.IsTutorialIndexCompleted(0), "D16 仅 stage0=false ⇒ All / FirstTwo / Index(0) 全为假（走同一读口）");
            ResetDemo();

            // Editor 旧宿主（产品档模式关 ⇒ 原逻辑键；经自检前缀仍不碰真实键）
            SaveRoot.ProductProfilesForTest = false;
            try
            {
                ClearAllKeys();
                ResetDemo();
                SetLegacy(k0, 1);
                Check(!TutorialPrefScope.IsProductScoped && MenuTutorialFlow.IsStageCompleted(d0), "D17 旧宿主（产品档模式关）仍读旧逻辑键=1 ⇒ 完成（既有 Editor 断言路径不变）");
                Check(!Has(G(k0)) && !Has(A(k0)), "D18 旧宿主读旧逻辑键、不建分档键");
            }
            finally { SaveRoot.ProductProfilesForTest = true; }

            // 重置清理边界：guest 清尚未迁移的旧全局完成位；账号复位不碰旧全局完成位
            ClearAllKeys();
            ResetDemo();
            UseGuest();
            SetLegacy(k1, 1);
            MenuTutorialFlow.ResetProgress();
            Check(!Has(L(k1)) && !Has(G(k1)) && !MenuTutorialFlow.IsStageCompleted(d1), "D19 ★ guest ResetProgress 亦清尚未迁移的旧全局完成位（重置后不会被旧值复活）");
            UseAccount(PidA, "甲");
            TutorialPrefScope.SetInt(k1, 1); PlayerPrefs.Save();
            SetLegacy(k1, 1);
            MenuTutorialFlow.ResetProgress();
            Check(!Has(A(k1)) && !MenuTutorialFlow.IsStageCompleted(d1), "D20 账号 A ResetProgress ⇒ 清 A 的完成位兜底键（DemoData 亦 Reset）");
            Check(Has(L(k1)), "D21 账号 A 复位不删旧全局完成位（设备级旧值仍留给 guest）");
            DelKeys(G(k0), A(k0), Bk(k0), L(k0), G(k1), A(k1), Bk(k1), L(k1));
            ResetDemo();
        }

        // ============================================================ F. 红字状态映射

        static void TestUiHintMapping()
        {
            Section("F. 账号页红字：UiConnectionHint 新状态映射（SettingsWindow.ApplyAccountConnectionHint 与探针 connectionHint 同源）");
            string oldState = AccountSessionController.CloudSessionState;
            try
            {
                UseGuest();
                AccountSessionController.CloudSessionState = "retry_wait";
                Check(AccountSessionController.UiConnectionHint == AccountGuestPolicy.HintOffline, "F1 游客任何会话状态 ⇒ 未连接服务器", AccountSessionController.UiConnectionHint);
                UseAccount(PidA, "甲");
                AccountSessionController.CloudSessionState = "online";
                Check(AccountSessionController.UiConnectionHint == AccountGuestPolicy.HintOnline && AccountGuestPolicy.ConnectionHint == AccountGuestPolicy.HintOnline, "F2 account/online ⇒ 已连接服务器（与两态旧常量一致）", AccountSessionController.UiConnectionHint);
                AccountSessionController.CloudSessionState = "restoring";
                Check(AccountSessionController.UiConnectionHint == AccountGuestPolicy.HintOnline, "F3 account/restoring ⇒ 已连接服务器", AccountSessionController.UiConnectionHint);
                AccountSessionController.CloudSessionState = "retry_wait";
                string h = AccountSessionController.UiConnectionHint;
                Check(h == "网络不稳定，正在重新连接…" && h != AccountGuestPolicy.ConnectionHint, "F4 ★ account/retry_wait ⇒「网络不稳定，正在重新连接…」（两态旧常量仍只会是「已连接服务器」）", h + " / policy=" + AccountGuestPolicy.ConnectionHint);
                AccountSessionController.CloudSessionState = "relogin_required";
                h = AccountSessionController.UiConnectionHint;
                Check(h == "登录已过期，请重新登录" && h != AccountGuestPolicy.ConnectionHint, "F5 ★ account/relogin_required ⇒「登录已过期，请重新登录」", h);
                AccountSessionController.CloudSessionState = "online";
                Check(AccountSessionController.UiConnectionHint == AccountGuestPolicy.HintOnline, "F6 恢复 online ⇒ 回到已连接服务器");
            }
            finally { AccountSessionController.CloudSessionState = oldState; }
        }

        // ============================================================ E. 诊断桥绑定重试常量契约

        static void TestAgentRetryContract()
        {
            Section("E. WfD4Agent 8770 绑定重试常量契约（仅诊断桥；真实线程行为由真 Player 受控重启验证）");
            Check(WfReplicaAgent.DefaultPort == 8770, "E1 默认端口仍为 8770（WF_D4_AGENT_PORT 可改的契约未动）", WfReplicaAgent.DefaultPort.ToString());
            Check(WfReplicaAgent.BindRetryIntervalMs >= 250 && WfReplicaAgent.BindRetryIntervalMs <= 500, "E2 重试间隔在 250–500 ms 档（r2 取 500）", WfReplicaAgent.BindRetryIntervalMs.ToString());
            Check(WfReplicaAgent.BindRetryWindowMs >= 45000 && WfReplicaAgent.BindRetryWindowMs <= 60000, "E3 重试窗口在 45–60 s 档（覆盖真 Player 实测 Unity 慢退出 >14 s；r2 取 60000）", WfReplicaAgent.BindRetryWindowMs.ToString());
            Check(WfReplicaAgent.BindRetryAttempts == WfReplicaAgent.BindRetryWindowMs / WfReplicaAgent.BindRetryIntervalMs && WfReplicaAgent.BindRetryAttempts == 120,
                  "E4 有限次数 = 窗口/间隔 = 120（500 ms × 120 = 60 s；成功即止；失败只在首次 + 最终各一行日志）", WfReplicaAgent.BindRetryAttempts.ToString());
        }

        // ============================================================ E1. spawn 之前先 StopForHandoff（源码顺序证明）

        static void TestAgentHandoffSourceOrder()
        {
            Section("E1. AccountRestart.TryRelaunch：StopForHandoff 必须先于 Process.Start(psi)（源码顺序证明；Editor 不起进程）");
            string path = Path.Combine(Application.dataPath, "CardPresentation", "Shell", "AccountRestart.cs");
            Check(File.Exists(path), "E5 前提：找得到 AccountRestart.cs 源码", path);
            if (!File.Exists(path)) return;
            string src = File.ReadAllText(path);
            int iStop = src.IndexOf("WfReplicaAgent.StopForHandoff()", StringComparison.Ordinal);
            int iStart = src.IndexOf("Process.Start(psi)", StringComparison.Ordinal);
            Check(iStop >= 0, "E6 ★ AccountRestart.TryRelaunch 含 `WfReplicaAgent.StopForHandoff()` 调用（仅诊断桥预 spawn 关闭）");
            Check(iStart >= 0, "E7 前提：找到唯一 spawn 点 `Process.Start(psi)`");
            Check(iStop >= 0 && iStart >= 0 && iStop < iStart,
                  "E8 ★ StopForHandoff() 位于 Process.Start(psi) 之前（先关监听/已接受连接并 _srv=null，再 spawn ⇒ 子进程无从继承 Winsock 句柄；60 s 重试仍保留兜底）",
                  "stop@" + iStop + " start@" + iStart);
        }

        // ============================================================ E2. StopForHandoff 行为（编辑态 AddComponent 真实托管实例 + 真实 loopback 临时端口；不触 8770）

        static void TestAgentHandoffBehavior()
        {
            Section("E2. WfReplicaAgent.StopForHandoff 行为：关闭监听 socket、置停止标志、同端口可立即重绑、幂等（编辑态组件实例，不跑 Player）");
            var fInst = typeof(WfReplicaAgent).GetField("_inst", BindingFlags.Static | BindingFlags.NonPublic);
            var fGate = typeof(WfReplicaAgent).GetField("_srvGate", BindingFlags.Instance | BindingFlags.NonPublic);
            var fClients = typeof(WfReplicaAgent).GetField("_clients", BindingFlags.Instance | BindingFlags.NonPublic);
            var fSrv = typeof(WfReplicaAgent).GetField("_srv", BindingFlags.Instance | BindingFlags.NonPublic);
            var fAccept = typeof(WfReplicaAgent).GetField("_accept", BindingFlags.Instance | BindingFlags.NonPublic);
            var fPort = typeof(WfReplicaAgent).GetField("_port", BindingFlags.Instance | BindingFlags.NonPublic);
            var fOn = typeof(WfReplicaAgent).GetField("_on", BindingFlags.Instance | BindingFlags.NonPublic);
            var fDead = typeof(WfReplicaAgent).GetField("_destroyed", BindingFlags.Instance | BindingFlags.NonPublic);
            Check(fInst != null && fGate != null && fClients != null && fSrv != null && fAccept != null && fPort != null && fOn != null && fDead != null,
                  "E9 前提：WfReplicaAgent 私有字段名仍匹配（_inst/_srvGate/_clients/_srv/_accept/_port/_on/_destroyed）—— 反射夹具，改了请同步本断言");
            if (fInst == null || fGate == null || fClients == null || fSrv == null || fAccept == null || fPort == null || fOn == null || fDead == null) return;
            object oldInst = fInst.GetValue(null);
            Check(oldInst == null, "E10 前提：Editor 批处理中 Agent 未自启（_inst=null；真实 Player 由 AfterSceneLoad 启动）");
            if (oldInst != null) return;
            Check(!WfReplicaAgent.StopForHandoff(), "E11 无 Agent 实例时 StopForHandoff() 安全 no-op（返回 false、不抛；WF_D4_AGENT=0/Editor 即此路径）");
            GameObject go = null; TcpListener listener = null; TcpListener probe = null;
            try
            {
                listener = new TcpListener(IPAddress.Loopback, 0);
                listener.Start();
                int port = ((IPEndPoint)listener.LocalEndpoint).Port;
                // 🔴 r4 实跑订正：原用 `FormatterServices.GetUninitializedObject` 造伪实例 —— 不走托管构造 ⇒ readonly 字段 `_srvGate`/`_clients` 为 null，
                //   Mono 下对 initonly 字段的 FieldInfo.SetValue 不生效 ⇒ StopListening 内 lock(null) 抛异常被 StopForHandoff catch ⇒ 返回 false（E12–E15 假红）。
                //   改为编辑态 `AddComponent<WfReplicaAgent>()`：托管构造跑字段初始化器（_srvGate/_clients 就绪），批处理编辑态不调 Awake（不会自动 bind 8770）。
                go = new GameObject("B469_AgentHandoff_Test");
                WfReplicaAgent agent = go.AddComponent<WfReplicaAgent>();
                object cur = fInst.GetValue(null);
                bool constructed = agent != null && cur == null
                                   && fGate.GetValue(agent) != null && fClients.GetValue(agent) != null
                                   && fSrv.GetValue(agent) == null && !(bool)fOn.GetValue(agent) && !(bool)fDead.GetValue(agent);
                Check(constructed, "E12 前提：编辑态 AddComponent 不触发 Awake（_inst 仍 null、未 bind 8770），且托管构造已初始化 _srvGate/_clients（真实实例字段可反射注入）",
                      cur == null ? "fields-not-initialized" : "_inst=" + cur.GetType().Name);
                if (!constructed) return;
                fInst.SetValue(null, agent);       // 仅登记静态实例引用（与 AutoBoot/AddComponent 的真实路径一致）
                fSrv.SetValue(agent, listener);    // 把真实临时 loopback 监听挂成 Agent 的监听（端口 = 0 分配，不碰 8770）
                fAccept.SetValue(agent, null);
                fPort.SetValue(agent, port);
                fOn.SetValue(agent, true);
                fDead.SetValue(agent, false);
                bool r1 = WfReplicaAgent.StopForHandoff();
                Check(r1, "E13 ★ StopForHandoff()（Agent 正在监听）⇒ 返回 true、不抛");
                Check(fSrv.GetValue(agent) == null, "E14 ★ 监听引用 _srv 已置 null（父不再持有/使用 Agent 监听）");
                Check(!(bool)fOn.GetValue(agent) && (bool)fDead.GetValue(agent), "E15 ★ _on=false / _destroyed=true（AcceptLoop 退出；后台重试线程不再起监听）");
                bool rebound = false;
                try { probe = new TcpListener(IPAddress.Loopback, port); probe.Start(); rebound = true; } catch (Exception) { rebound = false; }
                Check(rebound, "E16 ★ StopForHandoff 后同一端口可立即重新 bind（监听 socket 句柄已真正关闭，内核对端口的占用已释放）", "port=" + port);
                bool r2 = WfReplicaAgent.StopForHandoff();
                Check(!r2, "E17 幂等：第二次 StopForHandoff() 返回 false、不抛（OnApplicationQuit/OnDestroy 再调无副作用）");
            }
            catch (Exception e) { Check(false, "E18 行为夹具异常 " + e.GetType().Name, e.Message + "\n" + e.StackTrace); }
            finally
            {
                try { fInst.SetValue(null, null); } catch (Exception) { }
                try { if (go != null) UnityEngine.Object.DestroyImmediate(go); } catch (Exception) { }
                try { if (probe != null) probe.Stop(); } catch (Exception) { }
                try { if (listener != null) listener.Stop(); } catch (Exception) { }
            }
        }
    }
}
