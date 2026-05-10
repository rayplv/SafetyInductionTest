using System.ComponentModel.DataAnnotations;

namespace SafetyInduction.Models
{
    public class Question
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public string QuestionText { get; set; } = string.Empty;

        public int OrderIndex { get; set; }

        // Navigation Property: Satu soal punya banyak pilihan jawaban (One-to-Many)
        public ICollection<AnswerOption> AnswerOptions { get; set; } = new List<AnswerOption>();
    }
}