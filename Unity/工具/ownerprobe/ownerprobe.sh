#!/bin/bash
# ownerprobe.sh — net8 快测场入口（会话484）：子代理交回前自己跑 owner 行为断言（⚡ 旁证，不是正式验收；Unity 仍权威）
#
# 用法（Git Bash / Windows）：
#   bash Unity/工具/ownerprobe/ownerprobe.sh B483_Ash73_Assert          # 增量构建 + 跑一个断言（会话489起默认 --brief 摘要；要完整原日志加 --full 或 -q/-v/--diag）
#   bash Unity/工具/ownerprobe/ownerprobe.sh B483_Ash73 B482_Rally97    # 多个：各起独立进程顺序跑（_Assert 后缀可省）
#   bash Unity/工具/ownerprobe/ownerprobe.sh all                        # 跑本构建里编进来的全部已验证断言（各自独立进程；多目标默认并行，会话487优化）
#   bash Unity/工具/ownerprobe/ownerprobe.sh -j 1 all                    # 强制顺序跑（旧行为）；-j N/--jobs N 指定并发进程数（默认 min(8,CPU)；OWNERPROBE_JOBS 环境变量可覆盖）
#   bash Unity/工具/ownerprobe/ownerprobe.sh --brief all               # 会话488：只回 SUMMARY/baseline/GREEN|RED/FAIL|GAP 行（压掉产品日志噪声；输出体积 −95%+，排查仍用 -v/-q 全量）
#   bash Unity/工具/ownerprobe/ownerprobe.sh --list                     # 列出已编进来的断言与 Unity 基线
#   bash Unity/工具/ownerprobe/ownerprobe.sh -v B482_Gsc45_Assert       # 打印全部 PASS/FAIL 细节
#   bash Unity/工具/ownerprobe/ownerprobe.sh --diag B483_Ash73_Assert   # 附 JsonUtility 兼容层诊断计数
#   bash Unity/工具/ownerprobe/ownerprobe.sh --extra <scratch/My_Assert.cs> My_Assert   # 临时带 1 个未入 csproj 的断言文件（会强制重编并清掉旧的临时 extra）
#   其它选项原样转给宿主：-q --no-baseline --expect pass=N,fail=N,gap=N --resources <dir> --verbose
#   脚本自身：--no-build（只用现有 dll）· --build-only（只构建，量构建耗时）· --rebuild（清本工具 bin/obj 后重建）
#
# 退出码（宿主 Program.cs 约定，脚本不吃掉）：0=全绿且命中 Unity 基线 · 1=断言 FAIL/GAP 或基线不符 · 2=编译失败/宿主异常/无汇总行 · 64=用法错
#   ⚠️ 构建失败一律停（rc=2），⛔ 不拿旧 dll 冒充本次读数（同 ruleprobe.sh A1466 的教训）。
set -u
CALLER_PWD="$PWD"
TOOL_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
TOOL_WIN="$(cd "$TOOL_DIR" && pwd -W 2>/dev/null || echo "$TOOL_DIR")"
DLL="$TOOL_WIN/bin/Debug/net8.0/ownerprobe.dll"

