using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniManage.Data;
using UniManage.Models;

namespace UniManage.Controllers
{
    [Authorize(Roles = "Student")]
    public class StudentAssignmentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<StudentAssignmentsController> _logger;
        private readonly long _maxFileSize = 100 * 1024 * 1024; // 100MB

        public StudentAssignmentsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            ILogger<StudentAssignmentsController> logger)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
        }

        // GET: StudentAssignments/Index
        public async Task<IActionResult> Index()
        {
            try
            {
                var userId = _userManager.GetUserId(User);
                if (string.IsNullOrEmpty(userId))
                {
                    return RedirectToAction("Login", "Account");
                }

                // Get student's enrolled courses
                var enrolledCourses = await _context.Enrollments
                    .Where(e => e.StudentId == userId)
                    .Select(e => e.CourseId)
                    .ToListAsync();

                // Get assignments for those courses
                var assignments = await _context.Assignments
                    .Include(a => a.Course)
                    .Where(a => enrolledCourses.Contains(a.CourseId))
                    .OrderByDescending(a => a.Deadline)
                    .ToListAsync();

                // Get student's submissions
                var submissions = await _context.Submissions
                    .Where(s => s.StudentId == userId)
                    .ToDictionaryAsync(s => s.AssignmentId, s => s);

                ViewBag.Submissions = submissions;
                ViewBag.UserId = userId;

                return View(assignments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading assignments for student");
                TempData["ErrorMessage"] = "Error loading assignments";
                return RedirectToAction("Index", "Home");
            }
        }

        // GET: StudentAssignments/Submit/5
        public async Task<IActionResult> Submit(int id)
        {
            try
            {
                var assignment = await _context.Assignments
                    .Include(a => a.Course)
                    .FirstOrDefaultAsync(a => a.AssignmentId == id);

                if (assignment == null)
                {
                    return NotFound();
                }

                var userId = _userManager.GetUserId(User);

                // Check if student is enrolled in this course
                var isEnrolled = await _context.Enrollments
                    .AnyAsync(e => e.StudentId == userId && e.CourseId == assignment.CourseId);

                if (!isEnrolled)
                {
                    TempData["ErrorMessage"] = "You are not enrolled in this course";
                    return RedirectToAction("Index");
                }

                // Check if already submitted
                var existingSubmission = await _context.Submissions
                    .FirstOrDefaultAsync(s => s.AssignmentId == id && s.StudentId == userId);

                if (existingSubmission != null)
                {
                    return RedirectToAction("ViewSubmission", new { id = existingSubmission.SubmissionId });
                }

                ViewBag.Assignment = assignment;
                return View(new SubmissionViewModel
                {
                    AssignmentId = id,
                    AssignmentTitle = assignment.Title
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading submit form for assignment {AssignmentId}", id);
                TempData["ErrorMessage"] = "Error loading submission form";
                return RedirectToAction("Index");
            }
        }

        // POST: StudentAssignments/Submit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Submit(SubmissionViewModel model)
        {
            ModelState.Remove("AssignmentFile");

            if (!ModelState.IsValid)
            {
                var assignment = await _context.Assignments.FindAsync(model.AssignmentId);
                ViewBag.Assignment = assignment;
                return View(model);
            }

            try
            {
                var userId = _userManager.GetUserId(User);
                if (string.IsNullOrEmpty(userId))
                {
                    return RedirectToAction("Login", "Account");
                }

                // Check if already submitted
                var existing = await _context.Submissions
                    .FirstOrDefaultAsync(s => s.AssignmentId == model.AssignmentId && s.StudentId == userId);

                if (existing != null)
                {
                    TempData["ErrorMessage"] = "You have already submitted this assignment";
                    return RedirectToAction("Index");
                }

                var submission = new Submission
                {
                    AssignmentId = model.AssignmentId,
                    StudentId = userId,
                    Comments = model.Comments,
                    SubmissionDate = DateTime.Now
                };

                // Handle file upload
                if (model.AssignmentFile != null && model.AssignmentFile.Length > 0)
                {
                    if (model.AssignmentFile.Length > _maxFileSize)
                    {
                        ModelState.AddModelError("AssignmentFile", $"File size exceeds {_maxFileSize / 1024 / 1024}MB limit");
                        var assignment = await _context.Assignments.FindAsync(model.AssignmentId);
                        if (assignment != null)
                        {
                            ViewBag.Assignment = assignment;
                        }
                        return View(model);
                    }

                    var allowedExtensions = new[] { ".pdf", ".doc", ".docx", ".txt", ".zip", ".jpg", ".png" };
                    var fileExtension = Path.GetExtension(model.AssignmentFile.FileName).ToLowerInvariant();

                    if (!allowedExtensions.Contains(fileExtension))
                    {
                        ModelState.AddModelError("AssignmentFile", $"File type not allowed. Allowed: {string.Join(", ", allowedExtensions)}");
                        var assignment = await _context.Assignments.FindAsync(model.AssignmentId);
                        if (assignment != null)
                        {
                            ViewBag.Assignment = assignment;
                        }
                        return View(model);
                    }

                    using (var memoryStream = new MemoryStream())
                    {
                        await model.AssignmentFile.CopyToAsync(memoryStream);
                        submission.FileData = memoryStream.ToArray();
                        submission.FileName = model.AssignmentFile.FileName;
                        submission.ContentType = model.AssignmentFile.ContentType;
                    }
                }

                _context.Submissions.Add(submission);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Assignment submitted successfully!";
                return RedirectToAction("ViewSubmission", new { id = submission.SubmissionId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error submitting assignment {AssignmentId}", model.AssignmentId);
                ModelState.AddModelError("", $"Error submitting: {ex.Message}");
                var assignment = await _context.Assignments.FindAsync(model.AssignmentId);
                if (assignment != null)
                {
                    ViewBag.Assignment = assignment;
                }
                return View(model);
            }
        }

        // GET: StudentAssignments/ViewSubmission/5
        public async Task<IActionResult> ViewSubmission(int id)
        {
            try
            {
                var userId = _userManager.GetUserId(User);
                var submission = await _context.Submissions
                    .Include(s => s.Assignment)
                        .ThenInclude(a => a != null ? a.Course : null)
                    .FirstOrDefaultAsync(s => s.SubmissionId == id && s.StudentId == userId);

                if (submission == null)
                {
                    return NotFound();
                }

                return View(submission);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error viewing submission {SubmissionId}", id);
                TempData["ErrorMessage"] = "Error loading submission";
                return RedirectToAction("Index");
            }
        }

        // GET: StudentAssignments/DownloadFile/5
        public async Task<IActionResult> DownloadFile(int id)
        {
            try
            {
                var assignment = await _context.Assignments.FindAsync(id);
                if (assignment == null || assignment.FileData == null)
                {
                    TempData["ErrorMessage"] = "File not found";
                    return RedirectToAction("Index");
                }

                return File(assignment.FileData, assignment.ContentType ?? "application/octet-stream", assignment.FileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading file for assignment {AssignmentId}", id);
                TempData["ErrorMessage"] = "Error downloading file";
                return RedirectToAction("Index");
            }
        }

        // GET: StudentAssignments/DownloadSubmission/5
        public async Task<IActionResult> DownloadSubmission(int id)
        {
            try
            {
                var userId = _userManager.GetUserId(User);
                var submission = await _context.Submissions
                    .FirstOrDefaultAsync(s => s.SubmissionId == id && s.StudentId == userId);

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