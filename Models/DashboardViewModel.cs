namespace SMS.Models.ViewModels
{
    public class DashboardViewModel
    {
        public int TotalStudents { get; set; }
        public int TotalTeachers { get; set; } // 👈 Ye line lazmi honi chahiye
        public int TotalCourses { get; set; }
        public int TotalEnrollments { get; set; }
        public List<SMS.Models.Entities.Student> RecentStudents { get; set; }
        public List<SMS.Models.Entities.Enrollment> RecentEnrollments { get; set; }
    }
}