namespace Atlas.Models.Enums;

public enum PieceStatus
{
    Available = 1,
    Reserved = 2,
    Sold = 3,
    Removed = 4,
    // Salio mala y esta apartada: no se vende ni se da de baja hasta que el administrador lo indique
    Defective = 5
}
