# Recuperación de contraseña: manejo de fallos

## Responsabilidades y reutilización

- `ForgotPasswordViewModel` valida la respuesta antes de activar el ingreso de código,
  cancela al cerrar y no modifica propiedades tras su liberación.
- `AccountEmailChallengeResponseValidator` conserva una sola validación de los datos del código.
- `AccountCredentialPresentationBoundary` centraliza las capturas específicas de creación y navegación WPF.
  Es necesaria porque el mismo límite aparece en la composición, la navegación y los diálogos.
  Traduce a `AccountCredentialDialogException` conservando `innerException`; no captura errores genéricos.
- `WpfAccountCredentialDialogService` libera el modelo de restablecimiento incluso si la ventana no se construye.
- `ClientCompositionRoot` libera el modelo si falla la creación de la página de código.
- `ForgotPasswordWindow` libera el modelo de la página si la navegación se cancela o la ventana se cierra.
  Su code-behind solo gestiona presentación y recursos, sin reglas de contraseña.
- `RecoverPasswordViewModel` solicita un código nuevo cuando la autorización ya se emitió y el restablecimiento
  no pudo abrirse o el usuario cerró su ventana. No restaura códigos consumidos.
- `AccountPasswordEntryViewModel` valida los estados de respuesta y mantiene bloqueado el guardado
  cuando su resultado no puede confirmarse. El cambio autenticado y el restablecimiento siguen separados.
- `AccountCredentialClient` conserva `PasswordUpdateUnconfirmed` ante respuestas nulas o estados desconocidos
  después de enviar una operación de contraseña. No reenvía automáticamente.

## Confidencialidad y compatibilidad

La solicitud no revela si existe la cuenta. Una respuesta inesperada `AccountUnavailable` se presenta como
indisponibilidad genérica. Las bitácoras de presentación solo registran el tipo de excepción, sin correo,
contraseña, código ni autorización. La composición suministra el logger mediante el contexto existente.

No se cambian contratos WCF, enums transmitidos, mTLS, XAML, hashes ni tablas.
Los códigos y autorizaciones siguen en memoria. La autorización de restablecimiento no se reutiliza
si falla la escritura: el usuario debe obtener otra. Esto conserva la protección contra duplicados.
La cancelación local no revierte una escritura o un correo ya aceptado por el servidor.

## Estándar v2.4 (2)

- DRY: validación y traducción de errores compartidas en componentes dedicados.
- 2.2.4: métodos Task con Async y await, sin bloqueos .Wait() ni .Result.
- 9.2.1: conservación de la causa original.
- 9.3.1 y 9.3.3: capturas específicas y cancelación esperada documentada.
- 15.1.2 y 15.3.2: responsabilidades de presentación separadas de reglas y tipos WPF fuera de ViewModel.
- 15.2.2: bloqueo de comandos durante solicitudes y tras resultados de guardado inciertos.
- 14.4.2: avisos nuevos en recursos español e inglés.
- 16.2.2 y 16.3.2: interpretación de transporte en Model y reutilización de GameChannelCloser.
- 12.2.1, 12.3.1 y 12.3.2: pruebas con nombres en tres partes, una aserción y separación AAA.

## Evidencia y límites

Las 14 pruebas iniciales fallaron con la versión anterior y pasan tras la corrección.
Se agregan comprobaciones de respuestas nulas e incompletas, cancelación, respuestas tardías,
fallos de ventana, liberación de contraseñas, recursos bilingües y resultados no confirmados.
Se conserva la cobertura existente de límites, autorizaciones consumidas, reinicio y concurrencia del servidor.

No se realizan envíos SMTP reales ni cambios en la base de datos durante las pruebas locales.
La conexión real entre computadoras sigue requiriendo una prueba con el servidor remoto.
