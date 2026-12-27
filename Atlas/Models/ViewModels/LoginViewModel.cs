using System.ComponentModel.DataAnnotations;

namespace Atlas.Models.ViewModels;

public class LoginViewModel
{
    [Required]
    [StringLength(100, ErrorMessage = "Máximo 100 caracteres.")]
    public string? Username { get; set; }

    [Required]
    public string? Password { get; set; }
}