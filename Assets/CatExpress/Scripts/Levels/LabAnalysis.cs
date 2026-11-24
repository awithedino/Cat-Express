using System;
using System.Collections.Generic;
using System.Linq;
using CatExpress.Core.Bots;
using CatExpress.Core.LevelData;
using CatExpress.Core.Sim;

namespace CatExpress.Levels
{
    /// <summary>Checks and measures level drafts with the production simulation.</summary>
    internal static class LabAnalysis
    {
        internal static LevelStage? InferStage(LevelDocument doc, out IReadOnlyList<ValidationIssue> issues)
        {
            LevelStage? highest = null;
            for (var stage = LevelStage.Layout; stage <= LevelStage.Ready; stage++)
            {
                var candidate = AtStage(doc, stage);
                var blockers = Check(candidate);
                if (blockers.Count > 0)
                {
                    issues = blockers;
                    return highest;
                }

                highest = stage;
            }

            issues = Array.Empty<ValidationIssue>();
            return highest;
        }

        internal static IReadOnlyList<ValidationIssue> CheckPlayable(LevelDocument doc) =>
            Check(AtStage(doc, LevelStage.Timetabled));

        internal static IReadOnlyList<ValidationIssue> RecordSolution(LevelDocument doc, IReadOnlyList<int> acceptedTaps)
        {
            var candidate = AtStage(doc, LevelStage.Solved);
            candidate.SolutionTaps = acceptedTaps == null ? null : new List<int>(acceptedTaps);
            candidate.SolutionFor = acceptedTaps == null ? null : LevelHash.Compute(doc.Def);
            var issues = Check(candidate);
            if (issues.Count == 0)
            {
                doc.SolutionTaps = candidate.SolutionTaps;
                doc.SolutionFor = candidate.SolutionFor;
            }

            return issues;
        }

        internal static IReadOnlyList<ValidationIssue> Measure(LevelDocument doc, int games, uint seed, string simVersion,
            out IReadOnlyDictionary<ProbePolicy, int> softLocks)
        {
            softLocks = null;
            var issues = Check(AtStage(doc, LevelStage.Timetabled));
            if (games < 1)
            {
                issues.Add(new ValidationIssue("V1", "metrics.games", "run at least one game per bot"));
            }

            if (string.IsNullOrWhiteSpace(simVersion))
            {
                issues.Add(new ValidationIssue("V1", "metrics.simVersion", "supply the simulation version"));
            }

            if (issues.Count > 0)
            {
                return issues;
            }

            var metrics = new MetricsDoc { For = LevelHash.Compute(doc.Def), SimVersion = simVersion };
            metrics.Rates["randomWinRate"] = MeasureRate(doc.Def, ProbePolicy.Random, games, seed, out var randomLocks);
            metrics.Rates["adversarialWinRate"] = MeasureRate(doc.Def, ProbePolicy.Adversarial, games, seed, out var adversarialLocks);
            softLocks = new Dictionary<ProbePolicy, int>
            {
                { ProbePolicy.Random, randomLocks },
                { ProbePolicy.Adversarial, adversarialLocks },
            };
            doc.Metrics = metrics;
            return issues;
        }

        private static LevelDocument AtStage(LevelDocument doc, LevelStage stage)
        {
            // A stale derived block can block its own stage without hiding a valid layout or timetable.
            return new LevelDocument
            {
                Id = doc.Id,
                Stage = stage,
                Def = doc.Def,
                SolutionTaps = stage >= LevelStage.Solved ? doc.SolutionTaps : null,
                SolutionFor = stage >= LevelStage.Solved ? doc.SolutionFor : null,
                Metrics = stage >= LevelStage.Ready ? doc.Metrics : null,
            };
        }

        private static List<ValidationIssue> Check(LevelDocument candidate)
        {
            var issues = LevelFileChecks.Check(candidate).Where(issue => !issue.IsWarning).ToList();
            if (candidate.SolutionTaps != null && candidate.SolutionFor == null)
            {
                issues.Add(new ValidationIssue("V10", "solution.for", "the solution needs its playable data hash"));
            }

            if (candidate.Metrics != null && candidate.Metrics.For == null)
            {
                issues.Add(new ValidationIssue("V10", "metrics.for", "measurements need their playable data hash"));
            }

            if (candidate.Stage == LevelStage.Solved && issues.Count == 0)
            {
                var failure = Replay(candidate.Def, candidate.SolutionTaps);
                if (failure != null)
                {
                    issues.Add(failure);
                }
            }

            return issues;
        }

        private static ValidationIssue Replay(LevelDef def, IReadOnlyList<int> taps)
        {
            var sim = new Simulation(def);
            var bot = new ReplayBot(taps, TapPolicy.Settled);
            while (!sim.Ended && sim.Ticks < SoftLockProbe.MaxTicks)
            {
                bot.TryTap(sim);
                if (bot.Refused)
                {
                    return new ValidationIssue("V9", "solution.taps[" + bot.TapsMade + "]",
                        "settled replay refused train " + taps[bot.TapsMade] + " at tick " + sim.Ticks);
                }

                sim.Tick();
            }

            if (sim.Won && bot.Finished)
            {
                return null;
            }

            var reason = sim.Ended ? "ended before a win" : "did not win within the tick limit";
            return new ValidationIssue("V9", "solution.taps", "settled replay " + reason + " at tick " + sim.Ticks);
        }

        private static RateDoc MeasureRate(LevelDef def, ProbePolicy policy, int games, uint seed, out int softLocks)
        {
            var wins = 0;
            softLocks = 0;
            for (var i = 0; i < games; i++)
            {
                var outcome = SoftLockProbe.Play(def, policy, unchecked(seed + (uint)i)).Outcome;
                if (outcome == ProbeOutcome.Win)
                {
                    wins++;
                }
                else if (outcome == ProbeOutcome.SoftLockTunnel || outcome == ProbeOutcome.SoftLockOther)
                {
                    softLocks++;
                }
            }

            return new RateDoc { Model = "realtime", Bot = policy.ToString().ToLowerInvariant(), Seed = seed, Wins = wins, Games = games };
        }
    }
}
