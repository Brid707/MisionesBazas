# Verificación de correo: errores y cierre del diálogo

## Comportamiento

- Confirmación y reenvío comparten `ExecuteChallengeAsync`: una operación por diálogo, sin reintentos automáticos.
- Cerrar el diálogo cancela el canal local y libera el temporizador. No deshace una petición aceptada por el servidor.
- Las respuestas tardías no actualizan propiedades ni abren otros diálogos después de liberar el modelo.
- Una respuesta nula, desconocida o correspondiente a otro propósito no se acepta como éxito.
- Un reenvío solo sustituye el contexto si incluye identificador, correo enmascarado y fecha de espera válidos.
- Si se pierde la respuesta después de enviar la confirmación, se muestra `EmailVerificationUnconfirmed`.
  Se recomienda iniciar sesión porque SQL podría haber confirmado el correo. No se repite la confirmación automáticamente.
- Los rechazos de código incorrecto, vencido, usado y límite de intentos conservan su tratamiento anterior.

## Refactorización y límites

`AccountEmailChallengeResponseValidator` reúne la validación de respuestas utilizada por el registro y el diálogo.
Su conjunto privado de estados rechazados clasifica resultados; no convierte enums mediante valores numéricos.
`EmailChallengeViewModel` coordina comandos y mensajes. `AccountCredentialClient` interpreta el transporte.
La persistencia y las reglas de uso único continúan en el servidor.

El valor local `EmailVerificationUnconfirmed = 18` se agrega sin renumerar valores anteriores.
No se modifican contratos WCF, referencias generadas, mTLS, XAML ni SQL.
Los códigos siguen en memoria y `IsEmailVerified` conserva su persistencia actual.

## Relación con el estándar v2.4 (2)

- 2.2.4: métodos Task con Async y await, sin .Wait() ni .Result.
- 9.3.1 y 9.3.3: captura específica de la cancelación solicitada al cerrar; sin capturas genéricas.
- 15.2.2: CanExecute impide confirmar y reenviar simultáneamente o después del cierre.
- 16.2.2: los fallos de transporte se traducen en el adaptador del cliente, sin dependencia WCF en ViewModel.
- 16.3.2: se reutiliza GameChannelCloser para liberar canal y fábrica.
- 14.4.2: el nuevo aviso está en recursos español e inglés.
- 12.2.1, 12.3.1 y 12.3.2: nombres de prueba en tres partes, una aserción y separación AAA.

## Verificación

Se reprodujeron los defectos con pruebas antes de corregir producción: 15 fallaron y una pasó.
Las pruebas de regresión incluyen respuestas incompletas, cancelación, cierre, respuestas tardías,
propósito incorrecto, espera entre reenvíos y pérdida de respuesta sin repetición automática.
Las pruebas del servicio cubren errores de almacenamiento, criptografía y tiempo de espera.
Las pruebas existentes conservan la comprobación de confirmación concurrente y del reintento tras fallo SQL.

La compilación y las pruebas locales no sustituyen una prueba de correo real contra el servidor remoto.
No se ejecutan migraciones ni se publican cambios en Git como parte de esta tarea.
