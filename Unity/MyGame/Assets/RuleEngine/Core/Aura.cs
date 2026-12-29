// Aura.cs — 「光环」：卡面 `X have Y` 那一族（A7，2026-09-14）
//
// **它是什么**：`Adjacent units have Armour 1` · `Your other units have +2 Ranged Attack` ·
// `Friendly Vehicles have Flank` · `Enemies have Vulnerable 1` —— 给**一组单位挂一个持续加成**，
// 来源在场就有效、来源离场就没了。语义与结算形状的权威在
// `资料/常驻效果_数据与设计.md` §八（**别在这儿抄第二份**），本文件只管**把句子认下来**。
//
// **为什么单开一个文件**（而不是塞进 `EffectText` / 做成一条 op）：
//   · 光环**不是一条「结算得了的效果」** —— 它没有触发时机，是**状态的生命周期**（谁在什么时候收回）。
//     做成 op 的话，打出这张单位卡时会去「结算」它，那是把常驻当成一次性的。
//   · 所以形状照 **`CardDef.WhenTriggers`（事件层）** 与 **`MatchStaticBattleRule`（静态改战斗规则，
//     A5 批 4）**：本文件**只负责认句子 + 出数据**，`CardDef` 收到 `AuraSpecs` 上，
//     真正的读点在结算层（A7 第 3 步）。
//
// 🔴 **不产生 op、不进 `EffectDispatch`**（和 `costwhen` 那种「标记 op」**不同**）——
//   标记 op 是为了让战术卡「解析得出来、打得出去」；光环句**全在单位卡/督军卡上**
//   （全池实测 30 张，`[tactic]`/`[defence]` **0 张**），而单位卡**不经过 `IsFullyParsed` 那三道闸**
//   （三处消费点都带 `c.Type == "tactic"`）⇒ **没有「必须让它解析得出来」的压力**，
//   硬造一条 op 只会给结算层添一条永远空跑的动词。
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace RuleEngine
{
    /// <summary>
    /// 一条光环：**谁**（<see cref="Filter"/> / <see cref="Adjacent"/> / <see cref="Enemy"/>）
    /// **得到什么**（<see cref="Payload"/>）。由 <see cref="Auras.TryParse"/> 产出。
    /// </summary>
    public class AuraSpec
    {
        /// <summary>锚点原文（`adjacent` / `your other` / `friendly` / `enemies` …）—— 日志要打人话</summary>
        public string Head;

        /// <summary>
        /// **相邻型**（`Adjacent units have X`，9 张）—— 作用在**来源自己那一方**的左右紧邻格上。
        ///
        /// 出处：原版 `BattleManager.GetAdjacentUnits` 按**所属方**取那一方行内的左右格 ⇒ **不跨排**、
        /// **只作用于己方相邻格**（原版 `GetAdjacentUnits` 的调用点只传自己的棋盘）。
        /// ⚠️ 「谁算相邻」**只读** <see cref="BoardSpec.AdjacentSlots"/>（全仓唯一判据），别在这儿另写。
        /// ⚠️ 相邻型**天然不含自己** —— `AdjacentSlots` 本来就不含自己这一格
        /// （2026-09-14 用户拍板：`Makari the Grot` **不吃自己的光环**，与现状一致，不用改）。
        /// </summary>
        public bool Adjacent;

        /// <summary>作用在**敌方**（`Enemies have Vulnerable 1` / `Enemy troops have -2 Attack`）。
        /// 假 = 己方（`friendly` / `your` / `your other` / `other friendly`）。</summary>
        public bool Enemy;

        /// <summary>
        /// 卡面写了 **`other`** ⇒ **排除光环来源自己**（`Your other units …` / `Other friendly units …`）。
        ///
        /// ⚠️ 只有**写出来**才算 —— `Friendly Vehicles have …` 是不排除的（`Iron Priest` 不是 Vehicle，
        /// 实测也撞不上；但**别把「没写」猜成「排除」**，那是两回事）。
        /// ⚠️ 和 <see cref="Adjacent"/> 的区别：相邻型靠「相邻格不含自己」天然排除，
        /// `other` 是靠**筛选条件**排除 —— 结算层两处都要判。
        /// </summary>
        public bool ExcludeSelf;

        /// <summary>
        /// **筛选条件**（兵种 / 关键词 / 卡名）—— 直接复用 <see cref="CardCriteria"/>，
        /// 那是全仓的「这类效果作用在哪种卡上」（部署时给 / 持续改费已经在用）。
        /// ⚠️ **别在光环里另写一套筛选**：`SubjectOf` 那条「先是兵种词、不是就按卡名」的判据已经有一份。
        /// </summary>
        public CardCriteria Filter;

        /// <summary>
        /// 载荷原文（`Armour 1` / `+2 Ranged Attack` / `Flank` / `Invulnerable during your turn`）。
        /// **解释交给 <see cref="GivePayload.Parse"/>**（和 `give`/`gain` 同一张词表），
        /// 本文件**只做完整性检查**，不另解释一遍。
        /// </summary>
        public string Payload;

        /// <summary>
        /// 载荷里的**时长限定**：`during your turn` ⇒ <c>"duringyourturn"</c>；空 = 不限。
        ///
        /// 实测 1 处：`Friendly units with Pack have Invulnerable during your turn`（`Fyrri Askar`）。
        /// 🔴 **它不是废话** —— 飞行/无敌只在自己回合有效，剥掉就变成「永久」，是**静默放宽**。
        /// ⚠️ 和 <see cref="EffectOp.Duration"/> 的三个取值（`""` / `turn` / `nextturn`）**不是一套**：
        /// 那个说的是「这条效果到什么时候撤」，这个说的是「光环**什么时候亮**」。
        /// </summary>
        public string Duration;

        /// <summary>
        /// 卡面把**费用**和属性写在同一条光环里时，费用那半的值：
        /// `Other friendly Daemons **cost 2 less** and have +2 [attack]` ⇒ <c>2</c>（0 = 没有这半）。
        ///
        /// 🔴 实测**两张**（不是一张）：`Winged Daemon Prince`（-2）·
        /// `Beastboss on Squigosaur`（`Friendly Beasts cost 1 less and have Slay: …`，-1）。
        /// ⚠️ `资料/单位卡desc与光环_批次划分.md` §6.4 原来写「29 张里唯一一条费用+属性合体」——
        ///    **错**，那是照 §三 的表抄的，而那张表漏了 `Beastboss on Squigosaur`。
        ///    实据：`_tmp_view/aura_dryrun.txt` A) 栏（全池正则干跑）+ 逐卡核对**两条独立路径都收敛到 2 张**。
        ///
        /// ⚠️ 费用那半若已被「持续改费」层吃掉（`RuleCore.CostOf`），**属性那半别重复计**。
        /// </summary>
        public int CostLess;

        /// <summary>原句（日志与卡面用 —— 保留原文才好排查「到底写了什么」）</summary>
        public string Source;

        /// <summary>
        /// **自指型**：卡面说的是**这张卡自己**（`Has Flying during your turn` / `Flying during your turn`）。
        ///
        /// 🆕 2026-09-14 A7（「一回合到期」那一族并进来的）。实测**督军 3 处**（全在 hero 卡上）。
        /// 它和同族的光环**是同一件事**：一条**只在拥有者回合有效**的持续加成 ⇒
        /// 只是「筛出来的对象」退化成**只有自己**，所以用 <see cref="Duration"/> 那一套时长限定就够了。
        /// ⚠️ 写成 `X have Y` 的**主语是自己的**那种不存在 —— 卡面就是裸的 `Has Flying …`。
        /// </summary>
        public bool Self;

        /// <summary>
        /// **改残骸寿命**（`Adjacent Remnants do not disappear at the end of your turn`，
        /// 全池 **1 张**：`Nemesor Zahndrekh`，Necron 督军）。
        ///
        /// ⚠️ **它不是属性、也不是关键词** —— 载荷那一套（`GivePayload`）对它完全不适用
        /// （卡面连 `have` 都没有），所以单开一栏，由 `Recompose` 直接置
        /// <see cref="UnitState.AuraRemnantStay"/>，读点在 `RuleCore.DestroyRemnants`。
        /// ⚠️ 卡面写的是 `Adjacent **Remnants**`，但 `Remnants` **不是兵种词**（残骸是**状态**不是卡种）
        /// ⇒ 不需要筛选条件：那个标记**只在残骸身上被读**（`DestroyRemnants` 本来就只扫残骸）。
        /// </summary>
        public bool RemnantStay;

        public override string ToString()
        {
            if (RemnantStay) return "相邻残骸**不在回合结束时消失**";
            string who = Self ? "自己" : (Adjacent ? "相邻格" : (Enemy ? "敌方" : "己方"));
            if (!Self && Filter != null && !Filter.IsEmpty) who += "·" + Filter;
            if (ExcludeSelf) who += "·排除自己";
            string pay = Payload;
            // ⚠️ `A1458` 起 `CostLess` 可以**单独成立**（卡面 `Your troops cost 1 less` 没有载荷）
            //    ⇒ 载荷为空时不能再拼那句 `费用 -N 且 `（会打印成 `费用 -1 且 `，像半句话）。
            if (CostLess > 0)
                pay = string.IsNullOrEmpty(pay) ? $"费用 -{CostLess}" : $"费用 -{CostLess} 且 " + pay;
            if (Duration == "duringyourturn") pay += "（只在拥有者回合）";
            return who + " 得到 " + pay;
        }
    }

    /// <summary>
    /// 光环句的**认句判据**（全仓只此一处）。
    ///
    /// 🔑 **锚定必须精确**：这一族以 `&lt;锚点词> … have/has &lt;载荷>` 为形，但它**跟两类句子长得极像**，
    /// 必须一条都不吃：
    ///   · **条件从句**：`If it has Flying, deal 6 damage instead` ·
    ///     `If the target has Armour, deal 8 damage instead`（全池 6 处）
    ///   · **时长限定的裸关键词**：`Has Flying during your turn`（督军 2 处，A7 第 5 步那一族）
    ///   ⇒ 所以判据是 **`^` 锚定 + 锚点词白名单**，不是「含 `have`」。
    ///   实测（`_tmp_view/aura_dryrun.txt` D 栏）：上面两类**一条都没被吃掉**。
    ///   ⚠️ 放宽锚点词前**先跑 `Unity/工具/aura_dryrun.py`**（把这几条正则拿全卡池跑一遍，
    ///      看有没有从句子中间被吃掉的；⚠️ 它和本文件的正则是**两份**，改这边要同步改它）。
    /// </summary>
    public static class Auras
    {
        /// <summary>锚点词白名单 —— **只有这 7 个**（实测全池 30 张只用到这 7 个）。</summary>
        const string Heads = @"adjacent|your other|other friendly|friendly|your|enemy|enemies";

        /// <summary>
        /// **费用 + 属性合体**那条路：`&lt;锚点> &lt;主语> cost(s) N less and have &lt;载荷>`（2 张）。
        /// ⚠️ 必须**先**试它 —— 不然 `Friendly Beasts cost 1 less and have Slay: …` 的「主语」
        ///    会被当成 `Beasts cost 1 less and`（多出来的一截进了筛选条件，静默筛错）。
        /// </summary>
        static readonly Regex ReCostCombo = new Regex(
            @"^(?<head>" + Heads + @")\s+(?<subject>.+?)\s+costs?\s+(?<n>\d+)\s+(?:less|more)\s+and\s+have\s+(?<payload>.+)$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <summary>
        /// 🆕 **`A1458`：只有费用那半、连 `have` 都没有**的形状 ——
        /// `&lt;锚点> &lt;主语> cost(s) N less`，**整句到底**。
        ///
        /// 实测全池 **7 句 / 7 张**（全是 `unit`，⛔ 不是 12 张 —— 台账上那 12 张是旧口径，
        /// 见 `资料/普查产出_第二十一会话/E3_A1458.md`「那一族句子今天为什么一句都不发生」）：
        ///   `AM16 Minka Lesk`（`Friendly Infantry costs 1 less`）· `TAU25 Piranha`（`… Drones …`）·
        ///   `BL41 Venomcrawler`（`Your Stratagems cost 1 less`）· `TAU34 Aunshi Ethereal`（`… troops …`）·
        ///   `SW18 Hrolf the Ironhowl`（`… Beasts …`）· `GSC71 Atalan Leader`（`… Vehicles …`）·
        ///   `GSC36 Metamorph Leader`（`Your troops cost 1 less`）。
        ///
        /// 🔴 **它们原来一句都不发生**：`desc` 里解得出 `lowercost` op，而 `lowercost` 唯一的消费点
        /// 是 `PlayTactic`（战术卡打出那一瞬）⇒ **挂在单位卡上的这句没有任何一层会执行**
        /// （`Auras.TryParse` 的另两条正则都要求 `have`）—— 这是「静默不生效」，本工程红线。
        ///
        /// **为什么它该走光环层**：原版把这一族做成 `AbilityTrigger.WhileInPlay = 20` 的**常驻**能力
        /// （`RawCardScript__UpdateWhileInPlay.c` 触发 `0x14`/`0xf0`），效果是往**手牌**上挂一条
        /// `CardEffect.costChange`（`AbilityLogic__PlayAbility.c:1412/1431` → `BattleManager.AddHandEffect`
        /// → `PlayerHand__CheckEffectsOnNewCard.c:33` 按 `TargetCriteria` 筛），来源离场由
        /// `CardScript__RemoveBuffHandCostEffects.c` 整份撤；而 `EntityScript__get_CurrentCost.c`
        /// 现算 = 印价 + 那些 `costChange`。
        /// ⇒ **形状就是我们的光环**：来源在场就有效、离场就收回（`AuraSpec.CostLess` → `Recompose` ②
        /// 登记 `CostMod` → `RuleCore.CostOf` 每次现算）。
        /// </summary>
        static readonly Regex ReCostOnly = new Regex(
            @"^(?<head>" + Heads + @")\s+(?<subject>.+?)\s+costs?\s+(?<n>\d+)\s+less$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <summary>
        /// `ReCostOnly` 的**排除词**（判据见 <see cref="ReCostOnly"/> 那一段）——
        /// 卡面写 `next` / `this turn` / `for the rest of this battle` 的那种是**一次性降费**，
        /// 已经由 `EffectText.TryLowerCost` 的 ④/⑤ 支收成 `lowercost` op、`PlayTactic` 消费
        /// ⇒ **⛔ 光环这一层不收它**（两处登记同一条规则 = 迟早不一致，本仓红线）。
        ///
        /// 实测全池**多命中 6 句**（`ReCostOnly` 的形状检查是**先**过的，靠这一条排除）：`defence` 5 张
        /// —— `SAU66`（`Your next Stratagem costs 1 less`）· `GOF60`（`Your next Vehicle costs 2 less`）·
        /// `SOR63`（`Your next Infantry costs 2 less`）· `TL64`（`Your next troop this turn costs 2 less`）·
        /// `UM67`（`Your next card this turn costs 1 less`）—— 加 `tactic` 1 张
        /// `TL6`（`Your next troop this turn costs 1 less`）。
        /// ⇒ 这 6 句**一句都没被光环层收**（`Auras.TryParse` 对它们返回 false），
        ///   仍走 `EffectText` 的 ④/⑤ 支 + `PlayTactic`（**唯一消费点**，实测有效）。
        /// ⚠️ 另有一批（`TL57` / `GOF51` / `GSC63` / `TL62` / `TAU63` / `SAU57` …）**不以 `less` 结尾**
        /// （尾上挂着 `this turn` / `for the rest of this battle`）⇒ `ReCostOnly` 的 `$` 本来就失配，
        /// 走不到这一条闸。
        /// </summary>
        static readonly Regex ReCostOnlyOneShot = new Regex(
            @"\bnext\b|\bthis turn\b|\bfor the rest of this battle\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <summary>
        /// 标准形：`&lt;锚点> [主语] have|has &lt;载荷>`。
        /// ⚠️ **主语可以空** —— `Enemies have Vulnerable 1`（没有名词）。
        ///    要求「至少一个词」的正则会把这一张**整张漏掉**（2026-09-14 干跑第一版就是这么漏的）。
        /// </summary>
        static readonly Regex ReAura = new Regex(
            @"^(?<head>" + Heads + @")\s*(?<subject>.*?)\s*(?:have|has)\s+(?<payload>.+)$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <summary>载荷里的**时长限定**（`Invulnerable **during your turn**`）—— 摘出来、从载荷里删掉。</summary>
        static readonly Regex ReDuringTurn = new Regex(
            @"\s*\bduring\s+your\s+turn\b\s*$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <summary>
        /// **自指型**：`Has Flying during your turn` / `Flying during your turn`（督军 3 处）。
        /// 语义 = 「**这张卡自己**在拥有者回合里有 Flying」—— 见 <see cref="AuraSpec.Self"/>。
        /// ⚠️ **必须锚定 `^` 且吃满整句**：`Flying` 是个常见词，松一点会吃到正文里的飞行从句。
        /// </summary>
        static readonly Regex ReSelfTurn = new Regex(
            @"^(?:has\s+)?flying\s+during\s+your\s+turn$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <summary>
        /// **改残骸寿命**：`Adjacent Remnants do not disappear at the end of your turn`（1 张）。
        /// 见 <see cref="AuraSpec.RemnantStay"/>。
        /// </summary>
        static readonly Regex ReRemnantStay = new Regex(
            @"^adjacent\s+remnants?\s+do\s+not\s+disappear\s+at\s+the\s+end\s+of\s+your\s+turn$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <summary>
        /// **形状**：这一句是不是 `&lt;锚点词&gt; … have|has …`（含「费用 + 属性合体」那条，
        /// 以及 `A1458` 补的**只有费用那半**那条）。
        ///
        /// ⚠️ **只判形状、不判认不认得出** —— 这两件事在报表里要分开：
        /// 形状对、但载荷判不出来（卡面裸 `+N`）的句子**必须留在「不认识的句子」清单里**
        /// （宁可认不出，也别静默错一张）。判据与 <see cref="TryParse"/> **共用同一对正则**，
        /// 不另写一份。
        /// </summary>
        public static bool LooksLikeAura(string seg)
        {
            if (string.IsNullOrEmpty(seg)) return false;
            string s = seg.Trim();
            string t = s.TrimEnd('.').Trim();
            return ReCostCombo.IsMatch(s) || ReAura.IsMatch(s) || ReCostOnly.IsMatch(t)
                || ReRemnantStay.IsMatch(t) || ReSelfTurn.IsMatch(t);
        }

        /// <summary>
        /// 认一句光环。**认得出才返回 true** —— 认不出就让调用方如实报（红线：不许静默失败）。
        ///
        /// **四道闸，缺一不可**（任何一道不过 ⇒ 返回 false，句子照旧留在「完全不认识」清单里）：
        ///   ① 形状锚定（见类注释）
        ///   ② 主语解得出来（<see cref="SubjectFilters"/>）
        ///   ③ **载荷完整解释得了**（<see cref="PayloadUnderstood"/>）
        ///   ④ **没有裸 `+N` 载荷**（<see cref="BareSignedAmbiguous"/>）
        ///
        /// ⚠️ **`A1458` 那一档（只有费用、没有载荷）只走 ①②** —— 它连载荷都没有，
        ///    ③④ 无从谈起（见 `costOnly` 那一支的说明）。
        /// </summary>
        public static bool TryParse(string seg, out AuraSpec spec)
        {
            spec = null;
            if (string.IsNullOrEmpty(seg)) return false;
            string s = seg.Trim().TrimEnd('.').Trim();
            if (s.Length == 0) return false;

            // ---- 两种**特殊形状**先认（它们连 `have` 都没有，走不到下面的正则）----
            if (ReRemnantStay.IsMatch(s))
            {
                spec = new AuraSpec
                {
                    Head = "adjacent", Adjacent = true, RemnantStay = true,
                    Filter = new CardCriteria(), Source = s,
                };
                return true;
            }
            if (ReSelfTurn.IsMatch(s))
            {
                spec = new AuraSpec
                {
                    Head = "self", Self = true, Duration = "duringyourturn",
                    Payload = "Flying", Filter = new CardCriteria(), Source = s,
                };
                return true;
            }

            int costLess = 0;
            bool costOnly = false;
            Match m = ReCostCombo.Match(s);
            if (m.Success) costLess = int.Parse(m.Groups["n"].Value);
            else
            {
                // ---- 🆕 `A1458`：**只有费用那半、连 `have` 都没有**的那一档 ----
                //   `Your troops cost 1 less` —— 卡面不再往下写载荷。
                //   🔴 **`ReCostOnlyOneShot` 是必须的**：`Your **next** Stratagem costs 1 less`
                //      / `Your next troop **this turn** costs 2 less` 与它**只差一个词**，
                //      而那是**一次性**降费（`EffectText.TryLowerCost` 的 ④/⑤ 支 → `lowercost` op，
                //      `PlayTactic` 消费）⇒ 收进光环 = **同一条规则两处登记**（本仓红线）。
                var mc = ReCostOnly.Match(s);
                if (mc.Success && !ReCostOnlyOneShot.IsMatch(mc.Groups["subject"].Value))
                {
                    m = mc;
                    costLess = int.Parse(mc.Groups["n"].Value);
                    costOnly = true;
                }
                else
                {
                    m = ReAura.Match(s);
                    if (!m.Success) return false;
                }
            }

            string head = m.Groups["head"].Value.ToLowerInvariant();
            string subject = m.Groups["subject"].Value.Trim();

            // ---- 🆕 `A1458`：只降费那一档 —— **没有载荷** ⇒ ③④ 两道闸不适用 ----
            //   走到这儿就把 `AuraSpec` 交出去（`CostLess` 那半由 `Recompose` 的 ② 登记 `CostMod`，
            //   筛的是**手牌**、与棋盘上的对象无关）⇒ 见 `ApplyAura` 开头那条早退。
            //   ⚠️ **主语仍要走 ②**（`SubjectFilters`）——「降谁的费」全在这一栏上，
            //      认不出的主语**整条不收**（宁可认不出，也别静默降错一片）。
            if (costOnly)
            {
                var cs = new AuraSpec
                {
                    Head = head,
                    Source = s,
                    Adjacent = head == "adjacent",
                    Enemy = head == "enemy" || head == "enemies",
                    ExcludeSelf = head.Contains("other"),
                    CostLess = costLess,
                };
                cs.Filter = SubjectFilters(subject, out bool sok);
                if (!sok) return false;
                spec = cs;
                return true;
            }

            string payload = m.Groups["payload"].Value.Trim().TrimEnd('.').Trim();
            if (payload.Length == 0) return false;

            var a = new AuraSpec
            {
                Head = head,
                Source = s,
                Adjacent = head == "adjacent",
                Enemy = head == "enemy" || head == "enemies",
                ExcludeSelf = head.Contains("other"),
                CostLess = costLess,
            };

            // ---- 时长限定先摘掉（`Invulnerable during your turn`）----
            var md = ReDuringTurn.Match(payload);
            if (md.Success)
            {
                a.Duration = "duringyourturn";
                payload = payload.Substring(0, md.Index).Trim();
                if (payload.Length == 0) return false;
            }

            // ---- ④ 裸 `+N`：**文本层判不出是近战还是远程** ⇒ 整条不认 ----
            if (BareSignedAmbiguous(payload)) return false;

            // ---- ③ 载荷必须**整条**解释得了（`GivePayload` 对「部分认了」是返回非 null 的）----
            if (!PayloadUnderstood(payload)) return false;

            // ---- ② 筛选条件 ----
            a.Filter = SubjectFilters(subject, out bool subjectOk);
            if (!subjectOk) return false;

            a.Payload = payload;
            spec = a;
            return true;
        }

        /// <summary>
        /// **裸 `+N` 一律不认**（2026-09-14 实测，两张卡的卡面亲读）。
        ///
        /// 数据管线的方括号图标被剥掉之后，`+1` 后面**本来是什么图标无从得知**，而实测两张
        /// **恰好不是同一个属性**：
        ///   · `Genestealer Familiar`（`Genestealer Cult/3部队/Warpforge_07_…png`）→ 粉圈**拳** = **近战**
        ///   · `Cadre Fireblade`（`Tau/3部队/Warpforge_35_…png`）→ 紫圈**枪** = **远程**
        /// 两张的 `desc` 与 `descZh` 都是光秃秃的 `+2` / `+2`，**中文也没有救**。
        ///
        /// 🔴 **兜底成近战 = 静默错一张**（`GivePayload` 的裸 `+N` 支就是按近战补的，它有它的出处：
        ///    那 12 张卡面确实是拳头）。所以这一族**宁可认不出**：
        ///    这两张原来是「照旧挂在『完全不认识』清单里、卡面照旧如实」，
        ///    2026-09-14 **已从数据侧修掉**：`cardface_fixes.json` 的 **`desc`** 列给
        ///    `Genestealer Familiar` 补成 `+1 Attack`、给 `Cadre Fireblade` 补成 `+2 Ranged Attack`
        ///    （两张卡图逐张亲读：前者粉圈白拳、后者紫圈枪）⇒ 池里**没有**裸 `+N` 的光环句了。
        ///    ⚠️ **这道闸仍然留着**：防的是**将来**再出现裸 `+N`。真遇到了 **修法同上**
        ///    （补 `desc` 的**规范写法**），**不是**在这里放宽词表 —— 那是猜。
        /// </summary>
        static bool BareSignedAmbiguous(string payload)
        {
            return Regex.IsMatch(payload.Trim(), @"^[+-]\d+$");
        }

        /// <summary>
        /// 载荷是不是**整条**都解释得了。
        ///
        /// 🔴 **为什么要逐段查**：`GivePayload.Parse` 走的是「任一段认出来就返回非 null」
        ///   （`ParseInto` 的 `any`）——`+1 [attack] and +1 [weapon]` 在 `weapon` 没进词表时
        ///   会**静静返回半条**（只有近战那半）。半条也算「认了」⇒ 玩家拿到半份加成、日志看不出错。
        ///   这正是本工程的红线。所以这里按**同一套拆分规则**（先 `, ` 再 ` and `）逐段验。
        /// </summary>
        static bool PayloadUnderstood(string payload)
        {
            var parts = SplitPayload(payload);
            if (parts.Count == 0) return false;
            foreach (string part in parts)
                if (GivePayload.Parse(part) == null) return false;
            return true;
        }

        /// <summary>拆分规则**照抄** `GivePayload.ParseInto`（`:198`）：先按 `, ` 再按 ` and `。</summary>
        static List<string> SplitPayload(string payload)
        {
            var list = new List<string>();
            foreach (string s1 in payload.Split(new[] { ", " }, System.StringSplitOptions.None))
                foreach (string s2 in s1.Split(new[] { " and " }, System.StringSplitOptions.None))
                {
                    string t = s2.Trim();
                    if (t.Length > 0) list.Add(t);
                }
            return list;
        }

        /// <summary>
        /// 主语 → <see cref="CardCriteria"/>。`subjectOk = false` 表示**有认不出的词**（整条光环不认）。
        ///
        /// 逐词过三张表，**顺序就是判据**：
        ///   ① **兵种词** → `KindWord` / `KindAnyOf`（判据只此一份：<see cref="CreatePool.IsKindWord"/>）
        ///   ② **关键词** → `Keyword`（`Flying` / `Destroyer` / `Pack` / `Tide` —— 判据只此一份：
        ///      <see cref="KeywordTable.Normalize"/>）
        ///   ③ 都不是 → **卡名**（`Friendly Daemonette have Flank` 的 `Daemonette`：
        ///      实测它是**一张卡的卡名**（`EC7 Daemonette`，subtype 是 `Daemon`），
        ///      卡面拿单数专名当集合用（主谓还不一致）。这是第 7 个筛选维度，不是兵种词。
        ///      判据**转调** <see cref="EffectText.SubjectOf"/>（它的注释里记着同一个坑的另一个例子：
        ///      `Deffkopta` / `Mega Blasta Deffkopta` 撞名）。）
        ///
        /// 🔴 **两条与 `EffectText.ParseTarget` 不一样的地方**（照它走会静默筛错，所以这里自己判）：
        ///   · **多兵种词**：`Infantry and Drones` / `Infantry and Battlesuit troops`
        ///     —— `ParseTarget` 只留**第一个**（`FirstKindWord` 返回单个词）。
        ///     卡面那个 `and` 是**并集** ⇒ 其余进 <see cref="CardCriteria.KindAnyOf"/>。
        ///   · **`unit` / `units` 一律不筛**：🔴 `CreatePool.KindWords` 表里 `unit` 与 `troop`
        ///     两行**都映射到 `type == "unit"`**（那张表是**卡池**筛选用，卡池里本来没有督军）。
        ///     但光环是在**棋盘**上筛的，那里**有督军**（`type == "hero"`）⇒ 拿 `unit` 当筛选词
        ///     会把督军**静静筛掉**。规则书 `:70-75`：作用于「**单位**」的效果**可以**影响督军。
        ///     ⇒ `unit`/`units` 当噪声词丢掉（= 不筛）；**只有 `troop`/`troops` 是真筛选**
        ///     （它把督军排掉，正是卡面 `Adjacent **troops** have Vanguard` 的意思）。
        ///     ⚠️ 这个坑本工程**踩过两次**（14 张卡静默少算一个督军），别再踩。
        /// </summary>
        static CardCriteria SubjectFilters(string subject, out bool subjectOk)
        {
            subjectOk = true;
            var c = new CardCriteria();
            if (subject.Length == 0) return c;         // `Enemies have Vulnerable 1` —— 不筛

            // 先摘 `with <关键词>`（`units with Pack` / `troops with Flying` / `troops with Tide`）
            var mw = Regex.Match(subject, @"\bwith\s+([A-Za-z][A-Za-z' ]*)$", RegexOptions.IgnoreCase);
            if (mw.Success) subject = subject.Substring(0, mw.Index).Trim();

            var kinds = new List<string>();
            // `and` 分开的是**并集**（`Infantry and Drones`）；同一段里并列的是**交集**
            // （`Infantry troops` = 步兵部队 ⇒ 只留 `Infantry`，`troops` 那半只贡献「排督军」）。
            foreach (string part in Regex.Split(subject, @"\s+and\s+"))
            {
                var inSeg = new List<string>();
                foreach (string w in part.Split(' '))
                {
                    string t = w.Trim().Trim(',', '.').ToLowerInvariant();
                    if (t.Length == 0 || Ignorable(t)) continue;
                    // 🆕 2026-10-19（第五十五会话 E10 · `SW38`）：**督军**这一维。
                    //   卡面写法 `Your Warlord has Armour 2`（官方英文表 `Card_Description/SW38`）。
                    //   ⛔ 别塞进 `KindWord` —— `IsKindWord("warlord")` 为假，会变成静默空过
                    //   （理由见 `CardCriteria.WarlordOnly` 的 doc）。
                    if (t == "warlord" || t == "warlords") { c.WarlordOnly = true; continue; }
                    if (CreatePool.IsKindWord(t)) { inSeg.Add(t); continue; }
                    string kw = KeywordTable.Normalize(t);
                    if (!string.IsNullOrEmpty(kw)) { c.Keyword = kw; continue; }
                    // ③ 卡名 —— `SubjectOf` 是唯一判据（它内部也是「先兵种词、否则卡名」）
                    var byName = EffectText.SubjectOf(t);
                    if (byName == null || string.IsNullOrEmpty(byName.Name)) { subjectOk = false; return null; }
                    c.Name = byName.Name;
                }
                // 同一段里有**具体兵种**时，泛称 `troops` 只是那个名词头，不另算一个维度
                string concrete = null;
                foreach (string k in inSeg) if (k != "troop" && k != "troops") { concrete = k; break; }
                if (concrete != null) { if (inSeg.Contains(concrete)) kinds.Add(concrete); }
                else if (inSeg.Count > 0) kinds.Add(inSeg[0]);
            }

            if (mw.Success)
            {
                string kw = KeywordTable.Normalize(mw.Groups[1].Value.Trim().ToLowerInvariant());
                if (string.IsNullOrEmpty(kw)) { subjectOk = false; return null; }
                c.Keyword = kw;
            }

            if (kinds.Count > 0)
            {
                c.KindWord = kinds[0];
                if (kinds.Count > 1)
                {
                    c.KindAnyOf = new List<string>();
                    for (int i = 1; i < kinds.Count; i++)
                        if (!c.KindAnyOf.Contains(kinds[i])) c.KindAnyOf.Add(kinds[i]);
                }
            }
            return c;
        }

        /// <summary>
        /// 主语里**不算筛选维度**的词。
        /// ⚠️ **`troop` / `troops` 不在这里** —— 它们是这一段里**唯一**能把督军排掉的判据
        ///    （见 <see cref="SubjectFilters"/> 的 🔴 那两条）。
        /// </summary>
        static bool Ignorable(string w)
        {
            switch (w)
            {
                case "the": case "a": case "an": case "all": case "other": case "your":
                case "friendly": case "enemy": case "enemies":
                case "unit": case "units":      // 🔴 不筛（含督军）—— 见 SubjectFilters 的说明
                case "card": case "cards":
                    return true;
            }
            return false;
        }

        /// <summary>这张卡身上有没有**认得出的光环句**（自检与报表用）。</summary>
        public static bool AnyIn(string text, out AuraSpec first)
        {
            first = null;
            if (string.IsNullOrEmpty(text)) return false;
            foreach (string seg in EffectText.Split(text))
            {
                AuraSpec a;
                if (!TryParse(seg, out a)) continue;
                if (first == null) first = a;
                return true;
            }
            return false;
        }

        // ==================================================================
        //  结算：**整份摘掉再重加**（A7 第 3 步）
        // ==================================================================

        /// <summary>
        /// 光环加成的**来源标记**。三处共用这一个串（**判据只此一处**）：
        ///   · 属性增减益 → <see cref="UnitState.RecordGrant"/> 的 `source`（靠 `RevertGrantsFrom` 整份收）
        ///   · 费用那半   → <see cref="CostMod.Tag"/>（重算时按它撤）
        ///   · 关键词那本账 → <see cref="UnitState.ClearAuraGrants"/> 自己管（不走这个串）
        /// </summary>
        public const string GrantTag = "光环";

        /// <summary>
        /// **「近战 = 生命」（`SAU27 Scarab Swarm`）那条 `setMeleeAttack` 修饰的来源标记**。
        /// 用于 `Recompose` 的 ①·b **整份摘掉再重挂**（= 原版 `RemoveExtrinsicEffectsFrom` + `AddEffect`）。
        /// ⚠️ 它与 <see cref="GrantTag"/> **必须分开**：`ClearAuraGrants` 按 `GrantTag` 整份撤，
        /// 而这一条要按「每趟重算重建」的节奏走（值随 `Health` 变）。
        /// </summary>
        public const string MeleeEqualsHealthSource = "近战=生命";

        /// <summary>
        /// **重算全场光环** —— 幂等：先**整份摘掉**上一次算出来的，再按当前棋盘**重加一遍**。
        ///
        /// 🔴 **形状照原版**：`CardScript__UpdateWhileInPlay.c` 就是「摘掉此前加的全部 + 重加一份」
        /// （判据 `+0x3c == 0x262`，见设计稿 §8.2）。**不新开读点**（关键词全仓 100 处读点，覆盖不全）。
        ///
        /// 🔴 **但缓存键不照抄**：原版只比「己方单位数」，**同数换位不会刷新**
        ///    （`UpdateWhileInPlay` 拿缓存 `+0x358` 一比就 return）—— 那是它的**缺陷**。
        ///    ✅ **2026-10-17 逐行核过**（判据 = `d:/2/tools/decomp_full/CardScript__UpdateWhileInPlay.c`）：
        ///      它取 `MinionManager.GetUnitList()` 的条数 —— 牌型是 `get_cardType() == 10`
        ///      就取 `Count`、否则取 **`Count - 1`**（把自己排掉）—— 存进 `+0x358`，
        ///      然后 **`if (*(int *)(param_1 + 0x358) == iVar2) return;`**（**只比数量**）。
        ///      真的变了才 `RemovePackBuffs` 整份摘 + `AddEffect` 重加。
        ///      ⇒ 「把 A 挪到 B 的位置、场上张数不变」这条路上，原版**一条都不重算**。
        ///      同文件末尾 `AddEffect` 那几行还带着 `0x262`（= `DefinedTrait.pack`）与
        ///      `+0x38 = 1` / `+0x31 = 1`，与设计稿 §8.2 记的一致。
        ///    我们**每次棋盘变动都整份重算**（棋盘最大 9 格 × 2 方，成本可以忽略），
        ///    所以「换个位置站」也会正确刷新。🔶 自己设计（非原版）：整份重算（含「同数换位」也刷新）· 原版只比「己方单位数」、同数换位不重算 —— 那条是**可证的实现缺陷**，且「按原版抄还是要修」的实况判据本地拿不到 · 调度台 2026-10-26（`B8_D` 任务 2 顺带确认）⇒ ⚠️ 要不要跟原版这条**得跑实况定**（铁律 4），
        ///    设计稿 §8.9 记着这个悬案 —— **在跑到实况之前，按「修得比原版对」做**，
        ///    因为原版那条是**可证的实现缺陷**（同数换位时光环挂在错的人身上）。
        ///    🔴 **本文件的行为【不许改】**（派活时点名的：只查证 + 注释标注）——
        ///      真要跟原版，得先把「同数换位」那一格跑成实况。
        ///
        /// **调用点**（挂在这些地方，因为它们是棋盘**唯一**会变动的几处）。
        /// 🔴 **2026-09-19 按代码重数过一遍**（原先这一行列了 7 个方法名、与代码对不上）：
        /// **12 处棋盘写入点**各有一次，外加 3 处兜底重算。逐处对账表（含判定与找法）在
        /// `资料/普查产出_0919/光环写入点_钩子对账.md`：
        ///   · `RuleCore`：`PlayCard:873`（部署）· `DeployFree:1150` · `TrySwarmMerge:1101` ·
        ///     `CleanupDeaths:2147`（死亡/翻面成残骸）**+ `CleanupDeaths:2035` 那一支
        ///     残骸被摧毁（2026-09-19 补：它 `return` 得早，原来把这次漏掉了）**·
        ///     `EndTurn:610`（归还抢来的单位）· `UseAlternative:2654`（狂暴洗回牌库）·
        ///     `BeginTurn:512`（`during your turn` 那一族要跟着回合亮/灭）
        ///   · `EffectResolver`：`DoReturn:2939`（回手）· `DoReanimate:5826`（残骸翻回来）·
        ///     `DoTakeControl:3547`（抢控制权）· `ResolveSpiritAbility:3354` · `ResolveOathAbility:3435`
        ///   ⚠️ **棋盘是裸数组**（`PlayerState.Board`，`readonly` 字段、没有 setter、没有索引器）
        ///   ⇒ **不存在「写入即触发」这种钩子**，这正是漏了不报错的原因
        ///   ⇒ **新增任何往 `Board[..]` 写的地方，都要顺手调一次这里**。
        ///   自检里有一条断言专门盯这件事（部署 → 加成在 · 来源离场 → 收回）。
        ///   ⚠️ **走了 `return` 的分支要单独查**：`CleanupDeaths` 那个洞就是「早退跳过了末尾那次兜底」。
        /// </summary>
        public static void Recompose(BattleContext ctx)
        {
            if (ctx == null || ctx.Players[0] == null || ctx.Players[1] == null) return;
            // 🔴🆕 **2026-10-25（`E1` · 第四段 · H1 裁定）：重算期间**不许**产生「真移除」的副作用。**
            //   把整段重算包在 `BeginAuraRecompute` / `EndAuraRecompute` 之间 ——
            //   这两个口只做一件事：让 `health` 那一格在重算期间**一个字节都不动**，
            //   重算结束时按「光环血修饰总量的前后差」结算一次（判据与理由 →
            //   `UnitState.BeginAuraRecompute` 那段头注）。
            //   ⚠️ `finally` 是必须的：`RecomposeCore` 的 ③ 里有多处 `return`。
            for (int p = 0; p < 2; p++)
                for (int s = 0; s < BoardSpec.Size; s++)
                    if (ctx.Players[p].Board[s] != null) ctx.Players[p].Board[s].BeginAuraRecompute();
            try { RecomposeCore(ctx); }
            finally
            {
                for (int p = 0; p < 2; p++)
                    for (int s = 0; s < BoardSpec.Size; s++)
                        if (ctx.Players[p].Board[s] != null) ctx.Players[p].Board[s].EndAuraRecompute();
            }
        }

        /// <summary>`Recompose` 的本体（见 <see cref="Recompose"/> 的外壳：重算期间禁副作用）。`numericOnly = true` 时只做「数值 + 关键词」两层（R5，见 <see cref="RefreshInPlayNumericAndKeywords"/>）。</summary>
        static void RecomposeCore(BattleContext ctx, bool numericOnly = false)
        {

            // ---- ① 整份摘掉 ----
            for (int p = 0; p < 2; p++)
                for (int s = 0; s < BoardSpec.Size; s++)
                {
                    var u = ctx.Players[p].Board[s];
                    if (u == null) continue;
                    if (numericOnly) u.ClearAuraNumericAndKeywords(); else u.ClearAuraGrants();  // 后者 = 关键词（只减光环那一份）+ 属性（RevertGrantsFrom）
                }
            for (int i = ctx.CostMods.Count - 1; i >= 0 && !numericOnly; i--)   // 🔴 `numericOnly` ⇒ **不清费用档**：下面 ② 是费用登记的**唯一**口、它被 `numericOnly` 跳过 ⇒ 原来无条件清 = **清了不重加** = 减价光环（`BL27`/`SW18`/`AM15`/`GSC30`/`BL18` …）全丢（实测 `play check` 指纹 `b362b4da… ≠ 39c4f77e…`）。口径 = `CLAUDE.md` §三「重算必须零副作用（不改 `Health`、**不重登记费用**、不重授誓约）」⇒ 重算路径**整层不碰**费用，不是「清完再登记」；费用档注册是 `f(棋盘, ctx.Active, AuraSpecs)` 的纯函数，棋盘变动那趟 `Recompose` 已经刷新过。· 2026-10-26 批次 6 `G14` 任务①
                if (ctx.CostMods[i].Tag == GrantTag) ctx.CostMods.RemoveAt(i);

            // ---- ①·b 🆕 2026-10-25（`E1` · 第三段）：**「近战 = 生命」的重挂**（实现见下面那个方法）----
            RefreshMeleeEqualsHealth(ctx);

            // ---- ② 费用那半（`Other friendly Daemons cost 2 less`，实测 2 张）----
            //   🆕 **2026-10-19（`A1458`）：这一栏现在还有第二个来源** —— 卡面**只有费用、没有载荷**
            //   的那 7 张（`Your troops cost 1 less` 这一族，见 `ReCostOnly`）。它们**只在这里生效**，
            //   下面的 ③ 迭代对它们是空跑（`ApplyAura` 开头就早退）。
            //
            // ⚠️ **一次算出「有没有符合条件的牌」是做不到的**（手牌一直在变），所以照
            //    `CostIfControls` 那条路：**登记一条筛选条件，由 `RuleCore.CostOf` 每次现算**。
            // ⚠️ 登记成 `Tag = GrantTag`，重算时整份撤 —— 来源离场就**立刻**失效
            //    （不用 `ExpireTurn`，那个是按回合数过期的）。
            // ⚠️ 这一段**不参与下面的迭代**：它筛的是**手牌里的卡**，与光环之间没有依赖。
            for (int _costP = 0; _costP < 2 && !numericOnly; _costP++) RuleCore.StructuredCostBuffRegisterAuraCostMods(ctx, _costP);   // 🆕 会话475 B03费用子波：truth 驱动的静态 WhileInPlay 费用行（TAU20）在此登记；下行旧 AuraSpec 循环对已接管来源跳过
            for (int p = 0; p < 2 && !numericOnly; p++)
                for (int s = 0; s < BoardSpec.Size; s++)
                {
                    var src = ctx.Players[p].Board[s];
                    if (src == null || src.Card == null) continue;
                    var list = src.Card.AuraSpecs;
                    if (list == null) continue;
                    for (int i = 0; i < list.Count; i++)
                    {
                        if (list[i].CostLess <= 0 || RuleCore.StructuredCostBuffOwnsInPlayAura(src.Card)) continue;
                        if (list[i].Duration == "duringyourturn" && ctx.Active != p) continue;
                        ctx.CostMods.Add(new CostMod
                        {
                            Player = p,
                            Key = "*",
                            Delta = -list[i].CostLess,
                            Criteria = list[i].Filter,
                            Tag = GrantTag,
                        });
                    }
                }

            // ---- ②·b **誓约授予层**（🆕 2026-10-19 · `D28` 施工单 H）----
            //
            //  **是什么**：把「改誓约规则」的两句话从源牌**授予友方部队**，落到收件人自己的
            //  <see cref="UnitState.OathTripleGranted"/> / <see cref="UnitState.OathAllTurnsGranted"/> 上。
            //
            //  🔴 **为什么要走这一层，而不是读的时候扫同方**：原版那两个 trait 的**唯一读点**是
            //  `CardScript__CanUseOathAbility.c:8` / `:16`，读的是
            //  `EntityScript__HasCurrentTrait(**被激活的那张牌**, 0x4fc | 0x4fe)` —— **收件人自己身上**。
            //  源牌是把它当**持续效果**发出去的（`CardScript__AddEffect.c:499` 的
            //  `AddTraitSilently(card, effect.trait)`，全反编译唯一的授予口）
            //  ⇒ 「扫同方」会静默放宽成「连不该收的单位也收」：卡面写的是 `friendly **troops**`，
            //     **督军不是部队**（判据 = `CLAUDE.md` 铁律 7 那条「写 `troops` 才不含督军」）。
            //
            //  形状与上面的光环**完全同构**：来源在场就有效、来源离场由 ① 那趟 `ClearAuraGrants` 收回。
            //  ⚠️ 它**不吃 `Filter` / `Adjacent` / `Duration`** —— 那两句的卡面是「**所有**友方部队」，
            //     没有相邻、没有 `during your turn`（原版那条也只是一条常驻卡效果）。
            //  ⚠️ **`oathDouble`（第三句）不在这儿**：原版
            //     `BattleManager__IsThereDoubleOathEffect.c:33` **本来就是**遍历同方场上数张数的
            //     ⇒ 我们那一份照抄它，保持不动（见 `RuleCore.OathExtraReplays`）。
            //  ⚠️ 这一步**不参与下面 ③ 的迭代** —— 它没有「光环之间互相引用」那种依赖。
            for (int p = 0; p < 2 && !numericOnly; p++)
            {
                var gboard = ctx.Players[p].Board;
                for (int s = 0; s < BoardSpec.Size; s++)
                {
                    var gsrc = gboard[s];
                    if (gsrc == null || gsrc.Card == null) continue;
                    if (RuleCore.StructuredTraitBuffOwnsAura(gsrc.Card)) continue;   // 🆕 会话477 B04 W7：UM106(oathTripleActivation)/UM93(oathInAllTurns) 这两行的誓约授予改由 truth 驱动的 W2 owner 账本写 _keywords+记录，旧正文布尔层让路（⛔ 不双写）；漂移时 owner=false 此处照旧
                    bool triple = gsrc.Card.OathTripleActivation;
                    bool allTurns = gsrc.Card.OathInAllTurns;
                    if (!triple && !allTurns) continue;
                    int ghits = 0;
                    for (int t = 0; t < BoardSpec.Size; t++)
                    {
                        var tgt = gboard[t];
                        if (tgt == null) continue;
                        if (tgt.IsWarlord) continue;      // 卡面 `friendly **troops**` ⇒ 督军不收
                        if (triple) tgt.OathTripleGranted = true;
                        if (allTurns) tgt.OathAllTurnsGranted = true;
                        ghits++;
                    }
                    ctx.Log($"光环（誓约）：{gsrc.Name} 的「{(triple ? "誓约每回合上限 3 次" : "誓约可跨回合")}」"
                          + $"→ 授予 {ghits} 个友方部队");
                }
            }

            // ---- ②·c 🆕 会话477 B04 W7：truth 驱动的 WhileInPlay(20/240) 纯 trait 光环对账（Recompose 与 numericOnly 窄口都在此处经过）----
            //   放在旧 Aura ③ 之前：本账本给出的关键词（如 SW25 的 Pack）在**同一趟**里就能被后续旧光环（如 Fyrri Askar「带 Pack 的友方单位无敌」）看见，保持原版「先摘后重挂 + 迭代」的依赖链。
            //   对账是幂等差量：已在场的边不重建、重复调用不重复计数；旧层对 owned 来源已让路（上面 ②·b 与本段 ③ 的 continue）。
            RuleCore.StructuredTraitBuffReconcileAura(ctx);

            // ---- ③ 按当前棋盘重加（**迭代到不再新增**）----
            //
            // 🔴 **为什么要迭代**（2026-09-14 实测抓出来的）：**光环之间会互相引用** ——
            //    `Wolf Guard Battle Leader` 给相邻单位发 `Pack`，而 `Fyrri Askar` 的光环筛的
            //    正是「带 `Pack` 的友方单位」。只扫一遍的话，**结果取决于扫描顺序**
            //    （格号小的先扫：Fyrri 在 0 号格 ⇒ 轮到它时邻居身上还没有 `Pack` ⇒ 整条静默不生效）。
            //    ⚠️ **光「多扫几遍」不行**：每遍开头都清空 ⇒ 每遍的中间状态完全一样，永远停在同一个结果。
            //    ⇒ 正确形状是「**清空一次，然后每轮只补没挂过的**」，直到某一轮一条都没补。
            //    三元组 (来源格, 光环序号, 目标格) 就是「补过没有」的键。
            // ⚠️ 上限 4 轮：正常最多两轮（一层依赖）；到上限还没停说明**光环成环了**（A 要 B、B 要 A），
            //    那时按最后一轮的结果停下并**如实打一行日志**，不静默。
            var done = new HashSet<long>();
            for (int pass = 0; pass < 4; pass++)
            {
                bool added = false;
                for (int p = 0; p < 2; p++)
                {
                    // `during your turn` 那一族（`Fyrri Askar` 的 `Invulnerable during your turn`）
                    // **只在自己的回合亮** —— 所以重算钩子必须挂在回合开始处。
                    bool myTurn = ctx.Active == p;
                    var board = ctx.Players[p].Board;
                    for (int s = 0; s < BoardSpec.Size; s++)
                    {
                        var src = board[s];
                        if (src == null || src.Card == null) continue;
                        if (RuleCore.StructuredTraitBuffOwnsAura(src.Card)) continue;   // 🆕 会话477 B04 W7：BL18/DA27/SW25/SAU67/UM107 的 WhileInPlay(20/240) 纯 trait 光环由 truth 驱动的 W2 owner 账本经 StructuredTraitBuffReconcileAura 施加/撤销，旧正文 AuraSpecs 路对其让路（⛔ 不双跑）；漂移时 owner=false 此处照旧
                        var auras = src.Card.AuraSpecs;
                        if (auras == null || auras.Count == 0) continue;
                        for (int i = 0; i < auras.Count; i++)
                        {
                            var a = auras[i];
                            if (a.Duration == "duringyourturn" && !myTurn) continue;
                            if (ApplyAura(ctx, a, src, p, s, i, done)) added = true;
                        }
                    }
                }
                if (!added) { RuleCore.RunEnvB466WhileInPlayRefresh(ctx); return; }   // 🆕 B466：环境模板 trigger20/240 的常驻层（同一「先摘后重挂」窗口；无模板时零行为）
            }
            ctx.Log("光环：重算 4 轮还有新增 —— 疑似**光环互相引用成环**，已按最后一轮的结果停下");
            RuleCore.RunEnvB466WhileInPlayRefresh(ctx);   // 🆕 B466：四轮上限路径同样收尾重挂环境模板常驻层
        }

        /// <summary>
        /// **「近战 = 生命」的重挂**（`SAU27 Scarab Swarm`）—— 原版那条 `trigger 240 WhileInPlayVariable`
        /// + `buffType 70 setMeleeAttack` + `meleeAttackValueOptions = 50 ThisCardHealth` 的等价物。
        ///
        /// <para>**判据**（`判据/战斗逻辑驱动_Stage2前置_第2轮.md` §1·1 / §1·2 / §1·4 / §1·7，全部现读 SO/IL）：
        /// 折叠发生在 `AbilityLogic.PlayAbility → AdjustCardEffect`，存进 `activeEffects` 的是
        /// **那一刻 `CurrentHealth` 的快照**；「跟血走」靠 `FinishResolvingAction` 尾部
        /// `BroadcastWhileInPlay` **在每个动作边界重挂一次**（`IsSameEffect` 因值变了而返回假
        /// ⇒ `RemoveExtrinsicEffectsFrom` 整份替换）。`get_CurrentMeleeAttack` 命中 `buffType==70`
        /// 即 `return` ⇒ **`addStats` 的近战加成一概不计**。</para>
        ///
        /// <para>**谁调**：① `Recompose`（棋盘变动那一趟）② `ActionPump.ActionScope.Dispose`
        /// （每条顶层动作结束 = 原版 `FinishResolvingAction`）。
        /// ⚠️ **不调整个 `Recompose`** —— 那会把光环/费用/誓约那一串一并重算，实测会改掉
        /// `BL18` / `UM18` 两张光环卡的结算读数（⛔ 超范围）。</para>
        ///
        /// <para>⛔ **别改成「读时活读 `Health`」**（那会与另外 1,127 张卡的读数语义分叉）。
        /// 池内只有 `SAU27` 一张带这个标记。</para>
        /// </summary>
        public static void RefreshMeleeEqualsHealth(BattleContext ctx)
        {
            if (ctx == null || ctx.Players[0] == null || ctx.Players[1] == null) return;
        //
        //  `SAU27 Scarab Swarm`：`This troop's Melee is always equal to its Health`
        //  = 原版 `abilities[0]`：`trigger = 240 WhileInPlayVariable` + `buffType = 70 setMeleeAttack`
        //    + `meleeAttackValueOptions = 50 ThisCardHealth`（判据 = `判据/战斗逻辑驱动_Stage2前置_第2轮.md` §1·7，现读 SO）。
        //
        //  🔴 **原版怎么「跟血走」**（§1·1 / §1·4）：折叠（`ValueOptions → Change`）发生在 `PlayAbility`，
        //     存进 `activeEffects` 的是**那一刻的生命快照**；「跟血走」靠的是
        //     **每个动作边界**由 `FinishResolvingAction` 尾部 `BroadcastWhileInPlay` **重挂一次**
        //     → 重新折叠 → `IsSameEffect` 因 `meleeAttackChange` 变了而返回假 ⇒
        //     `RemoveExtrinsicEffectsFrom(这张卡)` 整份替换。
        //  ⇒ 所以**每次调用本方法**都整份重建这一条 `IsSet` 修饰（值 = 当前 `Health`）。
        //    调用点两处：① `Recompose`（每次棋盘变动）② `ActionPump.ActionScope.Dispose`
        //    （每条顶层动作结束 = 原版 `FinishResolvingAction`）。
        //  ⚠️ **不是「读时活读」**：同一次动作内部看到的仍是动作开始前那一份（原版如此）。
        //  ⛔ **别把它改成在 `CurrentMeleeAttack` 里直接读 `Health`** —— 那会与另外 1,127 张卡的
        //     读数语义分叉（判据 §1·7 末段点名）。
        for (int p = 0; p < 2; p++)
            for (int s = 0; s < BoardSpec.Size; s++)
            {
                var mu = ctx.Players[p].Board[s];
                if (mu == null) continue;
                if (mu.Card == null || !mu.Card.MeleeEqualsHealth)
                {
                    // 已经不再需要（或被别的路摘掉了）就清干净；幂等
                    mu.RemoveStatModsFrom(MeleeEqualsHealthSource);
                    continue;
                }
                mu.RemoveStatModsFrom(MeleeEqualsHealthSource);
                // `isSet: true` ⇒ 投影「命中即 return」（= 原版 `get_CurrentMeleeAttack`) 的
                // `buffType == 70` 那一支）：**`addStats` 的近战加成全部不再计入**。
                // 判据 §1·7 末段的附带说明（"它天然吞掉其它近战修正 —— 原版如此、照抄"）。
                // ⚠️ 这条也**顺带**取代了我们以前在 `RuleCore.FieldAttack` 里那个特判
                //   （"换掉基础值、加值照常叠" = **我们挑的**，不是原版；本笔按判据改成覆盖语义）。
                mu.AddStatMod("attack", mu.Health, MeleeEqualsHealthSource, extrinsic: true, isSet: true);
            }
        }

        /// <summary>「这一条（来源 + 目标）挂过没有」的键 —— 见 <see cref="Recompose"/> 的迭代说明。</summary>
        static long PairKey(int srcOwner, int srcSlot, int auraIdx, int tgtOwner, int tgtSlot)
        {
            return (((long)srcOwner * 9 + srcSlot) * 8 + auraIdx) * 18 + (tgtOwner * 9 + tgtSlot);
        }

        /// <summary>
        /// 把一条光环施加到它筛选出来的每一个单位上。**返回这一轮有没有新挂上东西**
        /// （迭代的终止条件，见 <see cref="Recompose"/>）。
        /// </summary>
        static bool ApplyAura(BattleContext ctx, AuraSpec a, UnitState src, int srcOwner, int srcSlot,
                              int auraIdx, HashSet<long> done)
        {
            bool added = false;
            int hits = 0;

            // ---- 🆕 `A1458`：**只有费用那半、没有载荷**的那一档（`Your troops cost 1 less`）----
            //   费用那半已经由 `Recompose` 的 ② 登记成 `CostMod`（筛的是**手牌**）⇒ 棋盘上**没有东西可挂**。
            //   这不是失败（效果**真的生效了**，只是落在手牌上）—— 所以这里**早退**，
            //   ⛔ 不能让它掉到下面 `GivePayload.Parse("")`，那会打出一行「**这条没生效**」的**假警报**。
            if (a.CostLess > 0 && string.IsNullOrEmpty(a.Payload)) return false;

            // ---- 特殊形状：**改残骸寿命**（`Nemeser Zahndrekh`）—— 没有载荷，只置一个标记 ----
            if (a.RemnantStay)
            {
                ForEachTarget(ctx, a, srcOwner, srcSlot, delegate (int tgtOwner, int tgtSlot, UnitState t)
                {
                    if (!t.IsRemnant) return;      // 那个标记只在残骸身上被读，非残骸不标记（省得日志骗人）
                    hits++;
                    if (!done.Add(PairKey(srcOwner, srcSlot, auraIdx, tgtOwner, tgtSlot))) return;
                    t.AuraRemnantStay = true;
                    added = true;
                });
                if (added)
                    ctx.Log($"光环：{src.Name} 的「{a.Source}」→ {a}（罩住 {hits} 个残骸）");
                return added;
            }

            var ops = GivePayload.Parse(a.Payload);
            if (ops == null || ops.Count == 0)
            {
                // `TryParse` 已经验过载荷解释得了，走到这儿说明两边不一致 —— **如实报**，不静默
                ctx.Log($"光环：`{a.Source}`（{src.Name}）的载荷「{a.Payload}」"
                      + "这时候解释不出来 —— **这条没生效**");
                return false;
            }

            ForEachTarget(ctx, a, srcOwner, srcSlot, delegate (int tgtOwner, int tgtSlot, UnitState t)
            {
                if (t.IsRemnant) return; if (!a.Filter.Matches(t)) return;   // 🔴 残骸整条不施加（判据 → 判据/T7_引擎三条_判据.md ①：目标池 includeRemnants=0 / FilterMethods__CheckIfMeetsCriteria.c:273-278 ＋ extrinsic 残骸门 CardScript__AddEffect.c:159-170）—— ⛔ 别改成往 _remnantTraits 补写（那与 HasCurrentTrait 的残骸支相反）
                hits++;
                if (!done.Add(PairKey(srcOwner, srcSlot, auraIdx, tgtOwner, tgtSlot))) return;
                added = true;
                foreach (var op in ops)
                {
                    if (op.IsEmbedded) { GrantEmbeddedAura(ctx, t, op.Embedded, src); continue; }
                    // ⚠️ 属性词**必须过 `RuleCore.NormalizeAttr`**（`melee` → `attack`）——
                    //    不过的话 `+1 Melee` 会**静静丢掉**（`GivePayload` 认得那个词、
                    //    但 `UnitState.ApplyGrant` 的 switch 里没有 `melee`）。
                    //    实测踩到：`Company Ancient` 的 `+1 Melee and +1 Ranged Attack` 一开始只加了远程。
                    if (op.Attr != null)
                    {
                        t.RecordGrant(RuleCore.NormalizeAttr(op.Attr), op.Value, GrantTag, caster: src.Name);   // 🆕 2026-10-29（执行代理 `B98_G5` · 账 636 / 832②）：`caster` 灌的是原版 `CardEffect.enchantingCard`(`+0x18`) = **光环来源那张卡**。判据链：`decomp_full/AbilityLogic__PlayAbility.c:1199`（`*(undefined8 *)(local_res8 + 0x18) = *(undefined8 *)(param_3 + 0x10)` = `newEffect.enchantingCard = abilityData.thisCard`，`AbilityData.thisCard` 在 `+0x10`，见 ILSpy `AbilityData.cs:42-43`）→ 那条 `AbilityData` 的 `thisCard` 在 while-in-play 链上就是**光环来源卡**（`CardScript__UpdateWhileInPlay.c:19` 把 `param_1`（本卡）当 `thisCard` 传给 `RawCardScript__UpdateWhileInPlay` → `TriggerAbility` 的 `pooledAbilityData.SetNewData(thisCard, …)`，ILSpy `RawCardScript.cs:1768`）。⇒ 我们这侧的对应格 = `src.Name`（`Aura.ApplyAura` 的 `src` = 光环来源单位）。⛔ 别传 `GrantTag` 顶替 —— 那是 `Source`（来源**标签**），原版 `Source` 与 `enchantingCard` 是两格不同字段；也⛔ 别传「被罩住的那个单位」。
                        continue;
                    }
                    if (op.Keyword != null)
                        t.AddAuraKeyword(op.Keyword, op.Value <= 0 ? 1 : op.Value);
                }
            });

            // 只在**第一次真的挂上人**时打一行（迭代会重跑，别刷屏）
            if (added)
                ctx.Log($"光环：{src.Name} 的「{a.Source}」→ {a}（命中 {hits} 个单位）");
            return added;
        }

        /// <summary>
        /// 一条光环**作用在哪些格子上**。
        ///
        /// 🔴 **相邻型只作用于「来源那一方」的左右紧邻格** —— 原版
        /// `BattleManager.GetAdjacentUnits` 按**所属方**取行内左右格 ⇒ **不跨排**、不跨方。
        /// 「谁算相邻」**只读** <see cref="BoardSpec.AdjacentSlots"/>（全仓唯一判据）。
        /// ⚠️ 相邻型**天然不含自己**（`AdjacentSlots` 不含本格）—— 用户 2026-09-14 拍板
        ///    「`Makari the Grot` 不吃自己的光环」，与现状一致。
        /// </summary>
        static void ForEachTarget(BattleContext ctx, AuraSpec a, int srcOwner, int srcSlot,
                                  System.Action<int, int, UnitState> fn)
        {
            // **自指型**（`Has Flying during your turn`）—— 对象就是来源自己
            if (a.Self)
            {
                var me = ctx.Players[srcOwner].Board[srcSlot];
                if (me != null) fn(srcOwner, srcSlot, me);
                return;
            }

            if (a.Adjacent)
            {
                var slots = new List<int>();
                BoardSpec.AdjacentSlots(srcSlot, slots);
                var own = ctx.Players[srcOwner].Board;
                foreach (int s in slots)
                {
                    var t = own[s];
                    if (t != null) fn(srcOwner, s, t);
                }
                return;
            }

            int owner = a.Enemy ? 1 - srcOwner : srcOwner;
            var board = ctx.Players[owner].Board;
            for (int s = 0; s < BoardSpec.Size; s++)
            {
                if (!a.Enemy && a.ExcludeSelf && s == srcSlot) continue;
                var t = board[s];
                if (t != null) fn(owner, s, t);
            }
        }

        /// <summary>
        /// 光环载荷里**带正文的关键词**（`Slay: Gain Blood Thirst this turn`，全池 1 张：
        /// `Beastboss on Squigosaur` 给友方野兽挂 `Slay`）。
        ///
        /// **判据转调** `EffectResolver.cs` 里的 `RuleCore.GrantEmbeddedAbilityFromAura`（**只此一处**）——
        /// 它管着「拆关键词 / 词表归一 / 解析正文 / 挂上」那几步，以及
        /// 「解析不了就**整条不挂**并如实报」。这里只负责把**光环来源**传下去。
        /// ⚠️ 那个文件的名字叫 `EffectResolver.cs`，但**里面的类其实是 `RuleCore`**
        ///    （`public static partial class RuleCore`）—— 照文件名写会编译不过。
        /// </summary>
        static void GrantEmbeddedAura(BattleContext ctx, UnitState t, string embedded, UnitState src)
        {
            RuleCore.GrantEmbeddedAbilityFromAura(ctx, t, embedded, src);
        }

        /// <summary>
        /// 🆕 **2026-10-26（完全复刻 · 第 4 轮 · 执行代理 `F3` · 任务 R5）
        /// —— 「零副作用的整体重算口」：只覆盖**「数值 + 关键词」那两层**。**
        ///
        /// <para>**为什么需要它（判据 = `调度台日志` 的 H1 裁定 + `报告/E1_第3轮.md` 的 R5）**：
        /// `Auras.Recompose` 是「**整份摘掉再重加**」，它同时会（a）重登记费用（② 的 `CostMod`）、
        /// （b）重授誓约（②·b 的 `OathTripleGranted` / `OathAllTurnsGranted`）。
        /// 实测把 `Recompose` 挂到**每个动作边界**上会改掉 `BL18` / `UM18` 两张光环卡的结算读数
        /// （`net` 各 +4）⇒ 那条路被收窄成「只跑 `SAU27` 的 `MeleeEqualsHealth`」。
        /// 而原版在 `FinishResolvingAction` 尾部那次 `BroadcastWhileInPlay` 刷新的**是全部常驻效果**
        /// （`WhileInPlay(20)` + `WhileInPlayVariable(240)` 两档，`RawCardScript.cs:1239-1253`），
        /// 不只是 `240` 那一张 ⇒ 需要**一个更宽的、但零副作用的**口。</para>
        ///
        /// <para>**零副作用靠两件事保证**：
        /// ① 整段包在 `BeginAuraRecompute` / `EndAuraRecompute` 之间 ⇒ **重算期间 `Health` 一个字节都不动**，
        ///    结束时按「光环血修饰总量的前后差」结算一次（+差加、−差夹、零差什么都不做）——
        ///    这就是 `H1` 要的「重算 ≠ 真移除」（`UnitState.BeginAuraRecompute` 的头注有完整判据）。
        /// ② `RecomposeCore(numericOnly: true)` ⇒ **跳过 ②（费用）与 ②·b（誓约）**，
        ///    ① 也换成 <see cref="UnitState.ClearAuraNumericAndKeywords"/>（不清誓约那两位）。
        ///    ⚠️ 誓约那两位是**幂等布尔授予**，但**只有 ②·b 会重新授**；在「棋盘没变」的动作边界上
        ///    清掉而不重授 = **静默丢授予**（`Ferren Areios` 那两句凭空失效）⇒ 必须跳过。</para>
        ///
        /// <para>**它里面仍然做的事**：① 整份摘掉光环给的关键词 / 属性 / 光环挂的触发正文 / 残骸标记；
        /// ①·b `RefreshMeleeEqualsHealth`（`SAU27` 那一条 `IsSet` 近战修饰按当前 `Health` 重挂）；
        /// ③ 按当前棋盘逐条重放光环（`ApplyAura`，含 4 轮迭代收敛）。
        /// ⇒ **净效果 = 把光环的数值/关键词快照刷新到当前棋盘**，其余一概不动。</para>
        ///
        /// <para>🔴 **接线点（属 `F1`，本代理只做 `Aura.cs` 这一侧）**：`Core/ActionPump.cs` 的
        /// `ActionScope.Dispose`（现在那一行是 `Auras.RefreshMeleeEqualsHealth(_ctx);`，`ActionPump.cs:118`）
        /// ⇒ 建议**追加**一次 `Auras.RefreshInPlayNumericAndKeywords(_ctx);`（在 `EmitWhileInPlayPass` **之前**，
        /// 与现有先后一致）。⛔ **不要**换成 `Auras.Recompose`（那会把费用/誓约一起重做）。</para>
        ///
        /// <para>⚠️ **与 <see cref="Recompose"/> 的关系**：两者**共用** `RecomposeCore` 与 ③ 那套迭代
        /// ⇒ 「哪些光环作用于谁」这条判据仍然**只有一处**；差别只有「跳过哪两层」一个开关。</para>
        /// </summary>
        public static void RefreshInPlayNumericAndKeywords(BattleContext ctx)
        {
            if (ctx == null || ctx.Players[0] == null || ctx.Players[1] == null) return;
            // ⚠️ `finally` 是必须的：`RecomposeCore` 的 ③ 里有多处 `return`（同 `Recompose` 那份外壳）。
            for (int p = 0; p < 2; p++)
                for (int s = 0; s < BoardSpec.Size; s++)
                    if (ctx.Players[p].Board[s] != null) ctx.Players[p].Board[s].BeginAuraRecompute();
            try { RecomposeCore(ctx, numericOnly: true); }
            finally
            {
                for (int p = 0; p < 2; p++)
                    for (int s = 0; s < BoardSpec.Size; s++)
                        if (ctx.Players[p].Board[s] != null) ctx.Players[p].Board[s].EndAuraRecompute();
            }
        }

        // ==================================================================
        //  🆕 2026-10-27（B88_E4 · 引擎·小件 · 账 482 / 636）：
        //      **「把某个施放者挂上来的 extrinsic 效果整份摘掉」的统一入口**
        // ==================================================================
        //  原版两处（第一权威 = `d:/2/tools/decomp_full/`）：
        //    · `BattleManager.RemoveExtrinsicEffectsFrom(actingCard, priority)`（150 行；
        //      `BattleManager__RemoveExtrinsicEffectsFrom.c`）—— 棋盘（两侧）+ 双方手牌，
        //      逐卡 `ContainsExtrinsicEffectFrom(card, actingCard)` 命中就摘；
        //    · `BattleManagerSupport.BroadcastRemoveEffectsFrom(manager, actingCard)`（动作类型 47 的一拍；
        //      `BattleManagerSupport__BroadcastRemoveEffectsFrom.c`）—— 对棋盘 + 双方手牌全量广播上一句。
        //
        //  🔴 **我们只能覆盖到「棋盘上的单位」这一半，如实标着**（判据 = 账 482 / 636 的「差异」列）：
        //    · `UnitState.RemoveExtrinsicEffectsFrom(string)` 只到「限时增益（`TempBuff.SourceCard`）
        //      + 记了来源的数值修饰（`_statMods.Source`）+ 按施放者的 `_grants.Caster`」三本账，且**三本都过 `extrinsic != 0` 合取**（🆕 2026-10-29 `B97_W30` · 账 482/636 ⓐ：`GrantRecord.Extrinsic` / `TempBuff.Extrinsic` 两列已补；闸口在本方法**调下去的那一层** `UnitState.RemoveExtrinsicEffectsFrom` 里，本方法不必再判一遍 —— ⛔ 别在两处各判一次）；
        //    · **手牌那一半做不到** —— 手牌是 `CardInstance`（没有 `UnitState`），它的常驻修饰住在
        //      `ctx.CostMods`（`Key`/`Criteria`），与「extrinsic 效果」不是同一份模型。
        //    ⇒ 返回值只反映**棋盘上摘掉几条**；手牌那一半仍缺（与 636 的「差异」列同一口径）。
        //
        //  ⚠️ **为什么不做成 `Recompose` 的替身**：`Recompose` 是「先整份清、再加回」（会重登记费用 / 授誓约），
        //    `E1` 2026-10-25 实测把它挂动作边界会改掉 `BL18`/`UM18` 的结算读数 ⇒ 本口**只摘不重挂**，
        //    调用方要重算常驻请另走 <see cref="RefreshInPlayNumericAndKeywords"/>（零副作用那一档）。
        //    ⚠️ 它**也不是「真移除」**那一档：这里的摘只影响 `_statMods` / 限时增益两本账，
        //    生命上限的夹取由 `UnitState` 内部处理（`ClampHealthToMax`），不经过 `BeginAuraRecompute`。
        //
        //  **调用方（本批不动）**：动作类型 47 那一拍在 `RuleCore` / `EffectResolver`（E1 / E2 的文件）；
        //    `BroadcastWhileInPlay` 的场上半已在 `ActionPump.cs:143` 接好（E3 的文件）。
        //    本处只提供**统一入口**，谁接谁调用即可（⛔ 别在别处再写一遍遍历）。
        public static int RemoveExtrinsicBySource(BattleContext ctx, string sourceCardName)
        {
            if (ctx == null || string.IsNullOrEmpty(sourceCardName)) return 0;
            int n = 0;
            for (int p = 0; p < 2; p++)
            {
                var ps = ctx.Players[p];
                if (ps == null) continue;
                for (int s = 0; s < BoardSpec.Size; s++)
                {
                    var u = ps.Board[s];
                    if (u == null) continue;
                    // 🔴 2026-10-29（B95_WRS · 账 636 补）：原版棋盘那一跳是
                    //   `if (CardScript__IsInPlay(card)) CardScript__RemoveExtrinsicEffectsFrom(card);`
                    //   （`decomp_full/BattleManagerSupport__BroadcastRemoveEffectsFrom.c:28-32`：逐条取
                    //   `unitsInPlay(+0x470)` 的元素，**先** `IsInPlay()` 判真、**再**调摘除）。
                    //   `CardScript__IsInPlay.c` = `cardState(+0x228) ∈ {2 inPlay, 15 inPlayTransforming,
                    //   3 inPlayAttacking, 17 inPlayAminingAttack}` —— **`5 waitingToDie` 为假**。
                    //   我们的等价物 = `UnitState.IsInPlayState(ctx)`（`UnitStateCardState.cs:197`，
                    //   派生自 `CardStateOf`：`ctx.IsPendingDeath` ∨ `ctx.DyingThisAction` ⇒ 5）。
                    //   ⚠️ 补闸前的前提已核：待死单位**仍挂在 `Board` 上**（`RuleCore.CleanupDeaths` 才
                    //   `BoardSlots.RemoveAt`）⇒ 不补闸就会把「已判死、只剩动画窗口」的单位也扫进去。
                    //   📌 可观测性：本方法现读**全仓 0 个调用点**（`grep -rn RemoveExtrinsicBySource` 只命中它
                    //   自己的声明）⇒ 本次补闸**零可观测**、不改 `play check` 指纹。接线那天起，差别只有一格：
                    //   「进了待死队列的单位」不再被撤 extrinsic —— 与原版一致（原版那一跳它就是收不到的）。
                    if (!u.IsInPlayState(ctx)) continue;
                    n += u.RemoveExtrinsicEffectsFrom(sourceCardName);
                }
            }
            return n;
        }
    }
}
