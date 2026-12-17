# Guía de evaluación de Puente

Esta guía sirve para probar Puente **como usuario final**, usando solo el navegador. Cada caso indica los pasos y el resultado esperado; al final hay una tabla para registrar el veredicto.

Esta guía evalúa el funcionamiento de la **lógica de negocio** de Puente. No es necesario revisar detalles de diseño, estilos, animaciones o microinteracciones. Si algo visual le llama la atención, puede anotarlo como observación, pero no invalida un caso funcional.

> - URL de acceso: `____________________________________`

## 1. Antes de empezar

> **Aviso importante:** todas las ofertas, empresas, perfiles, postulaciones, conexiones y calificaciones que aparecen en la demo son **datos de prueba generados automáticamente**. No son ofertas laborales reales, no representan a empleadores reales y no debes contactar a nadie fuera de la plataforma.

- Usa un navegador actualizado (Chrome, Edge o Firefox).
- Ten a mano **dos ventanas** o una ventana normal y una de incógnito: varios casos requieren estar conectado como estudiante y como empleador a la vez.
- Trabaja solo con los datos de demostración. Las ofertas y perfiles son ficticios: **no ingreses datos personales reales ni documentos reales.**
- La plataforma puede tardar unos segundos la primera vez que abre; si una pantalla queda cargando, espera y vuelve a intentar.
- Los datos que modifiques (ofertas, propuestas, calificaciones) son de prueba y pueden quedar así para la siguiente persona.

### Cuentas demo

| Rol | Correo | Contraseña |
| --- | --- | --- |
| Administrador | `admin@puente.cl` | `Admin1234!` |
| Estudiante (Camila Rojas) | `estudiante@udec.cl` | `Demo1234!` |
| Estudiante (Diego Muñoz) | `estudiante2@ubiobio.cl` | `Demo1234!` |
| Empleador empresa (Café del Biobío) | `empleador@cafebiobio.cl` | `Demo1234!` |
| Empleador persona natural (Rodrigo Salazar) | `rodrigo@puente.cl` | `Demo1234!` |

En la demo desplegada aparece el bloque **Cuentas de prueba**: un clic inicia sesión. Si cambias la contraseña de una cuenta demo, ese navegador recuerda la nueva clave y el botón la usa. Si no puedes entrar, pulsa **Restaurar cuentas demo** y vuelve a usar las claves de la tabla. Esta acción también elimina las conexiones, invitaciones y postulaciones de las cuentas demo, y reabre las ofertas que quedaron cerradas por esas postulaciones.

### Cómo registrar el resultado

Para cada caso marca:

- **Cumple:** el resultado coincide con lo esperado.
- **No cumple:** hay una diferencia visible.
- **Observación:** funciona, pero con un detalle que quieras comentar.

Anota el número del caso en la tabla final. Si algo falla, describe qué esperabas y qué viste.

Anote cualquier observación, sugerencia, o lo que estime conveniente comentar, y de ser posible un elemento de la lista de pruebas como referencia.

## 2. Visitante (sin cuenta)

| # | Caso | Pasos | Resultado esperado |
| --- | --- | --- | --- |
| V-01 | Página de inicio | Abre la URL de la demo. | La página carga correctamente y permite buscar ofertas o iniciar sesión. |
| V-02 | Explorar sin sesión | Escribe una palabra en el buscador de la portada (por ejemplo “garzón”) y presiona “Buscar oportunidades”. | Se abre el listado de ofertas filtrado por esa palabra, sin pedir inicio de sesión. |
| V-03 | Ofertas visibles | En el listado, abre una oferta. | Se ve el detalle: título, empleador, tipo, fechas, monto referencial, modalidad, descripción y disponibilidad. No se ven datos de contacto. |
| V-04 | Ruta protegida | Escribe o pega `/app` al final de la URL. | La aplicación redirige al inicio de sesión; no muestra el panel privado. |
| V-05 | Ruta inexistente | Abre una ruta que no exista, por ejemplo `/esto-no-existe`. | Se muestra una página “no encontrada” con una forma clara de volver. |

