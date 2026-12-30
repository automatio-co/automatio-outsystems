using Xunit;
using Xunit.Abstractions;

namespace Automatio.OutSystems.Tests;

/// <summary>Calls the real API and spends credits. Runs only with AUTOMATIO_API_KEY set.</summary>
public class LiveTests(ITestOutputHelper output)
{
    private static readonly string Key = Environment.GetEnvironmentVariable("AUTOMATIO_API_KEY") ?? "";
    private readonly AutomatioLibrary library = new();

    [Fact]
    public void SearchReadAndScreenshot()
    {
        if (Key.Length == 0 || Environment.GetEnvironmentVariable("AUTOMATIO_TASK") is not null) return;
        Assert.NotEmpty(library.SearchWeb(Key, "NuGet package format"));
        Assert.Equal("Example Domain", library.ReadPage(Key, "https://example.com").Title);
        Assert.Equal([0x89, 0x50, 0x4E, 0x47], library.TakeScreenshot(Key, "https://example.com").Take(4));
        output.WriteLine("search, page and picture came back");
    }

    [Fact]
    public void ATask()
    {
        if (Key.Length == 0 || Environment.GetEnvironmentVariable("AUTOMATIO_TASK") is null) return;
        var task = library.StartTask(Key, "Read https://example.com and answer with the page's heading only.");
        for (var look = 0; look < 5 && task.Status == "running"; look++) task = library.GetTask(Key, task.TaskId, 60);
        output.WriteLine($"{task.Status}: {task.Answer} ({task.CreditsSpent} credits)");
        Assert.Equal("completed", task.Status);
        Assert.Contains("Example Domain", task.Answer);
    }
}
