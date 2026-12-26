// WarpforgeAudio.cs — 音频通道：三根音量滑块 → `AudioMixer`（原版 `SoundManager` 的对应物）
//
// 原版做法（`资料/普查产出_0918/第18行_UI三小条_规格.md` §②，逐条有反编译出处）：
//   · 写的是 **`AudioMixer.SetFloat("Volume" + MixerType 枚举名, dB)`** ——
//     既不是 `AudioListener.volume`，也不是直接改 `AudioSource.volume`
//   · `dB = (v == 0f) ? -80f : Mathf.Log10(v) * 20f`，`v` 是线性 0..1
//   · 四通道入参：`Music ← 音乐量 × 倍率` · `Voices ← 语音量` · `FX ← 音效量` · `Jingles ← 音效量`（**与 FX 同值**）
//   · **存档只存音乐**：`PlayerPrefs` 只有一个 key `"MusicVolume"`
//     （音效/语音**不落盘**，每次进来都是满音量 —— 这是原版行为，不是漏做）
//   · 默认值三者都是 **1.0（满音量）**
//
// mixer 本体：`Resources/Audio/Main Mixer`（自己建的，见 `Assets/CardPresentation/Editor/AudioSetup.cs`
// 与 `工具/setup_audio_mixer.py` 的三步说明）。组名 `Master/FX/Music/Voices/Jingles` 与原版一致。
using System.Collections.Generic;   // 🆕 2026-10-27（账 12/80）：`HashSet` 给快照缺件的出声去重
using UnityEngine;
using UnityEngine.Audio;
using WarpforgeVFX;

namespace CardPresentation
{
    public static class WarpforgeAudio
    {
        /// <summary>`Resources.Load&lt;AudioMixer>(...)` 的路径。</summary>
        public const string MixerResource = "Audio/Main Mixer";
        /// <summary>原版 `GameStaticData.MUSIC_PLAYER_PREFS_VOLUME` —— **唯一**落盘的那个。</summary>
        public const string MusicPrefKey = "MusicVolume";
        /// <summary>原版 `MusicManager.musicVolumeMultiplier` = **0.2**（`bundle_staticgeneralassets_assets_all/MonoBehaviour/MonoBehaviour_-1722128571091716916.json` 实读；⚠️ 2026-10-26 订正 —— 原来这里写「预制体里**查不到默认值** ⇒ 按 1.0 处理」，**是错的**）· 它**乘在 mixer 的 `VolumeMusic` 上**（`PlayerDataManager__SetMusicAndFxVolumes.c` → `SoundManager__SetMixerVolume.c` 的 `dB = Log10(v)×20`），**不在 `AudioSource.volume` 上**（那边恒 1.0：`MusicManager__PlayMusic.c:71-78` 的 Instant 档强写静态表[0]，原版两源序列化 `m_Volume` 也是 1.0，见 `ShellRuntime.MusicSourceVolume`）· ⇒ 原版总增益 = **源 1.0 × mixer(存档 × 0.2) = 0.2 × 存档**，我们必须是同形（0.2 **只在这一格乘一次**，⛔ 别在源侧再乘一次 ⇒ 那是原版的 1/5）| 调度台 2026-10-26 裁定（与 `ShellRuntime` 侧的 1.0 配对；`Editor/ShellScene.cs` 有一条 ★ 断言钉住这一对）。</summary>
        public const float MusicVolumeMultiplier = 0.2f;

        /// <summary>线性 0..1。⚠️ **取值前先 `Ensure()`** —— 这三个是**自动属性**，`Ensure()` 之前它们是
        /// **0**（不是 1）。踩过：设置面板在 `Ensure()` 之前建，三根滑块全画在 0 上。</summary>
        public static float Music { get { Ensure(); return _music; } }
        public static float SoundFx { get { Ensure(); return _fx; } }
        public static float VoiceOver { get { Ensure(); return _vo; } }
        static float _music = 1f, _fx = 1f, _vo = 1f;

