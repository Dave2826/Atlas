namespace Atlas.Models.Entities;

public class ProductType
{
    public int ProductTypeId { get; set; }

    [System.ComponentModel.DataAnnotations.StringLength(100, ErrorMessage = "Máximo 100 caracteres.")]
    public string Name { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.StringLength(500, ErrorMessage = "Máximo 500 caracteres.")]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    // ADR-007: el departamento (para quien es la prenda) se define en el tipo
    public int? DepartmentId { get; set; }

    public Department? Department { get; set; }

    public ICollection<ProductTypeSize> ProductTypeSizes { get; set; }
        = new List<ProductTypeSize>();

    public ICollection<Product> Products { get; set; }
        = new List<Product>();
}