using System.Text.Json.Nodes;

namespace Automatio.OutSystems;

/// <summary>The server actions. A refused call throws an <see cref="AutomatioException"/> that says what fixes it.</summary>
public sealed class AutomatioLibrary : IAutomatio
{
    private const int LongestWait = 60;

    /// <summary>Tests put their own client here.</summary>
    internal Func<string, AutomatioClient> Connect { get; init; } = key => new AutomatioClient(key);

    /// <inheritdoc/>
    public AgentTaskInfo StartTask(string apiKey, string goal, string reference = "", string continueTaskId = "")
    {
        var name = string.IsNullOrWhiteSpace(reference) ? Guid.NewGuid().ToString() : "outsystems-" + reference.Trim();
        return Run(apiKey, async client => Info(await client.StartTask(Need(goal, "Goal"), continueTaskId, name, default)));
    }

    /// <inheritdoc/>
    public AgentTaskInfo GetTask(string apiKey, string taskId, int waitSeconds = 0) =>
        Run(apiKey, async client => Info(await client.WaitForTask(Need(taskId, "TaskId"), TimeSpan.FromSeconds(Math.Clamp(waitSeconds, 0, LongestWait)), default)));

    /// <inheritdoc/>
    public List<SearchResult> SearchWeb(string apiKey, string query, string country = "") => Run(apiKey, async client =>
    {
        var body = new JsonObject { ["query"] = Need(query, "Query") };
        if (!string.IsNullOrWhiteSpace(country)) body["country"] = country.Trim().ToLowerInvariant();
        var data = await client.Tool("web_search", body, default);
        return (data["results"] as JsonArray ?? []).OfType<JsonObject>().Select(row => new SearchResult
        {
            Title = AutomatioClient.Text(row["title"]),
            Url = AutomatioClient.Text(row["url"]),
            Description = AutomatioClient.Text(row["description"]),
        }).ToList();
    });

    /// <inheritdoc/>
    public WebPage ReadPage(string apiKey, string url) => Run(apiKey, async client =>
    {
        var data = await client.Tool("web_read_url", new JsonObject { ["url"] = Need(url, "Url") }, default);
        return new WebPage { Title = AutomatioClient.Text(data["title"]), Url = AutomatioClient.Text(data["url"]), Content = AutomatioClient.Text(data["content"]) };
    });

    /// <inheritdoc/>
    public byte[] TakeScreenshot(string apiKey, string url, bool fullPage = false) => Run(apiKey, async client =>
    {
        var data = await client.Tool("web_screenshot", new JsonObject { ["url"] = Need(url, "Url"), ["fullPage"] = fullPage }, default);
        return await client.Download(AutomatioClient.Text(data["screenshotUrl"]), default);
    });

    private T Run<T>(string apiKey, Func<AutomatioClient, Task<T>> work)
    {
        using var client = Connect(Need(apiKey, "ApiKey"));
        return work(client).GetAwaiter().GetResult();
    }

    private static string Need(string value, string name) =>
        string.IsNullOrWhiteSpace(value) ? throw new AutomatioException(0, $"{name} is empty.") : value.Trim();

    private static AgentTaskInfo Info(AgentTask task) => new()
    {
        TaskId = task.Id,
        Status = task.Status,
        Answer = task.Answer,
        CreditsSpent = (decimal)task.CreditsSpent,
        Link = "https://automatio.ai/chat/" + Uri.EscapeDataString(task.Id),
        Note = task switch
        {
            { Withheld: true } => "The answer is shown on automatio.ai only, because the task may have used your Google data.",
            { StoppedEarly.Length: > 0 } => $"The task ended early ({task.StoppedEarly}), so the answer may not be complete.",
            { Status: "awaiting_input" } => "The agent has a question. Open the link to answer it.",
            _ => "",
        },
    };
}