## 3. Acceso y seguridad de la cuenta

| # | Caso | Pasos | Resultado esperado |
| --- | --- | --- | --- |
| A-01 | Login de estudiante | Inicia sesión con `estudiante@udec.cl` / `Demo1234!`. | Entra al panel de estudiante y saluda por su nombre. |
| A-02 | Login de empleador | Inicia sesión con `empleador@cafebiobio.cl` / `Demo1234!`. | Entra al panel de empleador con sus ofertas. |
| A-03 | Login de administrador | Inicia sesión con `admin@puente.cl` / `Admin1234!`. | Entra al panel de administración con métricas y accesos a catálogos, umbrales y revisión. |
| A-04 | Contraseña incorrecta | Cierra sesión e intenta entrar con una contraseña equivocada. | Se muestra un mensaje de error claro y no se inicia sesión. |
| A-05 | Cerrar sesión | Usa la opción de cerrar sesión del menú de usuario. | Vuelve a la portada o al login y las rutas privadas dejan de estar disponibles. |
| A-06 | Rol equivocado | Con sesión de estudiante, intenta abrir `/admin`, `/estudiantes` o `/mis-ofertas`. | La aplicación redirige al panel permitido; no muestra contenido de otro rol. |

## 4. Flujo del estudiante

Inicia sesión como **Camila Rojas** (`estudiante@udec.cl`).

