namespace Atlas.Models.Entities;

public class Brand
{
    public int BrandId { get; set; }

    [System.ComponentModel.DataAnnotations.StringLength(100, ErrorMessage = "Máximo 100 caracteres.")]
    public string Name { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.StringLength(500, ErrorMessage = "Máximo 500 caracteres.")]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Product> Products { get; set; }
        = new List<Product>();
}