PASS=(); TARGETS=(); EXTRAS=()
SKIP_BUILD=0; BUILD_ONLY=0; LIST=0; REBUILD=0; JOBS=0; BRIEF=0; FULL=0; EXPLICIT=0
while [ $# -gt 0 ]; do
  case "$1" in
    --no-build) SKIP_BUILD=1; shift ;;
    --brief) BRIEF=1; FULL=0; EXPLICIT=1; shift ;;   # 显式：只重放宿主摘要/失败行（不改宿主输出、不改判定）
    --full|--no-brief) FULL=1; BRIEF=0; EXPLICIT=1; shift ;;   # 旧详细输出（产品日志全量）
    -j|--jobs)
      if [ $# -lt 2 ]; then echo "ownerprobe.sh: $1 缺并发数"; exit 64; fi
      case "$2" in ''|*[!0-9]*) echo "ownerprobe.sh: $1 需要正整数：$2"; exit 64 ;; esac
      JOBS="$2"; shift 2 ;;
    --jobs=*)
      v="${1#--jobs=}"; case "$v" in ''|*[!0-9]*) echo "ownerprobe.sh: --jobs= 需要正整数：$v"; exit 64 ;; esac
      JOBS="$v"; shift ;;
    --build-only) BUILD_ONLY=1; shift ;;
    --rebuild) REBUILD=1; shift ;;
    --extra) if [ $# -lt 2 ]; then echo "ownerprobe.sh: --extra 缺文件路径"; exit 64; fi; EXTRAS+=("$2"); shift 2 ;;
    --extra=*) EXTRAS+=("${1#--extra=}"); shift ;;
    --list|-h|--help) LIST=1; PASS+=("$1"); shift ;;
    --resources)
      if [ $# -lt 2 ]; then echo "ownerprobe.sh: --resources 缺参数"; exit 64; fi
      rdir="$2"
      if [ ! -d "$rdir" ] && [ -d "$CALLER_PWD/$rdir" ]; then rdir="$CALLER_PWD/$rdir"; fi
      if [ -d "$rdir" ]; then
        rabs="$(cd "$rdir" && pwd)"
        if command -v cygpath >/dev/null 2>&1; then rdir="$(cygpath -m "$rabs")"; else rdir="$rabs"; fi
      fi
      PASS+=("--resources" "$rdir"); EXPLICIT=1; shift 2 ;;
    --expect) if [ $# -lt 2 ]; then echo "ownerprobe.sh: --expect 缺参数"; exit 64; fi; PASS+=("$1" "$2"); shift 2 ;;
    --) shift; while [ $# -gt 0 ]; do TARGETS+=("$1"); shift; done ;;
    -*) PASS+=("$1"); EXPLICIT=1; shift ;;
    *) TARGETS+=("$1"); shift ;;
  esac
done

# ---- 构建（在工具目录里；dotnet 要 Windows 盘符路径）----
EXTRA_WIN=""
if [ "${#EXTRAS[@]}" -gt 1 ]; then
  echo "ownerprobe.sh: --extra 一次只支持 1 个文件（MSBuild 单文件属性）；多个请直接在 ownerprobe.csproj 的「被测断言」组加 <Compile Include=.../> 行（推荐），或分次跑。"
  exit 64
fi
for f in ${EXTRAS[@]+"${EXTRAS[@]}"}; do
  if [ ! -f "$f" ]; then
    if [ -f "$CALLER_PWD/$f" ]; then f="$CALLER_PWD/$f"; else echo "ownerprobe.sh: --extra 找不到文件：$f"; exit 64; fi
  fi
  abspath="$(cd "$(dirname "$f")" && pwd)/$(basename "$f")"
  if command -v cygpath >/dev/null 2>&1; then w="$(cygpath -m "$abspath")"; else w="$abspath"; fi
  EXTRA_WIN="$w"
done

if [ "$LIST" = "1" ] && [ "${PASS[0]:-}" = "-h" -o "${PASS[0]:-}" = "--help" ]; then
  # 帮助走宿主 Usage（无需构建）
  dotnet "$DLL" --help 2>/dev/null || { echo "ownerprobe.sh: dll 未构建；先跑一次不带参数的构建或 bash ownerprobe.sh --list"; exit 2; }
  exit $?
fi

