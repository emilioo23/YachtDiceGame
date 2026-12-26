# Yacht Dice Multiplayer

Yacht Dice Multiplayer es un videojuego de dados basado en las reglas originales de Yacht Dice de la década de 1940. Usa una arquitectura cliente-servidor con C# / .NET y WCF (Windows Communication Foundation) para la comunicación bidireccional y en tiempo real entre jugadores, con una interfaz gráfica nativa en WPF.

## Características del Sistema

- **Modos de Partida**: Partidas locales y en red de 2 a 4 jugadores, con dos variantes de tiempo por turno: Ritmo Normal (60 segundos) y Ritmo Rápido (30 segundos). También se puede jugar contra la computadora, con tres dificultades (fácil, normal y difícil). Si un jugador pierde la conexión tiene 60 segundos para volver; si no vuelve, pierde como si hubiera abandonado: si queda un solo jugador, ese gana, y con 3 o 4 jugadores los demás siguen la partida. La partida solo se anula si nadie más sigue conectado: no tiene ganador, no da experiencia y no cuenta en el ranking.

- **Autenticación y Seguridad**: Registro de usuarios con verificación del correo en el momento del registro (el código llega al correo y se confirma en una ventana), inicio de sesión, doble factor de autenticación (2FA) por correo electrónico, acceso como invitado y soporte para Passkeys mediante FIDO2/WebAuthn vinculadas al dispositivo.

- **Motor de Juego**: Hasta 3 lanzamientos por turno para 5 dados y validación de las 12 categorías de puntuación oficiales, con cálculo del Bonus Superior (+35 puntos si la sección superior suma ≥63) y el Yacht Bonus (+100 puntos acumulables, con aplicación de la Regla Joker).

- **Multijugador y Social**: Salas de espera (lobby) públicas o privadas con código de acceso, sistema de amistades con solicitudes y bloqueos, invitaciones a una sala y chat colaborativo con filtro automático de palabras ofensivas. Si la misma cuenta inicia sesión en otra computadora, la sesión anterior se cierra y se avisa.

- **Moderación**: Reporte de jugadores y expulsión de la sala por parte del anfitrión, ya sea manual o mediante confirmación tras 3 infracciones de chat acumuladas (el sistema notifica al anfitrión, pero la expulsión siempre requiere su confirmación).

- **Progresión**: Marcador Top Global según los puntos históricos acumulados y sistema de experiencia (XP) que otorga niveles progresivos a los jugadores registrados según su desempeño. Al terminar una partida, el ganador recibe 100 XP y los demás jugadores 30 XP, más 1 XP por cada punto obtenido; quien abandona no recibe XP y los invitados no tienen progresión. La XP que pide cada nivel (20 niveles) está en la clave `LevelExperience` del `App.config` del servidor. Hay 26 logros que se desbloquean con las estadísticas del jugador, y el historial guarda las últimas 20 partidas.

- **Internacionalización**: Interfaz con soporte en tiempo real para Español (es-MX), Inglés (en-US), Portugués (pt-BR) y Chino (zh-CN), mediante enlace de datos estático hacia diccionarios de recursos `.resx`.

- **Personalización**: Temas visuales claro y oscuro, y modificación del perfil del jugador (nombre de usuario, avatar de un catálogo, título, bandera de país y color de fondo) y eliminación de la cuenta.

## Estándares de Código

El proyecto sigue un estándar de desarrollo propio del equipo, basado en los principios de Clean Code, SOLID y las directrices oficiales de Microsoft para C#. El documento completo también define la organización del proyecto, el estilo y formato del código, la estructura interna de clases, los principios de POO, la gestión de recursos y el proceso de revisión de código; aquí solo se resumen los puntos que más afectan la lectura diaria del código:

- **Idiomas del Código**: El código fuente se redacta enteramente en inglés (modelos, capas, contratos); la documentación XML, los comentarios de implementación y los registros del sistema (logs) se redactan en español.

