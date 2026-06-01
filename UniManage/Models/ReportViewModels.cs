using System.ComponentModel.DataAnnotations;

namespace UniManage.Models
{
    public class CoursePopularityReport
    {
        public string CourseCode { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public int EnrollmentCount { get; set; }
        public int Capacity { get; set; }
        public double PercentageFull => Capacity > 0 ? (EnrollmentCount * 100.0 / Capacity) : 0;
        public string LecturerName { get; set; } = string.Empty;
    }

    public class StudentPerformanceReport
    {
        public string StudentId { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string StudentEmail { get; set; } = string.Empty;
        public string CourseCode { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public string AssignmentTitle { get; set; } = string.Empty;
        public int PointsEarned { get; set; }
        public int MaxPoints { get; set; }
        public double Percentage => MaxPoints > 0 ? (PointsEarned * 100.0 / MaxPoints) : 0;
        public string Grade { get; set; } = string.Empty;
        public DateTime? SubmissionDate { get; set; }
        public bool IsLate { get; set; }
    }

    public class LecturerWorkloadReport
    {
        public string LecturerId { get; set; } = string.Empty;
        public string LecturerName { get; set; } = string.Empty;
        public int CourseCount { get; set; }
        public int TotalStudents { get; set; }
        public int TotalAssignments { get; set; }
        public int PendingGrading { get; set; }
        public List<CourseWorkload> Courses { get; set; } = new();
    }

    public class CourseWorkload
    {
        public string CourseCode { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public int StudentCount { get; set; }
        public int AssignmentCount { get; set; }
        public int PendingSubmissions { get; set; }
    }

    public class DashboardStats
    {
        public int TotalStudents { get; set; }
        public int TotalLecturers { get; set; }
        public int TotalCourses { get; set; }
        public int TotalAssignments { get; set; }
        public int TotalSubmissions { get; set; }
        public int PendingGrading { get; set; }
        public double AverageGrade { get; set; }
        public double SubmissionRate { get; set; }
        public List<EnrollmentTrend> EnrollmentTrends { get; set; } = new();
        public List<TopPerformingStudent> TopStudents { get; set; } = new();
    }

    public class EnrollmentTrend
    {
        public string Month { get; set; } = string.Empty;
        public int Enrollments { get; set; }
    }

    public class TopPerformingStudent
    {
        public string StudentName { get; set; } = string.Empty;
        public double AverageGrade { get; set; }
        public int SubmissionsCount { get; set; }
    }
}