| # | Caso | Pasos | Resultado esperado |
| --- | --- | --- | --- |
| E-01 | Panel de estudiante | Revisa la pantalla de inicio. | Se ven saludo, porcentaje de perfil completado, propuestas pendientes, conexiones en curso, postulaciones, reputación y ofertas recomendadas. |
| E-02 | Completar perfil | Abre “Mi perfil” y edita datos personales, disponibilidad o habilidades. Guarda con el único botón “Guardar perfil y disponibilidad”. | Los cambios de perfil y disponibilidad se guardan juntos. La tarjeta superior muestra foto, nombre, institución, comuna, reputación, habilidades e idiomas. El correo institucional aparece como campo no editable. Al elegir región, el selector de comuna se filtra. |
| E-03 | Validación de perfil | Intenta guardar un dato con formato inválido, por ejemplo un teléfono que no empiece con `+56 9`. | El formulario muestra el error y no guarda. |
| E-04 | Explorar ofertas | Abre “Explorar ofertas” y usa al menos un filtro (categoría, comuna, tipo o modalidad). | El listado cambia y muestra solo ofertas compatibles con el filtro. |
| E-16 | Filtros «Para ti» | Activa “Mi carrera”, “Mis habilidades”, “Mi horario” y “Mi región” por separado. | Cada filtro modifica el listado según el criterio elegido; “Mi región” usa la región de la comuna del estudiante. |
| E-17 | Filtros combinados | Activa dos o tres filtros «para ti» a la vez. | Aparecen ofertas que cumplen cualquiera de los filtros activos, no solo las que cumplen todos. |
| E-18 | Filtro multi-día | Abre “Filtros”, selecciona lunes y miércoles y busca. | Aparecen ofertas disponibles al menos uno de esos días. |
| E-19 | Postulación rechazada | Cuando el empleador seleccione a otro postulante, abre la oferta desde tu historial. | Se muestra “Postulación rechazada” y se explica que otro estudiante fue seleccionado. |
| E-20 | Postulación aceptada | Cuando el empleador acepte tu postulación, revisa “Conexiones”. | La conexión aparece activa sin que tengas que aceptar una propuesta adicional. |
| E-21 | Límite de habilidades | En “Mi perfil”, intenta seleccionar una cuarta habilidad. | Solo permite 3 habilidades y muestra un aviso al intentar agregar más. |
| E-22 | Coincidencia de horario | Activa “Mi horario” y revisa una oferta cuyo bloque esté dentro de tu disponibilidad. | Se muestra si al menos un bloque de la oferta está contenido en tu horario; si otro día no calza, la oferta igual aparece. Las ofertas con “Horario flexible” también aparecen, pero muestran solo el badge “Horario flexible”, no “Horario compatible”. |
| E-23 | Límite de idiomas | En “Mi perfil”, verifica que no aparece “Español” e intenta seleccionar un cuarto idioma. | Solo permite 3 idiomas y muestra un aviso al intentar agregar más. |
| E-24 | Verificación de estudiante | En “Mi perfil”, usa “Enviar código”, copia el código del modal de demostración y confirma. | La tarjeta cambia a “Condición verificada” y el badge aparece en el perfil. |
| E-05 | Postular a una oferta | Abre una oferta abierta y postula. | Se confirma la postulación y la oferta aparece en “Mis postulaciones” con estado “Pendiente”. |
| E-06 | Postulación duplicada | Intenta postular otra vez a la misma oferta. | La plataforma impide duplicar la postulación y muestra un mensaje claro. |
| E-07 | Propuestas recibidas | Abre “Conexiones” y entra a “Pendientes”. | Se ven las invitaciones recibidas; si no hay pendientes, se explica cómo aparecerán. |
| E-08 | Rechazar propuesta | En una propuesta pendiente, elige rechazar y confirma. | La propuesta queda como rechazada, no se crea conexión y no se revelan datos de contacto. |
| E-09 | Aceptar propuesta | En otra propuesta pendiente, elige aceptar y confirma el aviso de que se compartirán los datos. | Se crea una conexión y se abre su detalle. El estudiante ve los datos públicos del empleador, pero no su correo ni teléfono. |
| E-10 | Datos del empleador | En el detalle de la conexión aceptada, revisa la información del empleador. | Solo se ven nombre, tipo y reputación. El correo y el teléfono del empleador nunca se revelan. |
| E-11 | Confirmar contacto | En la conexión, responde “Sí, me contactaron”. | La conexión avanza y se indica el siguiente paso o plazo. |
| E-12 | Calificar | Cuando la conexión lo permita, abre la evaluación, elige puntaje y una etiqueta, y guarda. | La evaluación queda registrada y el botón cambia a “Editar evaluación”. |
| E-13 | Reputación | Abre “Ver reputación” del empleador. | Se ve el promedio, la cantidad de evaluaciones y las etiquetas recibidas. |
| E-14 | Sin respuesta | En una conexión donde corresponda, responde “No fui contactado” y confirma. | La conexión se cierra, solo permite etiqueta sin puntaje y se explica el efecto del bloqueo. |
| E-15 | Bloqueo por plazo | Revisa el panel o una conexión con plazos vencidos. | Si hay una acción pendiente, aparece un aviso con el plazo y un acceso a “Conexiones”. |

> El caso E-09 requiere una propuesta pendiente. Si no hay, créala con el flujo cruzado de la sección 6.

> El estudiante no busca empleadores ni envía propuestas: solo postula ofertas y recibe propuestas. En “Conexiones → Pendientes” solo se muestran las pendientes; las aceptadas o rechazadas dejan de aparecer.

## 5. Flujo del empleador

Inicia sesión como **Café del Biobío** (`empleador@cafebiobio.cl`).

