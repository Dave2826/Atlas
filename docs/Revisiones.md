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

## Pruebas

`dotnet test tests/Atlas.Tests` (con Docker encendido: las pruebas de base de datos levantan un PostgreSQL
desechable y nunca tocan la base de la tienda).

Antes de las versiones 1.0 y 1.1 (27 y 28 de diciembre de 2026) se probó además la aplicación corriendo en una copia aparte,
con administrador, encargada y dos trabajadores: 121 revisiones de pantallas, ventas, apartados, vales, pedidos,
caja y permisos, sin fallas. Ese recorrido fue un script temporal; no quedó dentro del proyecto.

## Lo que no cubren

- Las pruebas de caja, apartados, vales y pedidos llaman a los controladores directamente: no revisan pantallas,
  rutas ni el inicio de sesión.
- En GitHub nada prueba la aplicación corriendo.
- El historial anterior a estas revisiones no se vuelve a escanear.
