using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using IttopHotel.Data.Models;
using IttopHotel.Data.Repositories;
using IttopHotel.Web.Services;
using IttopHotel.Web.ViewModels;

namespace IttopHotel.Web.Controllers;

[Authorize(Roles = "Customer")]
public sealed class MessagesController : Controller
{
    private readonly IMessageRepository _messageRepository;
    private readonly ICurrentUser _currentUser;

    public MessagesController(IMessageRepository messageRepository, ICurrentUser currentUser)
    {
        _messageRepository = messageRepository ?? throw new ArgumentNullException(nameof(messageRepository));
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new MessageCreateViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(16 * 1024)]
    public async Task<IActionResult> Create(MessageCreateViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        int? userId = _currentUser.UserId;
        if (userId is null)
        {
            return Forbid();
        }

        var message = new Message
        {
            UserId = userId.Value,
            Text = model.Text.Trim(),
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };

        await _messageRepository.CreateAsync(message, cancellationToken).ConfigureAwait(false);
        TempData["Success"] = "Сообщение отправлено. Мы свяжемся с вами.";
        return RedirectToAction("Index", "Home");
    }
}
