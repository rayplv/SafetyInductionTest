using System.Text.Json.Serialization;

namespace SafetyInduction.Models
{
    public class QuizOption
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid QuizQuestionId { get; set; }
        public string OptionText { get; set; } = string.Empty;
        public bool IsCorrect { get; set; } // Penanda mana jawaban yang benar

        [JsonIgnore]
        public QuizQuestion? Question { get; set; }
    }
}