- **Nomenclatura C#**: PascalCase para clases, métodos e interfaces (con prefijo `I`); camelCase para parámetros y variables; `_camelCase` para campos privados. Los delegados de eventos llevan el sufijo `EventHandler` y las excepciones personalizadas el sufijo `Exception`. No se nombran clases en términos de peticiones (ej. Request/Response), sino en términos de objetos del dominio.

- **Diseño Orientado a Objetos**: Principio de Responsabilidad Única (SRP) y DRY (Don't Repeat Yourself). Los métodos se limitan a 3 parámetros y una complejidad ciclomática ≤10, usando objetos de transferencia para información compleja.

- **Contratos de Red (WCF)**: Los servicios deben ser agnósticos a la tecnología que los llama. No se permite el uso de `Task` o modificadores `async` en las firmas de las interfaces de los contratos de servicio. Las respuestas y notificaciones en tiempo real del servidor hacia el cliente se manejan estricta y únicamente a través de interfaces de Callback marcadas con `IsOneWay = true`. Todas las clases expuestas utilizan `[DataContract]` y `[DataMember]`.

- **Manejo Asíncrono Interno**: Toda operación puramente interna de entrada/salida o persistencia usa `async/await` en sus capas lógicas correspondientes, y los métodos terminan con el sufijo `Async`.

- **Manejo de Excepciones**: Las excepciones se serializan y se propagan limpiamente hacia el cliente para informar de los errores sin exponer el *stacktrace* original por motivos de seguridad.

- **Trazabilidad (Logging)**: Eventos clasificados en Trace, Debug, Info, Warning y Error, con la captura de pila limitada a 3 niveles en excepciones críticas. `Console.WriteLine` está prohibido.

- **Pruebas Unitarias**: Patrón Arrange, Act, Assert (AAA), con nombres que describen el método probado, el escenario y el comportamiento esperado. Las pruebas no dependen de la base de datos, el sistema de archivos ni la red.

## Base de Datos

La persistencia se maneja en SQL Server, en la base de datos `YachtDiceDB`. El esquema normalizado incluye:

- **Gestión de Identidad**: Tablas `PLAYER` (identidad y progreso), `PLAYER_SETTINGS` (preferencias de interfaz), y control de acceso en `TWO_FACTOR_AUTH`, `PASSKEY`, `PWD_RESET_TOKEN` y `BACKUP_CODE`.

- **Catálogos**: `AVATAR` (imágenes disponibles para el perfil) y `CATEGORY` (las 12 categorías de puntuación).

- **Multijugador**: Tablas `ROOM` y `ROOM_PLAYER` para el manejo de salas y cupos. Las interacciones sociales usan `FRIENDSHIP`, `ROOM_INVITE`, `KICK_LOG` y `PLAYER_REPORT`.

- **Historial y Puntuación**: Estado por turno en `TURN_STATE` (valores de los dados), desglose de jugadas en `SCORECARD` y `SCORECARD_ENTRY`, y resultados finales en `GAME_HISTORY` y `GAME_HISTORY_PLAYER`.

> El diseño de la base de datos especifica la intercalación `Latin1_General_100_CI_AS_SC_UTF8` para admitir caracteres acentuados y emojis de forma nativa. La autenticación a la base de datos debe utilizar SQL Authentication mediante credenciales, evitando el uso de Windows Authentication (Autenticación Integrada).

## Configuración de Credenciales

Las credenciales de la base de datos y del correo no se guardan en el código ni en el repositorio. El servidor las lee de variables de entorno del usuario de Windows, que cada integrante crea en su equipo (en PowerShell, con `[Environment]::SetEnvironmentVariable('NOMBRE', 'valor', 'User')`):

| Variable | Contenido |
| --- | --- |
| `YACHTDICE_DB_SERVER` | Servidor de SQL Server (por ejemplo, `localhost`) |
| `YACHTDICE_DB_USER` | Usuario de SQL Authentication |
| `YACHTDICE_DB_PASSWORD` | Contraseña de ese usuario |
| `YACHTDICE_SMTP_USER` | Cuenta de correo que envía los códigos |
| `YACHTDICE_SMTP_PASSWORD` | Contraseña de aplicación de esa cuenta |

Después de crearlas hay que cerrar y volver a abrir Visual Studio. Los valores reales no se comparten por chat ni se suben a git.

## Base de Datos en Docker

La base de datos también puede correr en un contenedor de Docker con SQL Server 2025, la misma versión que la instalación local, para poder restaurar sus respaldos. Se necesita Docker Desktop.

1. Crear la variable de entorno `YACHTDICE_SA_PASSWORD` con la contraseña del usuario `sa` del contenedor (al menos 8 caracteres con mayúsculas, minúsculas, números y símbolos) y abrir una terminal nueva.
2. En la raíz del repositorio, levantar el contenedor con `docker compose up -d`. Escucha en el puerto `14330` para no chocar con la instalación local, y los datos quedan en el volumen `yachtdice-data` aunque el contenedor se borre.
3. Respaldar la base local desde SSMS (Tasks → Back Up) y copiar el archivo a `backups/YachtDiceDB.bak`. La carpeta `backups` no se sube a git.
4. Restaurar la base y crear los inicios de sesión, escribiendo las contraseñas al momento:

```powershell
sqlcmd -S localhost,14330 -U sa -P $env:YACHTDICE_SA_PASSWORD -C -i .\Server\YachtDice.Server\YachtDice.Server.Data\Scripts\RestoreYachtDiceDB.sql
sqlcmd -S localhost,14330 -U sa -P $env:YACHTDICE_SA_PASSWORD -C -i .\Server\YachtDice.Server\YachtDice.Server.Data\Scripts\CreateDockerLogins.sql -v AppPassword="..." AdminPassword="..."
```

5. Cambiar `YACHTDICE_DB_SERVER` a `localhost,14330` para que el servidor use el contenedor.

Antes de una prueba que cambie o borre la base de datos se corre `BackupYachtDiceDB.sql`, y al terminar `RestoreYachtDiceDB.sql` la regresa a como estaba. Para empezar desde cero se usa `docker compose down -v`, que borra el contenedor y sus datos, pero no los respaldos.

## Tecnologías Utilizadas

- C# / .NET
- Windows Presentation Foundation (WPF)
- Windows Communication Foundation (WCF)
- SQL Server
- Visual Studio / Visual Studio Code

## Créditos de recursos de terceros

- **Banderas de países:** [flag-icons](https://github.com/lipis/flag-icons), licencia MIT. Se convirtieron a PNG de 48x36 y están en `Client/YachtDice/Resources/Flags`. El texto de la licencia está en `Client/YachtDice/Resources/Flags/LICENSE-flag-icons.txt`.
- **Efectos de sonido:** los seis sonidos de `Client/YachtDice/Resources/Sounds` (tirada, anotar, Yacht, tu turno, fin de partida y clic) los hizo el equipo, generados con ondas simples. No usan audio de terceros ni tienen derechos de autor de otra persona.
- **Música del menú:** `Client/YachtDice/Resources/Music/MenuTheme.mp3` es "Gentle Groove" de a chipped reed (publicada en el canal Copyright Cat de YouTube, 2024). Se puede usar gratis para cualquier fin dando el crédito: Gentle Groove - a chipped reed, https://safyr.media/bdhzevwc
- **Música de la partida:** `Client/YachtDice/Resources/Music/GameTheme.mp3` la hizo el equipo con ondas simples y se convirtió a mp3 para que pesara menos.

## Equipo de Desarrollo

Universidad Veracruzana - Licenciatura en Ingeniería de Software.
**Equipo 1:**

- Emilio Álvarez Villalobos
- Gabriel Hernández Martínez
