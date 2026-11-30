# RevisiÃƒÂ³n de los nueve puntos del estÃƒÂ¡ndar

Fecha: 30 de noviembre de 2026. Referencia: EstÃƒÂ¡ndarDeCodificacion_v2.4 (2).docx y .editorconfig.
Resultado final: cliente y servidor compilan; 1,691 casos aprobados y ninguno fallido.
Los cambios permanecen locales. No se hizo commit ni push.

| Regla | CorrecciÃƒÂ³n realizada | ComprobaciÃƒÂ³n |
|---|---|---|
| 12.2.1: MÃƒÂ©todo_Estado_ResultadoEsperado | Se corrigieron los nombres de los mÃƒÂ©todos de prueba. | InspecciÃƒÂ³n sintÃƒÂ¡ctica de las declaraciones con Test/TestCase/TestCaseSource. |
| 12.3.1: una aserciÃƒÂ³n | Se separaron las verificaciones independientes. Los callbacks de socorro registran observaciones; no contienen aserciones escondidas. | Una llamada Assert.That por mÃƒÂ©todo de prueba; las expectativas anteriores se conservaron como casos independientes. |
| 12.3.2: AAA | PreparaciÃƒÂ³n, ejecuciÃƒÂ³n y verificaciÃƒÂ³n separadas por una lÃƒÂ­nea en blanco y sin comentarios de etiquetas. | RevisiÃƒÂ³n de los bloques y ejecuciÃƒÂ³n de la suite. Los casos de excepciones usan un delegado y una restricciÃƒÂ³n de excepciÃƒÂ³n. |
| 2.1.4: booleanos | Se ajustaron variables, parÃƒÂ¡metros y propiedades; tambiÃƒÂ©n referencias en XAML y notificaciones. | InspecciÃƒÂ³n de identificadores y compilaciÃƒÂ³n de cliente y servidor. |
| 2.2.4: asincronÃƒÂ­a | Se reemplazÃƒÂ³ Task.Wait del trabajador SMTP por await/WhenAny con tiempo lÃƒÂ­mite; mÃƒÂ©todos Task llevan Async al final. | Escenarios de SMTP, contraseÃƒÂ±as y perfiles aprobados. |
| 3.6.3: ternarios anidados | La creaciÃƒÂ³n de la excepciÃƒÂ³n de transporte ahora usa switch. | InspecciÃƒÂ³n sintÃƒÂ¡ctica de expresiones condicionales y pruebas de clasificaciÃƒÂ³n. |
| 6.2: miembros | Constantes, campos estÃƒÂ¡ticos, campos de instancia, constructores, propiedades y mÃƒÂ©todos en el orden indicado. Se alineÃƒÂ³ tambiÃƒÂ©n la organizaciÃƒÂ³n de dos puertos. | InspecciÃƒÂ³n de tipos, compilaciÃƒÂ³n y pruebas. |
| 6.3.1Ã¢â‚¬â€œ6.3.2: using | Directivas ordenadas dentro de los grupos de System, dependencias y alias, sin separaciÃƒÂ³n interna. | RevisiÃƒÂ³n de cabeceras; no se tocaron proxies generados para cambiar estilo. |
| 3.4: var | Las inicializaciones con tipo no evidente usan tipo explÃƒÂ­cito. Se conserva var en construcciones evidentes, como new. | RevisiÃƒÂ³n de expresiones de inicializaciÃƒÂ³n y compilaciÃƒÂ³n. |

TambiÃƒÂ©n se verificÃƒÂ³ el lÃƒÂ­mite de 120 caracteres en los archivos C# modificados, el formato CRLF/UTF-8 y
que no hubiera errores de espacios mediante git diff --check.

## Compatibilidad

- RequiresCurrentPassword pasÃƒÂ³ a IsCurrentPasswordRequired; WasPasswordUpdated a HasPasswordBeenUpdated;
  RequiresSignIn a IsSignInRequired y WasEmailVerified a HasEmailBeenVerified. Se actualizaron consumidores.
