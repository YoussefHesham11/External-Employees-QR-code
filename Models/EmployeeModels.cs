using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ElsewedyQRCodeApp.Models
{
    public class ExternalEmployee
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "First Name is obligatory.")]
        [MaxLength(50)]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;

        [MaxLength(50)]
        [Display(Name = "Middle Name (Optional)")]
        public string? MiddleName { get; set; }

        [Required(ErrorMessage = "Last Name is obligatory.")]
        [MaxLength(50)]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is obligatory.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Job Title is obligatory.")]
        [MaxLength(100)]
        [Display(Name = "Job Title")]
        public string JobTitle { get; set; } = string.Empty;

        [Required(ErrorMessage = "Work Country is obligatory.")]
        [Display(Name = "Work Country")]
        public string WorkCountry { get; set; } = string.Empty;

        [Required(ErrorMessage = "Company Address is obligatory.")]
        [Display(Name = "Company Address")]
        public string CompanyAddress { get; set; } = string.Empty;

        // 1-to-Many Navigation Properties
        public List<EmployeePhone> PhoneNumbers { get; set; } = new();
        public List<EmployeeContactLink> ContactLinks { get; set; } = new();
        // Add this line inside your ExternalEmployee class:
        public string? OwnerUsername { get; set; }
    }

    public class EmployeePhone
    {
        public int Id { get; set; }
        public int ExternalEmployeeId { get; set; }

        [Required(ErrorMessage = "Phone number is obligatory.")]
        [RegularExpression(@"^\+\d{1,3}\d{4,14}$", ErrorMessage = "Must start with country code (e.g., +20 for Egypt or +49 for Germany) followed by digits without spaces.")]
        [Display(Name = "Phone Number")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Display(Name = "Label")]
        public string Label { get; set; } = "Mobile"; // Mobile, WhatsApp, Personal
    }

    public class EmployeeContactLink
    {
        public int Id { get; set; }
        public int ExternalEmployeeId { get; set; }

        [Display(Name = "Platform / Type")]
        public string Platform { get; set; } = "LinkedIn"; // LinkedIn, Fax, Work Tel, Website, GitHub, X/Twitter

        [Required(ErrorMessage = "Contact value or URL is required if adding a link.")]
        [Display(Name = "URL or Number")]
        public string UrlOrValue { get; set; } = string.Empty;
    }
}