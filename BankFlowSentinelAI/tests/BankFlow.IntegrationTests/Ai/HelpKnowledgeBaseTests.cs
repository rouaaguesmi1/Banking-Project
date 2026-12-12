using BankFlow.Infrastructure.Ai;

namespace BankFlow.IntegrationTests.Ai;

public class HelpKnowledgeBaseTests
{
    private sealed class StubEmbeddings(Func<string, float[]>? embed) : IEmbeddingModel
    {
        public int Calls { get; private set; }

        public Task<IReadOnlyList<float[]>?> EmbedAsync(
            IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.FromResult<IReadOnlyList<float[]>?>(embed is null ? null : [.. texts.Select(embed)]);
        }
    }

    [Theory]
    [InlineData("How do I close my account?", "Closing an account")]
    [InlineData("I typed wrong passwords and I am locked out", "Locked out after wrong passwords")]
    [InlineData("Can I pay in another currency?", "Paying in another currency")]
    public async Task WithoutAnEmbeddingModel_FindsArticlesByWords(string question, string expected)
    {
        using var knowledge = new HelpKnowledgeBase(new StubEmbeddings(null));

        var passages = await knowledge.SearchAsync(question, 3);

        Assert.Equal(expected, passages[0].Section);
        Assert.NotEmpty(passages[0].Text);
    }

    [Fact]
    public async Task WithoutAnEmbeddingModel_UnrelatedQuestionsFindNothing()
    {
        using var knowledge = new HelpKnowledgeBase(new StubEmbeddings(null));

        Assert.Empty(await knowledge.SearchAsync("What is the capital of France?", 3));
    }

    [Fact]
    public async Task WithAnEmbeddingModel_RanksByMeaning_AndKeepsPassageVectors()
    {
        // Pretend the model places this question next to the scam article, with no words in common.
        var embeddings = new StubEmbeddings(text =>
            text.StartsWith("Spotting a scam") || text == "Is this caller genuine?" ? [1f, 0f] : [0f, 1f]);
        using var knowledge = new HelpKnowledgeBase(embeddings);

        var first = await knowledge.SearchAsync("Is this caller genuine?", 3);
        await knowledge.SearchAsync("Is this caller genuine?", 3);

        Assert.Equal("Spotting a scam", Assert.Single(first).Section);
        Assert.Equal(3, embeddings.Calls);
    }
}
