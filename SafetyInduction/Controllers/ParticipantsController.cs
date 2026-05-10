using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SafetyInduction.Data;
using SafetyInduction.Models;

namespace SafetyInduction.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ParticipantsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ParticipantsController(AppDbContext context)
        {
            _context = context;
        }

        // Endpoint POST: api/Participants/Login
        [HttpPost("Login")]
        public async Task<ActionResult<object>> Login([FromBody] ParticipantLoginDto request)
        {
            // 1. Cari peserta di database berdasarkan NIK
            var participant = await _context.Participants
                .FirstOrDefaultAsync(p => p.Nik == request.Nik);

            // 2. Kalau NIK belum ada, daftarkan sebagai peserta baru
            if (participant == null)
            {
                participant = new Participant
                {
                    Nik = request.Nik,
                    FullName = request.FullName
                };
                _context.Participants.Add(participant);
                await _context.SaveChangesAsync();
            }
            else
            {
                // NIK ada tapi nama beda
                if (participant.FullName.ToLower().Trim() != request.FullName.ToLower().Trim())
                {
                    return Unauthorized(new { Message = "Nama dan NIK tidak sesuai!" });
                }
            }

            // 3. Siapkan "Buku Catatan" (MaterialProgress) untuk peserta ini
            var allMaterials = await _context.Materials.ToListAsync();

            var existingProgress = await _context.MaterialProgresses
                .Where(mp => mp.ParticipantId == participant.Id)
                .Select(mp => mp.MaterialId)
                .ToListAsync();

            // Cek satu per satu, kalau ada materi baru yang belum masuk ke catatan dia, tambahkan!
            foreach (var material in allMaterials)
            {
                if (!existingProgress.Contains(material.Id))
                {
                    _context.MaterialProgresses.Add(new MaterialProgress
                    {
                        ParticipantId = participant.Id,
                        MaterialId = material.Id,
                        IsCompleted = false // Belum dicentang
                    });
                }
            }

            // Simpan progres materi ke database
            await _context.SaveChangesAsync();

            // 4. Kembalikan respons sukses ke frontend
            return Ok(new
            {
                Message = "Login berhasil!",
                ParticipantId = participant.Id,
                FullName = participant.FullName
            });
        }
        // Endpoint GET: api/Participants/{participantId}/Progress
        [HttpGet("{participantId}/Progress")]
        public async Task<ActionResult<object>> GetParticipantProgress(Guid participantId)
        {
            // Cek materi baru yang belum ada progressnya
            var allMaterials = await _context.Materials.ToListAsync();
            var existingProgress = await _context.MaterialProgresses
                .Where(mp => mp.ParticipantId == participantId)
                .Select(mp => mp.MaterialId)
                .ToListAsync();

            foreach (var material in allMaterials)
            {
                if (!existingProgress.Contains(material.Id))
                {
                    _context.MaterialProgresses.Add(new MaterialProgress
                    {
                        ParticipantId = participantId,
                        MaterialId = material.Id,
                        IsCompleted = false
                    });
                }
            }
            await _context.SaveChangesAsync();

            // Ambil progress seperti biasa
            var progressInfo = await _context.MaterialProgresses
                .Include(mp => mp.Material)
                .Where(mp => mp.ParticipantId == participantId)
                .OrderBy(mp => mp.Material!.OrderIndex)
                .Select(mp => new
                {
                    ProgressId = mp.Id,
                    MaterialId = mp.MaterialId,
                    Title = mp.Material!.Title,
                    Type = mp.Material.Type,
                    FileUrl = mp.Material.FileUrl,
                    IsCompleted = mp.IsCompleted
                })
                .ToListAsync();

            if (!progressInfo.Any())
                return NotFound(new { Message = "Progres materi tidak ditemukan." });

            return Ok(progressInfo);
        }

        // Endpoint PUT: api/Participants/Progress/{progressId}/Complete
        [HttpPut("Progress/{progressId}/Complete")]
        public async Task<IActionResult> CompleteMaterial(Guid progressId)
        {
            // 1. Cari data catatan progres berdasarkan ID progres-nya
            var progress = await _context.MaterialProgresses.FindAsync(progressId);

            if (progress == null)
            {
                return NotFound(new { Message = "Data progres tidak ditemukan." });
            }

            // 2. Ubah status menjadi selesai
            progress.IsCompleted = true;
            progress.CompletedAt = DateTime.UtcNow; // Menyimpan waktu saat diklik selesai

            // 3. Simpan perubahan ke database
            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Materi berhasil ditandai selesai!",
                ProgressId = progressId
            });
        }

        // Endpoint GET: api/Participants/{id}/Summary
        [HttpGet("{id}/Summary")]
        public async Task<ActionResult<object>> GetParticipantSummary(Guid id)
        {
            // 1. Cek apakah pesertanya ada
            var participant = await _context.Participants.FindAsync(id);
            if (participant == null)
            {
                return NotFound(new { Message = "Peserta tidak ditemukan." });
            }

            // 2. Tarik data progres materi
            var materialsProgress = await _context.MaterialProgresses
                .Where(mp => mp.ParticipantId == id)
                .ToListAsync(); 

            int totalMaterials = materialsProgress.Count;
            int completedMaterials = materialsProgress.Count(mp => mp.IsCompleted);

            // Hitung persentase (cegah pembagian dengan nol)
            int progressPercentage = totalMaterials == 0
                ? 0
                : (int)Math.Round((double)completedMaterials / totalMaterials * 100);

            // 3. Tarik nilai kuis terakhir yang dikerjakan peserta
            var latestQuizResult = await _context.QuizAttempts
                .Where(qr => qr.ParticipantId == id)
                .OrderByDescending(qr => qr.SubmittedAt)
                .FirstOrDefaultAsync();

            int finalScore = latestQuizResult?.Score ?? 0;
            bool isPassed = progressPercentage == 100 && finalScore >= 70;

            // Kembalikan semua data dalam satu paket rapi
            return Ok(new
            {
                FullName = participant.FullName,
                Nik = participant.Nik,
                MaterialProgress = new
                {
                    Total = totalMaterials,
                    Completed = completedMaterials,
                    Percentage = progressPercentage
                },
                QuizScore = latestQuizResult?.Score, // Bisa null kalau belum pernah kuis
                StatusKelulusan = isPassed ? "LULUS" : "BELUM LULUS"
            });
        }

        // GET: api/Participants/{participantId}/Status
        [HttpGet("{participantId}/Status")]
        public async Task<ActionResult<object>> GetStatus(Guid participantId)
        {
            var sudahLulus = await _context.QuizAttempts
                .AnyAsync(a => a.ParticipantId == participantId && a.IsPassed);

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var todayAttempts = await _context.QuizAttempts
                .CountAsync(a => a.ParticipantId == participantId
                           && a.AttemptDate == today);

            var lastAttempt = await _context.QuizAttempts
                .Where(a => a.ParticipantId == participantId)
                .OrderByDescending(a => a.SubmittedAt)
                .FirstOrDefaultAsync();

            return Ok(new
            {
                IsPassed = sudahLulus,
                TodayAttempts = todayAttempts,
                RemainingAttempts = Math.Max(0, 3 - todayAttempts),
                LastScore = lastAttempt?.Score,
                LastAttemptId = lastAttempt?.Id
            });
        }
    }

    // Class pembantu (DTO) agar rapi saat menerima data dari frontend
    public class ParticipantLoginDto
    {
        public string Nik { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
    }
}