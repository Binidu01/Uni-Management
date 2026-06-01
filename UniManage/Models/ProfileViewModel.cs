using System.ComponentModel.DataAnnotations;

namespace UniManage.Models
{
    public class ProfileViewModel
    {
        [Required]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Phone]
        [Display(Name = "Phone Number")]
        public string? PhoneNumber { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Date of Birth")]
        public DateTime? DateOfBirth { get; set; }

        [Display(Name = "Bio")]
        [StringLength(500)]
        [DataType(DataType.MultilineText)]
        public string? Bio { get; set; }

        public string? Role { get; set; }
        public DateTime MemberSince { get; set; }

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