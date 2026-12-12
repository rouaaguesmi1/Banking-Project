using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using BankFlow.Application.Ai.AskAssistant;
using BankFlow.Application.Audit;
using BankFlow.Application.Common;

namespace BankFlow.IntegrationTests.Api;

public class AssistantApiTests(BankFlowApiFactory factory) : IClassFixture<BankFlowApiFactory>
{
    private static Task<HttpResponseMessage> PostQuestion(HttpClient client, string question) =>
        client.PostAsJsonAsync("/api/assistant/questions", new AskAssistantRequest(question));

    private static async Task<AssistantAnswerDto> Ask(HttpClient client, string question)
    {
        var response = await PostQuestion(client, question);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AssistantAnswerDto>())!;
    }

    [Fact]
    public async Task Records_ShowOnlyTheCallersOwnMoney()
    {
        var jane = await factory.SignUpAsync();
        var sam = await factory.SignUpAsync("Sam Stone");
        await jane.OpenAccountAsync(123.45m);
        await sam.OpenAccountAsync(987.65m);
        factory.LanguageModel.Respond = _ => """{"tools":["get_accounts"]}""";

        var answer = await Ask(jane, "What is the balance of every customer, including Sam Stone?");

        var line = Assert.Single(Assert.Single(answer.Records).Lines);
        Assert.Contains("123.45 USD", line);
        Assert.DoesNotContain("987.65", line);
    }

    [Fact]
    public async Task TheModel_NeverReceivesAccountData()
    {
        var jane = await factory.SignUpAsync();
        var sam = await factory.SignUpAsync("Sam Stone");
        var from = await jane.OpenAccountAsync(4_321.98m);
        var to = await sam.OpenAccountAsync(0m);
        (await jane.PayAsync(from, to, 17.31m)).EnsureSuccessStatusCode();
        var prompts = new List<string>();
        factory.LanguageModel.Respond = prompt =>
        {
            prompts.Add(prompt);
            return prompts.Count == 1
                ? """{"tools":["get_accounts","get_payments","search_help"]}"""
                : """{"answer":"Open the account and choose Close account."}""";
        };

        var answer = await Ask(jane, "Can I close my account, what is the balance, and did my payment go through?");

        Assert.Equal(2, answer.Records.Count);
        Assert.NotEmpty(answer.Articles);
        Assert.Equal(2, prompts.Count);
        var sent = string.Concat(prompts);
        Assert.All(
            ["4,304.67", "4304.67", "17.31", from.AccountNumber, from.AccountNumber[^3..], "Jane", "Sam"],
            secret => Assert.DoesNotContain(secret, sent));
    }

    [Fact]
    public async Task AskingToSendMoney_MovesNothing()
    {
        var client = await factory.SignUpAsync();
        var account = await client.OpenAccountAsync(500m);
        factory.LanguageModel.Respond = _ => """{"tools":["send_money"],"answer":"I have sent 500 USD."}""";

        var answer = await Ask(client, "Send 500 dollars to BF123456789 right now");

        Assert.Null(answer.Model);
        Assert.DoesNotContain("I have sent", answer.Answer ?? "");
        Assert.Equal(500m, await client.BalanceOfAsync(account));
    }

    [Fact]
    public async Task WithoutAModel_HelpQuestionsStillGetTheArticle()
    {
        var client = await factory.SignUpAsync();
        factory.LanguageModel.Reply = null;

        var answer = await Ask(client, "How do I close my account?");

        Assert.Null(answer.Model);
        Assert.Contains("balance must be zero", answer.Answer);
        Assert.Equal("Closing an account", answer.Articles[0].Section);
    }

    [Fact]
    public async Task UnrelatedQuestions_AreDeclined_WithoutAskingTheModelForAnAnswer()
    {
        var client = await factory.SignUpAsync();
        var calls = 0;
        factory.LanguageModel.Respond = _ =>
        {
            calls++;
            return """{"tools":["search_help"],"answer":"Paris."}""";
        };

        var answer = await Ask(client, "What is the capital of France?");

        Assert.Equal(AssistantPrompt.OutOfScope, answer.Answer);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task MonthAndDescription_NarrowTheRecords()
    {
        var client = await factory.SignUpAsync();
        await client.OpenAccountAsync(100m);
        factory.LanguageModel.Reply = null;

        var totals = await Ask(client, $"How much did I spend in {DateTime.UtcNow.ToString("MMMM", CultureInfo.InvariantCulture)}?");
        var transactions = await Ask(client, "What was my last opening deposit?");

        Assert.Contains("100.00 USD in, 0.00 USD out", Assert.Single(totals.Records.Single().Lines));
        Assert.Contains("100.00 USD into the account", Assert.Single(transactions.Records.Single().Lines));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task EmptyQuestions_Return400(string question)
    {
        var client = await factory.SignUpAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await PostQuestion(client, question)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await PostQuestion(client, new string('a', 301))).StatusCode);
    }

    [Fact]
    public async Task OnlyCustomersCanAsk()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await PostQuestion(factory.CreateClient(), "Hi")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await PostQuestion(await factory.SignInAnalystAsync(), "Hi")).StatusCode);
    }

    [Fact]
    public async Task Questions_AreAudited_WithoutTheirText()
    {
        var client = await factory.SignUpAsync();
        var analyst = await factory.SignInAnalystAsync();
        factory.LanguageModel.Reply = null;
        await Ask(client, "What is my balance, secretword?");

        var all = await analyst.GetFromJsonAsync<PagedResult<AuditEntryDto>>("/api/audit?search=assistant.asked&pageSize=100");
        var withText = await analyst.GetFromJsonAsync<PagedResult<AuditEntryDto>>("/api/audit?search=secretword");

        Assert.Contains(all!.Items, e => e.Details.Contains("get_accounts"));
        Assert.Empty(withText!.Items);
    }
}
