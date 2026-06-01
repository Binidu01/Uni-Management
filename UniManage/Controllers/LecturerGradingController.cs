using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniManage.Data;
using UniManage.Models;

namespace UniManage.Controllers
{
    [Authorize(Roles = "Lecturer,Admin")]
    public class LecturerGradingController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<LecturerGradingController> _logger;

        public LecturerGradingController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            ILogger<LecturerGradingController> logger)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
        }

        // GET: LecturerGrading/Index
        public async Task<IActionResult> Index()
        {
            try
            {
                var userId = _userManager.GetUserId(User);
                if (string.IsNullOrEmpty(userId))
                {
                    return RedirectToAction("Login", "Account");
                }

                // Get courses taught by this lecturer
                var courses = await _context.Courses
                    .Where(c => c.LecturerId == userId)
                    .Include(c => c.Assignments)
                        .ThenInclude(a => a.Submissions)
                    .ToListAsync();

                var assignmentsWithSubmissions = new List<object>();

                foreach (var course in courses)
                {
                    foreach (var assignment in course.Assignments)
                    {
                        var submissionCount = await _context.Submissions
                            .CountAsync(s => s.AssignmentId == assignment.AssignmentId);

                        var gradedCount = await _context.Submissions
                            .CountAsync(s => s.AssignmentId == assignment.AssignmentId && s.PointsEarned.HasValue);

                        assignmentsWithSubmissions.Add(new
                        {
                            AssignmentId = assignment.AssignmentId,
                            AssignmentTitle = assignment.Title,
                            CourseCode = course.CourseCode,
                            CourseTitle = course.Title,
                            Deadline = assignment.Deadline,
                            TotalSubmissions = submissionCount,
                            GradedCount = gradedCount,
                            PendingCount = submissionCount - gradedCount
                        });
                    }
                }

                ViewBag.Assignments = assignmentsWithSubmissions;
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading grading dashboard");
                TempData["ErrorMessage"] = "Error loading grading dashboard";
                return RedirectToAction("Index", "Courses");
            }
        }

        // GET: LecturerGrading/Submissions/5
        public async Task<IActionResult> Submissions(int assignmentId)
        {
            try
            {
                var assignment = await _context.Assignments
                    .Include(a => a.Course)
                    .FirstOrDefaultAsync(a => a.AssignmentId == assignmentId);

                if (assignment == null)
                {
                    return NotFound();
                }

                var submissions = await _context.Submissions
                    .Include(s => s.Student)
                    .Where(s => s.AssignmentId == assignmentId)
                    .OrderByDescending(s => s.SubmissionDate)
                    .ToListAsync();

                ViewBag.Assignment = assignment;
                return View(submissions);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading submissions for assignment {AssignmentId}", assignmentId);
                TempData["ErrorMessage"] = "Error loading submissions";
                return RedirectToAction("Index");
            }
        }

        // GET: LecturerGrading/Grade/5
        public async Task<IActionResult> Grade(int submissionId)
        {
            try
            {
                var submission = await _context.Submissions
                    .Include(s => s.Assignment)
                        .ThenInclude(a => a.Course)
                    .Include(s => s.Student)
                    .FirstOrDefaultAsync(s => s.SubmissionId == submissionId);

                if (submission == null)
                {
                    return NotFound();
                }

                var model = new GradingViewModel
                {
                    SubmissionId = submission.SubmissionId,
                    AssignmentId = submission.AssignmentId,
                    AssignmentTitle = submission.Assignment?.Title ?? "",
                    StudentName = submission.Student?.FullName ?? submission.Student?.Email ?? "Unknown",
                    StudentEmail = submission.Student?.Email ?? "",
                    SubmissionDate = submission.SubmissionDate,
                    IsLate = submission.IsLate,
                    FileName = submission.FileName,
                    FileData = submission.FileData,
                    Comments = submission.Comments,
                    PointsEarned = submission.PointsEarned ?? 0,
                    Feedback = submission.Feedback,
                    MaxPoints = submission.Assignment?.MaxPoints ?? 100
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading grade form for submission {SubmissionId}", submissionId);
                TempData["ErrorMessage"] = "Error loading grading form";
                return RedirectToAction("Index");
            }
        }

        // POST: LecturerGrading/Grade
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Grade(GradingViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var submission = await _context.Submissions
                    .Include(s => s.Assignment)
                    .FirstOrDefaultAsync(s => s.SubmissionId == model.SubmissionId);

                if (submission == null)
                {
                    return NotFound();
                }

                // Validate points don't exceed max points
                if (model.PointsEarned > submission.Assignment?.MaxPoints)
                {
                    ModelState.AddModelError("PointsEarned", $"Points cannot exceed {submission.Assignment?.MaxPoints}");
                    return View(model);
                }

                submission.PointsEarned = model.PointsEarned;
                submission.Feedback = model.Feedback;
                submission.GradedDate = DateTime.Now;

                _context.Update(submission);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Graded {submission.Student?.FullName ?? "Student"} successfully!";
                return RedirectToAction(nameof(Submissions), new { assignmentId = submission.AssignmentId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error grading submission {SubmissionId}", model.SubmissionId);
                ModelState.AddModelError("", $"Error grading submission: {ex.Message}");
                return View(model);
            }
        }

        // GET: LecturerGrading/DownloadSubmission/5
        public async Task<IActionResult> DownloadSubmission(int id)
        {
            try
            {
                var submission = await _context.Submissions
                    .FirstOrDefaultAsync(s => s.SubmissionId == id);

                if (submission == null || submission.FileData == null)
                {
                    TempData["ErrorMessage"] = "File not found";
                    return RedirectToAction("Index");
                }

                return File(submission.FileData, submission.ContentType ?? "application/octet-stream", submission.FileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading submission {SubmissionId}", id);
                TempData["ErrorMessage"] = "Error downloading file";
                return RedirectToAction("Index");
            }
        }
    }
}