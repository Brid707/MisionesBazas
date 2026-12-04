# Baja lógica de cuentas con anonimización

Implementación local; sin commit ni push. No se ejecutan migraciones ni eliminaciones en la base real.

## Comportamiento

- Perfil ofrece «Eliminar cuenta» únicamente a cuentas registradas. La confirmación solicita la contraseña actual.
- El servidor obtiene el propietario desde su sesión; el contrato no admite un identificador de cuenta destino.
- Se rechaza la eliminación mientras exista participación en un lobby o partida. La comprobación utiliza
  el mismo bloqueo por cuenta que la admisión al lobby y las operaciones de credenciales.
- Las contraseñas mantienen el SHA-256 existente. El canal WCF conserva mTLS y su configuración actual.
- La transacción comprueba nuevamente la contraseña y el estado activo antes de anonimizar.
- Tras confirmar el commit se revocan sesiones, códigos y permisos de restablecimiento en memoria.
- El cliente limpia la caché propia y el historial de navegación al salir, para impedir volver a pantallas
  privadas de la cuenta mediante «Atrás».
- Una respuesta perdida muestra «resultado no confirmado». No se reenvía automáticamente ni se permite repetir
  desde ese diálogo. Al cerrarlo se limpia la sesión local y se vuelve al inicio para comprobar el acceso.

## Persistencia y normalización

No se agrega ninguna tabla ni columna de producción. Se reutilizan las relaciones existentes:

| Entidad | Efecto |
| --- | --- |
| `User` | Conserva `IdUser`, cambia `Status` a baja, sustituye el nombre por un identificador anónimo único y limpia correo, contraseña, última conexión y verificación de correo. |
| `PlayerProfile` | Conserva su relación 1:1 mediante `IdUser`; limpia nombre visible, biografía y referencia de fotografía. |
| `Friendship` | Elimina relaciones aceptadas y solicitudes pendientes en ambas direcciones. No crea listas de amigos duplicadas. |
| `PlayerBlock` | Elimina relaciones de bloqueo asociadas a la cuenta. |
| Historial, experiencia y sanciones | Conserva las referencias al identificador técnico; no elimina al usuario físico ni deja claves foráneas huérfanas. |

Los códigos del flujo vigente siguen en memoria del servidor. Si existe la antigua tabla opcional
`AccountVerificationCode`, la transacción limpia únicamente sus registros asociados a la cuenta eliminada.
No se adopta esa tabla como almacén nuevo de códigos ni se modifica su esquema.

La limpieza y el cambio de estado son una sola transacción serializable. Las nuevas solicitudes, bloqueos,
biografías y referencias de fotografía comprueban el estado activo dentro de sus transacciones para impedir
que una operación atrasada restaure datos o relaciones.

La fotografía física utiliza el almacenamiento existente. Un fallo de limpieza se registra sin revertir una
baja ya confirmada. El identificador antiguo deja de entregar bytes aunque el archivo no pueda borrarse por
un problema del sistema de archivos; su limpieza física deberá revisarse si la bitácora reporta ese fallo.

## Clases y relaciones principales

| Capa | Componentes | Responsabilidad |
| --- | --- | --- |
| Aplicación | `AccountDeletionUseCase`, `AccountDeletionDependencies`, `IAccountDeletionUseCase` | Autoriza la baja propia y coordina sus efectos. |
| Aplicación | `AccountAnonymizationOutcome`, `AccountDeletionStatus`, `AccountDeletionPersistenceException` | Construye resultados coherentes y distingue un commit de resultado desconocido. |
| Aplicación | `IAccountDeletionRepository`, `IAccountParticipationGuard`, `IAccountDeletionPublisher` | Puertos secundarios; no conocen EF, WCF ni WPF. |
| Aplicación/infraestructura | `IAccountOperationLock`, `MemoryAccountCredentialChallengeStore`, `AccountAccessPolicy`, `LobbyUseCase` | Reutilizan los bloqueos existentes y evitan una sesión o admisión concurrente posterior a la baja. |
| Persistencia | `AccountDeletionRepository` | Implementa una única transacción de anonimización; la desactivación interna anterior delega aquí. |
| Persistencia | `PlayerProfileRepository`, `FriendshipRepository`, `AccountCredentialRepository` | Filtran cuentas activas y evitan restaurar datos de una cuenta dada de baja. |
| Servicios/Host | `AccountManagementService`, `AccountDeletionPublisher`, callback `OnAccountDeleted` | Mapea contratos y publica la invalidación después del commit, fuera del bloqueo por cuenta. |
| Cliente/Model | `AccountManagementClient`, `FriendshipClient`, `FriendshipSession`, `ProfileImageCache` | Conservan el transporte actual, reciben la invalidación y descartan datos atrasados. |
| Cliente/ViewModel | `AccountDeletionViewModel`, `AccountAvailabilitySubscription` | Confirma, presenta resultados y distribuye cambios en el contexto de la interfaz. |
| Cliente/ViewModel | `FriendsViewModel`, `SendFriendRequestViewModel`, `ManageFriendRequestViewModel`, `PlayerProfileViewModel`, `PlayerProfileCommands` | Retiran amigos, solicitudes e invitaciones; limpian perfiles abiertos y verifican el perfil antes de abrirlo por ID. |
| Cliente/View | `AccountDeletionWindow`, recursos ES/EN | XAML declarativo; code-behind limitado a entrada de contraseña y ciclo de vida de la ventana. |

