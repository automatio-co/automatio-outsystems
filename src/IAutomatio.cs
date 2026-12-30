using OutSystems.ExternalLibraries.SDK;

namespace Automatio.OutSystems;

/// <summary>The server actions of the library.</summary>
[OSInterface(Name = "Automatio", IconResourceName = "icon.png",
    Description = "Hand a task in plain words to an AI agent, search the web, read web pages and take screenshots.")]
public interface IAutomatio
{
    /// <summary>Starts a task and returns at once.</summary>
    [OSAction(Description = "Starts a task and returns at once with its TaskId. Follow it with GetTask.", ReturnName = "Task", ReturnDescription = "The new task.", IconResourceName = "icon.png")]
    AgentTaskInfo StartTask(
        [OSParameter(Description = Texts.Key)] string apiKey,
        [OSParameter(Description = "What the agent should do, in plain words.")] string goal,
        [OSParameter(Description = "Optional. Your own name for this start, for example the id of a record. A second start with the same reference returns the first task.")] string reference = "",
        [OSParameter(Description = "Optional. The TaskId of an earlier task that this one continues.")] string continueTaskId = "");

    /// <summary>Looks at a task.</summary>
    [OSAction(Description = "Looks at a task: its status and, when it is done, its answer.", ReturnName = "Task", ReturnDescription = "The task as it is now.", IconResourceName = "icon.png")]
    AgentTaskInfo GetTask(
        [OSParameter(Description = Texts.Key)] string apiKey,
        [OSParameter(Description = "The TaskId that StartTask returned.")] string taskId,
        [OSParameter(Description = "Optional. Wait up to this many seconds (at most 60) for the task to end. 0 looks once.")] int waitSeconds = 0);

    /// <summary>Searches the web.</summary>
    [OSAction(Description = "Searches the web.", ReturnName = "Results", ReturnDescription = "The results, best first.", IconResourceName = "icon.png")]
    List<SearchResult> SearchWeb(
        [OSParameter(Description = Texts.Key)] string apiKey,
        [OSParameter(Description = "What to search for.")] string query,
        [OSParameter(Description = "Optional. A country code of two letters, for local results.")] string country = "");

    /// <summary>Reads a web page.</summary>
    [OSAction(Description = "Reads the main text of a public web page.", ReturnName = "Page", ReturnDescription = "The title and the text.", IconResourceName = "icon.png")]
    WebPage ReadPage(
        [OSParameter(Description = Texts.Key)] string apiKey,
        [OSParameter(Description = "The address of the page, with https://.")] string url);

    /// <summary>Takes a picture of a web page.</summary>
    [OSAction(Description = "Takes a picture of a public web page.", ReturnName = "Picture", ReturnDescription = "The picture as binary data.", IconResourceName = "icon.png")]
    byte[] TakeScreenshot(
        [OSParameter(Description = Texts.Key)] string apiKey,
        [OSParameter(Description = "The address of the page, with https://.")] string url,
        [OSParameter(Description = "Optional. The whole page instead of its first screen.")] bool fullPage = false);
}

internal static class Texts
{
    public const string Key = "The API key from automatio.ai/integrations. Keep it in a secret setting of the app.";
}

/// <summary>A task of the agent.</summary>
[OSStructure(Description = "A task of the agent.")]
public struct AgentTaskInfo
{
    /// <summary>The id of the task.</summary>
    [OSStructureField(Description = "The id of the task.", IsMandatory = true)]
    public string TaskId;

    /// <summary>The state of the task.</summary>
    [OSStructureField(Description = "running, completed, failed, cancelled or awaiting_input. The last one means that the agent has a question: open Link to answer it.", IsMandatory = true)]
    public string Status;

    /// <summary>The answer of the agent.</summary>
    [OSStructureField(Description = "The answer of the agent, as Markdown. Empty while the task runs.")]
    public string Answer;

    /// <summary>Why there is no full answer.</summary>
    [OSStructureField(Description = "Empty, or a sentence that says why the answer is missing or not complete.")]
    public string Note;

    /// <summary>What the task used so far.</summary>
    [OSStructureField(Description = "The credits the task used so far.")]
    public decimal CreditsSpent;

    /// <summary>The task on automatio.ai.</summary>
    [OSStructureField(Description = "The task on automatio.ai, for the owner of the key.")]
    public string Link;
}

/// <summary>A result of a search.</summary>
[OSStructure(Description = "A result of a search.")]
public struct SearchResult
{
    /// <summary>The title.</summary>
    [OSStructureField(Description = "The title of the page.")]
    public string Title;

    /// <summary>The address.</summary>
    [OSStructureField(Description = "The address of the page.")]
    public string Url;

    /// <summary>The description.</summary>
    [OSStructureField(Description = "A short text about the page.")]
    public string Description;
}

/// <summary>The text of a web page.</summary>
[OSStructure(Description = "The text of a web page.")]
public struct WebPage
{
    /// <summary>The title.</summary>
    [OSStructureField(Description = "The title of the page.")]
    public string Title;

    /// <summary>The address.</summary>
    [OSStructureField(Description = "The address of the page.")]
    public string Url;

    /// <summary>The main text.</summary>
    [OSStructureField(Description = "The main text of the page, as Markdown.")]
    public string Content;
}
