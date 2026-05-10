using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SafetyInduction.Models
{
    public class MaterialProgress
    {
        [Key]
        public Guid Id { get; set; }

        // Siapa pesertanya?
        public Guid ParticipantId { get; set; }
        [ForeignKey("ParticipantId")]
        public Participant? Participant { get; set; }

        // Materi mana yang dibaca?
        public Guid MaterialId { get; set; }
        [ForeignKey("MaterialId")]
        public Material? Material { get; set; }

        // Status centang hijau
        public bool IsCompleted { get; set; }

        public DateTime? CompletedAt { get; set; }
    }
}