# Configuración local del correo del servidor

Estos archivos se pueden compartir por Git. No contienen una contraseña de Google.

## En la computadora que ejecutará Host.exe

1. Detén el servidor.
2. Abre PowerShell con la misma cuenta de Windows que ejecutará Host.exe.
3. Desde esta carpeta ejecuta `./Configure-GmailLocal.ps1`.
4. Introduce el correo remitente y, en la entrada oculta, la contraseña de aplicación de Google.
5. Reinicia el servidor y prueba el registro con una cuenta de prueba.

No se necesita ejecutar el script en computadoras que sólo usan el cliente. Si Windows bloquea
scripts descargados, revisa el archivo y utiliza `Unblock-File ./Configure-GmailLocal.ps1`.
Las políticas de una computadora administrada pueden requerir asistencia de su administrador;
no cambies permanentemente la política global de PowerShell para ejecutar este archivo.

## Dónde se guarda cada dato

| Archivo | Ubicación | ¿Se comparte por Git? |
| --- | --- | --- |
| Configure-GmailLocal.ps1 | Esta carpeta | Sí; sólo contiene el procedimiento |
| smtp.config.example | Esta carpeta | Sí; sólo contiene un remitente ficticio |
| smtp.config | %LOCALAPPDATA%/MisionesBazas/Server/Configuration | No |
| smtp-secret.bin | La misma carpeta local externa | No; contraseña protegida con DPAPI |
| account-challenge-secret.bin | La misma carpeta local externa | No; clave de retos creada por el servidor |

El script crea los archivos locales; no carga automáticamente `smtp.config.example`.
La plantilla sólo documenta el formato editable. Para cambiar el correo o la contraseña,
ejecuta el script nuevamente en la computadora del servidor. No agregues un atributo de
contraseña a la plantilla ni a App.config.

DPAPI CurrentUser vincula el secreto a la identidad de Windows de ese equipo. No copies
smtp-secret.bin desde otra computadora esperando que funcione. El administrador del servidor
puede acceder a credenciales usadas por su proceso; esta protección no lo impide.

## Conexión y requisitos

El adaptador existente usa smtp.gmail.com, puerto 587 y STARTTLS. No permite un canal SMTP
sin protección ni deshabilita la validación del certificado. Las plantillas de correo se
seleccionan mediante es-MX/en-US por solicitud, de forma independiente entre jugadores.

El script no envía correos, no aplica migraciones y no cambia la conexión SQL. Antes de
probar el flujo real, se debe revisar y aplicar por separado la migración
`Server/Persistence/Migrations/003_AccountEmailCredentials.sql` en la base del servidor.
La migración añade únicamente User.IsEmailVerified: conserva verificadas las cuentas existentes
y deja pendientes las nuevas. No crea tablas de códigos ni de autorizaciones. No se ejecuta
automáticamente al compilar ni al iniciar el servidor.

Los códigos, sus intentos, los límites de reenvío y las autorizaciones de recuperación viven
sólo en memoria del servidor. Un reinicio los invalida y restablece los contadores temporales.
Se puede solicitar un código nuevo desde la ventana existente; al iniciar sesión con una
cuenta pendiente y contraseña correcta, el cliente retoma la verificación sin crear sesión.

También se deben desplegar juntos el servidor y cliente compatibles con los nuevos contratos.

Las claves concretas y los archivos locales nunca deben incluirse en un commit. .gitignore
excluye los tres nombres privados, incluso si se copian accidentalmente al repositorio.
Las exclusiones no protegen un secreto pegado en otro archivo ni uno que ya estuviera versionado.

## Límites y verificación del estándar v2.4

