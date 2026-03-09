// See https://aka.ms/new-console-template for more information

using osu.Framework.Platform;
using ScoreSimulator;

var host = new HeadlessGameHost();

host.Run(new SimulatorGame());
