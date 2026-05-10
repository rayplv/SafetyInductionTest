using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SafetyInduction.Models
{
    public class QuizAttempt
    {
        [Key]
        public Guid Id { get; set; }

        public Guid ParticipantId { get; set; }
        [ForeignKey("ParticipantId")]
        public Participant? Participant { get; set; }

        public int Score { get; set; }

        public bool IsPassed { get; set; }

        public int AttemptNumber { get; set; }

        [Column(TypeName = "date")]
        public DateOnly AttemptDate { get; set; }

        public DateTime StartedAt { get; set; }

        // Nullable (ada tanda ?) karena saat baru mulai, belum ada waktu submit
        public DateTime? SubmittedAt { get; set; }

        // Navigation Property: Satu sesi ujian punya banyak rekaman jawaban
        public ICollection<AttemptAnswer> AttemptAnswers { get; set; } = new List<AttemptAnswer>();
    }
}