| Regla | Aplicación en este cambio |
| --- | --- |
| 2.2.2, 4.1.1, 4.3.1 | Hasta tres parámetros propios, tres niveles de control y un retorno por método. |
| 2.3.3, 2.10.1 | Capacidades y tiempos nombrados, con rechazo definido al agotarse. |
| 3.1–3.7, 6.3 | Allman, cuatro espacios, líneas de hasta 120 caracteres, imports ordenados y .editorconfig. |
| 4.5.1, 10.1 | Controles compartidos y puertos para SQL, memoria, criptografía y correo. |
| 9 y 11 | Excepciones específicas, causa conservada y diagnóstico sin contraseñas, códigos o correos completos. |
| 13 | Una columna bit en User, sin duplicar el correo ni crear tablas de códigos. |
| 14 y 15 | Recursos español/inglés, colores existentes, comandos MVVM y code-behind de presentación. |
| 16 | DTO WCF explícitos, límites de entrada, autorización y transporte protegido. |

Los valores son límites iniciales para este proyecto, no una certificación de rendimiento:

- Memoria: 2048 retos retenidos hasta una hora y 1024 permisos de recuperación. El tamaño
  queda acotado; al llenarse se rechazan nuevas solicitudes. Se verificó la saturación de
  retos con 2049 solicitudes distintas y el rechazo de la adicional.
- Sincronización: 64 objetos reutilizados por cuenta; SQL no mantiene el bloqueo global
  de la colección. Se verificó que otra cuenta avanza mientras una operación SQL espera.
- Códigos: seis dígitos, diez minutos y cinco intentos; reenvío tras 60 segundos. Límites
  de cinco solicitudes por correo/hora y veinte por origen/diez minutos, en memoria.
- Admisión: 120 operaciones por minuto por instancia; WCF admite ocho llamadas concurrentes,
  32 sesiones y mensajes de hasta 8192 bytes. Evita trabajo y asignaciones sin límite;
  la capacidad real bajo carga debe medirse antes de ampliar el despliegue.
- SMTP: 32 mensajes en cola y un trabajador; timeout configurado de cinco segundos.
  La espera incluye comportamiento del sistema/proveedor y no garantiza un tiempo absoluto.
- SQL: conexión con timeout de cuatro segundos, sin reconexión automática; comandos con
  timeout de cinco segundos. Una indisponibilidad devuelve un resultado público controlado.
- Configuración SMTP local: documento y archivo protegido acotados a 4096 bytes/caracteres
  según el lector; exceder el límite deja el correo sin configurar, sin usar secretos del cliente.

El correo en confirmaciones conserva hasta tres caracteres iniciales y el dominio:
`menbridget@example.com` se presenta como `men***@example.com`. Las partes locales cortas
ocultan al menos un carácter. Las entradas del formulario siguen siendo visibles al escribir.

La tríada CIA se aplica mediante confidencialidad del canal y de las credenciales, integridad
por propósito/consumo único y disponibilidad por límites y respuestas controladas. SHA-256
hexadecimal se mantiene por compatibilidad con las cuentas existentes. El SAD se actualizará
por separado. Estas decisiones no se presentan como mandatos específicos de Gmail del estándar.

## Configuración local de WCF y transporte mTLS (Estándar v2.4, apartado 16.4.1)

Todos los servicios WCF (`PlayerProfileService`, `AccountCredentialService`, `UserLoginService`,
`AccountManagementService`, `LobbyService`, `FriendshipService`, `FriendsRequestService` y
`ProfileImageService`) utilizan `NetTcpBinding` con `SecurityMode.Transport`,
`TcpClientCredentialType.Certificate`, `ProtectionLevel.EncryptAndSign` y `SslProtocols.Tls12`
(TLS 1.2 mutuo respaldado por una CA raíz local).

- **Decisión arquitectónica:** mTLS con certificados X.509 en `CurrentUser` permite cifrar,
  firmar y autenticar ambos extremos tanto en `localhost` como en redes locales (LAN) sin
  dominio Active Directory ni privilegios de administrador local. `ChainTrust` valida firma,
  vigencia, cadena hacia `CN=TrickTakingMissionsRootCA` y propósito EKU; `revocationMode="NoCheck"`
  evita consultas CRL/OCSP inexistentes en una CA local sin desactivar la validación de confianza.
- **Identidad del servidor:** los clientes validan `<identity><dns value="TrickTakingMissionsServer" />`,
  lo que permite conectar por `localhost` o por dirección IP LAN sin deshabilitar la verificación.

