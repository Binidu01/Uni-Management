using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniManage.Data;
using UniManage.Models;

namespace UniManage.Controllers
{
    public class CoursesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CoursesController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Courses/Available - Available for all (Students and Unauthenticated)
        [AllowAnonymous]
        public async Task<IActionResult> Available()
        {
            var courses = await _context.Courses
                .Include(c => c.Lecturer)
                .Include(c => c.Prerequisite)
                .Include(c => c.Enrollments)
                .ToListAsync();

            // If student is logged in, track which courses they're enrolled in
            if (User.Identity?.IsAuthenticated == true && User.IsInRole("Student"))
            {
                var userId = _userManager.GetUserId(User);
                if (!string.IsNullOrEmpty(userId))
                {
                    var enrolledCourseIds = await _context.Enrollments
                        .Where(e => e.StudentId == userId)
                        .Select(e => e.CourseId)
                        .ToListAsync();

                    ViewBag.EnrolledCourses = enrolledCourseIds;
                }
            }

            return View(courses);
        }

        // GET: Courses/MyCourses - For Students (enrolled courses)
        [Authorize(Roles = "Student")]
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
                .ToListAsync();
            return View(enrollments);
        }

        // GET: Courses/MyCoursesLecturer - For Lecturers (courses they teach)
        [Authorize(Roles = "Lecturer")]
        public async Task<IActionResult> MyCoursesLecturer()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var courses = await _context.Courses
                .Include(c => c.Enrollments)
                .Where(c => c.LecturerId == userId)
                .ToListAsync();
            return View(courses);
        }

        // GET: Courses/Index - Admin view for managing all courses
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Index()
        {
            var courses = await _context.Courses
                .Include(c => c.Lecturer)
                .Include(c => c.Prerequisite)
                .Include(c => c.Enrollments)
                .ToListAsync();
            return View(courses);
        }

        // GET: Courses/Details/5 - Anyone can view course details
        [AllowAnonymous]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var course = await _context.Courses
                .Include(c => c.Lecturer)
                .Include(c => c.Prerequisite)
                .Include(c => c.Enrollments)
                .FirstOrDefaultAsync(m => m.CourseId == id);

            if (course == null)
            {
                return NotFound();
            }

            // Get enrollment count
            ViewBag.EnrollmentCount = await _context.Enrollments.CountAsync(e => e.CourseId == id);

            // Check if current user is enrolled (if logged in)
            if (User.Identity?.IsAuthenticated == true && User.IsInRole("Student"))
            {
                var userId = _userManager.GetUserId(User);
                if (!string.IsNullOrEmpty(userId))
                {
                    var isEnrolled = await _context.Enrollments.AnyAsync(e => e.CourseId == id && e.StudentId == userId);
                    ViewBag.IsEnrolled = isEnrolled;
                }
            }

            return View(course);
        }

        // GET: Courses/Create
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            ViewBag.Lecturers = await _userManager.GetUsersInRoleAsync("Lecturer");
            ViewBag.Courses = await _context.Courses.ToListAsync();
            return View();
        }

        // POST: Courses/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(Course course)
        {
            if (ModelState.IsValid)
            {
                _context.Add(course);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Course created successfully!";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Lecturers = await _userManager.GetUsersInRoleAsync("Lecturer");
            ViewBag.Courses = await _context.Courses.ToListAsync();
            return View(course);
        }

        // GET: Courses/Edit/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var course = await _context.Courses.FindAsync(id);
            if (course == null)
            {
                return NotFound();
            }

            ViewBag.Lecturers = await _userManager.GetUsersInRoleAsync("Lecturer");
            ViewBag.Courses = await _context.Courses.Where(c => c.CourseId != id).ToListAsync();
            return View(course);
        }

        // POST: Courses/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, Course course)
        {
            if (id != course.CourseId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(course);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Course updated successfully!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CourseExists(course.CourseId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Lecturers = await _userManager.GetUsersInRoleAsync("Lecturer");
            ViewBag.Courses = await _context.Courses.Where(c => c.CourseId != id).ToListAsync();
            return View(course);
        }

        // GET: Courses/Delete/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var course = await _context.Courses
                .Include(c => c.Lecturer)
                .Include(c => c.Prerequisite)
                .FirstOrDefaultAsync(m => m.CourseId == id);

            if (course == null)
            {
                return NotFound();
            }

            // Check if course has enrollments
            var enrollmentCount = await _context.Enrollments.CountAsync(e => e.CourseId == id);
            ViewBag.EnrollmentCount = enrollmentCount;

            return View(course);
        }

        // POST: Courses/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var course = await _context.Courses.FindAsync(id);
            if (course != null)
            {
                // Check if course has enrollments
                var hasEnrollments = await _context.Enrollments.AnyAsync(e => e.CourseId == id);
                if (hasEnrollments)
                {
                    TempData["ErrorMessage"] = "Cannot delete course with existing enrollments!";
                    return RedirectToAction(nameof(Index));
                }

                _context.Courses.Remove(course);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Course deleted successfully!";
            }

            return RedirectToAction(nameof(Index));
        }

        private bool CourseExists(int id)
        {
            return _context.Courses.Any(e => e.CourseId == id);
        }
    }
}