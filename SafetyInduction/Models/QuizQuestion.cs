using Microsoft.VisualBasic.FileIO;

namespace SafetyInduction.Models
{
    public class QuizQuestion
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string QuestionText { get; set; } = string.Empty;
        public int OrderIndex { get; set; } // Untuk mengurutkan nomor soal

        // Relasi 1 soal bisa punya banyak pilihan ganda
        public ICollection<QuizOption> Options { get; set; } = new List<QuizOption>();
    }
}