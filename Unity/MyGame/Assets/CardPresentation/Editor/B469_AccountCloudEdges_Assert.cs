// B469_AccountCloudEdges_Assert.cs — 会话469 · 账号 / 云存档鲁棒性边界自检（纯本地临时目录 + 注入假传输；不触网、不写真实存档根）
//
// 入口（Editor 批处理）：-executeMethod CardPresentation.B469_AccountCloudEdges_Assert.Run
// 覆盖（对应账本 SHELL-ACCT-001 / SHELL-CLOUD-001 的未验边界）：
//   A. DPAPI 令牌保管：密文损坏/篡改/被替换/超大/空 ⇒ 安全返回 null + 明确 TokenLoadStatus，不崩、不泄露明文；隔离损坏密文；重新登录可覆盖保存。
//   B. 账号名绑定本机显示名（DecideProfileNameBinding 纯函数 + BindProfileDisplayName 注入钩子）。
//   C. 账户页云会话状态提示（UiConnectionHint：online / retry_wait / relogin_required / guest）。
//   D. 删号拦截纯判定（SettingsDeleteAccountFlow.ShouldBlockSelfCloudDelete）。
//   E. 回放包大体积：超预算丢最旧而非整包失败；单局超大先剔除且不读入内存。
//   F. 云存档瞬态退避（GET/POST 503：20s→40s→80s）；登出前脏档冲刷：失败保留本地下次续传、挂住按预算收口。
//   G. 运行时云会话恢复：boot Refresh 401→relogin_required 且不再重试；boot 断网→退避后 Refresh 成功回 online 并轮换保管箱令牌；
//      运行中 401（运行时清会话、保管箱仍有旧令牌）→ 一次恢复尝试仍 401 → 清令牌需重登、零死循环；/__saved4 401 而运行时仍在线 → 强制 Refresh 轮换新令牌续用。
//   H. A→B 直换：BeginDirectAccountSwitch 释放旧运行时在线态（身份/本地档/保管箱不动）→ 登录 B；失败回滚还原 A 并轮换保管箱；
//      AcceptLogin 提交被拒时回滚旧账号保管箱令牌；提交成功身份/保管箱/档目录全部切到 B 且 A 文件原样。
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace CardPresentation
{
    public static class B469_AccountCloudEdges_Assert
    {
        static int _pass, _fail;
        const string Tag = "[B469_AcctCloud] ";

        static void Check(bool ok, string name, string detail = "")
        {
            if (ok) { _pass++; Debug.Log(Tag + "PASS " + name); }
            else { _fail++; Debug.LogError(Tag + "FAIL " + name + (string.IsNullOrEmpty(detail) ? "" : " :: " + detail)); }
        }

        static void Section(string s) { Debug.Log(Tag + "==== " + s + " ===="); }

        // ============================================================ 假传输：云存档 /__saved4

        sealed class FlakySaved4Transport : ICloudSaveTransport
        {
            public string Token;
            public int Rev;
            public string Hash = "", Core = "", Replay = "";
            public int Gets, Posts;
            public int FailGets503, FailPosts503;
            public bool HangPosts;
            /// <summary>会话469：模拟代理对 POST /__saved4 一律回 401（body 形状照真机代理：code:401,error:invalid_session）。</summary>
            public bool Force401Posts;
            Action<CloudSaveHttpResponse> _hungCb;
            public FlakySaved4Transport(string token) { Token = token ?? ""; }
            public void DrainMainThread() { }
            static string Esc(string s) { return (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\""); }

            public void Send(CloudSaveHttpRequest request, Action<CloudSaveHttpResponse> onMainThread)
            {
                var r = new CloudSaveHttpResponse();
                try
                {
                    if (request == null || string.IsNullOrEmpty(request.Url) || request.Url.IndexOf("/__saved4", StringComparison.Ordinal) < 0) { r.Status = 400; r.Body = "{\"ok\":false,\"code\":\"bad_url\"}"; }
                    else if (string.IsNullOrEmpty(request.Session) || request.Session != Token) { r.Status = 401; r.Body = "{\"ok\":false,\"code\":\"invalid_session\",\"error\":\"unit invalid\"}"; }
                    else if (request.Method == "GET")
                    {
                        Gets++;
                        if (FailGets503 > 0) { FailGets503--; r.Status = 503; r.Body = "{\"ok\":false,\"code\":\"storage_error\",\"error\":\"busy\"}"; }
                        else if (Rev <= 0 || string.IsNullOrEmpty(Core)) { r.Status = 200; r.Body = "{\"ok\":true,\"exists\":false,\"rev\":0,\"updatedAt\":0.0,\"hash\":\"\",\"baseRev\":0}"; }
                        else
                        {
                            string files = "\"d4save.core.v1.b64\":{\"b64\":\"" + Core + "\"}";
                            if (!string.IsNullOrEmpty(Replay)) files += ",\"d4save.replays.v1.b64\":{\"b64\":\"" + Replay + "\"}";
                            r.Status = 200;
                            r.Body = "{\"ok\":true,\"exists\":true,\"rev\":" + Rev.ToString(CultureInfo.InvariantCulture) + ",\"baseRev\":" + Rev.ToString(CultureInfo.InvariantCulture)
                                + ",\"updatedAt\":100.0,\"hash\":\"" + Esc(Hash) + "\",\"size\":1,\"device\":\"d4-pc\",\"platform\":\"d4-windows\",\"files\":{" + files + "}}";
                        }
                    }
                    else
                    {
                        Posts++;
                        if (Force401Posts)
                        {
                            r.Status = 401; r.Body = "{\"ok\":false,\"code\":401,\"error\":\"invalid_session\",\"err\":\"invalid_session\"}";
                        }
                        else if (HangPosts)
                        {
                            // 模拟「PUT 已发出、对端不回」：保存回调，由测试决定是否/何时放行（或永不放行直到重置）。
                            _hungCb = onMainThread;
                            return;
                        }
                        else if (FailPosts503 > 0)
                        {
                            FailPosts503--;
                            r.Status = 503; r.Body = "{\"ok\":false,\"code\":\"storage_error\",\"error\":\"busy\"}";
                        }
                        else
                        {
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
                }
                catch (Exception e) { r.Status = 0; r.ErrorCode = "network"; r.Error = "fake:" + e.GetType().Name; }
                r.Error = r.Error ?? "";
                if (onMainThread != null) onMainThread(r);
            }
        }

        // ============================================================ 假传输：/__social（同步回调；仅注入自检）

        sealed class FakeSocialTransport : ISocialCloudTransport
        {
            public Func<string, string, int, SocialCloudHttpResponse> Handler;
            public int Calls;
            /// <summary>true = 响应先入队不回调，由测试 ReleaseHeldNext() 在主线程放行（模拟异步 Refresh 在途，验证并发 401 去重）。</summary>
            public bool Manual;
            public int HeldCount { get { return _held.Count; } }
            readonly Queue<Action> _held = new Queue<Action>();
            public bool ReleaseHeldNext() { if (_held.Count == 0) return false; Action a = _held.Dequeue(); a(); return true; }
            public readonly List<string> Log = new List<string>();   // 只记 op + 令牌短指纹（不写原文/不落盘；测试内可见）
            public void DrainMainThread() { }
            public void Post(SocialCloudHttpRequest request, Action<SocialCloudHttpResponse> onMainThread)
            {
                Calls++;
                string op = "";
                try
                {
                    string url = request != null ? (request.Url ?? "") : "";
                    int k = url.IndexOf("op=", StringComparison.Ordinal);
                    if (k >= 0) op = url.Substring(k + 3);
                }
                catch (Exception) { }
                string sess = request != null ? (request.Session ?? "") : "";
                Log.Add(op + "|" + (sess.Length > 0 ? D4CloudBundle.Sha256Hex(Encoding.UTF8.GetBytes(sess)).Substring(0, 6) : "-"));
                SocialCloudHttpResponse resp;
                try { resp = Handler != null ? Handler(op, sess, Calls) : Ok("{\"ok\":true}"); }
                catch (Exception e) { resp = new SocialCloudHttpResponse { Status = 0, ErrorCode = "network", Error = "fake:" + e.GetType().Name }; }
                if (resp == null) resp = Ok("{\"ok\":true}");
                if (onMainThread == null) return;
                if (Manual) { SocialCloudHttpResponse captured = resp; Action<SocialCloudHttpResponse> cb = onMainThread; _held.Enqueue(delegate { cb(captured); }); return; }
                onMainThread(resp);
            }
            public static SocialCloudHttpResponse Ok(string body) { return new SocialCloudHttpResponse { Status = 200, Body = body ?? "{\"ok\":true}", ErrorCode = "", Error = "" }; }
            public static SocialCloudHttpResponse Json(int status, string body) { return new SocialCloudHttpResponse { Status = status, Body = body ?? "", ErrorCode = "", Error = "" }; }
            public static SocialCloudHttpResponse Net() { return new SocialCloudHttpResponse { Status = 0, Body = "", ErrorCode = "network", Error = "network:web:ConnectFailure" }; }
            public static string AuthOk(string pid, string name, string sess) { return "{\"ok\":true,\"pid\":\"" + pid + "\",\"name\":\"" + name + "\",\"state\":\"active\",\"guest\":false,\"sess\":\"" + sess + "\",\"expiresAt\":\"2027-01-01T00:00:00.000Z\"}"; }
            public static string Unauthorized(string code) { return "{\"ok\":false,\"code\":\"" + code + "\",\"error\":\"unit " + code + "\"}"; }
        }

        static SocialCloudConfig CfgForTest()
        {
            return new SocialCloudConfig { FlagOn = true, Enabled = true, BaseUrl = "http://unit.invalid/t/unit-session", ConfigError = "", TimeoutMs = 8000, HeartbeatMs = 10000, DevOverride = "unit-dev" };
        }

        static string Fp16(string token) { return D4CloudBundle.Sha256Hex(Encoding.UTF8.GetBytes(token)).Substring(0, 16); }

        static void WriteFile(string root, string rel, string text)
        {
            string p = Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(p));
            File.WriteAllText(p, text ?? "", new UTF8Encoding(false));
        }
        static string ReadFile(string root, string rel) { return File.ReadAllText(Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar)), Encoding.UTF8); }
        static void RemoveDir(string d) { try { if (Directory.Exists(d)) Directory.Delete(d, true); } catch (Exception) { } }

        // ============================================================ 入口

        public static void Run()
        {
            _pass = 0; _fail = 0;
            string tmp = Path.Combine(Path.GetTempPath(), "wf_b469_acctcloud_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            string oldRoot = AccountIdentityStore.RootOverrideForTest;
            bool oldForce = SaveRoot.ProductProfilesForTest;
            bool oldDisabled = AccountRestart.DisabledForTests;
            try
            {
                Directory.CreateDirectory(tmp);
                AccountRestart.DisabledForTests = true;
                TestTokenVault(tmp);
                TestProfileNameAndHints(tmp);
                TestReplayBudget(tmp);
                TestCloudBackoffAndLogoutFlush(tmp);
                TestSessionRecovery(tmp);
                TestCorruptTokenBootDisplayName(tmp);
                TestTransport401Recovery(tmp);
                TestDirectSwitchAndRollback(tmp);
            }
            catch (Exception e)
            {
                _fail++;
                Debug.LogError(Tag + "EXCEPTION " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
            }
            finally
            {
                try { AccountSessionController.ResetForTest(); } catch (Exception) { }
                try { AccountCloudSave.ResetForTest(); } catch (Exception) { }
                try { SocialCloudRuntime.ResetForTest(); } catch (Exception) { }
                try { SocialCloudTokenStore.ClearForTest(); } catch (Exception) { }
                AccountRestart.DisabledForTests = oldDisabled;
                SaveRoot.ProductProfilesForTest = oldForce;
                AccountIdentityStore.RootOverrideForTest = oldRoot;
                try { SaveRoot.ResetProfileBindingForTest(); } catch (Exception) { }
                try { AccountIdentityStore.ResetCacheForTest(); } catch (Exception) { }
                RemoveDir(tmp);
            }
            Debug.Log(Tag + "结果：通过 " + _pass + " / 失败 " + _fail);
        }

        // ============================================================ A. DPAPI 令牌保管边界

        static void TestTokenVault(string tmp)
        {
            Section("A. DPAPI 令牌保管：缺失/篡改/被替换/超大/空/重新登录");
            string root = Path.Combine(tmp, "dpapi");
            Directory.CreateDirectory(root);
            AccountSessionController.ResetForTest();
            AccountIdentityStore.RootOverrideForTest = root;
            string pidA = "OFFLINE4690000001", pidB = "OFFLINE4690000002";
            TokenLoadStatus st;
            Check(SocialCloudTokenStore.LoadDetailed(pidA, out st) == null && st == TokenLoadStatus.Missing, "A1 无令牌文件 ⇒ null + Missing（不崩）", st.ToString());

            string tokenPlain = "SECRET-TOKEN-PLAINTEXT-469-A";
            bool saved = SocialCloudTokenStore.Save(pidA, tokenPlain, "甲账号显示名", "");
            if (!saved)
            {
                Check(false, "A2 DPAPI 加密落盘（Windows 当前用户）", "Save 返回 false；非 Windows 环境应显式标 Unsupported");
            }
            else
            {
                string file = SocialCloudTokenStore.FilePath;
                string raw = File.ReadAllText(file, Encoding.UTF8);
                Check(File.Exists(file) && raw.Length > 0, "A2 DPAPI 密文落盘 session.dat");
                Check(raw.IndexOf(tokenPlain, StringComparison.Ordinal) < 0 && raw.IndexOf("甲账号显示名", StringComparison.Ordinal) < 0 && raw.IndexOf(pidA, StringComparison.Ordinal) < 0,
                      "A3 落盘内容不含明文令牌/账号名/pid（仅密文 base64）");
                SocialCloudTokenSnapshot snap = SocialCloudTokenStore.LoadDetailed(pidA, out st);
                Check(snap != null && st == TokenLoadStatus.Ok && snap.token == tokenPlain && snap.pid == pidA && snap.name == "甲账号显示名", "A4 同用户同 pid 可解密读回", st.ToString());

                // 篡改密文：翻转一个字节再 base64 写回
                byte[] cipher = Convert.FromBase64String(raw.Trim());
                cipher[cipher.Length / 2] ^= 0x5A;
                File.WriteAllText(file, Convert.ToBase64String(cipher), new UTF8Encoding(false));
                snap = SocialCloudTokenStore.LoadDetailed(pidA, out st);
                Check(snap == null && st == TokenLoadStatus.DecryptFailed, "A5 密文被篡改 ⇒ null + DecryptFailed（不崩、不返回半份快照）", st.ToString());
                Check(SocialCloudTokenStore.Load(pidA) == null, "A6 Load 兼容口同样安全返回 null");

                string corruptText = File.ReadAllText(file, Encoding.UTF8);
                Check(corruptText.IndexOf(tokenPlain, StringComparison.Ordinal) < 0, "A7 篡改后的文件仍无明文令牌");
                string q = SocialCloudTokenStore.QuarantineCorrupt();
                Check(!string.IsNullOrEmpty(q) && q.StartsWith(SocialCloudTokenStore.CorruptPrefix, StringComparison.Ordinal) && !File.Exists(file) && File.Exists(Path.Combine(Path.GetDirectoryName(file), q)),
                      "A8 损坏密文改名隔离（不沿用、不删本地账号档）", q);
                snap = SocialCloudTokenStore.LoadDetailed(pidA, out st);
                Check(snap == null && st == TokenLoadStatus.Missing, "A9 隔离后不再重复撞坏文件（Missing）", st.ToString());

                bool savedNew = SocialCloudTokenStore.Save(pidA, "SECRET-TOKEN-NEW-469", "甲账号显示名", "");
                snap = SocialCloudTokenStore.LoadDetailed(pidA, out st);
                Check(savedNew && snap != null && st == TokenLoadStatus.Ok && snap.token == "SECRET-TOKEN-NEW-469", "A10 重新登录可覆盖保存新令牌并读回", st.ToString());

                // 被替换成另一账号的密文（同 Windows 用户可解，但 pid 不符）
                bool savedB = SocialCloudTokenStore.Save(pidB, "SECRET-TOKEN-PLAINTEXT-469-B", "乙账号", "");
                snap = SocialCloudTokenStore.LoadDetailed(pidA, out st);
                Check(savedB && snap == null && st == TokenLoadStatus.PidMismatch, "A11 密文被替换为另一账号 ⇒ PidMismatch 拒绝恢复", st.ToString());
                snap = SocialCloudTokenStore.LoadDetailed(pidB, out st);
                Check(snap != null && st == TokenLoadStatus.Ok && snap.token == "SECRET-TOKEN-PLAINTEXT-469-B", "A12 被替换对象自己的 pid 可读（证明是 pid 校验拦住）", st.ToString());

                File.WriteAllText(file, "!!!not-base64@@@", new UTF8Encoding(false));
                snap = SocialCloudTokenStore.LoadDetailed(pidA, out st);
                Check(snap == null && st == TokenLoadStatus.CorruptEncoding, "A13 非 base64 垃圾内容 ⇒ CorruptEncoding", st.ToString());

                File.WriteAllText(file, new string('A', SocialCloudTokenStore.MaxTokenFileBytes + 8), new UTF8Encoding(false));
                snap = SocialCloudTokenStore.LoadDetailed(pidA, out st);
                Check(snap == null && st == TokenLoadStatus.TooLarge, "A14 超大文件 ⇒ TooLarge（不送 DPAPI）", st.ToString());

                File.WriteAllText(file, "", new UTF8Encoding(false));
                snap = SocialCloudTokenStore.LoadDetailed(pidA, out st);
                Check(snap == null && st != TokenLoadStatus.Ok, "A15 空文件 ⇒ 安全拒绝", st.ToString());

                File.WriteAllText(file, "garbage-corrupt-copy", new UTF8Encoding(false));
                string q2 = SocialCloudTokenStore.QuarantineCorrupt();
                Check(!string.IsNullOrEmpty(q2) && Directory.GetFiles(Path.GetDirectoryName(file), SocialCloudTokenStore.CorruptPrefix + "*").Length >= 1, "A16 隔离副本存在");
                SocialCloudTokenStore.Delete();
                Check(!File.Exists(file) && Directory.GetFiles(Path.GetDirectoryName(file), SocialCloudTokenStore.CorruptPrefix + "*").Length == 0, "A17 Delete 连同隔离的旧密文副本一并清理");
            }
            AccountIdentityStore.RootOverrideForTest = null;
            AccountSessionController.ResetForTest();
        }

        // ============================================================ B/C/D. 显示名绑定 / 会话提示 / 删号拦截

        static void TestProfileNameAndHints(string tmp)
        {
            Section("B/C/D. 账号名绑定显示名 · 账户页会话提示 · 删号拦截纯判定");
            string root = Path.Combine(tmp, "namehint");
            Directory.CreateDirectory(root);
            AccountSessionController.ResetForTest();
            Check(AccountSessionController.DecideProfileNameBinding("玩家123", "玩家123", "甲账号", null) == "甲账号", "B1 本机仍是默认占位名 ⇒ 绑定账号名");
            Check(AccountSessionController.DecideProfileNameBinding("", "玩家123", "甲账号", null) == "甲账号", "B2 本机名为空 ⇒ 绑定账号名");
            Check(AccountSessionController.DecideProfileNameBinding("甲账号", "玩家123", "甲账号", "甲账号") == null, "B3 已是账号名 ⇒ 不重复写");
            Check(AccountSessionController.DecideProfileNameBinding("我自己起的名字", "玩家123", "甲账号", null) == null, "B4 玩家自起的本地名 ⇒ 不覆盖");
            Check(AccountSessionController.DecideProfileNameBinding("甲旧名", "玩家123", "甲新名", "甲旧名") == "甲新名", "B5 跟随的账号旧名 ⇒ 服务端改名后跟随新名");
            Check(AccountSessionController.DecideProfileNameBinding("玩家123", "玩家123", "", null) == null, "B6 账号名为空 ⇒ 不改");

            // 实际写入路径：仅在真实 Player；自检用钩子拦截，不碰真实档案静态态。
            AccountSessionController.ProfileNameApplierForTest = delegate(string cur, string pick) { Debug.Log(Tag + "ProfileName hook cur=" + cur + " pick=" + pick); };
            AccountSessionController.LastProfileNameBound = "";
            string defaultName = ProfileData.DefaultPlayerName;
            if (string.Equals(ProfileData.PlayerName, defaultName, StringComparison.Ordinal))
            {
                AccountSessionController.BindProfileDisplayName("甲账号", null);
                Check(AccountSessionController.LastProfileNameBound == "甲账号", "B7 绑定入口：默认占位名 → 写入账号名（经钩子）", AccountSessionController.LastProfileNameBound);
            }
            else
            {
                Debug.Log(Tag + "SKIP B7 当前 ProfileData.PlayerName 非默认占位（不在此改真实档案）: 长度=" + (ProfileData.PlayerName ?? "").Length);
            }
            AccountSessionController.ProfileNameApplierForTest = null;

            // C. 账户页提示（需产品身份=已登录账号）
            AccountIdentityStore.RootOverrideForTest = root;
            bool oldForce = SaveRoot.ProductProfilesForTest;
            SaveRoot.ProductProfilesForTest = true;
            SaveRoot.ResetProfileBindingForTest();
            AccountIdentityStore.ResetCacheForTest();
            Check(AccountGuestPolicy.HintOffline == "未连接服务器" && AccountGuestPolicy.HintOnline == "已连接服务器", "C0 既定两态短句未改");
            AccountSessionController.CloudSessionState = "online";
            Check(AccountSessionController.UiConnectionHint == "未连接服务器", "C1 游客态：始终「未连接服务器」", AccountSessionController.UiConnectionHint);
            string pid = "OFFLINE4690000011";
            Check(AccountIdentityStore.WriteForTest(root, true, pid, "甲账号"), "C2 写账号身份夹具");
            AccountSessionController.CloudSessionState = "online";
            Check(AccountSessionController.UiConnectionHint == "已连接服务器", "C3 账号态 + 会话在线：原样「已连接服务器」", AccountSessionController.UiConnectionHint);
            AccountSessionController.CloudSessionState = "restoring";
            Check(AccountSessionController.UiConnectionHint == "已连接服务器", "C4 启动校验中：维持既定短句", AccountSessionController.UiConnectionHint);
            AccountSessionController.CloudSessionState = "retry_wait";
            Check(AccountSessionController.UiConnectionHint.IndexOf("重新连接", StringComparison.Ordinal) >= 0, "C5 瞬态重连中：明确红字状态", AccountSessionController.UiConnectionHint);
            AccountSessionController.CloudSessionState = "relogin_required";
            Check(AccountSessionController.UiConnectionHint.IndexOf("重新登录", StringComparison.Ordinal) >= 0, "C6 令牌失效：明确引导重新登录", AccountSessionController.UiConnectionHint);
            Check(AccountSessionController.RecoveryDelayMs(0) == 2000 && AccountSessionController.RecoveryDelayMs(1) == 4000 && AccountSessionController.RecoveryDelayMs(5) == 60000 && AccountSessionController.RecoveryDelayMs(9) == 60000, "C7 重连退避 2/4/…/60 s 封顶");
            SaveRoot.ProductProfilesForTest = oldForce;
            SaveRoot.ResetProfileBindingForTest();
            AccountSessionController.ResetForTest();
            AccountIdentityStore.RootOverrideForTest = null;

            // D. 删号拦截纯判定
            Check(SettingsDeleteAccountFlow.ShouldBlockSelfCloudDelete(true, true, true), "D1 产品两档 + 自有云启用 + 已登录 ⇒ 走自有云拦截提示");
            Check(!SettingsDeleteAccountFlow.ShouldBlockSelfCloudDelete(true, true, false), "D2 游客不被误拦（走原离线失败提示）");
            Check(!SettingsDeleteAccountFlow.ShouldBlockSelfCloudDelete(true, false, true), "D3 自有云显式关闭 ⇒ 原离线路径");
            Check(!SettingsDeleteAccountFlow.ShouldBlockSelfCloudDelete(false, true, true), "D4 Editor 旧宿主 ⇒ 不介入原行为");
            Check(!string.IsNullOrEmpty(SettingsDeleteAccountFlow.SelfCloudDeleteBlockedMessage) && SettingsDeleteAccountFlow.SelfCloudDeleteBlockedMessage.IndexOf("未", StringComparison.Ordinal) >= 0, "D5 拦截文案明确「账号未删除/本地档未动」");
            Check(SettingsDeleteAccountFlow.TermConfirmText == "MainMenu/Notification/DeleteAccountConfirm" && SettingsDeleteAccountFlow.TermConfirmButton == "MainMenu/Settings/ButtonLabel/DeleteAccount" && SettingsDeleteAccountFlow.TermCancelButton == "MainMenu/Settings/ButtonLabel/Back", "D6 原版确认/取消词条键未改");
        }

        // ============================================================ E. 回放包大体积

        static void TestReplayBudget(string tmp)
        {
            Section("E. 回放包大体积：预算丢最旧 / 单局超大先剔除不读入");
            string prof = Path.Combine(tmp, "replayprof");
            string repDir = Path.Combine(prof, "WarpforgeReplays");
            Directory.CreateDirectory(repDir);
            string pid = "OFFLINE4690000021";
            var rnd = new System.Random(469);
            var names = new List<string>();
            for (int i = 0; i < 6; i++)
            {
                string nm = "2026122" + i + "_120000_我_vs_敌_" + i + ".json";
                names.Add(nm);
                byte[] raw = new byte[300000];
                rnd.NextBytes(raw);
                File.WriteAllText(Path.Combine(repDir, nm), "{\"blob\":\"" + Convert.ToBase64String(raw) + "\"}", new UTF8Encoding(false));
            }
            string oldest = names[0], newest = names[5];
            const int budget = 1900000;
            D4BundleCapture cap = D4CloudBundle.CaptureReplays(prof, pid, 1700000000000L, budget);
            string det = "ok=" + cap.Ok + " err=" + cap.ErrorCode + " files=" + cap.FileCount + " wire=" + (cap.Base64 != null ? cap.Base64.Length : 0);
            Check(cap.Ok && cap.FileCount >= 1 && cap.FileCount < 6, "E1 最新若干局合计超 1.4MB 压缩顶 ⇒ 丢最旧直到放得下（旧码整包失败不上传）", det);
            Check(cap.Ok && cap.IncludedPaths.Contains("WarpforgeReplays/" + newest), "E2 最新一局必在回放包内", det);
            Check(cap.Ok && !cap.IncludedPaths.Contains("WarpforgeReplays/" + oldest), "E3 最旧一局被预算挤掉（核心包不受影响）", det);
            Check(cap.Ok && cap.Base64.Length <= budget && cap.Base64.Length <= D4CloudPolicy.MaxWireChars, "E4 回放包 base64 ≤ 剩余预算/线上限", det);
            D4BundleVerifyResult vr = cap.Ok ? D4CloudBundle.UnpackAndVerify(cap.Base64, D4CloudPolicy.BundleReplays, pid) : null;
            Check(vr != null && vr.Ok && vr.EntryCount == cap.FileCount, "E5 预算裁剪后的回放包仍可解包校验", vr == null ? "null" : (vr.ErrorCode + " " + vr.ErrorDetail));

            // 单局超大：稀疏文件 70 MB（> MaxBundleRawBytes 64 MB）⇒ 不读入、不拖累较旧回放
            string huge = "20261226_120000_我_vs_敌_huge.json";
            string hugePath = Path.Combine(repDir, huge);
            using (var fs = new FileStream(hugePath, FileMode.Create, FileAccess.Write)) { fs.SetLength(70L * 1024 * 1024); }
            D4BundleCapture cap2 = D4CloudBundle.CaptureReplays(prof, pid, 1700000000000L, budget);
            string det2 = "ok=" + cap2.Ok + " err=" + cap2.ErrorCode + " files=" + cap2.FileCount;
            Check(cap2.Ok && cap2.FileCount >= 1, "E6 单局 70MB 超大回放被剔除，其余回放照常按预算打包", det2);
            Check(cap2.Ok && !cap2.IncludedPaths.Contains("WarpforgeReplays/" + huge) && cap2.IncludedPaths.Contains("WarpforgeReplays/" + newest), "E7 超大单局不进包、较新正常回放仍保留", det2);
            Check(D4CloudPolicy.MaxBundleRawBytes == 64L * 1024 * 1024, "E8 原始字节硬顶常量 = 64 MB（读文件前按 FileInfo.Length 判定）");
            try { File.Delete(hugePath); } catch (Exception) { }
        }

        // ============================================================ F. 云存档退避 + 登出前限时冲刷

        static void TestCloudBackoffAndLogoutFlush(string tmp)
        {
            Section("F. 云存档：瞬态 503 指数退避 · 登出前脏档冲刷失败保留/下次续传/挂住按预算收口");
            string root = Path.Combine(tmp, "cloudbackoff");
            string pid = "OFFLINE4690000031";
            string prof = Path.Combine(root, "profiles", "acct-" + pid);
            Directory.CreateDirectory(prof);
            WriteFile(prof, "WarpforgeDecks.json", "{\"version\":1,\"decks\":[{\"Name\":\"v1\"}]}");
            WriteFile(prof, "WarpforgeSave/_ours_CardProgress.json", "{\"_v\":1,\"n\":1}");
            AccountCloudSave.ResetForTest();
            var fake = new FlakySaved4Transport("unit-sess-469");
            AccountCloudSave.InstallForTest(fake, root, "http://unit.invalid/t/unit-sess-469", pid, "unit-sess-469");
            AccountCloudSave.Tick(0.016f);
            Check(fake.Rev == 1 && fake.Posts == 1 && AccountCloudSave.Status.State == "clean", "F1 基线：首传 rev1 成功", "rev=" + fake.Rev + " posts=" + fake.Posts + " state=" + AccountCloudSave.Status.State + " err=" + AccountCloudSave.Status.LastErrorCode);

            // ---- GET 503 退避：20 s → 40 s → 80 s ----
            fake.FailGets503 = 5;
            int gets0 = fake.Gets;
            AccountCloudSave.AdvanceForTest(AccountCloudSave.PeriodicPullMs);
            AccountCloudSave.Tick(0.016f);
            Check(fake.Gets == gets0 + 1 && AccountCloudSave.Status.State == "backoff" && AccountCloudSave.Status.LastHttpStatus == 503, "F2 周期 GET 503 ⇒ backoff（记录错误，不清本地）", "gets=" + fake.Gets + " state=" + AccountCloudSave.Status.State + " http=" + AccountCloudSave.Status.LastHttpStatus);
            AccountCloudSave.AdvanceForTest(5000); AccountCloudSave.Tick(0.016f);
            Check(fake.Gets == gets0 + 1, "F3 首次失败后 5 s 内不重试（退避 20 s）", "gets=" + fake.Gets);
            AccountCloudSave.AdvanceForTest(14999); AccountCloudSave.Tick(0.016f);
            Check(fake.Gets == gets0 + 1, "F4 19.999 s 仍未到点", "gets=" + fake.Gets);
            AccountCloudSave.AdvanceForTest(1); AccountCloudSave.Tick(0.016f);
            Check(fake.Gets == gets0 + 2 && AccountCloudSave.TransientFailuresForTest == 2, "F5 20 s 到点重试第 2 次（仍 503）", "gets=" + fake.Gets + " fails=" + AccountCloudSave.TransientFailuresForTest);
            AccountCloudSave.AdvanceForTest(39999); AccountCloudSave.Tick(0.016f);
            Check(fake.Gets == gets0 + 2, "F6 第 2 次失败后 39.999 s 不重试（退避 40 s）", "gets=" + fake.Gets);
            AccountCloudSave.AdvanceForTest(1); AccountCloudSave.Tick(0.016f);
            Check(fake.Gets == gets0 + 3 && AccountCloudSave.TransientFailuresForTest == 3, "F7 40 s 到点重试第 3 次（退避递增到 80 s）", "gets=" + fake.Gets + " fails=" + AccountCloudSave.TransientFailuresForTest);
            AccountCloudSave.AdvanceForTest(79999); AccountCloudSave.Tick(0.016f);
            Check(fake.Gets == gets0 + 3, "F8 第 3 次失败后 79.999 s 不重试（退避 80 s）", "gets=" + fake.Gets);
            fake.FailGets503 = 0;
            AccountCloudSave.AdvanceForTest(1); AccountCloudSave.Tick(0.016f);
            Check(fake.Gets == gets0 + 4 && AccountCloudSave.Status.State == "clean" && AccountCloudSave.TransientFailuresForTest == 0, "F9 退避到点恢复成功 ⇒ clean 且失败计数清零", "gets=" + fake.Gets + " state=" + AccountCloudSave.Status.State + " fails=" + AccountCloudSave.TransientFailuresForTest);

            // ---- PUT 503：dirty 保留，退避 20 s → 40 s，恢复后自动续传 ----
            string dirty2 = "{\"_v\":1,\"n\":2,\"dirtySentinel\":\"KEEP_LOCAL_469\"}";
            WriteFile(prof, "WarpforgeSave/_ours_CardProgress.json", dirty2);
            AccountCloudSave.NotifyLocalWrite("test-dirty-upload");
            fake.FailPosts503 = 2;   // 本段要连续两次 503：F10 首次失败 + F13 20 s 后重试仍失败（才能验退避递增到 40 s）；F15 前清 0 放行恢复
            int posts0 = fake.Posts;
            AccountCloudSave.AdvanceForTest(6000); AccountCloudSave.Tick(0.016f);   // 1 s 扫描发现变化 → 进入 3 s 静默
            AccountCloudSave.AdvanceForTest(3000); AccountCloudSave.Tick(0.016f);   // 静默到点 → PUT → 503
            Check(fake.Posts == posts0 + 1 && fake.Rev == 1 && AccountCloudSave.Status.PendingUpload && AccountCloudSave.TransientFailuresForTest == 1, "F10 PUT 503 ⇒ 保持 dirty/pending，rev 不前进", "posts=" + fake.Posts + " rev=" + fake.Rev + " pending=" + AccountCloudSave.Status.PendingUpload + " fails=" + AccountCloudSave.TransientFailuresForTest + " state=" + AccountCloudSave.Status.State + " err=" + AccountCloudSave.Status.LastErrorCode);
            Check(ReadFile(prof, "WarpforgeSave/_ours_CardProgress.json").IndexOf("KEEP_LOCAL_469", StringComparison.Ordinal) >= 0, "F11 上传失败后本地脏档原样保留");
            AccountCloudSave.AdvanceForTest(19999); AccountCloudSave.Tick(0.016f);
            Check(fake.Posts == posts0 + 1, "F12 上传失败后 19.999 s 不重复 PUT", "posts=" + fake.Posts);
            AccountCloudSave.AdvanceForTest(1); AccountCloudSave.Tick(0.016f);
            Check(fake.Posts == posts0 + 2 && fake.Rev == 1 && AccountCloudSave.TransientFailuresForTest == 2, "F13 20 s 到点重试 PUT 第 2 次（仍 503）→ 下次退避 40 s", "posts=" + fake.Posts + " fails=" + AccountCloudSave.TransientFailuresForTest);
            AccountCloudSave.AdvanceForTest(39999); AccountCloudSave.Tick(0.016f);
            Check(fake.Posts == posts0 + 2, "F14 第 2 次失败后 39.999 s 不重试", "posts=" + fake.Posts);
            fake.FailPosts503 = 0;
            AccountCloudSave.AdvanceForTest(1); AccountCloudSave.Tick(0.016f);
            Check(fake.Posts == posts0 + 3 && fake.Rev == 2 && AccountCloudSave.Status.State == "clean" && !AccountCloudSave.Status.PendingUpload && AccountCloudSave.Status.LastErrorCode == "", "F15 40 s 到点恢复 ⇒ 自动续传 rev2 成功、错误清零", "posts=" + fake.Posts + " rev=" + fake.Rev + " state=" + AccountCloudSave.Status.State + " err=" + AccountCloudSave.Status.LastErrorCode);
            Check(ReadFile(prof, "WarpforgeSave/_ours_CardProgress.json").IndexOf("KEEP_LOCAL_469", StringComparison.Ordinal) >= 0, "F16 自动续传后本地内容未丢");

            // ---- 登出前限时冲刷：503 失败 → 回调 false、本地保留；下一次冲刷成功续传 ----
            string dirty3 = "{\"_v\":1,\"n\":3,\"logoutSentinel\":\"LOGOUT_DIRTY_469\"}";
            WriteFile(prof, "WarpforgeSave/_ours_CardProgress.json", dirty3);
            AccountCloudSave.NotifyLocalWrite("test-logout-dirty");
            fake.FailPosts503 = 1;
            int cbCount1 = 0; bool cbVal1 = true;
            AccountCloudSave.FlushBeforeLogout(delegate(bool ok) { cbCount1++; cbVal1 = ok; }, 3000);
            Check(cbCount1 == 1 && !cbVal1 && fake.Rev == 2, "F17 登出冲刷遇 503：限时回调恰一次 false，云端 rev 不变", "cb=" + cbCount1 + " val=" + cbVal1 + " rev=" + fake.Rev);
            Check(ReadFile(prof, "WarpforgeSave/_ours_CardProgress.json").IndexOf("LOGOUT_DIRTY_469", StringComparison.Ordinal) >= 0 && AccountCloudSave.Status.LastSyncedRev == 2, "F18 冲刷失败不丢本地脏档、marker 仍 rev2");
            int cbCount2 = 0; bool cbVal2 = false;
            AccountCloudSave.FlushBeforeLogout(delegate(bool ok) { cbCount2++; cbVal2 = ok; }, 3000);
            Check(cbCount2 == 1 && cbVal2 && fake.Rev == 3, "F19 下次登出冲刷继续上传成功 rev3（不因上次失败卡死）", "cb=" + cbCount2 + " val=" + cbVal2 + " rev=" + fake.Rev);
            D4BundleVerifyResult v3 = D4CloudBundle.UnpackAndVerify(fake.Core, D4CloudPolicy.BundleCore, pid);
            Check(v3.Ok && Encoding.UTF8.GetString(v3.Files["WarpforgeSave/_ours_CardProgress.json"]).IndexOf("LOGOUT_DIRTY_469", StringComparison.Ordinal) >= 0, "F20 续传上云内容 = 本地脏档内容");

            // ---- 登出前限时冲刷：PUT 已发出但对端挂住 → 必须按预算收口（旧码 UploadStarted 后死等） ----
            string dirty4 = "{\"_v\":1,\"n\":4,\"hungSentinel\":\"HUNG_KEEP_LOCAL_469\"}";
            WriteFile(prof, "WarpforgeSave/_ours_CardProgress.json", dirty4);
            AccountCloudSave.NotifyLocalWrite("test-logout-hung");
            fake.HangPosts = true;
            int cbCount3 = 0; bool cbVal3 = true;
            AccountCloudSave.FlushBeforeLogout(delegate(bool ok) { cbCount3++; cbVal3 = ok; }, 1000);
            Check(cbCount3 == 0, "F21 挂住的 PUT 在预算内尚未回调（在途）");
            AccountCloudSave.AdvanceForTest(400); AccountCloudSave.Tick(0.016f);
            Check(cbCount3 == 0, "F22 预算 1 s 内不提前放弃");
            AccountCloudSave.AdvanceForTest(700); AccountCloudSave.Tick(0.016f);
            Check(cbCount3 == 1 && !cbVal3, "F23 PUT 挂住超过预算 ⇒ 限时回调 false 放行登出（不再卡在「正在保存云端存档…」）", "cb=" + cbCount3 + " val=" + cbVal3);
            Check(fake.Rev == 3 && ReadFile(prof, "WarpforgeSave/_ours_CardProgress.json").IndexOf("HUNG_KEEP_LOCAL_469", StringComparison.Ordinal) >= 0 && AccountCloudSave.Status.LastSyncedRev == 3, "F24 超时放行后本地脏档仍在、marker 未前进（下次登录对账补传）");
            AccountCloudSave.AdvanceForTest(100000); AccountCloudSave.Tick(0.016f);
            Check(cbCount3 == 1, "F25 超时回调恰一次（后续泵拍不重复回调）");
            fake.HangPosts = false;
            AccountCloudSave.ResetForTest();

            // ---- /__saved4 401 的联动：BlockAuth 必须通知会话层（真实 Player 由此触发受控恢复；自检未开恢复时只记类别） ----
            AccountSessionController.LastCloudTransportAuthError = "";
            var fake401 = new FlakySaved4Transport("server-sess-different");
            AccountCloudSave.InstallForTest(fake401, root, "http://unit.invalid/t/x", pid, "client-sess-469");
            AccountCloudSave.Tick(0.016f);
            Check(AccountCloudSave.Status.State == "auth_blocked" && AccountCloudSave.Status.LastHttpStatus == 401, "F26 存档接口 401 ⇒ auth_blocked（不原地重放旧令牌）", AccountCloudSave.Status.State + " http=" + AccountCloudSave.Status.LastHttpStatus);
            Check(AccountSessionController.LastCloudTransportAuthError == "unauthorized/401", "F27 BlockAuth 已把 401 通知会话层（仅记错误类别，不含令牌）", AccountSessionController.LastCloudTransportAuthError);
            AccountCloudSave.ResetForTest();
            RemoveDir(root);
        }

        // ============================================================ G. 运行时云会话恢复

        static void TestSessionRecovery(string tmp)
        {
            Section("G. 运行时云会话：boot 401 过期 / boot 断网退避恢复 / 运行中 401 / 存档接口 401 强制刷新");
            string root = Path.Combine(tmp, "recovery");
            Directory.CreateDirectory(root);
            string pid = "OFFLINE4690000041";
            string name = "甲账号";
            long clock = 1000000000L;
            bool oldForce = SaveRoot.ProductProfilesForTest;

            // ---- G1: boot 恢复 → Refresh 401 session_expired → relogin_required, 令牌删除, 不再重试 ----
            AccountSessionController.ResetForTest(); SocialCloudRuntime.ResetForTest(); AccountCloudSave.ResetForTest();
            SaveRoot.ProductProfilesForTest = true;
            AccountIdentityStore.RootOverrideForTest = root;
            AccountIdentityStore.ResetCacheForTest(); SaveRoot.ResetProfileBindingForTest();
            AccountIdentityStore.WriteForTest(root, true, pid, name);
            Check(SocialCloudTokenStore.Save(pid, "tok-expired-1", name, ""), "G1 预置 DPAPI 令牌（已过期）");
            int refreshCalls = 0;
            var fake = new FakeSocialTransport();
            fake.Handler = delegate(string op, string sess, int n)
            {
                if (op == "account.refresh") { refreshCalls++; return FakeSocialTransport.Json(401, FakeSocialTransport.Unauthorized("session_expired")); }
                return FakeSocialTransport.Ok("{\"ok\":true}");
            };
            SocialCloudRuntime.InstallForTest(CfgForTest(), fake, "unit-dev");
            AccountSessionController.RecoveryEnabledForTest = true;
            AccountSessionController.NowMsForTest = delegate { return clock; };
            string boundName = "";
            AccountSessionController.ProfileNameApplierForTest = delegate(string cur, string pick) { boundName = pick; };
            AccountSessionController.TryRestoreCloudSessionOnBoot();
            Check(refreshCalls == 1, "G1 boot 立即刷新校验恰一次", "refresh=" + refreshCalls);
            Check(AccountSessionController.CloudSessionState == "relogin_required" && AccountSessionController.CloudSessionReason.IndexOf("session_expired", StringComparison.Ordinal) >= 0, "G2 boot Refresh 401(session_expired) ⇒ relogin_required 并记原因", AccountSessionController.CloudSessionState + " / " + AccountSessionController.CloudSessionReason);
            Check(!SocialCloudTokenStore.Exists && !SocialCloudRuntime.Status.IsCloudOnline, "G3 401 后删除失效令牌、运行时离线（不保留死令牌）");
            Check(AccountIdentityStore.IsLoggedIn && AccountIdentityStore.AccountPid == pid, "G4 产品身份仍为已登录账号（本地账号档保留，不自动降级游客）");
            Check(AccountSessionController.UiConnectionHint.IndexOf("重新登录", StringComparison.Ordinal) >= 0, "G5 账户页提示明确引导重新登录", AccountSessionController.UiConnectionHint);
            Check(boundName == name, "G6 账号名已绑定本机显示名（boot 即绑定，不依赖云在线）", boundName);
            for (int i = 0; i < 5; i++) { clock += 120000; AccountSessionController.TickCloudRecovery(); }
            Check(refreshCalls == 1 && AccountSessionController.CloudRecoveryAttempts == 0, "G7 relogin_required 且无令牌 ⇒ 零自动重试/零死循环", "refresh=" + refreshCalls + " attempts=" + AccountSessionController.CloudRecoveryAttempts);

            // ---- G2: boot 恢复 → Refresh 断网 → 保留令牌 retry_wait → 退避 2 s 后重试成功 → online + 保管箱轮换 ----
            AccountSessionController.ResetForTest(); SocialCloudRuntime.ResetForTest();
            AccountIdentityStore.RootOverrideForTest = root; AccountIdentityStore.ResetCacheForTest(); SaveRoot.ResetProfileBindingForTest();
            AccountIdentityStore.WriteForTest(root, true, pid, name);
            Check(SocialCloudTokenStore.Save(pid, "tok-net-1", name, ""), "G8 预置 DPAPI 令牌（网络瞬态场景）");
            int refreshSeq = 0;
            string seenTokNet2 = "";
            FakeSocialTransport fake2 = null;
            fake2 = new FakeSocialTransport();
            fake2.Handler = delegate(string op, string sess, int n)
            {
                if (op == "account.refresh")
                {
                    refreshSeq++;
                    if (refreshSeq == 1) return FakeSocialTransport.Net();
                    seenTokNet2 = sess;
                    return FakeSocialTransport.Ok(FakeSocialTransport.AuthOk(pid, name, "tok-net-2"));
                }
                return FakeSocialTransport.Ok("{\"ok\":true}");
            };
            SocialCloudRuntime.InstallForTest(CfgForTest(), fake2, "unit-dev");
            AccountSessionController.RecoveryEnabledForTest = true;
            AccountSessionController.NowMsForTest = delegate { return clock; };
            AccountSessionController.ProfileNameApplierForTest = delegate(string cur, string pick) { };
            AccountSessionController.TryRestoreCloudSessionOnBoot();
            Check(refreshSeq == 1 && AccountSessionController.CloudSessionState == "retry_wait" && SocialCloudTokenStore.Exists, "G9 boot Refresh 断网 ⇒ retry_wait，保留令牌（不清账号）", AccountSessionController.CloudSessionState + " reason=" + AccountSessionController.CloudSessionReason);
            Check(AccountSessionController.NextCloudRecoveryAtMs == clock + 2000, "G10 首次瞬态失败后退避 2 s", "next-clock=" + (AccountSessionController.NextCloudRecoveryAtMs - clock));
            clock += 1000; AccountSessionController.TickCloudRecovery();
            Check(refreshSeq == 1, "G11 退避未到不重试", "refresh=" + refreshSeq);
            clock += 1000; AccountSessionController.TickCloudRecovery();
            Check(refreshSeq == 2 && AccountSessionController.CloudSessionState == "online" && SocialCloudRuntime.Status.IsCloudOnline, "G12 退避到点 Refresh 成功 ⇒ 自动恢复 online", AccountSessionController.CloudSessionState + " mode=" + SocialCloudRuntime.Status.Mode);
            // 真实语义：CloudRecoveryAttempts 是「当前连续恢复尝试次数」（退避用，成功后归零）；累计成功看 CloudRecoverySuccesses；下次退避时刻归零。
            Check(AccountSessionController.CloudRecoveryAttempts == 0 && AccountSessionController.CloudRecoverySuccesses == 1 && AccountSessionController.NextCloudRecoveryAtMs == 0, "G13 恢复成功后退避计数/下次重试时刻清零，累计恢复成功=1", "attempts=" + AccountSessionController.CloudRecoveryAttempts + " successes=" + AccountSessionController.CloudRecoverySuccesses + " next=" + AccountSessionController.NextCloudRecoveryAtMs);
            Check(AccountSessionController.UiConnectionHint == "已连接服务器", "G14 恢复后账户页回到既定「已连接服务器」", AccountSessionController.UiConnectionHint);
            SocialCloudTokenSnapshot rotated = SocialCloudTokenStore.Load(pid);
            Check(seenTokNet2 == "tok-net-1" && rotated != null && rotated.token == "tok-net-2", "G15 恢复用保留的旧令牌 Refresh，轮换出的新令牌已写回保管箱", "seenOld=" + (seenTokNet2 == "tok-net-1") + " vaultNew=" + (rotated != null && rotated.token == "tok-net-2"));

            // ---- G3: 运行中 401（运行时清内存会话，保管箱仍有旧令牌）→ 一次恢复尝试仍 401 → 清令牌需重登、零死循环 ----
            bool expireAll = true;
            fake2.Handler = delegate(string op, string sess, int n)
            {
                if (op == "session.whoami" || op == "account.refresh")
                {
                    if (expireAll) return FakeSocialTransport.Json(401, FakeSocialTransport.Unauthorized("session_expired"));
                }
                return FakeSocialTransport.Ok("{\"ok\":true}");
            };
            int whoCalls = 0;
            SocialCloudRuntime.WhoAmI(delegate(SocialCloudResult r) { if (r != null && !r.Success) whoCalls++; });
            Check(whoCalls == 1 && !SocialCloudRuntime.Status.IsCloudOnline && SocialCloudTokenStore.Exists, "G16 运行中业务 op 401 ⇒ 运行时内存会话清零，但保管箱旧令牌尚在（可尝试恢复）", "mode=" + SocialCloudRuntime.Status.Mode);
            int beforeG3 = fake2.Calls;
            AccountSessionController.TickCloudRecovery();
            int refreshTried = 0; for (int i = beforeG3; i < fake2.Log.Count; i++) if (fake2.Log[i].StartsWith("account.refresh|", StringComparison.Ordinal)) refreshTried++;
            Check(refreshTried == 1, "G17 恢复流程：先用保管箱快照装回并 Refresh 校验恰一次", "refreshTried=" + refreshTried + " log=" + string.Join(",", fake2.Log.ToArray()));
            Check(AccountSessionController.CloudSessionState == "relogin_required" && !SocialCloudTokenStore.Exists && !SocialCloudRuntime.Status.IsCloudOnline, "G18 恢复校验仍 401 ⇒ 删除失效令牌、relogin_required、运行时离线", AccountSessionController.CloudSessionState + " vault=" + SocialCloudTokenStore.Exists);
            Check(AccountIdentityStore.IsLoggedIn, "G19 令牌失效后产品身份与本地档仍在");
            int callsAfter = fake2.Calls;
            for (int i = 0; i < 6; i++) { clock += 120000; AccountSessionController.TickCloudRecovery(); }
            Check(fake2.Calls == callsAfter && AccountSessionController.CloudSessionState == "relogin_required", "G20 之后零网络请求：不无限 Refresh / 不卡死", "calls+" + (fake2.Calls - callsAfter));

            // ---- G4: /__saved4 回 401 而运行时仍在线 → 强制 Refresh 轮换新令牌 → online 续用 ----
            AccountSessionController.ResetForTest(); SocialCloudRuntime.ResetForTest();
            AccountIdentityStore.RootOverrideForTest = root; AccountIdentityStore.ResetCacheForTest(); SaveRoot.ResetProfileBindingForTest();
            AccountIdentityStore.WriteForTest(root, true, pid, name);
            Check(SocialCloudTokenStore.Save(pid, "tok-old-saved4", name, ""), "G21 预置 DPAPI 旧令牌");
            int forcedRefresh = 0; string forcedSeen = "";
            var fake3 = new FakeSocialTransport();
            fake3.Handler = delegate(string op, string sess, int n)
            {
                if (op == "account.refresh") { forcedRefresh++; forcedSeen = sess; return FakeSocialTransport.Ok(FakeSocialTransport.AuthOk(pid, name, "tok-rot-1")); }
                return FakeSocialTransport.Ok("{\"ok\":true}");
            };
            SocialCloudRuntime.InstallForTest(CfgForTest(), fake3, "unit-dev");
            AccountSessionController.RecoveryEnabledForTest = true;
            AccountSessionController.NowMsForTest = delegate { return clock; };
            AccountSessionController.ProfileNameApplierForTest = delegate(string cur, string pick) { };
            Check(SocialCloudRuntime.RestoreSessionFromVault("tok-old-saved4", pid, name, ""), "G22 运行时内存会话在线（旧令牌）");
            AccountSessionController.CloudSessionState = "online";
            clock += 500000;
            AccountSessionController.OnCloudTransportUnauthorized(Fp16("tok-old-saved4"), "invalid_session", 401);
            Check(forcedRefresh == 1 && forcedSeen == "tok-old-saved4", "G23 存档接口 401 ⇒ 不原地重放，改为一次 Refresh 校验", "refresh=" + forcedRefresh);
            SocialCloudTokenSnapshot rot2 = SocialCloudTokenStore.Load(pid);
            Check(AccountSessionController.CloudSessionState == "online" && SocialCloudRuntime.Status.IsCloudOnline && rot2 != null && rot2.token == "tok-rot-1", "G24 Refresh 成功轮换 ⇒ online，保管箱写回新令牌（后续存档请求带新指纹自动解阻）", AccountSessionController.CloudSessionState + " vault=" + (rot2 != null ? "ok" : "null"));
            Check(AccountSessionController.LastCloudTransportAuthError == "invalid_session/401", "G25 记录最近一次存档传输 401 类别（不含令牌）", AccountSessionController.LastCloudTransportAuthError);

            SaveRoot.ProductProfilesForTest = oldForce;
            AccountSessionController.ResetForTest(); SocialCloudRuntime.ResetForTest();
            SaveRoot.ResetProfileBindingForTest(); AccountIdentityStore.ResetCacheForTest();
            AccountIdentityStore.RootOverrideForTest = null;
        }

        // ============================================================ I. 损坏令牌冷启仍显示账号名

        static void TestCorruptTokenBootDisplayName(string tmp)
        {
            Section("I. 损坏令牌冷启：无法恢复云会话时，本机显示名（顶栏/档案/云 presence 唯一读源）仍为账号名");
            string pid = "OFFLINE4690000061";
            string name = "s469acct01";
            bool oldForce = SaveRoot.ProductProfilesForTest;
            long clock = 3000000000L;
            for (int variant = 0; variant < 2; variant++)
            {
                string p = variant == 0 ? "I1" : "I9";
                string root = Path.Combine(tmp, "corruptboot" + variant);
                Directory.CreateDirectory(root);
                AccountSessionController.ResetForTest(); SocialCloudRuntime.ResetForTest(); AccountCloudSave.ResetForTest();
                SaveRoot.ProductProfilesForTest = true;
                AccountIdentityStore.RootOverrideForTest = root;
                AccountIdentityStore.ResetCacheForTest(); SaveRoot.ResetProfileBindingForTest();
                AccountIdentityStore.WriteForTest(root, true, pid, name);
                string vaultPath = SocialCloudTokenStore.FilePath;
                Directory.CreateDirectory(Path.GetDirectoryName(vaultPath));
                File.WriteAllText(vaultPath, "!!!corrupted-middle-byte@@@", new UTF8Encoding(false));

                // 模拟「ProfileData 已持久化显示名」的两种真实档案态（自检用 Reader/Applier 钩子，不碰真实 ProfileData）：
                //   variant 0 = 上次绑定后已落盘账号名（复现主对话 P_acct1_b：CosmeticData.playerName=s469acct01）；
                //   variant 1 = 新账号档本机名仍是默认占位名（损坏令牌冷启也必须在本轮写入账号名）。
                string persistedLocalName = variant == 0 ? name : ProfileData.DefaultPlayerName;
                var writes = new List<string>();
                AccountSessionController.ProfileNameReaderForTest = delegate { return persistedLocalName; };
                AccountSessionController.ProfileNameApplierForTest = delegate(string cur, string pick) { writes.Add(pick); persistedLocalName = pick; };
                int changed = 0;
                AccountSessionController.Changed += delegate { changed++; };
                int refreshCalls = 0;
                var fake = new FakeSocialTransport();
                fake.Handler = delegate(string op, string sess, int n) { if (op == "account.refresh") refreshCalls++; return FakeSocialTransport.Ok("{\"ok\":true}"); };
                SocialCloudRuntime.InstallForTest(CfgForTest(), fake, "unit-dev");
                AccountSessionController.RecoveryEnabledForTest = true;
                AccountSessionController.NowMsForTest = delegate { return clock; };
                AccountSessionController.LastProfileNameBound = "";

                AccountSessionController.TryRestoreCloudSessionOnBoot();
                string shownAfter = persistedLocalName;   // = 绑定后 ProfileData.PlayerName（TopBar/档案窗/云 presence 都读它）

                Check(AccountSessionController.CloudSessionState == "relogin_required" && AccountSessionController.CloudSessionReason.IndexOf("corruptencoding", StringComparison.Ordinal) >= 0,
                      p + " 损坏令牌冷启 ⇒ relogin_required（reason 含 CorruptEncoding）", AccountSessionController.CloudSessionState + " / " + AccountSessionController.CloudSessionReason);
                Check(!SocialCloudTokenStore.Exists && Directory.GetFiles(Path.GetDirectoryName(vaultPath), SocialCloudTokenStore.CorruptPrefix + "*").Length == 1,
                      p + " 坏密文已隔离为 session.dat.corrupt-*，原 session.dat 不再在位");
                Check(refreshCalls == 0 && fake.Calls == 0 && !SocialCloudRuntime.Status.IsCloudOnline, p + " 损坏路径零网络（不拿坏令牌 Restore/Refresh），运行时离线", "refresh=" + refreshCalls + " calls=" + fake.Calls);
                Check(AccountIdentityStore.IsLoggedIn && AccountIdentityStore.AccountPid == pid && AccountIdentityStore.AccountName == name, p + " 产品身份仍是已登录账号（本地账号档保留）");
                Check(AccountSessionController.UiConnectionHint.IndexOf("重新登录", StringComparison.Ordinal) >= 0, p + " 账户页提示=登录已过期需重新登录", AccountSessionController.UiConnectionHint);
                Check(changed >= 1, p + " 损坏路径也 RaiseChanged（UI 订阅方可刷新）", "changed=" + changed);
                Check(shownAfter == name, p + " 冷启结束后显示名读源 == 账号名（顶栏左上不再回落占位名）", "shown=" + shownAfter + " writes=" + writes.Count);
                if (variant == 0)
                {
                    Check(writes.Count == 0 && AccountSessionController.LastProfileNameBound == "", p + " 已持久化账号名的档：早退不重写、不重复写盘（故无「显示名绑定」日志属正常）", "writes=" + writes.Count);
                }
                else
                {
                    Check(writes.Count == 1 && writes[0] == name && persistedLocalName == name && AccountSessionController.LastProfileNameBound == name,
                          p + " 仍为占位名的档：损坏令牌冷启同样在 boot 绑定并写入账号名", "writes=" + writes.Count + " bound=" + AccountSessionController.LastProfileNameBound + " local=" + persistedLocalName);
                }

                AccountSessionController.ResetForTest(); SocialCloudRuntime.ResetForTest();
                SaveRoot.ResetProfileBindingForTest(); AccountIdentityStore.ResetCacheForTest();
                AccountIdentityStore.RootOverrideForTest = null;
                RemoveDir(root);
            }

            // ---- I17–I25：损坏令牌 relogin_required → 同账号正确密码 HotUpdated 再登录 → 必须回 online，红字回「已连接服务器」 ----
            {
                string root = Path.Combine(tmp, "corrupt_relogin_hot");
                Directory.CreateDirectory(root);
                AccountSessionController.ResetForTest(); SocialCloudRuntime.ResetForTest(); AccountCloudSave.ResetForTest();
                SaveRoot.ProductProfilesForTest = true;
                AccountIdentityStore.RootOverrideForTest = root;
                AccountIdentityStore.ResetCacheForTest(); SaveRoot.ResetProfileBindingForTest();
                AccountIdentityStore.WriteForTest(root, true, pid, name);
                string vaultPath = SocialCloudTokenStore.FilePath;
                Directory.CreateDirectory(Path.GetDirectoryName(vaultPath));
                File.WriteAllText(vaultPath, "!!!corrupted-middle-byte@@@", new UTF8Encoding(false));
                string localName = ProfileData.DefaultPlayerName;
                AccountSessionController.ProfileNameReaderForTest = delegate { return localName; };
                AccountSessionController.ProfileNameApplierForTest = delegate(string cur, string pick) { localName = pick; };
                int loginCalls = 0, refreshCalls = 0;
                var fake = new FakeSocialTransport();
                fake.Handler = delegate(string op, string sess, int n)
                {
                    if (op == "account.login") { loginCalls++; return FakeSocialTransport.Ok(FakeSocialTransport.AuthOk(pid, name, "tok-relogin-469")); }
                    if (op == "account.refresh") { refreshCalls++; return FakeSocialTransport.Json(401, FakeSocialTransport.Unauthorized("session_expired")); }
                    return FakeSocialTransport.Ok("{\"ok\":true}");
                };
                SocialCloudRuntime.InstallForTest(CfgForTest(), fake, "unit-dev");
                AccountSessionController.RecoveryEnabledForTest = true;
                AccountSessionController.NowMsForTest = delegate { return clock; };

                AccountSessionController.TryRestoreCloudSessionOnBoot();
                Check(AccountSessionController.CloudSessionState == "relogin_required" && AccountSessionController.UiConnectionHint.IndexOf("重新登录", StringComparison.Ordinal) >= 0 && refreshCalls == 0,
                      "I17 前置：损坏令牌冷启后=relogin_required，红字=登录已过期需重新登录，零 refresh", AccountSessionController.CloudSessionState + " hint=" + AccountSessionController.UiConnectionHint);

                SocialCloudResult loginR = null;
                SocialCloudRuntime.Login(name, "secret123", delegate(SocialCloudResult r) { loginR = r; });
                Check(loginR != null && loginR.Success && !loginR.IsGuest && loginR.Pid == pid && SocialCloudRuntime.Mode == SocialCloudMode.OnlineRegistered,
                      "I18 同账号正确密码 account.login 成功（运行时拿到新令牌）", loginR == null ? "null" : (loginR.Code + "/" + loginR.ModeName + " pid=" + loginR.Pid));
                string err = "";
                AccountLoginOutcome outcome = AccountSessionController.AcceptLogin(loginR, name, out err);
                Check(outcome == AccountLoginOutcome.HotUpdated && string.IsNullOrEmpty(err) && loginCalls == 1, "I19 同账号再登录走 HotUpdated（不搬档不重启）", outcome + " err=" + err + " loginCalls=" + loginCalls);
                Check(AccountSessionController.CloudSessionState == "online" && AccountSessionController.CloudSessionReason == "" && AccountSessionController.NextCloudRecoveryAtMs == 0 && AccountSessionController.CloudRecoveryAttempts == 0,
                      "I20 HotUpdated 成功后 CloudSessionState=online、reason/退避清零（旧码停留 relogin_required）", "state=" + AccountSessionController.CloudSessionState + " reason=" + AccountSessionController.CloudSessionReason);
                Check(AccountSessionController.UiConnectionHint == "已连接服务器", "I21 账户页常驻红字回「已连接服务器」（不再 30 s 后仍显示登录已过期）", AccountSessionController.UiConnectionHint);
                Check(AccountIdentityStore.IsLoggedIn && AccountIdentityStore.AccountPid == pid && AccountIdentityStore.AccountName == name && localName == name, "I22 身份仍同账号、显示名仍=账号名", "local=" + localName);
                SocialCloudTokenSnapshot snap = null; TokenLoadStatus ts = TokenLoadStatus.Missing;
                snap = SocialCloudTokenStore.LoadDetailed(pid, out ts);
                Check(snap != null && ts == TokenLoadStatus.Ok && snap.token == "tok-relogin-469", "I23 新令牌已 DPAPI 加密落盘（新 session.dat 560B 量级；非坏密文）", ts.ToString());
                Check(File.Exists(vaultPath) && Directory.GetFiles(Path.GetDirectoryName(vaultPath), SocialCloudTokenStore.CorruptPrefix + "*").Length == 1, "I24 新 session.dat 重建且损坏隔离件保留不影响");
                AccountSessionController.TickCloudRecovery();
                Check(AccountSessionController.CloudSessionState == "online" && AccountSessionController.UiConnectionHint == "已连接服务器" && refreshCalls == 0 && fake.Calls == 1,
                      "I25 之后泵拍不把在线态改回重连/过期（仅 1 次 login 请求，零 refresh/恢复请求）", "state=" + AccountSessionController.CloudSessionState + " calls=" + fake.Calls + " refresh=" + refreshCalls);

                AccountSessionController.ResetForTest(); SocialCloudRuntime.ResetForTest();
                SaveRoot.ResetProfileBindingForTest(); AccountIdentityStore.ResetCacheForTest();
                AccountIdentityStore.RootOverrideForTest = null;
                RemoveDir(root);
            }
            SaveRoot.ProductProfilesForTest = oldForce;
        }

        // ============================================================ J. /__saved4 401 后的解阻续传与有界停止

        static void TestTransport401Recovery(string tmp)
        {
            Section("J. /__saved4 401 恢复：新凭据清 auth_blocked + dirty 续传（含同字符串轮换/重叠 401 去重/迟到旧代次忽略）；刷新成功仍 401 有界转重新登录");
            string root = Path.Combine(tmp, "transport401");
            Directory.CreateDirectory(root);
            string pid = "OFFLINE4690000071";
            string name = "s469acct01";
            string tok = "tok-same-469";          // 故意让 Refresh 前后令牌字符串完全相同（服务端同秒确定性签发时会这样）
            bool oldForce = SaveRoot.ProductProfilesForTest;

            AccountSessionController.ResetForTest(); SocialCloudRuntime.ResetForTest(); AccountCloudSave.ResetForTest();
            SaveRoot.ProductProfilesForTest = true;
            AccountIdentityStore.RootOverrideForTest = root;
            AccountIdentityStore.ResetCacheForTest(); SaveRoot.ResetProfileBindingForTest();
            AccountIdentityStore.WriteForTest(root, true, pid, name);
            Check(SocialCloudTokenStore.Save(pid, tok, name, ""), "J1 预置 DPAPI 令牌（与后续 Refresh 返回的字符串相同）");
            string prof = Path.Combine(root, "profiles", "acct-" + pid);
            WriteFile(prof, "WarpforgeDecks.json", "{\"version\":1,\"decks\":[{\"Name\":\"d1\"}]}");
            WriteFile(prof, "WarpforgeSave/CosmeticData.json", "{\"_v\":1,\"playerName\":\"s469acct01\",\"n\":1}");

            var fakeS4 = new FlakySaved4Transport(tok);
            AccountCloudSave.InstallForTest(fakeS4, root, "http://unit.invalid/t/x", pid, tok);
            AccountCloudSave.Tick(0.016f);
            Check(fakeS4.Rev == 1 && fakeS4.Posts == 1 && AccountCloudSave.Status.State == "clean", "J2 基线：首传 rev1 成功", "rev=" + fakeS4.Rev + " posts=" + fakeS4.Posts + " state=" + AccountCloudSave.Status.State + " err=" + AccountCloudSave.Status.LastErrorCode);

            int socialRefresh = 0;
            var social = new FakeSocialTransport();
            social.Handler = delegate(string op, string sess, int n)
            {
                if (op == "account.refresh") { socialRefresh++; return FakeSocialTransport.Ok(FakeSocialTransport.AuthOk(pid, name, tok)); }
                return FakeSocialTransport.Ok("{\"ok\":true}");
            };
            SocialCloudRuntime.InstallForTest(CfgForTest(), social, "unit-dev");
            AccountSessionController.RecoveryEnabledForTest = true;
            AccountSessionController.ProfileNameApplierForTest = delegate(string cur, string pick) { };
            int changed = 0;
            AccountSessionController.Changed += delegate { changed++; };
            Check(SocialCloudRuntime.RestoreSessionFromVault(tok, pid, name, ""), "J3 运行时在线（旧凭据代次 0）");
            AccountSessionController.CloudSessionState = "online";
            Check(AccountSessionController.CloudSessionGeneration == 0 && AccountSessionController.UiConnectionHint == "已连接服务器", "J4 代次=0，提示=已连接服务器");

            // ---- J5–J13：本地脏 → POST 401 → 恢复 Refresh 在途（令牌字符串相同）→ 重叠第二个 401 去重 → Refresh 成功 → blocked 清、dirty 自动续传 rev2 ----
            string dirty1 = "{\"_v\":1,\"playerName\":\"s469acct01\",\"dirtySentinel\":\"S4_401_KEEP_1\"}";
            WriteFile(prof, "WarpforgeSave/CosmeticData.json", dirty1);
            AccountCloudSave.NotifyLocalWrite("t401-dirty1");
            fakeS4.Force401Posts = true;
            social.Manual = true;                 // Refresh 响应先挂起：模拟恢复刷新在途
            AccountCloudSave.AdvanceForTest(6000); AccountCloudSave.Tick(0.016f);   // 扫描发现变化 → 3 s 静默
            AccountCloudSave.AdvanceForTest(3000); AccountCloudSave.Tick(0.016f);   // 静默到点 → POST → 401 → 触发恢复 Refresh（被挂起）
            Check(fakeS4.Rev == 1 && fakeS4.Posts == 2 && AccountCloudSave.Status.State == "auth_blocked", "J5 saved4 POST 401 ⇒ auth_blocked，rev 仍 1（不原地重放）", "rev=" + fakeS4.Rev + " posts=" + fakeS4.Posts + " state=" + AccountCloudSave.Status.State);
            Check(AccountSessionController.CloudTransport401Streak == 1 && AccountSessionController.CloudTransport401Recoveries == 1 && socialRefresh == 1 && social.HeldCount == 1,
                  "J6 首次 transport-401 ⇒ 安排恰 1 次恢复 Refresh（在途）", "streak=" + AccountSessionController.CloudTransport401Streak + " rec=" + AccountSessionController.CloudTransport401Recoveries + " refresh=" + socialRefresh + " held=" + social.HeldCount);
            Check(AccountSessionController.CloudSessionState == "retry_wait" && AccountSessionController.UiConnectionHint.IndexOf("重新连接", StringComparison.Ordinal) >= 0, "J7 恢复在校验中：retry_wait/重连提示", AccountSessionController.CloudSessionState + " hint=" + AccountSessionController.UiConnectionHint);
            Check(ReadFile(prof, "WarpforgeSave/CosmeticData.json").IndexOf("S4_401_KEEP_1", StringComparison.Ordinal) >= 0, "J8 401 后本地脏档原样保留");

            // 重叠的第二个旧令牌 401（恢复 Refresh 仍在途、代次仍 0）：只去重，不叠加恢复次数、不再发 refresh。
            AccountSessionController.OnCloudTransportUnauthorized(Fp16(tok), "unauthorized", 401, 0);
            Check(AccountSessionController.CloudTransport401Streak == 1 && AccountSessionController.CloudTransport401Recoveries == 1 && socialRefresh == 1 && social.HeldCount == 1,
                  "J9 刷新在途时重叠 401 ⇒ 去重（不叠加 streak/不再 Refresh）", "streak=" + AccountSessionController.CloudTransport401Streak + " rec=" + AccountSessionController.CloudTransport401Recoveries + " refresh=" + socialRefresh);

            bool released = social.ReleaseHeldNext();
            Check(released && socialRefresh == 1 && SocialCloudRuntime.Status.IsCloudOnline, "J10 放行 Refresh 响应：account.refresh 成功（新令牌字符串与旧相同）", "released=" + released + " refresh=" + socialRefresh + " mode=" + SocialCloudRuntime.Status.Mode);
            Check(AccountSessionController.CloudSessionGeneration == 1 && AccountSessionController.CloudSessionState == "online" && AccountSessionController.UiConnectionHint == "已连接服务器", "J11 Refresh 成功 ⇒ 凭据代次 0→1、状态 online、提示已连接", "gen=" + AccountSessionController.CloudSessionGeneration + " state=" + AccountSessionController.CloudSessionState + " hint=" + AccountSessionController.UiConnectionHint);
            Check(AccountSessionController.CloudTransport401Streak == 1, "J12 Refresh 成功本身不清零 transport-401 streak（等云存档真正确认健康）", "streak=" + AccountSessionController.CloudTransport401Streak);
            Check((AccountCloudSave.Status.State == "reconciling" || AccountCloudSave.Status.State == "clean") && AccountCloudSave.Status.LastErrorCode == "" && AccountCloudSave.Status.PendingUpload,
                  "J13 恢复成功明确通知云存档层：auth_blocked 已清、错误码清、安排对账续传 dirty（旧码永久 auth_blocked）", "state=" + AccountCloudSave.Status.State + " err=" + AccountCloudSave.Status.LastErrorCode + " pending=" + AccountCloudSave.Status.PendingUpload + " changed=" + changed);
            Check(changed >= 1, "J14 RaiseChanged 已触发（UI 可刷新）", "changed=" + changed);

            int postsBeforeRecover = fakeS4.Posts;
            fakeS4.Force401Posts = false;         // 代理恢复 normal
            AccountCloudSave.Tick(0.016f);        // 同一 Tick：GET 对账 → 本地脏且云端未变 → 带新代次上传 rev2
            D4BundleVerifyResult v2 = D4CloudBundle.UnpackAndVerify(fakeS4.Core, D4CloudPolicy.BundleCore, pid);
            bool cloudHasDirty1 = v2.Ok && Encoding.UTF8.GetString(v2.Files["WarpforgeSave/CosmeticData.json"]).IndexOf("S4_401_KEEP_1", StringComparison.Ordinal) >= 0;
            Check(fakeS4.Rev == 2 && fakeS4.Posts == postsBeforeRecover + 1 && AccountCloudSave.Status.State == "clean" && !AccountCloudSave.Status.PendingUpload && AccountCloudSave.Status.LastErrorCode == "",
                  "J15 恢复后下一拍自动续传 dirty ⇒ rev2、clean、无错误（不再卡残）", "rev=" + fakeS4.Rev + " posts=" + fakeS4.Posts + " state=" + AccountCloudSave.Status.State + " err=" + AccountCloudSave.Status.LastErrorCode);
            Check(cloudHasDirty1 && ReadFile(prof, "WarpforgeSave/CosmeticData.json").IndexOf("S4_401_KEEP_1", StringComparison.Ordinal) >= 0, "J16 续传内容=本地脏档（含 401 期间那 1 字节改动语义 sentinel），本地未丢");
            Check(AccountSessionController.CloudTransport401Streak == 0 && AccountSessionController.CloudTransport401Recoveries == 1 && socialRefresh == 1, "J17 成功上传确认新凭据可用 ⇒ transport-401 streak 清零；总恢复 Refresh=1", "streak=" + AccountSessionController.CloudTransport401Streak + " rec=" + AccountSessionController.CloudTransport401Recoveries + " refresh=" + socialRefresh);

            // 迟到的旧代次 401：恢复成功后即使令牌字符串相同、旧代次请求才回来 ⇒ 忽略，不阻塞、不 refresh。
            AccountSessionController.OnCloudTransportUnauthorized(Fp16(tok), "unauthorized", 401, 0);
            Check(AccountSessionController.CloudTransport401Streak == 0 && AccountSessionController.CloudTransport401Recoveries == 1 && socialRefresh == 1 && AccountSessionController.CloudSessionState == "online",
                  "J18 恢复后迟到的旧代次(0) 401 ⇒ 忽略（不叠加、不 refresh、状态仍 online）", "streak=" + AccountSessionController.CloudTransport401Streak + " rec=" + AccountSessionController.CloudTransport401Recoveries + " refresh=" + socialRefresh + " state=" + AccountSessionController.CloudSessionState);

            // ---- J19–J27：refresh 成功但 saved4 仍持续 401（只坏 POST）⇒ 恢复 1 次为上限，再次 401 有界停止=relogin_required，零刷新风暴 ----
            string dirty2 = "{\"_v\":1,\"playerName\":\"s469acct01\",\"dirtySentinel\":\"S4_401_KEEP_2\"}";
            WriteFile(prof, "WarpforgeSave/CosmeticData.json", dirty2);
            AccountCloudSave.NotifyLocalWrite("t401-dirty2");
            fakeS4.Force401Posts = true;
            social.Manual = false;                // Refresh 同步完成
            AccountCloudSave.AdvanceForTest(6000); AccountCloudSave.Tick(0.016f);   // 扫描 → 静默
            AccountCloudSave.AdvanceForTest(3000); AccountCloudSave.Tick(0.016f);   // POST401 → 第 2 轮（健康后第 1 次）恢复 Refresh 成功 → 解阻
            Check(socialRefresh == 2 && AccountSessionController.CloudTransport401Recoveries == 2 && AccountSessionController.CloudTransport401Streak == 1 && AccountSessionController.CloudSessionGeneration == 2,
                  "J19 第二处脏档 POST401 ⇒ 再恢复 1 次 Refresh 成功（总 2、streak=1、代次 1→2），已解阻待重试", "refresh=" + socialRefresh + " rec=" + AccountSessionController.CloudTransport401Recoveries + " streak=" + AccountSessionController.CloudTransport401Streak + " gen=" + AccountSessionController.CloudSessionGeneration);
            Check(AccountCloudSave.Status.State != "auth_blocked" && AccountCloudSave.Status.State != "clean", "J20 解阻后状态离开 auth_blocked（待重扫）", AccountCloudSave.Status.State + " err=" + AccountCloudSave.Status.LastErrorCode);
            int postsBeforeStorm = fakeS4.Posts;
            int refreshBeforeStorm = socialRefresh;
            AccountCloudSave.Tick(0.016f);        // GET 正常 → 本地脏 → POST 仍 401 → 新代次确认仍被拒 ⇒ 有界停止
            Check(fakeS4.Posts == postsBeforeStorm + 1 && fakeS4.Rev == 2, "J21 新凭据重试上传仍 401（只多试 1 次，rev 不变）", "posts=" + fakeS4.Posts + " rev=" + fakeS4.Rev);
            Check(socialRefresh == refreshBeforeStorm && AccountSessionController.CloudTransport401Recoveries == 2, "J22 刷新成功后的再次 401 不再发起 Refresh（无风暴）", "refresh=" + socialRefresh + " rec=" + AccountSessionController.CloudTransport401Recoveries);
            Check(AccountSessionController.CloudSessionState == "relogin_required" && AccountSessionController.TransportAuthExhausted && AccountSessionController.CloudSessionReason == "transport_401_persistent", "J23 有界停止 ⇒ relogin_required（transport_401_persistent）", AccountSessionController.CloudSessionState + " / " + AccountSessionController.CloudSessionReason);
            Check(AccountSessionController.UiConnectionHint.IndexOf("重新登录", StringComparison.Ordinal) >= 0 && AccountIdentityStore.IsLoggedIn && AccountIdentityStore.AccountPid == pid, "J24 提示引导重新登录；产品身份/本地档仍保留", AccountSessionController.UiConnectionHint);
            Check(!SocialCloudTokenStore.Exists && !SocialCloudRuntime.Status.IsCloudOnline, "J25 停止自动恢复时清除失效令牌并让运行时离线");
            Check(ReadFile(prof, "WarpforgeSave/CosmeticData.json").IndexOf("S4_401_KEEP_2", StringComparison.Ordinal) >= 0, "J26 有界停止不丢本地脏档（dirty2 仍在磁盘）");
            int postsAtStop = fakeS4.Posts, refreshAtStop = socialRefresh;
            for (int i = 0; i < 6; i++) { AccountCloudSave.AdvanceForTest(50000); AccountCloudSave.Tick(0.016f); }
            Check(fakeS4.Posts == postsAtStop && socialRefresh == refreshAtStop && AccountCloudSave.Status.State == "auth_blocked" && AccountSessionController.CloudSessionState == "relogin_required",
                  "J27 relogin_required 后多次泵拍/时间推进：零新 POST、零 Refresh、状态不回 auth_blocked 自动重试循环", "posts+" + (fakeS4.Posts - postsAtStop) + " refresh+" + (socialRefresh - refreshAtStop) + " cloudState=" + AccountCloudSave.Status.State + " state=" + AccountSessionController.CloudSessionState);
            D4BundleVerifyResult vCloud = D4CloudBundle.UnpackAndVerify(fakeS4.Core, D4CloudPolicy.BundleCore, pid);
            Check(vCloud.Ok && fakeS4.Rev == 2 && Encoding.UTF8.GetString(vCloud.Files["WarpforgeSave/CosmeticData.json"]).IndexOf("S4_401_KEEP_2", StringComparison.Ordinal) < 0, "J28 服务端云档仍停在上一次成功 rev2（未伪写新脏档）");

            SocialCloudTokenStore.Delete();
            AccountSessionController.ResetForTest(); SocialCloudRuntime.ResetForTest(); AccountCloudSave.ResetForTest();
            SaveRoot.ProductProfilesForTest = oldForce;
            SaveRoot.ResetProfileBindingForTest(); AccountIdentityStore.ResetCacheForTest();
            AccountIdentityStore.RootOverrideForTest = null;
            RemoveDir(root);
        }

        // ============================================================ H. A→B 直换与失败回滚

        static void TestDirectSwitchAndRollback(string tmp)
        {
            Section("H. A→B 直换（不经游客）：运行时释放/失败回滚/AcceptLogin 拒绝回滚保管箱/成功隔离");
            string root = Path.Combine(tmp, "switch");
            Directory.CreateDirectory(root);
            string pidA = "OFFLINE4690000051", pidB = "OFFLINE4690000052";
            string nameA = "甲账号", nameB = "乙账号";
            string dirA = Path.Combine(root, "profiles", "acct-" + pidA);
            string dirB = Path.Combine(root, "profiles", "acct-" + pidB);
            Directory.CreateDirectory(dirA); Directory.CreateDirectory(dirB);
            WriteFile(dirA, "WarpforgeDecks.json", "A_DECK_ONLY_469");
            WriteFile(dirA, "WarpforgeSave/_ours_CardProgress.json", "{\"a\":1,\"dirty\":\"A_DIRTY_SENTINEL\"}");
            WriteFile(dirB, "WarpforgeDecks.json", "B_DECK_ONLY_469");

            bool oldForce = SaveRoot.ProductProfilesForTest;
            SaveRoot.ProductProfilesForTest = true;
            AccountSessionController.ResetForTest(); SocialCloudRuntime.ResetForTest(); AccountCloudSave.ResetForTest();
            AccountIdentityStore.RootOverrideForTest = root;
            AccountIdentityStore.ResetCacheForTest(); SaveRoot.ResetProfileBindingForTest();
            Check(AccountIdentityStore.WriteForTest(root, true, pidA, nameA), "H1 预置产品身份 = 账号 A");
            Check(SocialCloudTokenStore.Save(pidA, "tok-A-1", nameA, ""), "H2 A 的 DPAPI 令牌在保管箱");

            var fake = new FakeSocialTransport();
            fake.Handler = delegate(string op, string sess, int n)
            {
                if (op == "account.login")
                {
                    // 只有运行时不在线时才会走到这里（在线会被 already_online 本地拒绝）；B 登录成功安装新会话。
                    return FakeSocialTransport.Ok(FakeSocialTransport.AuthOk(pidB, nameB, "tok-B-1"));
                }
                if (op == "account.refresh")
                {
                    if (sess == "tok-A-1" || sess == "tok-A-2") return FakeSocialTransport.Ok(FakeSocialTransport.AuthOk(pidA, nameA, sess == "tok-A-1" ? "tok-A-2" : "tok-A-3"));
                    if (sess == "tok-B-1") return FakeSocialTransport.Ok(FakeSocialTransport.AuthOk(pidB, nameB, "tok-B-2"));
                    return FakeSocialTransport.Json(401, FakeSocialTransport.Unauthorized("session_expired"));
                }
                return FakeSocialTransport.Ok("{\"ok\":true}");
            };
            SocialCloudRuntime.InstallForTest(CfgForTest(), fake, "unit-dev");
            AccountSessionController.RecoveryEnabledForTest = true;
            long clock = 2000000000L;
            AccountSessionController.NowMsForTest = delegate { return clock; };
            AccountSessionController.ProfileNameApplierForTest = delegate(string cur, string pick) { };

            Check(SocialCloudRuntime.RestoreSessionFromVault("tok-A-1", pidA, nameA, ""), "H3 运行时在线 = 账号 A");
            AccountSessionController.CloudSessionState = "online";
            Check(SocialCloudRuntime.Mode == SocialCloudMode.OnlineRegistered, "H4 运行时态 = OnlineRegistered");

            // 旧行为证据：在线态直接 Login 会被本地 already_online 拒绝
            SocialCloudResult direct1 = null;
            SocialCloudRuntime.Login(nameB, "secret123", delegate(SocialCloudResult r) { direct1 = r; });
            Check(direct1 != null && !direct1.Success && direct1.Code == SocialCloudCodes.AlreadyOnline, "H5 旧行为：在线态直接 Login 被 already_online 拒绝（所以需要先释放 A 的运行时态）", direct1 == null ? "null" : direct1.Code);

            // ---- 直换失败：释放 A → 登录 B（运行时会话=B）→ 预取/提交失败 → 回滚还原 A ----
            bool released = AccountSessionController.BeginDirectAccountSwitch();
            Check(released && AccountSessionController.HasPendingDirectSwitch, "H6 BeginDirectAccountSwitch：释放 A 的运行时会话");
            Check(!SocialCloudRuntime.Status.IsCloudOnline && SocialCloudRuntime.Mode == SocialCloudMode.OfflineGuest, "H7 只释放云会话：运行时离线", SocialCloudRuntime.Mode.ToString());
            Check(AccountIdentityStore.IsLoggedIn && AccountIdentityStore.AccountPid == pidA && AccountSessionController.ActiveKey == "acct-" + pidA, "H8 产品身份仍是 A（未经过游客档、未写 identity）");
            SocialCloudTokenSnapshot vaultDuring = SocialCloudTokenStore.Load(pidA);
            Check(vaultDuring != null && vaultDuring.token == "tok-A-1", "H9 切号进行中 A 的保管箱令牌原样保留");
            Check(ReadFile(dirA, "WarpforgeDecks.json") == "A_DECK_ONLY_469" && ReadFile(dirB, "WarpforgeDecks.json") == "B_DECK_ONLY_469", "H10 两档本地文件互不可见/未被改动");

            SocialCloudResult loginB = null;
            SocialCloudRuntime.Login(nameB, "secret123", delegate(SocialCloudResult r) { loginB = r; });
            Check(loginB != null && loginB.Success && loginB.Pid == pidB && SocialCloudRuntime.Mode == SocialCloudMode.OnlineRegistered, "H11 释放后可直接登录 B（不再 already_online/busy）", loginB == null ? "null" : (loginB.Code + "/" + loginB.ModeName));

            bool rollbackOk = false;
            AccountSessionController.RollbackDirectAccountSwitch(delegate(bool ok) { rollbackOk = ok; });
            Check(rollbackOk && SocialCloudRuntime.Status.IsCloudOnline && SocialCloudRuntime.Status.Pid == pidA, "H12 新账号失败回滚：A 的运行时云会话还原在线", "ok=" + rollbackOk + " pid=" + SocialCloudRuntime.Status.Pid + " mode=" + SocialCloudRuntime.Mode);
            SocialCloudTokenSnapshot vaultAfterRb = SocialCloudTokenStore.Load(pidA);
            Check(vaultAfterRb != null && vaultAfterRb.token == "tok-A-2", "H13 回滚后 A 的会话经 Refresh 轮换，保管箱 = 新令牌（不是 B 的）", vaultAfterRb == null ? "null" : ("len=" + vaultAfterRb.token.Length + " isA2=" + (vaultAfterRb.token == "tok-A-2")));
            Check(!AccountSessionController.HasPendingDirectSwitch && AccountIdentityStore.AccountPid == pidA, "H14 回滚后暂存清空、产品身份仍 A");
            Check(ReadFile(dirA, "WarpforgeSave/_ours_CardProgress.json").IndexOf("A_DIRTY_SENTINEL", StringComparison.Ordinal) >= 0, "H15 切号失败后 A 的本地脏档原样保留");

            // ---- AcceptLogin 提交被闸拒绝 → 旧账号保管箱令牌回滚（旧码会 Delete 把 A 令牌一起删掉） ----
            Check(SocialCloudRuntime.Mode == SocialCloudMode.OnlineRegistered && SocialCloudRuntime.Status.Pid == pidA, "H16 当前运行时在线 A（准备再次直换）");
            Check(AccountSessionController.BeginDirectAccountSwitch(), "H17 再次释放 A");
            SocialCloudResult loginB2 = null;
            SocialCloudRuntime.Login(nameB, "secret123", delegate(SocialCloudResult r) { loginB2 = r; });
            Check(loginB2 != null && loginB2.Success && loginB2.Pid == pidB, "H18 再次登录 B 成功（待提交）");
            AccountSessionController.BeforeProfileCommit = delegate(string from, string to) { return "unit-veto"; };
            string err = "";
            AccountLoginOutcome outcomeVeto = AccountSessionController.AcceptLogin(loginB2, nameB, out err);
            AccountSessionController.BeforeProfileCommit = null;
            Check(outcomeVeto == AccountLoginOutcome.Failed && err == "unit-veto", "H19 提交闸拒绝 ⇒ AcceptLogin Failed", outcomeVeto + " / " + err);
            Check(AccountIdentityStore.IsLoggedIn && AccountIdentityStore.AccountPid == pidA, "H20 提交失败后身份仍 A");
            SocialCloudTokenSnapshot vaultVeto = SocialCloudTokenStore.Load(pidA);
            Check(vaultVeto != null && vaultVeto.token == "tok-A-2", "H21 提交失败后 A 的保管箱令牌被还原（未被 B 覆盖、也未被删）", vaultVeto == null ? "null" : ("isA=" + (vaultVeto.token == "tok-A-2")));
            TokenLoadStatus stB; SocialCloudTokenSnapshot snapB = SocialCloudTokenStore.LoadDetailed(pidB, out stB);
            Check(snapB == null, "H22 保管箱未留下 B 的令牌", stB.ToString());
            Check(AccountSessionController.HasPendingDirectSwitch && AccountIdentityStore.AccountPid == pidA, "H23 提交失败后暂存仍在内存（由设置层回滚还原 A），产品身份未动");

            // ---- 提交成功：A→B 全量隔离 ----
            AccountSessionController.ClearDirectAccountSwitch();
            SocialCloudResult loginB3 = null;
            SocialCloudRuntime.Login(nameB, "secret123", delegate(SocialCloudResult r) { loginB3 = r; });
            Check(loginB3 != null && loginB3.Success && loginB3.Pid == pidB, "H24 重新登录 B（运行时在线 B，待 AcceptLogin）");
            string err2 = "";
            AccountLoginOutcome outcomeOk = AccountSessionController.AcceptLogin(loginB3, nameB, out err2);
            Check(outcomeOk == AccountLoginOutcome.HotUpdated && string.IsNullOrEmpty(err2), "H25 AcceptLogin 提交成功（Editor 自检不拉起进程 ⇒ HotUpdated）", outcomeOk + " / " + err2);
            Check(AccountIdentityStore.IsLoggedIn && AccountIdentityStore.AccountPid == pidB && AccountIdentityStore.AccountName == nameB, "H26 产品身份已切到 B（gen 递增写盘）");
            SocialCloudTokenSnapshot vaultB = SocialCloudTokenStore.Load(pidB);
            TokenLoadStatus stA2; SocialCloudTokenSnapshot snapA2 = SocialCloudTokenStore.LoadDetailed(pidA, out stA2);
            Check(vaultB != null && vaultB.token == "tok-B-1", "H27 保管箱现在只保管 B 的令牌", vaultB == null ? "null" : "ok");
            Check(snapA2 == null, "H28 保管箱不再能读出 A 的令牌（单账号保管）", stA2.ToString());
            AccountIdentityStore.ResetCacheForTest(); SaveRoot.ResetProfileBindingForTest();
            string pathB = SaveRoot.Path;
            Check(string.Equals(Path.GetFullPath(pathB), Path.GetFullPath(dirB), StringComparison.OrdinalIgnoreCase), "H29 新进程根绑定到 profiles/acct-B", pathB);
            Check(ReadFile(pathB, "WarpforgeDecks.json") == "B_DECK_ONLY_469", "H30 B 档读到自己的卡组，不含 A 的内容");
            Check(ReadFile(dirA, "WarpforgeDecks.json") == "A_DECK_ONLY_469" && ReadFile(dirA, "WarpforgeSave/_ours_CardProgress.json").IndexOf("A_DIRTY_SENTINEL", StringComparison.Ordinal) >= 0, "H31 A 的本地档/未上传进度原样保留");
            Check(!File.Exists(Path.Combine(dirB, "WarpforgeSave", "_ours_CardProgress.json")), "H32 B 档不继承 A 的进度文件");
            Check(AccountCloudSave.Status.Pid == "" && AccountCloudSave.Status.State != "clean", "H33 新进程云存档状态尚未认领任何账号（不残留 A 的同步上下文）", AccountCloudSave.Status.State + " pid=" + AccountCloudSave.Status.Pid);

            // ⛔ 顺序：先在最内层临时根里删保管箱副本（RootOverride 指向 tmp），再恢复真实根解析，绝不碰真实存档根。
            SocialCloudTokenStore.Delete();
            AccountSessionController.ResetForTest(); SocialCloudRuntime.ResetForTest(); AccountCloudSave.ResetForTest();
            SaveRoot.ProductProfilesForTest = oldForce;
            SaveRoot.ResetProfileBindingForTest(); AccountIdentityStore.ResetCacheForTest();
            AccountIdentityStore.RootOverrideForTest = null;
            RemoveDir(root);
        }
    }
}
