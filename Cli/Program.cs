using Spectre.Console.Cli;
using Cli;

var app = new CommandApp();
app.Configure(c => c.AddCommand<RunSuiteCommand>("run"));
return await app.RunAsync(args);