### Aprovisionamiento en el equipo del servidor (y pruebas en `localhost`)

1. Detén `Host.exe` y `View.exe`.
2. Abre PowerShell con la misma cuenta de Windows que ejecutará `Host.exe`.
3. Desde esta carpeta ejecuta `./Configure-TlsCertificates.ps1`.
4. Si otros equipos se conectarán por LAN, indica la IP LAN del servidor y responde `s` para
   exportar el paquete de cliente en `%LOCALAPPDATA%/MisionesBazas/Server/Configuration/TlsExport`.
5. Reinicia `Host.exe` y `View.exe`.

### Instalación en equipos cliente (LAN)

1. Copia únicamente `TrickTakingMissionsRootCA.cer` y `TrickTakingMissionsClient.pfx` desde la
   carpeta `TlsExport` del servidor al equipo cliente (nunca copies la clave privada del servidor
   ni subas archivos `.pfx`/`.cer` a Git).
2. En el equipo cliente ejecuta `./Install-ClientTlsCertificate.ps1` e indica la carpeta donde
   copiaste ambos archivos y la contraseña temporal del `.pfx`.
3. Actualiza las direcciones `net.tcp://<IP_DEL_SERVIDOR>:8090/...` en `View.exe.config` (o
   `App.config` antes de compilar), conservando `<identity><dns value="TrickTakingMissionsServer" />`.

### Sincronización con `App.local.config`

Si existe `Server/Host/App.local.config`, `Server/Directory.Build.targets` lo usa como
configuración completa al compilar. Un archivo local antiguo puede ocultar los bindings
nuevos de App.config. Conserva tu sección connectionStrings, pero mantén system.serviceModel
sincronizado con App.config, incluidos `PlayerProfileBinding`, `SecureSessionBinding` (con
`Transport`, `Certificate`, `EncryptAndSign` y `Tls12`) y `<serviceCredentials>`.
No copies la conexión privada de otra computadora ni cambies a `SecurityMode.None` para evitar
el error. Después recompila y reinicia Host; un proceso abierto no recarga esa configuración.

## Fallos posteriores a aceptar una solicitud

ChallengeIssued confirma la admisión de la solicitud, no la entrega del correo.
Las cuentas elegibles y no elegibles usan la misma cola acotada; los trabajos no elegibles
se descartan sin contactar con SMTP. Una cola llena rechaza ambas clases de solicitud de
la misma manera y conserva los límites de reenvío. No existe seguimiento público por solicitud.

El trabajador captura fallos SMTP y continúa con el siguiente trabajo, sin reintentar
automáticamente: un fallo de conexión puede dejar incierto si el proveedor aceptó el mensaje.
La bitácora contiene únicamente el código SMTP y plantillas estáticas; nunca el mensaje
original de la excepción, destinatarios, contraseñas ni códigos. Incluso una aceptación SMTP
no acredita llegada a la bandeja. El usuario puede solicitar otro código tras la espera.

Estándar v2.4: 2.14.1 (resultado coherente), 9.3.3 (absorción específica con diagnóstico y
continuidad segura), 11 (bitácora estructurada), 14 (recursos de idioma). La separación entre
el puerto de aplicación y el adaptador SMTP conserva la arquitectura hexagonal. No se agregan
contratos WCF, tablas, credenciales ni consultas periódicas. No se infiere indisponibilidad
general del proveedor a partir de un rechazo particular de un destinatario.

## Avisos de confirmación del código

El puerto del almacén devuelve EmailChallengeConfirmationResult, exclusivo de aplicación.
El coordinador traduce el resultado a los estados públicos InvalidCode, CodeExpired,
CodeUnavailable, AttemptsExceeded o Unavailable, conservando el contrato WCF existente.
Un desafío ausente, consumido o sustituido comparte CodeUnavailable. Se comprueba propósito,
consumo, vencimiento y presupuesto antes de comparar el código; el último fallo agota los intentos.
Los desafíos de cuentas no elegibles conservan el mismo ciclo de rechazos y nunca autorizan acceso.
La persistencia fallida no consume el código ni se presenta como error de digitación.

