using System.ComponentModel.DataAnnotations;

namespace SafetyInduction.Models
{
    public class Participant
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public string FullName { get; set; } = string.Empty;

        [Required]
        public string Nik { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public ICollection<MaterialProgress> MaterialProgresses { get; set; } = new List<MaterialProgress>();
    }
}
