using System.Reflection;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Logging;
using osu.Framework.Timing;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Graphics.Containers;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Scoring;
using osu.Game.Rulesets.UI;
using osu.Game.Rulesets.UI.Scrolling;
using osu.Game.Scoring;
using osu.Game.Screens.Play;
using osu.Game.Skinning;
using osuTK;

namespace ScoreSimulator
{
    public class ReplaySimulator : CompositeDrawable
    {
        private readonly Ruleset ruleset;
        private readonly Score score;
        private readonly IWorkingBeatmap beatmap;
        private readonly IReadOnlyList<Mod> mods;

        public ReplaySimulator(Score score, IWorkingBeatmap beatmap, IReadOnlyList<Mod>? mods = null)
        {
            this.score = score;
            this.beatmap = beatmap;
            this.mods = mods ?? [];

            ruleset = beatmap.BeatmapInfo.Ruleset.CreateInstance();
        }

        private DependencyContainer dependencies = null!;

        private readonly SimulatorClock clock = new SimulatorClock();
        private DrawableRuleset drawableRuleset = null!;
        private double? lastFrameTime;

        [BackgroundDependencyLoader]
        private void load()
        {
            var gameplayMods = mods.Select(it => it.DeepClone()).ToArray();

            var playableBeatmap = beatmap.GetPlayableBeatmap(ruleset.RulesetInfo, gameplayMods);

            drawableRuleset = ruleset.CreateDrawableRulesetWith(playableBeatmap, gameplayMods);
            typeof(DrawableRuleset).GetProperty("FrameStablePlayback",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(drawableRuleset, true);

            Size = new Vector2(1024, 768);
            
            dependencies.CacheAs(drawableRuleset);

            if (drawableRuleset is IDrawableScrollingRuleset scrollingRuleset)
                dependencies.CacheAs(scrollingRuleset.ScrollingInfo);

            var scoreProcessor = ruleset.CreateScoreProcessor();
            scoreProcessor.Mods.Value = gameplayMods;
            scoreProcessor.ApplyBeatmap(playableBeatmap);

            var healthProcessor = gameplayMods.OfType<IApplicableHealthProcessor>().FirstOrDefault()
                ?.CreateHealthProcessor(playableBeatmap.HitObjects[0].StartTime);
            healthProcessor ??= ruleset.CreateHealthProcessor(playableBeatmap.HitObjects[0].StartTime);
            healthProcessor.ApplyBeatmap(playableBeatmap);

            dependencies.CacheAs(healthProcessor);

            var breakTracker = new BreakTracker(drawableRuleset.GameplayStartTime, scoreProcessor)
            {
                Breaks = playableBeatmap.Breaks
            };

            drawableRuleset.NewResult += r =>
            {
                healthProcessor.ApplyResult(r);
                scoreProcessor.ApplyResult(r);
            };

            drawableRuleset.RevertResult += r =>
            {
                healthProcessor.RevertResult(r);
                scoreProcessor.RevertResult(r);
            };

            var rulesetSkinProvider = new RulesetSkinProvidingContainer(ruleset, playableBeatmap, null);

            AddInternal(new GameplayClockContainer(clock, false, false)
            {
                Child = rulesetSkinProvider
            });

            rulesetSkinProvider.Add(new ScalingContainer(ScalingMode.Gameplay)
            {
                Child = drawableRuleset.With(r =>
                    r.FrameStableComponents.Children =
                    [
                        scoreProcessor,
                        healthProcessor,
                        breakTracker,
                    ]),
            });

            dependencies.CacheAs(drawableRuleset.FrameStableClock);
            dependencies.CacheAs<IGameplayClock>(drawableRuleset.FrameStableClock);

            drawableRuleset.SetReplayScore(score);
            lastFrameTime = score.Replay.Frames.LastOrDefault()?.Time;

            scoreProcessor.NewJudgement += _ => scoreProcessor.PopulateScore(score.ScoreInfo);
            scoreProcessor.OnResetFromReplayFrame += () => scoreProcessor.PopulateScore(score.ScoreInfo);
        }

        protected override IReadOnlyDependencyContainer CreateChildDependencies(IReadOnlyDependencyContainer parent) =>
            dependencies = new DependencyContainer(base.CreateChildDependencies(parent));

        public void Simulate()
        {
            if (lastFrameTime == null)
                return;

            foreach (var frame in score.Replay.Frames)
            {
                clock.CurrentTime = frame.Time;
                UpdateSubTree();
            }
            
            Logger.Log($"score: {score.ScoreInfo.DisplayAccuracy}, ok: {score.ScoreInfo.Statistics[HitResult.Ok]}");
        }

        class SimulatorClock : IAdjustableClock
        {
            public double CurrentTime { get; set; } = 0;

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
                rate = 1;
            }

            private double rate;

            double IAdjustableClock.Rate
            {
                get => rate;
                set => rate = value;
            }

            double IClock.Rate => rate;

            public bool IsRunning { get; set; } = true;
        }
    }
}