        static AudioMixer _mixer;
        static bool _tried;
        public static bool Ready { get { Ensure(); return _mixer != null; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void AutoInit() { Ensure(); }

        public static void Ensure()
        {
            if (_tried) return;
            _tried = true;

            // ⚠️ 这里**必须用后备字段**，不能走上面那三个属性 —— 它们会再调 `Ensure()`，无限递归。
            _music = _fx = _vo = 1f;
            // 只有音乐有存档（原版行为）
            if (PlayerPrefs.HasKey(MusicPrefKey)) _music = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicPrefKey, 1f));
            // 🆕 2026-12-26（会话447）：三个 `GameStaticData` 音量格是活镜像（原版滑块写的就是它们）。本类
            // `Ensure()` 在 `BeforeSceneLoad` 自启时把音乐从 `PlayerPrefs` 读回来，但旧码没同步镜像 ⇒ 第一拍
            // 读 `GameStaticData.MusicVolume` 仍是出厂 1.0（FX/语音的持久值由启动后 `LocalPlayerDataStore.Apply`
            // 灌进来，这里先对齐出厂/本地值）。真源仍是本类 `_music/_fx/_vo`，⛔ 不反向读镜像。
            GameStaticData.MusicVolume = _music;
            GameStaticData.SoundFxVolume = _fx;
            GameStaticData.VoiceOversVolume = _vo;

            _mixer = Resources.Load<AudioMixer>(MixerResource);
            if (_mixer == null)
            {
                // 不许静默失败：没有 mixer = 三根滑块**一点作用都没有**
                Debug.LogWarning($"[Audio] `Resources/{MixerResource}` 加载不到 —— 三根音量滑块不会起作用。" +
                                 "建法见 `Assets/CardPresentation/Editor/AudioSetup.cs` 文件头的三步。");
                return;
            }

            ApplyAll();
            RouteEffectSounds();
        }

        static void ApplyAll()
        {
            Write("VolumeMusic", _music * MusicVolumeMultiplier);
            Write("VolumeVoices", _vo);
            Write("VolumeFX", _fx);
            Write("VolumeJingles", _fx);       // 原版：Jingles 与 FX 同值
        }

        /// <summary>特效那条路（`WFSoundPlayer`）统一挂在 FX 组上。</summary>
        static void RouteEffectSounds()
        {
            var groups = FxMixer != null ? FxMixer.FindMatchingGroups("General") : null;
            if (groups != null && groups.Length > 0) WFSoundPlayer.FxGroup = groups[0];
            else Debug.LogWarning("[Audio] 子 mixer `Audio/FX` 里找不到 `General` 组 —— 特效音效不会受音效滑块影响");

            var vg = _mixer.FindMatchingGroups("Voices");
            if (vg != null && vg.Length > 0) VoicesGroup = vg[0];
            else Debug.LogWarning("[Audio] mixer 里找不到 `Voices` 组 —— 单位语音不会受语音滑块影响");

            var mg = MusicMixer != null ? MusicMixer.FindMatchingGroups("General") : null;
            if (mg != null && mg.Length > 0) MusicGroup = mg[0];
            else Debug.LogWarning("[Audio] 子 mixer `Audio/Music` 里找不到 `General` 组 —— **菜单音乐不会受音乐滑块影响**");

            var jg = _mixer.FindMatchingGroups("Jingles");       // 🆕 结算开门的胜/败/平音效
            if (jg != null && jg.Length > 0) JinglesGroup = jg[0];
            else Debug.LogWarning("[Audio] mixer 里找不到 `Jingles` 组 —— 结算开门音效会走 master（**声音照出**，只是不跟音效滑块）");
        }

        /// <summary>单位语音那条路（`UnitChatPanel` / `CardDisplayWindow`）挂的组。
        /// ⚠️ 那两个 `AudioSource` 是**在建面板时** `AddComponent` 出来的，所以它们读这个属性时
        /// 可能早于 `Ensure()` —— 属性会**先 `Ensure()` 再取**，顺序上不会漏。</summary>
        public static AudioMixerGroup VoicesGroup
        {
            get { Ensure(); return _voicesGroup; }
            private set { _voicesGroup = value; }
        }
        static AudioMixerGroup _voicesGroup;

        /// <summary>**音乐**那条路（`ShellRuntime` 的菜单音乐）挂的组。
        /// 🆕 2026-09-22 补：原来只有 `VoicesGroup`，音乐没走 mixer ⇒ **音乐滑块对它无效**。
        /// 组名实证：原版 Mixer（`bundle_audiocontrol_assets_all`）= `Main Mixer`，组有
        /// `Master · General(FX) · General(Music) · Voices · Jingles · BattleGroup Low/Medium/High`。</summary>
        public static AudioMixerGroup MusicGroup
        {
            get { Ensure(); return _musicGroup; }
            private set { _musicGroup = value; }
        }
        static AudioMixerGroup _musicGroup;

