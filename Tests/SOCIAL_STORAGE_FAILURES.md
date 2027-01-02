# Fallos SQL en Amigos y solicitudes

## Comportamiento

- Una consulta correcta sin elementos devuelve una lista vacía válida.
- Si SQL falla y existe una lectura anterior para esa cuenta, se reutiliza la caché existente.
- Si SQL falla sin una lectura anterior, se devuelve un fallo WCF tipado con `PersistenceFailure`.
- El cliente conserva su sesión y las colecciones visibles. El aviso traducido aparece una vez por vista
  durante la caída; una lectura correcta permite avisar de una caída posterior.
- La vista de solicitudes recibidas no afirma que no existen solicitudes cuando la consulta no pudo realizarse.
- Una sesión revocada conserva su tratamiento: detener consultas y volver al inicio de sesión.
- Una respuesta tardía de otra sesión o de una vista cerrada no actualiza listas ni presenta avisos.

## Reutilización y responsabilidades

`FriendshipUseCase` reutiliza `LastKnownAccountDataRegistry` y diferencia falta de caché de una lista realmente vacía.
El método de autorización de invitaciones conserva su comportamiento restrictivo cuando no puede comprobar amistad.

`FriendshipService` y `FriendsRequestService` reutilizan el contrato `FriendshipOperationResult` y el valor existente
`PersistenceFailure`. Los tres métodos de consulta ya declaran ese tipo mediante `FaultContract`.
No cambian las firmas de las operaciones, las acciones WCF, los valores de enumeración ni el esquema de SQL.

`FriendshipOperationResultMapper.CreatePersistenceFailureFault` comparte la construcción del fallo entre consultas.
La notificación secundaria de presencia puede omitirse si SQL falla: el caso de uso ya registra el fallo y la
suscripción o limpieza principal no se revierte ni lanza una excepción desde un evento de cierre de canal.

Los dos adaptadores del cliente comparten `SocialServiceFaultHandler`. Este traduce almacenamiento no disponible
y delega la revocación en `SocialSessionFaultClassifier`. También reconoce por igualdad exacta el identificador
anterior de solicitudes no disponibles. No interpreta ese fallo como desconexión ni revocación.

`SocialQueryUnavailableException` es una excepción local del adaptador; conserva el fallo WCF como causa.
No es un contrato serializado ni expone mensajes internos de SQL en la interfaz.

`SocialQueryFeedback` reúne el tratamiento común de las tres vistas. Se justifica para no repetir capturas,
control de sesión, conservación de listas y deduplicación de avisos en cada ViewModel.
Su comprobación de vigencia reutiliza `AccountAvailabilitySubscription`.

## Estándar y arquitectura

- Apartado 16.3.2: fallos de solicitud/respuesta declarados y fuertemente tipados; las operaciones unidireccionales
  no intentan devolver un fallo SOAP.
- Apartado 9: captura específica y conservación de causa; sin capturas de `Exception` genérica.
- Apartados 2.2.2, 6.2 y 6.3: firmas propias de hasta tres parámetros, responsabilidad y orden de miembros/directivas.
- Formato Allman, UTF-8 sin BOM, CRLF y longitud de líneas conforme a `.editorconfig`.
- Pruebas con tres partes en el nombre, bloques AAA y una aserción por prueba.
- WCF permanece en Services y Model. ViewModel trabaja con un fallo local, navegación y diálogos abstractos;
  Application conserva la decisión de reutilizar caché sin conocer WPF o contratos WCF.
- Los avisos español/inglés usan recursos y códigos centralizados, sin modificar el acomodo de las vistas.

## Evidencia del 02/01/2027

Una regresión del servicio falló antes de la corrección: escapaba `InvalidOperationException` en vez del fallo tipado.
La solución completa compiló y las doce suites aprobaron 3,497 pruebas, sin fallos ni omisiones: 24 casos nuevos
respecto de las 3,473 anteriores. Se actualizaron tres expectativas de Application que antes confundían falta de
caché con una lectura vacía; el caso de invalidación durante la primera lectura ahora informa indisponibilidad.

Los casos nuevos verifican almacenamiento no disponible, caché visible, sesión conservada, canal reutilizable,
recuperación, aviso único por caída, respuesta antigua, lista vacía correcta, consulta sin resultados confirmados,
falla de presencia secundaria y compatibilidad con el identificador anterior de solicitudes.

Las pruebas automatizadas simulan la caída de almacenamiento. No se detuvo SQL ni se ejecutaron migraciones
sobre la base real; queda pendiente la comprobación manual de caída y recuperación con el cliente abierto.
No se hizo commit ni push. La IP local y los archivos pendientes de la migración 006 se conservaron aparte.
