using BankFlow.Application.Ai.AskAssistant;

namespace BankFlow.UnitTests.Application.Ai;

public class AssistantPromptTests
{
    private const string Articles = "After five wrong passwords, sign-in pauses for 15 minutes.";

    private sealed record StubTool(string Name, params string[] Words) : IAssistantTool
    {
        public string Description => "";
        public string Label => Name;
        public IReadOnlyList<string> Keywords => Words;
        public Task<ToolResult> RunAsync(string question, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private static readonly IAssistantTool[] Tools =
    [
        new StubTool("get_accounts", "balance"),
        new StubTool("get_payments", "payment"),
        new StubTool("search_help", "how do")
    ];

    private static IEnumerable<string> Choose(string? reply, string question) =>
        AssistantPrompt.ChooseTools(reply, question, Tools).Select(t => t.Name);

    [Fact]
    public void ChooseTools_IgnoresToolsThatDoNotExist() =>
        Assert.Equal(["get_accounts"], Choose("""{"tools":["transfer_money","get_accounts"]}""", "hello"));

    [Fact]
    public void ChooseTools_WhenModelAndKeywordsAgree_DropsTheRest() =>
        Assert.Equal(["get_payments"], Choose("""{"tools":["get_accounts","get_payments"]}""", "Where is my payment?"));

    [Theory]
    [InlineData(null)]
    [InlineData("not json")]
    [InlineData("""{"tools":"get_accounts"}""")]
    [InlineData("""{"tools":[]}""")]
    public void ChooseTools_WithoutAUsableReply_UsesKeywords(string? reply)
    {
        Assert.Equal(["get_payments"], Choose(reply, "Where is my payment?"));
        Assert.Equal(["search_help"], Choose(reply, "Hello"));
    }

    [Theory]
    [InlineData("Wait 15 minutes, then try again.", true)]
    [InlineData("Wait 30 minutes, then try again.", false)]
    [InlineData("Open the account and choose", false)]
    [InlineData("Visit bankflow-help.com to reset it.", false)]
    [InlineData("Write to help@bank.example.", false)]
    [InlineData("I have transferred the money.", false)]
    [InlineData("I've now approved your payment.", false)]
    [InlineData("", false)]
    public void ParseAnswer_ShowsOnlyAnswersThatAreSafe(string answer, bool accepted)
    {
        var parsed = AssistantPrompt.ParseAnswer($$"""{"answer":"{{answer}}"}""", Articles);

        Assert.Equal(accepted ? answer : null, parsed);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Wait 15 minutes.")]
    [InlineData("""{"answer":["Wait."]}""")]
    [InlineData("""{"answer":"\""}""")]
    public void ParseAnswer_WithTheWrongShape_ReturnsNull(string? reply) =>
        Assert.Null(AssistantPrompt.ParseAnswer(reply, Articles));
}
