using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace UniManage.Models
{
    public class Submission
    {
        [Key]
        public int SubmissionId { get; set; }

        [Required]
        public int AssignmentId { get; set; }

        [ForeignKey("AssignmentId")]
        public virtual Assignment? Assignment { get; set; }

        [Required]
        public string StudentId { get; set; } = string.Empty;

        [ForeignKey("StudentId")]
        public virtual ApplicationUser? Student { get; set; }

        [DataType(DataType.DateTime)]
        public DateTime SubmissionDate { get; set; } = DateTime.Now;

        // File storage for submission
        public byte[]? FileData { get; set; }
        public string? FileName { get; set; }
        public string? ContentType { get; set; }

        [DataType(DataType.MultilineText)]
        public string? Comments { get; set; }

        // Grade and feedback
        public int? PointsEarned { get; set; }
        public string? Feedback { get; set; }
        public DateTime? GradedDate { get; set; }

        [NotMapped]
        public bool IsLate => Assignment != null && SubmissionDate > Assignment.Deadline;

        [NotMapped]
        public bool HasFile => FileData != null && FileData.Length > 0;

        [NotMapped]
        public bool IsGraded => PointsEarned.HasValue;
    }
}