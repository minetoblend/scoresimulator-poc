using osu.Framework.Platform;

namespace ScoreSimulator;

public static class JudgementSimulator
{
    private static readonly HeadlessGameHost Host = new();
    private static readonly SimulatorGame SimulatorGame = new();

    static JudgementSimulator()
    {
        var hostThread = new Thread(() => Host.Run(SimulatorGame))
        {
            IsBackground = true,
        };

        hostThread.Start();
    }
    
    public static Task<SimulateResult> Simulate(string replayPath, string beatmapPath)
        => SimulatorGame.Simulate(replayPath, beatmapPath);

    public static Task<SimulateResult> Simulate(Stream replayStream, Stream beatmapStream)
        => SimulatorGame.Simulate(replayStream, beatmapStream);
}
