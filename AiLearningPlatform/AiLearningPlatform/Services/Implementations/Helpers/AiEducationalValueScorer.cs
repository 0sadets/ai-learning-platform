
using System.Text.RegularExpressions;

namespace AiLearningPlatform.Services.Implementations.Helpers;

public static class AiEducationalValueScorer
{
    private static readonly Regex Words = new(
        @"[\p{L}]{3,}",
        RegexOptions.Compiled);

    // Ознаки навчального змісту
    private static readonly Regex EducationalTerms = new(
        @"\b(?:означен\p{L}*|визначенн\p{L}*|" +
        @"теорем\p{L}*|доведен\p{L}*|" +
        @"властивост\p{L}*|приклад\p{L}*|" +
        @"розв[’']язан\p{L}*|обчисл\p{L}*|" +
        @"метод\p{L}*|формул\p{L}*|" +
        @"алгоритм\p{L}*|рівнян\p{L}*|" +
        @"інтеграл\p{L}*|похідн\p{L}*|" +
        @"функці\p{L}*|наслідк\p{L}*|" +
        @"причин\p{L}*|дослідженн\p{L}*)\b",
        RegexOptions.Compiled |
        RegexOptions.IgnoreCase |
        RegexOptions.CultureInvariant);

    // Ознаки пояснень і причинно-наслідкових зв'язків
    private static readonly Regex ExplanationTerms = new(
        @"\b(?:оскільки|тому|внаслідок|" +
        @"назива\p{L}*|дорівню\p{L}*|" +
        @"визнача\p{L}*|відбул\p{L}*|" +
        @"призвод\p{L}*|отриму\p{L}*|" +
        @"застосову\p{L}*|поясню\p{L}*)\b",
        RegexOptions.Compiled |
        RegexOptions.IgnoreCase |
        RegexOptions.CultureInvariant);

    // Математичні оператори та позначення
    private static readonly Regex MathematicalNotation = new(
        @"[=∫∑√≤≥≈∞∂]|" +
        @"\b(?:lim|sin|cos|tg|log|ln)\b",
        RegexOptions.Compiled |
        RegexOptions.IgnoreCase |
        RegexOptions.CultureInvariant);

    // Адміністративна інформація
    private static readonly Regex AdministrativeTerms = new(
        @"\b(?:міністерств\p{L}*|" +
        @"університет\p{L}*|кафедр\p{L}*|" +
        @"рецензент\p{L}*|укладач\p{L}*|" +
        @"затверджен\p{L}*|спеціальност\p{L}*|" +
        @"методичн\p{L}*\s+вказівк\p{L}*)\b",
        RegexOptions.Compiled |
        RegexOptions.IgnoreCase |
        RegexOptions.CultureInvariant);

    // Ознаки змісту, переліку занять
    private static readonly Regex ContentsLines = new(
        @"^\s*(?:заняття|тема|розділ)\s+\d+" +
        @"[^\r\n]*$|\.{3,}\s*\d+\s*$",
        RegexOptions.Compiled |
        RegexOptions.Multiline |
        RegexOptions.IgnoreCase |
        RegexOptions.CultureInvariant);

    // Ознаки бібліографії
    private static readonly Regex BibliographyTerms = new(
        @"\b(?:список\s+літератури|література|" +
        @"бібліограф\p{L}*|видавництв\p{L}*|" +
        @"збірник\s+задач|стор\.\s*\d+)\b",
        RegexOptions.Compiled |
        RegexOptions.IgnoreCase |
        RegexOptions.CultureInvariant);

    public static double Score(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return 0;

        var wordsCount = Words.Matches(text).Count;

        var sentences = Regex.Split(
            text, @"[.!?]+(?:\s+|$)");

        var meaningfulSentences = sentences.Count(
            sentence => Words.Matches(sentence).Count >= 8);

        var educationalCount =
            EducationalTerms.Matches(text).Count;

        var explanationCount =
            ExplanationTerms.Matches(text).Count;

        var notationCount =
            MathematicalNotation.Matches(text).Count;

        var administrativeCount =
            AdministrativeTerms.Matches(text).Count;

        var contentsCount =
            ContentsLines.Matches(text).Count;

        var bibliographyCount =
            BibliographyTerms.Matches(text).Count;

        // Позитивні показники
        var score = 0.10;

        // Достатній обсяг змістовного тексту
        score += 0.12 *
            Math.Min(1.0, wordsCount / 120.0);

        // Розгорнуті пояснення
        score += 0.24 *
            Math.Min(1.0, meaningfulSentences / 5.0);

        // Навчальні терміни
        score += 0.24 *
            Math.Min(1.0, educationalCount / 6.0);

        // Пояснення процесів і закономірностей
        score += 0.14 *
            Math.Min(1.0, explanationCount / 4.0);

        // Формули та математичні позначення
        score += 0.14 *
            Math.Min(1.0, notationCount / 4.0);

        // Негативні показники
        score -= 0.42 *
            Math.Min(1.0, administrativeCount / 3.0);

        score -= 0.42 *
            Math.Min(1.0, contentsCount / 5.0);

        score -= 0.24 *
            Math.Min(1.0, bibliographyCount / 3.0);

        return Math.Clamp(score, 0, 1);
    }
}
