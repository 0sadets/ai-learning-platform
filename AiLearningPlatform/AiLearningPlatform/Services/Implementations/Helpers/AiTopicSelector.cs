
using System.Text.RegularExpressions;

namespace AiLearningPlatform.Services.Implementations.Helpers;

public sealed record AiTopicChunk(
    string Ref,
    int MaterialId,
    string Text);

public sealed record AiTopicSelectionResult(
    IReadOnlyList<string> SelectedRefs,
    int DetectedTopics,
    int CoveredTopics);

public static class AiTopicSelector
{
    private const double TopicSimilarityThreshold = 0.26;

    private static readonly HashSet<string> StopWords = new(
        StringComparer.OrdinalIgnoreCase)
    {
        "але", "або", "для", "від", "над", "під",
        "при", "про", "між", "через", "після",
        "перед", "його", "їхні", "який", "яка",
        "яке", "які", "цього", "цьому", "також",
        "було", "були", "була", "буде", "можна",
        "вони", "вона", "воно", "того", "тому",
        "себе", "коли", "тоді", "такий", "таким",
        "the", "and", "for", "with", "from",
        "that", "this", "are", "was", "were"
    };

    public static AiTopicSelectionResult Select(
        IReadOnlyList<AiTopicChunk> chunks,
        int maxBatches,
        int maxBatchChars)
    {
        if (chunks.Count == 0)
        {
            return new AiTopicSelectionResult(
                Array.Empty<string>(), 0, 0);
        }

        if (maxBatches <= 0 || maxBatchChars <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(maxBatches));

        // Оцінюємо навчальну цінність кожного фрагмента
        var educationalScores = chunks
            .Select(x => AiEducationalValueScorer.Score(x.Text))
            .ToArray();

        // Адаптивний поріг з мінімальним значенням 0.30
        var qualityThreshold = Math.Max(
            0.30,
            educationalScores.Max() * 0.52);

        // До тематичного відбору допускаємо
        // тільки фрагменти достатньої якості
        var eligibleIndices = Enumerable
            .Range(0, chunks.Count)
            .Where(i =>
                educationalScores[i] >= qualityThreshold)
            .ToHashSet();

        if (eligibleIndices.Count == 0)
        {
            throw new ArgumentException(
                "У вибраних матеріалах не вдалося знайти " +
                "фрагменти з достатнім навчальним змістом.");
        }


        // 1. Частоти слів у кожному фрагменті
        var frequencies = chunks
            .Select(chunk => Regex
                .Matches(
                    chunk.Text.ToLowerInvariant(),
                    @"[\p{L}\p{N}]{3,}")
                .Cast<Match>()
                .Select(m => m.Value)
                .Where(w => !StopWords.Contains(w))
                .GroupBy(w => w)
                .ToDictionary(g => g.Key, g => g.Count()))
            .ToList();

        // 2. Document Frequency
        var documentFrequency = frequencies
            .SelectMany(x => x.Keys)
            .GroupBy(x => x)
            .ToDictionary(g => g.Key, g => g.Count());

        var totalDocuments = chunks.Count;

        double Idf(string term) =>
            Math.Log(
                (totalDocuments + 1.0) /
                (documentFrequency[term] + 1.0)) + 1.0;

        // 3. TF-IDF-вектори
        var vectors = frequencies.Select(words =>
        {
            var vector = words.ToDictionary(
                x => x.Key,
                x => (1.0 + Math.Log(x.Value)) * Idf(x.Key));

            var norm = Math.Sqrt(
                vector.Values.Sum(x => x * x));

            if (norm > 0)
            {
                foreach (var key in vector.Keys.ToList())
                    vector[key] /= norm;
            }

            return vector;
        }).ToList();


        // 4. Лексична інформативність
        var lexicalImportance = frequencies.Select(words =>
        {
            if (words.Count == 0)
                return 0.0;

            var richness = Math.Min(
                1.0, words.Count / 35.0);

            var distinctiveness = Math.Min(
                1.0,
                words.Keys.Average(Idf) / 3.0);

            return 0.65 * richness +
                   0.35 * distinctiveness;
        }).ToArray();

        // Підсумкова оцінка:
        // 80% навчальна цінність
        // 20% лексична інформативність
        var importance = Enumerable
            .Range(0, chunks.Count)
            .Select(i =>
                0.80 * educationalScores[i] +
                0.20 * lexicalImportance[i])
            .ToArray();


        // 5. Лексико-тематичні групи
        var topics = new List<List<int>>();
        var topicOf = new int[chunks.Count];

        for (var i = 0; i < chunks.Count; i++)
        {
            if (!eligibleIndices.Contains(i))
                continue;

            var bestTopic = -1;
            var bestSimilarity = 0.0;

            for (var t = 0; t < topics.Count; t++)
            {
                var similarity = topics[t]
                    .Max(j => Cosine(vectors[i], vectors[j]));

                if (similarity > bestSimilarity)
                {
                    bestSimilarity = similarity;
                    bestTopic = t;
                }
            }

            if (bestTopic < 0 ||
                bestSimilarity < TopicSimilarityThreshold)
            {
                bestTopic = topics.Count;
                topics.Add(new List<int>());
            }

            topics[bestTopic].Add(i);
            topicOf[i] = bestTopic;
        }

        // 6. Вибір різноманітних фрагментів
        var selected = new HashSet<int>();

        bool Fits(int candidate)
        {
            var indexes = selected
                .Append(candidate)
                .Distinct()
                .OrderBy(i => i);

            var batchCount = 1;
            var currentChars = 0;

            foreach (var index in indexes)
            {
                var length = chunks[index].Text.Length;

                if (length > maxBatchChars)
                    return false;

                if (currentChars > 0 &&
                    currentChars + length > maxBatchChars)
                {
                    batchCount++;
                    currentChars = 0;
                }

                if (batchCount > maxBatches)
                    return false;

                currentChars += length;
            }

            return true;
        }

        // Спочатку намагаємося представити кожен матеріал

        foreach (var group in Enumerable
            .Range(0, chunks.Count)
            .Where(i => eligibleIndices.Contains(i))
            .GroupBy(i => chunks[i].MaterialId))
        {
            foreach (var index in group
                .OrderByDescending(i => importance[i]))
            {
                if (!Fits(index))
                    continue;

                selected.Add(index);
                break;
            }
        }

        // Додаємо найкращий фрагмент із ще неохоплених тем
        foreach (var topic in topics
            .OrderByDescending(t => t.Max(i => importance[i])))
        {
            if (topic.Any(selected.Contains))
                continue;

            foreach (var index in topic
                .OrderByDescending(i => importance[i]))
            {
                if (!Fits(index))
                    continue;

                selected.Add(index);
                break;
            }
        }

        // Далі застосовуємо MMR-подібний відбір:
        // інформативність + відмінність від вибраних
        while (true)
        {
            var bestIndex = -1;
            var bestScore = double.NegativeInfinity;

            for (var i = 0; i < chunks.Count; i++)
            {

                if (selected.Contains(i) ||
                    !eligibleIndices.Contains(i) ||
                    !Fits(i))
                {
                    continue;
                }


                var maxSimilarity = selected.Count == 0
                    ? 0.0
                    : selected.Max(j =>
                        Cosine(vectors[i], vectors[j]));

                var newTopic = selected.All(j =>
                    topicOf[j] != topicOf[i]);

                var score =
                    0.55 * importance[i] +
                    0.35 * (1.0 - maxSimilarity) +
                    (newTopic ? 0.10 : 0.0);

                if (score > bestScore)
                {
                    bestScore = score;
                    bestIndex = i;
                }
            }

            if (bestIndex < 0)
                break;

            selected.Add(bestIndex);
        }

        var selectedRefs = selected
            .OrderBy(i => i)
            .Select(i => chunks[i].Ref)
            .ToList();

        var coveredTopics = selected
            .Select(i => topicOf[i])
            .Distinct()
            .Count();

        return new AiTopicSelectionResult(
            selectedRefs,
            topics.Count,
            coveredTopics);
    }

    private static double Cosine(
        IReadOnlyDictionary<string, double> first,
        IReadOnlyDictionary<string, double> second)
    {
        if (first.Count == 0 || second.Count == 0)
            return 0;

        var smaller = first.Count <= second.Count
            ? first : second;

        var larger = first.Count <= second.Count
            ? second : first;

        var dot = 0.0;

        foreach (var (term, weight) in smaller)
        {
            if (larger.TryGetValue(term, out var other))
                dot += weight * other;
        }

        // Вектори вже нормалізовані
        return dot;
    }
}
