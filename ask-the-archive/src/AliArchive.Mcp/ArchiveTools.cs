using System.ComponentModel;
using System.Text.Json;
using AliArchive.Ask.Rag;
using ModelContextProtocol.Server;

namespace AliArchive.Ask.Mcp;

[McpServerToolType]
public sealed class ArchiveTools
{
    private readonly ArchiveEngine _engine;

    public ArchiveTools(ArchiveEngine engine) => _engine = engine;

    [McpServerTool(Name = "search")]
    [Description("Search Ali Archive fixtures. Returns JSON hits with a generic label instead of source text. Injection hits are flagged and withheld.")]
    public string Search(
        [Description("Words to look up in the archive fixtures.")] string query,
        [Description("Maximum hits to return, from 1 to 8.")] int limit = 5)
    {
        try
        {
            return JsonSerializer.Serialize(_engine.Search(query, limit), ArchiveJson.Options);
        }
        catch (Exception)
        {
            return JsonSerializer.Serialize(new SearchResponse(query ?? "", []), ArchiveJson.Options);
        }
    }

    [McpServerTool(Name = "ask")]
    [Description("Answer a question by linking matching Ali Archive sources in fixed wording; nothing is quoted. Refuses when evidence is weak or the request is unsafe. Returns JSON.")]
    public string Ask(
        [Description("The question to answer from archive fixtures only.")] string question)
    {
        try
        {
            return JsonSerializer.Serialize(_engine.Ask(question), ArchiveJson.Options);
        }
        catch (Exception)
        {
            var failed = new AskResponse(
                Outcomes.FailClosed,
                AnswerText.FailClosed,
                [],
                [],
                "tool-error");
            return JsonSerializer.Serialize(failed, ArchiveJson.Options);
        }
    }
}
