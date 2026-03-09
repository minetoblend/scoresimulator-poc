// See https://aka.ms/new-console-template for more information

using ScoreSimulator;

var replayPath = "replay.osr";
var beatmapPath = "beatmap.osu";

var result = await JudgementSimulator.Simulate(replayPath, beatmapPath);

Console.WriteLine(result.ScoreInfo);