        /// <summary>**Jingles** 那条路（结算开门的「胜/败/平」音效）挂的组。
        /// 🆕 2026-09-27 补：原来是**零音效**（`EndBattleDoors` 的三支 cue 一支都没接），
        /// 接的时候要照原版挂对组（`SoundManager.Play2D(cue, MixerType.Jingles /*=3*/)`）。
        /// ⚠️ 音量上它**与 FX 同值**（`VolumeJingles = _fx`，见 `ApplyAll`），
        /// 所以接错了**听不出差别** —— 正因如此才要照字段接对，别靠耳朵判。</summary>
        public static AudioMixerGroup JinglesGroup
        {
            get { Ensure(); return _jinglesGroup; }
            private set { _jinglesGroup = value; }
        }
        static AudioMixerGroup _jinglesGroup;

        static void Write(string param, float v)
        {
            if (_mixer == null) return;
            _mixer.SetFloat(param, v <= 0f ? -80f : Mathf.Log10(v) * 20f);
        }

        // ============================================================ Jingles 播放口
        // 🔴 **2026-10-17（音效线 `W_G`）新增的唯一一个播放口** —— 为什么要单开：
        //   `WarpforgeVFX.WFSoundPlayer` 把音源**写死挂 `FxGroup`**（它那条是特效音效，原版走 `MixerType.FX`），
        //   而壳侧有两条原版 cue 走 **`MixerType.Jingles`（= 3）**：
        //     · `BoosterPackOpenWindow` 的拆包声（`BoosterPackVisualItem.openBoosterPack`，`BoosterPackVisualItem__Initialize.c` 末段 `Play2D(...,3)`）
        //     · 开卡包逐张的稀有度声（`CardInBoosterPack.ChangeState(3)`，`SoundManager__Play2D(...,3)`）
        //   ⚠️ 它们在 mixer 里**音量恰好与 FX 同值**（`ApplyAll` 的 `VolumeJingles = _fx`）⇒
        //     塞回 FX 组**听不出差别**，所以只能照字段接、不能靠耳朵验（同一条坑 → `JinglesGroup` 的注释）。
        //   ⛔ 别把 `WFSoundPlayer` 改成带组参数的重载：它服务的是一整族特效音效，改它等于给那 900+ 条
        //     开一个「可以接错组」的口子；这里只服务壳侧两条，单独一个音源最省事。
        static AudioSource _jingle;
        static readonly System.Random _jingleRng = new System.Random(20261017);

        /// <summary>按 cue 播一条到 **Jingles** 组（随机挑 clip / 音高 / 音量，照原版 cue 的区间）。
        /// 返回真的播出去的那条 clip（没播 = null）。语义对齐 `WFSoundPlayer.Play(cue, …)`。</summary>
        public static AudioClip PlayJingle(WarpforgeVFX.WFSoundCue cue)
        {
            if (cue == null) return null;
            // 冷却闸 → `WFSoundPlayer.CanPlayByCooldown`（原版 `AudioCue__ConfigAudioSource.c:19-21` 的闸 + `:31` 先写戳、再挑 clip）
            if (!WarpforgeVFX.WFSoundPlayer.CanPlayByCooldown(cue)) { JingleThrottled++; return null; }
            var clip = WarpforgeVFX.WFSoundBank.PickClip(cue, _jingleRng); if (clip == null || !WarpforgeVFX.WFSoundPlayer.Enabled) return null;   // 挑不到已警告 / 批处理自检不出声

            if (_jingle == null)
            {
                var go = new GameObject("WFJinglePlayer");
                // 与 `WFSoundPlayer.Rent()` 同一条规矩：批处理自检里的运行时对象**别存进场景**
                // （判据 → `WFSoundPlayer` 的 `A1534` 注释）。
                go.hideFlags = HideFlags.DontSave;
                if (Application.isPlaying) Object.DontDestroyOnLoad(go);
                _jingle = go.AddComponent<AudioSource>();
                _jingle.playOnAwake = false;
                _jingle.spatialBlend = 0f;                     // `Play2D`
            }

            float pitch = Mathf.Lerp(cue.minPitch, cue.maxPitch, (float)_jingleRng.NextDouble());
            float vol = Mathf.Lerp(cue.minVolume, cue.maxVolume, (float)_jingleRng.NextDouble());
            _jingle.outputAudioMixerGroup = JinglesGroup;
            _jingle.pitch = pitch <= 0f ? 1f : pitch;
            _jingle.PlayOneShot(clip, vol);
            return clip;
        }

