using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using UniManage.Models;

namespace UniManage.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Course> Courses { get; set; }
        public DbSet<Enrollment> Enrollments { get; set; }
        public DbSet<Assignment> Assignments { get; set; }
        public DbSet<Submission> Submissions { get; set; }
        public DbSet<Message> Messages { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Configure ApplicationUser (Identity) - Add Bio configuration
            builder.Entity<ApplicationUser>()
                .Property(u => u.Bio)
                .HasMaxLength(500);

            // Configure Course relationships
            builder.Entity<Course>()
                .HasOne(c => c.Prerequisite)
                .WithMany()
                .HasForeignKey(c => c.PrerequisiteId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Course>()
                .HasOne(c => c.Lecturer)
                .WithMany()
                .HasForeignKey(c => c.LecturerId);

            // Configure Enrollment relationships
            builder.Entity<Enrollment>()
                .HasOne(e => e.Course)
                .WithMany(c => c.Enrollments)
                .HasForeignKey(e => e.CourseId);

            builder.Entity<Enrollment>()
                .HasOne(e => e.Student)
                .WithMany(u => u.Enrollments)
                .HasForeignKey(e => e.StudentId);

            // Configure Assignment relationships
            builder.Entity<Assignment>()
                .HasOne(a => a.Course)
                .WithMany(c => c.Assignments)
                .HasForeignKey(a => a.CourseId);

            // Configure Submission relationships
            builder.Entity<Submission>()
                .HasOne(s => s.Assignment)
                .WithMany(a => a.Submissions)
                .HasForeignKey(s => s.AssignmentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Submission>()
                .HasOne(s => s.Student)
                .WithMany(u => u.Submissions)
                .HasForeignKey(s => s.StudentId);

            // Configure Message relationships
            builder.Entity<Message>()
                .HasOne(m => m.Sender)
                .WithMany(u => u.SentMessages)
                .HasForeignKey(m => m.SenderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Message>()
                .HasOne(m => m.Receiver)
                .WithMany(u => u.ReceivedMessages)
                .HasForeignKey(m => m.ReceiverId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Message>()
                .HasOne(m => m.Course)
                .WithMany()
                .HasForeignKey(m => m.CourseId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<Message>()
                .HasOne(m => m.ReplyTo)
                .WithMany()
                .HasForeignKey(m => m.ReplyToId)
                .OnDelete(DeleteBehavior.Restrict);

            // Add unique index to prevent duplicate submissions per assignment
            builder.Entity<Submission>()
                .HasIndex(s => new { s.StudentId, s.AssignmentId })
                .IsUnique();

            // Add unique index to prevent duplicate enrollments
            builder.Entity<Enrollment>()
                .HasIndex(e => new { e.StudentId, e.CourseId })
                .IsUnique();

            // Configure Submission file storage
            builder.Entity<Submission>()
                .Property(s => s.FileData)
                .HasColumnType("varbinary(max)");

            builder.Entity<Submission>()
                .Property(s => s.FileName)
                .HasMaxLength(255);

            builder.Entity<Submission>()
                .Property(s => s.ContentType)
                .HasMaxLength(100);

            // Configure Assignment file storage
            builder.Entity<Assignment>()
                .Property(a => a.FileData)
                .HasColumnType("varbinary(max)");

            builder.Entity<Assignment>()
                .Property(a => a.FileName)
                .HasMaxLength(255);

            builder.Entity<Assignment>()
                .Property(a => a.ContentType)
                .HasMaxLength(100);

            // Configure Message properties
            builder.Entity<Message>()
                .Property(m => m.Subject)
                .HasMaxLength(200);

            builder.Entity<Message>()
                .Property(m => m.Body)
                .HasColumnType("nvarchar(max)");
        }
    }
}