BUILD_RC=0
if [ "$SKIP_BUILD" = "0" ]; then
  cd "$TOOL_DIR" || exit 2
  if [ "$REBUILD" = "1" ]; then rm -rf "$TOOL_DIR/bin" "$TOOL_DIR/obj"; fi
  BUILD_LOG="$(mktemp 2>/dev/null || echo "$TOOL_DIR/_ownerprobe_build.log")"
  BUILD_ARGS=(-v:q --nologo)
  if [ -n "$EXTRA_WIN" ]; then
    if [ "$REBUILD" = "0" ]; then rm -rf "$TOOL_DIR/obj/Debug/net8.0/ownerprobe.dll" "$TOOL_DIR/bin/Debug/net8.0/ownerprobe.dll" 2>/dev/null; fi
    BUILD_ARGS+=("-p:OwnerProbeExtra=$EXTRA_WIN")
  fi
  dotnet build "${BUILD_ARGS[@]}" > "$BUILD_LOG" 2>&1
  BUILD_RC=$?                      # ← 紧跟；后面任何命令都不能插在中间
  if [ "$BUILD_RC" -ne 0 ]; then
    echo "!! ownerprobe 构建失败（dotnet build rc=$BUILD_RC）—— 停下，⛔ 不用旧 dll 接着跑（那会是假读数）。"
    echo "   常见原因：Core/Data/断言里有编译错误；或新断言的 Editor/*.cs 引用了 UnityEngine/UnityEditor/CardPresentation 等本宿主不提供的 API。"
    echo "   ---- 构建输出（error/摘要，最多 30 行）----"
    grep -E 'error|生成失败' "$BUILD_LOG" | sort -u | head -30 | cut -c1-320
    rm -f "$BUILD_LOG"
    exit 2
  fi
  rm -f "$BUILD_LOG"
  cd "$CALLER_PWD" 2>/dev/null || true
fi

if [ "$BUILD_ONLY" = "1" ]; then exit 0; fi

if [ ! -f "$DLL" ]; then echo "!! ownerprobe: 找不到 $DLL（没构建过？去掉 --no-build 再跑）"; exit 2; fi

# ---- --list / --help：直接交宿主 ----
if [ "$LIST" = "1" ]; then
  dotnet "$DLL" ${PASS[@]+"${PASS[@]}"}
  exit $?
fi
if [ "${#TARGETS[@]}" -eq 0 ]; then
  dotnet "$DLL" --help
  exit 64
fi

# ---- all：展开成当前构建里编进来的全部断言（不含 --list/--help/--build-only 等）----
EXPANDED=()
for t in "${TARGETS[@]}"; do
  if [ "$t" = "all" ]; then
    while IFS= read -r n; do [ -n "$n" ] && EXPANDED+=("$n"); done < <(dotnet "$DLL" --list | sed -n 's/^  \([A-Za-z0-9_]*\) .*/\1/p')
  else
    EXPANDED+=("$t")
  fi
done

# ---- 会话487优化：多目标默认并行（每个断言仍是独立 dotnet 进程/独立静态状态）；输出按原顺序整块重放，rc 聚合不变 ----
COUNT=${#EXPANDED[@]}
if [ "$JOBS" = "0" ]; then
  if [ -n "${OWNERPROBE_JOBS:-}" ]; then
    case "$OWNERPROBE_JOBS" in ''|*[!0-9]*) echo "ownerprobe.sh: OWNERPROBE_JOBS 需要正整数"; exit 64 ;; esac
    JOBS="$OWNERPROBE_JOBS"
  elif [ "$COUNT" -gt 1 ]; then
    CJ="$(nproc 2>/dev/null || echo 4)"
    case "$CJ" in ''|*[!0-9]*) CJ=4 ;; esac
    if [ "$CJ" -gt 16 ]; then CJ=16; fi
    # 会话489：内存感知上限（每并发进程预算约512MB；/proc/meminfo 的 MemFree 不可读则只用CPU上限）
    if [ -r /proc/meminfo ]; then
      MF_KB="$(awk '/^MemFree:/{print $2; exit}' /proc/meminfo 2>/dev/null)"
      case "$MF_KB" in ''|*[!0-9]*) MF_KB=0 ;; esac
      if [ "$MF_KB" -gt 0 ]; then
        MJ=$((MF_KB / (512 * 1024)))
        if [ "$MJ" -lt 1 ]; then MJ=1; fi
        if [ "$CJ" -gt "$MJ" ]; then CJ="$MJ"; fi
      fi
    fi
    JOBS="$CJ"
  else
    JOBS=1
  fi
fi
if [ "$JOBS" -lt 1 ]; then JOBS=1; fi
if [ "$JOBS" -gt "$COUNT" ]; then JOBS="$COUNT"; fi

