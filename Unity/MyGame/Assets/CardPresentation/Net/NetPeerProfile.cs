// NetPeerProfile.cs — 🔶 自己设计（非原版）：P2P 可选的「公开外观档案」schema v1（纯展示装饰）
//
// 为什么要有它：原版对手档案（姓名 / 称号 / 头像 / 头像框 / 联盟）由官方 PlayFab 对战服务下发；
// 我们的 P2P 直连握手只带 `MsgProof.name`，远端称号/头像/边框此前只能靠本地种子近似。
// 这里补一条**可选**旁路：握手成功后，两端各把自己**公开的**外观选择报给对面，供对手档案面板展示。
//
// 🔴 红线（改本文件前先读）：
//   · 只收公开外观：`schema / name / avatarId / titleId / borderId` 五格，⛔ 不收 pid / token / 设备号 / 存档；
//   · **纯装饰、非身份**：不作为授权/认人依据，⛔ 不进 `Fingerprint` / `StateHash` / 动作流；
//   · 对端可控：`TryParse` 是唯一入口（大小上限 2 KB、schema 只认 v1、缺名字拒收、控制字符清洗、id 只认安全字符）；
//     失败 ⇒ `false`（调用方当作「未提供」），⛔ 不抛异常；
//   · 旧对端不认识 `NetKind.PeerProfile`：只是多收到一个不认识的 kind（出声丢掉、不连线、不改握手/名字/对局）。
//
// 线上编码：`NetKind.PeerProfile` 的载荷 = `MsgPeerProfile { json = <本文件的 DTO JSON> }`（两层 JSON，
// 同 `MsgDeck.deckJson` / `MsgResume.actionsJson` 的既有写法）。DTO 的字段名就是 wire 键名：
//   {"schema":"wf.peer.profile.v1","name":"...","avatarId":"...","titleId":"...","borderId":"..."}
// · `avatarId/titleId/borderId` 缺省或非法 ⇒ **整键省略**（发送侧手写这五个键、不写多余字段；对端缺键/空串/非法 ⇒ 解析后归一成 null = 不知道/未提供）；
// · `name` 必填（清洗后 1..25 个 UTF-16 码元）；`schema` 必须逐字等于 <see cref="SchemaV1"/>。
using System;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace CardPresentation.Net
{
    /// <summary>🔶 自己设计（非原版）：P2P 公开外观档案 DTO（schema v1）。字段名 = wire 键名，⛔ 别改名。</summary>
    [Serializable]
    public class NetPeerProfile
    {
        /// <summary>唯一认识的 schema 值（v1）。未知/缺省 ⇒ `TryParse` 拒收（不做跨版本猜测）。</summary>
        public const string SchemaV1 = "wf.peer.profile.v1";
        /// <summary>整份档案 JSON 的 UTF-8 字节上限（2 KB）。超过 ⇒ 拒收。</summary>
        public const int MaxJsonBytes = 2048;
        /// <summary>显示名上限，与握手名的上限同值（`NetProtocol.MaxPeerNameChars` = 25）。</summary>
        public const int MaxNameChars = NetProtocol.MaxPeerNameChars;
        /// <summary>外观 id 上限（本机外观表里的 id 全是 32 位 hex；留到 64 只为将来）。</summary>
        public const int MaxIdChars = 64;

        /// <summary>schema 标识，恒为 <see cref="SchemaV1"/>。</summary>
        public string schema;
        /// <summary>公开显示名（必填；清洗过控制字符、≤ 25）。</summary>
        public string name;
        /// <summary>头像 id（本机 `ProfileData.Avatars[].Id`）；null/缺省 = 未提供或非法被丢。</summary>
        public string avatarId;
        /// <summary>称号 id（本机 `ProfileData.Titles[].Id`）；null/缺省 = 未提供或非法被丢。</summary>
        public string titleId;
        /// <summary>头像框 id（本机 `ProfileData.Borders[].id`）；null/缺省 = 未提供或非法被丢。</summary>
        public string borderId;

        /// <summary>🔶 自己设计（非原版）：读本机公开外观生成档案。**只在主线程调**（读 `ProfileData` ⇒ 可能碰存档/Resources）。
        /// <para>逐格独立 try/catch：某一格读失败只把那一格留空（`null`），⛔ 不抛、不连累其它格。
        /// 本机没选称号（`TitleIndex &lt; 0`）/下标越界 ⇒ `titleId = null`。名字清洗后为空 ⇒ `name = null`
        /// （随后 `TryToJson` 会拒发 ⇒ 对面当作「未提供」）。</para>
        /// <para>⚠️ 这里只读 `ProfileData` 的**公开选中态**，不读任何账号/存档私有字段。</para></summary>
        public static NetPeerProfile FromLocalProfile()
        {
            var p = new NetPeerProfile { schema = SchemaV1 };
            try
            {
                p.name = SanitizeName(ProfileData.PlayerName);
                if (p.name == null)
                    Debug.LogWarning("[Net][PeerProfile] 本机显示名为空（清洗后）⇒ 这次不带名字；档案不会被发送");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Net][PeerProfile] 读本机显示名失败 ⇒ name 留空（只影响外观档案，不影响握手）：" + e.Message);
            }
            try
            {
                int idx = ProfileData.AvatarIndex;
                var list = ProfileData.Avatars;
                if (list != null && idx >= 0 && idx < list.Count && list[idx] != null)
                    p.avatarId = SafeIdOrNull(list[idx].Id);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Net][PeerProfile] 读本机头像失败 ⇒ avatarId 留空（只影响外观档案）：" + e.Message);
            }
            try
            {
                int idx = ProfileData.TitleIndex;
                var list = ProfileData.Titles;
                if (idx >= 0 && list != null && idx < list.Count && list[idx] != null)
                    p.titleId = SafeIdOrNull(list[idx].Id);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Net][PeerProfile] 读本机称号失败 ⇒ titleId 留空（只影响外观档案）：" + e.Message);
            }
            try
            {
                var b = ProfileData.EquippedBorder;
                if (b != null) p.borderId = SafeIdOrNull(b.id);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Net][PeerProfile] 读本机头像框失败 ⇒ borderId 留空（只影响外观档案）：" + e.Message);
            }
            return p;
        }

        /// <summary>🔶 自己设计（非原版）：把一份档案规整后序列化成 schema v1 JSON（≤ 2 KB）。
        /// 缺名字 / schema 不是 v1 / 超上限 ⇒ 返回 false（`json = null`）。非法或缺省的 id 单格**省略整个键**（不连累整份）。
        /// <para>输出只有这五个白色名单键：`schema, name, avatarId?, titleId?, borderId?`（⛔ 绝无多余字段）；
        /// 字符串值自己转义（`"` `\` 与 &lt; 0x20 控制符走 `\uXXXX`），不依赖 `JsonUtility` 对 null 的输出口径。</para></summary>
        public static bool TryToJson(NetPeerProfile profile, out string json)
        {
            json = null;
            if (profile == null) return false;
            if (!string.Equals(profile.schema, SchemaV1, StringComparison.Ordinal)) return false;
            string nm = SanitizeName(profile.name);
            if (nm == null) return false;
            string avatarId = SafeIdOrNull(profile.avatarId);
            string titleId = SafeIdOrNull(profile.titleId);
            string borderId = SafeIdOrNull(profile.borderId);
            string s;
            try
            {
                var sb = new StringBuilder(160);
                sb.Append("{\"schema\":").Append(JsonQuote(SchemaV1));
                sb.Append(",\"name\":").Append(JsonQuote(nm));
                if (avatarId != null) sb.Append(",\"avatarId\":").Append(JsonQuote(avatarId));
                if (titleId != null) sb.Append(",\"titleId\":").Append(JsonQuote(titleId));
                if (borderId != null) sb.Append(",\"borderId\":").Append(JsonQuote(borderId));
                sb.Append('}');
                s = sb.ToString();
            }
            catch (Exception) { return false; }
            if (string.IsNullOrEmpty(s) || s.Length > MaxJsonBytes) return false;
            try { if (Encoding.UTF8.GetByteCount(s) > MaxJsonBytes) return false; }
            catch (Exception) { return false; }
            json = s;
            return true;
        }

        /// <summary>JSON 字符串字面量（含两端双引号）。输入已清洗（无控制/孤立代理项），这里再兜底转义。</summary>
        static string JsonQuote(string s)
        {
            var sb = new StringBuilder(s.Length + 2);
            sb.Append('"');
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }

        /// <summary>🔶 自己设计（非原版）：解析并校验对面发来的档案 JSON（**不可信输入**，⛔ 不抛异常）。
        /// <para>拒收：`null`/空白 · 超过 2 KB（UTF-8）· 不是 JSON 对象 / 畸形 · 未知或缺 schema · 缺名字（清洗后为空）。</para>
        /// <para>清洗：`name` 去掉控制字符 / 格式字符（含双向覆盖、零宽）/ 行段分隔符 / 孤立代理项 → Trim → 截到 ≤ 25 码元
        /// （不劈开代理对）；`avatarId/titleId/borderId` 只保留 `[A-Za-z0-9_-]{1,64}`，否则那一格丢弃为 null。
        /// 多出来的未知 JSON 字段被 `JsonUtility` 忽略（不保留、不展示、不入任何状态）。</para></summary>
        public static bool TryParse(string json, out NetPeerProfile profile)
        {
            profile = null;
            if (string.IsNullOrEmpty(json)) return false;
            if (json.Length > MaxJsonBytes) return false;      // UTF-8 字节数 ≥ UTF-16 码元数 ⇒ 先挡明显超限
            string s = json.Trim();
            if (!LooksLikeSingleJsonObject(s)) return false;
            try { if (Encoding.UTF8.GetByteCount(s) > MaxJsonBytes) return false; }
            catch (Exception) { return false; }
            NetPeerProfile raw;
            try { raw = JsonUtility.FromJson<NetPeerProfile>(s); }
            catch (Exception) { return false; }
            if (raw == null) return false;
            if (!string.Equals(raw.schema, SchemaV1, StringComparison.Ordinal)) return false;
            string nm = SanitizeName(raw.name);
            if (nm == null) return false;
            raw.schema = SchemaV1;
            raw.name = nm;
            raw.avatarId = SafeIdOrNull(raw.avatarId);
            raw.titleId = SafeIdOrNull(raw.titleId);
            raw.borderId = SafeIdOrNull(raw.borderId);
            profile = raw;
            return true;
        }

        /// <summary>清洗显示名：去控制/格式/行段分隔符、去孤立代理项 → Trim → 截到 <see cref="MaxNameChars"/>。
        /// 结果为空 ⇒ `null`（= 缺名字）。公开给断言/将来别的展示面复用（规则只此一份）。</summary>
        public static string SanitizeName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return null;
            StringBuilder sb = null;
            for (int i = 0; i < raw.Length;)
            {
                char c = raw[i];
                bool pair = char.IsHighSurrogate(c) && i + 1 < raw.Length && char.IsLowSurrogate(raw[i + 1]);
                if (!pair && char.IsSurrogate(c)) { i++; continue; }     // 孤立代理项：不是合法文本，丢
                int width = pair ? 2 : 1;
                UnicodeCategory cat;
                try { cat = CharUnicodeInfo.GetUnicodeCategory(raw, i); }
                catch (Exception) { cat = UnicodeCategory.OtherNotAssigned; }
                bool drop = cat == UnicodeCategory.Control || cat == UnicodeCategory.Format
                         || cat == UnicodeCategory.LineSeparator || cat == UnicodeCategory.ParagraphSeparator
                         || cat == UnicodeCategory.Surrogate;
                if (!drop)
                {
                    if (sb == null) sb = new StringBuilder(raw.Length);
                    sb.Append(raw, i, width);
                }
                i += width;
            }
            if (sb == null) return null;
            string t = sb.ToString().Trim();
            if (t.Length == 0) return null;
            if (t.Length > MaxNameChars)
            {
                int cut = MaxNameChars;
                if (char.IsHighSurrogate(t[cut - 1]) && char.IsLowSurrogate(t[cut])) cut--;   // 不劈开代理对
                t = cut > 0 ? t.Substring(0, cut).TrimEnd() : "";
            }
            return t.Length == 0 ? null : t;
        }

        /// <summary>外观 id 是否安全：非空、长度 ≤ <see cref="MaxIdChars"/>、只含 `A-Z a-z 0-9 _ -`。
        /// （本机真实 id：头像/称号/边框全是 32 位小写 hex，全部落在这一档。）</summary>
        public static bool IsSafeId(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length > MaxIdChars) return false;
            for (int i = 0; i < id.Length; i++)
            {
                char c = id[i];
                bool ok = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-';
                if (!ok) return false;
            }
            return true;
        }

        static string SafeIdOrNull(string id)
        {
            return IsSafeId(id) ? id : null;
        }

        /// <summary>轻量结构闸：必须是以 `{` 开头、以 `}` 结尾的**单个**对象（字符串里的括号不计数；不许尾随垃圾/未闭合串）。
        /// 只挡「JsonUtility 可能宽容接受的畸形」，语义校验仍由 `FromJson` + 字段检查完成。</summary>
        static bool LooksLikeSingleJsonObject(string s)
        {
            if (s == null || s.Length < 2 || s[0] != '{' || s[s.Length - 1] != '}') return false;
            int depth = 0; bool inStr = false, esc = false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (inStr)
                {
                    if (esc) { esc = false; continue; }
                    if (c == '\\') { esc = true; continue; }
                    if (c == '"') inStr = false;
                    continue;
                }
                if (c == '"') { inStr = true; continue; }
                if (c == '{') { depth++; continue; }
                if (c == '}')
                {
                    depth--;
                    if (depth < 0) return false;
                    if (depth == 0 && i != s.Length - 1) return false;   // 外层对象提前闭合后面还有东西 ⇒ 畸形
                    continue;
                }
            }
            return depth == 0 && !inStr && !esc;
        }
    }
}
