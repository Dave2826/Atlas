namespace Atlas.Models.Entities;

// Etiqueta impresa antes de tener la prenda: el numero queda reservado para ella y ya trae la talla
public class PreprintedLabel
{
    public int Number { get; set; }

    public string Size { get; set; } = string.Empty;

    public DateTime PrintedAt { get; set; }
}
