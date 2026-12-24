namespace Atlas.Configuration;

/// <summary>
/// Carga el archivo .env (solo desarrollo local) como variables de entorno.
/// Una variable que ya existe en el entorno nunca se sobrescribe.
/// </summary>
public static class DotEnv
{
    public static void Load(string directory)
    {
        var path = Path.Combine(directory, ".env");

        if (!File.Exists(path))
            return;

        foreach (var rawLine in File.ReadAllLines(path))
        {
            var line = rawLine.Trim();
            var separator = line.IndexOf('=');

            if (line.StartsWith('#') || separator <= 0)
                continue;

            var key = line[..separator].Trim();
            var value = line[(separator + 1)..].Trim();

            if (value.Length > 0 && string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
                Environment.SetEnvironmentVariable(key, value);
        }
    }
}