| # | Caso | Pasos | Resultado esperado |
| --- | --- | --- | --- |
| P-01 | Panel de empleador | Revisa la pantalla de inicio. | Se ven sus ofertas, postulaciones recibidas, propuestas enviadas, conexiones y reputación. |
| P-02 | Crear oferta | Abre “Mis ofertas” → “Nueva oferta”. Completa título, habilidades afines, carreras afines, comuna, descripción, fechas del servicio, monto y uno o más bloques de horario. En una oferta puntual prueba “Es un solo día” o un período con cantidad de días de trabajo. Marca “Horario flexible” si el horario se acordará con el estudiante. | La oferta se guarda y aparece en “Mis ofertas” con estado “Abierta”. El detalle muestra inicio y fin del servicio, o un solo día, y el monto redondeado a miles. Si es flexible, se muestra esa condición. |
| P-03 | Validación de oferta | Intenta crear una oferta sin título, sin habilidades, sin fechas, con fecha de término anterior al inicio, con números en la descripción, con un monto que no termine en 000 o superior a $99.999.999. | El formulario impide guardar y señala el campo con error; la descripción ignora los dígitos al escribir o pegar. |
| P-04 | Editar oferta | Edita una oferta propia y cambia el monto o la descripción. | Los cambios se ven reflejados en el detalle y en el listado. |
| P-05 | Cerrar oferta | Cierra una oferta propia. | La oferta deja de aceptar postulaciones y se muestra como “Cerrada”. |
| P-06 | Ver postulaciones | En “Mis ofertas”, abre las postulaciones de una oferta con postulantes. | Se ve la lista de estudiantes con su perfil resumido, reputación y estado de postulación. |
| P-07 | Aceptar postulación | En una postulación pendiente, elige “Aceptar” y confirma. | Se crea la conexión inmediatamente, se revela el contacto del estudiante, se consume su cupo y la oferta se cierra. Las demás postulaciones quedan rechazadas y el estudiante no debe aceptar otra propuesta. |
| P-08 | Buscar estudiantes | Abre “Buscar estudiantes” y filtra por institución, carrera, categoría o día disponible. | El listado muestra solo estudiantes compatibles. El apellido aparece solo con inicial. |
| P-09 | Ver perfil público | Abre el perfil de un estudiante. | Se ve su perfil público y su reputación, sin correo ni teléfono. |
| P-10 | Invitación directa | Envía una propuesta directa a un estudiante. | La propuesta queda registrada como “Invitación directa” y el estudiante la verá en “Conexiones → Pendientes”. |
| P-11 | Confirmar acuerdo | En una conexión donde el estudiante ya confirmó contacto, responde “Sí, hubo acuerdo”. | La conexión avanza y se indica cuándo se habilita la evaluación. |
| P-12 | Sin acuerdo | En otra conexión, responde “No hubo acuerdo” y confirma. | La conexión se cierra y se explica el efecto en la reputación o el bloqueo. |
| P-13 | Calificar estudiante | Cuando esté habilitado, evalúa con puntaje y etiqueta. | La evaluación queda registrada y visible en la reputación del estudiante. |
| P-14 | Etiqueta de revisión | En una conexión evaluable, asigna la etiqueta “No es estudiante” o “Identidad falsa”. Luego entra como administrador a “Revisión de cuentas”. | La cuenta evaluada aparece como pendiente de revisión, sin bloqueo automático. |
| P-15 | Selección única | Con dos postulantes en una oferta, acepta al primero e intenta seleccionar al segundo. | El primero queda aceptado, el segundo rechazado automáticamente, la oferta se cierra y deja de estar disponible para estudiantes; una nueva selección es bloqueada. |

## 6. Flujo cruzado estudiante ↔ empleador

Este es el caso más importante: comprueba que la privacidad y la conexión funcionan entre dos cuentas.

1. **Ventana A:** inicia sesión como empleador (`empleador@cafebiobio.cl`).
2. **Ventana B (incógnito):** inicia sesión como estudiante (`estudiante@udec.cl`).
3. En la ventana A, busca a Camila en “Buscar estudiantes” y envíale una propuesta directa.
4. En la ventana B, abre “Conexiones → Pendientes” y confirma que la invitación aparece, con el nombre del empleador.
5. Antes de aceptar, revisa el perfil del empleador y confirma que **no** se ven correo ni teléfono.
6. En la ventana B, acepta la propuesta y confirma el aviso.
7. Verifica en la ventana B que aparece la conexión y que el estudiante **no** ve correo ni teléfono del empleador.
8. En la ventana A, abre “Conexiones” y comprueba que la conexión aparece como “En curso” y que el empleador ya ve los datos de contacto de la estudiante.
9. En la ventana B, responde “Sí, me contactaron”.
10. En la ventana A, responde “Sí, hubo acuerdo”.
11. Revisa en ambas ventanas el plazo de evaluación y el estado de la conexión.

