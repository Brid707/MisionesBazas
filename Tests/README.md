# Pruebas de Misiones de Bazas

RevisiÃ³n del 30 de noviembre de 2026. Rama de trabajo: `develop`; cambios de pruebas locales, sin commit ni push.

## Resultado comprobado

La soluciÃ³n raÃ­z compila (cliente, servidor y proyectos de pruebas). **1,691 casos pasan, 0 fallan**:
La base anterior tenÃ­a 607 casos. Se separaron sus verificaciones independientes en pruebas con una sola
aserciÃ³n y se aÃ±adiÃ³ una comprobaciÃ³n del nombre publicado por el callback WCF; tras integrar la reconexión del compañero y añadir tres regresiones, el total actual es 1,691.
El aumento no representa nuevas funcionalidades del juego ni cobertura exhaustiva de todas sus ramas.
NUnit 4.2.2, NUnit3TestAdapter 4.5.0, Microsoft.NET.Test.Sdk 17.10.0 y .NET Framework 4.7.2.
Este nÃºmero representa casos ejecutados, no porcentaje de cobertura del programa.

| Proyecto en la carpeta Tests de la soluciÃ³n | Casos | Evidencia principal |
|---|---:|---|
| Server.Domain.Tests | 340 | Reparto de 3/4 jugadores; 40 cartas sin duplicados; K adicional segÃºn asiento; capitÃ¡n; barajado sin modificar fuente; preparaciÃ³n de las 50 misiones; captura correcta/incorrecta; conflictos de fichas numÃ©ricas, flechas y Omega; lÃ­mites de avance/reintento y gracia por desconexiÃ³n. |
| Server.Application.Tests | 103 | Pruebas existentes de amistad y correo; manos privadas y copias independientes; inicio repetido sin nuevo reparto; jugada repetida sin doble ejecuciÃ³n; identidad reutilizada; carta invÃ¡lida; biografÃ­a y persistencia de fotografÃ­as. |
| Server.Services.Tests | 914 | ConversiÃ³n explÃ­cita de enums, compatibilidad de contratos, valores desconocidos, proyecciÃ³n de evaluaciÃ³n, socorro, permisos de perfil y fallos declarados. |
| Server.Infrastructure.Email.Tests | 61 | CÃ³digos en memoria: vencimiento, uso Ãºnico, intentos, propÃ³sito, concurrencia, espera y lÃ­mites; cola y fallo del envÃ­o SMTP simulado. |
| Server.Infrastructure.ProfileImages.Tests | 18 | Entradas vacÃ­as, corruptas y demasiado grandes; PNG cuadrado acotado; almacenamiento, consulta, eliminaciÃ³n y archivo ausente. |
| Server.Host.Tests | 2 | Fallos previsibles de configuraciÃ³n durante el arranque del flujo de correo. |
| Client.Model.Tests | 58 | ConexiÃ³n, tiempo de espera, configuraciÃ³n, resultado no confirmado y consulta de perfil. |
| Client.ViewModel.Tests | 116 | Avisos y comandos de cÃ³digos/contraseÃ±as; carga, cierre y fallo de perfil; cachÃ© de imÃ¡genes. |
| Client.View.Tests | 79 | Mensajes de socorro en espaÃ±ol/inglÃ©s y tolerancia de la vista a una fotografÃ­a corrupta. |

`Server.Application.Tests` conserva su ubicaciÃ³n fÃ­sica previa para respetar la organizaciÃ³n del compaÃ±ero.
Los demÃ¡s proyectos estÃ¡n fÃ­sicamente bajo `Tests/`. Todos aparecen bajo la carpeta de soluciÃ³n **Tests**.
No se duplicaron las pruebas trasladadas. Un proyecto agrupa pruebas del proyecto correspondiente;
las pruebas de fronteras pueden referenciar las capas que conectan.

## CÃ³mo ejecutarlas

1. Abrir `TrickTakingMissions.slnx` en Visual Studio.
2. Compilar la soluciÃ³n y abrir **Prueba > Explorador de pruebas**.
3. Agrupar por proyecto y seleccionar **Ejecutar todas** o un proyecto concreto.
4. Conservar el resultado de los casos fallidos, su mensaje y la traza antes de cambiar cÃ³digo.

