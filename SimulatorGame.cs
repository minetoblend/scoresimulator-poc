using osu.Game;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Formats;
using osu.Game.IO;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Mods;
using osu.Game.Scoring;
using osu.Game.Scoring.Legacy;

namespace ScoreSimulator;

internal partial class SimulatorGame : OsuGameBase
{
    private readonly TaskCompletionSource _loaded = new();

    protected override void LoadComplete()
    {
        base.LoadComplete();
        _loaded.SetResult();
    }

    public async Task<SimulateResult> Simulate(string replayPath, string beatmapPath)
    {
        await _loaded.Task;

        var taskCompletionSource = new TaskCompletionSource<SimulateResult>();

        Schedule(() =>
        {
            var beatmap = new FlatWorkingBeatmap(beatmapPath);

            var scoreDecoder = new LocalLegacyScoreDecoder(beatmap);

            using var replayStream = File.OpenRead(replayPath);

            var score = scoreDecoder.Parse(replayStream);

            var simulateResult = Simulate(score, beatmap, score.ScoreInfo.Mods);
            
            taskCompletionSource.SetResult(simulateResult);
        });

        return await taskCompletionSource.Task;
    }
    
    public async Task<SimulateResult> Simulate(Stream replayStream, Stream beatmapStream)
    {
        await _loaded.Task;

        var taskCompletionSource = new TaskCompletionSource<SimulateResult>();

        Schedule(() =>
        {
            using var reader = new LineBufferedReader(beatmapStream);
            var beatmap = Decoder.GetDecoder<Beatmap>(reader).Decode(reader);

            var workingBeatmap = new FlatWorkingBeatmap(beatmap);

            var scoreDecoder = new LocalLegacyScoreDecoder(workingBeatmap);

            var score = scoreDecoder.Parse(replayStream);

            var simulateResult = Simulate(score, workingBeatmap, score.ScoreInfo.Mods);
            
            taskCompletionSource.SetResult(simulateResult);
        });

        return await taskCompletionSource.Task;
    }

    private SimulateResult Simulate(Score score, IWorkingBeatmap beatmap, IReadOnlyList<Mod>? mods = null)
    {
        var simulator = new ReplaySimulator(score, beatmap, mods);

        LoadComponent(simulator);

        Add(simulator);

        var simulateResult = simulator.Simulate();

        Remove(simulator, true);

        return simulateResult;
    }
    
    private class LocalLegacyScoreDecoder(WorkingBeatmap beatmap) : LegacyScoreDecoder
    {
        protected override Ruleset GetRuleset(int rulesetId) => beatmap.BeatmapInfo.Ruleset.CreateInstance();
        protected override WorkingBeatmap GetBeatmap(string md5Hash) => beatmap;
    }
}