**Resultado esperado:** la propuesta pasa a aceptada y se crea una sola conexión. Los datos de contacto de la estudiante se revelan **solo al empleador después** de aceptar; el contacto del empleador nunca se revela. Ambas partes ven el mismo estado.

### Variante: postulación desde una oferta

1. Como empleador, crea una oferta y anótala.
2. Como estudiante, búscala en “Explorar ofertas” y postula.
3. Como empleador, abre las postulaciones de esa oferta y acepta a la estudiante.
4. Como estudiante, revisa “Conexiones → Pendientes” y acepta la conexión.
5. Verifica que la modalidad sea “Postulación a oferta” y que el flujo de contacto y calificación sea el mismo.

## 7. Flujo del administrador

Inicia sesión como **Administrador** (`admin@puente.cl`).

| # | Caso | Pasos | Resultado esperado |
| --- | --- | --- | --- |
| AD-01 | Panel de administración | Revisa el panel. | Se ven métricas de usuarios, ofertas, conexiones y reputación, además de las cuentas marcadas para revisión. |
| AD-02 | Catálogos | Abre “Catálogos”. | Se pueden revisar y editar categorías, instituciones, carreras, comunas, etiquetas y otros catálogos. En Comunas, las regiones son fijas. |
| AD-03 | Agregar comuna | En Comunas, crea una comuna, elige una región de la lista fija y guarda. | La comuna queda disponible en el catálogo. |
| AD-04 | Umbrales y plazos | Abre “Umbrales y plazos”. | Se ven los plazos de bloqueo por respuesta pendiente, cierre por falta de respuesta y calificación, junto con los umbrales de advertencia, suspensión y bloqueo. |
| AD-05 | Editar umbral | Cambia un valor dentro del rango permitido y guarda. | El cambio se confirma y se refleja al volver a entrar. |
| AD-06 | Valor inválido | Intenta guardar un valor fuera de rango o vacío. | El formulario muestra el error y no guarda. |
| AD-07 | Revisión de cuentas | Abre “Revisión de cuentas”. | Se ven las cuentas marcadas como sospechosas y la opción de revisarlas. |
| AD-08 | Resolver revisión | Abre “Revisar” en una cuenta pendiente, elige “Aprobar cuenta” o “Solo registrar revisión”, agrega una nota si corresponde y guarda. | La revisión queda registrada, la cuenta sale de pendientes y se notifica a la persona. |
| AD-09 | Palabras reservadas | En “Umbrales y plazos”, sección Cuentas sospechosas, agrega una palabra y guarda. | La palabra se guarda y no admite espacios ni duplicados. |
| AD-10 | Ofertas abiertas y cerradas | Abre “Ofertas” como administrador y usa el filtro Estado. | Puede ver todas las ofertas, filtrar solo abiertas o solo cerradas, y el estado aparece al final del detalle. |

## 8. Privacidad y permisos

