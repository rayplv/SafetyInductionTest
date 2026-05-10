using System.ComponentModel.DataAnnotations;

namespace SafetyInduction.Models
{
    public class Material
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public string Title { get; set; } = string.Empty;

        public string Type { get; set; } = string.Empty; // misal: "Video", "PDF"

        public string FileUrl { get; set; } = string.Empty;

        public int OrderIndex { get; set; }
        public ICollection<MaterialProgress> MaterialProgresses { get; set; } = new List<MaterialProgress>();
    }
}