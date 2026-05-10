using System.Text.Json.Serialization;

namespace SafetyInduction.Models
{
    public class QuizResult
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid ParticipantId { get; set; }
        public int Score { get; set; }
        public DateTime CompletedAt { get; set; } = DateTime.UtcNow;

        [JsonIgnore]
        public Participant? Participant { get; set; }
    }
}