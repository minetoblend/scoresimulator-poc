using System.Reflection;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Timing;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Graphics.Containers;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Judgements;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Scoring;
using osu.Game.Rulesets.UI;
using osu.Game.Rulesets.UI.Scrolling;
using osu.Game.Scoring;
using osu.Game.Screens.Play;
using osu.Game.Skinning;
using osuTK;

namespace ScoreSimulator;

internal partial class ReplaySimulator(Score score, IWorkingBeatmap beatmap, IReadOnlyList<Mod>? mods = null)
    : CompositeDrawable
{
    private readonly Ruleset _ruleset = beatmap.BeatmapInfo.Ruleset.CreateInstance();
    private readonly IReadOnlyList<Mod> _mods = mods ?? [];

    private DependencyContainer _dependencies = null!;

    private readonly SimulatorClock _clock = new();
    private DrawableRuleset _drawableRuleset = null!;
    private double? _lastFrameTime;

    private ScoreProcessor _scoreProcessor = null!;

    private readonly List<JudgementResult> _judgementResults = [];

    [BackgroundDependencyLoader]
    private void Load()
    {
        var gameplayMods = _mods.Select(it => it.DeepClone()).ToArray();

        var playableBeatmap = beatmap.GetPlayableBeatmap(_ruleset.RulesetInfo, gameplayMods);

        _drawableRuleset = _ruleset.CreateDrawableRulesetWith(playableBeatmap, gameplayMods);

        typeof(DrawableRuleset).GetProperty("FrameStablePlayback",
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(_drawableRuleset, false);

        Size = new Vector2(1024, 768);
        
        _dependencies.CacheAs(_drawableRuleset);

        if (_drawableRuleset is IDrawableScrollingRuleset scrollingRuleset)
            _dependencies.CacheAs(scrollingRuleset.ScrollingInfo);

        _scoreProcessor = _ruleset.CreateScoreProcessor();
        _scoreProcessor.Mods.Value = gameplayMods;
        _scoreProcessor.ApplyBeatmap(playableBeatmap);

        var healthProcessor = gameplayMods
            .OfType<IApplicableHealthProcessor>()
            .FirstOrDefault()?
            .CreateHealthProcessor(playableBeatmap.HitObjects[0].StartTime);

        healthProcessor ??= _ruleset.CreateHealthProcessor(playableBeatmap.HitObjects[0].StartTime);
        healthProcessor.ApplyBeatmap(playableBeatmap);

        _dependencies.CacheAs(healthProcessor);

        var breakTracker = new BreakTracker(_drawableRuleset.GameplayStartTime, _scoreProcessor)
        {
            Breaks = playableBeatmap.Breaks
        };

        _drawableRuleset.NewResult += r =>
        {
            healthProcessor.ApplyResult(r);
            _scoreProcessor.ApplyResult(r);
            _judgementResults.Add(r);
        };

        _drawableRuleset.RevertResult += r =>
        {
            healthProcessor.RevertResult(r);
            _scoreProcessor.RevertResult(r);
            _judgementResults.Remove(r);
        };

        var rulesetSkinProvider = new RulesetSkinProvidingContainer(_ruleset, playableBeatmap, null);

        AddInternal(new GameplayClockContainer(_clock, false, false)
        {
            Child = rulesetSkinProvider
        });

        rulesetSkinProvider.Add(new ScalingContainer(ScalingMode.Gameplay)
        {
            Children =
            [
                _drawableRuleset.With(r =>
                    r.FrameStableComponents.Children =
                    [
                        _scoreProcessor,
                        healthProcessor,
                        breakTracker
                    ])
            ]
        });

        _dependencies.CacheAs(_drawableRuleset.FrameStableClock);
        _dependencies.CacheAs<IGameplayClock>(_drawableRuleset.FrameStableClock);

        _drawableRuleset.SetReplayScore(score);
        _lastFrameTime = score.Replay.Frames.LastOrDefault()?.Time;

        _scoreProcessor.NewJudgement += _ => _scoreProcessor.PopulateScore(score.ScoreInfo);
        _scoreProcessor.OnResetFromReplayFrame += () => _scoreProcessor.PopulateScore(score.ScoreInfo);
    }

    protected override IReadOnlyDependencyContainer CreateChildDependencies(IReadOnlyDependencyContainer parent) =>
        _dependencies = new DependencyContainer(base.CreateChildDependencies(parent));

    public SimulateResult Simulate()
    {
        if (_lastFrameTime == null)
            return new SimulateResult
            {
                ScoreProcessor = _scoreProcessor,
                Judgements = _judgementResults.ToArray(),
                ScoreInfo = score.ScoreInfo,
            };

        foreach (var frame in score.Replay.Frames)
        {
            _clock.CurrentTime = frame.Time;
            UpdateSubTree();
        }

        return new SimulateResult
        {
            ScoreProcessor = _scoreProcessor,
            Judgements = _judgementResults.ToArray(),
            ScoreInfo = score.ScoreInfo,
        };
    }

    private class SimulatorClock : IAdjustableClock
    {
        public double CurrentTime { get; set; }

        public void Reset()
        {
        }

        public void Start()
        {
            IsRunning = true;
        }

        public void Stop()
        {
            IsRunning = false;
        }

        public bool Seek(double position)
        {
            CurrentTime = position;
            return true;
        }

        public void ResetSpeedAdjustments()
        {
            _rate = 1;
        }

        private double _rate;

        double IAdjustableClock.Rate
        {
            get => _rate;
            set => _rate = value;
        }

        double IClock.Rate => _rate;

        public bool IsRunning { get; private set; } = true;
    }
}