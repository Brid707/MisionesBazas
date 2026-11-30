# Pruebas de Misiones de Bazas

Revisión del 30 de noviembre de 2026. Rama de trabajo: `develop`; cambios de pruebas locales, sin commit ni push.

## Resultado comprobado

La solución raíz compila (cliente, servidor y proyectos de pruebas). **607 casos pasan, 0 fallan**:
508 casos existentes conservados y distribuidos por proyecto, más 99 casos nuevos.
NUnit 4.2.2, NUnit3TestAdapter 4.5.0, Microsoft.NET.Test.Sdk 17.10.0 y .NET Framework 4.7.2.
Este número representa casos ejecutados, no porcentaje de cobertura del programa.

| Proyecto en la carpeta Tests de la solución | Casos | Evidencia principal |
|---|---:|---|
| Server.Domain.Tests | 75 | Reparto de 3/4 jugadores; 40 cartas sin duplicados; K adicional según asiento; capitán; barajado sin modificar fuente; preparación de las 50 misiones; captura correcta/incorrecta; conflictos de fichas numéricas, flechas y Omega; límites de avance/reintento y gracia por desconexión. |
| Server.Application.Tests | 33 | Pruebas existentes de amistad y correo; manos privadas y copias independientes; inicio repetido sin nuevo reparto; jugada repetida sin doble ejecución; identidad reutilizada; carta inválida; biografía y persistencia de fotografías. |
| Server.Services.Tests | 390 | Conversión explícita de enums, compatibilidad de contratos, valores desconocidos, proyección de evaluación, socorro, permisos de perfil y fallos declarados. |
| Server.Infrastructure.Email.Tests | 27 | Códigos en memoria: vencimiento, uso único, intentos, propósito, concurrencia, espera y límites; cola y fallo del envío SMTP simulado. |
| Server.Infrastructure.ProfileImages.Tests | 8 | Entradas vacías, corruptas y demasiado grandes; PNG cuadrado acotado; almacenamiento, consulta, eliminación y archivo ausente. |
| Server.Host.Tests | 2 | Fallos previsibles de configuración durante el arranque del flujo de correo. |
| Client.Model.Tests | 20 | Conexión, tiempo de espera, configuración, resultado no confirmado y consulta de perfil. |
| Client.ViewModel.Tests | 25 | Avisos y comandos de códigos/contraseñas; carga, cierre y fallo de perfil; caché de imágenes. |
| Client.View.Tests | 27 | Mensajes de socorro en español/inglés y tolerancia de la vista a una fotografía corrupta. |

`Server.Application.Tests` conserva su ubicación física previa para respetar la organización del compañero.
Los demás proyectos están físicamente bajo `Tests/`. Todos aparecen bajo la carpeta de solución **Tests**.
No se duplicaron las pruebas trasladadas. Un proyecto agrupa pruebas del proyecto correspondiente;
las pruebas de fronteras pueden referenciar las capas que conectan.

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

## Error observado durante la revisión visual

El servidor de prueba registró su cierre a las 01:43:31. Los clientes registraron después errores de conexión
(`EndpointNotFoundException`, desde las 01:45). Es consistente con haber detenido ese servidor de prueba.
Como no se recuerda el mensaje exacto observado, no se puede afirmar que ése haya sido el único error visto.
No se ha identificado por esa evidencia una regresión del acomodo de objetivos.

## Estándar y arquitectura

Se revisó el estándar v2.4 vigente y `.editorconfig`: identificadores en inglés, responsabilidades separadas,
indentación de cuatro espacios, llaves Allman, UTF-8, CRLF y líneas C# hasta 120 caracteres.
Las nuevas pruebas no agregan lógica a code-behind ni cambian contratos WCF, clases de producción o conexiones.
Los puertos existentes permiten simular persistencia, reloj, reparto y transporte sin introducir dependencia
inversa en el dominio. Las semillas fijas son exclusivas de las pruebas reproducibles; no sustituyen el
barajado criptográfico del servidor. Los valores de ejemplo son datos de escenarios, no reglas nuevas del juego.

Los casos iniciales que fallaron durante la elaboración se debían a la preparación de las pruebas: puerto de
objetivos sin configurar, estado compartido entre casos y un sustituto de carácter inválido al serializar los
argumentos de NUnit. Se corrigieron los fixtures, sin modificar el programa para obtener un resultado verde.
