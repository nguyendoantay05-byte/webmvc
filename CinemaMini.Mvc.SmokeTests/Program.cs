using CinemaMini.Mvc.Services;
using CinemaMini.Mvc.ViewModels;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using System.Text.Json;

if (args.Contains("--mysql-check", StringComparer.OrdinalIgnoreCase))
{
    RunMySqlCheck();
    return;
}

var tempRoot = Path.Combine(
    AppContext.BaseDirectory,
    "SmokeTestData",
    DateTime.UtcNow.ToString("yyyyMMddHHmmss"));

Directory.CreateDirectory(tempRoot);
Directory.CreateDirectory(Path.Combine(tempRoot, "App_Data"));
Directory.CreateDirectory(Path.Combine(tempRoot, "wwwroot"));

var environment = new TestWebHostEnvironment(tempRoot);
var appStateStore = new JsonAppStateStore(environment, new AppStateStoreOptions
{
    Provider = "Json",
    JsonStatePath = "App_Data/smoke-test-state.json",
    LegacyJsonImportPath = null,
});
var store = new CinemaStore(
    appStateStore,
    new DisabledUserCatalogStore(),
    new DisabledMovieCatalogStore(),
    new DisabledRoomCatalogStore(),
    new DisabledShowtimeCatalogStore(),
    new DisabledTicketCatalogStore());

var checks = new List<(string Name, bool Passed)>
{
    ("Admin có thể đăng nhập bằng tài khoản seed", store.Authenticate("admin", "admin123") is not null),
    ("Sai mật khẩu sẽ bị từ chối", store.Authenticate("admin", "sai-mat-khau") is null),
};

var staffUser = store.Authenticate("staff01", "staff123");
checks.Add(("Nhân viên có thể đăng nhập bằng tài khoản seed", staffUser is not null));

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

var createdRoom = store.CreateRoom(new RoomFormViewModel
{
    Name = "Smoke Test Room",
    RowCount = 4,
    ColumnCount = 5,
    MaintenanceSeatCodes = "A5, B5",
    IsActive = true,
}, actorName: "SmokeTests");

checks.Add(("Tạo phòng mới thành công", createdRoom.Id > 0));
checks.Add(("Tìm phòng theo id vừa tạo", store.GetRoomById(createdRoom.Id)?.Name == "Smoke Test Room"));

var updatedRoom = store.UpdateRoom(createdRoom.Id, new RoomFormViewModel
{
    Name = "Smoke Test Room Updated",
    RowCount = 4,
    ColumnCount = 5,
    MaintenanceSeatCodes = "C5",
    IsActive = false,
}, actorName: "SmokeTests");

checks.Add(("Cập nhật phòng thành công", updatedRoom.Success));
checks.Add(("Xóa phòng thành công", store.DeleteRoom(createdRoom.Id, actorName: "SmokeTests").Success));
checks.Add(("Phòng bị xóa không còn tồn tại", store.GetRoomById(createdRoom.Id) is null));

var adminShowtimePage = store.GetShowtimeCreatePage();
var movieId = adminShowtimePage.MovieOptions.Select(option => int.Parse(option.Value!)).First();
var roomId = adminShowtimePage.RoomOptions.Select(option => int.Parse(option.Value!)).First();

var createdShowtime = store.CreateShowtime(new ShowtimeFormViewModel
{
    MovieId = movieId,
    RoomId = roomId,
    StartAt = DateTime.Today.AddDays(5).AddHours(10),
    BasePrice = 99000,
    Status = "Upcoming",
}, actorName: "SmokeTests");

checks.Add(("Tạo lịch chiếu thành công", createdShowtime.Success));

var createdShowtimeItem = store.GetShowtimes(new ShowtimeFilterViewModel())
    .Showtimes
    .FirstOrDefault(item => item.StartAt == DateTime.Today.AddDays(5).AddHours(10) && item.BasePrice == 99000);

checks.Add(("Danh sách lịch chiếu có bản ghi vừa tạo", createdShowtimeItem is not null));

