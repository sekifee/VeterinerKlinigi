using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [StringLength(100)]
        public string AdSoyad { get; set; } = string.Empty;

        public DateTime KayitTarihi { get; set; } = DateTime.Now;
    }
}
