namespace Atlas.Services;

/// <summary>
/// Frena a quien prueba contrasenas: despues de varios errores seguidos hay que esperar.
/// Vive en memoria; al reiniciar la app se borra la cuenta.
/// </summary>
public class AttemptLimiter
{
    public const int MaxFailures = 5;
    public static readonly TimeSpan Wait = TimeSpan.FromMinutes(15);

    private readonly Dictionary<string, (int Count, DateTimeOffset Last)> _failures = new(StringComparer.OrdinalIgnoreCase);
    private readonly TimeProvider _time;

    public AttemptLimiter(TimeProvider time)
    {
        _time = time;
    }

    /// <summary>Minutos que faltan para volver a intentar; 0 si se puede.</summary>
    public int MinutesLeft(string key, int max = MaxFailures)
    {
        lock (_failures)
        {
            if (!_failures.TryGetValue(key, out var entry) || entry.Count < max)
                return 0;

            var left = entry.Last + Wait - _time.GetUtcNow();
            return left > TimeSpan.Zero ? (int)Math.Ceiling(left.TotalMinutes) : 0;
        }
    }

    /// <summary>Anota un error y devuelve cuantos van.</summary>
    public int Fail(string key)
    {
        lock (_failures)
        {
            var now = _time.GetUtcNow();

            foreach (var old in _failures.Where(f => now - f.Value.Last >= Wait).Select(f => f.Key).ToList())
                _failures.Remove(old);

            var count = (_failures.TryGetValue(key, out var entry) ? entry.Count : 0) + 1;
            _failures[key] = (count, now);
            return count;
        }
    }

    public void Reset(string key)
    {
        lock (_failures)
            _failures.Remove(key);
    }
}
