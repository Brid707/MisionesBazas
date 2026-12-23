# Inicio de sesión: errores y ciclo de vida

## Alcance y compatibilidad

El inicio de sesión mantiene el contrato WCF dúplex existente: `Login` sigue siendo una operación
unidireccional y `LoginResult` conserva su acción SOAP, parámetros y datos. No se modifican los proxies
generados, el formato SHA-256, los estados de cuenta, las tablas ni la configuración mTLS.
La vista XAML no cambia. Los consumidores del puerto local `IAuthenticationClient` deben recompilarse:
la operación pasa a `SubmitLoginAsync` para esperar el resultado sin bloquear la interfaz.

## Flujo y concurrencia

- `AuthenticationClient` reserva un único intento y realiza la preparación y comunicación fuera del hilo WPF.
- `LoginRequestChannel` adapta el proxy generado; `ILoginRequestChannel` permite probar fallos sin conexiones reales.
- Cada intento crea su propio `LoginAttemptCallback`. Su finalización está protegida por exclusión mutua.
- El callback sólo deposita el resultado; la navegación y los avisos se ejecutan después desde el flujo del cliente.
- Un callback repetido, tardío, o perteneciente a una pantalla cerrada no activa otra sesión ni otro aviso.
- El cierre de la pantalla cancela y aborta el intento. No se reenvían credenciales automáticamente.
- `GameChannelCloser` centraliza la liberación del canal y su respaldo con `Abort`.

## Plazo de respuesta

El plazo total del intento deriva de `OpenTimeout + SendTimeout` del binding seleccionado.
Con la configuración actual son 5 + 15 segundos: cubre la apertura y un presupuesto de respuesta del servicio.
La espera comienza antes de abrir el canal. Al vencer, se fija un único resultado de tiempo de espera y se aborta
el canal para interrumpir una apertura o envío pendiente. Al finalizar antes, se cancela el temporizador.
No se cambia el tiempo de todos los servicios ni se inventa una nueva capacidad sin referencia a configuración.
Este presupuesto debe validarse con latencias reales entre las computadoras; las pruebas unitarias verifican
la expiración mediante un reloj controlado y no acreditan rendimiento en la red local.

## Fallos y capas

- Configuración del proxy, URI, permisos y criptografía local se convierten en el aviso de configuración existente.
- Conexión, tiempo de espera y comunicación mantienen sus categorías existentes.
- La ausencia de callback y los eventos de canal cerrado o fallido terminan el estado de carga.
- `LoginViewModel` exige identificador positivo, nombre y token antes de guardar la sesión y abrir el menú.
- `UserRepository` traduce los fallos conocidos de consultas, configuración y actualización del último acceso
  a `UserAccountStorageException`, conservando la causa interna y registrando sólo operación y tipo de excepción.
- Esa excepción pertenece a Application, sin referencias a SQL, EF o WCF, y deriva de `InvalidOperationException`
  para conservar los consumidores anteriores. `UserLoginService` captura el tipo específico y conserva el rechazo
  público de almacenamiento existente; los defectos de programación no se reclasifican como errores de BD.

## Estándar v2.4

Se aplican 2.2.4 (Task/Async y await), 9.1–9.3 (tipos específicos, causa y recuperación explícita),
10.1 (dependencias mediante abstracciones), 11 (bitácoras sin credenciales), 12 (AAA y una aserción),
15.2 (comandos y disponibilidad), 16.2.3 (confirmación de operaciones unidireccionales),
16.3.2 (CloseOrAbort) y 16.4.1 (canal protegido).
La cancelación del temporizador y el cambio de estado WCF posterior a Abort se absorben únicamente cuando
el intento ya tiene un resultado terminal; no se utiliza un manejador global que oculte fallos desconocidos.
Los proyectos nuevos de pruebas siguen la separación por proyecto de producción. InternalsVisibleTo
permite probar los adaptadores sin convertirlos en API pública; DynamicProxyGenAssembly2 habilita los dobles
NSubstitute de interfaces y métodos virtuales internos.

## Pruebas

- Client.Model.Tests: callback ausente, duplicado, tardío, cancelación, un solo canal, apertura/envío interrumpidos
  por vencimiento y traducción de errores del canal.
- Client.ViewModel.Tests: respuesta incompleta, avisos, estado de carga y disponibilidad del comando.
- Server.Services.Tests: errores específicos de almacenamiento y fallos del callback.
- Server.Persistence.Tests: SaveChanges fallido, consultas indisponibles, configuración y preservación de la causa.

Estas pruebas no envían correos, no escriben en la base real y no sustituyen una prueba mTLS entre dos equipos.
