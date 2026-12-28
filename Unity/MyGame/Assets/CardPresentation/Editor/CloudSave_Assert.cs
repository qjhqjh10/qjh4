// CloudSave_Assert.cs — 会话 462 · D4 账号云存档纯逻辑自检（不触网、不碰真实存档根/真实账号/生产令牌）
// 入口：CardPresentation.CloudSave_Assert.Run（Editor 批处理 -executeMethod）。只用临时目录 + 注入假传输 FakeSaved4Transport。
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace CardPresentation
{
    public static class CloudSave_Assert
    {
        static int _pass, _fail;
        static void Check(bool ok, string name, string detail = "")
        {
            if (ok) { _pass++; Debug.Log("[CloudSave_Assert] PASS " + name); }
            else { _fail++; Debug.LogError("[CloudSave_Assert] FAIL " + name + (string.IsNullOrEmpty(detail) ? "" : " :: " + detail)); }
        }

        sealed class FakeSaved4Transport : ICloudSaveTransport
        {
            public string Token;
            public int Rev;
            public string Hash = "";
            public string Core = "";
            public string Replay = "";
            public int Gets, Posts;
            public bool ForceUnauthorized;
            public FakeSaved4Transport(string token) { Token = token ?? ""; }
            public void DrainMainThread() { }
            public void Seed(string core, string replay, string hash, int rev) { Core = core ?? ""; Replay = replay ?? ""; Hash = hash ?? ""; Rev = rev; }
            public void OtherDevicePut(string core, string replay, string hash) { Core = core ?? ""; Replay = replay ?? ""; Hash = hash ?? ""; Rev++; }
            static string Esc(string s) { return (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\""); }
            public void Send(CloudSaveHttpRequest request, Action<CloudSaveHttpResponse> onMainThread)
            {
                var r = new CloudSaveHttpResponse();
                try
                {
                    if (request == null || string.IsNullOrEmpty(request.Url) || request.Url.IndexOf("/__saved4", StringComparison.Ordinal) < 0) { r.Status = 400; r.Body = "{\"ok\":false,\"code\":\"bad_url\"}"; }
                    else if (ForceUnauthorized || string.IsNullOrEmpty(request.Session) || request.Session != Token) { r.Status = 401; r.Body = "{\"ok\":false,\"code\":\"invalid_session\",\"error\":\"unit invalid\"}"; }
                    else if (request.Method == "GET")
                    {
                        Gets++;
                        if (Rev <= 0 || string.IsNullOrEmpty(Core)) r.Body = "{\"ok\":true,\"exists\":false,\"rev\":0,\"updatedAt\":0.0,\"hash\":\"\",\"baseRev\":0}";
                        else
                        {
                            string files = "\"d4save.core.v1.b64\":{\"b64\":\"" + Core + "\"}";
                            if (!string.IsNullOrEmpty(Replay)) files += ",\"d4save.replays.v1.b64\":{\"b64\":\"" + Replay + "\"}";
                            r.Body = "{\"ok\":true,\"exists\":true,\"rev\":" + Rev.ToString(CultureInfo.InvariantCulture) + ",\"baseRev\":" + Rev.ToString(CultureInfo.InvariantCulture)
                                + ",\"updatedAt\":100.0,\"hash\":\"" + Esc(Hash) + "\",\"size\":1,\"device\":\"d4-pc\",\"platform\":\"d4-windows\",\"files\":{" + files + "}}";
                        }
                        r.Status = 200;
                    }
                    else
                    {
                        Posts++;
                        LiveOpsJson body = LiveOpsJson.Parse(request.JsonBody ?? "{}");
                        long baseRev = -1; if (body == null || !body.TryGetLong("baseRev", out baseRev)) baseRev = -1;
                        LiveOpsJson files = body != null ? body.GetObject("files") : null;
                        LiveOpsJson cobj = files != null ? files.GetObject("d4save.core.v1.b64") : null;
                        string cb64 = null; if (cobj != null) cobj.TryGetString("b64", out cb64);
                        string rb64 = null; LiveOpsJson robj = files != null ? files.GetObject("d4save.replays.v1.b64") : null; if (robj != null) robj.TryGetString("b64", out rb64);
                        if (files == null || string.IsNullOrEmpty(cb64)) { r.Status = 400; r.Body = "{\"ok\":false,\"code\":\"bad_files\"}"; }
                        else if (baseRev != Rev) { r.Status = 409; r.Body = "{\"ok\":false,\"code\":\"base_rev_conflict\",\"conflict\":true,\"exists\":" + (Rev > 0 ? "true" : "false") + ",\"rev\":" + Rev + "}"; }
                        else
                        {
                            Rev++; Core = cb64; Replay = rb64 ?? ""; string h; body.TryGetString("hash", out h); Hash = h ?? "";
                            r.Status = 200; r.Body = "{\"ok\":true,\"exists\":true,\"rev\":" + Rev + ",\"baseRev\":" + Rev + ",\"updatedAt\":101.0,\"hash\":\"" + Esc(Hash) + "\"}";
                        }
                    }
                }
                catch (Exception e) { r.Status = 0; r.ErrorCode = "network"; r.Error = "fake:" + e.GetType().Name; }
                r.Error = r.Error ?? "";
                if (onMainThread != null) onMainThread(r);
            }
        }

        static void Write(string root, string rel, string text)
        {
            string p = Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(p));
            File.WriteAllText(p, text, new UTF8Encoding(false));
        }

        static string Read(string root, string rel) { return File.ReadAllText(Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar)), Encoding.UTF8); }

        static void SeedProfile(string dir, string label)
        {
            Write(dir, "WarpforgeProfile/profile.json", "{\"ver\":1,\"playerName\":\"tester-" + label + "\"}");
            Write(dir, "WarpforgeDecks.json", "{\"version\":1,\"decks\":[{\"Name\":\"deck-" + label + "\"}]}");
            Write(dir, "WarpforgeCardLevels.json", "{\"version\":1,\"levels\":[],\"label\":\"" + label + "\"}");
            Write(dir, "WarpforgeSave/_ours_CardProgress.json", "{\"_v\":1,\"owned\":[{\"id\":\"UM1\",\"n\":" + (label == "A" ? 2 : 5) + "}]}");
            Write(dir, "WarpforgeSave/_ours_Inventory.cards.json", "{\"_v\":1,\"rows\":[{\"id\":\"C1\",\"owned\":1}],\"label\":\"" + label + "\"}");
            Write(dir, "WarpforgeSave/DailyCounters.json", "{\"_v\":1,\"streakDays\":3}");
            Write(dir, "WarpforgeRanked/ranked.json", "{\"version\":1,\"points\":100}");
            Write(dir, "WarpforgeDaily/daily.json", "{\"version\":1,\"skullsCount\":0}");
            Write(dir, "WarpforgeBattleLog/battlelog.json", "{\"version\":1,\"matches\":[]}");
            Write(dir, "WarpforgeInventory/Shop.json", "{\"rows\":[]}");
            Write(dir, "WarpforgeSkirmishEvent/skirmish_event.json", "{\"version\":1}");
            // 以下全部必须被排除（敏感/设备/离线社交/瞬态/临时/回放不属核心）
            Write(dir, "WarpforgeSave/_ours_LocalPlayerData.json", "{\"_v\":1,\"loginName\":\"SECRET_LOGIN_SENTINEL\",\"loginPassword\":\"SECRET_PASSWORD_SENTINEL\",\"deviceId\":\"SECRET_DEVICE_SENTINEL\"}");
            Write(dir, "WarpforgeSave/_ours_LocalPlayerId.json", "{\"_v\":1,\"id\":\"SECRET_LOCALID_SENTINEL\"}");
            Write(dir, "WarpforgeSave/_ours_PracticeMatch.json", "{\"_v\":1,\"matchStarted\":true}");
            Write(dir, "WarpforgeSave/_ours_Reconcile.ActiveEvent.json", "{\"_v\":1}");
            Write(dir, "WarpforgeSave/_ours_AllianceState.json", "{\"_v\":1,\"secret\":\"SECRET_ALLIANCE_SENTINEL\"}");
            Write(dir, "WarpforgeSave/_ours_SocialChat.json", "{\"_v\":1,\"secret\":\"SECRET_CHAT_SENTINEL\"}");
            Write(dir, "WarpforgeSave/_ours_SocialLocalState.json", "{\"_v\":1}");
            Write(dir, "WarpforgeSave/FriendsData.json", "{\"_v\":1,\"friends\":[\"SECRET_FRIEND_SENTINEL\"]}");
            Write(dir, "WarpforgeSave/_ours_FeedbackSubmissions.json", "{\"_v\":1,\"secret\":\"SECRET_FEEDBACK_SENTINEL\"}");
            Write(dir, "WarpforgeSave/_ours_CardProgress.json.tmp", "{\"tmp\":\"SECRET_TMP_SENTINEL\"}");
            Write(dir, "WarpforgeSave/_ours_CardProgress.json.bak", "{\"bak\":\"SECRET_BAK_SENTINEL\"}");
            Write(dir, "WarpforgeNet.json", "{\"role\":1,\"password\":\"SECRET_LAN_SENTINEL\",\"port\":47777}");
            Write(dir, "WarpforgeDraft/run.json.tmp", "{\"tmp\":\"SECRET_DRAFT_TMP_SENTINEL\"}");
            Write(dir, "WarpforgeReplays/20261228_120000_我_vs_敌.json", "{\"version\":4,\"actions\":[],\"label\":\"" + label + "\"}");
        }

        static void RemoveDir(string d) { try { if (Directory.Exists(d)) Directory.Delete(d, true); } catch (Exception) { } }

        public static void Run()
        {
            _pass = 0; _fail = 0;
            string tmp = Path.Combine(Path.GetTempPath(), "wf_cloudsave_assert_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            string old = null;
            try
            {
                Directory.CreateDirectory(tmp);
                AccountCloudSave.ResetForTest();

                // ================= A. 纯 bundle：打包 / 解包 / 排除 / 确定性 / 坏包拒绝 =================
                string pidA = "OFFLINE1234567890";
                string profA = Path.Combine(tmp, "profiles", "acct-" + pidA);
                SeedProfile(profA, "A");
                D4BundleCapture cap = D4CloudBundle.CaptureCore(profA, pidA, 1700000000000);
                Check(cap.Ok && cap.FileCount > 0, "核心包可打包", cap.ErrorCode + " " + cap.ErrorDetail);
                string[] expectIn = { "WarpforgeProfile/profile.json", "WarpforgeDecks.json", "WarpforgeCardLevels.json", "WarpforgeSave/_ours_CardProgress.json", "WarpforgeSave/_ours_Inventory.cards.json", "WarpforgeSave/DailyCounters.json", "WarpforgeRanked/ranked.json", "WarpforgeDaily/daily.json", "WarpforgeBattleLog/battlelog.json", "WarpforgeInventory/Shop.json", "WarpforgeSkirmishEvent/skirmish_event.json" };
                int missing = 0; for (int i = 0; i < expectIn.Length; i++) if (!cap.IncludedPaths.Contains(expectIn[i])) missing++;
                Check(missing == 0, "核心白名单文件齐全（11 类）", "missing=" + missing + " count=" + cap.FileCount);
                string[] expectOut = { "WarpforgeSave/_ours_LocalPlayerData.json", "WarpforgeSave/_ours_LocalPlayerId.json", "WarpforgeSave/_ours_PracticeMatch.json", "WarpforgeSave/_ours_Reconcile.ActiveEvent.json", "WarpforgeSave/_ours_AllianceState.json", "WarpforgeSave/_ours_SocialChat.json", "WarpforgeSave/_ours_SocialLocalState.json", "WarpforgeSave/FriendsData.json", "WarpforgeSave/_ours_FeedbackSubmissions.json", "WarpforgeNet.json", "WarpforgeReplays/20261228_120000_我_vs_敌.json" };
                int leaked = 0; for (int i = 0; i < expectOut.Length; i++) if (cap.IncludedPaths.Contains(expectOut[i])) leaked++;
                Check(leaked == 0, "敏感/设备/离线社交/反馈/临时/回放未进核心包", "leaked=" + leaked);
                D4BundleCapture replays = D4CloudBundle.CaptureReplays(profA, pidA, 1700000000000, 200000);
                Check(replays.Ok && replays.FileCount == 1 && replays.IncludedPaths.Contains("WarpforgeReplays/20261228_120000_我_vs_敌.json"), "回放作为单独可选包（含中文文件名）");
                D4BundleVerifyResult v = D4CloudBundle.UnpackAndVerify(cap.Base64, D4CloudPolicy.BundleCore, pidA);
                Check(v.Ok && v.EntryCount == cap.FileCount && v.Files.Count == cap.FileCount, "解包校验往返通过", v.ErrorCode + " " + v.ErrorDetail);
                Check(v.Ok && string.Equals(v.Manifest.contentHash, cap.ContentHash, StringComparison.Ordinal), "manifest contentHash 一致");
                Check(v.Ok && Encoding.UTF8.GetString(v.Files["WarpforgeSave/_ours_CardProgress.json"]) == Read(profA, "WarpforgeSave/_ours_CardProgress.json"), "核心文件字节一致");
                bool noSentinel = true;
                if (v.Ok) foreach (string leakKey in new[] { "WarpforgeSave/_ours_LocalPlayerData.json", "WarpforgeNet.json", "WarpforgeReplays/20261228_120000_我_vs_敌.json" }) if (v.Files.ContainsKey(leakKey)) noSentinel = false;
                Check(noSentinel, "解包结果无被排除文件");
                D4BundleCapture cap2 = D4CloudBundle.CaptureCore(profA, pidA, 1700000099999);
                Check(cap2.Ok && cap2.ContentHash == cap.ContentHash, "同内容不同 savedAt → 内容 hash 仍确定一致");
                D4BundleVerifyResult vr = D4CloudBundle.UnpackAndVerify(replays.Base64, D4CloudPolicy.BundleReplays, pidA);
                Check(vr.Ok && vr.Files.ContainsKey("WarpforgeReplays/20261228_120000_我_vs_敌.json"), "回放包往返含中文名");
                Check(!D4CloudBundle.UnpackAndVerify(cap.Base64, D4CloudPolicy.BundleCore, "OFFLINE1234567891").Ok, "拒绝 pid 不符的云包（不信任云端 pid）");
                Check(!D4CloudBundle.UnpackAndVerify(cap.Base64, D4CloudPolicy.BundleReplays, pidA).Ok, "拒绝 bundle 类型不符");
                Check(!D4CloudBundle.UnpackAndVerify("not-base64!!", D4CloudPolicy.BundleCore, pidA).Ok, "拒绝坏 base64");
                Check(!D4CloudBundle.UnpackAndVerify(cap.Base64, D4CloudPolicy.BundleReplays, pidA).Ok, "回放验证不接受核心包");
                char[] chars = cap.Base64.ToCharArray(); int mid = chars.Length / 2 + 17; chars[mid] = chars[mid] == 'A' ? 'B' : 'A';
                Check(!D4CloudBundle.UnpackAndVerify(new string(chars), D4CloudPolicy.BundleCore, pidA).Ok, "被篡改的云包被拒（zip/哈希校验）");
                Check(!D4CloudPolicy.IsManagedCoreRelative("../WarpforgeDecks.json") && !D4CloudPolicy.IsManagedCoreRelative("WarpforgeSave/../x.json"), "拒绝路径穿越");
                Check(!D4CloudPolicy.IsManagedCoreRelative("WarpforgeAccount/identity.json") && !D4CloudPolicy.IsManagedCoreRelative("WarpforgeAccount/session.dat") && !D4CloudPolicy.IsManagedCoreRelative("WarpforgeAccount/cloud/OFFLINE1234567890/sync.json"), "身份/令牌/同步工作区永不进核心包");
                Check(!D4CloudPolicy.IsManagedCoreRelative("WarpforgeSave/_ours_LocalPlayerData.json") && !D4CloudPolicy.IsManagedCoreRelative("WarpforgeNet.json"), "敏感配置规则拒绝");
                Check(D4CloudPolicy.IsManagedCoreRelative("WarpforgeSave/_ours_Wallet.json") && D4CloudPolicy.IsManagedCoreRelative("WarpforgeSave/_ours_DeckDefaults.json") && D4CloudPolicy.IsManagedCoreRelative("WarpforgeInventory/cards.json"), "进度/默认卡组/背包动态名纳入");

                // ================= B. 状态机（注入假传输；全部在 tmp） =================
                string pid = pidA;
                var fake = new FakeSaved4Transport("unit-sess");
                AccountCloudSave.InstallForTest(fake, tmp, "http://unit.invalid/t/unit-sess", pid, "unit-sess");
                AccountCloudSave.Tick(0.016f);   // InitialSync：云端无档 + 本地有 → baseRev0 首传 rev1
                Check(fake.Rev == 1 && fake.Posts == 1, "首次对账：云无档本地有 → baseRev=0 上传 rev1", "rev=" + fake.Rev + " posts=" + fake.Posts + " state=" + AccountCloudSave.Status.State + " err=" + AccountCloudSave.Status.LastErrorCode);
                string markerPath = Path.Combine(tmp, "WarpforgeAccount", "cloud", pid, "sync.json");
                Check(File.Exists(markerPath), "上传成功写 marker（WarpforgeAccount/cloud/<pid>/sync.json）");
                Check(fake.Hash == cap.ContentHash, "首传 hash = 本地内容 contentHash");
                var v1 = D4CloudBundle.UnpackAndVerify(fake.Core, D4CloudPolicy.BundleCore, pid);
                Check(v1.Ok, "上传到假服务端的核心包可解包校验", v1.ErrorCode + " " + v1.ErrorDetail);
                Check(!v1.Ok || !v1.Files.ContainsKey("WarpforgeSave/_ours_LocalPlayerData.json"), "上传包内无本地设置/密码字段");
                Check(!v1.Ok || !v1.Files.ContainsKey("WarpforgeNet.json"), "上传包内无 LAN 密码配置");

                // 本地改 → 防抖 → 第二次上传 baseRev=1 → rev2
                Write(profA, "WarpforgeSave/_ours_CardProgress.json", "{\"_v\":1,\"owned\":[{\"id\":\"UM1\",\"n\":3}]}");
                AccountCloudSave.NotifyLocalWrite("test-card-progress");
                AccountCloudSave.AdvanceForTest(6000); AccountCloudSave.Tick(0.016f);
                Check(fake.Rev == 1, "静默期未过/未满间隔不提前上传（仍 rev1）", "rev=" + fake.Rev);
                AccountCloudSave.AdvanceForTest(3000); AccountCloudSave.Tick(0.016f);
                Check(fake.Rev == 2 && fake.Posts == 2, "本地写入后 3 s 静默/≥5 s 间隔上传 rev2", "rev=" + fake.Rev + " posts=" + fake.Posts + " state=" + AccountCloudSave.Status.State + " err=" + AccountCloudSave.Status.LastErrorCode);

                // 另一设备推进云端 rev3；本地也改 → PUT 得 409 → 对账 → 自动云优先 + 备份本地 + pending → 模拟重启应用
                string profAlt = Path.Combine(tmp, "altprofile");
                SeedProfile(profAlt, "B");
                D4BundleCapture alt = D4CloudBundle.CaptureCore(profAlt, pid, 1700000005555);
                Check(alt.Ok, "构造另一设备云档成功");
                Write(profA, "WarpforgeSave/_ours_CardProgress.json", "{\"_v\":1,\"owned\":[{\"id\":\"UM1\",\"n\":4}],\"localOnly\":\"CONFLICT_LOCAL_SENTINEL\"}");
                AccountCloudSave.NotifyLocalWrite("test-local-dirty");
                fake.OtherDevicePut(alt.Base64, null, alt.ContentHash);   // 假服务端 rev 3 = 另一设备内容
                AccountCloudSave.AdvanceForTest(6000); AccountCloudSave.Tick(0.016f);
                AccountCloudSave.AdvanceForTest(3000); AccountCloudSave.Tick(0.016f);
                Check(AccountCloudSave.Status.State == "reconciling" || AccountCloudSave.Status.State == "applying_pending_restart", "409 后不原地死循环：转对账", "state=" + AccountCloudSave.Status.State + " rev=" + fake.Rev);
                AccountCloudSave.AdvanceForTest(500); AccountCloudSave.Tick(0.016f);
                Check(AccountCloudSave.Status.State == "applying_pending_restart", "两边都改 → 自动云优先 → 待重启应用", "state=" + AccountCloudSave.Status.State + " err=" + AccountCloudSave.Status.LastErrorCode);
                string backups = Path.Combine(tmp, "WarpforgeAccount", "cloud", pid, "backups");
                Check(Directory.Exists(backups) && Directory.GetFiles(backups, "local_backup_conflict_*.zip").Length >= 1, "应用云端前已整份备份本地（local_backup_conflict_*.zip）");
                string pending = Path.Combine(tmp, "WarpforgeAccount", "cloud", pid, "pending_apply.json");
                Check(File.Exists(pending), "已写 pending_apply.json 供重启落地");
                Check(Read(profA, "WarpforgeSave/_ours_CardProgress.json").IndexOf("CONFLICT_LOCAL_SENTINEL", StringComparison.Ordinal) >= 0, "pending 落地前活动档未被旧进程改写（本地脏内容仍在）");
                bool applied = AccountCloudSave.ApplyPendingOnBoot(profA, pid);
                Check(applied, "模拟新进程启动：ApplyPendingOnBoot 成功");
                Check(Read(profA, "WarpforgeSave/_ours_CardProgress.json") == Read(profAlt, "WarpforgeSave/_ours_CardProgress.json"), "应用后核心进度 = 云端（另一设备）内容");
                Check(Read(profA, "WarpforgeSave/_ours_Inventory.cards.json") == Read(profAlt, "WarpforgeSave/_ours_Inventory.cards.json"), "应用后库存 = 云端内容");
                Check(File.Exists(Path.Combine(profA, "WarpforgeSave/_ours_LocalPlayerData.json")), "云覆盖不动设备级本地文件（LocalPlayerData 保留本机）");
                Check(!File.Exists(pending), "应用成功清理 pending_apply.json");
                Check(AccountCloudSave.Status.LastSyncedRev == 3 && AccountCloudSave.Status.LastSyncedHash == alt.ContentHash, "应用后 marker = 云端 rev3/hash");

                // 登出前限时冲刷：本地再改一笔 → FlushBeforeLogout 只上行 → rev4；回调 true
                Write(profA, "WarpforgeSave/_ours_CardProgress.json", "{\"_v\":1,\"owned\":[{\"id\":\"UM1\",\"n\":5}],\"beforeLogout\":true}");
                AccountCloudSave.NotifyLocalWrite("test-logout-dirty");
                bool cbSeen = false, cbVal = false;
                AccountCloudSave.FlushBeforeLogout(delegate(bool ok) { cbSeen = true; cbVal = ok; }, 3000);
                Check(cbSeen && cbVal, "FlushBeforeLogout 回调恰一次且成功", "seen=" + cbSeen + " ok=" + cbVal + " state=" + AccountCloudSave.Status.State);
                Check(fake.Rev == 4, "登出前冲刷上传 rev4", "rev=" + fake.Rev);

                // 401：保留账号身份/本地脏档，不自动登出、不丢档
                fake.ForceUnauthorized = true;
                Write(profA, "WarpforgeSave/_ours_CardProgress.json", "{\"_v\":1,\"owned\":[{\"id\":\"UM1\",\"n\":6}],\"authFailLocal\":true}");
                AccountCloudSave.NotifyLocalWrite("test-401");
                AccountCloudSave.AdvanceForTest(6000); AccountCloudSave.Tick(0.016f);
                AccountCloudSave.AdvanceForTest(3000); AccountCloudSave.Tick(0.016f);
                Check(AccountCloudSave.Status.State == "auth_blocked", "401 → auth_blocked 暂停重试", "state=" + AccountCloudSave.Status.State + " http=" + AccountCloudSave.Status.LastHttpStatus);
                Check(Read(profA, "WarpforgeSave/_ours_CardProgress.json").IndexOf("authFailLocal", StringComparison.Ordinal) >= 0, "401 后本地脏档保留");
                Check(AccountCloudSave.Status.LastSyncedRev == 4 && fake.Rev == 4, "401 不改 marker/不前进 revive");

                // 游客/无会话：零请求
                AccountCloudSave.ResetForTest();
                var fakeGuest = new FakeSaved4Transport("unit-sess");
                AccountCloudSave.InstallForTest(fakeGuest, tmp, "http://unit.invalid/t/unit-sess", pid, "unit-sess");
                AccountCloudSave.SetTestSessionForTest(pid, "", false, true);
                AccountCloudSave.Tick(0.016f); AccountCloudSave.AdvanceForTest(60000); AccountCloudSave.Tick(0.016f);
                bool gcb = false; AccountCloudSave.FlushBeforeLogout(delegate(bool ok) { gcb = ok; }, 1000);
                Check(fakeGuest.Gets == 0 && fakeGuest.Posts == 0, "游客/云游客会话：GET/POST 均 0 次", "gets=" + fakeGuest.Gets + " posts=" + fakeGuest.Posts);
                Check(!gcb, "游客 FlushBeforeLogout 不上传（回调 false=无需/未上传）");

                // ================= C. 登录前预取（PrepareLoginSwitch） =================
                string pidNew = "OFFLINE1234567891";
                var fakeNew = new FakeSaved4Transport("sess-new");
                AccountCloudSave.ResetForTest();
                AccountCloudSave.InstallForTest(fakeNew, tmp, "http://unit.invalid/t/sess-new", pidNew, "sess-new");
                AccountCloudSave.SetTestSessionForTest(pidNew, "sess-new", true, false);
                AccountCloudLoginPlan planNew = null;
                AccountCloudSave.PrepareLoginSwitch(new SocialCloudResult { Success = true, IsGuest = false, Pid = pidNew, Name = "newbie" }, delegate(AccountCloudLoginPlan p) { planNew = p; });
                string dirNew = Path.Combine(tmp, "profiles", "acct-" + pidNew);
                bool newEmpty = !Directory.Exists(dirNew) || Directory.GetFiles(dirNew, "*", SearchOption.AllDirectories).Length == 0;
                Check(planNew != null && planNew.CanSwitch && !planNew.CloudHadSave && !planNew.AppliedCloud, "新号云无档：放行切档（CanSwitch=true/无云档）", planNew == null ? "null" : planNew.ErrorCode);
                Check(newEmpty, "新号云无档：目标目录保持全新空（不种子、不复制 guest）");

                string pidSeed = "OFFLINE1234567892";
                string profAltSeed = Path.Combine(tmp, "altseed");
                Directory.CreateDirectory(profAltSeed);
                Write(profAltSeed, "WarpforgeSave/_ours_CardProgress.json", "{\"_v\":1,\"owned\":[{\"id\":\"UM1\",\"n\":9}]}");
                Write(profAltSeed, "WarpforgeDecks.json", "{\"version\":1,\"decks\":[{\"Name\":\"seeded\"}]}");
                D4BundleCapture seed = D4CloudBundle.CaptureCore(profAltSeed, pidSeed, 1700000011111);
                var fakeSeed = new FakeSaved4Transport("sess-seed");
                fakeSeed.Seed(seed.Base64, null, seed.ContentHash, 1);
                string tmpSeed = Path.Combine(tmp, "seedroot");
                Directory.CreateDirectory(tmpSeed);
                AccountCloudSave.ResetForTest();
                AccountCloudSave.InstallForTest(fakeSeed, tmpSeed, "http://unit.invalid/t/sess-seed", pidSeed, "sess-seed");
                AccountCloudSave.SetTestSessionForTest(pidSeed, "sess-seed", true, false);
                AccountCloudLoginPlan planSeed = null;
                AccountCloudSave.PrepareLoginSwitch(new SocialCloudResult { Success = true, IsGuest = false, Pid = pidSeed, Name = "seeduser" }, delegate(AccountCloudLoginPlan p) { planSeed = p; });
                string dirSeed = Path.Combine(tmpSeed, "profiles", "acct-" + pidSeed);
                Check(planSeed != null && planSeed.CanSwitch && planSeed.CloudHadSave && planSeed.AppliedCloud && planSeed.Rev == 1, "有云档新号：校验后落未激活目标目录，计划放行", planSeed == null ? "null" : (planSeed.ErrorCode + " applied=" + planSeed.AppliedCloud + " rev=" + planSeed.Rev));
                Check(File.Exists(Path.Combine(dirSeed, "WarpforgeSave/_ours_CardProgress.json")) && Read(dirSeed, "WarpforgeSave/_ours_CardProgress.json") == Read(profAltSeed, "WarpforgeSave/_ours_CardProgress.json"), "登录预取：目标 profile 得到云端进度");
                string markerSeed = Path.Combine(tmpSeed, "WarpforgeAccount", "cloud", pidSeed, "sync.json");
                Check(File.Exists(markerSeed) && File.ReadAllText(markerSeed, Encoding.UTF8).IndexOf("\"rev\":1", StringComparison.Ordinal) >= 0, "登录预取：写云同步 marker rev1（新进程首轮 no-op）");

                // 网络失败不切档：401/不可达 → CanSwitch=false
                AccountCloudSave.ResetForTest();
                var fakeBad = new FakeSaved4Transport("sess-bad"); fakeBad.ForceUnauthorized = true;
                string pidBad = "OFFLINE1234567893";
                string tmpBad = Path.Combine(tmp, "badroot"); Directory.CreateDirectory(tmpBad);
                AccountCloudSave.InstallForTest(fakeBad, tmpBad, "http://unit.invalid/t/sess-bad", pidBad, "sess-bad");
                AccountCloudSave.SetTestSessionForTest(pidBad, "sess-bad", true, false);
                AccountCloudLoginPlan planBad = null;
                AccountCloudSave.PrepareLoginSwitch(new SocialCloudResult { Success = true, IsGuest = false, Pid = pidBad, Name = "bad" }, delegate(AccountCloudLoginPlan p) { planBad = p; });
                string dirBad = Path.Combine(tmpBad, "profiles", "acct-" + pidBad);
                Check(planBad != null && !planBad.CanSwitch, "预取 401/失败：CanSwitch=false（不切档）", planBad == null ? "null" : planBad.ErrorCode);
                Check(!Directory.Exists(dirBad) || Directory.GetFiles(dirBad, "*", SearchOption.AllDirectories).Length == 0, "预取失败：未写入目标 profile");
                // 错误密钥（坏包/他人包）→ 不切档
                AccountCloudSave.ResetForTest();
                var fakeForeign = new FakeSaved4Transport("sess-f"); fakeForeign.Seed(seed.Base64, null, seed.ContentHash, 1);   // seed 的 manifest pid 是 pidSeed，不是 pidBad
                string pidForeign = "OFFLINE1234567894";
                AccountCloudSave.InstallForTest(fakeForeign, tmpBad, "http://unit.invalid/t/sess-f", pidForeign, "sess-f");
                AccountCloudSave.SetTestSessionForTest(pidForeign, "sess-f", true, false);
                AccountCloudLoginPlan planForeign = null;
                AccountCloudSave.PrepareLoginSwitch(new SocialCloudResult { Success = true, IsGuest = false, Pid = pidForeign, Name = "f" }, delegate(AccountCloudLoginPlan p) { planForeign = p; });
                Check(planForeign != null && !planForeign.CanSwitch && !Directory.Exists(Path.Combine(tmpBad, "profiles", "acct-" + pidForeign)), "他人/pid 不符云包：拒绝预取、不建目标档");
            }
            catch (Exception e)
            {
                _fail++;
                Debug.LogError("[CloudSave_Assert] EXCEPTION " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
            }
            finally
            {
                try { AccountCloudSave.ResetForTest(); } catch (Exception) { }
                RemoveDir(tmp);
            }
            Debug.Log("[CloudSave_Assert] 结果：通过 " + _pass + " / 失败 " + _fail);
        }
    }
}
