using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using IttopHotel.Web.Services;

namespace IttopHotel.Web.Controllers;

public sealed class RoomsController : Controller
{
    private readonly ICatalogService _catalogService;

    public RoomsController(ICatalogService catalogService)
    {
        _catalogService = catalogService ?? throw new ArgumentNullException(nameof(catalogService));
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index(string? type, CancellationToken cancellationToken)
    {
        var model = await _catalogService.GetCatalogAsync(onlyActive: true, type: type, cancellationToken).ConfigureAwait(false);
        return View(model);
    }

    [AllowAnonymous]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        bool canBook = User.IsInRole("Customer");
        var model = await _catalogService.GetRoomDetailsAsync(id, onlyActive: true, canBook: canBook, cancellationToken).ConfigureAwait(false);
        if (model is null)
        {
            return NotFound();
        }

        return View(model);
    }
}
