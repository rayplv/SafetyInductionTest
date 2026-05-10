using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SafetyInduction.Models
{
    public class AttemptAnswer
    {
        [Key]
        public Guid Id { get; set; }

        public Guid AttemptId { get; set; }
        [ForeignKey("AttemptId")]
        public QuizAttempt? QuizAttempt { get; set; }

        public Guid QuestionId { get; set; }
        [ForeignKey("QuestionId")]
        public QuizQuestion? Question { get; set; }  // ← ganti dari Question ke QuizQuestion

        public Guid SelectedOptionId { get; set; }
        [ForeignKey("SelectedOptionId")]
        public QuizOption? SelectedOption { get; set; }  // ← ganti dari AnswerOption ke QuizOption

        public bool IsCorrect { get; set; }
    }
}