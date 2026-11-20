using AiLearningPlatform.Models.Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AiLearningPlatform.Infrastructure.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser, IdentityRole<int>, int>
    {
        public ApplicationDbContext(
              DbContextOptions<ApplicationDbContext> options)
              : base(options)
        {
        }
        //public DbSet<ApplicationUser> ApplicationUsers { get; set; }
        public DbSet<Course> Courses { get; set; }
        public DbSet<Enrollment> Enrollments { get; set; }
        public DbSet<CourseMaterial> CourseMaterials { get; set; }
        public DbSet<Test> Tests { get; set; }
        public DbSet<Question> Questions { get; set; }
        public DbSet<AnswerOption> AnswerOptions { get; set; }
        public DbSet<TestAttempt> TestAttempts { get; set; }
        public DbSet<StudentAnswer> StudentAnswers { get; set; }
        public DbSet<StudentAnswerOption> StudentAnswerOptions { get; set; }
        public DbSet<CourseInvitation> CourseInvitations { get; set; }
        public DbSet<CourseMaterialContentSnapshot> CourseMaterialContentSnapshots {  get; set; }
        public DbSet<AiGenerationJob> AiGenerationJobs => Set<AiGenerationJob>();
        public DbSet<CourseKnowledgeGraph> CourseKnowledgeGraphs { get; set; }
        public DbSet<KnowledgeConcept> KnowledgeConcepts { get; set; }
        public DbSet<KnowledgeRelation> KnowledgeRelations { get; set; }
        public DbSet<KnowledgeRelationEvidence>  KnowledgeRelationEvidences { get; set; }
        public DbSet<KnowledgeConceptEvidence> KnowledgeConceptEvidences { get; set; }
        public DbSet<KnowledgeTopic> KnowledgeTopics { get; set; }
        public DbSet<KnowledgeTopicConcept> KnowledgeTopicConcepts
        { get; set; }
        public DbSet<QuestionKnowledgeConcept> QuestionKnowledgeConcepts
        { get; set; }
        public DbSet<TestAttemptConceptAssessment> TestAttemptConceptAssessments { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.ApplyConfigurationsFromAssembly(
                typeof(ApplicationDbContext).Assembly);
        }
    }
}