| # | Caso | Pasos | Resultado esperado |
| --- | --- | --- | --- |
| PR-01 | Apellido protegido | Como empleador, revisa el listado de estudiantes. | El apellido se muestra solo con su inicial. |
| PR-02 | Contacto oculto antes de aceptar | Como empleador, revisa el perfil de una estudiante antes de que acepte. | No se ven correo ni teléfono. |
| PR-03 | Datos privados de la estudiante visibles | Acepta una propuesta como empleador y revisa la conexión. | El empleador ve correo, teléfono, biografía, foto y certificado de la estudiante después de aceptar. La estudiante no ve el contacto del empleador. |
| PR-04 | Archivos privados | Abre la foto o el certificado de una estudiante desde su perfil. | El archivo se carga solo con sesión autorizada; no hay una URL pública evidente. |
| PR-05 | Acceso a conexión ajena | Con una cuenta, intenta abrir la conexión de otra persona cambiando el identificador de la URL. | La plataforma muestra un error de acceso y no revela datos. |
| PR-06 | Rutas por rol | Con sesión de estudiante, intenta abrir `/mis-ofertas`; con sesión de empleador, `/postulaciones`. | La aplicación redirige al panel permitido. |
| PR-07 | Contacto del empleador | Como estudiante, acepta una propuesta y abre el detalle de la conexión. | Nunca se muestran el correo ni el teléfono del empleador; solo su nombre, tipo y reputación. |

## 9. Correo, verificación y recuperación (opcional)

La demo no tiene contratado un proveedor de correo. La integración con SendGrid está implementada, pero el código de recuperación se muestra directamente en un modal de “Modo demostración”. No necesitas acceso a una bandeja de entrada para completar estos casos.

| # | Caso | Pasos | Resultado esperado |
| --- | --- | --- | --- |
| C-01 | Registro de estudiante | Abre “Crear cuenta”, elige estudiante y usa un correo con dominio institucional, teléfono `+56 9 ...`, región, comuna y los datos pedidos. | Al elegir región, el selector de comuna muestra solo sus comunas. Si la verificación está desactivada, la cuenta entra directamente. Si está activada, se pide un código de 6 dígitos. |
| C-02 | Dominio institucional | Intenta registrarte como estudiante con un correo que no pertenece a una institución registrada. | El formulario rechaza el correo y explica que debe ser institucional. |
| C-03 | Verificación por código | Si recibes un código, ingrésalo en la pantalla de verificación. | La cuenta queda confirmada y se inicia sesión. |
| C-04 | Código incorrecto | Ingresa un código equivocado. | Se muestra un error y se limita la cantidad de intentos. |
| C-05 | Reenviar código | Usa “Reenviar código”. | Se respeta el tiempo de espera y se informa que el envío fue solicitado. |
| C-06 | Solicitar código de recuperación | Abre “Recuperar acceso”, ingresa el correo de una cuenta demo y envía. | Aparece el modal “Modo demostración” con el código de 6 dígitos y la explicación de que el prototipo no tiene un plan de correo contratado. |
| C-07 | Cambio con código | Usa “Usar este código”, define una contraseña nueva y confirma. | La contraseña cambia, las sesiones anteriores se revocan y puedes iniciar sesión con la nueva. |
| C-08 | Código inválido o vencido | Ingresa un código alterado o espera a que venza. | Se muestra un error claro y no se cambia la contraseña. |

## 10. Errores y casos límite

| # | Caso | Pasos | Resultado esperado |
| --- | --- | --- | --- |
| X-01 | Sesión vencida | Deja la sesión inactiva hasta que el token expire y realiza una acción. | La aplicación renueva la sesión o pide iniciar sesión de nuevo, sin perder el trabajo de forma confusa. |
| X-02 | Doble aceptación | Con dos ventanas de estudiante, intenta aceptar la misma propuesta casi al mismo tiempo. | Solo una aceptación prospera; la otra recibe un mensaje de que la propuesta ya fue respondida. |
| X-03 | Datos incompletos | Intenta enviar formularios vacíos en registro, oferta y perfil. | Cada formulario señala los campos obligatorios y no guarda. |
| X-04 | Fechas incoherentes | En una oferta, usa una fecha de término anterior a la de inicio. | El formulario rechaza la combinación. |
| X-05 | Monto inválido | Ingresa un monto negativo o no numérico en una oferta. | El formulario rechaza el valor. |
| X-06 | Archivo demasiado grande | Intenta subir una foto o certificado que supere el límite indicado. | Se muestra un error de tamaño y no se reemplaza el archivo anterior. |
| X-07 | Archivo de tipo incorrecto | Intenta subir un archivo que no sea imagen o PDF, según corresponda. | Se muestra un error de formato. |
| X-08 | Navegación directa | Entra a una conexión o propuesta inexistente. | Se muestra un mensaje de “no encontrado” o “sin acceso”, sin romper la aplicación. |

