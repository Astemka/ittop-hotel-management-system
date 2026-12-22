using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using IttopHotel.Web.Services;

namespace IttopHotel.Web.Controllers;

public sealed class HomeController : Controller
{
    private readonly ICatalogService _catalogService;

    public HomeController(ICatalogService catalogService)
    {
        _catalogService = catalogService ?? throw new ArgumentNullException(nameof(catalogService));
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = await _catalogService.GetCatalogAsync(onlyActive: true, type: null, cancellationToken).ConfigureAwait(false);
        return View(model);
    }

    [AllowAnonymous]
    public IActionResult About()
    {
        return View();
    }

    [AllowAnonymous]
    [ActionName("Error")]
    public IActionResult ErrorPage()
    {
        return View("Error");
    }

    [AllowAnonymous]
    [ActionName("NotFound")]
    public IActionResult NotFoundPage(int? code)
    {
        int statusCode = code ?? StatusCodes.Status404NotFound;
        Response.StatusCode = statusCode;
        ViewData["StatusCode"] = statusCode;
        return View("NotFound");
    }
}