        // ---- 三根滑块的入口（值都是线性 0..1）----
        // 🔴 **2026-11-02（`B120-W17` · `B120-F20`）：三个 setter 都顺手同步 `GameStaticData` 的镜像。**
        //   原版口径 = **静态量是唯一真相、mixer 由它派生**（不是一个镜像）：
        //     · `MediaTab.MusicValueChange / SoundFXValueChange / VoiceOversValueChange`
        //       （`out_cpp2il_dev_ilspy/MediaTab.cs:131-147`）= `GameStaticData.<X>Volume = newValue;`
        //       → `PlayerDataManager.SetMusicAndFxVolumes()`；
        //     · `PlayerDataManager.cs:10438-10439` = `SetMixerVolume(FX, GameStaticData.SoundFxVolume)` /
        //       `SetMixerVolume(Jingles, 同一个静态量)` ⇒ **滑块写静态量、mixer 读静态量**；
        //     · `BattleSettingsWindow.cs:240` / `MediaTab.cs:23` 打开窗时也**读那个静态量**回填滑块。
        //   我们的单源在 `WarpforgeAudio`（`GameStaticData` 那三格只当镜像，见 `Shell/GameStaticData.cs` 文件头），
        //   而镜像原来**只在 `LocalPlayerData.Apply`（读档 / 关窗写档）时刷** ⇒ 滑块拖完到下次 Apply 之间，
        //   `GameStaticData.SoundFxVolume` 是**旧值**（`B120-W10` §六·2 记过这条）。⇒ 在滑块这一拍同步过来。

        public static void SetMusic(float v)
        {
            Ensure();
            _music = Mathf.Clamp01(v);
            GameStaticData.MusicVolume = _music;            // 镜像（判据见上面那段：原版滑块写的就是这个静态量）
            Write("VolumeMusic", _music * MusicVolumeMultiplier);
            PlayerPrefs.SetFloat(MusicPrefKey, _music);     // 原版只存这一个
            PlayerPrefs.Save();
        }

        public static void SetSoundFx(float v)
        {
            Ensure();
            _fx = Mathf.Clamp01(v);
            GameStaticData.SoundFxVolume = _fx;              // 镜像（原版 `MediaTab.SoundFXValueChange` 先写它、mixer 再读它）
            Write("VolumeFX", _fx);
            Write("VolumeJingles", _fx);                    // 原版：与 FX 同值，且**不落盘**
        }

        public static void SetVoiceOver(float v)
        {
            Ensure();
            _vo = Mathf.Clamp01(v);
            GameStaticData.VoiceOversVolume = _vo;           // 镜像（`MediaTab.VoiceOversValueChange` 同一形状）
            Write("VolumeVoices", _vo);                     // 原版：**不落盘**
        }

        // ══════════════════════════════════════════════════════════════════════════════════════
        //  🆕 2026-12-27（会话449 真机验收残余 · m004_restart）：把三个 `GameStaticData` 音量**活镜像**重新对齐到本类真值
        //  症状：拖三条音量 → 关窗（总档写 music18/fx16/vo19）→ 新进程同隔离根重启：
        //    `LocalPlayerDataStore.LoadAtStartup → Apply` 已把 `_music/_fx/_vo` 与 mixer 还原成 .18/.16/.19（audible/UI 持久化正常），
        //    但随后 `MainMenuRuntime.Awake` 第 2 句 `GameStaticData.LoadSharedDefaultValues()` 又把三格静态镜像写回出厂 1.0/1.0/1.0
        //    （`GameStaticData.cs` 那是原版「默认值快照」语义，⛔ 不改它）⇒ 重启后探针读到 `gameStaticData.*VolumeMirror = 1`
        //    与真值不符。`Apply` 若晚于 Awake 跑则本来就会把镜像写对；只在「Apply 先、Awake 后」这一时序出现。
        //  修法：本类是真源（`_music/_fx/_vo`，每个 setter 与 `Ensure()` 都写镜像）。公开本方法，由 `MainMenuRuntime.Awake`
        //    在 `LoadSharedDefaultValues()` **之后**调用一次 ⇒ 无论 LoadSharedDefaultValues 在 Apply 前/后，启动完成后三镜像恒等真值。
        //  ⚠️ 本方法只做三句 `GameStaticData.<X>Volume = _x` + 变化时一条日志：
        //    ⛔ 不写 PlayerPrefs / 不改 mixer 浮点 / 不碰存档与文件 / 不调用任何 setter（只 `Ensure()` 幂等确保初值已读）。
        //    批处理/自检/编辑态安全（`Ensure()` 只在首次加载 `Resources/Audio/Main Mixer`）。
        //  ══════════════════════════════════════════════════════════════════════════════════════
        /// <summary>把 `GameStaticData.MusicVolume / SoundFxVolume / VoiceOversVolume` 三个活镜像重新对齐到
        /// <see cref="WarpforgeAudio"/> 真值（`_music/_fx/_vo`）。启动时 `LoadSharedDefaultValues()` 写回出厂快照后调用；
        /// 不写盘、不动 mixer、不改真源。返回是否发生过对齐（镜像原本有偏差 ⇒ true）。</summary>
        public static bool ResyncGameStaticMirrors()
        {
            Ensure();                                          // 幂等：首启已由 AutoInit(BeforeSceneLoad) 跑过；这里只保证真值已就绪
            float m0 = GameStaticData.MusicVolume, fx0 = GameStaticData.SoundFxVolume, vo0 = GameStaticData.VoiceOversVolume;
            GameStaticData.MusicVolume = _music;
            GameStaticData.SoundFxVolume = _fx;
            GameStaticData.VoiceOversVolume = _vo;
            bool changed = !Mathf.Approximately(m0, _music) || !Mathf.Approximately(fx0, _fx) || !Mathf.Approximately(vo0, _vo);
            if (changed)
                Debug.Log("[Audio] ResyncGameStaticMirrors：GameStaticData 音量镜像 "
                        + m0.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "/"
                        + fx0.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "/"
                        + vo0.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + " → 真值 "
                        + _music.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "/"
                        + _fx.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "/"
                        + _vo.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)
                        + "（源 = WarpforgeAudio 真源；不写盘、不动 mixer）");
            return changed;
        }