> Los límites de tamaño son 10 MB para foto y 15 MB para certificado. Si la interfaz muestra otro valor, anótalo como observación.

## 11. Modelo de monetización propuesto (post-MVP, modificable)

Este modelo **no está activo** en el prototipo. Se incluye para que el evaluador conozca la dirección propuesta; los valores y el mecanismo pueden cambiar.

- **Quién paga:** el **estudiante**. El **empleador no paga**: publica ofertas e invita estudiantes sin límite.
- **Cupos gratuitos:** el estudiante recibe cupos iniciales de bienvenida y una renovación mensual.
- **Consumo:** cada conexión aceptada por el estudiante consume un cupo. Rechazar una propuesta no consume nada.
- **Al agotar los cupos:** el estudiante puede comprar un **pack de conexiones** o una **suscripción mensual**.
- **Precios referenciales:** suscripción `CLP 14.990`; pack de 5 conexiones `CLP 4.990`. Son configurables desde la administración.
- **Cobro:** se haría con Stripe, siempre desde la plataforma hacia el equipo. **Nunca hay pagos entre estudiantes y empleadores.**
- **Estado actual:** con los cupos deshabilitados, aceptar propuestas no descuenta nada y no se crean registros de consumo. Los precios y cupos mostrados son parte de una propuesta de prueba; **no existe cobro real en esta demo**.

**Qué verificar hoy:** que el flujo de conexiones funcione sin límites y que la interfaz no prometa cobros ni muestre saldos inexistentes. La activación de cupos y pagos es una etapa posterior.

## 12. Tabla de resultados

