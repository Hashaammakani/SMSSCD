namespace SMS.Models.Entities
{
    public class Teacher
    {
        public int Id { get; set; }

        

        public string? Department { get; set; }

        
        public string? Designation { get; set; }

        public string? UserId { get; set; }
        public virtual ApplicationUser? User { get; set; }

        public ICollection<Course> Courses { get; set; } = new List<Course>();
    }
}