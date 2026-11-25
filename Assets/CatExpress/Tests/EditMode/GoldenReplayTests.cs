using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CatExpress.Core.Bots;
using CatExpress.Core.LevelData;
using CatExpress.Core.Sim;
using CatExpress.Levels;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace CatExpress.Tests
{
    /// <summary>
    /// GDD 19.5 and plan M1: every stored solution replays to a win through the real simulation, and the event order matches
    /// the prototype oracle exactly (ticks within a small tolerance). A failure here is a port bug (plan S3), never a reason
    /// to weaken the test.
    /// </summary>
    public class GoldenReplayTests
    {
        const int TickTolerance = 2;
        const int MaxTicks = 60 * 240;

        sealed class Entry
        {
            public int Tick;
            public string Name;
            public string Value;

            public override string ToString() => Tick + " " + Name + " " + Value;
        }

        static string GoldenPath(int level, string policy) =>
            Path.Combine(Application.dataPath, "CatExpress", "Data", "Levels", "Golden", "trace-" + level.ToString("0000") + "-" + policy + ".json");

        static LevelDocument LoadDoc(int number)
        {
            var path = Path.Combine(TestLevels.PrototypeDir, "lvl-" + number.ToString("0000") + ".json");
            var issues = new List<ValidationIssue>();
            var doc = LevelReader.Read(File.ReadAllText(path), issues);
            Assert.IsNotNull(doc, TestLevels.Codes(issues));
            return doc;
        }

        static string StateName(TrainState s) => s.ToString().ToLowerInvariant();

        static string StationText(Station s) =>
            s.State.ToString().ToLowerInvariant() + ":" + (s.Color < 0 ? "null" : s.Color.ToString()) + ":" + s.Have;

        sealed class Run
        {
            public string Result;
            public int Ticks;
            public List<Entry> Events = new List<Entry>();
            public Simulation Sim;
        }

        // The same loop as the oracle's __oracle(): tap before the tick, then diff a snapshot after it.
        static Run Replay(LevelDocument doc, TapPolicy policy)
        {
            var sim = new Simulation(doc.Def);
            for (var i = 0; i < sim.Trains.Count; i++)
            {
                Assert.AreEqual(i, sim.Trains[i].Id, "train ids must equal the prototype's array indices");
            }

            var bot = new ReplayBot(doc.SolutionTaps, policy);
            var run = new Run { Sim = sim };
            var trainStates = sim.Trains.Select(t => StateName(t.State)).ToArray();
            var stationTexts = sim.Stations.Select(StationText).ToArray();
            var need = sim.Stations.Sum(s => s.Need);
            var settledTicks = 0;

            while (sim.Ticks < MaxTicks && !sim.Ended)
            {
                var tapped = bot.TryTap(sim);
                if (tapped >= 0)
                {
                    run.Events.Add(new Entry { Tick = sim.Ticks, Name = "tap", Value = tapped.ToString() });
                }
                else if (bot.Refused)
                {
                    run.Result = "refused@" + bot.TapsMade;
                    break;
                }

                sim.Tick();
                for (var k = 0; k < sim.Trains.Count; k++)
                {
                    var now = StateName(sim.Trains[k].State);
                    if (now != trainStates[k])
                    {
                        run.Events.Add(new Entry { Tick = sim.Ticks, Name = "train" + k, Value = now });
                        trainStates[k] = now;
                    }
                }

                for (var k = 0; k < sim.Stations.Count; k++)
                {
                    var now = StationText(sim.Stations[k]);
                    if (now != stationTexts[k])
                    {
                        run.Events.Add(new Entry { Tick = sim.Ticks, Name = "st" + k, Value = now });
                        stationTexts[k] = now;
                    }
                }

                var needNow = sim.Stations.Sum(s => s.Need);
                if (needNow < need)
                {
                    run.Events.Add(new Entry { Tick = sim.Ticks, Name = "hop", Value = (need - needNow).ToString() });
                }

                need = needNow;
                if (bot.Finished && ReplayBot.IsSettled(sim) && !sim.Ended)
                {
                    settledTicks++;
                    if (settledTicks > 60 * 20)
                    {
                        run.Result = "stalled";
                        break;
                    }
                }
                else
                {
                    settledTicks = 0;
                }
            }

            run.Ticks = sim.Ticks;
            if (run.Result == null)
            {
                run.Result = sim.Won ? "win" : sim.Ended ? "ended-not-won" : "timeout";
            }

            return run;
        }

        [Test]
        public void Replay_EventOrderAndTicksMatchTheOracle(
            [NUnit.Framework.Range(1, 8)] int level,
            [Values("settled", "asap")] string policy)
        {
            var golden = JObject.Parse(File.ReadAllText(GoldenPath(level, policy)));
            var expected = ((JArray)golden["events"])
                .Select(e => new Entry { Tick = (int)e[0], Name = (string)e[1], Value = (string)e[2] })
                .ToList();

            var run = Replay(LoadDoc(level), policy == "settled" ? TapPolicy.Settled : TapPolicy.Asap);
            var tag = "level " + level + " " + policy + ": ";
            Assert.AreEqual("win", run.Result, tag + "result");

            // Each stream (one train, one station, the taps, the hops) must match exactly in content and order, with every
            // tick within the tolerance. That keeps the order of any two events more than twice the tolerance apart, and
            // lets two events of different streams that fall within it swap: the oracle's 0.7 s pause is 42 or 43 ticks
            // because it compares float milliseconds, so such neighbours can land on either side of each other there.
            var mine = run.Events.GroupBy(e => e.Name).ToDictionary(g => g.Key, g => g.ToList());
            var theirs = expected.GroupBy(e => e.Name).ToDictionary(g => g.Key, g => g.ToList());
            CollectionAssert.AreEquivalent(theirs.Keys, mine.Keys, tag + "streams");
            foreach (var stream in theirs.Keys)
            {
                var a = mine[stream];
                var b = theirs[stream];
                var n = Math.Min(a.Count, b.Count);
                for (var i = 0; i < n; i++)
                {
                    if (a[i].Value != b[i].Value)
                    {
                        Assert.Fail(tag + stream + " event " + i + " differs in content\n   unity: " + a[i] + "\n   oracle: " + b[i]);
                    }

                    if (Math.Abs(a[i].Tick - b[i].Tick) > TickTolerance)
                    {
                        Assert.Fail(tag + stream + " event " + i + " is " + (a[i].Tick - b[i].Tick) + " ticks off (tolerance " + TickTolerance + ")\n   unity: " + a[i] + "\n   oracle: " + b[i]);
                    }
                }

                Assert.AreEqual(b.Count, a.Count, tag + stream + " event count");
            }

            Assert.AreEqual(expected.Count, run.Events.Count, tag + "event count");
            Assert.LessOrEqual(Math.Abs(run.Ticks - (int)golden["ticks"]), TickTolerance, tag + "total ticks");
        }
    }
}