        /// <summary>四个暴露参数认不认得（自检用）。**名字对不上 `GetFloat` 会返回 false** ——
        /// 这是「滑块到底连没连到 mixer」唯一能在批处理里验到的硬证据。</summary>
        public static bool ParamsOk
        {
            get
            {
                Ensure();
                if (_mixer == null) return false;
                float v;
                return _mixer.GetFloat("VolumeFX", out v)
                    && _mixer.GetFloat("VolumeMusic", out v)
                    && _mixer.GetFloat("VolumeVoices", out v)
                    && _mixer.GetFloat("VolumeJingles", out v);
            }
        }

        /// <summary>自检用：把三档读回来（`ApplyAll` 之后再读，验「设进去的确实到了 mixer」）。</summary>
        public static string Dump()
        {
            Ensure();
            if (_mixer == null) return "mixer=null";
            float m, v, f, j;
            bool okM = _mixer.GetFloat("VolumeMusic", out m);
            bool okV = _mixer.GetFloat("VolumeVoices", out v);
            bool okF = _mixer.GetFloat("VolumeFX", out f);
            bool okJ = _mixer.GetFloat("VolumeJingles", out j);
            return $"Music={Music:F2}{(okM ? $"({m:F1}dB)" : "(**)")} · FX={SoundFx:F2}{(okF ? $"({f:F1}dB)" : "(**)")}"
                 + $" · Jingles{(okJ ? $"({j:F1}dB)" : "(**)")} · Voices={VoiceOver:F2}{(okV ? $"({v:F1}dB)" : "(**)")}";
        }