Los observadores registrados reciben solamente el ID de la cuenta eliminada. La notificación incluye también
observadores que tengan abierto un perfil sin una amistad. Las consultas públicas conservan los permisos de
invitados limitados al lobby.

La interfaz retiene marcas de cuentas eliminadas durante la vida del proceso para impedir que una respuesta
vieja vuelva a mostrarlas. Al reabrir una vista se consultan datos autoritativos. Mientras permanece abierta,
se reconcilia cada 30 segundos, sin refrescos solapados; esto recupera notificaciones perdidas por desconexión.
Un fallo de conexión no se interpreta como eliminación. Las suscripciones se liberan al cerrar o descargar vistas.

## Estándar aplicado

- 2.2.2: firmas propias de hasta tres parámetros; dependencias agrupadas por responsabilidad.
- 2.14.1: resultados construidos de forma controlada; las listas de afectados se copian defensivamente.
- 3.3.1, 3.4 y 3.5.1: Allman, `var` cuando el tipo es evidente y líneas de hasta 120 caracteres.
- 3.6: sin ternarios anidados ni ternarios para ejecutar acciones con efectos secundarios.
- 6.1: la extensión parcial del contexto EF está separada para no editar código generado.
- 6.2 y 6.3: orden de miembros y de directivas `using` por grupos.
- 7: documentación de contratos y responsabilidades relevantes; sin comentarios redundantes en propiedades.
- 12.3: pruebas AAA con una aserción y nombres `Metodo_Estado_Esperado`.
- Persistencia: SQL parametrizado, transacciones y conservación de claves y relaciones; no hay nueva
  desnormalización ni duplicación de datos personales.
- Contratos: DTO y enums explícitos; conversiones entre aplicación y transporte mediante `switch`.
- Internacionalización: recursos en español/inglés; colores y estilos existentes centralizados.

No fue necesario proponer una excepción nueva al estándar.

## Pruebas

La solución raíz incluye pruebas de aplicación, contratos, cliente, presentación y un nuevo proyecto
`Tests/Server.Persistence.Tests` para persistencia real aislada.

Las pruebas SQL requieren autorización explícita mediante una variable del proceso. Crean una base
`MisionesBazasDeletionTests_<GUID>` y la eliminan al terminar. No usan la base de la aplicación:

```powershell
$env:MISIONES_BAZAS_RUN_SQL_TESTS = '1'
$env:MISIONES_BAZAS_TEST_SQL_SERVER = '.\SQLEXPRESS'
```

La cuenta de Windows que ejecuta las pruebas necesita permisos para crear y eliminar esa base temporal.
Sin la variable de autorización, las pruebas SQL se omiten.

Se comprueban anonimización, rollback, relaciones, historial, códigos antiguos, rechazo de modificaciones
posteriores, permisos, concurrencia, invalidación de códigos, resultado no confirmado, limpieza de perfiles
abiertos y caché ante respuestas atrasadas. Las pruebas de recursos cubren ambos idiomas.

El esquema SQL de `AccountDeletionFixture.sql` es exclusivamente una fixture de pruebas y nunca se debe
aplicar a producción. La extensión parcial de EF y las fábricas de contexto permiten inyectar esta conexión
sin modificar los archivos de conexión locales.

## Despliegue y límites de verificación

Se deben actualizar cliente y servidor juntos para utilizar la operación y el callback nuevos. No se eliminan
operaciones existentes ni se cambian direcciones, certificados o mecanismos de seguridad.

La revisión local no sustituye una prueba entre las dos computadoras con la versión actualizada del servidor.
Los fallos del sistema de archivos deben consultarse en la bitácora; no se promete que una limpieza rechazada
por Windows haya eliminado físicamente el archivo.

## Verificación local del 4 de diciembre de 2026

- Compilaron la solución raíz y las soluciones independientes de cliente y servidor, sin errores.
- La compilación raíz registró cero advertencias.
- Pasaron **2016 pruebas**, sin fallos ni omisiones, en 11 proyectos.
- Se incluyen 14 pruebas SQL reales en una base temporal aislada, con claves primarias y foráneas.
- La prueba WPF confirmó que había historial privado antes de salir y que ya no se podía volver con «Atrás».
- Se revisaron las ventanas de confirmación y resultado no confirmado en español e inglés.
- Se revisaron los cambios contra el estándar y se ejecutó `git diff --check`.
- Ninguna cuenta real fue eliminada; no se aplicó una migración de producción ni se hizo commit/push.

El reporte completo se genera en `Tests/Server.Persistence.Tests/bin/VerifiedResults/` (archivos ignorados por Git).
Estos resultados indican casos ejecutados, no un porcentaje de cobertura exhaustiva del proyecto.
