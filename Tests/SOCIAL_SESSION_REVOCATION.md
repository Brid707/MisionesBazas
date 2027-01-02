# Sesión revocada en Amigos y solicitudes

## Comportamiento

El servidor sigue siendo la autoridad. Cuando un servicio social rechaza la sesión, el cliente bloquea nuevas
peticiones de esa sesión, detiene el refresco periódico, descarta respuestas pendientes y limpia las listas y canales.
La navegación vuelve a iniciar sesión y elimina el historial. El aviso se muestra una vez, en español o inglés.
Un fallo de conexión o de tiempo de espera conserva su tratamiento de red y no revoca la identidad local.

Cada inicio de sesión tiene una generación local. Una respuesta antigua no puede cerrar una sesión nueva.
El encabezado de una solicitud conserva el token de su sesión original; la generación no se transmite por WCF.
No hay reintentos automáticos de autenticación ni renovaciones de tokens desde Amigos.

## Responsabilidades

- `Model.Session.UserSession`: identidad, generación y notificación única de invalidación, protegidas por bloqueo.
- `AccountSessionRequestScope`: captura atómica y propiedad de la petición durante sus continuaciones asíncronas.
- `SocialSessionFaultClassifier`: reconoce los rechazos tipados y el identificador exacto del servidor anterior.
- `SocialSessionRequestRunner`: comparte el bloqueo de peticiones y descarte de resultados entre los dos adaptadores.
- `AccountAvailabilitySubscription`: detiene el temporizador y rechaza actualizaciones de una sesión anterior.
- `AccountSessionInvalidationCoordinator`: coordina la limpieza y navegación en el contexto de interfaz.
- Los tres ViewModels sociales limpian sus colecciones e ignoran consultas y callbacks tardíos.

El punto de composición crea el coordinador cuando carga la ventana principal y lo libera al cerrarla.
No se envían solicitudes remotas de abandono o desuscripción con la sesión revocada.
La liberación de canales reutiliza `GameChannelCloser` y ocurre fuera del bloqueo de `FriendshipSession`.

## Contratos y compatibilidad

Las consultas de amigos, solicitudes recibidas y enviadas declaran el rechazo tipado
mediante el atributo `[FaultContract(typeof(FriendshipOperationResult))]` y un `FaultException<T>` tipado.
Se reutiliza el contrato de resultado existente. No cambian parámetros, acciones de las operaciones ni enumeraciones.
El cliente reconoce también el rechazo anterior `AccountSessionRequired` por igualdad exacta, sin coincidencias parciales.

Las referencias se regeneraron desde los metadatos exportados del ensamblado de Services mediante los generadores
WCF y CodeDOM de .NET Framework. Se conservaron los identificadores de configuración `IFriendShipService` y
`IFriendsRequestService`. Se actualizaron los metadatos almacenados y las entradas correspondientes de `Model.csproj`.
Las directivas de TLS, certificados, dirección local y la base de datos quedan fuera de esta corrección.

## Estándar y arquitectura

- Apartados 6.2 y 6.3: organización de miembros y directivas; campos y responsabilidades separados.
- Apartados 9 y 16.3.2: captura específica de fallos conocidos y rechazo WCF declarado; sin captura genérica.
- Apartado 14: pruebas aisladas con nombres de tres partes, AAA y una aserción por prueba.
- Recursos de idioma centralizados y claves con módulo, categoría y descripción.
- Firmas propias con hasta tres parámetros, llaves Allman, asincronía mediante `await`, UTF-8 sin BOM y CRLF.
- WCF permanece en los adaptadores; ViewModel usa las interfaces de sesión y navegación, sin depender de WPF.

## Verificación

Las cuatro primeras regresiones fallaron antes de implementar la protección y pasaron después.
Las pruebas nuevas cubren rechazo tipado y anterior, fallos de red, dos peticiones pendientes, concurrencia,
una nueva sesión, encabezados originales, navegación única, fallo al navegar, temporizador detenido,
listas que no se repueblan y contratos de consulta declarados.

La compilación y la ejecución completa se realizan sobre `TrickTakingMissions.slnx` y las doce suites de `Tests`.
La prueba manual con dos ventanas y cambio real de contraseña se realizó el 01/01/2027 sobre los ejecutables
actualizados y el servidor local. No verifica la red de otra computadora.

Resultado de la verificación del 31/12/2026: compilación de la solución completa con código de salida 0;
3,309 pruebas aprobadas en las doce suites, sin fallos ni omisiones. Incluye 32 casos nuevos.
Se comprobaron formato, referencias de metadatos existentes y `git diff --check`.
No se hicieron commits ni push.

## Prueba manual del 01/01/2027

- Dos clientes con la misma cuenta y Amigos visible; la persona usuaria introduce y guarda la contraseña.
- 19:22:00.008: el servidor registra la revocación de las sesiones al cambiar la contraseña.
- 19:22:23.197: la consulta de la otra sesión recibe el rechazo previsto.
- 19:22:23.228: el cliente limpia Amigos y la sesión de lobby.
- Se observa el inicio de sesión con el aviso «Tu sesión ha finalizado. Inicia sesión nuevamente».
- Durante los siguientes 103 segundos: un único rechazo social, una única limpieza, cero errores nuevos
  en cliente y servidor y cero eventos de caída para View.exe o Host.exe. Ambos clientes y el servidor responden.
- La primera ventana conserva la confirmación «Contraseña actualizada» y el botón de volver a iniciar sesión.

Se observaron errores de acceso a SQL y tiempos de espera anteriores a la revocación, fuera del resultado de este
recorrido. No se corrigieron ni se ocultaron durante la prueba. Se restauró la configuración previa del ejecutable;
no se modificó la configuración versionada ni se hizo commit o push.

## Integración antes de publicar en develop

El 01/01/2027 se incorporaron los seis commits de develop hasta `28f5efc`, conservando las mejoras de recuperación
SQL y continuidad de la sesión de lobby. La integración no presentó conflictos de texto.
La solución completa compiló con salida aislada `bin/Integration`, sin reemplazar archivos usados por las ventanas
abiertas. Las doce suites aprobaron 3,473 pruebas, sin fallos ni omisiones. La prueba manual anterior corresponde
a la corrección de revocación antes de esa integración; no sustituye una nueva prueba manual del conjunto integrado.
La IP local y la migración incremental 006 quedaron fuera del commit de esta corrección.