        // ══════════════════════════════════════════════════════════════════════════════════════
        //  🆕 **2026-10-27（音频线 `B9` 第四批 · 账 12 / 80）：mixer 快照**
        //  判据（第一权威 = `d:/2/tools/cpp2il/out_cpp2il_dev_ilspy/`，逐方法实读）：
        //   · `AudioMixerAddresableReferences.GetSnapshot(SnapshotsType)`（`:90` 起）：
        //     遍历 `AudioMixerReference<SnapshotsType, AudioMixerSnapshot>[] snapshots`，
        //     取**第一个类型对得上的**并返回那个 `AudioMixerSnapshot`；一个都不匹配 ⇒ **返回 null**（不抛）。
        //   · `SoundManager.ToggleSFX(bool option, bool instant = false)`（`:596-602`）：
        //       `snap = option ? sfxOnSnapshot : sfxOffSnapshot;`
        //       `timeToReach = ((instant ? 1 : 0) ^ 1) * 2f;`   ⇒ **instant ⇒ 0 s · 否则 2 s**
        //       `snap.TransitionTo(timeToReach);`
        //   · `SnapshotsType`（`il2cpp_out/dump.cs:17953-17962`）六个值**逐字照抄**：
        //       `FxNormal=0 · FxNoVolume=1 · MusicBattleMusicLow=2 · MusicBattleMusicMedium=3 ·
        //        MusicBattleMusicHigh=4 · MusicBattleMusicNoMusic=5`
        //  ✅ **资产侧已补齐（2026-10-31 `B109_E17`）**：`Resources/Audio/` 现读**三份** mixer ——
        //     `Main Mixer.mixer`（5 组 / 1 快照 `Snapshot` / 5 条暴露参数 / `m_SuspendThreshold = −50`）·
        //     `Music.mixer`（5 组 / 5 快照，输出挂主 mixer 的 `Music` 组）· `FX.mixer`（2 组 / 2 快照，挂 `FX` 组）。
        //     判据 = 原版 `bundle_audiocontrol_assets_all` 的三份 `AudioMixerController`（`B109_R11` §1）。
        //     ⚠️ 三份 YAML 能否被 Unity 6000.3 认，**要在 Unity 里跑一次 `AudioSetup.Verify` 才知道**（本批没跑）。
        //  🔴 **2026-10-31 订正（`B109_E17`，铁律 5）**：原来这里写「六个快照名是我们自己设计的」——
        //     **不成立**。原版名字就在子 mixer 的 YAML 里（`Music.mixer` / `FX.mixer` 的
        //     `AudioMixerSnapshotController.m_Name`）：FX = `General` / `NoVolume`；
        //     Music = `General` / `BattleMusicLow` / `BattleMusicMedium` / `BattleMusicHigh` / `NoBattleMusic`。
        //     三份 mixer 已按原版建回来（主 `Snapshot` · FX 2 条 · Music 5 条 = 8 条），快照名照抄、⛔ 别再自造；判据 → `资料/完全复刻/判据/B109_R11_音频mixer.md` §1.4。
        // ══════════════════════════════════════════════════════════════════════════════════════

        /// <summary>原版 `SnapshotsType`（六个值逐字照抄 `dump.cs:17953-17962`）。</summary>
        public enum SnapshotsType
        {
            FxNormal = 0,
            FxNoVolume = 1,
            MusicBattleMusicLow = 2,
            MusicBattleMusicMedium = 3,
            MusicBattleMusicHigh = 4,
            MusicBattleMusicNoMusic = 5,
        }

        /// <summary>六个快照在**原版子 mixer 里的名字**（0/1 在 `FX.mixer`，2..5 在 `Music.mixer`；
        /// 顺序与 <see cref="SnapshotsType"/> 的**枚举值**一一对应（下标 = 枚举值）。判据 = 原版 `m_Name`（`B109_R11` §1.4）。</summary>
        public static readonly string[] SnapshotNames =
        {
            "General",           // FxNormal       = 0 —— FX.mixer
            "NoVolume",          // FxNoVolume     = 1 —— FX.mixer
            "BattleMusicLow",    // MusicBattleMusicLow    = 2 —— Music.mixer
            "BattleMusicMedium", // MusicBattleMusicMedium = 3 —— Music.mixer
            "BattleMusicHigh",   // MusicBattleMusicHigh   = 4 —— Music.mixer
            "NoBattleMusic",     // MusicBattleMusicNoMusic= 5 —— Music.mixer
        };

        static readonly HashSet<string> _warnedSnapshot = new HashSet<string>();
        /// <summary>自检用：`GetSnapshot` 取不到而**出声**过几次（按快照名去重）。</summary>
        public static int SnapshotMisses { get; private set; }

        /// <summary>原版 `AudioMixerAddresableReferences.GetSnapshot(SnapshotsType)` 的等价物。
        /// 取不到 ⇒ `null` + **出声一次**（按名字去重；⛔ 不静默 —— 静默的后果是「切 SFX 开关没反应」）。</summary>
        public static AudioMixerSnapshot GetSnapshot(SnapshotsType snapshotType)
        {
            Ensure();
            int i = (int)snapshotType;
            if (_mixer == null || i < 0 || i >= SnapshotNames.Length) return null;
            string name = SnapshotNames[i];
            var s = FindSnapshotOnOwner(snapshotType, name);
            if (s == null)
            {
                if (_warnedSnapshot.Add(name))
                {
                    SnapshotMisses++;
                    Debug.LogWarning($"[Audio] 找不到快照 `{name}`（`SnapshotsType.{snapshotType}`，应在 "
                                   + (i <= 1 ? "`Resources/Audio/FX.mixer`" : "`Resources/Audio/Music.mixer`")
                                   + "）—— 那是原版结构的一部分（判据 `B109_R11` §1.4）；本条之后不再重复。");
                }
            }
            return s;
        }

