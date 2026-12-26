namespace Atlas.Models.Entities;

public class ProductType
{
    public int ProductTypeId { get; set; }

    public string Name { get; set; } = string.Empty;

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