using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace UniManage.Models
{
    public class Course
    {
        [Key]
        public int CourseId { get; set; }

        [Required]
        [StringLength(20)]
        [Display(Name = "Course Code")]
        public string CourseCode { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        [Display(Name = "Course Title")]
        public string Title { get; set; } = string.Empty;

        [DataType(DataType.MultilineText)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Credits")]
        public int Credits { get; set; }

        [Required]
        [Display(Name = "Maximum Capacity")]
        public int Capacity { get; set; }

        [Display(Name = "Prerequisite")]
        public int? PrerequisiteId { get; set; }

        [ForeignKey("PrerequisiteId")]
        public virtual Course? Prerequisite { get; set; }

        public string? LecturerId { get; set; }

        [ForeignKey("LecturerId")]
        public virtual ApplicationUser? Lecturer { get; set; }

        // Navigation properties
        public virtual ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();

        // Add this line - Assignments navigation property
        public virtual ICollection<Assignment> Assignments { get; set; } = new List<Assignment>();
    }
}