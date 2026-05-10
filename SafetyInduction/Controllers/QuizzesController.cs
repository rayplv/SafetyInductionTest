using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SafetyInduction.Data;
using SafetyInduction.Models;

namespace SafetyInduction.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class QuizzesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public QuizzesController(AppDbContext context)
        {
            _context = context;
        }

        [HttpPost("Question")]
        public async Task<ActionResult> AddQuestion([FromBody] QuestionInputDto input)
        {
            var question = new QuizQuestion
            {
                QuestionText = input.QuestionText,
                OrderIndex = input.OrderIndex,
                Options = input.Options.Select(o => new QuizOption
                {
                    OptionText = o.OptionText,
                    IsCorrect = o.IsCorrect
                }).ToList()
            };

            _context.QuizQuestions.Add(question);
            await _context.SaveChangesAsync();

            return Ok(new { Message = "Soal berhasil ditambahkan!" });
        }

        [HttpGet("Questions")]
        public async Task<ActionResult<object>> GetQuestions()
        {
            var questions = await _context.QuizQuestions
                .Include(q => q.Options)
                .OrderBy(q => q.OrderIndex)
                .Select(q => new
                {
                    Id = q.Id,
                    QuestionText = q.QuestionText,
                    Options = q.Options.Select(o => new {
                        Id = o.Id,
                        OptionText = o.OptionText
                    })
                })
                .ToListAsync();

            return Ok(questions);
        }

        [HttpPost("Submit")]
        public async Task<ActionResult<object>> SubmitQuiz([FromBody] QuizSubmissionDto submission)
        {
            // Cek materi selesai
            var totalMaterials = await _context.MaterialProgresses
                .CountAsync(mp => mp.ParticipantId == submission.ParticipantId);
            var completedMaterials = await _context.MaterialProgresses
                .CountAsync(mp => mp.ParticipantId == submission.ParticipantId && mp.IsCompleted);
            if (totalMaterials == 0 || completedMaterials < totalMaterials)
                return BadRequest(new { Message = "Kamu harus menyelesaikan semua materi terlebih dahulu!" });

            // Cek sudah lulus
            var sudahLulus = await _context.QuizAttempts
                .AnyAsync(a => a.ParticipantId == submission.ParticipantId && a.IsPassed);
            if (sudahLulus)
                return BadRequest(new { Message = "Kamu sudah lulus! Tidak perlu mengulang tes." });

            // Cek attempt hari ini
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var todayAttempts = await _context.QuizAttempts
                .CountAsync(a => a.ParticipantId == submission.ParticipantId
                           && a.AttemptDate == today);
            if (todayAttempts >= 3)
                return BadRequest(new { Message = "Kamu sudah mencapai batas maksimal 3 kali percobaan hari ini. Silakan coba lagi besok!" });

            // Hitung skor
            int correctAnswers = 0;
            int totalQuestions = await _context.QuizQuestions.CountAsync();
            if (totalQuestions == 0) return BadRequest(new { Message = "Belum ada soal kuis." });

            foreach (var answer in submission.Answers)
            {
                var option = await _context.QuizOptions
                    .FirstOrDefaultAsync(o => o.Id == answer.OptionId);
                if (option != null && option.IsCorrect) correctAnswers++;
            }

            int finalScore = (int)Math.Round((double)correctAnswers / totalQuestions * 100);

            // Simpan attempt
            var attempt = new QuizAttempt
            {
                ParticipantId = submission.ParticipantId,
                Score = finalScore,
                IsPassed = finalScore >= 70,
                AttemptNumber = todayAttempts + 1,
                AttemptDate = DateOnly.FromDateTime(DateTime.UtcNow),
                StartedAt = DateTime.UtcNow,
                SubmittedAt = DateTime.UtcNow
            };
            _context.QuizAttempts.Add(attempt);
            await _context.SaveChangesAsync();

            // Simpan detail jawaban
            foreach (var answer in submission.Answers)
            {
                var option = await _context.QuizOptions.FindAsync(answer.OptionId);
                _context.AttemptAnswers.Add(new AttemptAnswer
                {
                    AttemptId = attempt.Id,
                    QuestionId = answer.QuestionId,
                    SelectedOptionId = answer.OptionId,
                    IsCorrect = option?.IsCorrect ?? false
                });
            }
            await _context.SaveChangesAsync();

            return Ok(new
            {
                Message = "Kuis selesai!",
                Score = finalScore,
                IsPassed = finalScore >= 70,
                AttemptId = attempt.Id,
                TotalCorrect = correctAnswers,
                TotalQuestions = totalQuestions
            });
        }

        [HttpGet("Attempts/{attemptId}/Review")]
        public async Task<ActionResult<object>> GetReview(Guid attemptId)
        {
            var answers = await _context.AttemptAnswers
                .Where(a => a.AttemptId == attemptId)
                .Include(a => a.Question)
                    .ThenInclude(q => q!.Options)
                .Include(a => a.SelectedOption)
                .Select(a => new
                {
                    QuestionId = a.QuestionId,
                    QuestionText = a.Question!.QuestionText,
                    SelectedOptionId = a.SelectedOptionId,
                    SelectedOptionText = a.SelectedOption!.OptionText,
                    IsCorrect = a.IsCorrect,
                    CorrectOption = a.Question.Options
                        .Where(o => o.IsCorrect)
                        .Select(o => new { o.Id, o.OptionText })
                        .FirstOrDefault(),
                    AllOptions = a.Question.Options.Select(o => new { o.Id, o.OptionText })
                })
                .ToListAsync();

            if (!answers.Any())
                return NotFound(new { Message = "Data review tidak ditemukan." });

            return Ok(answers);
        }

        [HttpGet("Attempts/{attemptId}/Verify")]
        public async Task<ActionResult<object>> VerifyAttempt(Guid attemptId, [FromQuery] Guid participantId)
        {
            var attempt = await _context.QuizAttempts
                .FirstOrDefaultAsync(a => a.Id == attemptId && a.ParticipantId == participantId);

            if (attempt == null)
                return NotFound(new { Message = "Data tidak valid!" });

            return Ok(new
            {
                IsValid = true,
                Score = attempt.Score,
                IsPassed = attempt.IsPassed,
                AttemptId = attempt.Id
            });
        }

        [HttpPut("Question/{id}")]
        public async Task<IActionResult> UpdateQuestion(Guid id, [FromBody] QuestionInputDto input)
        {
            var question = await _context.QuizQuestions
                .Include(q => q.Options)
                .FirstOrDefaultAsync(q => q.Id == id);

            if (question == null)
                return NotFound(new { Message = "Soal tidak ditemukan." });

            question.QuestionText = input.QuestionText;
            question.OrderIndex = input.OrderIndex;

            _context.QuizOptions.RemoveRange(question.Options);
            await _context.SaveChangesAsync();

            var newOptions = input.Options.Select(o => new QuizOption
            {
                Id = Guid.NewGuid(),
                QuizQuestionId = id,
                OptionText = o.OptionText,
                IsCorrect = o.IsCorrect
            }).ToList();

            _context.QuizOptions.AddRange(newOptions);
            await _context.SaveChangesAsync();

            return Ok(new { Message = "Soal berhasil diupdate!" });
        }

        [HttpDelete("Question/{id}")]
        public async Task<IActionResult> DeleteQuestion(Guid id)
        {
            var question = await _context.QuizQuestions
                .Include(q => q.Options)
                .FirstOrDefaultAsync(q => q.Id == id);

            if (question == null)
                return NotFound(new { Message = "Soal tidak ditemukan." });

            _context.QuizOptions.RemoveRange(question.Options);
            _context.QuizQuestions.Remove(question);
            await _context.SaveChangesAsync();

            return Ok(new { Message = "Soal berhasil dihapus!" });
        }
    }

    public class QuestionInputDto
    {
        public string QuestionText { get; set; } = string.Empty;
        public int OrderIndex { get; set; }
        public List<OptionInputDto> Options { get; set; } = new List<OptionInputDto>();
    }

    public class OptionInputDto
    {
        public string OptionText { get; set; } = string.Empty;
        public bool IsCorrect { get; set; }
    }

    public class QuizSubmissionDto
    {
        public Guid ParticipantId { get; set; }
        public List<ParticipantAnswerDto> Answers { get; set; } = new List<ParticipantAnswerDto>();
    }

    public class ParticipantAnswerDto
    {
        public Guid QuestionId { get; set; }
        public Guid OptionId { get; set; }
    }
}