# Revisi�f³n de los nueve puntos del est�f¡ndar

Fecha: 30 de noviembre de 2026. Referencia: Est�f¡ndarDeCodificacion_v2.4 (2).docx y .editorconfig.
Resultado final: cliente y servidor compilan; 1,691 casos aprobados y ninguno fallido.
Los cambios permanecen locales. No se hizo commit ni push.

| Regla | Correcci�f³n realizada | Comprobaci�f³n |
|---|---|---|
| 12.2.1: M�f©todo_Estado_ResultadoEsperado | Se corrigieron los nombres de los m�f©todos de prueba. | Inspecci�f³n sint�f¡ctica de las declaraciones con Test/TestCase/TestCaseSource. |
| 12.3.1: una aserci�f³n | Se separaron las verificaciones independientes. Los callbacks de socorro registran observaciones; no contienen aserciones escondidas. | Una llamada Assert.That por m�f©todo de prueba; las expectativas anteriores se conservaron como casos independientes. |
| 12.3.2: AAA | Preparaci�f³n, ejecuci�f³n y verificaci�f³n separadas por una l�f­nea en blanco y sin comentarios de etiquetas. | Revisi�f³n de los bloques y ejecuci�f³n de la suite. Los casos de excepciones usan un delegado y una restricci�f³n de excepci�f³n. |
| 2.1.4: booleanos | Se ajustaron variables, par�f¡metros y propiedades; tambi�f©n referencias en XAML y notificaciones. | Inspecci�f³n de identificadores y compilaci�f³n de cliente y servidor. |
| 2.2.4: asincron�f­a | Se reemplaz�f³ Task.Wait del trabajador SMTP por await/WhenAny con tiempo l�f­mite; m�f©todos Task llevan Async al final. | Escenarios de SMTP, contrase�f±as y perfiles aprobados. |
| 3.6.3: ternarios anidados | La creaci�f³n de la excepci�f³n de transporte ahora usa switch. | Inspecci�f³n sint�f¡ctica de expresiones condicionales y pruebas de clasificaci�f³n. |
| 6.2: miembros | Constantes, campos est�f¡ticos, campos de instancia, constructores, propiedades y m�f©todos en el orden indicado. Se aline�f³ tambi�f©n la organizaci�f³n de dos puertos. | Inspecci�f³n de tipos, compilaci�f³n y pruebas. |
| 6.3.1â�,��?o6.3.2: using | Directivas ordenadas dentro de los grupos de System, dependencias y alias, sin separaci�f³n interna. | Revisi�f³n de cabeceras; no se tocaron proxies generados para cambiar estilo. |
| 3.4: var | Las inicializaciones con tipo no evidente usan tipo expl�f­cito. Se conserva var en construcciones evidentes, como new. | Revisi�f³n de expresiones de inicializaci�f³n y compilaci�f³n. |

Tambi�f©n se verific�f³ el l�f­mite de 120 caracteres en los archivos C# modificados, el formato CRLF/UTF-8 y
que no hubiera errores de espacios mediante git diff --check.

## Compatibilidad

- RequiresCurrentPassword pas�f³ a IsCurrentPasswordRequired; WasPasswordUpdated a HasPasswordBeenUpdated;
  RequiresSignIn a IsSignInRequired y WasEmailVerified a HasEmailBeenVerified. Se actualizaron consumidores.
- SuppressDelivery pas�f³ a ShouldSuppressDelivery en el trabajo interno de correo, sin modificar el contrato
  p�fºblico del flujo de credenciales.
- LoginResult conserva el nombre de mensaje `success` mediante MessageParameter, aunque su identificador C#
  ahora sea isSuccessful. Una prueba espec�f­fica verifica ese nombre publicado.
- No se cambiaron identificadores ni valores de enums, formato de hashes, tablas, conexiones o reglas de juego.
- SemaphoreSlim.Wait(0) se conserva: es una comprobaci�f³n inmediata de cupo y no una espera sobre una Task.
- ExceptionCapture es un apoyo exclusivo de pruebas para observar metadatos de una excepci�f³n esperada.
  Captura s�f³lo el tipo indicado; no incluye aserciones ni oculta excepciones de otros tipos.

## Evidencia y l�f­mites

Ejecuci�f³n final con Tests/Run-ProjectTests.ps1 desde una carpeta temporal nueva, restauraci�f³n, compilaci�f³n
completa y VSTest. Los resultados TRX quedaron en:

C:\Users\bridm_cg2p3j0\AppData\Local\Temp\MisionesBazas-Tests-644df395b3ef4554ba56980970f5900d\results

Las comprobaciones de estilo complementan la suite funcional; compilar por s�f­ solo no acredita el est�f¡ndar.
La inspecci�f³n sint�f¡ctica cubre los puntos indicados y no sustituye una auditor�f­a de todas las reglas del documento.
No se complet�f³ una nueva revisi�f³n visual de partidas ni una prueba de comunicaci�f³n entre las dos computadoras.
Las limitaciones de SQL/SMTP reales y la cobertura parcial de ramas especiales de las misiones siguen
indicadas en README.md. No se ejecutaron migraciones ni env�f­os SMTP reales durante esta revisi�f³n.

## Integración posterior con develop

Se integraron los seis commits del compañero hasta cbb7bcd, conservando las correcciones locales.
El único conflicto textual estuvo en MatchBoardViewModel: IsMatchInPlayableState conserva su ubicación
entre las propiedades e incluye el bloqueo por IsReconnectionOverlayVisible.

Se añadieron tres casos en TestsMatchBoardReconnection para estado conectado, desconexión de un compañero
y desconexión local. No son una prueba de reconexión real por Wi-Fi.

Se conservaron la centralización de endpoints, los cambios de SonarQube y la extracción de secretos del
compañero. La conexión SQL local se trasladó a los archivos ConnectionStrings.local.config ignorados,
sin cambiar la configuración versionada de su servidor ni ejecutar cambios de base de datos.
Se corrigieron sólo tres nombres locales booleanos en las clases nuevas de reconexión, sin cambiar la lógica.

El respaldo previo se conserva tanto en stash como en una carpeta local de IntegrationBackups.
No se creó un commit de integración ni se hizo push.

Comprobaci�n posterior al respaldo: 83 de los 85 archivos exclusivos de nuestras correcciones coinciden
exactamente con �l; los dos cambios adicionales son la gu�a y la inclusi�n del nuevo test de reconexi�n.
De los 125 archivos exclusivos del compa�ero, 123 quedaron id�nticos y s�lo dos recibieron los tres
renombrados booleanos indicados. Los 25 archivos compartidos se combinaron; uno requiri� resoluci�n manual.
Verificaci�n final tras esos renombrados: 1,691 casos aprobados, cero fallos y ning�n conflicto pendiente.
