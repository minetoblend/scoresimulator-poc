using osu.Game.Rulesets.Judgements;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;

namespace ScoreSimulator;

public class SimulateResult
{
    public required ScoreInfo ScoreInfo { get; init; }
    public required ScoreProcessor ScoreProcessor { get; init; }
    public required JudgementResult[] Judgements { get; init; }   
}