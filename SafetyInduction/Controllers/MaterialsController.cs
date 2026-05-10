using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SafetyInduction.Data;
using SafetyInduction.Models;

namespace SafetyInduction.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MaterialsController : ControllerBase
    {
        private readonly AppDbContext _context;

        // Menyuntikkan (Inject) AppDbContext agar bisa ngobrol dengan database
        public MaterialsController(AppDbContext context)
        {
            _context = context;
        }

        // Endpoint GET: api/Materials (Untuk melihat daftar materi)
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Material>>> GetMaterials()
        {
            // Menarik data materi dan otomatis diurutkan berdasarkan OrderIndex
            var materials = await _context.Materials.OrderBy(m => m.OrderIndex).ToListAsync();
            return Ok(materials);
        }

        // Endpoint POST: api/Materials (Untuk admin menambah materi baru)
        [HttpPost]
        public async Task<ActionResult<Material>> PostMaterial(Material material)
        {
            _context.Materials.Add(material);
            await _context.SaveChangesAsync();

            return Ok(material);
        }

        // PUT: api/Materials/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> PutMaterial(Guid id, [FromBody] Material material)
        {
            var existing = await _context.Materials.FindAsync(id);
            if (existing == null)
                return NotFound(new { Message = "Materi tidak ditemukan." });

            existing.Title = material.Title;
            existing.Type = material.Type;
            existing.FileUrl = material.FileUrl;
            existing.OrderIndex = material.OrderIndex;

            await _context.SaveChangesAsync();
            return Ok(new { Message = "Materi berhasil diupdate!" });
        }

        // DELETE: api/Materials/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteMaterial(Guid id)
        {
            var material = await _context.Materials.FindAsync(id);
            if (material == null)
                return NotFound(new { Message = "Materi tidak ditemukan." });

            _context.Materials.Remove(material);
            await _context.SaveChangesAsync();
            return Ok(new { Message = "Materi berhasil dihapus!" });
        }

        // POST: api/Materials/Upload
        [HttpPost("Upload")]
        public async Task<ActionResult<object>> UploadFile(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { Message = "File tidak boleh kosong!" });

            // Validasi tipe file
            var allowedExtensions = new[] { ".mp4", ".pdf" };
            var extension = Path.GetExtension(file.FileName).ToLower();
            if (!allowedExtensions.Contains(extension))
                return BadRequest(new { Message = "Tipe file tidak didukung!" });

            // Simpan ke folder wwwroot/uploads
            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);

            var fileName = $"{Guid.NewGuid()}{extension}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return Ok(new { FileUrl = $"/uploads/{fileName}" });
        }
    }
}