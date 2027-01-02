# Carga y edición del perfil propio

Base integrada: develop, 29a56cb. Se conservaron los cambios de apariencias de cartas del compañero.

## Responsabilidades

- `OwnProfileActivity`: vincula las respuestas a la cuenta, sesión y activación de la pantalla que las inició.
- `ProfileBiographyViewModel`: conserva datos y borrador ante fallos; bloquea otro guardado mientras el resultado sea incierto. Una consulta posterior permite resolverlo, después de terminar el envío pendiente.
- `OwnProfileResultPolicy`: convierte respuestas incompletas en fallos previstos; una biografía vacía sigue siendo válida.
- `PlayerProfileClient`: distingue apertura del canal de solicitud enviada, contempla serialización y fallos sin detalle, y no reenvía escrituras automáticamente.
- `ProfileImageCache`: reutiliza AccountSessionRequestScope para conservar la identidad de una carga y rechazarla si cambió la sesión mientras esperaba.
- `ProfileViewModel`: descarta selecciones y respuestas antiguas; utiliza el coordinador existente para una sesión revocada.
- `ProfilePresentationBoundary` y `IOwnProfileNavigation`: traducen fallos previstos de presentación sin ocultar defectos generales de programación.

## Estándar y arquitectura

Se mantiene la separación entre presentación WPF, estado MVVM y adaptadores Model/WCF. No se agregaron operaciones a los contratos ni cambios en mTLS. Se reutilizan el coordinador de invalidación de sesión y el alcance de autenticación existentes.

Se revisaron excepciones específicas y conservación de causa (apartados 9 y 9.2), MVVM (15), contratos WCF (16.3.2), formato Allman, nombres, uso de var, longitud de líneas y pruebas con una aserción y separación AAA (12.3.1). Esto describe el alcance de esta corrección; no constituye una auditoría de todos los archivos del repositorio.

## Verificación

- Compilación Debug de TrickTakingMissions.slnx: cliente, servidor y proyectos de pruebas.
- 12 ensamblados de pruebas: 3,638 pruebas aprobadas, sin fallos ni omisiones.
- Casos nuevos: respuesta nula/incompleta, apertura y solicitud con timeout, respuesta de guardado incierta, biografía vacía, fallo WCF sin detalle, serialización, ausencia de reenvío, respuesta de una pantalla anterior, sesión cambiada, regreso durante un guardado, foto pendiente con cambio de sesión y errores de presentación con causa original.
- Las pruebas de adaptadores usan canales aislados; no confirman una conexión a otra computadora ni fuerzan una desconexión real de SQL.

## Verificación local posterior a la migración

El 2 de enero de 2027 se aplicó, con autorización, `006_EquippedCardSkin.sql` a la base local después de crear un respaldo COPY_ONLY con CHECKSUM y verificarlo con RESTORE VERIFYONLY. Se conservaron los ocho perfiles y coincidieron los recuentos y comprobaciones de contenido de todas las tablas para las columnas anteriores.

El servidor arrancó, escuchó en 8090 y se detuvo limpiamente al terminar. El repositorio real con Entity Framework y el caso de uso cargaron siete perfiles de cuentas activas y sus apariencias. El endpoint real de perfiles respondió mediante mTLS 1.2 y rechazó una sesión inválida con AccessDenied. Posteriormente, la persona usuaria inició sesión, editó y guardó la biografía, salió del perfil y confirmó que el texto persistía al volver. SQL confirmó el cambio; no se observaron nuevas excepciones ni cierres durante el recorrido. Se restauró exactamente la biografía original desde el respaldo. La observación visual fue realizada por la persona usuaria porque la herramienta visual no estuvo disponible.

El informe local y la ruta del respaldo se encuentran fuera del repositorio, en `%LOCALAPPDATA%/TrickTakingMissions/MigrationReports/006_EquippedCardSkin_20270102_005522.md`.

Se preservaron el acomodo XAML, la IP local y los scripts incrementales locales anteriores. Queda pendiente revisar por separado la advertencia del callback del inicio de sesión.
