using CinemaMini.Mvc.Services;
using CinemaMini.Mvc.ViewModels;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;

var tempRoot = Path.Combine(
    AppContext.BaseDirectory,
    "SmokeTestData",
    DateTime.UtcNow.ToString("yyyyMMddHHmmss"));

Directory.CreateDirectory(tempRoot);
Directory.CreateDirectory(Path.Combine(tempRoot, "wwwroot"));

var environment = new TestWebHostEnvironment(tempRoot);
var store = new CinemaStore(environment);

var checks = new List<(string Name, bool Passed)>
{
    ("Admin có thể đăng nhập bằng tài khoản seed", store.Authenticate("admin", "admin123") is not null),
    ("Sai mật khẩu sẽ bị từ chối", store.Authenticate("admin", "sai-mat-khau") is null),
};

var initialMovies = store.GetMovies(new MovieFilterViewModel());
checks.Add(("Có dữ liệu seed cho danh sách phim", initialMovies.TotalCount >= 3));

var createdMovie = store.CreateMovie(new MovieFormViewModel
{
    Title = "Smoke Test Movie",
    Genre = "Khoa học viễn tưởng",
    DurationMinutes = 110,
    DescriptionHtml = "<p>Phim dùng để kiểm thử create/update/delete.</p>",
    IsActive = true,
}, posterPath: "/uploads/posters/smoke-test.jpg");

checks.Add(("Tạo phim mới thành công", createdMovie.Id > 0));
checks.Add(("Tìm phim theo id vừa tạo", store.GetMovieById(createdMovie.Id)?.Title == "Smoke Test Movie"));

var updateResult = store.UpdateMovie(createdMovie.Id, new MovieFormViewModel
{
    Title = "Smoke Test Movie Updated",
    Genre = "Phiêu lưu",
    DurationMinutes = 118,
    DescriptionHtml = "<p>Đã cập nhật bằng smoke test.</p>",
    ExistingPosterPath = createdMovie.PosterPath,
    IsActive = false,
}, posterPath: null);

checks.Add(("Cập nhật phim thành công", updateResult));

var filteredMovies = store.GetMovies(new MovieFilterViewModel
{
    Search = "Updated",
    Status = "inactive",
    Page = 1,
    PageSize = 6,
});

checks.Add(("Filtering hoạt động với search + status", filteredMovies.Movies.Any(movie => movie.Id == createdMovie.Id)));

var apiResult = store.GetMoviesForApi(new MovieFilterViewModel
{
    Search = "Updated",
    Page = 1,
    PageSize = 20,
});

checks.Add(("REST backing service trả dữ liệu cho API", apiResult.Any(movie => movie.Id == createdMovie.Id)));
checks.Add(("Xóa phim thành công", store.DeleteMovie(createdMovie.Id)));
checks.Add(("Phim bị xóa không còn tồn tại", store.GetMovieById(createdMovie.Id) is null));

var failedChecks = checks.Where(check => !check.Passed).ToList();

foreach (var check in checks)
{
    Console.WriteLine($"{(check.Passed ? "[PASS]" : "[FAIL]")} {check.Name}");
}

if (failedChecks.Count > 0)
{
    Console.Error.WriteLine();
    Console.Error.WriteLine($"Smoke test thất bại: {failedChecks.Count} kiểm tra chưa đạt.");
    Environment.Exit(1);
}

Console.WriteLine();
Console.WriteLine($"Tất cả {checks.Count} smoke test đã chạy thành công.");

internal sealed class TestWebHostEnvironment(string rootPath) : IWebHostEnvironment
{
    public string ApplicationName { get; set; } = "CinemaMini.Mvc.SmokeTests";
    public IFileProvider WebRootFileProvider { get; set; } = new PhysicalFileProvider(Path.Combine(rootPath, "wwwroot"));
    public string WebRootPath { get; set; } = Path.Combine(rootPath, "wwwroot");
    public string EnvironmentName { get; set; } = "Development";
    public string ContentRootPath { get; set; } = rootPath;
    public IFileProvider ContentRootFileProvider { get; set; } = new PhysicalFileProvider(rootPath);
}
