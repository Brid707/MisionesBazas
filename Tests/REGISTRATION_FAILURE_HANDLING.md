# Registro: errores, cancelación y compatibilidad

## Resultado observable

La vista no abre la verificación con un desafío incompleto. Antes de mostrarla valida identificador,
correo enmascarado y fecha de reenvío. Una respuesta nula, desconocida o no confirmada produce una guía
localizada para intentar iniciar sesión y retomar la verificación de una posible cuenta pendiente.
No se afirma que el correo llegó a la bandeja ni que cancelar el cliente haya deshecho una escritura SQL.
Las contraseñas se limpian al terminar y al salir; una respuesta tardía no navega después de cerrar la página.

## Comunicación

IAccountCredentialClient conserva ExecuteAsync con dos parámetros y agrega una sobrecarga con CancellationToken.
El registro usa esa sobrecarga; los demás flujos pueden seguir utilizando la firma previa.
AccountCredentialRequestContext agrupa operación, solicitud, cancelación y recursos locales para respetar
el máximo de tres parámetros. No es un contrato WCF y nunca se serializa.
El canal se aborta al cancelar y se libera mediante GameChannelCloser. No se reenvían solicitudes automáticamente.

Los fallos de apertura mantienen los avisos de conexión o configuración. Un fallo de comunicación tras enviar
RegisterPendingAccount produce el estado local tipado RegistrationUnconfirmed únicamente en el cliente. Los cambios de contraseña
conservan PasswordUpdateUnconfirmed; recuperación mantiene sus respuestas neutras.

## Capas y excepciones

- AccountCredentialCryptographyException pertenece a Application y traduce errores conocidos del proveedor
  en Persistence. Los algoritmos, parámetros, codificaciones y formatos anteriores se conservan.
- AccountCredentialDatabase y AccountCredentialSqlSession acotan InvalidOperationException a configuración y
  llamadas concretas del proveedor, sin capturar toda la lógica del caso de uso. Se conserva la causa original.
- BlockedAccountEmailRepository reutiliza UserAccountStorageException para sus fallos de almacenamiento.
- AccountCredentialService traduce esos errores a los resultados públicos existentes, sin detalles sensibles.
- AccountCredentialDialogException pertenece a ViewModel. WpfAccountCredentialDialogService traduce errores de XAML,
  recursos y apertura; RegisterViewModel no conoce excepciones de WPF. El modelo del diálogo se libera incluso
  si la creación de la ventana falla. Las firmas anteriores del puerto de diálogos se conservan por compatibilidad.

La cuenta ya persistida permanece pendiente si una etapa posterior falla. El coordinador existente mantiene
esta separación; no se agrega una segunda inscripción ni una transacción distribuida con SMTP.
Los desafíos cuyo envío no se acepta se marcan como consumidos. Su historial se conserva para los límites
de solicitudes; las pruebas no deben exigir que esos registros sean eliminados.

## Validación compartida

AccountUsernameRules en Shared contiene la validación existente de nombres. Domain.UserAccountRules conserva
su nombre público y constantes, delegando esa validación a Shared. El cliente reutiliza la misma política
sin referenciar el dominio del servidor ni duplicar expresiones regulares o límites.

## Estándar v2.4

Se aplican 2.2.2 y 2.2.4 (parámetros y asincronía), 9.2.1 y 9.3 (tipos específicos, causa y recuperación),
10.1 (puertos), 11 (bitácoras sin datos sensibles), 12 (AAA y una aserción), 15 (MVVM),
16.2.1 (contratos sólo para datos transferidos), 16.2.3 (resultados coherentes) y 16.3.2 (CloseOrAbort).
Los nuevos avisos se conservan en recursos español/inglés; no cambian los XAML ni las proporciones.

## Alcance de verificación

Las pruebas cubren respuestas inválidas, cancelación, ausencia de reenvíos, conservación del resultado no
confirmado de contraseñas, fallos de recursos del diálogo, SQL y generación de códigos, y la cuenta persistida
antes de un fallo posterior. No modifican la base real ni envían correos de prueba a destinatarios reales.

No se cambian tablas, contratos WCF, proxies generados, certificados, direcciones locales, mTLS, SHA-256,
DPAPI ni el almacenamiento de códigos en memoria. Una prueba real entre las dos computadoras sigue siendo
necesaria para comprobar red, certificados y entrega efectiva del proveedor.

## Integración con develop actualizado

Se adapta a AccountCredentialResult, AccountCredentialClientStatus, AccountCredentialUiContext y
ViewModelUiContext. Los ViewModels y sus pruebas no vuelven a depender de los proxies WCF. Se conservan
los mapeadores de enums del servidor y el mapeo explícito entre estados de red y estados locales.
La creación de diálogos sigue inyectada desde la raíz de composición y usa EmailVerificationWindow.
Las pruebas de aplicación continúan dentro de Tests/Server.Application.Tests; la conexión SQL reutiliza
PersistenceSqlConnection.OpenBounded y los dobles de prueba existentes. La base neutra de recursos sigue
en español, manteniendo las traducciones en-US y es-MX.
