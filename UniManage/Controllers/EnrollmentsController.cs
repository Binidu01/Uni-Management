using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniManage.Data;
using UniManage.Models;

namespace UniManage.Controllers
{
    [Authorize(Roles = "Student")]
    public class EnrollmentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public EnrollmentsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Enrollments/Enroll
        public async Task<IActionResult> Enroll(int courseId)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                TempData["ErrorMessage"] = "User not found!";
                return RedirectToAction("Available", "Courses");
            }

            var course = await _context.Courses
                .Include(c => c.Prerequisite)
                .Include(c => c.Enrollments)
                .FirstOrDefaultAsync(c => c.CourseId == courseId);

            if (course == null)
            {
                TempData["ErrorMessage"] = "Course not found!";
                return RedirectToAction("Available", "Courses");
            }

            // Check if already enrolled
            var alreadyEnrolled = await _context.Enrollments
                .AnyAsync(e => e.CourseId == courseId && e.StudentId == userId);

            if (alreadyEnrolled)
            {
                TempData["ErrorMessage"] = "You are already enrolled in this course!";
                return RedirectToAction("Available", "Courses");
            }

            // Check capacity
            var currentEnrollmentCount = await _context.Enrollments.CountAsync(e => e.CourseId == courseId);
            if (currentEnrollmentCount >= course.Capacity)
            {
                TempData["ErrorMessage"] = "This course is already full!";
                return RedirectToAction("Available", "Courses");
            }

            // Check prerequisite with detailed message
            if (course.PrerequisiteId != null)
            {
                var prerequisiteCourse = await _context.Courses
                    .FirstOrDefaultAsync(c => c.CourseId == course.PrerequisiteId);

                var hasPrerequisite = await _context.Enrollments
                    .AnyAsync(e => e.StudentId == userId && e.CourseId == course.PrerequisiteId);

                if (!hasPrerequisite)
                {
                    var prerequisiteTitle = prerequisiteCourse?.Title ?? "the prerequisite course";
                    var prerequisiteCode = prerequisiteCourse?.CourseCode ?? string.Empty;

                    TempData["ErrorMessage"] = $"❌ Cannot enroll in '{course.Title}'.\n\n" +
                                               $"📚 Prerequisite Required: {prerequisiteTitle} ({prerequisiteCode})\n\n" +
                                               $"ℹ️ Please complete this course first before enrolling.";
                    return RedirectToAction("Available", "Courses");
                }
            }

            // Enroll the student
            var enrollment = new Enrollment
            {
                CourseId = courseId,
                StudentId = userId,
                EnrollmentDate = DateTime.Now
            };

            _context.Enrollments.Add(enrollment);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"✅ Successfully enrolled in {course.Title} ({course.CourseCode})!";
            return RedirectToAction("MyCourses");
        }

        // GET: Enrollments/MyCourses
        public async Task<IActionResult> MyCourses()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var enrollments = await _context.Enrollments
                .Include(e => e.Course)
                    .ThenInclude(c => c != null ? c.Lecturer : null)
                .Where(e => e.StudentId == userId)
                .OrderByDescending(e => e.EnrollmentDate)
                .ToListAsync();

            return View(enrollments);
        }

        // POST: Enrollments/Drop
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Drop(int enrollmentId)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                TempData["ErrorMessage"] = "User not found!";
                return RedirectToAction("MyCourses");
            }

            var enrollment = await _context.Enrollments
                .Include(e => e.Course)
                .FirstOrDefaultAsync(e => e.EnrollmentId == enrollmentId && e.StudentId == userId);

            if (enrollment == null)
            {
                TempData["ErrorMessage"] = "Enrollment not found!";
                return RedirectToAction("MyCourses");
            }

            var courseTitle = enrollment.Course?.Title ?? "the course";
            var courseCode = enrollment.Course?.CourseCode ?? string.Empty;

            _context.Enrollments.Remove(enrollment);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"✅ Successfully dropped {courseTitle} ({courseCode})!";
            return RedirectToAction("MyCourses");
        }
    }
}