        /// <summary>原版 `SoundManager.ToggleSFX(bool option, bool instant)`：切到 FX 子 mixer 的 `General` / `NoVolume` 快照。
        /// <para>过渡时长 = `instant ? 0 : 2`（判据 = ILSpy `SoundManager.cs:601-602` 的
        /// `((instant ? 1 : 0) ^ 1) * 2f`）。⚠️ 快照取不到 ⇒ **什么都不做**（`GetSnapshot` 已出声）。</para></summary>
        public static void ToggleSFX(bool option, bool instant = false)
        {
            var snap = GetSnapshot(option ? SnapshotsType.FxNormal : SnapshotsType.FxNoVolume);
            if (snap == null) return;
            snap.TransitionTo(instant ? 0f : 2f);
        }

        // ══════════════════════════════════════════════════════════════════════════════════════
        //  🆕 **2026-10-31（`B109_E17`）：子 mixer `Audio/Music` · `Audio/FX`**
        //  判据（`资料/完全复刻/判据/B109_R11_音频mixer.md`）：
        //   · 原版是 **3 份 mixer**：`Main Mixer`（Master/FX/Music/Voices/Jingles）＋
        //     `Music`（Master/General/BattleGroupLow/Medium/High，输出挂主 mixer 的 `Music` 组）＋
        //     `FX`（Master/General，挂主 mixer 的 `FX` 组）。
        //   · 路由（§1.6）：战斗 BGM 三条轨 → `Music.BattleGroupLow/Medium/High`；
        //     菜单音乐 → `Music.General`；运行时特效音 → `FX.General`；Voices / Jingles 仍在主 mixer。
        //   · **为什么一定要子 mixer**：原版快照落在子 mixer 的组上、滑块落主 mixer 的组 ⇒
        //     「切快照」与「玩家滑块」是**两根不同的浮点**，互不覆盖（我们原来只有一份 mixer，
        //     两者是同一根 ⇒ 切快照会盖掉滑块）。
        //  ⚠️ 本段**懒加载**（不塞进 `Ensure()`）—— `Ensure()` 上方全是账的落点，加行会让下游行号漂移。
        // ══════════════════════════════════════════════════════════════════════════════════════

        /// <summary>`Resources.Load&lt;AudioMixer&gt;(...)` 的路径（Music 子 mixer）。</summary>
        public const string MusicMixerResource = "Audio/Music";
        /// <summary>同上（FX 子 mixer）。</summary>
        public const string FxMixerResource = "Audio/FX";

        static AudioMixer _musicMixer, _fxMixer;
        static bool _subTried;

        static void EnsureSubMixers()
        {
            if (_subTried) return;
            _subTried = true;
            _musicMixer = Resources.Load<AudioMixer>(MusicMixerResource);
            if (_musicMixer == null)
                Debug.LogWarning($"[Audio] `Resources/{MusicMixerResource}` 加载不到 —— 战斗 BGM 三档快照与菜单音乐路由都会落空"
                               + "（判据 → `资料/完全复刻/判据/B109_R11_音频mixer.md` §1）。");
            _fxMixer = Resources.Load<AudioMixer>(FxMixerResource);
            if (_fxMixer == null)
                Debug.LogWarning($"[Audio] `Resources/{FxMixerResource}` 加载不到 —— 特效音不会走 FX 子 mixer（`MixerType.FX`）。");
        }

        /// <summary>**Music 子 mixer**（`Resources/Audio/Music`）。取不到 ⇒ null（`EnsureSubMixers` 已出声）。</summary>
        public static AudioMixer MusicMixer { get { EnsureSubMixers(); return _musicMixer; } }
        /// <summary>**FX 子 mixer**（`Resources/Audio/FX`）。取不到 ⇒ null（`EnsureSubMixers` 已出声）。</summary>
        public static AudioMixer FxMixer { get { EnsureSubMixers(); return _fxMixer; } }

