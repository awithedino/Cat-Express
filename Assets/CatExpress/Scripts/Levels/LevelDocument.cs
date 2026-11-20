using System;
using System.Collections.Generic;
using CatExpress.Core.LevelData;
using Newtonsoft.Json.Linq;

namespace CatExpress.Levels
{
    /// <summary>One level file: the playable data plus identity, solution, provenance and measurements.</summary>
    public sealed class LevelDocument
    {
        public const int CurrentSchema = 2;

        public string Id = "";
        public string Name = "";
        public string Note;
        public List<string> Tags = new List<string>();
        public string Origin = "hand";
        public LevelStage Stage = LevelStage.Layout;

        /// <summary>The playable data. <see cref="LevelDef.Id"/> mirrors <see cref="Id"/>.</summary>
        public LevelDef Def = new LevelDef();

        /// <summary>Train ids in tap order, or null when the level has no solution yet.</summary>
        public List<int> SolutionTaps;

        /// <summary>Hash of the playable data the solution is valid for.</summary>
        public string SolutionFor;

        public GenDoc Gen;
        public MetricsDoc Metrics;

        /// <summary>Root-level fields starting with "x-": tool notes. They are kept and ignored.</summary>
        public JObject Extensions = new JObject();
    }

    /// <summary>Provenance: how a generated level was made (docs/LEVEL_DATA_DESIGN.md section 8.3).</summary>
    public sealed class GenDoc
    {
        public string SpecId;
        public string SpecHash;
        public long? Seed;
        public string Generator;
        public string Version;
    }

    /// <summary>One measured win rate, as integer counts, with what measured it.</summary>
    public sealed class RateDoc
    {
        public string Model;          // "instant" or "realtime"
        public string Bot;
        public string BotVersion;
        public long? Seed;
        public int Wins;
        public int Games;

        /// <summary>True when the game count was deduced rather than recorded (prototype levels).</summary>
        public bool Inferred;
    }

    /// <summary>Measured numbers, valid only for the playable data whose hash is in <see cref="For"/>.</summary>
    public sealed class MetricsDoc
    {
        public string For;
        public string SimVersion;
        public int? EscapeRounds;
        public int? MinSolvableCap;

        /// <summary>Rates by name, for example "randomWinRate". Names end in "WinRate".</summary>
        public SortedDictionary<string, RateDoc> Rates = new SortedDictionary<string, RateDoc>(StringComparer.Ordinal);
    }

    /// <summary>One line of the playlist: the order of the list is the level number.</summary>
    public sealed class PlaylistEntry
    {
        public string Id = "";
        public string Section;
        public bool Boss;
        public bool Hard;
        public string Introduces;
        public string Note;
    }

    /// <summary>The playlist is the truth for order, sections, boss and hard levels.</summary>
    public sealed class Playlist
    {
        public const int CurrentSchema = 1;

        public List<PlaylistEntry> Levels = new List<PlaylistEntry>();
    }

    /// <summary>The fixed names used in level files.</summary>
    public static class LevelNames
    {
        public static readonly string[] Stages = { "layout", "coloured", "timetabled", "solved", "ready" };
        public static readonly string[] Origins = { "hand", "generated", "tweaked", "prototype" };
        public static readonly string[] RateModels = { "instant", "realtime" };

        public static string StageName(LevelStage stage) => Stages[(int)stage];

        public static bool TryStage(string name, out LevelStage stage)
        {
            var i = Array.IndexOf(Stages, name);
            stage = i >= 0 ? (LevelStage)i : LevelStage.Layout;
            return i >= 0;
        }
    }
}
