# Cambio de contraseña desde el perfil: manejo de fallos

## Flujo y responsabilidades

- `ProfileViewModel` separa permiso de administrar la cuenta, apertura única del diálogo y salida de sesión.
  El bloqueo de apertura no se utiliza como regla de autorización de eliminar cuenta.
- `WpfAccountCredentialDialogService` reutiliza el límite de presentación y libera el modelo con `using`,
  incluso cuando falla la construcción de `ChangePasswordWindow`.
- `AccountCredentialPresentationBoundary` traduce fallos específicos de WPF a `AccountCredentialDialogException`.
- La excepción conserva los tres constructores existentes y agrega uno de tres parámetros para indicar
  `IsSignInRequired` cuando la ventana falla después de guardar o de recibir un resultado no confirmado.
  Es un tipo local de presentación, no un contrato WCF.
- `AccountPasswordEntryViewModel` conserva el guardado compartido, la cancelación y el bloqueo tras un resultado
  no confirmado. Para `NotAllowed`, el perfil muestra contraseña actual/sesión; recuperación conserva su mensaje.
- `IAccountExitNavigation` agrega `ReturnToSignInAndClearHistory`. El adaptador WPF implementa ese recorrido
  y reutiliza la limpieza de historial existente. Las firmas WCF no cambian.
- Si no abre el diálogo, la sesión se conserva. Si el guardado exige iniciar sesión, se limpia la sesión local.
  Una navegación fallida no restaura credenciales ni vuelve a guardar; el aviso indica cerrar y reabrir el juego.

## Autorización del servidor

`AccountAccessPolicy` consulta sanciones antes de autorizar el cambio. Un error de esa consulta no debe
permitir el guardado ni salir como un fallo WCF no previsto.

`ChatInfractionRepository` centraliza apertura, cierre y traducción en un único límite de persistencia.
Conserva las transacciones y los bloqueos existentes. Agrega traducción de fallos de configuración/proveedor,
y limita la captura de argumentos inválidos a la apertura de conexión para no ocultar errores del callback.
Los errores conservan su causa, pero la bitácora solo contiene nombre de operación y tipo de excepción.

`AccountCredentialService` captura `ChatModerationPersistenceException` y reutiliza el resultado conservador
de las operaciones de contraseña. No se anuncia éxito ni se omite la autorización cuando la consulta falla.

## Estándar y compatibilidad

- DRY: una sola ejecución de persistencia y reutilización del límite WPF.
- 9.2.1: causa original conservada; 9.3.1 y 9.3.3: capturas específicas con recuperación o registro.
- 15.2.2: disponibilidad de comandos y protección contra apertura repetida.
- 15.3.2: tipos WPF dentro del adaptador, no en ViewModel.
- 14.4.2: avisos nuevos en recursos español e inglés.
- 16.2.3: respuesta controlada del servicio sin detalles internos.
- 12.2.1, 12.3.1 y 12.3.2: pruebas de tres partes, una aserción y AAA.

No se modifican XAML, imágenes, proporciones, contratos WCF, certificados, hashes ni esquema SQL.
La nueva referencia de pruebas a Domain es necesaria para el tipo retornado por la consulta de sanciones;
no introduce una referencia nueva desde el cliente al servidor.

## Pruebas

Las cinco pruebas iniciales reprodujeron fallos antes de corregir producción.
La cobertura nueva incluye apertura y limpieza, fallo de presentación tras guardar, cancelación de navegación,
limpieza de historial, conservación/cierre de sesión, invitados, reentrada y fallos de almacenamiento.
También verifica los avisos bilingües y que recuperación conserve su mensaje de rechazo anterior.

Las pruebas no actualizan cuentas reales ni ejecutan migraciones. El recorrido entre computadoras requiere
una prueba posterior con una cuenta de prueba y el servidor remoto.
