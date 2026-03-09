using osu.Game;
using osu.Game.Beatmaps;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Mods;
using osu.Game.Scoring;
using osu.Game.Scoring.Legacy;

namespace ScoreSimulator;

public class SimulatorGame : OsuGameBase
{
    protected override void LoadComplete()
    {
        base.LoadComplete();

        Scheduler.AddDelayed(() =>
        {
            var replayPath = "/Users/marvin/Downloads/solo-replay-osu_5176402_5628687821.osr";
            var beatmapPath =
                "/Users/marvin/Downloads/Porcelain Black - Pretty Little Psycho (Nightcore & Cut Ver.) (Mita) [PikA's Extra].osu";


            var beatmap = new FlatWorkingBeatmap(beatmapPath);
        

            var scoreDecoder = new LocalLegacyScoreDecoder(beatmap);

            using var replayStream = File.OpenRead(replayPath);

            var score = scoreDecoder.Parse(replayStream);

            simulate(score, beatmap, score.ScoreInfo.Mods);
        }, 1000);
    }

    private void simulate(Score score, IWorkingBeatmap beatmap, IReadOnlyList<Mod>? mods = null)
    {
        var simulator = new ReplaySimulator(score, beatmap, mods);

        LoadComponent(simulator);

        Add(simulator);

        simulator.Simulate();

        Remove(simulator, true);
    }
    
    private class LocalLegacyScoreDecoder(WorkingBeatmap beatmap) : LegacyScoreDecoder
    {
        protected override Ruleset GetRuleset(int rulesetId) => beatmap.BeatmapInfo.Ruleset.CreateInstance();
        protected override WorkingBeatmap GetBeatmap(string md5Hash) => beatmap;
    }
}