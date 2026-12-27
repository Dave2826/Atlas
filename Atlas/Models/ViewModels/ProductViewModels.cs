using System.ComponentModel.DataAnnotations;
using Atlas.Models.Entities;

namespace Atlas.Models.ViewModels;

public class ProductFormViewModel
{
    public int ProductId { get; set; }

    [Required(ErrorMessage = "Escribe el nombre.")]
    [StringLength(150, ErrorMessage = "Máximo 150 caracteres.")]
    [Display(Name = "Nombre")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Máximo 500 caracteres.")]
    [Display(Name = "Descripción")]
    public string? Description { get; set; }

    [StringLength(50, ErrorMessage = "Máximo 50 caracteres.")]
    [Display(Name = "Código interno")]
    public string? InternalCode { get; set; }

    [StringLength(300, ErrorMessage = "Máximo 300 caracteres.")]
    [Display(Name = "URL de imagen")]
    public string? ImageUrl { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona una marca.")]
    [Display(Name = "Marca")]
    public int BrandId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un tipo de producto.")]
    [Display(Name = "Tipo de producto")]
    public int ProductTypeId { get; set; }

    // Solo el administrador ve y cambia costo y precio
    [Range(0d, 1000000d, ErrorMessage = "Escribe un costo válido.")]
    [Display(Name = "Costo")]
    public decimal? Cost { get; set; }

    [Range(0d, 1000000d, ErrorMessage = "Escribe un precio válido.")]
    [Display(Name = "Precio de venta")]
    public decimal? SalePrice { get; set; }
}

public class ProductStockViewModel
{
    public Product Product { get; set; } = null!;
    public List<ProductSizeStock> Rows { get; set; } = new();

    // Todas las tallas, y cuales son las usuales para este tipo de prenda
    public List<string> Sizes { get; set; } = new();
    public List<string> Suggested { get; set; } = new();
    public List<string> UsedColors { get; set; } = new();
}

// Un color con sus cantidades por talla
public class StockLine
{
    public string? Color { get; set; }
    public Dictionary<string, int?> Amounts { get; set; } = new();
}
