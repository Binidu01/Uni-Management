using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniManage.Data;
using UniManage.Models;

namespace UniManage.Controllers
{
    public class AssignmentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AssignmentsController> _logger;
        private readonly long _maxFileSize = 100 * 1024 * 1024; // 100MB

        public AssignmentsController(ApplicationDbContext context, ILogger<AssignmentsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // --- INDEX ---
        public async Task<IActionResult> Index(int courseId)
        {
            try
            {
                var course = await _context.Courses
                    .Include(c => c.Assignments)
                    .FirstOrDefaultAsync(c => c.CourseId == courseId);

                if (course == null) return NotFound();

                ViewBag.Course = course;
                return View(course.Assignments.OrderByDescending(a => a.Deadline).ToList());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading assignments for course {CourseId}", courseId);
                TempData["ErrorMessage"] = "Error loading assignments";
                return RedirectToAction("Index", "Courses");
            }
        }

        // --- CREATE (GET) ---
        [HttpGet]
        public async Task<IActionResult> Create(int courseId)
        {
            try
            {
                var course = await _context.Courses.FindAsync(courseId);
                if (course == null) return NotFound();

                ViewBag.Course = course;
                return View(new Assignment
                {
                    CourseId = courseId,
                    Deadline = DateTime.Today.AddDays(7).Date.AddHours(23).AddMinutes(59)
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading create form for course {CourseId}", courseId);
                return RedirectToAction("Index", "Courses");
            }
        }

        // --- CREATE (POST) ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Assignment assignment)
        {
            // Remove navigation property and file from validation
            ModelState.Remove("Course");
            ModelState.Remove("AssignmentFile");

            _logger.LogInformation("Create assignment attempt - CourseId: {CourseId}, Title: {Title}, File: {FileName}",
                assignment.CourseId, assignment.Title, assignment.AssignmentFile?.FileName);

            if (!ModelState.IsValid)
            {
                // Log validation errors
                foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
                {
                    _logger.LogWarning("Validation error: {Error}", error.ErrorMessage);
                }

                ViewBag.Course = await _context.Courses.FindAsync(assignment.CourseId);
                return View(assignment);
            }

            try
            {
                // Handle file upload
                if (assignment.AssignmentFile != null && assignment.AssignmentFile.Length > 0)
                {
                    // Validate file size
                    if (assignment.AssignmentFile.Length > _maxFileSize)
                    {
                        ModelState.AddModelError("AssignmentFile", $"File size exceeds {_maxFileSize / 1024 / 1024}MB limit");
                        ViewBag.Course = await _context.Courses.FindAsync(assignment.CourseId);
                        return View(assignment);
                    }

                    // Validate file extension
                    var allowedExtensions = new[] { ".pdf", ".doc", ".docx", ".txt", ".zip", ".rar", ".jpg", ".png", ".xlsx", ".pptx" };
                    var fileExtension = Path.GetExtension(assignment.AssignmentFile.FileName).ToLowerInvariant();

                    if (string.IsNullOrEmpty(fileExtension) || !allowedExtensions.Contains(fileExtension))
                    {
                        ModelState.AddModelError("AssignmentFile", $"File type not allowed. Allowed: {string.Join(", ", allowedExtensions)}");
                        ViewBag.Course = await _context.Courses.FindAsync(assignment.CourseId);
                        return View(assignment);
                    }

                    // Read file into byte array
                    using (var memoryStream = new MemoryStream())
                    {
                        await assignment.AssignmentFile.CopyToAsync(memoryStream);
                        assignment.FileData = memoryStream.ToArray();
                        assignment.FileName = assignment.AssignmentFile.FileName;
                        assignment.ContentType = assignment.AssignmentFile.ContentType;
                    }

                    _logger.LogInformation("File uploaded: {FileName}, Size: {Size} bytes",
                        assignment.FileName, assignment.FileData?.Length);
                }
                else
                {
                    // If file is required, add error
                    ModelState.AddModelError("AssignmentFile", "Please select a file to upload");
                    ViewBag.Course = await _context.Courses.FindAsync(assignment.CourseId);
                    return View(assignment);
                }

                // Save to database
                _context.Assignments.Add(assignment);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Assignment created successfully - ID: {AssignmentId}", assignment.AssignmentId);
                TempData["SuccessMessage"] = $"Assignment '{assignment.Title}' created successfully!";

                return RedirectToAction(nameof(Index), new { courseId = assignment.CourseId });
            }
            catch (DbUpdateException dbEx)
            {
                _logger.LogError(dbEx, "Database error creating assignment");
                ModelState.AddModelError("", $"Database error: {dbEx.InnerException?.Message ?? dbEx.Message}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error creating assignment");
                ModelState.AddModelError("", $"An error occurred: {ex.Message}");
            }

            ViewBag.Course = await _context.Courses.FindAsync(assignment.CourseId);
            return View(assignment);
        }

        // --- EDIT (GET) ---
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var assignment = await _context.Assignments
                    .Include(a => a.Course)
                    .FirstOrDefaultAsync(a => a.AssignmentId == id);

                if (assignment == null) return NotFound();

                return View(assignment);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading edit form for assignment {AssignmentId}", id);
                return RedirectToAction("Index", "Courses");
            }
        }

        // --- EDIT (POST) ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Assignment assignment)
        {
            if (id != assignment.AssignmentId)
            {
                _logger.LogWarning("Assignment ID mismatch - URL: {UrlId}, Model: {ModelId}", id, assignment.AssignmentId);
                return NotFound();
            }

            // Remove from validation
            ModelState.Remove("Course");
            ModelState.Remove("AssignmentFile");

            if (!ModelState.IsValid)
            {
                return View(assignment);
            }

            try
            {
                // Get existing assignment without tracking
                var existing = await _context.Assignments.AsNoTracking()
                    .FirstOrDefaultAsync(a => a.AssignmentId == id);

                if (existing == null)
                {
                    _logger.LogWarning("Assignment not found for edit - ID: {AssignmentId}", id);
                    return NotFound();
                }

                // Handle file upload
                if (assignment.AssignmentFile != null && assignment.AssignmentFile.Length > 0)
                {
                    // Validate file size
                    if (assignment.AssignmentFile.Length > _maxFileSize)
                    {
                        ModelState.AddModelError("AssignmentFile", $"File size exceeds {_maxFileSize / 1024 / 1024}MB limit");
                        return View(assignment);
                    }

                    // Read new file
                    using (var memoryStream = new MemoryStream())
                    {
                        await assignment.AssignmentFile.CopyToAsync(memoryStream);
                        assignment.FileData = memoryStream.ToArray();
                        assignment.FileName = assignment.AssignmentFile.FileName;
                        assignment.ContentType = assignment.AssignmentFile.ContentType;
                    }

                    _logger.LogInformation("New file uploaded for assignment {AssignmentId}: {FileName}, Size: {Size}",
                        id, assignment.FileName, assignment.FileData?.Length);
                }
                else
                {
                    // Keep existing file
                    assignment.FileData = existing.FileData;
                    assignment.FileName = existing.FileName;
                    assignment.ContentType = existing.ContentType;

                    _logger.LogInformation("Keeping existing file for assignment {AssignmentId}", id);
                }

                // Update in database
                _context.Update(assignment);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Assignment {AssignmentId} updated successfully", id);
                TempData["SuccessMessage"] = $"Assignment '{assignment.Title}' updated successfully!";

                return RedirectToAction(nameof(Index), new { courseId = assignment.CourseId });
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!AssignmentExists(id))
                {
                    return NotFound();
                }
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating assignment {AssignmentId}", id);
                ModelState.AddModelError("", $"Update failed: {ex.Message}");
                return View(assignment);
            }
        }

