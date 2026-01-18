using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SMS.Models.Entities
{
    public class Course
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Course code is necessary.")]
        [StringLength(10, ErrorMessage = "Code cannot be more than 10 characters.")]
        [Display(Name = "Course Code")]
        public string CourseCode { get; set; } // e.g., CS-101

        [Required(ErrorMessage = "Course Tilte is necessary.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Title should be in between 3 to 100 characters.")]
        [Display(Name = "Course Title")]
        public string Title { get; set; }

        [Range(1, 4, ErrorMessage = "Credits should be in between 1 to 4 .")]
        [Display(Name = "Credit Hours")]
        public int Credits { get; set; }

        [Display(Name = "Description")]
        [DataType(DataType.MultilineText)]
        public string? Description { get; set; }

        // --- Relationships ---

        [Required(ErrorMessage = "Assigning Teacher is necessary.")]
        [Display(Name = "Assigned Teacher")]
        public int? TeacherId { get; set; } // Foreign Key

        [ForeignKey("TeacherId")]
        public virtual Teacher? Teacher { get; set; } 

        // Enrollments ko nullable (?) rakha hai validation fix ke liye
        public virtual ICollection<Enrollment>? Enrollments { get; set; }
    }
}