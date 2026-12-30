using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Xunit;

namespace Automatio.OutSystems.Tests;

public class LibraryTests
{
    private const string Key = "made-up-key";
    private readonly List<(string Call, string Body, string Key)> calls = [];

    private sealed class Net(Func<HttpRequestMessage, string, HttpResponseMessage> answer) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stop) =>
            answer(request, request.Content is null ? "" : await request.Content.ReadAsStringAsync(stop));
    }

    private AutomatioLibrary Library(params (int Status, string Body)[] answers)
    {
        var next = 0;
        return new AutomatioLibrary
        {
            Connect = key => new AutomatioClient(key, new Net((request, body) =>
            {
                calls.Add(($"{request.Method} {request.RequestUri}", body, request.Headers.Authorization?.ToString() ?? ""));
                var (status, text) = answers[Math.Min(next++, answers.Length - 1)];
                return new HttpResponseMessage((HttpStatusCode)status) { Content = new StringContent(text, Encoding.UTF8, "application/json") };
            })) { Pause = (_, _) => Task.CompletedTask },
        };
    }

    [Fact]
    public void ATaskIsStarted()
    {
        var task = Library((202, """{"jobId":"t1","status":"running"}""")).StartTask(Key, " Find it ", "row 7", "t0");
        Assert.Equal(("t1", "running", "", "", "https://automatio.ai/chat/t1"), (task.TaskId, task.Status, task.Answer, task.Note, task.Link));
        var sent = JsonNode.Parse(calls[0].Body)!;
        Assert.Equal(("Find it", "outsystems-row 7", "t0"), ((string?)sent["goal"], (string?)sent["idempotencyKey"], (string?)sent["conversationId"]));
        Assert.Equal(("POST https://automatio.ai/api/v1/agent", "Bearer " + Key), (calls[0].Call, calls[0].Key));
    }

    [Fact]
    public void WithoutAReferenceEachStartIsANewTaskAndARetryIsNot()
    {
        var library = Library((503, ""), (202, """{"jobId":"t1","status":"running"}"""));
        library.StartTask(Key, "Find it");
        library.StartTask(Key, "Find it");
        Assert.Equal(calls[0].Body, calls[1].Body);
        Assert.NotEqual(calls[1].Body, calls[2].Body);
    }

    [Fact]
    public void ATaskIsWaitedFor()
    {
        var task = Library((200, """{"jobId":"t1","status":"running"}"""), (200, """{"jobId":"t1","status":"completed","result":"42","creditsSpent":12.5}""")).GetTask(Key, "t1", 30);
        Assert.Equal(("completed", "42", 12.5m, 2), (task.Status, task.Answer, task.CreditsSpent, calls.Count));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-5, 1)]
    [InlineData(9999, 13)]
    public void TheWaitHasAnEnd(int seconds, int looks)
    {
        Assert.Equal("running", Library((200, """{"jobId":"t1","status":"running"}""")).GetTask(Key, "t1", seconds).Status);
        Assert.Equal(looks, calls.Count);
    }

    [Theory]
    [InlineData("""{"jobId":"t1","status":"completed","resultWithheld":"google_data"}""", "on automatio.ai only")]
    [InlineData("""{"jobId":"t1","status":"completed","result":"Half","stoppedEarly":"credit_limit"}""", "credit_limit")]
    [InlineData("""{"jobId":"t1","status":"awaiting_input"}""", "has a question")]
    public void ANoteSaysWhyAnAnswerIsMissing(string answer, string said) =>
        Assert.Contains(said, Library((200, answer)).GetTask(Key, "t1").Note);

    [Fact]
    public void ASearchReturnsAList()
    {
        var rows = Library((200, """{"success":true,"data":{"results":[{"title":"A","url":"https://a.example","description":"First"},{"title":"B"}]}}""")).SearchWeb(Key, "x", "DE");
        Assert.Equal([("A", "https://a.example", "First"), ("B", "", "")], rows.Select(r => (r.Title, r.Url, r.Description)));
        Assert.Equal("de", (string?)JsonNode.Parse(calls[0].Body)!["country"]);
    }

    [Fact]
    public void APageIsRead()
    {
        var page = Library((200, """{"success":true,"data":{"title":"T","url":"https://a.example","content":"Text"}}""")).ReadPage(Key, "https://a.example");
        Assert.Equal(("T", "https://a.example", "Text"), (page.Title, page.Url, page.Content));
    }

    [Fact]
    public void APictureComesWithoutTheKeyGoingToItsHost()
    {
        var picture = Library((200, """{"success":true,"data":{"screenshotUrl":"https://pictures.example/p.png"}}"""), (200, "PNG")).TakeScreenshot(Key, "https://a.example", true);
        Assert.Equal("PNG", Encoding.UTF8.GetString(picture));
        Assert.Equal(("GET https://pictures.example/p.png", ""), (calls[1].Call, calls[1].Key));
    }

    [Fact]
    public void ARefusalSaysWhatFixesIt()
    {
        var error = Assert.Throws<AutomatioException>(() => Library((401, "<html>")).ReadPage(Key, "https://secret.example"));
        Assert.Contains("The API key is wrong", error.Message);
    }

    [Fact]
    public void APaidCallIsNotRepeatedAfterAServerError()
    {
        Assert.Throws<AutomatioException>(() => Library((500, "")).SearchWeb(Key, "x"));
        Assert.Single(calls);
    }

    [Fact]
    public void AnEmptyFieldIsRefusedBeforeACall()
    {
        Assert.Equal("ApiKey is empty.", Assert.Throws<AutomatioException>(() => Library((200, "{}")).ReadPage(" ", "https://a.example")).Message);
        Assert.Equal("Goal is empty.", Assert.Throws<AutomatioException>(() => Library((200, "{}")).StartTask(Key, "")).Message);
        Assert.Empty(calls);
    }
}
