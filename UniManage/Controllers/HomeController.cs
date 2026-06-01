using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using UniManage.Data;
using UniManage.Models;

namespace UniManage.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public HomeController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            // Get real data for unauthenticated users (stats)
            var totalStudents = await _userManager.GetUsersInRoleAsync("Student");
            var totalLecturers = await _userManager.GetUsersInRoleAsync("Lecturer");
            var totalCourses = await _context.Courses.CountAsync();
            var totalEnrollments = await _context.Enrollments.CountAsync();

            ViewBag.TotalStudents = totalStudents.Count;
            ViewBag.TotalLecturers = totalLecturers.Count;
            ViewBag.TotalCourses = totalCourses;
            ViewBag.TotalEnrollments = totalEnrollments;

            // If user is authenticated, get role-specific data
            if (User.Identity?.IsAuthenticated == true)
            {
                var userId = _userManager.GetUserId(User);

                if (!string.IsNullOrEmpty(userId))
                {
                    if (User.IsInRole("Student"))
                    {
                        // Student stats - Enrolled Courses
                        var enrolledCourses = await _context.Enrollments
                            .Where(e => e.StudentId == userId)
                            .Select(e => e.Course)
                            .ToListAsync();

                        ViewBag.EnrolledCoursesCount = enrolledCourses.Count;

                        // Student stats - Pending Assignments
                        var pendingAssignments = await _context.Assignments
                            .Where(a => a.Course != null && _context.Enrollments.Any(e => e.StudentId == userId && e.CourseId == a.CourseId))
                            .CountAsync();

                        ViewBag.PendingAssignments = pendingAssignments;

                        // Calculate GPA correctly (weighted by credits)
                        var gradedSubmissions = await _context.Submissions
                            .Where(s => s.StudentId == userId && s.PointsEarned.HasValue)
                            .Include(s => s.Assignment)
                                .ThenInclude(a => a != null ? a.Course : null)
                            .ToListAsync();

                        double totalGradePoints = 0;
                        double totalCredits = 0;

                        foreach (var submission in gradedSubmissions)
                        {
                            if (submission.Assignment != null && submission.Assignment.Course != null)
                            {
                                var percentage = (submission.PointsEarned!.Value * 100.0) / submission.Assignment.MaxPoints;
                                var gradePoint = GetGradePoint(percentage);
                                var credits = submission.Assignment.Course.Credits;

                                totalGradePoints += gradePoint * credits;
                                totalCredits += credits;
                            }
                        }

                        var gpa = totalCredits > 0 ? totalGradePoints / totalCredits : 0;
                        ViewBag.GPA = gpa.ToString("F2");
                    }
                    else if (User.IsInRole("Lecturer"))
                    {
                        // Lecturer stats - Teaching Courses
                        var teachingCourses = await _context.Courses
                            .Where(c => c.LecturerId == userId)
                            .ToListAsync();

                        ViewBag.TeachingCoursesCount = teachingCourses.Count;

                        // Lecturer stats - Pending Grading
                        var pendingGrading = await _context.Submissions
                            .Where(s => s.Assignment != null && s.Assignment.Course != null && s.Assignment.Course.LecturerId == userId && !s.PointsEarned.HasValue)
                            .CountAsync();

                        ViewBag.PendingGrading = pendingGrading;

                        // Lecturer stats - Unread Messages
                        var unreadMessages = await _context.Messages
                            .Where(m => m.ReceiverId == userId && !m.IsRead)
                            .CountAsync();

                        ViewBag.UnreadMessages = unreadMessages;
                    }
                    else if (User.IsInRole("Admin"))
                    {
                        // Admin stats - Total Users
                        ViewBag.TotalUsers = await _userManager.Users.CountAsync();

                        // Admin stats - Active Courses
                        ViewBag.ActiveCourses = await _context.Courses.CountAsync();

                        // Admin stats - Pending Approvals
                        var pendingCourseRequests = 0;
                        ViewBag.PendingApprovals = pendingCourseRequests;

                        // Admin stats - Platform Health
                        ViewBag.PlatformHealth = 99.9;
                    }
                }
            }

            return View();
        }

        // Helper method to convert percentage to grade point (UK University Standard)
        private double GetGradePoint(double percentage)
        {
            if (percentage >= 70) return 4.0;      // First Class (A)
            if (percentage >= 60) return 3.0;      // Upper Second (B)
            if (percentage >= 50) return 2.0;      // Lower Second (C)
            if (percentage >= 40) return 1.0;      // Third Class (D)
            return 0.0;                            // Fail (F)
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}