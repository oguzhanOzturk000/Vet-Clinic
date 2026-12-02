using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Vet_Clinic.Models;

public class UygulamaKullanicisi : IdentityUser
{
    [Required, StringLength(100)]
    public string AdSoyad { get; set; } = string.Empty;
}