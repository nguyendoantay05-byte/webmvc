using System.Text;
using CinemaMini.Mvc.Models;
using CinemaMini.Mvc.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CinemaMini.Mvc.Services;

public sealed class CinemaStore
{
    private const int CleanupMinutes = 15;
    private const string DefaultStaffFullName = "Nhân viên Lê Thu";
    private const string LegacyGenericStaffFullName = "Nhân viên bán vé";
    private const string DefaultSystemActorName = "Hệ thống";
    private static readonly (string Broken, string Fixed)[] LegacyTextReplacements =
    [
        ("Kh么ng x谩c 膽峄媙h", "Không xác định"),
        ("Kh么ng t矛m th岷", "Không tìm thấy"),
        ("l峄媍h chi岷縰", "lịch chiếu"),
        ("L峄媍h chi岷縰", "Lịch chiếu"),
        ("v茅", "vé"),
        ("V茅", "Vé"),
        ("B谩n vé", "Bán vé"),
        ("H峄 vé", "Hủy vé"),
        ("H峄", "Hủy"),
        ("M峄?b谩n", "Mở bán"),
        ("S岷痯 chi岷縰", "Sắp chiếu"),
        ("膼茫 b谩n", "Đã bán"),
        ("膼茫 膽贸ng", "Đã đóng"),
        ("膼茫 thanh to谩n", "Đã thanh toán"),
        ("膼茫 h峄", "Đã hủy"),
        ("Ti峄乶 m岷穞", "Tiền mặt"),
        ("Chuy峄僴 kho岷", "Chuyển khoản"),
        ("Ph貌ng", "Phòng"),
        ("ph貌ng", "phòng"),
        ("Nh芒n s峄?", "Nhân sự"),
        ("Nh芒n vi锚n b谩n vé", DefaultStaffFullName),
        ("staff ưu tiên bán vé", "nhân viên ưu tiên bán vé"),
        ("tài khoản staff ", "tài khoản nhân viên "),
        ("tài khoản staff.", "tài khoản nhân viên."),
        ("Tài khoản staff", "Tài khoản nhân viên"),
        ("Qu岷 tr峄?vi锚n CinemaMini", "Quản trị viên CinemaMini"),
        ("T锚n 膺膬ng nh岷璸", "Tên đăng nhập"),
        ("T锚n 膬ng nh岷璸", "Tên đăng nhập"),
        ("T锚n 膬ng nh岷璸 膺茫 t峄搉 t岷.", "Tên đăng nhập đã tồn tại."),
        ("T锚n 膺膬ng nh岷璸 膺茫 t峄搉 t岷.", "Tên đăng nhập đã tồn tại."),
        ("B岷 kh么ng c贸 quy峄乶 h峄 vé n脿y.", "Bạn không có quyền hủy vé này."),
        ("Vé n脿y 膺茫 膺瓢峄 h峄 tr瓢峄沜 膺贸.", "Vé này đã được hủy trước đó."),
        ("Gh岷?", "Ghế "),
        ("kh么ng thu峄檆 phòng chi岷縰 膺茫 ch峄峮.", "không thuộc phòng chiếu đã chọn."),
        ("膽ang 峄?tr岷g th谩i b岷 tr矛.", "đang ở trạng thái bảo trì."),
        ("膺茫 膺瓢峄 b谩n.", "đã được bán."),
        ("c岷 c岷璸 nh岷璽", "cần cập nhật"),
        ("c岷 x贸a", "cần xóa"),
        ("t脿i kho岷", "tài khoản"),
        ("Kh峄焛 t岷", "Khởi tạo"),
        ("膼茫 t岷", "Đã tạo"),
        ("膼茫 th锚m", "Đã thêm"),
        ("膼茫 c岷璸 nh岷璽", "Đã cập nhật"),
        ("膼茫 x贸a", "Đã xóa"),
        ("d峄?li峄噓", "dữ liệu"),
        ("m岷玼", "mẫu"),
        ("膺岷", "đầu"),
        ("h峄?th峄憂g", "hệ thống"),
        ("chi岷縰 c峄 lịch n脿y", "chiếu của lịch này"),
        ("chi岷縰 c峄 lịch này", "chiếu của lịch này"),
        ("Ch峄?lịch chiếu 峄?tr岷g th谩i Sắp chiếu m峄沬 膺瓢峄 s峄璦 phim, phòng, ng脿y gi峄?v脿 gi谩 vé.", "Chỉ lịch chiếu ở trạng thái Sắp chiếu mới được sửa phim, phòng, ngày giờ và giá vé."),
        ("Kh么ng th峄?膽峄昳 s峄?h脿ng ho岷穋 s峄?c峄檛 v矛 phòng 膺茫 c贸 lịch chiếu.", "Không thể đổi số hàng hoặc số cột vì phòng đã có lịch chiếu."),
        ("Kh么ng th峄?x贸a phòng 膺茫 c贸 lịch chiếu.", "Không thể xóa phòng đã có lịch chiếu."),
        ("Không tìm thấy vé c岷 h峄.", "Không tìm thấy vé cần hủy."),
        ("Không tìm thấy lịch chiếu 膺峄?b谩n vé.", "Không tìm thấy lịch chiếu để bán vé."),
        ("Đấu Trường Sao Hỏa", "Đấu Trường Sao Hỏa"),
        ("膼岷 Tr瓢峄漬g Sao H峄廰", "Đấu Trường Sao Hỏa"),
        ("H脿nh 膺峄檔g", "Hành động"),
        ("Bom t岷 khoa h峄峜 vi峄卬 t瓢峄焠g d脿nh cho su岷 chi岷縰 t峄慽.", "Bom tấn khoa học viễn tưởng dành cho suất chiếu tối."),
        ("M霉a H猫 Cu峄慽 C霉ng", "Mùa Hè Cuối Cùng"),
        ("T矛nh c岷", "Tình cảm"),
        ("Phim t矛nh c岷 nh岷?nh脿ng ph霉 h峄 khung gi峄?tr岷?", "Phim tình cảm nhẹ nhàng phù hợp khung giờ trễ."),
        ("Bí Ẩn Trong Đêm", "Bí Ẩn Trong Đêm"),
        ("Qu峄?Nh岷璸 Tr脿ng", "Quỹ Nhập Tràng"),
        ("T芒m l媒", "Tâm lý"),
        ("B峄?phim t芒m l媒 t岷 膺i峄僲 nh岷 cho cu峄慽 tu岷.", "Bộ phim tâm lý tạo điểm nhấn cho cuối tuần."),
        ("Nguy峄卬 Minh", "Nguyễn Minh"),
        ("Tr岷 H脿", "Trần Hà"),
        ("L锚 Ph瓢啤ng", "Lê Phương"),
        ("Ph岷 Khoa", "Phú Khoa"),
        ("Viêm Đế", DefaultStaffFullName),
    ];
    private readonly object _sync = new();
    private readonly PasswordHasher<UserAccount> _passwordHasher = new();
    private readonly IAppStateStore _appStateStore;
    private readonly IUserCatalogStore _userCatalogStore;
    private readonly IMovieCatalogStore _movieCatalogStore;
    private readonly IRoomCatalogStore _roomCatalogStore;
    private readonly IShowtimeCatalogStore _showtimeCatalogStore;
    private readonly ITicketCatalogStore _ticketCatalogStore;

    public CinemaStore(
        IAppStateStore appStateStore,
        IUserCatalogStore userCatalogStore,
        IMovieCatalogStore movieCatalogStore,
        IRoomCatalogStore roomCatalogStore,
        IShowtimeCatalogStore showtimeCatalogStore,
        ITicketCatalogStore ticketCatalogStore)
    {
        _appStateStore = appStateStore;
        _userCatalogStore = userCatalogStore;
        _movieCatalogStore = movieCatalogStore;
        _roomCatalogStore = roomCatalogStore;
        _showtimeCatalogStore = showtimeCatalogStore;
        _ticketCatalogStore = ticketCatalogStore;
        EnsureSeedData();
    }

    public UserAccount? Authenticate(string username, string password)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            var user = state.Users.FirstOrDefault(account =>
                account.IsActive &&
                account.Username.Equals(username, StringComparison.OrdinalIgnoreCase));

            if (user is null)
            {
                return null;
            }