        /// <summary>战斗 BGM 第 i 条轨该挂的组（0 = Low · 1 = Medium · 2 = High）。
        /// 原版 `BattleMusicManager` 的三条轨就挂在这三个组上（`B109_R11` §1.6 第 1 行）。
        /// ⚠️ 取不到 ⇒ **null + 出声**（挂 null 组 = 声音走 Master，**不跟任何快照/滑块**）。</summary>
        public static AudioMixerGroup BattleGroupGroup(int i)
        {
            EnsureSubMixers();
            if (_musicMixer == null) return null;
            string[] names = { "BattleGroupLow", "BattleGroupMedium", "BattleGroupHigh" };
            int k = Mathf.Clamp(i, 0, 2);
            var g = _musicMixer.FindMatchingGroups(names[k]);
            if (g != null && g.Length > 0) return g[0];
            if (_warnedBattleGroup.Add(names[k]))
                Debug.LogWarning($"[Audio] 子 mixer `Audio/Music` 里找不到 `{names[k]}` 组 —— 第 {k} 条 BGM 轨没有混音组（快照切不动它）。");
            return null;
        }
        static readonly HashSet<string> _warnedBattleGroup = new HashSet<string>();

        /// <summary>某个 `SnapshotsType` 的快照归哪份 mixer（0/1 → FX 子 mixer · 2..5 → Music 子 mixer）。</summary>
        static AudioMixer SnapshotOwner(SnapshotsType t) { return ((int)t <= 1) ? FxMixer : MusicMixer; }

        static AudioMixerSnapshot FindSnapshotOnOwner(SnapshotsType t, string name)
        {
            var mx = SnapshotOwner(t);
            return mx != null ? mx.FindSnapshot(name) : null;
        }

        /// <summary>**8 条**暴露参数全认得（原版：主 mixer 5 条 + Music 子 mixer 3 条；FX 子 mixer 一条都没暴露）。
        /// ⚠️ 与 <see cref="ParamsOk"/>（只验四根滑块那 4 条）分开：那一条被 `AudioSnapshotCheck` / `PlayerBoot` 用着，
        /// ⛔ 别改它的语义。`VolumeMaster` 与三条 `Track*Volume` 在原版**无调用方**（照建、不接 —— 铁律 18·0）。</summary>
        public static bool AllParamsOk
        {
            get
            {
                Ensure();
                EnsureSubMixers();
                float v;
                bool ok = _mixer != null
                       && _mixer.GetFloat("VolumeFX", out v)
                       && _mixer.GetFloat("VolumeJingles", out v)
                       && _mixer.GetFloat("VolumeMaster", out v)
                       && _mixer.GetFloat("VolumeMusic", out v)
                       && _mixer.GetFloat("VolumeVoices", out v);
                if (!ok) return false;
                return _musicMixer != null
                    && _musicMixer.GetFloat("TrackLowVolume", out v)
                    && _musicMixer.GetFloat("TrackMediumVolume", out v)
                    && _musicMixer.GetFloat("TrackHighVolume", out v);
            }
        }

        // ══════════════════════════════════════════════════════════════════════════════════════
        //  🆕 **2026-11-02（`B117-WCOOL3`）：Jingles 冷却的读数口**
        //  判据 = 原版 `SoundManager.Play2D(AudioCue, MixerType.Jingles)` 与 FX 那条走**同一个**
        //  `AudioCue.ConfigAudioSource`（`decomp_full/AudioCue__ConfigAudioSource.c:19-21`）⇒ Jingles 也得有
        //  `timeToPlayAgain` 闸。壳侧 Jingles 消费点 = `WindowSounds`（开包拆包声 / 稀有度声 / 段位升降）；2026-11-02（`B120-W5b`）：它现在**自己判完冷却**再走 `WFSoundPlayer.PlayWithoutCooldown(…, JinglesGroup)`（原版 `SoundManager.Play` 只判一次）⇒ `WarpforgeAudio.PlayJingle` 目前**零生产调用方**（API 保留）。
        //  ⛔ 别以为「Jingles 音量与 FX 同值」就等于可以走 FX 那条（那正是接错的保护色）。
        //  ⚠️ 冷却表与 FX **共用一张**（`WFSoundPlayer._lastAt`，按 cue 资产实例计 —— 原版 `lastTimePlayed`
        //     就住在 `AudioCue` 上，与从哪条路播无关）⇒ 清表请走 `WFSoundPlayer.ResetThrottle()`。
        // ══════════════════════════════════════════════════════════════════════════════════════
        /// <summary>自检用：`PlayJingle` 被 `timeToPlayAgain` 挡掉几次（**不是错** —— 原版就是这么节流）。</summary>
        public static int JingleThrottled { get; private set; }

        /// <summary>自检用：把 Jingles 的节流计数清零（冷却表不在这里 —— 见上面那段注释）。</summary>
        public static void ResetJingleThrottle() { JingleThrottled = 0; }
    }
}