| # | Caso | Cumple | No cumple | Observaciones |
| --- | --- | --- | --- | --- |
| V-01 | Página de inicio | ☐ | ☐ | |
| V-02 | Explorar sin sesión | ☐ | ☐ | |
| V-03 | Ofertas visibles | ☐ | ☐ | |
| V-04 | Ruta protegida | ☐ | ☐ | |
| V-05 | Ruta inexistente | ☐ | ☐ | |
| A-01 | Login de estudiante | ☐ | ☐ | |
| A-02 | Login de empleador | ☐ | ☐ | |
| A-03 | Login de administrador | ☐ | ☐ | |
| A-04 | Contraseña incorrecta | ☐ | ☐ | |
| A-05 | Cerrar sesión | ☐ | ☐ | |
| A-06 | Rol equivocado | ☐ | ☐ | |
| E-01 | Panel de estudiante | ☐ | ☐ | |
| E-02 | Completar perfil | ☐ | ☐ | |
| E-03 | Validación de perfil | ☐ | ☐ | |
| E-04 | Explorar ofertas | ☐ | ☐ | |
| E-05 | Postular a una oferta | ☐ | ☐ | |
| E-06 | Postulación duplicada | ☐ | ☐ | |
| E-07 | Propuestas recibidas | ☐ | ☐ | |
| E-08 | Rechazar propuesta | ☐ | ☐ | |
| E-09 | Aceptar propuesta | ☐ | ☐ | |
| E-10 | Datos del empleador | ☐ | ☐ | |
| E-11 | Confirmar contacto | ☐ | ☐ | |
| E-12 | Calificar | ☐ | ☐ | |
| E-13 | Reputación | ☐ | ☐ | |
| E-14 | Sin respuesta | ☐ | ☐ | |
| E-15 | Bloqueo por plazo | ☐ | ☐ | |
| E-16 | Filtros «Para ti» | ☐ | ☐ | |
| E-17 | Filtros combinados | ☐ | ☐ | |
| E-18 | Filtro multi-día | ☐ | ☐ | |
| E-19 | Postulación rechazada | ☐ | ☐ | |
| E-20 | Postulación aceptada | ☐ | ☐ | |
| E-21 | Límite de habilidades | ☐ | ☐ | |
| E-22 | Coincidencia de horario | ☐ | ☐ | |
| E-23 | Límite de idiomas | ☐ | ☐ | |
| E-24 | Verificación de estudiante | ☐ | ☐ | |
| P-01 | Panel de empleador | ☐ | ☐ | |
| P-02 | Crear oferta | ☐ | ☐ | |
| P-03 | Validación de oferta | ☐ | ☐ | |
| P-04 | Editar oferta | ☐ | ☐ | |
| P-05 | Cerrar oferta | ☐ | ☐ | |
| P-06 | Ver postulaciones | ☐ | ☐ | |
| P-07 | Aceptar postulación | ☐ | ☐ | |
| P-08 | Buscar estudiantes | ☐ | ☐ | |
| P-09 | Ver perfil público | ☐ | ☐ | |
| P-10 | Invitación directa | ☐ | ☐ | |
| P-11 | Confirmar acuerdo | ☐ | ☐ | |
| P-12 | Sin acuerdo | ☐ | ☐ | |
| P-13 | Calificar estudiante | ☐ | ☐ | |
| P-14 | Etiqueta de revisión | ☐ | ☐ | |
| P-15 | Selección única | ☐ | ☐ | |
| PR-01 | Apellido protegido | ☐ | ☐ | |
| PR-02 | Contacto oculto | ☐ | ☐ | |
| PR-03 | Contacto visible | ☐ | ☐ | |
| PR-04 | Archivos privados | ☐ | ☐ | |
| PR-05 | Conexión ajena | ☐ | ☐ | |
| PR-06 | Rutas por rol | ☐ | ☐ | |
| PR-07 | Contacto del empleador | ☐ | ☐ | |
| C-01 | Registro de estudiante | ☐ | ☐ | |
| C-02 | Dominio institucional | ☐ | ☐ | |
| C-03 | Verificación por código | ☐ | ☐ | |
| C-04 | Código incorrecto | ☐ | ☐ | |
| C-05 | Reenviar código | ☐ | ☐ | |
| C-06 | Solicitar código de recuperación | ☐ | ☐ | |
| C-07 | Cambio con código | ☐ | ☐ | |
| C-08 | Código inválido o vencido | ☐ | ☐ | |
| AD-01 | Panel de administración | ☐ | ☐ | |
| AD-02 | Catálogos | ☐ | ☐ | |
| AD-03 | Agregar comuna | ☐ | ☐ | |
| AD-04 | Umbrales y plazos | ☐ | ☐ | |
| AD-05 | Editar umbral | ☐ | ☐ | |
| AD-06 | Valor inválido | ☐ | ☐ | |
| AD-07 | Revisión de cuentas | ☐ | ☐ | |
| AD-08 | Resolver revisión | ☐ | ☐ | |
| AD-09 | Palabras reservadas | ☐ | ☐ | |
| AD-10 | Ofertas abiertas y cerradas | ☐ | ☐ | |
| X-01 | Sesión vencida | ☐ | ☐ | |
| X-02 | Doble aceptación | ☐ | ☐ | |
| X-03 | Datos incompletos | ☐ | ☐ | |
| X-04 | Fechas incoherentes | ☐ | ☐ | |
| X-05 | Monto inválido | ☐ | ☐ | |
| X-06 | Archivo grande | ☐ | ☐ | |
| X-07 | Archivo incorrecto | ☐ | ☐ | |
| X-08 | Navegación directa | ☐ | ☐ | |

## 13. Veredicto final

- Casos probados: `____`
- Cumplen: `____`
- No cumplen: `____`

- Observaciones: 



