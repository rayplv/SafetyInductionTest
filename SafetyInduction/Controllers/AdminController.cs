using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SafetyInduction.Data;
using SafetyInduction.Models;

namespace SafetyInduction.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AdminController : ControllerBase
    {
        private readonly AppDbContext _context;

        public AdminController(AppDbContext context)
        {
            _context = context;
        }

        // POST: api/Admin/Login
        [HttpPost("Login")]
        public async Task<ActionResult<object>> Login([FromBody] AdminLoginDto request)
        {
            var admin = await _context.Admins
                .FirstOrDefaultAsync(a => a.Username == request.Username);

            if (admin == null || admin.PasswordHash != request.Password)
                return Unauthorized(new { Message = "Username atau password salah!" });

            return Ok(new
            {
                Message = "Login berhasil!",
                AdminId = admin.Id,
                Username = admin.Username
            });
        }

        // GET: api/Admin/Dashboard
        [HttpGet("Dashboard")]
        public async Task<ActionResult<object>> GetDashboardStats()
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var totalTesHariIni = await _context.QuizAttempts
                .CountAsync(a => a.AttemptDate == today);

            var totalLulus = await _context.QuizAttempts
                .CountAsync(a => a.AttemptDate == today && a.IsPassed);

            var totalTidakLulus = totalTesHariIni - totalLulus;

            double persenLulus = totalTesHariIni == 0 ? 0 :
                Math.Round((double)totalLulus / totalTesHariIni * 100, 1);

            double persenTidakLulus = totalTesHariIni == 0 ? 0 :
                Math.Round(100 - persenLulus, 1);

            var aktivitasTerbaru = await _context.QuizAttempts
                .Include(a => a.Participant)
                .OrderByDescending(a => a.SubmittedAt)
                .Take(6)
                .Select(a => new
                {
                    Nama = a.Participant!.FullName,
                    Nik = a.Participant.Nik,
                    Nilai = a.Score,
                    Status = a.IsPassed ? "Lulus" : "Tidak Lulus",
                    Waktu = a.SubmittedAt
                })
                .ToListAsync();

            return Ok(new
            {
                TotalTesHariIni = totalTesHariIni,
                TotalLulus = totalLulus,
                TotalTidakLulus = totalTidakLulus,
                PersenLulus = persenLulus,
                PersenTidakLulus = persenTidakLulus,
                AktivitasTerbaru = aktivitasTerbaru
            });
        }

        // GET: api/Admin/Results
        [HttpGet("Results")]
        public async Task<ActionResult<object>> GetAllResults(
            [FromQuery] string? search = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10)
        {
            var query = _context.QuizAttempts
                .Include(a => a.Participant)
                .AsQueryable();

            // Filter search by nama atau NIK
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(a =>
                    a.Participant!.FullName.ToLower().Contains(search.ToLower()) ||
                    a.Participant.Nik.Contains(search));
            }

            var total = await query.CountAsync();

            var results = await query
                .OrderByDescending(a => a.SubmittedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(a => new
                {
                    Id = a.Id,
                    Nama = a.Participant!.FullName,
                    Nik = a.Participant.Nik,
                    Nilai = a.Score,
                    Status = a.IsPassed ? "Lulus" : "Tidak Lulus",
                    Waktu = a.SubmittedAt,
                    AttemptNumber = a.AttemptNumber
                })
                .ToListAsync();

            return Ok(new
            {
                Data = results,
                Total = total,
                Page = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling((double)total / pageSize)
            });
        }
    }

    public class AdminLoginDto
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}