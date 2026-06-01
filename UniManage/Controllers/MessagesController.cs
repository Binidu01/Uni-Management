using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniManage.Data;
using UniManage.Models;

namespace UniManage.Controllers
{
    [Authorize]
    public class MessagesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public MessagesController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Messages/Index
        public async Task<IActionResult> Index(string? conversationWith)
        {
            var currentUserId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(currentUserId))
            {
                return RedirectToAction("Login", "Account");
            }

            var currentUser = await _userManager.FindByIdAsync(currentUserId);

            // Get all conversations
            var sentMessages = await _context.Messages
                .Where(m => m.SenderId == currentUserId)
                .Select(m => m.ReceiverId)
                .Distinct()
                .ToListAsync();

            var receivedMessages = await _context.Messages
                .Where(m => m.ReceiverId == currentUserId)
                .Select(m => m.SenderId)
                .Distinct()
                .ToListAsync();

            var allConversationIds = sentMessages.Union(receivedMessages).Distinct().ToList();

            var conversations = new List<ConversationInfo>();

            foreach (var userId in allConversationIds)
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user != null)
                {
                    var lastMessage = await _context.Messages
                        .Where(m => (m.SenderId == currentUserId && m.ReceiverId == userId) ||
                                   (m.SenderId == userId && m.ReceiverId == currentUserId))
                        .OrderByDescending(m => m.SentDate)
                        .FirstOrDefaultAsync();

                    if (lastMessage != null)
                    {
                        // Get user role
                        var roles = await _userManager.GetRolesAsync(user);
                        var userRole = roles.FirstOrDefault() ?? "User";

                        conversations.Add(new ConversationInfo
                        {
                            User = user,
                            LastMessage = lastMessage,
                            UserRole = userRole
                        });
                    }
                }
            }

            conversations = conversations.OrderByDescending(c => c.LastMessage.SentDate).ToList();

            // Get unread count
            ViewBag.UnreadCount = await _context.Messages
                .CountAsync(m => m.ReceiverId == currentUserId && !m.IsRead);

            // Get conversation messages if a user is selected
            List<Message> messages = new List<Message>();
            ApplicationUser? selectedUser = null;
            string? selectedUserRole = null;

            if (!string.IsNullOrEmpty(conversationWith))
            {
                selectedUser = await _userManager.FindByIdAsync(conversationWith);
                if (selectedUser != null)
                {
                    var roles = await _userManager.GetRolesAsync(selectedUser);
                    selectedUserRole = roles.FirstOrDefault() ?? "User";

                    messages = await _context.Messages
                        .Include(m => m.Sender)
                        .Include(m => m.Receiver)
                        .Where(m => (m.SenderId == currentUserId && m.ReceiverId == conversationWith) ||
                                   (m.SenderId == conversationWith && m.ReceiverId == currentUserId))
                        .OrderBy(m => m.SentDate)
                        .ToListAsync();

                    // Mark messages as read
                    var unreadMessages = messages.Where(m => m.ReceiverId == currentUserId && !m.IsRead);
                    foreach (var msg in unreadMessages)
                    {
                        msg.IsRead = true;
                        msg.ReadDate = DateTime.Now;
                    }
                    await _context.SaveChangesAsync();
                }
            }

            // Get all users for new chat (excluding current user)
            var allUsers = await _userManager.Users
                .Where(u => u.Id != currentUserId)
                .ToListAsync();

            // For each user, get their role
            var usersWithRoles = new List<UserRoleInfo>();
            foreach (var user in allUsers)
            {
                var roles = await _userManager.GetRolesAsync(user);
                usersWithRoles.Add(new UserRoleInfo
                {
                    User = user,
                    Role = roles.FirstOrDefault() ?? "User"
                });
            }

            ViewBag.CurrentUserId = currentUserId;
            ViewBag.CurrentUserName = currentUser?.FullName ?? currentUser?.Email;
            ViewBag.SelectedUser = selectedUser;
            ViewBag.SelectedUserRole = selectedUserRole;
            ViewBag.Conversations = conversations;
            ViewBag.Courses = await _context.Courses.ToListAsync();
            ViewBag.AllUsers = usersWithRoles;

            return View(messages);
        }

        // POST: Messages/Send
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(string receiverId, string subject, string body, int? courseId)
        {
            var currentUserId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(currentUserId))
            {
                return Json(new { success = false, message = "User not logged in" });
            }

            if (string.IsNullOrEmpty(receiverId) || string.IsNullOrEmpty(body))
            {
                return Json(new { success = false, message = "Receiver and message are required" });
            }

            var message = new Message
            {
                SenderId = currentUserId,
                ReceiverId = receiverId,
                Subject = string.IsNullOrEmpty(subject) ? "No Subject" : subject,
                Body = body,
                SentDate = DateTime.Now,
                IsRead = false,
                CourseId = courseId
            };

            _context.Messages.Add(message);
            await _context.SaveChangesAsync();

            return Json(new { success = true, messageId = message.MessageId });
        }

        // POST: Messages/Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var currentUserId = _userManager.GetUserId(User);
            var message = await _context.Messages.FindAsync(id);

            if (message != null && (message.SenderId == currentUserId || message.ReceiverId == currentUserId))
            {
                _context.Messages.Remove(message);
                await _context.SaveChangesAsync();
                return Json(new { success = true });
            }

            return Json(new { success = false, message = "Message not found" });
        }

        // GET: Messages/GetUnreadCount
        public async Task<IActionResult> GetUnreadCount()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
            {
                return Json(0);
            }

            var unreadCount = await _context.Messages
                .CountAsync(m => m.ReceiverId == userId && !m.IsRead);

            return Json(unreadCount);
        }
    }

    public class ConversationInfo
    {
        public ApplicationUser User { get; set; } = null!;
        public Message LastMessage { get; set; } = null!;
        public string UserRole { get; set; } = string.Empty;
    }

    public class UserRoleInfo
    {
        public ApplicationUser User { get; set; } = null!;
        public string Role { get; set; } = string.Empty;
    }
}