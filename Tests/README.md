# Pruebas de Misiones de Bazas

Revisión del 3 de diciembre de 2026. Rama de trabajo: `develop`.

## Resultado comprobado

La solución raíz compila (cliente, servidor y los 10 proyectos de pruebas). **1,970 casos pasan, 0 fallan**:
NUnit 4.2.2, NUnit3TestAdapter 4.5.0, Microsoft.NET.Test.Sdk 17.10.0 y .NET Framework 4.7.2.
Este número representa casos ejecutados, no porcentaje de cobertura del programa.

| Proyecto en la carpeta Tests de la solución | Casos | Evidencia principal |
|---|---:|---|
| Shared.Rules.Tests | 223 | Reglas compartidas de baraja, credenciales, biografía, búsqueda de perfil, carta líder, seguir palo y comunicación por radio. |
| Server.Domain.Tests | 343 | Reparto de 3/4 jugadores; 40 cartas sin duplicados; K adicional según asiento; capitán; barajado sin modificar fuente; preparación de las 50 misiones; captura correcta/incorrecta; conflictos de fichas numéricas, flechas y Omega; límites de avance/reintento y gracia por desconexión. |
| Server.Application.Tests | 103 | Pruebas de amistad y correo; manos privadas y copias independientes; inicio repetido sin nuevo reparto; jugada repetida sin doble ejecución; identidad reutilizada; carta inválida; biografía y persistencia de fotografías. |
| Server.Services.Tests | 914 | Conversión explícita de enums, compatibilidad de contratos, valores desconocidos, proyección de evaluación, socorro, permisos de perfil, callback WCF y fallos declarados. |
| Server.Infrastructure.Email.Tests | 61 | Códigos en memoria: vencimiento, uso único, intentos, propósito, concurrencia, espera y límites; cola y fallo del envío SMTP simulado. |
| Server.Infrastructure.ProfileImages.Tests | 18 | Entradas vacías, corruptas y demasiado grandes; PNG cuadrado acotado; almacenamiento, consulta, eliminación y archivo ausente. |
| Server.Host.Tests | 19 | Fallos previsibles de configuración durante el arranque del flujo de correo y configuración TLS 1.2 mutua en Host y `ProfileImageHosting`. |
| Client.Model.Tests | 94 | Conexión, tiempo de espera, configuración, resultado no confirmado, consulta de perfil y configuración TLS 1.2 mutua en cliente. |
| Client.ViewModel.Tests | 116 | Avisos y comandos de códigos/contraseñas; carga, cierre y fallo de perfil; caché de imágenes y bloqueo de tablero durante reconexión. |
| Client.View.Tests | 79 | Mensajes de socorro en español/inglés y tolerancia de la vista a una fotografía corrupta. |

`Server.Application.Tests` conserva su ubicación física previa. Los demás proyectos están físicamente bajo `Tests/`.
Todos aparecen bajo la carpeta de solución **Tests**. Cada clase de prueba sigue el prefijo `Tests<ClaseExaminada>` (Regla 12.1.1).

## Cómo ejecutarlas

1. Abrir `TrickTakingMissions.slnx` en Visual Studio.
2. Compilar la solución y abrir **Prueba > Explorador de pruebas**.
3. Agrupar por proyecto y seleccionar **Ejecutar todas** o un proyecto concreto.
4. Conservar el resultado de los casos fallidos, su mensaje y la traza antes de cambiar código.

También se puede ejecutar desde PowerShell, ubicado en la raíz del repositorio:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Tests\Run-ProjectTests.ps1
```

El script localiza Visual Studio, compila en una carpeta temporal nueva, detiene la ejecución si falla la
compilación y genera un archivo TRX con los resultados. La opción de ejecución sólo afecta ese proceso.
No cambia la política de Windows, no inicia el servidor ni utiliza una cuenta real.

## Límites y pruebas que aún necesitan un entorno real

- Preparar las 50 definiciones no equivale a cubrir todas las ramas de victoria/derrota de sus reglas especiales.
  Faltan escenarios exhaustivos por misión y transiciones con desconexión/reconexión real.
- Repetir una solicitud demuestra idempotencia en el caso probado; falta la prueba de pérdida real de respuesta
  entre computadoras y de carga simultánea sostenida.
- Las excepciones de SQL/SMTP se simulan donde corresponde. Falta comprobar el registro/verificación/recuperación
  con Gmail real y servidor del compañero, y desconexión de SQL en un entorno de pruebas autorizado.
- Los permisos de invitados y errores tienen pruebas automatizadas; falta el recorrido visual completo de perfiles
  desde lobby, amigos y solicitudes entre equipos.
- La prueba de recursos español/inglés no sustituye la inspección de ventanas. Sigue pendiente completar la revisión
  visual de objetivos acumulados con 3 y 4 jugadores, ambos idiomas, sin barras ni colisión con avatar/fichas.
- Estas pruebas no modifican el catálogo de palabras prohibidas, no ejecutan migraciones y no envían correos reales.

## Estándar y arquitectura

Se verificó cumplimiento contra el Estándar de Codificación v2.5 y `.editorconfig`: identificadores en inglés,
clases `Tests<ClaseExaminada>` (12.1.1), métodos de 3 partes (12.2.1), una aserción por prueba (12.3.1), bloques AAA
separados por una línea en blanco (12.3.2), constantes en `PascalCase` (2.3.1), máximo 3 parámetros por método (2.2.2),
`using` ordenados sin líneas en blanco internas (6.3.1–6.3.2), indentación de 4 espacios, llaves Allman, UTF-8, CRLF
y líneas C# hasta 120 caracteres (3.5.1).
Los cambios no modifican contratos WCF ni lógica de producción.