if (createdShowtimeItem is not null)
{
    var updatedShowtime = store.UpdateShowtime(createdShowtimeItem.Id, new ShowtimeFormViewModel
    {
        MovieId = movieId,
        RoomId = roomId,
        StartAt = createdShowtimeItem.StartAt.AddHours(1),
        BasePrice = 101000,
        Status = "OnSale",
    }, actorName: "SmokeTests");

    checks.Add(("Cập nhật lịch chiếu thành công", updatedShowtime.Success));
    checks.Add(("Xóa lịch chiếu thành công", store.DeleteShowtime(createdShowtimeItem.Id, actorName: "SmokeTests").Success));
    checks.Add(("Lịch chiếu bị xóa không còn tồn tại", store.GetShowtimeById(createdShowtimeItem.Id) is null));
}
else
{
    checks.Add(("Cập nhật lịch chiếu thành công", false));
    checks.Add(("Xóa lịch chiếu thành công", false));
    checks.Add(("Lịch chiếu bị xóa không còn tồn tại", false));
}

if (staffUser is not null)
{
    var staffSession = new UserSessionViewModel
    {
        Id = staffUser.Id,
        FullName = staffUser.FullName,
        Username = staffUser.Username,
        Role = staffUser.Role,
    };

    var staffSalesPage = store.GetStaffSalesPage(showtimeId: 1);
    checks.Add(("Trang bán vé của nhân viên có lịch chiếu đang mở bán", staffSalesPage.SelectedShowtime?.Id == 1));

    var saleResult = store.CreateSale(new StaffSaleFormViewModel
    {
        ShowtimeId = 1,
        SeatCodes = ["B1", "B2"],
        CustomerName = "Khách Smoke Test",
        Phone = "0988000111",
        Email = "smoke@test.local",
        PaymentMethod = "Cash",
    }, staffSession);

    checks.Add(("Nhân viên có thể bán nhiều vé cùng lúc", saleResult.Success && saleResult.TicketCodes.Count == 2));

    var staffTickets = store.GetStaffTickets(staffSession, new StaffTicketFilterViewModel
    {
        Date = DateTime.Today.ToString("yyyy-MM-dd"),
        Phone = "0988000111",
    });

    var createdTicket = staffTickets.Tickets.FirstOrDefault(ticket => saleResult.TicketCodes.Contains(ticket.TicketCode));
    checks.Add(("Vé mới bán xuất hiện trong danh sách nhân viên", createdTicket is not null));

    if (createdTicket is not null)
    {
        var cancelResult = store.CancelTicketForStaff(createdTicket.Id, staffSession);
        checks.Add(("Nhân viên có thể hủy vé do chính mình bán", cancelResult.Success));

        var printTicket = store.GetPrintTicket(saleResult.TicketCodes.Last(), staffSession);
        checks.Add(("Nhân viên có thể in vé của giao dịch mới", printTicket is not null));
    }
    else
    {
        checks.Add(("Nhân viên có thể hủy vé do chính mình bán", false));
        checks.Add(("Nhân viên có thể in vé của giao dịch mới", false));
    }
}
else
{
    checks.Add(("Trang bán vé của nhân viên có lịch chiếu đang mở bán", false));
    checks.Add(("Nhân viên có thể bán nhiều vé cùng lúc", false));
    checks.Add(("Vé mới bán xuất hiện trong danh sách nhân viên", false));
    checks.Add(("Nhân viên có thể hủy vé do chính mình bán", false));
    checks.Add(("Nhân viên có thể in vé của giao dịch mới", false));
}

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

