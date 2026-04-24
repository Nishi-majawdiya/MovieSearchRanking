using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieRankingSystem.Models;
using MovieRankingSystem.Services;
using System.Diagnostics;

namespace MovieRankingSystem.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly RankingService _rankingService;

    public HomeController(RankingService rankingService)
    {
        _rankingService = rankingService;
    }

    [HttpGet]
    public IActionResult Index(string? query)
    {
        return RedirectToAction(nameof(Dashboard), new { query });
    }

    [HttpGet]
    public IActionResult Dashboard(string? query)
    {
        var viewModel = _rankingService.BuildSearchViewModel(query);
        return View("Index", viewModel);
    }

    [HttpGet]
    public IActionResult Compare(string? query)
    {
        var viewModel = _rankingService.BuildCompareViewModel(query);
        return View(viewModel);
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