        // --- DELETE (GET) ---
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var assignment = await _context.Assignments
                    .Include(a => a.Course)
                    .FirstOrDefaultAsync(m => m.AssignmentId == id);

                if (assignment == null) return NotFound();

                return View(assignment);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading delete form for assignment {AssignmentId}", id);
                return RedirectToAction("Index", "Courses");
            }
        }

        // --- DELETE (POST) ---
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                var assignment = await _context.Assignments.FindAsync(id);
                if (assignment != null)
                {
                    int courseId = assignment.CourseId;
                    _context.Assignments.Remove(assignment);
                    await _context.SaveChangesAsync();

                    _logger.LogInformation("Assignment {AssignmentId} deleted", id);
                    TempData["SuccessMessage"] = "Assignment deleted successfully.";

                    return RedirectToAction(nameof(Index), new { courseId = courseId });
                }

                return RedirectToAction("Index", "Courses");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting assignment {AssignmentId}", id);
                TempData["ErrorMessage"] = "Error deleting assignment";
                return RedirectToAction("Index", "Courses");
            }
        }

        // --- DOWNLOAD ACTION ---
        public async Task<IActionResult> DownloadFile(int id)
        {
            try
            {
                var assignment = await _context.Assignments.FindAsync(id);
                if (assignment == null || assignment.FileData == null)
                {
                    _logger.LogWarning("Download attempted for assignment {AssignmentId} with no file", id);
                    TempData["ErrorMessage"] = "File not found";
                    return RedirectToAction("Index", "Courses");
                }

                var fileName = assignment.FileName ?? $"Assignment_{id}";
                var contentType = assignment.ContentType ?? "application/octet-stream";

                _logger.LogInformation("Downloading file for assignment {AssignmentId}: {FileName}, Size: {Size}",
                    id, fileName, assignment.FileData.Length);

                return File(assignment.FileData, contentType, fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading file for assignment {AssignmentId}", id);
                TempData["ErrorMessage"] = "Error downloading file";
                return RedirectToAction("Index", "Courses");
            }
        }

        private bool AssignmentExists(int id)
        {
            return _context.Assignments.Any(e => e.AssignmentId == id);
        }
    }
}