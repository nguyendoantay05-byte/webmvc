using System.Text.RegularExpressions;
using CinemaMini.Mvc.Filters;
using CinemaMini.Mvc.Models;
using CinemaMini.Mvc.Services;
using CinemaMini.Mvc.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace CinemaMini.Mvc.Controllers;

[RequireAppRole(AppRole.Admin)]
public sealed class MoviesController(CinemaStore store, IWebHostEnvironment environment) : AppController
{
    [HttpGet]
    public IActionResult Index([FromQuery] MovieFilterViewModel filter)
    {
        var viewModel = store.GetMovies(filter);

        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        {
            return PartialView("_MovieTable", viewModel);
        }

        return View(viewModel);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new MovieFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MovieFormViewModel model)
    {
        ValidatePoster(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var posterPath = await SavePosterAsync(model.PosterFile);
        store.CreateMovie(model, posterPath, CurrentUser?.FullName ?? "Hệ thống");
        SetNotice("success", "Thêm phim thành công.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Edit(int id)
    {
        var movie = store.GetMovieById(id);
        if (movie is null)
        {
            SetNotice("danger", "Không tìm thấy phim cần chỉnh sửa.");
            return RedirectToAction(nameof(Index));
        }

        return View(new MovieFormViewModel
        {
            Title = movie.Title,
            Genre = movie.Genre,
            DurationMinutes = movie.DurationMinutes,
            DescriptionHtml = movie.DescriptionHtml,
            ExistingPosterPath = movie.PosterPath,
            IsActive = movie.IsActive,
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, MovieFormViewModel model)
    {
        ValidatePoster(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var posterPath = await SavePosterAsync(model.PosterFile);
        if (!store.UpdateMovie(id, model, posterPath, CurrentUser?.FullName ?? "Hệ thống"))
        {
            SetNotice("danger", "Không tìm thấy phim cần cập nhật.");
            return RedirectToAction(nameof(Index));
        }

        SetNotice("success", "Cập nhật phim thành công.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        if (!store.DeleteMovie(id, CurrentUser?.FullName ?? "Hệ thống"))
        {
            SetNotice("danger", "Không tìm thấy phim cần xóa.");
            return RedirectToAction(nameof(Index));
        }

        SetNotice("success", "Xóa phim thành công.");
        return RedirectToAction(nameof(Index));
    }

    private void ValidatePoster(MovieFormViewModel model)
    {
        if (model.PosterFile is null || model.PosterFile.Length == 0)
        {
            return;
        }

        var extension = Path.GetExtension(model.PosterFile.FileName).ToLowerInvariant();
        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };

        if (!allowedExtensions.Contains(extension))
        {
            ModelState.AddModelError(nameof(model.PosterFile), "Chỉ cho phép ảnh JPG, PNG hoặc WEBP.");
        }

        if (model.PosterFile.Length > 3 * 1024 * 1024)
        {
            ModelState.AddModelError(nameof(model.PosterFile), "Ảnh nền phim phải nhỏ hơn hoặc bằng 3MB.");
        }
    }

    private async Task<string?> SavePosterAsync(IFormFile? posterFile)
    {
        if (posterFile is null || posterFile.Length == 0)
        {
            return null;
        }

        var uploadsFolder = Path.Combine(environment.WebRootPath, "uploads", "posters");
        Directory.CreateDirectory(uploadsFolder);

        var extension = Path.GetExtension(posterFile.FileName).ToLowerInvariant();
        var safeName = Regex.Replace(Path.GetFileNameWithoutExtension(posterFile.FileName), "[^a-zA-Z0-9-_]", "-");
        var fileName = $"{safeName}-{Guid.NewGuid():N}{extension}";
        var filePath = Path.Combine(uploadsFolder, fileName);

        await using var stream = System.IO.File.Create(filePath);
        await posterFile.CopyToAsync(stream);

        return $"/uploads/posters/{fileName}";
    }
}