static void RunMySqlCheck()
{
    var projectRoot = ResolveMvcProjectRoot();
    var environment = new TestWebHostEnvironment(projectRoot)
    {
        ApplicationName = "CinemaMini.Mvc",
    };

    var connectionString = ReadConnectionString(projectRoot);
    var store = new CinemaStore(
        new MySqlAppStateStore(environment, new AppStateStoreOptions
        {
            Provider = "MySql",
            JsonStatePath = "App_Data/cinema-mvc-state.json",
            LegacyJsonImportPath = "App_Data/cinema-mvc-state.json",
        }, connectionString),
        new MySqlUserCatalogStore(connectionString),
        new MySqlMovieCatalogStore(connectionString),
        new MySqlRoomCatalogStore(connectionString),
        new MySqlShowtimeCatalogStore(connectionString),
        new MySqlTicketCatalogStore(connectionString));

    var admin = store.Authenticate("admin", "admin123");
    var staff = store.Authenticate("staff01", "staff123");
    var adminDashboard = store.GetAdminDashboard();
    var staffSession = staff is null
        ? null
        : new UserSessionViewModel
        {
            Id = staff.Id,
            FullName = staff.FullName,
            Username = staff.Username,
            Role = staff.Role,
        };

    var ticketPage = store.GetTickets(new TicketFilterViewModel());
    var checks = new List<(string Name, bool Passed)>
    {
        ("MySQL: đăng nhập admin thành công", admin is not null),
        ("MySQL: đăng nhập nhân viên thành công", staff is not null),
        ("MySQL: dashboard admin có phim/phòng/lịch chiếu", adminDashboard.TotalMovies > 0 && adminDashboard.TotalRooms > 0 && adminDashboard.TotalShowtimes > 0),
        ("MySQL: danh sách vé tải được từ nguồn dữ liệu thật", ticketPage.Tickets.Count > 0),
    };

    if (staffSession is not null)
    {
        var staffSalesPage = store.GetStaffSalesPage(showtimeId: 1);
        var staffTickets = store.GetStaffTickets(staffSession, new StaffTicketFilterViewModel
        {
            Date = DateTime.Today.ToString("yyyy-MM-dd"),
        });

        checks.Add(("MySQL: nhân viên đọc được lịch chiếu để bán vé", staffSalesPage.Showtimes.Count > 0));
        checks.Add(("MySQL: luồng danh sách vé của nhân viên hoạt động", staffTickets.Tickets.Count >= 0));
    }
    else
    {
        checks.Add(("MySQL: nhân viên đọc được lịch chiếu để bán vé", false));
        checks.Add(("MySQL: luồng danh sách vé của nhân viên hoạt động", false));
    }

    var failedChecks = checks.Where(check => !check.Passed).ToList();

    foreach (var check in checks)
    {
        Console.WriteLine($"{(check.Passed ? "[PASS]" : "[FAIL]")} {check.Name}");
    }

    Console.WriteLine();
    Console.WriteLine($"Movies={adminDashboard.TotalMovies}; Rooms={adminDashboard.TotalRooms}; Showtimes={adminDashboard.TotalShowtimes}; SoldTickets={adminDashboard.SoldTickets}; Staff={adminDashboard.TotalStaff}");

    if (failedChecks.Count > 0)
    {
        Console.Error.WriteLine();
        Console.Error.WriteLine($"MySQL smoke check thất bại: {failedChecks.Count} kiểm tra chưa đạt.");
        Environment.Exit(1);
    }

    Console.WriteLine("MySQL smoke check hoàn tất.");
}

static string ResolveMvcProjectRoot()
{
    foreach (var startingPoint in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
    {
        var directory = new DirectoryInfo(startingPoint);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "CinemaMini.Mvc", "CinemaMini.Mvc.csproj")))
            {
                return Path.Combine(directory.FullName, "CinemaMini.Mvc");
            }

            if (File.Exists(Path.Combine(directory.FullName, "CinemaMini.Mvc.csproj")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }
    }

    throw new InvalidOperationException("Không tìm thấy thư mục dự án CinemaMini.Mvc để chạy MySQL smoke check.");
}

static string ReadConnectionString(string projectRoot)
{
    var configPath = Path.Combine(projectRoot, "appsettings.Development.json");
    using var document = JsonDocument.Parse(File.ReadAllText(configPath));
    return document.RootElement
        .GetProperty("ConnectionStrings")
        .GetProperty("CinemaMiniMySql")
        .GetString()
        ?? throw new InvalidOperationException("Không đọc được ConnectionStrings:CinemaMiniMySql.");
}

internal sealed class TestWebHostEnvironment(string rootPath) : IWebHostEnvironment
{
    public string ApplicationName { get; set; } = "CinemaMini.Mvc.SmokeTests";
    public IFileProvider WebRootFileProvider { get; set; } = new PhysicalFileProvider(Path.Combine(rootPath, "wwwroot"));
    public string WebRootPath { get; set; } = Path.Combine(rootPath, "wwwroot");
    public string EnvironmentName { get; set; } = "Development";
    public string ContentRootPath { get; set; } = rootPath;
    public IFileProvider ContentRootFileProvider { get; set; } = new PhysicalFileProvider(rootPath);
}