# 会话489：默认即低噪声（未显式指定 --full/--brief 或任何宿主诊断选项 -q/-v/--diag/--resources/--expect…）；旧详细输出可 --full 恢复
if [ "$BRIEF" = "0" ] && [ "$FULL" = "0" ] && [ "$EXPLICIT" = "0" ]; then BRIEF=1; fi

FINAL=0; N_GREEN=0; N_RED=0; N_ERR=0
if [ "$JOBS" -gt 1 ] || [ "$BRIEF" = "1" ]; then
  TMPD="$(mktemp -d "${TMPDIR:-/tmp}/ownerprobe_jobs.XXXXXX")" || { echo "ownerprobe.sh: mktemp 失败"; exit 2; }
  IDX=0
  while [ "$IDX" -lt "$COUNT" ]; do
    END=$((IDX + JOBS)); if [ "$END" -gt "$COUNT" ]; then END="$COUNT"; fi
    PIDS=()
    K="$IDX"
    while [ "$K" -lt "$END" ]; do
      (
        dotnet "$DLL" ${PASS[@]+"${PASS[@]}"} "${EXPANDED[$K]}" > "$TMPD/$K.out" 2> "$TMPD/$K.err"
        echo $? > "$TMPD/$K.rc"
      ) &
      PIDS+=("$!")
      K=$((K+1))
    done
    for pid in "${PIDS[@]}"; do wait "$pid"; done
    IDX="$END"
  done
  K=0
  while [ "$K" -lt "$COUNT" ]; do
    if [ "$BRIEF" = "1" ]; then
      # 会话488：只留宿主判定行与断言 FAIL/GAP 行（产品 Log/Warning/Error 噪声不进模型上下文）；判定/rc 完全来自捕获的原始输出。
      grep -aE '^\[ownerprobe\] (SUMMARY|baseline|GREEN|RED|EXCEPTION)' "$TMPD/$K.out" 2>/dev/null
      grep -aE '^\[[A-Za-z0-9_]+\] (FAIL|GAP) ' "$TMPD/$K.out" 2>/dev/null
      grep -aE '^\[ownerprobe\] (EXCEPTION|RED)' "$TMPD/$K.err" >&2 2>/dev/null
    else
      cat "$TMPD/$K.out" 2>/dev/null
      cat "$TMPD/$K.err" >&2 2>/dev/null
    fi
    rc="$(cat "$TMPD/$K.rc" 2>/dev/null || echo 2)"
    if [ "$rc" = "0" ]; then N_GREEN=$((N_GREEN+1)); elif [ "$rc" = "2" ] || [ "$rc" = "64" ]; then N_ERR=$((N_ERR+1)); else N_RED=$((N_RED+1)); fi
    if [ "$FINAL" = "0" ]; then FINAL=$rc
    elif [ "$rc" = "2" ] || [ "$rc" = "64" ]; then FINAL=$rc
    elif [ "$rc" = "1" ] && [ "$FINAL" = "0" ]; then FINAL=1; fi
    K=$((K+1))
  done
  rm -rf "$TMPD"
else
  for t in "${EXPANDED[@]}"; do
    dotnet "$DLL" ${PASS[@]+"${PASS[@]}"} "$t"
    rc=$?                          # ← 必须在任何 echo/赋值之前取
    if [ "$rc" = "0" ]; then N_GREEN=$((N_GREEN+1)); elif [ "$rc" = "2" ] || [ "$rc" = "64" ]; then N_ERR=$((N_ERR+1)); else N_RED=$((N_RED+1)); fi
    if [ "$FINAL" = "0" ]; then FINAL=$rc
    elif [ "$rc" = "2" ] || [ "$rc" = "64" ]; then FINAL=$rc
    elif [ "$rc" = "1" ] && [ "$FINAL" = "0" ]; then FINAL=1; fi
  done
fi
if [ "${#EXPANDED[@]}" -gt 1 ]; then
  echo "[ownerprobe.sh] BATCH done: green=$N_GREEN red=$N_RED err=$N_ERR total=${#EXPANDED[@]} rc=$FINAL"
fi
exit $FINAL