TambiÃ©n se puede ejecutar desde PowerShell, ubicado en la raÃ­z del repositorio:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Tests\Run-ProjectTests.ps1
```

El script localiza Visual Studio, compila en una carpeta temporal nueva, detiene la ejecuciÃ³n si falla la
compilaciÃ³n y genera un archivo TRX con los resultados. La opciÃ³n de ejecuciÃ³n sÃ³lo afecta ese proceso.
No cambia la polÃ­tica de Windows, no inicia el servidor ni utiliza una cuenta real.

## LÃ­mites y pruebas que aÃºn necesitan un entorno real

- Preparar las 50 definiciones no equivale a cubrir todas las ramas de victoria/derrota de sus reglas especiales.
  Faltan escenarios exhaustivos por misiÃ³n y transiciones con desconexiÃ³n/reconexiÃ³n real.
- Repetir una solicitud demuestra idempotencia en el caso probado; falta la prueba de pÃ©rdida real de respuesta
  entre computadoras y de carga simultÃ¡nea sostenida.
- Las excepciones de SQL/SMTP se simulan donde corresponde. Falta comprobar el registro/verificaciÃ³n/recuperaciÃ³n
  con Gmail real y servidor del compaÃ±ero, y desconexiÃ³n de SQL en un entorno de pruebas autorizado.
- Los permisos de invitados y errores tienen pruebas automatizadas; falta el recorrido visual completo de perfiles
  desde lobby, amigos y solicitudes entre equipos.
- La prueba de recursos espaÃ±ol/inglÃ©s no sustituye la inspecciÃ³n de ventanas. Sigue pendiente completar la revisiÃ³n
  visual de objetivos acumulados con 3 y 4 jugadores, ambos idiomas, sin barras ni colisiÃ³n con avatar/fichas.
- Estas pruebas no modifican el catÃ¡logo de palabras prohibidas, no ejecutan migraciones y no envÃ­an correos reales.

## Error observado durante la revisiÃ³n visual

El servidor de prueba registrÃ³ su cierre a las 01:43:31. Los clientes registraron despuÃ©s errores de conexiÃ³n
(`EndpointNotFoundException`, desde las 01:45). Es consistente con haber detenido ese servidor de prueba.
Como no se recuerda el mensaje exacto observado, no se puede afirmar que Ã©se haya sido el Ãºnico error visto.
No se ha identificado por esa evidencia una regresiÃ³n del acomodo de objetivos.

## EstÃ¡ndar y arquitectura

Se revisÃ³ el estÃ¡ndar v2.4 vigente y `.editorconfig`: identificadores en inglÃ©s, responsabilidades separadas,
indentaciÃ³n de cuatro espacios, llaves Allman, UTF-8, CRLF y lÃ­neas C# hasta 120 caracteres.
La revisiÃ³n posterior ajustÃ³ nombres booleanos y sus referencias, el orden de miembros y directivas y los tipos
explÃ­citos del cÃ³digo de producciÃ³n. No cambiÃ³ conexiones ni agregÃ³ lÃ³gica de negocio a code-behind.
El nombre del parÃ¡metro WCF se conserva con `MessageParameter(Name = "success")`.
Los detalles estÃ¡n en `REVISION_ESTANDAR.md`.
Los puertos existentes permiten simular persistencia, reloj, reparto y transporte sin introducir dependencia
inversa en el dominio. Las semillas fijas son exclusivas de las pruebas reproducibles; no sustituyen el
barajado criptogrÃ¡fico del servidor. Los valores de ejemplo son datos de escenarios, no reglas nuevas del juego.

Los casos iniciales que fallaron durante la elaboraciÃ³n se debÃ­an a la preparaciÃ³n de las pruebas: puerto de
objetivos sin configurar, estado compartido entre casos y un sustituto de carÃ¡cter invÃ¡lido al serializar los
argumentos de NUnit. Se corrigieron los fixtures, sin modificar el programa para obtener un resultado verde.
