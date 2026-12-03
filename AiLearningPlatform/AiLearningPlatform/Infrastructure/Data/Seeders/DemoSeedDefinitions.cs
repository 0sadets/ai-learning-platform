
using AiLearningPlatform.Models.Domain.Enums;

namespace AiLearningPlatform.Infrastructure.Data.Seeders
{
    internal sealed record DemoUserDefinition(
        string Email,
        string FirstName,
        string LastName);

    internal sealed record DemoCourseDefinition(
        string Key,
        string OwnerEmail,
        string Title,
        string Description,
        CourseVisibility Visibility,
        IReadOnlyList<string> ParticipantEmails);

    internal static class DemoSeedDefinitions
    {
        private static string TeacherEmail(int number) =>
            $"teacher{number:00}@ilearn.test";

        private static string StudentEmail(int number) =>
            $"student{number:00}@ilearn.test";

        private static string[] Participants(
            int[] students,
            params int[] teachers)
        {
            return students
                .Select(StudentEmail)
                .Concat(teachers.Select(TeacherEmail))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        public static IReadOnlyList<DemoUserDefinition> Users { get; } =
            new List<DemoUserDefinition>
            {
                new(TeacherEmail(1), "Олена", "Мельник"),
                new(TeacherEmail(2), "Андрій", "Коваленко"),
                new(TeacherEmail(3), "Ірина", "Шевченко"),
                new(TeacherEmail(4), "Максим", "Бондаренко"),
                new(TeacherEmail(5), "Наталія", "Ткаченко"),

                new(StudentEmail(1), "Софія", "Бондар"),
                new(StudentEmail(2), "Артем", "Кравчук"),
                new(StudentEmail(3), "Марія", "Гончар"),
                new(StudentEmail(4), "Дмитро", "Савчук"),
                new(StudentEmail(5), "Анна", "Левченко"),
                new(StudentEmail(6), "Богдан", "Романюк"),
                new(StudentEmail(7), "Катерина", "Поліщук"),
                new(StudentEmail(8), "Назар", "Коваль"),
                new(StudentEmail(9), "Дарина", "Мельник"),
                new(StudentEmail(10), "Владислав", "Бойко"),
                new(StudentEmail(11), "Олександра", "Сидоренко"),
                new(StudentEmail(12), "Роман", "Павлюк"),
                new(StudentEmail(13), "Юлія", "Мороз"),
                new(StudentEmail(14), "Ілля", "Ткаченко"),
                new(StudentEmail(15), "Єлизавета", "Дорошенко"),
                new(StudentEmail(16), "Олег", "Жук"),
                new(StudentEmail(17), "Вікторія", "Литвин"),
                new(StudentEmail(18), "Денис", "Климчук"),
                new(StudentEmail(19), "Христина", "Ткачук"),
                new(StudentEmail(20), "Максим", "Олійник")
            };

        public static IReadOnlyList<DemoCourseDefinition> Courses { get; } =
            new List<DemoCourseDefinition>
            {
                new(
                    "history-ukraine",
                    TeacherEmail(1),
                    "Історія України: від Русі до сучасності",
                    "Основні етапи української історії, державотворення, суспільні та культурні процеси.",
                    CourseVisibility.Public,
                    Participants(
                        new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 },
                        2, 3)
                ),

                new(
                    "ukrainian-culture",
                    TeacherEmail(1),
                    "Культурна спадщина України",
                    "Розвиток української культури, літератури, мистецтва та національних традицій.",
                    CourseVisibility.Private,
                    Participants(
                        new[] { 3, 5, 7, 10, 12, 15, 18, 20 },
                        5)
                ),

                new(
                    "programming-csharp",
                    TeacherEmail(2),
                    "Основи програмування C#",
                    "Базові конструкції мови C#, об'єктно-орієнтоване програмування та розробка застосунків.",
                    CourseVisibility.Public,
                    Participants(
                        new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 13, 15, 17 },
                        3)
                ),

                new(
                    "algorithms",
                    TeacherEmail(2),
                    "Алгоритми та структури даних",
                    "Алгоритми пошуку, сортування, структури даних та оцінювання складності алгоритмів.",
                    CourseVisibility.Private,
                    Participants(
                        new[] { 2, 4, 6, 8, 10, 12, 14, 16, 18, 20 },
                        4)
                ),

                new(
                    "database-systems",
                    TeacherEmail(3),
                    "Реляційні бази даних",
                    "Реляційна модель даних, SQL, нормалізація, індекси та основи роботи з PostgreSQL.",
                    CourseVisibility.Public,
                    Participants(
                        new[] { 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 },
                        1)
                ),

                new(
                    "information-systems",
                    TeacherEmail(3),
                    "Проєктування інформаційних систем",
                    "Аналіз вимог, моделювання предметної області та архітектурне проєктування систем.",
                    CourseVisibility.Private,
                    Participants(
                        new[] { 1, 3, 5, 7, 9, 11, 13, 15, 17, 19 },
                        2)
                ),

