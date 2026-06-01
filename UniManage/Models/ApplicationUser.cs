using Microsoft.AspNetCore.Identity;

namespace UniManage.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? UserType { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Bio { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation property for Enrollments
        public virtual ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();

        // Navigation property for Submissions
        public virtual ICollection<Submission> Submissions { get; set; } = new List<Submission>();

        // Navigation properties for Messages
        public virtual ICollection<Message> SentMessages { get; set; } = new List<Message>();
        public virtual ICollection<Message> ReceivedMessages { get; set; } = new List<Message>();

        public string FullName => $"{FirstName} {LastName}".Trim();

        public string Initials
        {
            get
            {
                if (string.IsNullOrEmpty(FirstName) && string.IsNullOrEmpty(LastName))
                    return "U";

                var firstInitial = string.IsNullOrEmpty(FirstName) ? "" : FirstName[0].ToString();
                var lastInitial = string.IsNullOrEmpty(LastName) ? "" : LastName[0].ToString();
                return $"{firstInitial}{lastInitial}".ToUpper();
            }
        }
    }
}