- SuppressDelivery pasÃƒÂ³ a ShouldSuppressDelivery en el trabajo interno de correo, sin modificar el contrato
  pÃƒÂºblico del flujo de credenciales.
- LoginResult conserva el nombre de mensaje `success` mediante MessageParameter, aunque su identificador C#
  ahora sea isSuccessful. Una prueba especÃƒÂ­fica verifica ese nombre publicado.
- No se cambiaron identificadores ni valores de enums, formato de hashes, tablas, conexiones o reglas de juego.
- SemaphoreSlim.Wait(0) se conserva: es una comprobaciÃƒÂ³n inmediata de cupo y no una espera sobre una Task.
- ExceptionCapture es un apoyo exclusivo de pruebas para observar metadatos de una excepciÃƒÂ³n esperada.
  Captura sÃƒÂ³lo el tipo indicado; no incluye aserciones ni oculta excepciones de otros tipos.

## Evidencia y lÃƒÂ­mites

EjecuciÃƒÂ³n final con Tests/Run-ProjectTests.ps1 desde una carpeta temporal nueva, restauraciÃƒÂ³n, compilaciÃƒÂ³n
completa y VSTest. Los resultados TRX quedaron en:

C:\Users\bridm_cg2p3j0\AppData\Local\Temp\MisionesBazas-Tests-644df395b3ef4554ba56980970f5900d\results

Las comprobaciones de estilo complementan la suite funcional; compilar por sÃƒÂ­ solo no acredita el estÃƒÂ¡ndar.
La inspecciÃƒÂ³n sintÃƒÂ¡ctica cubre los puntos indicados y no sustituye una auditorÃƒÂ­a de todas las reglas del documento.
No se completÃƒÂ³ una nueva revisiÃƒÂ³n visual de partidas ni una prueba de comunicaciÃƒÂ³n entre las dos computadoras.
Las limitaciones de SQL/SMTP reales y la cobertura parcial de ramas especiales de las misiones siguen
indicadas en README.md. No se ejecutaron migraciones ni envÃƒÂ­os SMTP reales durante esta revisiÃƒÂ³n.

## IntegraciÃ³n posterior con develop

Se integraron los seis commits del compaÃ±ero hasta cbb7bcd, conservando las correcciones locales.
El Ãºnico conflicto textual estuvo en MatchBoardViewModel: IsMatchInPlayableState conserva su ubicaciÃ³n
entre las propiedades e incluye el bloqueo por IsReconnectionOverlayVisible.

Se aÃ±adieron tres casos en TestsMatchBoardReconnection para estado conectado, desconexiÃ³n de un compaÃ±ero
y desconexiÃ³n local. No son una prueba de reconexiÃ³n real por Wi-Fi.

Se conservaron la centralizaciÃ³n de endpoints, los cambios de SonarQube y la extracciÃ³n de secretos del
compaÃ±ero. La conexiÃ³n SQL local se trasladÃ³ a los archivos ConnectionStrings.local.config ignorados,
sin cambiar la configuraciÃ³n versionada de su servidor ni ejecutar cambios de base de datos.
Se corrigieron sÃ³lo tres nombres locales booleanos en las clases nuevas de reconexiÃ³n, sin cambiar la lÃ³gica.

El respaldo previo se conserva tanto en stash como en una carpeta local de IntegrationBackups.
No se creÃ³ un commit de integraciÃ³n ni se hizo push.

Comprobación posterior al respaldo: 83 de los 85 archivos exclusivos de nuestras correcciones coinciden
exactamente con él; los dos cambios adicionales son la guía y la inclusión del nuevo test de reconexión.
De los 125 archivos exclusivos del compañero, 123 quedaron idénticos y sólo dos recibieron los tres
renombrados booleanos indicados. Los 25 archivos compartidos se combinaron; uno requirió resolución manual.
Verificación final tras esos renombrados: 1,691 casos aprobados, cero fallos y ningún conflicto pendiente.
