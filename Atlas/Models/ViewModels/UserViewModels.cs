using System.ComponentModel.DataAnnotations;

namespace Atlas.Models.ViewModels;

public class UserListItem
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public DateTime? ProductAccessUntil { get; set; }
}

public class UserCreateViewModel
{
    [Required(ErrorMessage = "Escribe el usuario.")]
    [StringLength(100, ErrorMessage = "Máximo 100 caracteres.")]
    [Display(Name = "Usuario")]
    public string Username { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un rol.")]
    [Display(Name = "Rol")]
    public int RoleId { get; set; }

    [Required(ErrorMessage = "Escribe la contraseña.")]
    [StringLength(72, MinimumLength = 10, ErrorMessage = "Entre 10 y 72 caracteres.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Password { get; set; } = string.Empty;

    [Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden.")]
    [DataType(DataType.Password)]
    [Display(Name = "Repite la contraseña")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class UserRoleViewModel
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un rol.")]
    [Display(Name = "Rol")]
    public int RoleId { get; set; }
}

public class UserPasswordViewModel
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escribe la contraseña.")]
    [StringLength(72, MinimumLength = 10, ErrorMessage = "Entre 10 y 72 caracteres.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nueva contraseña")]
    public string Password { get; set; } = string.Empty;

    [Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden.")]
    [DataType(DataType.Password)]
    [Display(Name = "Repite la contraseña")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
