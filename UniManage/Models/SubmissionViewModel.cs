using System.ComponentModel.DataAnnotations;

namespace UniManage.Models
{
    public class SubmissionViewModel
    {
        public int AssignmentId { get; set; }
        public string AssignmentTitle { get; set; } = string.Empty;

        [DataType(DataType.MultilineText)]
        [Display(Name = "Comments")]
        public string? Comments { get; set; }

        [Display(Name = "Submission File")]
        public IFormFile? AssignmentFile { get; set; }
    }
}