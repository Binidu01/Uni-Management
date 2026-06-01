using System.ComponentModel.DataAnnotations;

namespace UniManage.Models
{
    public class GradingViewModel
    {
        public int SubmissionId { get; set; }
        public int AssignmentId { get; set; }
        public string AssignmentTitle { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string StudentEmail { get; set; } = string.Empty;
        public DateTime SubmissionDate { get; set; }
        public bool IsLate { get; set; }
        public string? FileName { get; set; }
        public byte[]? FileData { get; set; }
        public string? Comments { get; set; }

        [Required]
        [Range(0, 1000, ErrorMessage = "Points must be between 0 and 1000")]
        [Display(Name = "Points Earned")]
        public int PointsEarned { get; set; }

        [DataType(DataType.MultilineText)]
        [Display(Name = "Feedback")]
        public string? Feedback { get; set; }

        public int MaxPoints { get; set; }
    }
}