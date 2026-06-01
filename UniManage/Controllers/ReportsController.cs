using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniManage.Data;
using UniManage.Models;

namespace UniManage.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ReportsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<ReportsController> _logger;

        public ReportsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            ILogger<ReportsController> logger)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
        }

        // GET: Reports/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            try
            {
                var stats = await GetDashboardStats();
                return View(stats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading dashboard");
                TempData["ErrorMessage"] = "Error loading dashboard";
                return RedirectToAction("Index", "Home");
            }
        }

        // GET: Reports/CoursePopularity
        public async Task<IActionResult> CoursePopularity()
        {
            try
            {
                // First get all courses
                var courses = await _context.Courses
                    .Include(c => c.Lecturer)
                    .Include(c => c.Prerequisite)
                    .ToListAsync();

                // Then calculate enrollment counts in memory
                var result = courses.Select(c => new CoursePopularityReport
                {
                    CourseCode = c.CourseCode ?? string.Empty,
                    CourseTitle = c.Title ?? string.Empty,
                    EnrollmentCount = _context.Enrollments.Count(e => e.CourseId == c.CourseId),
                    Capacity = c.Capacity,
                    LecturerName = c.Lecturer != null ? (c.Lecturer.FullName ?? "Not Assigned") : "Not Assigned"
                })
                .OrderByDescending(c => c.EnrollmentCount)
                .ToList();

                return View(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading course popularity report");
                TempData["ErrorMessage"] = "Error loading report";
                return RedirectToAction("Dashboard");
            }
        }

        // GET: Reports/StudentPerformance
        public async Task<IActionResult> StudentPerformance(int? courseId, string? studentId)
        {
            try
            {
                ViewBag.Courses = await _context.Courses.ToListAsync();

                // Get all submissions with their data
                var submissions = await _context.Submissions
                    .Include(s => s.Assignment)
                        .ThenInclude(a => a != null ? a.Course : null)
                    .Include(s => s.Student)
                    .Where(s => s.PointsEarned.HasValue)
                    .ToListAsync();

                // Filter in memory
                var filtered = submissions.AsEnumerable();

                if (courseId.HasValue && courseId > 0)
                {
                    filtered = filtered.Where(s => s.Assignment != null && s.Assignment.CourseId == courseId);
                    ViewBag.SelectedCourse = courseId;
                }

                if (!string.IsNullOrEmpty(studentId))
                {
                    filtered = filtered.Where(s => s.StudentId == studentId);
                    ViewBag.SelectedStudent = studentId;
                }

                var reports = filtered.Select(s => new StudentPerformanceReport
                {
                    StudentId = s.StudentId ?? string.Empty,
                    StudentName = s.Student != null ? (s.Student.FullName ?? "Unknown") : "Unknown",
                    StudentEmail = s.Student != null ? (s.Student.Email ?? string.Empty) : string.Empty,
                    CourseCode = s.Assignment != null && s.Assignment.Course != null ? (s.Assignment.Course.CourseCode ?? string.Empty) : string.Empty,
                    CourseTitle = s.Assignment != null && s.Assignment.Course != null ? (s.Assignment.Course.Title ?? string.Empty) : string.Empty,
                    AssignmentTitle = s.Assignment != null ? (s.Assignment.Title ?? string.Empty) : string.Empty,
                    PointsEarned = s.PointsEarned ?? 0,
                    MaxPoints = s.Assignment != null ? s.Assignment.MaxPoints : 100,
                    SubmissionDate = s.SubmissionDate,
                    IsLate = s.IsLate
                })
                .OrderByDescending(r => r.Percentage)
                .ToList();

                foreach (var report in reports)
                {
                    report.Grade = report.Percentage switch
                    {
                        >= 70 => "A",
                        >= 60 => "B",
                        >= 50 => "C",
                        >= 40 => "D",
                        _ => "F"
                    };
                }

                return View(reports);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading student performance report");
                TempData["ErrorMessage"] = "Error loading report";
                return RedirectToAction("Dashboard");
            }
        }

        // GET: Reports/LecturerWorkload
        public async Task<IActionResult> LecturerWorkload()
        {
            try
            {
                var lecturers = await _userManager.GetUsersInRoleAsync("Lecturer");
                var workloads = new List<LecturerWorkloadReport>();

                foreach (var lecturer in lecturers)
                {
                    // Get courses for this lecturer
                    var courses = await _context.Courses
                        .Where(c => c.LecturerId == lecturer.Id)
                        .Include(c => c.Assignments)
                            .ThenInclude(a => a.Submissions)
                        .ToListAsync();

                    var courseWorkloads = new List<CourseWorkload>();
                    int totalStudents = 0;
                    int totalAssignments = 0;
                    int pendingGrading = 0;

                    foreach (var course in courses)
                    {
                        var studentCount = await _context.Enrollments.CountAsync(e => e.CourseId == course.CourseId);
                        var assignmentCount = course.Assignments?.Count ?? 0;

                        // Calculate pending submissions
                        var pending = 0;
                        if (course.Assignments != null)
                        {
                            foreach (var assignment in course.Assignments)
                            {
                                pending += await _context.Submissions.CountAsync(s => s.AssignmentId == assignment.AssignmentId && !s.PointsEarned.HasValue);
                            }
                        }

                        courseWorkloads.Add(new CourseWorkload
                        {
                            CourseCode = course.CourseCode ?? string.Empty,
                            CourseTitle = course.Title ?? string.Empty,
                            StudentCount = studentCount,
                            AssignmentCount = assignmentCount,
                            PendingSubmissions = pending
                        });

                        totalStudents += studentCount;
                        totalAssignments += assignmentCount;
                        pendingGrading += pending;
                    }

                    workloads.Add(new LecturerWorkloadReport
                    {
                        LecturerId = lecturer.Id ?? string.Empty,
                        LecturerName = lecturer.FullName ?? "Unknown",
                        CourseCount = courses.Count,
                        TotalStudents = totalStudents,
                        TotalAssignments = totalAssignments,
                        PendingGrading = pendingGrading,
                        Courses = courseWorkloads
                    });
                }

                return View(workloads.OrderByDescending(w => w.TotalStudents));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading lecturer workload report");
                TempData["ErrorMessage"] = "Error loading report";
                return RedirectToAction("Dashboard");
            }
        }

        private async Task<DashboardStats> GetDashboardStats()
        {
            var stats = new DashboardStats();

            var students = await _userManager.GetUsersInRoleAsync("Student");
            stats.TotalStudents = students.Count;

            var lecturers = await _userManager.GetUsersInRoleAsync("Lecturer");
            stats.TotalLecturers = lecturers.Count;

            stats.TotalCourses = await _context.Courses.CountAsync();
            stats.TotalAssignments = await _context.Assignments.CountAsync();
            stats.TotalSubmissions = await _context.Submissions.CountAsync();
            stats.PendingGrading = await _context.Submissions.CountAsync(s => !s.PointsEarned.HasValue);

            var gradedSubmissions = await _context.Submissions
                .Where(s => s.PointsEarned.HasValue)
                .Select(s => new { s.PointsEarned, MaxPoints = s.Assignment != null ? s.Assignment.MaxPoints : 100 })
                .ToListAsync();

            if (gradedSubmissions.Any())
            {
                stats.AverageGrade = gradedSubmissions.Average(s => (s.PointsEarned!.Value * 100.0) / s.MaxPoints);
            }

            if (stats.TotalAssignments > 0 && stats.TotalStudents > 0)
            {
                stats.SubmissionRate = (stats.TotalSubmissions * 100.0) /
                    (stats.TotalAssignments * stats.TotalStudents);
            }

            // Get enrollment trends
            var sixMonthsAgo = DateTime.Now.AddMonths(-5);
            var enrollmentsRaw = await _context.Enrollments
                .Where(e => e.EnrollmentDate >= sixMonthsAgo)
                .ToListAsync();

            var enrollments = enrollmentsRaw
                .GroupBy(e => new { e.EnrollmentDate.Year, e.EnrollmentDate.Month })
                .Select(g => new EnrollmentTrend
                {
                    Month = $"{g.Key.Year}-{g.Key.Month:D2}",
                    Enrollments = g.Count()
                })
                .OrderBy(t => t.Month)
                .ToList();

            stats.EnrollmentTrends = enrollments;

            // Top performing students
            var submissions = await _context.Submissions
                .Where(s => s.PointsEarned.HasValue)
                .Include(s => s.Student)
                .Include(s => s.Assignment)
                .ToListAsync();

            var topStudents = submissions
                .GroupBy(s => s.StudentId)
                .Select(g => new
                {
                    StudentId = g.Key,
                    AverageGrade = g.Average(s => (s.PointsEarned!.Value * 100.0) / (s.Assignment != null ? s.Assignment.MaxPoints : 100)),
                    SubmissionsCount = g.Count()
                })
                .OrderByDescending(s => s.AverageGrade)
                .Take(5)
                .ToList();

            foreach (var student in topStudents)
            {
                var user = await _userManager.FindByIdAsync(student.StudentId);
                stats.TopStudents.Add(new TopPerformingStudent
                {
                    StudentName = user?.FullName ?? "Unknown",
                    AverageGrade = student.AverageGrade,
                    SubmissionsCount = student.SubmissionsCount
                });
            }

            return stats;
        }
    }
}