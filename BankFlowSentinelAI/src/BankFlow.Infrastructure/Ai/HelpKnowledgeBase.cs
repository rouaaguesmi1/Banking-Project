using System.Text.RegularExpressions;
using BankFlow.Application.Abstractions.Ai;

namespace BankFlow.Infrastructure.Ai;

/// <summary>
/// Searches the help articles in Ai/Knowledge by meaning and by shared words. The articles are few and
/// ship with the app, so their vectors live in memory and no vector database is needed. Without an
/// embedding model, word matching still works alone.
/// </summary>
public sealed partial class HelpKnowledgeBase(IEmbeddingModel embeddings) : IKnowledgeBase, IDisposable
{
    // Measured on these articles with all-minilm: the best passage scored 0.39 or more for related
    // questions, and 0.32 or less for unrelated ones. Measure again if the model changes.
    private const double MinMeaning = 0.35;
    private const double MaxGapToBest = 0.2;
    private const double MinWordsAlone = 0.3;
    private const double WordWeight = 0.3;

    // Declared first: static fields initialize in order, and PassageWords needs it.
    private static readonly HashSet<string> CommonWords =
    [
        "the", "and", "are", "can", "did", "does", "for", "from", "has", "have", "how", "its", "not", "that", "this",
        "was", "what", "when", "where", "which", "who", "why", "will", "with", "you", "your", "happens", "there"
    ];

    private static readonly IReadOnlyList<HelpPassage> Passages = Load();
    private static readonly IReadOnlyList<HashSet<string>> PassageWords =
        [.. Passages.Select(p => WordsIn($"{p.Article} {p.Section} {p.Text}"))];

    private readonly SemaphoreSlim _loading = new(1, 1);
    private volatile IReadOnlyList<float[]>? _vectors;

    public async Task<IReadOnlyList<HelpPassage>> SearchAsync(
        string question, int limit, CancellationToken cancellationToken = default)
    {
        var words = WordsIn(question);
        var vectors = await GetPassageVectorsAsync(cancellationToken);
        var questionVector = vectors is null ? null : (await embeddings.EmbedAsync([question], cancellationToken))?[0];

        var ranked = Passages
            .Select((passage, i) =>
            {
                var wordScore = WordScore(words, i);
                if (questionVector is null)
                    return (passage, score: wordScore, relevant: wordScore >= MinWordsAlone);

                var meaning = Similarity(questionVector, vectors![i]);
                return (passage, score: meaning + WordWeight * wordScore, relevant: meaning >= MinMeaning);
            })
            .Where(x => x.relevant)
            .OrderByDescending(x => x.score)
            .Take(limit)
            .ToList();

        return [.. ranked.Where(x => ranked[0].score - x.score <= MaxGapToBest).Select(x => x.passage)];
    }

    private async Task<IReadOnlyList<float[]>?> GetPassageVectorsAsync(CancellationToken cancellationToken)
    {
        if (_vectors is { } ready) return ready;

        await _loading.WaitAsync(cancellationToken);
        try
        {
            return _vectors ??= await embeddings.EmbedAsync(
                [.. Passages.Select(p => $"{p.Section}. {p.Text}")], cancellationToken);
        }
        finally
        {
            _loading.Release();
        }
    }

    /// <summary>The share of the question's words found in a passage, where rarer words count for more.</summary>
    private static double WordScore(HashSet<string> questionWords, int passage)
    {
        double found = 0, total = 0;
        foreach (var word in questionWords)
        {
            var passagesWithWord = PassageWords.Count(p => p.Contains(word));
            var weight = Math.Log(1 + (double)Passages.Count / (1 + passagesWithWord));
            total += weight;
            if (PassageWords[passage].Contains(word)) found += weight;
        }
        return total == 0 ? 0 : found / total;
    }

    private static double Similarity(float[] a, float[] b)
    {
        double dot = 0, lengthA = 0, lengthB = 0;
        for (var i = 0; i < Math.Min(a.Length, b.Length); i++)
        {
            dot += a[i] * b[i];
            lengthA += a[i] * a[i];
            lengthB += b[i] * b[i];
        }
        return lengthA == 0 || lengthB == 0 ? 0 : dot / Math.Sqrt(lengthA * lengthB);
    }

    private static HashSet<string> WordsIn(string text) =>
        [.. WordPattern().Matches(text.ToLowerInvariant()).Select(m => m.Value).Where(w => !CommonWords.Contains(w)).Select(Stem)];

    /// <summary>Crude, but enough to match "freezing" with "freeze" and "payments" with "payment".</summary>
    private static string Stem(string word)
    {
        foreach (var ending in (string[])["ing", "ed", "es", "s", "e"])
            if (word.Length - ending.Length >= 4 && word.EndsWith(ending, StringComparison.Ordinal))
                return word[..^ending.Length];
        return word;
    }

    [GeneratedRegex("[a-z]{3,}")]
    private static partial Regex WordPattern();

    /// <summary>Splits each article at its "##" headings. One section answers one question, so it makes a good passage.</summary>
    private static IReadOnlyList<HelpPassage> Load()
    {
        var assembly = typeof(HelpKnowledgeBase).Assembly;
        var passages = new List<HelpPassage>();
        foreach (var name in assembly.GetManifestResourceNames().Where(n => n.EndsWith(".md")).Order(StringComparer.Ordinal))
        {
            using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
            var parts = reader.ReadToEnd().ReplaceLineEndings("\n").Split("\n## ");
            var article = parts[0].TrimStart('#', ' ').Trim();
            passages.AddRange(parts.Skip(1).Select(part =>
            {
                var section = part.Split('\n', 2);
                return new HelpPassage(article, section[0].Trim(), section[1].Trim());
            }));
        }
        return passages;
    }

    public void Dispose() => _loading.Dispose();
}