                new(
                    "computer-networks",
                    TeacherEmail(4),
                    "Комп'ютерні мережі",
                    "Мережеві протоколи, адресація, маршрутизація та принципи побудови комп'ютерних мереж.",
                    CourseVisibility.Public,
                    Participants(
                        new[] { 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18 },
                        5)
                ),

                new(
                    "cybersecurity",
                    TeacherEmail(4),
                    "Основи кібербезпеки",
                    "Основи захисту інформації, автентифікація, криптографія та аналіз кіберзагроз.",
                    CourseVisibility.Private,
                    Participants(
                        new[] { 1, 2, 4, 6, 8, 10, 12, 14, 16, 18 },
                        3)
                ),

                new(
                    "ai-education",
                    TeacherEmail(5),
                    "Штучний інтелект в освіті",
                    "Методи машинного навчання, генеративний штучний інтелект та його використання в освітньому процесі.",
                    CourseVisibility.Public,
                    Participants(
                        new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20 },
                        1)
                ),

                new(
                    "react-development",
                    TeacherEmail(5),
                    "Веброзробка на React",
                    "Компонентна архітектура, React, TypeScript, управління станом та інтеграція з API.",
                    CourseVisibility.Private,
                    Participants(
                        new[] { 2, 5, 8, 11, 14, 17, 20 },
                        4)
                ),

new(
    "higher-mathematics",
    TeacherEmail(1),
    "Вища математика",
    "Основи математичного аналізу, лінійної алгебри, диференціального та інтегрального числення. Розв'язування прикладних математичних задач.",
    CourseVisibility.Public,
    Participants(
        new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18 },
        3)
),

new(
    "general-physics",
    TeacherEmail(1),
    "Загальна фізика",
    "Основні закони механіки, термодинаміки, електрики, магнетизму та оптики. Фізичні явища і методи їх дослідження.",
    CourseVisibility.Private,
    Participants(
        new[] { 2, 4, 6, 8, 10, 12, 14, 16, 18, 20 },
        4)
),

new(
    "academic-english",
    TeacherEmail(2),
    "Англійська мова професійного спрямування",
    "Розвиток навичок професійного спілкування, читання науково-технічних текстів, ділового листування та презентації результатів роботи англійською мовою.",
    CourseVisibility.Public,
    Participants(
        new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 },
        1, 5)
),

new(
    "economics-fundamentals",
    TeacherEmail(2),
    "Основи економічної теорії",
    "Базові економічні поняття, ринкові механізми, попит і пропозиція, конкуренція, економічне зростання та функціонування підприємств.",
    CourseVisibility.Private,
    Participants(
        new[] { 3, 5, 7, 9, 11, 13, 15, 17, 19 },
        3)
),

new(
    "communication-psychology",
    TeacherEmail(3),
    "Психологія спілкування",
    "Психологічні особливості міжособистісної взаємодії, емоційний інтелект, комунікативні бар'єри, конфлікти та способи їх вирішення.",
    CourseVisibility.Public,
    Participants(
        new[] { 1, 3, 5, 7, 9, 11, 13, 15, 17, 19, 20 },
        1, 4)
),

new(
    "environmental-studies",
    TeacherEmail(3),
    "Екологія та сталий розвиток",
    "Основи екології, функціонування екосистем, вплив діяльності людини на довкілля, збереження природних ресурсів та принципи сталого розвитку.",
    CourseVisibility.Private,
    Participants(
        new[] { 2, 6, 10, 14, 18 },
        5)
),

new(
    "law-fundamentals",
    TeacherEmail(4),
    "Основи правознавства",
    "Основні поняття права, система законодавства України, конституційні права людини, цивільні, трудові та адміністративні правовідносини.",
    CourseVisibility.Public,
    Participants(
        new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14 },
        2)
),

new(
    "statistics-data-analysis",
    TeacherEmail(4),
    "Теорія ймовірностей та математична статистика",
    "Основи теорії ймовірностей, випадкові величини, статистичні розподіли, оцінювання параметрів та перевірка статистичних гіпотез.",
    CourseVisibility.Private,
    Participants(
        new[] { 4, 8, 12, 16, 20 },
        1)
),

new(
    "philosophy-critical-thinking",
    TeacherEmail(5),
    "Філософія та критичне мислення",
    "Основні філософські концепції, проблеми пізнання, логіка аргументації, аналіз суджень та розвиток навичок критичного мислення.",
    CourseVisibility.Public,
    Participants(
        new[] { 1, 2, 3, 5, 7, 9, 11, 13, 15, 17, 19 },
        3)
),

new(
    "academic-writing",
    TeacherEmail(5),
    "Основи наукових досліджень та академічне письмо",
    "Методологія наукових досліджень, пошук та аналіз джерел, оформлення наукових публікацій, цитування й принципи академічної доброчесності.",
    CourseVisibility.Private,
    Participants(
        new[] { 6, 9, 12, 15, 18, 20 },
        2)
)

            };
    }
}
