using AliArchive.Ask.Mcp;
using AliArchive.Ask.Rag;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

var builder = Host.CreateApplicationBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole(options =>
{
    options.LogToStandardErrorThreshold = LogLevel.Trace;
});

var corpus = ArchiveCorpus.Load(RepoPaths.FindRoot());
builder.Services.AddSingleton(corpus);
builder.Services.AddSingleton(ArchiveEngine.Create(corpus));
builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithTools<ArchiveTools>();

var app = builder.Build();
app.Services
    .GetRequiredService<ILoggerFactory>()
    .CreateLogger("AskTheArchive")
    .LogInformation("Ask the Archive MCP ready. Default answerer is extractive. ASK_ARCHIVE_ANSWERER=azure adds the model ranker only when ASK_AZURE_ENABLED=true; answers stay fixed wording plus links.");
await app.RunAsync();
