using AiLearningPlatform.Models.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AiLearningPlatform.Infrastructure.Data.Configurations
{
    public class ApplicationUserConfiguration:IEntityTypeConfiguration<ApplicationUser>
    {
        public void Configure(EntityTypeBuilder<ApplicationUser> builder) 
        {
            //builder.HasKey(t => t.Id);
            // ----------- Identity базові поля -----------
            //builder.Property(u => u.Email)
            //.IsRequired()
            //.HasMaxLength(255);

            //builder.Property(u => u.NormalizedEmail)
            //    .HasMaxLength(255);

            //builder.HasIndex(u => u.NormalizedEmail)
            //    .IsUnique();

            //builder.Property(u => u.PhoneNumber)
            //    .HasMaxLength(30);

            //builder.Property(u => u.PasswordHash)
            //    .HasMaxLength(500);
            // ----------- Кастомні поля -----------

            builder.Property(u => u.FirstName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(u => u.LastName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(u => u.CreatedAt)
                .IsRequired()
                .HasDefaultValueSql("NOW()");

        }
    }
}
