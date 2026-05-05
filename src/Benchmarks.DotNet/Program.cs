using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Exporters;
using BenchmarkDotNet.Running;

// JoinSummary merges all benchmark classes into a single report file instead of one per class.
/*
var config = ManualConfig
    .Create(DefaultConfig.Instance)
    .WithOptions(ConfigOptions.JoinSummary)
    .AddExporter(MarkdownExporter.GitHub)
    .AddExporter(HtmlExporter.Default);
*/
BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
