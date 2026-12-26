namespace Atlas.Models.Shared;

/// <summary>Codigo de la etiqueta: uno distinto por cada prenda.</summary>
public static class LabelCode
{
    public static string Of(int productPieceId) => $"JOB-{productPieceId:D6}";
}
