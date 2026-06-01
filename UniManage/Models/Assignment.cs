using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Http;

namespace UniManage.Models
{
    public class Assignment
    {
        [Key]
        public int AssignmentId { get; set; }

        [Required]
        public int CourseId { get; set; }

        [ForeignKey("CourseId")]
        public virtual Course? Course { get; set; }

        [Required(ErrorMessage = "Title is required")]
        [StringLength(255, MinimumLength = 3, ErrorMessage = "Title must be between 3 and 255 characters")]
        public string Title { get; set; } = string.Empty;

        [StringLength(2000, ErrorMessage = "Description cannot exceed 2000 characters")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Deadline is required")]
        [DataType(DataType.DateTime)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd HH:mm}", ApplyFormatInEditMode = true)]
        public DateTime Deadline { get; set; }

        [Required]
        [Range(0, 1000, ErrorMessage = "Max points must be between 0 and 1000")]
        public int MaxPoints { get; set; } = 100;

        [StringLength(2000)]
        [Url(ErrorMessage = "Invalid URL format")]
        public string? MaterialUrl { get; set; }

        // Binary storage fields
        public byte[]? FileData { get; set; }

        [StringLength(255)]
        public string? FileName { get; set; }

        [StringLength(100)]
        public string? ContentType { get; set; }

        // Navigation property for submissions
        public virtual ICollection<Submission> Submissions { get; set; } = new List<Submission>();

        // Not mapped - used only for file upload in forms
        [NotMapped]
        [Display(Name = "Assignment File")]
        public IFormFile? AssignmentFile { get; set; }

        // Computed property to check if file exists
        [NotMapped]
        public bool HasFile => FileData != null && FileData.Length > 0;

        [NotMapped]
        public string FileSizeDisplay => HasFile ? FormatFileSize(FileData!.Length) : "No file";

        private string FormatFileSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return $"{len:0.##} {sizes[order]}";
        }
    }
}