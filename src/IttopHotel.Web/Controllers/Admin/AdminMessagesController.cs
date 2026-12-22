using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using IttopHotel.Data.Models;
using IttopHotel.Data.Repositories;
using IttopHotel.Web.ViewModels;

namespace IttopHotel.Web.Controllers.Admin;

[Authorize(Roles = "Admin")]
[Route("Admin/AdminMessages")]
public sealed class AdminMessagesController : Controller
{
    private readonly IMessageRepository _messageRepository;
    private readonly IUserRepository _userRepository;

    public AdminMessagesController(IMessageRepository messageRepository, IUserRepository userRepository)
    {
        _messageRepository = messageRepository ?? throw new ArgumentNullException(nameof(messageRepository));
        _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
    }

    [HttpGet]
    [Route("")]
    public async Task<IActionResult> Index(bool onlyUnread, CancellationToken cancellationToken)
    {
        IReadOnlyList<Message> messages = await _messageRepository.GetAllAsync(onlyUnread, cancellationToken).ConfigureAwait(false);
        IReadOnlyList<User> users = await _userRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        Dictionary<int, User> userById = users.ToDictionary(user => user.Id);

        var model = messages.Select(message =>
        {
            userById.TryGetValue(message.UserId, out User? user);
            return new AdminMessageViewModel
            {
                Id = message.Id,
                UserId = message.UserId,
                UserEmail = user?.Email ?? "—",
                UserFullName = user?.FullName ?? "—",
                Text = message.Text,
                IsRead = message.IsRead,
                CreatedAt = message.CreatedAt
            };
        }).ToList();

        ViewData["OnlyUnread"] = onlyUnread;
        return View(model);
    }

    [HttpPost]
    [Route("MarkAsRead/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAsRead(int id, bool onlyUnread, CancellationToken cancellationToken)
    {
        IReadOnlyList<Message> messages = await _messageRepository.GetAllAsync(onlyUnread: false, cancellationToken).ConfigureAwait(false);
        if (!messages.Any(message => message.Id == id))
        {
            return NotFound();
        }

        await _messageRepository.MarkAsReadAsync(id, cancellationToken).ConfigureAwait(false);
        TempData["Success"] = "Сообщение отмечено как прочитанное.";
        return RedirectToAction(nameof(Index), new { onlyUnread });
    }
}
