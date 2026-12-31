// gatekit selftest harness · net8 离屏执行共享校验器 GateCore 对 jobs.json 逐例判定 → results.json。
// 只读 JSON 输入/输出；不跑 Unity/Player/游戏，不引用 RuleEngine 产品源码。
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace Gatekit
{
    public sealed class TruthJob { public string id, lane, canonAbility, kw; public TruthCard truth; public string[] canonLogic; }
    public sealed class RuntimeJob { public string id, lane; public int entry; public RtCard runtime; }
    public sealed class Jobs { public List<TruthJob> truth; public List<RuntimeJob> runtime; }
    public sealed class TruthOut { public string id; public bool ok, drift; public string reason; public int entry; public int[] kinds, expiries, traits, traitValues, shapes; }
    public sealed class RuntimeOut { public string id; public bool ok, drift; public string reason; }
    public sealed class Outputs { public List<TruthOut> truth; public List<RuntimeOut> runtime; }

    public static class Program
    {
        static JsonSerializerOptions Opts()
        {
            var o = new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true };
            return o;
        }

        public static int Main(string[] args)
        {
            if (args.Length < 2) { Console.Error.WriteLine("usage: GateHarness jobs.json results.json"); return 2; }
            var opts = Opts();
            var jobs = JsonSerializer.Deserialize<Jobs>(File.ReadAllText(args[0], Encoding.UTF8), opts);
            var outp = new Outputs { truth = new List<TruthOut>(), runtime = new List<RuntimeOut>() };
            if (jobs.truth != null)
                foreach (var j in jobs.truth)
                {
                    var lane = GateRegistry.Find(j.lane);
                    var r = lane == null ? GateResult.Reject("unknown lane " + j.lane, false) : GateTruth.Check(lane, j.truth, j.canonAbility, j.canonLogic, j.kw);
                    var o = new TruthOut { id = j.id, ok = r.Ok, drift = r.Drift, reason = r.Reason ?? "", entry = r.Entry };
                    if (r.Ok && r.Rows != null)
                    {
                        o.kinds = r.Rows.Select(x => x.BuffType).ToArray(); o.expiries = r.Rows.Select(x => x.Expiry).ToArray();
                        o.traits = r.Rows.Select(x => x.Trait).ToArray(); o.traitValues = r.Rows.Select(x => x.TraitValue).ToArray(); o.shapes = r.Rows.Select(x => x.Shape).ToArray();
                    }
                    outp.truth.Add(o);
                }
            if (jobs.runtime != null)
                foreach (var j in jobs.runtime)
                {
                    var lane = GateRegistry.Find(j.lane);
                    GateResult r;
                    if (lane == null || j.entry < 0 || j.entry >= lane.Entries.Length) r = GateResult.Reject("bad lane/entry", true);
                    else r = GateRuntime.Check(lane, lane.Entries[j.entry], j.runtime);
                    outp.runtime.Add(new RuntimeOut { id = j.id, ok = r.Ok, drift = r.Drift, reason = r.Reason ?? "" });
                }
            File.WriteAllText(args[1], JsonSerializer.Serialize(outp, opts), new UTF8Encoding(false));
            Console.WriteLine("gatekit harness: truth=" + outp.truth.Count + " runtime=" + outp.runtime.Count + " accepts=" + (outp.truth.Count(x => x.ok) + outp.runtime.Count(x => x.ok)));
            return 0;
        }
    }
}