            var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
            return result == PasswordVerificationResult.Failed ? null : user;
        }
    }

    public AdminDashboardViewModel GetAdminDashboard()
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            var today = DateTime.Today;

            var recentShowtimes = state.Showtimes
                .OrderBy(showtime => showtime.StartAt)
                .Take(6)
                .Select(showtime =>
                {
                    var movie = state.Movies.FirstOrDefault(item => item.Id == showtime.MovieId);
                    var room = state.Rooms.FirstOrDefault(item => item.Id == showtime.RoomId);

                    return new DashboardShowtimeItemViewModel
                    {
                        MovieTitle = movie?.Title ?? "Không xác định",
                        RoomName = room?.Name ?? "Không xác định",
                        StartAt = showtime.StartAt,
                        BasePrice = showtime.BasePrice,
                        StatusText = GetShowtimeStatusLabel(showtime.Status),
                        SoldCount = state.Tickets.Count(ticket => ticket.ShowtimeId == showtime.Id && ticket.Status == TicketStatus.Paid),
                    };
                })
                .ToList();

            return new AdminDashboardViewModel
            {
                TotalMovies = state.Movies.Count,
                TotalRooms = state.Rooms.Count,
                TotalShowtimes = state.Showtimes.Count,
                SoldTickets = state.Tickets.Count(ticket => ticket.Status == TicketStatus.Paid),
                CancelledTickets = state.Tickets.Count(ticket => ticket.Status == TicketStatus.Cancelled),
                TotalStaff = state.Users.Count(user => user.Role == AppRole.Staff),
                RevenueToday = state.Tickets
                    .Where(ticket => ticket.Status == TicketStatus.Paid && ticket.SoldAtUtc.ToLocalTime().Date == today)
                    .Sum(ticket => ticket.Amount),
                RecentShowtimes = recentShowtimes,
            };
        }
    }

    public StaffDashboardViewModel GetStaffDashboard(UserSessionViewModel currentUser)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            var today = DateTime.Today;
            var todayTickets = state.Tickets
                .Where(ticket =>
                    ticket.SoldByUserId == currentUser.Id &&
                    ticket.Status == TicketStatus.Paid &&
                    ticket.SoldAtUtc.ToLocalTime().Date == today)
                .OrderByDescending(ticket => ticket.SoldAtUtc)
                .ToList();

            var featuredShowtimesQuery = state.Showtimes
                .Where(showtime => showtime.StartAt >= today && showtime.Status != ShowtimeStatus.Closed);

            if (!featuredShowtimesQuery.Any())
            {
                featuredShowtimesQuery = state.Showtimes
                    .Where(showtime => showtime.Status != ShowtimeStatus.Closed);
            }

            var featuredShowtimes = featuredShowtimesQuery
                .OrderBy(showtime => showtime.StartAt)
                .Take(6)
                .Select(showtime => MapStaffShowtimeUnsafe(state, showtime))
                .ToList();

            return new StaffDashboardViewModel
            {
                FullName = currentUser.FullName,
                TicketsSoldToday = todayTickets.Count,
                RevenueToday = todayTickets.Sum(ticket => ticket.Amount),
                OnSaleShowtimes = state.Showtimes.Count(showtime => showtime.Status == ShowtimeStatus.OnSale),
                UpcomingShowtimes = state.Showtimes.Count(showtime => showtime.Status == ShowtimeStatus.Upcoming),
                FeaturedShowtimes = featuredShowtimes,
                RecentTickets = todayTickets
                    .Take(5)
                    .Select(ticket => MapTicketUnsafe(state, ticket))
                    .ToList(),
            };
        }
    }

    public StaffShowtimesPageViewModel GetStaffShowtimes(StaffShowtimeFilterViewModel filter)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            var safeFilter = filter ?? new StaffShowtimeFilterViewModel();
            var query = state.Showtimes.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(safeFilter.Search))
            {
                var search = safeFilter.Search.Trim();
                query = query.Where(showtime =>
                {
                    var movie = state.Movies.FirstOrDefault(item => item.Id == showtime.MovieId);
                    var room = state.Rooms.FirstOrDefault(item => item.Id == showtime.RoomId);

                    return (movie?.Title.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                           (room?.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false);
                });
            }

            if (DateTime.TryParse(safeFilter.Date, out var selectedDate))
            {
                query = query.Where(showtime => showtime.StartAt.Date == selectedDate.Date);
            }

            query = safeFilter.Status.ToLowerInvariant() switch
            {
                "upcoming" => query.Where(showtime => showtime.Status == ShowtimeStatus.Upcoming),
                "onsale" => query.Where(showtime => showtime.Status == ShowtimeStatus.OnSale),
                "closed" => query.Where(showtime => showtime.Status == ShowtimeStatus.Closed),
                _ => query,
            };

            return new StaffShowtimesPageViewModel
            {
                Filter = new StaffShowtimeFilterViewModel
                {
                    Search = safeFilter.Search,
                    Date = safeFilter.Date,
                    Status = safeFilter.Status,
                },
                Showtimes = query
                    .OrderBy(showtime => showtime.StartAt)
                    .Select(showtime => MapStaffShowtimeUnsafe(state, showtime))
                    .ToList(),
            };
        }
    }

    public StaffSalesPageViewModel GetStaffSalesPage(int? showtimeId, StaffSaleFormViewModel? form = null)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            var safeForm = form ?? new StaffSaleFormViewModel
            {
                ShowtimeId = showtimeId ?? 0,
                PaymentMethod = "Cash",
            };

            var showtimes = state.Showtimes
                .OrderBy(showtime => showtime.StartAt)
                .Select(showtime => MapStaffShowtimeUnsafe(state, showtime))
                .ToList();

            var selectedShowtime = showtimeId.HasValue
                ? state.Showtimes.FirstOrDefault(showtime => showtime.Id == showtimeId.Value)
                : null;

            return new StaffSalesPageViewModel
            {
                Showtimes = showtimes,
                SelectedShowtime = selectedShowtime is null ? null : MapStaffShowtimeUnsafe(state, selectedShowtime),
                SeatRows = selectedShowtime is null ? [] : BuildSeatRowsUnsafe(state, selectedShowtime, safeForm.SeatCodes),
                Form = safeForm,
                CanSell = selectedShowtime?.Status == ShowtimeStatus.OnSale,
            };
        }
    }

    public (bool Success, string? ErrorMessage, IReadOnlyList<string> TicketCodes) CreateSale(StaffSaleFormViewModel form, UserSessionViewModel currentUser)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            var showtime = state.Showtimes.FirstOrDefault(item => item.Id == form.ShowtimeId);
            if (showtime is null)
            {
                return (false, "Không tìm thấy lịch chiếu để bán vé.", []);
            }

            if (showtime.Status != ShowtimeStatus.OnSale)
            {
                return (false, "Chỉ lịch chiếu ở trạng thái Mở bán mới có thể bán vé tại quầy.", []);
            }

            var room = state.Rooms.FirstOrDefault(item => item.Id == showtime.RoomId);
            if (room is null)
            {
                return (false, "Không tìm thấy phòng chiếu của lịch này.", []);
            }

            var selectedSeatCodes = form.SeatCodes
                .Where(code => !string.IsNullOrWhiteSpace(code))
                .Select(code => code.Trim().ToUpperInvariant())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (selectedSeatCodes.Count == 0)
            {
                return (false, "Cần chọn ít nhất một ghế trống.", []);
            }

            if (string.IsNullOrWhiteSpace(form.CustomerName) || string.IsNullOrWhiteSpace(form.Phone))
            {
                return (false, "Cần nhập họ tên và số điện thoại khách hàng.", []);
            }

            if (!Enum.TryParse<PaymentMethod>(form.PaymentMethod, true, out var paymentMethod))
            {
                return (false, "Phương thức thanh toán không hợp lệ.", []);
            }

            var validSeatCodes = BuildSeatCodes(room.RowCount, room.ColumnCount).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var maintenanceSeats = room.MaintenanceSeatCodes.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var soldSeats = state.Tickets
                .Where(ticket => ticket.ShowtimeId == showtime.Id && ticket.Status == TicketStatus.Paid)
                .Select(ticket => ticket.SeatCode)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var seatCode in selectedSeatCodes)
            {
                if (!validSeatCodes.Contains(seatCode))
                {
                    return (false, $"Ghế {seatCode} không thuộc phòng chiếu đã chọn.", []);
                }

                if (maintenanceSeats.Contains(seatCode))
                {
                    return (false, $"Ghế {seatCode} đang ở trạng thái bảo trì.", []);
                }

                if (soldSeats.Contains(seatCode))
                {
                    return (false, $"Ghế {seatCode} đã được bán.", []);
                }
            }

            var createdCodes = new List<string>();
            foreach (var seatCode in selectedSeatCodes)
            {
                var ticketCode = GenerateTicketCodeUnsafe(state);
                state.Tickets.Add(new Ticket
                {
                    Id = state.NextTicketId++,
                    TicketCode = ticketCode,
                    ShowtimeId = showtime.Id,
                    SeatCode = seatCode,
                    CustomerName = form.CustomerName.Trim(),
                    PhoneNumber = form.Phone.Trim(),
                    CustomerEmail = string.IsNullOrWhiteSpace(form.Email) ? null : form.Email.Trim(),
                    PaymentMethod = paymentMethod,
                    Status = TicketStatus.Paid,
                    SoldByUserId = currentUser.Id,
                    Amount = showtime.BasePrice,
                    SoldAtUtc = DateTime.UtcNow,
                });
                createdCodes.Add(ticketCode);
            }

            AddLogUnsafe(
                state,
                "Vé",
                "Bán vé",
                $"Đã bán {createdCodes.Count} vé cho lịch chiếu {DescribeShowtimeLabel(state, showtime)}: {string.Join(", ", createdCodes)}.",
                currentUser.FullName);
            SaveStateUnsafe(state);
            SyncTicketsUnsafe(state);
            return (true, null, createdCodes);
        }
    }

    public StaffTicketsPageViewModel GetStaffTickets(UserSessionViewModel currentUser, StaffTicketFilterViewModel filter)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            var dateValue = string.IsNullOrWhiteSpace(filter.Date)
                ? DateTime.Today.ToString("yyyy-MM-dd")
                : filter.Date;

            var query = state.Tickets
                .Where(ticket => ticket.SoldByUserId == currentUser.Id)
                .AsEnumerable();

            if (DateTime.TryParse(dateValue, out var ticketDate))
            {
                query = query.Where(ticket => ticket.SoldAtUtc.ToLocalTime().Date == ticketDate.Date);
            }

            if (!string.IsNullOrWhiteSpace(filter.TicketCode))
            {
                query = query.Where(ticket => ticket.TicketCode.Contains(filter.TicketCode.Trim(), StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(filter.Phone))
            {
                query = query.Where(ticket => ticket.PhoneNumber.Contains(filter.Phone.Trim(), StringComparison.OrdinalIgnoreCase));
            }

            if (filter.MovieId.HasValue && filter.MovieId.Value > 0)
            {
                query = query.Where(ticket =>
                {
                    var showtime = state.Showtimes.FirstOrDefault(item => item.Id == ticket.ShowtimeId);
                    return showtime?.MovieId == filter.MovieId.Value;
                });
            }

            if (!string.IsNullOrWhiteSpace(filter.PaymentMethod) &&
                Enum.TryParse<PaymentMethod>(filter.PaymentMethod, true, out var paymentMethod))
            {
                query = query.Where(ticket => ticket.PaymentMethod == paymentMethod);
            }

            if (!string.IsNullOrWhiteSpace(filter.Status) &&
                Enum.TryParse<TicketStatus>(filter.Status, true, out var status))
            {
                query = query.Where(ticket => ticket.Status == status);
            }

            return new StaffTicketsPageViewModel
            {
                Filter = new StaffTicketFilterViewModel
                {
                    Date = dateValue,
                    TicketCode = filter.TicketCode,
                    Phone = filter.Phone,
                    MovieId = filter.MovieId,
                    PaymentMethod = filter.PaymentMethod,
                    Status = filter.Status,
                },
                MovieOptions = state.Movies
                    .OrderBy(movie => movie.Title)
                    .Select(movie => new SelectListItem(movie.Title, movie.Id.ToString(), filter.MovieId == movie.Id))
                    .ToList(),
                Tickets = query
                    .OrderByDescending(ticket => ticket.SoldAtUtc)
                    .Select(ticket => MapTicketUnsafe(state, ticket))
                    .ToList(),
            };
        }
    }

    public (bool Success, string? ErrorMessage) CancelTicketForStaff(int id, UserSessionViewModel currentUser)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            var ticket = state.Tickets.FirstOrDefault(item => item.Id == id && item.SoldByUserId == currentUser.Id);
            if (ticket is null)
            {
                return (false, "Bạn không có quyền hủy vé này.");
            }

            if (ticket.Status == TicketStatus.Cancelled)
            {
                return (false, "Vé này đã được hủy trước đó.");
            }

            ticket.Status = TicketStatus.Cancelled;
            AddLogUnsafe(state, "Vé", "Hủy vé", $"Nhân viên đã hủy vé {ticket.TicketCode}.", currentUser.FullName);
            SaveStateUnsafe(state);
            SyncTicketsUnsafe(state);
            return (true, null);
        }
    }

    public PrintTicketViewModel? GetPrintTicket(string code, UserSessionViewModel currentUser)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            var ticket = state.Tickets.FirstOrDefault(item =>
                item.TicketCode.Equals(code, StringComparison.OrdinalIgnoreCase) &&
                item.SoldByUserId == currentUser.Id);

            if (ticket is null)
            {
                return null;
            }

            var showtime = state.Showtimes.FirstOrDefault(item => item.Id == ticket.ShowtimeId);
            var movie = showtime is null ? null : state.Movies.FirstOrDefault(item => item.Id == showtime.MovieId);
            var room = showtime is null ? null : state.Rooms.FirstOrDefault(item => item.Id == showtime.RoomId);
            var seller = state.Users.FirstOrDefault(item => item.Id == ticket.SoldByUserId);

            return new PrintTicketViewModel
            {
                TicketCode = ticket.TicketCode,
                MovieTitle = movie?.Title ?? "Không xác định",
                RoomName = room?.Name ?? "Không xác định",
                StartAt = showtime?.StartAt ?? DateTime.MinValue,
                SeatCode = ticket.SeatCode,
                CustomerName = ticket.CustomerName,
                PhoneNumber = ticket.PhoneNumber,
                PaymentMethodText = GetPaymentMethodLabel(ticket.PaymentMethod),
                Amount = ticket.Amount,
                SellerName = seller?.FullName ?? "Không xác định",
                SellerUsername = seller?.Username ?? string.Empty,
                StatusText = GetTicketStatusLabel(ticket.Status),
                BackPath = "/staff/tickets",
            };
        }
    }

    public MovieIndexViewModel GetMovies(MovieFilterViewModel filter)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            var movies = LoadMoviesUnsafe(state);
            var query = movies.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                query = query.Where(movie =>
                    movie.Title.Contains(filter.Search, StringComparison.OrdinalIgnoreCase) ||
                    movie.Genre.Contains(filter.Search, StringComparison.OrdinalIgnoreCase) ||
                    movie.DescriptionHtml.Contains(filter.Search, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(filter.Genre))
            {
                query = query.Where(movie => movie.Genre.Equals(filter.Genre, StringComparison.OrdinalIgnoreCase));
            }

            query = filter.Status switch
            {
                "active" => query.Where(movie => movie.IsActive),
                "inactive" => query.Where(movie => !movie.IsActive),
                _ => query,
            };

            query = query.OrderByDescending(movie => movie.UpdatedAtUtc).ThenByDescending(movie => movie.Id);

            var totalCount = query.Count();
            var pageSize = Math.Clamp(filter.PageSize, 3, 24);
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            var page = Math.Clamp(filter.Page, 1, totalPages);

            var items = query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return new MovieIndexViewModel
            {
                Filter = new MovieFilterViewModel
                {
                    Search = filter.Search,
                    Genre = filter.Genre,
                    Status = filter.Status,
                    Page = page,
                    PageSize = pageSize,
                },
                Movies = items,
                Genres = movies
                    .Select(movie => movie.Genre)
                    .Where(genre => !string.IsNullOrWhiteSpace(genre))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(genre => genre)
                    .ToList(),
                TotalCount = totalCount,
                TotalPages = totalPages,
            };
        }
    }

    public IReadOnlyList<Movie> GetMoviesForApi(MovieFilterViewModel filter)
    {
        return GetMovies(filter).Movies;
    }

    public Movie? GetMovieById(int id)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            return LoadMoviesUnsafe(state).FirstOrDefault(movie => movie.Id == id);
        }
    }

    public Movie CreateMovie(MovieFormViewModel form, string? posterPath, string actorName = DefaultSystemActorName)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            state.Movies = LoadMoviesUnsafe(state);
            var nextIdChanged = false;
            RefreshNextIdsUnsafe(state, ref nextIdChanged);
            var now = DateTime.UtcNow;
            var movie = new Movie
            {
                Id = state.NextMovieId++,
                Title = form.Title.Trim(),
                Genre = form.Genre.Trim(),
                DurationMinutes = form.DurationMinutes,
                DescriptionHtml = form.DescriptionHtml ?? string.Empty,
                PosterPath = posterPath,
                IsActive = form.IsActive,
                CreatedAtUtc = now,
                UpdatedAtUtc = now,
            };

            state.Movies.Add(movie);
            AddLogUnsafe(state, "Phim", "Thêm", $"Đã thêm phim {movie.Title}.", actorName);
            SaveStateUnsafe(state);
            SyncMoviesUnsafe(state);
            return movie;
        }
    }

    public bool UpdateMovie(int id, MovieFormViewModel form, string? posterPath, string actorName = DefaultSystemActorName)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            state.Movies = LoadMoviesUnsafe(state);
            var movie = state.Movies.FirstOrDefault(item => item.Id == id);
            if (movie is null)
            {
                return false;
            }

            movie.Title = form.Title.Trim();
            movie.Genre = form.Genre.Trim();
            movie.DurationMinutes = form.DurationMinutes;
            movie.DescriptionHtml = form.DescriptionHtml ?? string.Empty;
            movie.IsActive = form.IsActive;
            movie.PosterPath = posterPath ?? form.ExistingPosterPath;
            movie.UpdatedAtUtc = DateTime.UtcNow;

            AddLogUnsafe(state, "Phim", "Cập nhật", $"Đã cập nhật phim {movie.Title}.", actorName);
            SaveStateUnsafe(state);
            SyncMoviesUnsafe(state);
            return true;
        }
    }

    public bool UpdateMovieFromApi(int id, MovieApiRequest form, string actorName = "REST API")
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            state.Movies = LoadMoviesUnsafe(state);
            var movie = state.Movies.FirstOrDefault(item => item.Id == id);
            if (movie is null)
            {
                return false;
            }

            movie.Title = form.Title.Trim();
            movie.Genre = form.Genre.Trim();
            movie.DurationMinutes = form.DurationMinutes;
            movie.DescriptionHtml = form.DescriptionHtml ?? string.Empty;
            movie.PosterPath = form.PosterPath;
            movie.IsActive = form.IsActive;
            movie.UpdatedAtUtc = DateTime.UtcNow;

            AddLogUnsafe(state, "Phim", "Cập nhật API", $"REST API đã cập nhật phim {movie.Title}.", actorName);
            SaveStateUnsafe(state);
            SyncMoviesUnsafe(state);
            return true;
        }
    }

    public Movie CreateMovieFromApi(MovieApiRequest form, string actorName = "REST API")
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            state.Movies = LoadMoviesUnsafe(state);
            var nextIdChanged = false;
            RefreshNextIdsUnsafe(state, ref nextIdChanged);
            var now = DateTime.UtcNow;
            var movie = new Movie
            {
                Id = state.NextMovieId++,
                Title = form.Title.Trim(),
                Genre = form.Genre.Trim(),
                DurationMinutes = form.DurationMinutes,
                DescriptionHtml = form.DescriptionHtml ?? string.Empty,
                PosterPath = form.PosterPath,
                IsActive = form.IsActive,
                CreatedAtUtc = now,
                UpdatedAtUtc = now,
            };

            state.Movies.Add(movie);
            AddLogUnsafe(state, "Phim", "Thêm API", $"REST API đã thêm phim {movie.Title}.", actorName);
            SaveStateUnsafe(state);
            SyncMoviesUnsafe(state);
            return movie;
        }
    }

    public bool DeleteMovie(int id, string actorName = DefaultSystemActorName)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            state.Movies = LoadMoviesUnsafe(state);
            var movie = state.Movies.FirstOrDefault(item => item.Id == id);
            if (movie is null)
            {
                return false;
            }

            var showtimeIds = state.Showtimes
                .Where(showtime => showtime.MovieId == id)
                .Select(showtime => showtime.Id)
                .ToHashSet();

            state.Tickets.RemoveAll(ticket => showtimeIds.Contains(ticket.ShowtimeId));
            state.Showtimes.RemoveAll(showtime => showtime.MovieId == id);
            state.Movies.Remove(movie);

            AddLogUnsafe(state, "Phim", "Xóa", $"Đã xóa phim {movie.Title}.", actorName);
            SaveStateUnsafe(state);
            SyncTicketsUnsafe(state);
            SyncShowtimesUnsafe(state);
            SyncMoviesUnsafe(state);
            return true;
        }
    }

    public RoomIndexViewModel GetRooms()
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            var rooms = state.Rooms
                .OrderBy(room => room.Name)
                .Select(room =>
                {
                    var seatCodes = BuildSeatCodes(room.RowCount, room.ColumnCount);
                    var maintenanceSet = room.MaintenanceSeatCodes.ToHashSet(StringComparer.OrdinalIgnoreCase);

                    return new RoomListItemViewModel
                    {
                        Id = room.Id,
                        Name = room.Name,
                        RowCount = room.RowCount,
                        ColumnCount = room.ColumnCount,
                        TotalSeats = room.RowCount * room.ColumnCount,
                        MaintenanceSeats = maintenanceSet.Count,
                        IsActive = room.IsActive,
                        SeatCodes = seatCodes,
                        MaintenanceSeatCodes = maintenanceSet,
                    };
                })
                .ToList();

            return new RoomIndexViewModel
            {
                Rooms = rooms,
            };
        }
    }

    public Room? GetRoomById(int id)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            return LoadRoomsUnsafe(state).FirstOrDefault(room => room.Id == id);
        }
    }

    public Room CreateRoom(RoomFormViewModel form, string actorName)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            state.Rooms = LoadRoomsUnsafe(state);
            var nextIdChanged = false;
            RefreshNextIdsUnsafe(state, ref nextIdChanged);
            var now = DateTime.UtcNow;
            var room = new Room
            {
                Id = state.NextRoomId++,
                Name = form.Name.Trim(),
                RowCount = form.RowCount,
                ColumnCount = form.ColumnCount,
                MaintenanceSeatCodes = NormalizeSeatCodes(form.MaintenanceSeatCodes, form.RowCount, form.ColumnCount).ToList(),
                IsActive = form.IsActive,
                CreatedAtUtc = now,
                UpdatedAtUtc = now,
            };

            state.Rooms.Add(room);
            AddLogUnsafe(state, "Phòng", "Thêm", $"Đã thêm phòng {room.Name}.", actorName);
            SaveStateUnsafe(state);
            SyncRoomsUnsafe(state);
            return room;
        }
    }

    public (bool Success, string? ErrorMessage) UpdateRoom(int id, RoomFormViewModel form, string actorName)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            state.Rooms = LoadRoomsUnsafe(state);
            var room = state.Rooms.FirstOrDefault(item => item.Id == id);
            if (room is null)
            {
                return (false, "Không tìm thấy phòng cần cập nhật.");
            }

            var hasShowtimeUsingRoom = state.Showtimes.Any(showtime => showtime.RoomId == id);
            if (hasShowtimeUsingRoom && (room.RowCount != form.RowCount || room.ColumnCount != form.ColumnCount))
            {
                return (false, "Không thể đổi số hàng hoặc số cột vì phòng đã có lịch chiếu.");
            }

            room.Name = form.Name.Trim();
            room.RowCount = form.RowCount;
            room.ColumnCount = form.ColumnCount;
            room.MaintenanceSeatCodes = NormalizeSeatCodes(form.MaintenanceSeatCodes, form.RowCount, form.ColumnCount).ToList();
            room.IsActive = form.IsActive;
            room.UpdatedAtUtc = DateTime.UtcNow;

            AddLogUnsafe(state, "Phòng", "Cập nhật", $"Đã cập nhật phòng {room.Name}.", actorName);
            SaveStateUnsafe(state);
            SyncRoomsUnsafe(state);
            return (true, null);
        }
    }

    public (bool Success, string? ErrorMessage) DeleteRoom(int id, string actorName)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            state.Rooms = LoadRoomsUnsafe(state);
            var room = state.Rooms.FirstOrDefault(item => item.Id == id);
            if (room is null)
            {
                return (false, "Không tìm thấy phòng cần xóa.");
            }

            if (state.Showtimes.Any(showtime => showtime.RoomId == id))
            {
                return (false, "Không thể xóa phòng đã có lịch chiếu.");
            }

            state.Rooms.Remove(room);
            AddLogUnsafe(state, "Phòng", "Xóa", $"Đã xóa phòng {room.Name}.", actorName);
            SaveStateUnsafe(state);
            SyncRoomsUnsafe(state);
            return (true, null);
        }
    }

    public ShowtimeIndexViewModel GetShowtimes(ShowtimeFilterViewModel filter)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            var query = state.Showtimes.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                query = query.Where(showtime =>
                {
                    var movie = state.Movies.FirstOrDefault(item => item.Id == showtime.MovieId);
                    var room = state.Rooms.FirstOrDefault(item => item.Id == showtime.RoomId);
                    var search = filter.Search.Trim();

                    return (movie?.Title.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false) ||
                           (room?.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false);
                });
            }

            query = filter.Status.ToLowerInvariant() switch
            {
                "upcoming" => query.Where(showtime => showtime.Status == ShowtimeStatus.Upcoming),
                "onsale" => query.Where(showtime => showtime.Status == ShowtimeStatus.OnSale),
                "closed" => query.Where(showtime => showtime.Status == ShowtimeStatus.Closed),
                _ => query,
            };

            var items = query
                .OrderBy(showtime => showtime.StartAt)
                .Select(showtime =>
                {
                    var movie = state.Movies.FirstOrDefault(item => item.Id == showtime.MovieId);
                    var room = state.Rooms.FirstOrDefault(item => item.Id == showtime.RoomId);

                    return new ShowtimeListItemViewModel
                    {
                        Id = showtime.Id,
                        MovieTitle = movie?.Title ?? "Không xác định",
                        RoomName = room?.Name ?? "Không xác định",
                        StartAt = showtime.StartAt,
                        BasePrice = showtime.BasePrice,
                        StatusText = GetShowtimeStatusLabel(showtime.Status),
                        SoldCount = state.Tickets.Count(ticket => ticket.ShowtimeId == showtime.Id && ticket.Status == TicketStatus.Paid),
                    };
                })
                .ToList();

            return new ShowtimeIndexViewModel
            {
                Filter = new ShowtimeFilterViewModel
                {
                    Search = filter.Search,
                    Status = filter.Status,
                },
                Showtimes = items,
            };
        }
    }

    public Showtime? GetShowtimeById(int id)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            return state.Showtimes.FirstOrDefault(showtime => showtime.Id == id);
        }
    }

    public ShowtimeFormPageViewModel GetShowtimeCreatePage(ShowtimeFormViewModel? form = null)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            return BuildShowtimePageUnsafe(state, form ?? new ShowtimeFormViewModel(), false, null);
        }
    }

    public ShowtimeFormPageViewModel? GetShowtimeEditPage(int id, ShowtimeFormViewModel? form = null)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            var showtime = state.Showtimes.FirstOrDefault(item => item.Id == id);
            if (showtime is null)
            {
                return null;
            }

            var sourceForm = form ?? new ShowtimeFormViewModel
            {
                MovieId = showtime.MovieId,
                RoomId = showtime.RoomId,
                StartAt = showtime.StartAt,
                BasePrice = showtime.BasePrice,
                Status = showtime.Status.ToString(),
            };

            return BuildShowtimePageUnsafe(state, sourceForm, true, showtime);
        }
    }

    public (bool Success, string? ErrorMessage) CreateShowtime(ShowtimeFormViewModel form, string actorName)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            var nextIdChanged = false;
            RefreshNextIdsUnsafe(state, ref nextIdChanged);
            var validation = ValidateShowtimeUnsafe(state, form, null, null);
            if (!validation.Success)
            {
                return validation;
            }

            var showtime = new Showtime
            {
                Id = state.NextShowtimeId++,
                MovieId = form.MovieId,
                RoomId = form.RoomId,
                StartAt = form.StartAt,
                BasePrice = form.BasePrice,
                Status = ParseShowtimeStatus(form.Status),
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow,
            };

            state.Showtimes.Add(showtime);
            AddLogUnsafe(state, "Lịch chiếu", "Thêm", $"Đã tạo lịch chiếu {DescribeShowtimeLabel(state, showtime)}.", actorName);
            SaveStateUnsafe(state);
            SyncShowtimesUnsafe(state);
            return (true, null);
        }
    }

    public (bool Success, string? ErrorMessage) UpdateShowtime(int id, ShowtimeFormViewModel form, string actorName)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            var showtime = state.Showtimes.FirstOrDefault(item => item.Id == id);
            if (showtime is null)
            {
                return (false, "Không tìm thấy lịch chiếu cần cập nhật.");
            }

            var original = new ShowtimeFormViewModel
            {
                MovieId = showtime.MovieId,
                RoomId = showtime.RoomId,
                StartAt = showtime.StartAt,
                BasePrice = showtime.BasePrice,
                Status = showtime.Status.ToString(),
            };

            var validation = ValidateShowtimeUnsafe(state, form, id, original);
            if (!validation.Success)
            {
                return validation;
            }

            if (showtime.Status == ShowtimeStatus.Upcoming)
            {
                showtime.MovieId = form.MovieId;
                showtime.RoomId = form.RoomId;
                showtime.StartAt = form.StartAt;
                showtime.BasePrice = form.BasePrice;
            }

            showtime.Status = ParseShowtimeStatus(form.Status);
            showtime.UpdatedAtUtc = DateTime.UtcNow;

            AddLogUnsafe(state, "Lịch chiếu", "Cập nhật", $"Đã cập nhật lịch chiếu {DescribeShowtimeLabel(state, showtime)}.", actorName);
            SaveStateUnsafe(state);
            SyncShowtimesUnsafe(state);
            return (true, null);
        }
    }

    public (bool Success, string? ErrorMessage) DeleteShowtime(int id, string actorName)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            var showtime = state.Showtimes.FirstOrDefault(item => item.Id == id);
            if (showtime is null)
            {
                return (false, "Không tìm thấy lịch chiếu cần xóa.");
            }

            state.Tickets.RemoveAll(ticket => ticket.ShowtimeId == id);
            state.Showtimes.Remove(showtime);
            AddLogUnsafe(state, "Lịch chiếu", "Xóa", $"Đã xóa lịch chiếu {DescribeShowtimeLabel(state, showtime)}.", actorName);
            SaveStateUnsafe(state);
            SyncTicketsUnsafe(state);
            SyncShowtimesUnsafe(state);
            return (true, null);
        }
    }

    public StaffAccountIndexViewModel GetStaffAccounts()
    {
        lock (_sync)
        {
            var staffAccounts = LoadStateUnsafe().Users
                .Where(user => user.Role == AppRole.Staff)
                .OrderBy(user => user.FullName)
                .Select(user => new StaffAccountListItemViewModel
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    Username = user.Username,
                    IsActive = user.IsActive,
                })
                .ToList();

            return new StaffAccountIndexViewModel
            {
                StaffAccounts = staffAccounts,
            };
        }
    }

    public UserAccount? GetStaffAccountById(int id)
    {
        lock (_sync)
        {
            return LoadStateUnsafe().Users.FirstOrDefault(user => user.Id == id && user.Role == AppRole.Staff);
        }
    }

    public (bool Success, string? ErrorMessage) CreateStaffAccount(StaffAccountFormViewModel form, string actorName)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            if (state.Users.Any(user => user.Username.Equals(form.Username.Trim(), StringComparison.OrdinalIgnoreCase)))
            {
                return (false, "Tên đăng nhập đã tồn tại.");
            }

            var user = new UserAccount
            {
                Id = state.Users.Count == 0 ? 1 : state.Users.Max(item => item.Id) + 1,
                FullName = form.FullName.Trim(),
                Username = form.Username.Trim(),
                Role = AppRole.Staff,
                IsActive = form.IsActive,
            };
            user.PasswordHash = _passwordHasher.HashPassword(user, string.IsNullOrWhiteSpace(form.Password) ? "staff123" : form.Password);

            state.Users.Add(user);
            AddLogUnsafe(state, "Nhân sự", "Thêm", $"Đã tạo tài khoản nhân viên {user.Username}.", actorName);
            SaveStateUnsafe(state);
            SyncUsersUnsafe(state);
            return (true, null);
        }
    }

    public (bool Success, string? ErrorMessage) UpdateStaffAccount(int id, StaffAccountFormViewModel form, string actorName)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            var user = state.Users.FirstOrDefault(item => item.Id == id && item.Role == AppRole.Staff);
            if (user is null)
            {
                return (false, "Không tìm thấy tài khoản nhân viên cần cập nhật.");
            }

            if (state.Users.Any(item =>
                    item.Id != id &&
                    item.Username.Equals(form.Username.Trim(), StringComparison.OrdinalIgnoreCase)))
            {
                return (false, "Tên đăng nhập đã tồn tại.");
            }

            user.FullName = form.FullName.Trim();
            user.Username = form.Username.Trim();
            user.IsActive = form.IsActive;

            if (!string.IsNullOrWhiteSpace(form.Password))
            {
                user.PasswordHash = _passwordHasher.HashPassword(user, form.Password);
            }

            AddLogUnsafe(state, "Nhân sự", "Cập nhật", $"Đã cập nhật tài khoản nhân viên {user.Username}.", actorName);
            SaveStateUnsafe(state);
            SyncUsersUnsafe(state);
            return (true, null);
        }
    }

    public bool ToggleStaffAccount(int id, string actorName)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            var user = state.Users.FirstOrDefault(item => item.Id == id && item.Role == AppRole.Staff);
            if (user is null)
            {
                return false;
            }

            user.IsActive = !user.IsActive;
            AddLogUnsafe(
                state,
                "Nhân sự",
                user.IsActive ? "Mở khóa" : "Khóa",
                $"{(user.IsActive ? "Đã mở khóa" : "Đã khóa")} tài khoản nhân viên {user.Username}.",
                actorName);
            SaveStateUnsafe(state);
            SyncUsersUnsafe(state);
            return true;
        }
    }

    public TicketIndexViewModel GetTickets(TicketFilterViewModel filter)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            var query = state.Tickets.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var keyword = filter.Search.Trim();
                query = query.Where(ticket =>
                {
                    var showtime = state.Showtimes.FirstOrDefault(item => item.Id == ticket.ShowtimeId);
                    var movie = showtime is null ? null : state.Movies.FirstOrDefault(item => item.Id == showtime.MovieId);

                    return ticket.TicketCode.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                           ticket.CustomerName.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                           ticket.PhoneNumber.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                           (movie?.Title.Contains(keyword, StringComparison.OrdinalIgnoreCase) ?? false);
                });
            }

            query = filter.Status.ToLowerInvariant() switch
            {
                "paid" => query.Where(ticket => ticket.Status == TicketStatus.Paid),
                "cancelled" => query.Where(ticket => ticket.Status == TicketStatus.Cancelled),
                _ => query,
            };

            query = filter.PaymentMethod.ToLowerInvariant() switch
            {
                "cash" => query.Where(ticket => ticket.PaymentMethod == PaymentMethod.Cash),
                "transfer" => query.Where(ticket => ticket.PaymentMethod == PaymentMethod.Transfer),
                _ => query,
            };

            var items = query
                .OrderByDescending(ticket => ticket.SoldAtUtc)
                .Select(ticket =>
                {
                    var showtime = state.Showtimes.FirstOrDefault(item => item.Id == ticket.ShowtimeId);
                    var movie = showtime is null ? null : state.Movies.FirstOrDefault(item => item.Id == showtime.MovieId);
                    var room = showtime is null ? null : state.Rooms.FirstOrDefault(item => item.Id == showtime.RoomId);
                    var staff = state.Users.FirstOrDefault(item => item.Id == ticket.SoldByUserId);

                    return new TicketListItemViewModel
                    {
                        Id = ticket.Id,
                        TicketCode = ticket.TicketCode,
                        MovieTitle = movie?.Title ?? "Không xác định",
                        RoomName = room?.Name ?? "Không xác định",
                        StartAt = showtime?.StartAt ?? DateTime.MinValue,
                        SeatCode = ticket.SeatCode,
                        CustomerName = ticket.CustomerName,
                        PhoneNumber = ticket.PhoneNumber,
                        PaymentMethodText = GetPaymentMethodLabel(ticket.PaymentMethod),
                        StatusText = GetTicketStatusLabel(ticket.Status),
                        Amount = ticket.Amount,
                        SoldByName = staff?.FullName ?? "Không xác định",
                        SoldAtUtc = ticket.SoldAtUtc,
                        CanCancel = ticket.Status == TicketStatus.Paid,
                    };
                })
                .ToList();

            return new TicketIndexViewModel
            {
                Filter = new TicketFilterViewModel
                {
                    Search = filter.Search,
                    Status = filter.Status,
                    PaymentMethod = filter.PaymentMethod,
                },
                Tickets = items,
            };
        }
    }

    public (bool Success, string? ErrorMessage) CancelTicket(int id, string actorName)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            var ticket = state.Tickets.FirstOrDefault(item => item.Id == id);
            if (ticket is null)
            {
                return (false, "Không tìm thấy vé cần hủy.");
            }

            if (ticket.Status == TicketStatus.Cancelled)
            {
                return (false, "Vé này đã được hủy trước đó.");
            }

            ticket.Status = TicketStatus.Cancelled;
            AddLogUnsafe(state, "Vé", "Hủy", $"Đã hủy vé {ticket.TicketCode}.", actorName);
            SaveStateUnsafe(state);
            SyncTicketsUnsafe(state);
            return (true, null);
        }
    }

    public ReportsViewModel GetReports(ReportsFilterViewModel? filter = null)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            var safeFilter = NormalizeReportsFilter(filter);
            var today = DateTime.Today;
            var paidTickets = state.Tickets.Where(ticket => ticket.Status == TicketStatus.Paid).ToList();
            var rangePaidTickets = paidTickets
                .Where(ticket => IsWithinReportRange(ticket.SoldAtUtc, safeFilter.FromDate, safeFilter.ToDate))
                .ToList();
            var rangeCancelledTickets = state.Tickets
                .Where(ticket =>
                    ticket.Status == TicketStatus.Cancelled &&
                    IsWithinReportRange(ticket.SoldAtUtc, safeFilter.FromDate, safeFilter.ToDate))
                .ToList();

            var movieMetrics = SortMovieMetrics(
                    state.Movies.Select(movie =>
                    {
                        var showtimeIds = state.Showtimes
                            .Where(showtime => showtime.MovieId == movie.Id)
                            .Select(showtime => showtime.Id)
                            .ToHashSet();
                        var tickets = rangePaidTickets.Where(ticket => showtimeIds.Contains(ticket.ShowtimeId)).ToList();

                        return new ReportMovieMetricViewModel
                        {
                            MovieTitle = movie.Title,
                            TicketsSold = tickets.Count,
                            Revenue = tickets.Sum(ticket => ticket.Amount),
                        };
                    }),
                    safeFilter.MovieSort)
                .ToList();

            var staffMetrics = SortStaffMetrics(
                    state.Users
                        .Where(user => user.Role == AppRole.Staff)
                        .Select(staff => new ReportStaffMetricViewModel
                        {
                            StaffName = staff.FullName,
                            TicketsSold = rangePaidTickets.Count(ticket => ticket.SoldByUserId == staff.Id),
                            Revenue = rangePaidTickets.Where(ticket => ticket.SoldByUserId == staff.Id).Sum(ticket => ticket.Amount),
                        }),
                    safeFilter.StaffSort)
                .ToList();

            return new ReportsViewModel
            {
                Filter = safeFilter,
                RangeLabel = BuildReportsRangeLabel(safeFilter.FromDate, safeFilter.ToDate),
                RevenueToday = paidTickets.Where(ticket => ticket.SoldAtUtc.ToLocalTime().Date == today).Sum(ticket => ticket.Amount),
                RevenueInRange = rangePaidTickets.Sum(ticket => ticket.Amount),
                SoldTicketsInRange = rangePaidTickets.Count,
                CancelledTicketsInRange = rangeCancelledTickets.Count,
                MoviePerformance = movieMetrics,
                StaffPerformance = staffMetrics,
            };
        }
    }

    private static ReportsFilterViewModel NormalizeReportsFilter(ReportsFilterViewModel? filter)
    {
        var safeFilter = filter ?? new ReportsFilterViewModel();

        safeFilter.MovieSort = NormalizeReportsSort(safeFilter.MovieSort);
        safeFilter.StaffSort = NormalizeReportsSort(safeFilter.StaffSort);

        if (safeFilter.FromDate.HasValue && safeFilter.ToDate.HasValue && safeFilter.FromDate > safeFilter.ToDate)
        {
            (safeFilter.FromDate, safeFilter.ToDate) = (safeFilter.ToDate, safeFilter.FromDate);
        }

        return safeFilter;
    }

    private static string NormalizeReportsSort(string? sort)
    {
        return sort switch
        {
            "revenue_asc" => "revenue_asc",
            "tickets_desc" => "tickets_desc",
            "tickets_asc" => "tickets_asc",
            "name_asc" => "name_asc",
            "name_desc" => "name_desc",
            _ => "revenue_desc",
        };
    }

    private static bool IsWithinReportRange(DateTime soldAtUtc, DateOnly? fromDate, DateOnly? toDate)
    {
        var soldDate = DateOnly.FromDateTime(soldAtUtc.ToLocalTime());
        if (fromDate.HasValue && soldDate < fromDate.Value)
        {
            return false;
        }

        if (toDate.HasValue && soldDate > toDate.Value)
        {
            return false;
        }

        return true;
    }

    private static string BuildReportsRangeLabel(DateOnly? fromDate, DateOnly? toDate)
    {
        if (fromDate.HasValue && toDate.HasValue)
        {
            return $"{fromDate:dd/MM/yyyy} - {toDate:dd/MM/yyyy}";
        }

        if (fromDate.HasValue)
        {
            return $"Từ {fromDate:dd/MM/yyyy}";
        }

        if (toDate.HasValue)
        {
            return $"Đến {toDate:dd/MM/yyyy}";
        }

        return "Toàn thời gian";
    }

    private static IOrderedEnumerable<ReportMovieMetricViewModel> SortMovieMetrics(IEnumerable<ReportMovieMetricViewModel> metrics, string sort)
    {
        return sort switch
        {
            "revenue_asc" => metrics.OrderBy(item => item.Revenue).ThenBy(item => item.TicketsSold).ThenBy(item => item.MovieTitle),
            "tickets_desc" => metrics.OrderByDescending(item => item.TicketsSold).ThenByDescending(item => item.Revenue).ThenBy(item => item.MovieTitle),
            "tickets_asc" => metrics.OrderBy(item => item.TicketsSold).ThenBy(item => item.Revenue).ThenBy(item => item.MovieTitle),
            "name_asc" => metrics.OrderBy(item => item.MovieTitle),
            "name_desc" => metrics.OrderByDescending(item => item.MovieTitle),
            _ => metrics.OrderByDescending(item => item.Revenue).ThenByDescending(item => item.TicketsSold).ThenBy(item => item.MovieTitle),
        };
    }

    private static IOrderedEnumerable<ReportStaffMetricViewModel> SortStaffMetrics(IEnumerable<ReportStaffMetricViewModel> metrics, string sort)
    {
        return sort switch
        {
            "revenue_asc" => metrics.OrderBy(item => item.Revenue).ThenBy(item => item.TicketsSold).ThenBy(item => item.StaffName),
            "tickets_desc" => metrics.OrderByDescending(item => item.TicketsSold).ThenByDescending(item => item.Revenue).ThenBy(item => item.StaffName),
            "tickets_asc" => metrics.OrderBy(item => item.TicketsSold).ThenBy(item => item.Revenue).ThenBy(item => item.StaffName),
            "name_asc" => metrics.OrderBy(item => item.StaffName),
            "name_desc" => metrics.OrderByDescending(item => item.StaffName),
            _ => metrics.OrderByDescending(item => item.Revenue).ThenByDescending(item => item.TicketsSold).ThenBy(item => item.StaffName),
        };
    }

    public ActivityLogIndexViewModel GetActivityLogs(ActivityLogFilterViewModel filter)
    {
        lock (_sync)
        {
            var state = LoadStateUnsafe();
            var query = state.ActivityLogs.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var keyword = filter.Search.Trim();
                query = query.Where(log =>
                    log.Action.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    log.Description.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    log.ActorName.Contains(keyword, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(filter.Module) && !filter.Module.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(log => log.Module.Equals(filter.Module, StringComparison.OrdinalIgnoreCase));
            }

            var items = query
                .OrderByDescending(log => log.CreatedAtUtc)
                .Select(log => new ActivityLogListItemViewModel
                {
                    Module = log.Module,
                    Action = log.Action,
                    Description = log.Description,
                    ActorName = log.ActorName,
                    CreatedAtUtc = log.CreatedAtUtc,
                })
                .ToList();

            return new ActivityLogIndexViewModel
            {
                Filter = new ActivityLogFilterViewModel
                {
                    Search = filter.Search,
                    Module = filter.Module,
                },
                Modules = state.ActivityLogs
                    .Select(log => log.Module)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(module => module)
                    .ToList(),
                Logs = items,
            };
        }
    }

    private void EnsureSeedData()
    {
        lock (_sync)
        {
            var state = _appStateStore.Load();
            if (state is null)
            {
                state = CreateSeedState();
                SaveStateUnsafe(state);
            }

            if (NormalizeStateUnsafe(state))
            {
                SaveStateUnsafe(state);
            }

            SyncUsersUnsafe(state);
            SyncMoviesUnsafe(state);
            SyncRoomsUnsafe(state);
            SyncShowtimesUnsafe(state);
            SyncTicketsUnsafe(state);
        }
    }

    private AppState CreateSeedState()
    {
        var admin = new UserAccount
        {
            Id = 1,
            FullName = "Quản trị viên CinemaMini",
            Username = "admin",
            Role = AppRole.Admin,
            IsActive = true,
        };
        admin.PasswordHash = _passwordHasher.HashPassword(admin, "admin123");

        var staff = new UserAccount
        {
            Id = 2,
            FullName = DefaultStaffFullName,
            Username = "staff01",
            Role = AppRole.Staff,
            IsActive = true,
        };
        staff.PasswordHash = _passwordHasher.HashPassword(staff, "staff123");

        var now = DateTime.UtcNow;
        var movies = new List<Movie>
        {
            new()
            {
                Id = 1,
                Title = "Đấu Trường Sao Hỏa",
                Genre = "Hành động",
                DurationMinutes = 125,
                DescriptionHtml = "<p>Bom tấn khoa học viễn tưởng dành cho suất chiếu tối.</p>",
                IsActive = true,
                CreatedAtUtc = now.AddDays(-6),
                UpdatedAtUtc = now.AddDays(-1),
            },
            new()
            {
                Id = 2,
                Title = "Mùa Hè Cuối Cùng",
                Genre = "Tình cảm",
                DurationMinutes = 102,
                DescriptionHtml = "<p>Phim tình cảm nhẹ nhàng phù hợp khung giờ trễ.</p>",
                IsActive = true,
                CreatedAtUtc = now.AddDays(-5),
                UpdatedAtUtc = now.AddDays(-2),
            },
            new()
            {
                Id = 3,
                Title = "Bí Ẩn Trong Đêm",
                Genre = "Kinh dị",
                DurationMinutes = 98,
                DescriptionHtml = "<p>Tác phẩm kinh dị được ưu tiên cho khung giờ tối.</p>",
                IsActive = true,
                CreatedAtUtc = now.AddDays(-4),
                UpdatedAtUtc = now.AddDays(-3),
            },
            new()
            {
                Id = 4,
                Title = "Quỹ Nhập Tràng",
                Genre = "Tâm lý",
                DurationMinutes = 110,
                DescriptionHtml = "<p>Bộ phim tâm lý tạo điểm nhấn cho cuối tuần.</p>",
                IsActive = true,
                CreatedAtUtc = now.AddDays(-3),
                UpdatedAtUtc = now.AddDays(-1),
            },
        };

        var rooms = new List<Room>
        {
            new()
            {
                Id = 1,
                Name = "Phòng 1",
                RowCount = 5,
                ColumnCount = 6,
                MaintenanceSeatCodes = ["A6"],
                IsActive = true,
                CreatedAtUtc = now.AddDays(-10),
                UpdatedAtUtc = now.AddDays(-2),
            },
            new()
            {
                Id = 2,
                Name = "Phòng 2",
                RowCount = 6,
                ColumnCount = 6,
                MaintenanceSeatCodes = ["F6"],
                IsActive = true,
                CreatedAtUtc = now.AddDays(-9),
                UpdatedAtUtc = now.AddDays(-2),
            },
        };

        var showtimes = new List<Showtime>
        {
            new()
            {
                Id = 1,
                MovieId = 1,
                RoomId = 1,
                StartAt = DateTime.Today.AddDays(1).AddHours(9.5),
                BasePrice = 95000,
                Status = ShowtimeStatus.OnSale,
                CreatedAtUtc = now.AddDays(-2),
                UpdatedAtUtc = now.AddDays(-1),
            },
            new()
            {
                Id = 2,
                MovieId = 2,
                RoomId = 2,
                StartAt = DateTime.Today.AddDays(1).AddHours(14),
                BasePrice = 85000,
                Status = ShowtimeStatus.OnSale,
                CreatedAtUtc = now.AddDays(-2),
                UpdatedAtUtc = now.AddDays(-1),
            },
            new()
            {
                Id = 3,
                MovieId = 3,
                RoomId = 1,
                StartAt = DateTime.Today.AddDays(2).AddHours(19.5),
                BasePrice = 105000,
                Status = ShowtimeStatus.Upcoming,
                CreatedAtUtc = now.AddDays(-1),
                UpdatedAtUtc = now.AddDays(-1),
            },
            new()
            {
                Id = 4,
                MovieId = 4,
                RoomId = 2,
                StartAt = DateTime.Today.AddDays(3).AddHours(20.5),
                BasePrice = 110000,
                Status = ShowtimeStatus.Upcoming,
                CreatedAtUtc = now.AddDays(-1),
                UpdatedAtUtc = now.AddHours(-12),
            },
        };

        var tickets = new List<Ticket>
        {
            new()
            {
                Id = 1,
                TicketCode = "CM-0001",
                ShowtimeId = 1,
                SeatCode = "A1",
                CustomerName = "Nguyễn Minh",
                PhoneNumber = "0901000001",
                PaymentMethod = PaymentMethod.Cash,
                Status = TicketStatus.Paid,
                SoldByUserId = 2,
                Amount = 95000,
                SoldAtUtc = now.AddHours(-10),
            },
            new()
            {
                Id = 2,
                TicketCode = "CM-0002",
                ShowtimeId = 1,
                SeatCode = "A2",
                CustomerName = "Trần Hà",
                PhoneNumber = "0901000002",
                PaymentMethod = PaymentMethod.Transfer,
                Status = TicketStatus.Paid,
                SoldByUserId = 2,
                Amount = 95000,
                SoldAtUtc = now.AddHours(-9),
            },
            new()
            {
                Id = 3,
                TicketCode = "CM-0003",
                ShowtimeId = 2,
                SeatCode = "B3",
                CustomerName = "Lê Phương",
                PhoneNumber = "0901000003",
                PaymentMethod = PaymentMethod.Cash,
                Status = TicketStatus.Paid,
                SoldByUserId = 2,
                Amount = 85000,
                SoldAtUtc = now.AddHours(-7),
            },
            new()
            {
                Id = 4,
                TicketCode = "CM-0004",
                ShowtimeId = 2,
                SeatCode = "C4",
                CustomerName = "Phú Khoa",
                PhoneNumber = "0901000004",
                PaymentMethod = PaymentMethod.Transfer,
                Status = TicketStatus.Cancelled,
                SoldByUserId = 2,
                Amount = 85000,
                SoldAtUtc = now.AddHours(-6),
            },
        };

        var logs = new List<ActivityLog>
        {
            new() { Id = 1, Module = "Phim", Action = "Khởi tạo", Description = "Đã tạo dữ liệu phim mẫu.", ActorName = DefaultSystemActorName, CreatedAtUtc = now.AddDays(-3) },
            new() { Id = 2, Module = "Phòng", Action = "Khởi tạo", Description = "Đã tạo dữ liệu phòng mẫu.", ActorName = DefaultSystemActorName, CreatedAtUtc = now.AddDays(-3) },
            new() { Id = 3, Module = "Lịch chiếu", Action = "Khởi tạo", Description = "Đã tạo dữ liệu lịch chiếu mẫu.", ActorName = DefaultSystemActorName, CreatedAtUtc = now.AddDays(-2) },
            new() { Id = 4, Module = "Vé", Action = "Khởi tạo", Description = "Đã tạo dữ liệu vé mẫu.", ActorName = DefaultSystemActorName, CreatedAtUtc = now.AddDays(-1) },
        };

        return new AppState
        {
            NextMovieId = movies.Max(item => item.Id) + 1,
            NextRoomId = rooms.Max(item => item.Id) + 1,
            NextShowtimeId = showtimes.Max(item => item.Id) + 1,
            NextTicketId = tickets.Max(item => item.Id) + 1,
            NextLogId = logs.Max(item => item.Id) + 1,
            Users = [admin, staff],
            Movies = movies,
            Rooms = rooms,
            Showtimes = showtimes,
            Tickets = tickets,
            ActivityLogs = logs,
        };
    }

    private bool NormalizeStateUnsafe(AppState state)
    {
        var changed = false;

        state.Users ??= [];
        state.Movies ??= [];
        state.Rooms ??= [];
        state.Showtimes ??= [];
        state.Tickets ??= [];
        state.ActivityLogs ??= [];

        changed |= RepairLegacyTextStateUnsafe(state);

        if (state.Users.Count == 0 || state.Movies.Count == 0)
        {
            var seeded = CreateSeedState();
            state.NextMovieId = seeded.NextMovieId;
            state.NextRoomId = seeded.NextRoomId;
            state.NextShowtimeId = seeded.NextShowtimeId;
            state.NextTicketId = seeded.NextTicketId;
            state.NextLogId = seeded.NextLogId;
            state.Users = seeded.Users;
            state.Movies = seeded.Movies;
            state.Rooms = seeded.Rooms;
            state.Showtimes = seeded.Showtimes;
            state.Tickets = seeded.Tickets;
            state.ActivityLogs = seeded.ActivityLogs;
            return true;
        }

        changed |= EnsureCoreAccountsUnsafe(state);
        changed |= EnsureOperationalSeedDataUnsafe(state);
        RefreshNextIdsUnsafe(state, ref changed);
        return changed;
    }

    private static bool RepairLegacyTextStateUnsafe(AppState state)
    {
        var changed = false;

        foreach (var user in state.Users)
        {
            changed |= RepairLegacyText(user.FullName, sanitized => user.FullName = sanitized);
            changed |= RepairLegacyText(user.Username, sanitized => user.Username = sanitized);
            if (user.Role == AppRole.Staff &&
                (string.Equals(user.FullName, LegacyGenericStaffFullName, StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(user.FullName, "Viêm Đế", StringComparison.OrdinalIgnoreCase)))
            {
                user.FullName = DefaultStaffFullName;
                changed = true;
            }
        }

        foreach (var movie in state.Movies)
        {
            changed |= RepairLegacyText(movie.Title, sanitized => movie.Title = sanitized);
            changed |= RepairLegacyText(movie.Genre, sanitized => movie.Genre = sanitized);
            changed |= RepairLegacyText(movie.DescriptionHtml, sanitized => movie.DescriptionHtml = sanitized);
            if (!string.IsNullOrWhiteSpace(movie.PosterPath))
            {
                changed |= RepairLegacyText(movie.PosterPath, sanitized => movie.PosterPath = sanitized);
            }
        }

        foreach (var room in state.Rooms)
        {
            changed |= RepairLegacyText(room.Name, sanitized => room.Name = sanitized);
            for (var index = 0; index < room.MaintenanceSeatCodes.Count; index++)
            {
                var seatCode = room.MaintenanceSeatCodes[index];
                if (string.IsNullOrWhiteSpace(seatCode))
                {
                    continue;
                }

                var sanitized = SanitizeLegacyText(seatCode).ToUpperInvariant();
                if (!string.Equals(seatCode, sanitized, StringComparison.Ordinal))
                {
                    room.MaintenanceSeatCodes[index] = sanitized;
                    changed = true;
                }
            }
        }

        foreach (var ticket in state.Tickets)
        {
            changed |= RepairLegacyText(ticket.TicketCode, sanitized => ticket.TicketCode = sanitized);
            changed |= RepairLegacyText(ticket.SeatCode, sanitized => ticket.SeatCode = sanitized);
            changed |= RepairLegacyText(ticket.CustomerName, sanitized => ticket.CustomerName = sanitized);
            changed |= RepairLegacyText(ticket.PhoneNumber, sanitized => ticket.PhoneNumber = sanitized);
            if (!string.IsNullOrWhiteSpace(ticket.CustomerEmail))
            {
                changed |= RepairLegacyText(ticket.CustomerEmail, sanitized => ticket.CustomerEmail = sanitized);
            }
        }

        foreach (var log in state.ActivityLogs)
        {
            changed |= RepairLegacyText(log.Module, sanitized => log.Module = sanitized);
            changed |= RepairLegacyText(log.Action, sanitized => log.Action = sanitized);
            changed |= RepairLegacyText(log.Description, sanitized => log.Description = sanitized);
            changed |= RepairLegacyText(log.ActorName, sanitized => log.ActorName = sanitized);
            if (string.Equals(log.Action, "Seed", StringComparison.OrdinalIgnoreCase))
            {
                log.Action = "Khởi tạo";
                changed = true;
            }

            if (string.Equals(log.ActorName, "System", StringComparison.OrdinalIgnoreCase))
            {
                log.ActorName = DefaultSystemActorName;
                changed = true;
            }

            if (string.Equals(log.ActorName, LegacyGenericStaffFullName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(log.ActorName, "Viêm Đế", StringComparison.OrdinalIgnoreCase))
            {
                log.ActorName = state.Users
                    .FirstOrDefault(user => user.Role == AppRole.Staff && user.IsActive)?.FullName
                    ?? DefaultStaffFullName;
                changed = true;
            }
        }

        return changed;
    }

    private static bool RepairLegacyText(string? value, Action<string> assign)
    {
        var sanitized = SanitizeLegacyText(value);
        if (string.Equals(value, sanitized, StringComparison.Ordinal))
        {
            return false;
        }

        assign(sanitized);
        return true;
    }

    private static string SanitizeLegacyText(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value ?? string.Empty;
        }

        var sanitized = value;
        foreach (var (broken, fixedText) in LegacyTextReplacements)
        {
            sanitized = sanitized.Replace(broken, fixedText, StringComparison.Ordinal);
        }

        return sanitized;
    }

    private bool EnsureCoreAccountsUnsafe(AppState state)
    {
        var changed = false;

        var admin = state.Users.FirstOrDefault(user => user.Username.Equals("admin", StringComparison.OrdinalIgnoreCase));
        if (admin is null)
        {
            admin = new UserAccount
            {
                Id = state.Users.Count == 0 ? 1 : state.Users.Max(item => item.Id) + 1,
                FullName = "Quản trị viên CinemaMini",
                Username = "admin",
                Role = AppRole.Admin,
                IsActive = true,
            };
            admin.PasswordHash = _passwordHasher.HashPassword(admin, "admin123");
            state.Users.Add(admin);
            changed = true;
        }

        var staff = state.Users.FirstOrDefault(user => user.Username.Equals("staff01", StringComparison.OrdinalIgnoreCase));
        if (staff is null)
        {
            staff = new UserAccount
            {
                Id = state.Users.Max(item => item.Id) + 1,
                FullName = DefaultStaffFullName,
                Username = "staff01",
                Role = AppRole.Staff,
                IsActive = true,
            };
            staff.PasswordHash = _passwordHasher.HashPassword(staff, "staff123");
            state.Users.Add(staff);
            changed = true;
        }
        else if (string.Equals(staff.FullName, LegacyGenericStaffFullName, StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(staff.FullName, "Viêm Đế", StringComparison.OrdinalIgnoreCase))
        {
            staff.FullName = DefaultStaffFullName;
            changed = true;
        }

        return changed;
    }

    private bool EnsureOperationalSeedDataUnsafe(AppState state)
    {
        var changed = false;
        var now = DateTime.UtcNow;
        var staff = state.Users.First(user => user.Role == AppRole.Staff);

        if (state.Rooms.Count == 0)
        {
            state.Rooms.AddRange(new[]
            {
                new Room
                {
                    Id = 1,
                    Name = "Phòng 1",
                    RowCount = 5,
                    ColumnCount = 6,
                    MaintenanceSeatCodes = ["A6"],
                    IsActive = true,
                    CreatedAtUtc = now.AddDays(-10),
                    UpdatedAtUtc = now.AddDays(-2),
                },
                new Room
                {
                    Id = 2,
                    Name = "Phòng 2",
                    RowCount = 6,
                    ColumnCount = 6,
                    MaintenanceSeatCodes = ["F6"],
                    IsActive = true,
                    CreatedAtUtc = now.AddDays(-9),
                    UpdatedAtUtc = now.AddDays(-2),
                },
            });
            changed = true;
        }

        if (state.Showtimes.Count == 0)
        {
            var movieIds = state.Movies.OrderBy(movie => movie.Id).Select(movie => movie.Id).ToList();
            var roomIds = state.Rooms.OrderBy(room => room.Id).Select(room => room.Id).ToList();

            if (movieIds.Count > 0 && roomIds.Count > 0)
            {
                state.Showtimes.AddRange(new[]
                {
                    new Showtime
                    {
                        Id = 1,
                        MovieId = movieIds[0],
                        RoomId = roomIds[0],
                        StartAt = DateTime.Today.AddDays(1).AddHours(9.5),
                        BasePrice = 95000,
                        Status = ShowtimeStatus.OnSale,
                        CreatedAtUtc = now.AddDays(-2),
                        UpdatedAtUtc = now.AddDays(-1),
                    },
                    new Showtime
                    {
                        Id = 2,
                        MovieId = movieIds[Math.Min(1, movieIds.Count - 1)],
                        RoomId = roomIds[Math.Min(1, roomIds.Count - 1)],
                        StartAt = DateTime.Today.AddDays(1).AddHours(14),
                        BasePrice = 85000,
                        Status = ShowtimeStatus.OnSale,
                        CreatedAtUtc = now.AddDays(-2),
                        UpdatedAtUtc = now.AddDays(-1),
                    },
                    new Showtime
                    {
                        Id = 3,
                        MovieId = movieIds[Math.Min(2, movieIds.Count - 1)],
                        RoomId = roomIds[0],
                        StartAt = DateTime.Today.AddDays(2).AddHours(19.5),
                        BasePrice = 105000,
                        Status = ShowtimeStatus.Upcoming,
                        CreatedAtUtc = now.AddDays(-1),
                        UpdatedAtUtc = now.AddDays(-1),
                    },
                });
                changed = true;
            }
        }

        if (state.Tickets.Count == 0 && state.Showtimes.Count > 0)
        {
            state.Tickets.AddRange(new[]
            {
                new Ticket
                {
                    Id = 1,
                    TicketCode = "CM-0001",
                    ShowtimeId = state.Showtimes[0].Id,
                    SeatCode = "A1",
                    CustomerName = "Nguyễn Minh",
                    PhoneNumber = "0901000001",
                    PaymentMethod = PaymentMethod.Cash,
                    Status = TicketStatus.Paid,
                    SoldByUserId = staff.Id,
                    Amount = state.Showtimes[0].BasePrice,
                    SoldAtUtc = now.AddHours(-10),
                },
                new Ticket
                {
                    Id = 2,
                    TicketCode = "CM-0002",
                    ShowtimeId = state.Showtimes[0].Id,
                    SeatCode = "A2",
                    CustomerName = "Trần Hà",
                    PhoneNumber = "0901000002",
                    PaymentMethod = PaymentMethod.Transfer,
                    Status = TicketStatus.Paid,
                    SoldByUserId = staff.Id,
                    Amount = state.Showtimes[0].BasePrice,
                    SoldAtUtc = now.AddHours(-8),
                },
            });
            changed = true;
        }

        if (state.ActivityLogs.Count == 0)
        {
            state.ActivityLogs.Add(new ActivityLog
            {
                Id = 1,
                Module = "Khởi tạo",
                Action = "Khởi tạo",
                Description = "Đã tạo dữ liệu mẫu ban đầu cho hệ thống.",
                ActorName = DefaultSystemActorName,
                CreatedAtUtc = now.AddDays(-1),
            });
            changed = true;
        }

        return changed;
    }

    private void RefreshNextIdsUnsafe(AppState state, ref bool changed)
    {
        var nextMovieId = state.Movies.Count == 0 ? 1 : state.Movies.Max(item => item.Id) + 1;
        var nextRoomId = state.Rooms.Count == 0 ? 1 : state.Rooms.Max(item => item.Id) + 1;
        var nextShowtimeId = state.Showtimes.Count == 0 ? 1 : state.Showtimes.Max(item => item.Id) + 1;
        var nextTicketId = state.Tickets.Count == 0 ? 1 : state.Tickets.Max(item => item.Id) + 1;
        var nextLogId = state.ActivityLogs.Count == 0 ? 1 : state.ActivityLogs.Max(item => item.Id) + 1;

        if (state.NextMovieId != nextMovieId)
        {
            state.NextMovieId = nextMovieId;
            changed = true;
        }

        if (state.NextRoomId != nextRoomId)
        {
            state.NextRoomId = nextRoomId;
            changed = true;
        }

        if (state.NextShowtimeId != nextShowtimeId)
        {
            state.NextShowtimeId = nextShowtimeId;
            changed = true;
        }

        if (state.NextTicketId != nextTicketId)
        {
            state.NextTicketId = nextTicketId;
            changed = true;
        }

        if (state.NextLogId != nextLogId)
        {
            state.NextLogId = nextLogId;
            changed = true;
        }
    }

    private ShowtimeFormPageViewModel BuildShowtimePageUnsafe(AppState state, ShowtimeFormViewModel form, bool isEdit, Showtime? current)
    {
        return new ShowtimeFormPageViewModel
        {
            ShowtimeId = current?.Id,
            Form = form,
            IsEdit = isEdit,
            LockCoreFields = current?.Status != ShowtimeStatus.Upcoming,
            CurrentStatusText = current is null ? GetShowtimeStatusLabel(ParseShowtimeStatus(form.Status)) : GetShowtimeStatusLabel(current.Status),
            MovieOptions = state.Movies
                .OrderBy(movie => movie.Title)
                .Select(movie => new SelectListItem(movie.Title, movie.Id.ToString(), movie.Id == form.MovieId))
                .ToList(),
            RoomOptions = state.Rooms
                .OrderBy(room => room.Name)
                .Select(room => new SelectListItem(room.Name, room.Id.ToString(), room.Id == form.RoomId))
                .ToList(),
        };
    }

    private StaffShowtimeOptionViewModel MapStaffShowtimeUnsafe(AppState state, Showtime showtime)
    {
        var movie = state.Movies.FirstOrDefault(item => item.Id == showtime.MovieId);
        var room = state.Rooms.FirstOrDefault(item => item.Id == showtime.RoomId);

        return new StaffShowtimeOptionViewModel
        {
            Id = showtime.Id,
            MovieTitle = movie?.Title ?? "Không xác định",
            RoomName = room?.Name ?? "Không xác định",
            StartAt = showtime.StartAt,
            BasePrice = showtime.BasePrice,
            StatusText = GetShowtimeStatusLabel(showtime.Status),
            CanSell = showtime.Status == ShowtimeStatus.OnSale,
        };
    }

    private IReadOnlyList<StaffSeatRowViewModel> BuildSeatRowsUnsafe(AppState state, Showtime showtime, IReadOnlyCollection<string>? selectedSeatCodes)
    {
        var room = state.Rooms.First(roomItem => roomItem.Id == showtime.RoomId);
        var soldSeats = state.Tickets
            .Where(ticket => ticket.ShowtimeId == showtime.Id && ticket.Status == TicketStatus.Paid)
            .Select(ticket => ticket.SeatCode)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var maintenanceSeats = room.MaintenanceSeatCodes.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var selectedSet = (selectedSeatCodes ?? [])
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .Select(code => code.Trim().ToUpperInvariant())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var rows = new List<StaffSeatRowViewModel>();
        for (var row = 0; row < room.RowCount; row++)
        {
            var rowLabel = ((char)('A' + row)).ToString();
            var seats = new List<StaffSeatItemViewModel>();
            for (var col = 1; col <= room.ColumnCount; col++)
            {
                var seatCode = $"{rowLabel}{col}";
                seats.Add(new StaffSeatItemViewModel
                {
                    SeatCode = seatCode,
                    IsSold = soldSeats.Contains(seatCode),
                    IsMaintenance = maintenanceSeats.Contains(seatCode),
                    IsSelected = selectedSet.Contains(seatCode),
                });
            }

            rows.Add(new StaffSeatRowViewModel
            {
                RowLabel = rowLabel,
                Seats = seats,
            });
        }

        return rows;
    }

    private TicketListItemViewModel MapTicketUnsafe(AppState state, Ticket ticket)
    {
        var showtime = state.Showtimes.FirstOrDefault(item => item.Id == ticket.ShowtimeId);
        var movie = showtime is null ? null : state.Movies.FirstOrDefault(item => item.Id == showtime.MovieId);
        var room = showtime is null ? null : state.Rooms.FirstOrDefault(item => item.Id == showtime.RoomId);
        var staff = state.Users.FirstOrDefault(item => item.Id == ticket.SoldByUserId);

        return new TicketListItemViewModel
        {
            Id = ticket.Id,
            TicketCode = ticket.TicketCode,
            MovieTitle = movie?.Title ?? "Không xác định",
            RoomName = room?.Name ?? "Không xác định",
            StartAt = showtime?.StartAt ?? DateTime.MinValue,
            SeatCode = ticket.SeatCode,
            CustomerName = ticket.CustomerName,
            PhoneNumber = ticket.PhoneNumber,
            PaymentMethodText = GetPaymentMethodLabel(ticket.PaymentMethod),
            StatusText = GetTicketStatusLabel(ticket.Status),
            Amount = ticket.Amount,
            SoldByName = staff?.FullName ?? "Không xác định",
            SoldAtUtc = ticket.SoldAtUtc,
            CanCancel = ticket.Status == TicketStatus.Paid,
        };
    }

    private (bool Success, string? ErrorMessage) ValidateShowtimeUnsafe(
        AppState state,
        ShowtimeFormViewModel form,
        int? currentId,
        ShowtimeFormViewModel? original)
    {
        var movie = state.Movies.FirstOrDefault(item => item.Id == form.MovieId);
        if (movie is null)
        {
            return (false, "Phim không tồn tại.");
        }

        var room = state.Rooms.FirstOrDefault(item => item.Id == form.RoomId);
        if (room is null)
        {
            return (false, "Phòng không tồn tại.");
        }

        if (original is not null &&
            ParseShowtimeStatus(original.Status) != ShowtimeStatus.Upcoming &&
            (original.MovieId != form.MovieId ||
             original.RoomId != form.RoomId ||
             original.StartAt != form.StartAt ||
             original.BasePrice != form.BasePrice))
        {
            return (false, "Chỉ lịch chiếu ở trạng thái Sắp chiếu mới được sửa phim, phòng, ngày giờ và giá vé.");
        }

        var scheduleStart = original is not null && ParseShowtimeStatus(original.Status) != ShowtimeStatus.Upcoming ? original.StartAt : form.StartAt;
        var scheduleRoomId = original is not null && ParseShowtimeStatus(original.Status) != ShowtimeStatus.Upcoming ? original.RoomId : form.RoomId;
        var scheduleMovieId = original is not null && ParseShowtimeStatus(original.Status) != ShowtimeStatus.Upcoming ? original.MovieId : form.MovieId;
        var scheduleMovie = state.Movies.First(item => item.Id == scheduleMovieId);

        var newStart = scheduleStart;
        var newEnd = newStart.AddMinutes(scheduleMovie.DurationMinutes + CleanupMinutes);

        var overlap = state.Showtimes
            .Where(showtime => showtime.RoomId == scheduleRoomId && showtime.Id != currentId)
            .Any(showtime =>
            {
                var existingMovie = state.Movies.FirstOrDefault(item => item.Id == showtime.MovieId);
                if (existingMovie is null)
                {
                    return false;
                }

                var existingStart = showtime.StartAt;
                var existingEnd = existingStart.AddMinutes(existingMovie.DurationMinutes + CleanupMinutes);
                return newStart < existingEnd && existingStart < newEnd;
            });

        if (overlap)
        {
            return (false, "Lịch chiếu bị trùng giờ với một suất khác trong cùng phòng. Hệ thống đã tính thêm 15 phút dọn phòng.");
        }

        return (true, null);
    }

    private static IEnumerable<string> NormalizeSeatCodes(string input, int rowCount, int columnCount)
    {
        var validCodes = BuildSeatCodes(rowCount, columnCount).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return input
            .Split([',', ';', '\n', '\r', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(code => code.ToUpperInvariant())
            .Where(code => validCodes.Contains(code))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(code => code);
    }

    private static IReadOnlyList<string> BuildSeatCodes(int rowCount, int columnCount)
    {
        var codes = new List<string>(rowCount * columnCount);
        for (var row = 0; row < rowCount; row++)
        {
            var prefix = (char)('A' + row);
            for (var column = 1; column <= columnCount; column++)
            {
                codes.Add($"{prefix}{column}");
            }
        }

        return codes;
    }

    private static ShowtimeStatus ParseShowtimeStatus(string? status)
    {
        return Enum.TryParse<ShowtimeStatus>(status, true, out var parsed) ? parsed : ShowtimeStatus.Upcoming;
    }

    private static void AddLogUnsafe(AppState state, string module, string action, string description, string actorName)
    {
        state.ActivityLogs.Add(new ActivityLog
        {
            Id = state.NextLogId++,
            Module = module,
            Action = action,
            Description = description,
            ActorName = actorName,
            CreatedAtUtc = DateTime.UtcNow,
        });
    }

    private static string GetShowtimeStatusLabel(ShowtimeStatus status)
    {
        return status switch
        {
            ShowtimeStatus.OnSale => "Mở bán",
            ShowtimeStatus.Closed => "Đã đóng",
            _ => "Sắp chiếu",
        };
    }

    private static string GetTicketStatusLabel(TicketStatus status)
    {
        return status switch
        {
            TicketStatus.Cancelled => "Đã hủy",
            _ => "Đã thanh toán",
        };
    }

    private static string GetPaymentMethodLabel(PaymentMethod method)
    {
        return method switch
        {
            PaymentMethod.Transfer => "Chuyển khoản",
            _ => "Tiền mặt",
        };
    }

    private static string DescribeShowtimeLabel(AppState state, Showtime showtime)
    {
        var movie = state.Movies.FirstOrDefault(item => item.Id == showtime.MovieId)?.Title ?? "Không xác định";
        var room = state.Rooms.FirstOrDefault(item => item.Id == showtime.RoomId)?.Name ?? "Không xác định";
        return $"{movie} - {room} - {showtime.StartAt:dd/MM/yyyy HH:mm}";
    }

    private static string GenerateTicketCodeUnsafe(AppState state)
    {
        string code;
        do
        {
            code = $"VE{DateTime.Now:ddHHmm}{Random.Shared.Next(100, 999)}{state.NextTicketId:000}";
        }
        while (state.Tickets.Any(ticket => ticket.TicketCode.Equals(code, StringComparison.OrdinalIgnoreCase)));

        return code;
    }

    private List<Movie> LoadMoviesUnsafe(AppState state)
    {
        if (!_movieCatalogStore.IsEnabled)
        {
            return state.Movies;
        }

        var movies = _movieCatalogStore.GetAll().ToList();
        if (movies.Count == 0)
        {
            _movieCatalogStore.Sync(state.Movies);
            return state.Movies;
        }

        return movies;
    }

    private void SyncMoviesUnsafe(AppState state)
    {
        if (!_movieCatalogStore.IsEnabled)
        {
            return;
        }

        _movieCatalogStore.Sync(state.Movies);
    }

    private List<UserAccount> LoadUsersUnsafe(AppState state)
    {
        if (!_userCatalogStore.IsEnabled)
        {
            return state.Users;
        }

        var users = _userCatalogStore.GetAll().ToList();
        if (users.Count == 0)
        {
            _userCatalogStore.Sync(state.Users);
            return state.Users;
        }

        return users;
    }

    private void SyncUsersUnsafe(AppState state)
    {
        if (!_userCatalogStore.IsEnabled)
        {
            return;
        }

        _userCatalogStore.Sync(state.Users);
    }

    private List<Room> LoadRoomsUnsafe(AppState state)
    {
        if (!_roomCatalogStore.IsEnabled)
        {
            return state.Rooms;
        }

        var rooms = _roomCatalogStore.GetAll().ToList();
        if (rooms.Count == 0)
        {
            _roomCatalogStore.Sync(state.Rooms);
            return state.Rooms;
        }

        return rooms;
    }

    private void SyncRoomsUnsafe(AppState state)
    {
        if (!_roomCatalogStore.IsEnabled)
        {
            return;
        }

        _roomCatalogStore.Sync(state.Rooms);
    }

    private List<Showtime> LoadShowtimesUnsafe(AppState state)
    {
        if (!_showtimeCatalogStore.IsEnabled)
        {
            return state.Showtimes;
        }

        var showtimes = _showtimeCatalogStore.GetAll().ToList();
        if (showtimes.Count == 0)
        {
            _showtimeCatalogStore.Sync(state.Showtimes);
            return state.Showtimes;
        }

        return showtimes;
    }

    private void SyncShowtimesUnsafe(AppState state)
    {
        if (!_showtimeCatalogStore.IsEnabled)
        {
            return;
        }

        _showtimeCatalogStore.Sync(state.Showtimes);
    }

    private List<Ticket> LoadTicketsUnsafe(AppState state)
    {
        if (!_ticketCatalogStore.IsEnabled)
        {
            return state.Tickets;
        }

        var tickets = _ticketCatalogStore.GetAll().ToList();
        if (tickets.Count == 0)
        {
            _ticketCatalogStore.Sync(state);
            return state.Tickets;
        }

        return tickets;
    }

    private void SyncTicketsUnsafe(AppState state)
    {
        if (!_ticketCatalogStore.IsEnabled)
        {
            return;
        }

        _ticketCatalogStore.Sync(state);
    }

    private AppState LoadStateUnsafe()
    {
        var state = _appStateStore.Load() ?? CreateSeedState();
        state.Users = LoadUsersUnsafe(state);
        state.Movies = LoadMoviesUnsafe(state);
        state.Rooms = LoadRoomsUnsafe(state);
        state.Showtimes = LoadShowtimesUnsafe(state);
        state.Tickets = LoadTicketsUnsafe(state);
        var nextIdChanged = false;
        RefreshNextIdsUnsafe(state, ref nextIdChanged);
        return state;
    }

    private void SaveStateUnsafe(AppState state)
    {
        _appStateStore.Save(state);
    }
}


