using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SafetyInduction.Models
{
    public class AnswerOption
    {
        [Key]
        public Guid Id { get; set; }

        public Guid QuestionId { get; set; }
        [ForeignKey("QuestionId")]
        public Question? Question { get; set; }

        [Required]
        public string OptionText { get; set; } = string.Empty;

        public bool IsCorrect { get; set; }
    }
}