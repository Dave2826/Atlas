# Revisiones automáticas

Corren en GitHub Actions. Si algo falla, el commit sale con una X roja en GitHub.

| Archivo | Qué hace | Cuándo corre |
|---|---|---|
| `.github/workflows/ci.yml` | Revisa paquetes vulnerables, compila y corre las pruebas | Push a main, pull request, cada lunes |
| `.github/workflows/codeql.yml` | Busca huecos de seguridad en C#, JavaScript y los workflows | Push a main, pull request, cada lunes |
| `.github/workflows/secrets.yml` | Busca contraseñas y llaves en los commits nuevos | Cada push y pull request |
| `.gitleaks.toml` | Reglas propias para contraseñas de base de datos | La usa la revisión anterior |
| `.github/dependabot.yml` | Propone actualizaciones como pull requests | Cada semana |

Los resultados de CodeQL se ven en la pestaña **Security** del repositorio.

## Lo que no cubren

- Los flujos con base de datos (caja, apartados, vales) todavía no tienen pruebas automáticas.
- Nada prueba la aplicación corriendo.
- El historial anterior a estas revisiones no se vuelve a escanear.