El ViewModel bloquea confirmar cuando se necesita otro código y se restablece únicamente
tras un reenvío aceptado. El servidor mantiene las validaciones aun con un cliente modificado.
No se publica el contador de intentos ni se añaden tablas o campos WCF.
Estándar v2.4: 2.14.1 (resultados coherentes), 16.2.2 y 16.2.3 (traducción y rechazos),
14 y 15 (recursos localizados y MVVM). El enum interno no se serializa ni depende de WCF.

## Desconexión durante el cambio de contraseña

ResetPassword y ChangeOwnPassword pueden devolver PasswordUpdateUnconfirmed. Significa que
no hay confirmación suficiente: no representa éxito ni acredita que SQL haya revertido.
El cliente abre el canal antes de invocar; los fallos anteriores a la invocación mantienen
Unavailable. Una respuesta perdida después de comenzar la llamada se clasifica conservadoramente
como no confirmada. No se reenvía automáticamente ninguna de las operaciones.

AccountCredentialDatabase ya conserva la excepción interna y registra solo su categoría.
No se añade una clasificación de precisión ficticia: su envoltura abarca apertura, ejecución
y Commit, por lo que el servicio clasifica conservadoramente los fallos de almacenamiento
de las operaciones de contraseña. Los demás flujos conservan sus resultados existentes.
No se modifica AccountCredentialStorageException ni el esquema SQL.

El ViewModel limpia las entradas y bloquea nuevos envíos cuando el resultado es incierto.
RequiresSignIn distingue la navegación de WasPasswordUpdated, que solo se activa tras éxito
confirmado. Los diálogos indican al llamador que salga del flujo; el perfil limpia únicamente
su sesión local y vuelve al login. No se afirma que el servidor haya revocado una sesión.
El permiso de recuperación sigue consumiéndose antes de persistir y no vuelve a habilitarse.
Si la contraseña nueva no funciona, se inicia una recuperación nueva con otro código.

Estándar v2.4: 2.14.1 (resultado coherente), 9.2.1 (causa original en persistencia),
9.3.3 (fallo específico y respuesta segura), 14 y 15 (localización y MVVM), 16.2.3 (resultado
público documentado). Se conserva la forma de los contratos WCF y se agrega únicamente un
valor de Status; deben desplegarse cliente y servidor actualizados para mostrar el aviso.
Las pruebas simulan pérdida antes y después de persistir sin tocar la base real ni enviar correos.

## Clasificación local de errores del cliente

AccountCredentialClientFailure clasifica conexión, timeout, configuración y negociación de
seguridad únicamente dentro del adaptador. Se reutiliza Status del resultado local; no se
agregan campos o contratos WCF. ConnectionFailed, ConnectionTimeout y ClientConfigurationInvalid
se resuelven mediante recursos es-MX/en-US en los consumidores existentes.

El diagnóstico contiene categoría, operación y etapa (Configuration, ChannelOpening o Submitted),
sin texto de la excepción, direcciones, correos, códigos ni tokens. Un endpoint inaccesible no
prueba falta de internet; también puede ser servidor apagado, firewall o dirección incorrecta.
Los errores de seguridad se muestran como fallo de conexión sin sugerir desactivar el cifrado.

Cuando un cambio de contraseña ya comenzó, PasswordUpdateUnconfirmed prevalece sobre la causa
técnica; el adaptador sigue registrando esa causa. Los fallos de apertura/configuración permiten
reintento manual. No se agregan reenvíos automáticos ni se altera el consumo único de permisos.
Login conserva su adaptador dúplex y usa los mismos avisos, apertura explícita y diagnóstico
sin detalles sensibles. GameChannelCloser permanece en finally del adaptador de credenciales.

Estándar v2.4: 9.1.2 (catch específicos antes de sus bases), 9.3.3 (respuesta segura y registro),
11 (plantillas estructuradas), 14 y 15 (localización y MVVM), 16.3.2 (CloseOrAbort).
El enum no se serializa y los ViewModels no reciben excepciones WCF desde el adaptador.
Las pruebas usan fallos controlados y canales simulados; no validan conectividad entre equipos.
