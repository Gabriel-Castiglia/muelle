# Historial de versiones

Todos los cambios importantes de Muelle. Las versiones siguen el [versionado semántico](https://semver.org/lang/es/):
mayor.menor.parche.

[English](CHANGELOG.md) · Español · [日本語](CHANGELOG.ja.md)

## 2.6.5 - 2026-12-16
### Cambiado

- La firma de una actualización ahora cubre el programa y la versión además del instalador (`muelle-setup.exe.sigv2`,
  que ocupa el lugar de `muelle-setup.exe.sig`): se rechaza el instalador de otro programa o de otra versión, aunque lo
  haya firmado el autor. Una versión sin esa firma solo se ofrece como página. Las versiones publicadas llevan las dos,
  así que Muelle 2.6.2 a 2.6.4 se siguen actualizando solos.

## 2.6.4 - 2026-12-16
### Corregido

- Después de reiniciarse el Explorador de Windows, la franja del dock no se volvía a reservar y las ventanas maximizadas
  lo tapaban.
- Una aplicación a pantalla completa que terminaba mientras se reiniciaba el Explorador podía dejar el dock oculto hasta
  volver a abrir Muelle. Ahora el dock siempre comprueba por sí mismo si hay una al frente.
- Un clic interrumpido por un menú u otra ventana dejaba su icono «apretado»: el siguiente movimiento del puntero lo
  arrastraba sin ningún botón, y podía sacarlo del dock.
- Con el dock en todas las pantallas, desconectar una ya no reserva por un momento una segunda franja en la principal.
- La pantalla elegida en «En una pantalla concreta» se reconoce por el monitor y su conector, como las pantallas con
  iconos propios, y ya no por el nombre de pantalla, que Windows puede dar a otra después de reiniciar.
- La ventana de configuración sigue a las pantallas que se conectan o desconectan mientras está abierta; «Iconos de:»
  podía mostrar una pantalla y cambiar los iconos de otra.
- Mover un icono a una pila que se estaba editando hacía que su editor no pudiera guardar. Ahora el editor también recibe
  el acceso. Un acceso que la pila ya tiene no se repite.
- Con «Bloquear dock» activo, un editor de pilas que ya estaba abierto podía guardar igual.
- Una actualización cuya descarga dejaba de recibir datos quedaba «descargando» hasta reiniciar Muelle; ahora se abandona
  a los 30 segundos.
- `Muelle.exe --settings` abre la ventana de configuración cuando Muelle ya está abierto; no hacía nada.
- Una copia de `Muelle.exe` ejecutada desde otra carpeta ya no le quita «Iniciar Muelle al encender Windows» a la
  instalada, y la casilla vuelve a como estaba si Windows rechaza el cambio.
- La búsqueda diaria de versiones nuevas vuelve a funcionar cuando su última fecha está en el futuro (el reloj estaba
  adelantado), y espera mientras hay una aplicación a pantalla completa al frente. Una versión que no se puede instalar
  sola lo dice, en lugar de decir que esta copia no es la instalada.
- Una subcarpeta del menú Inicio o del escritorio que no se puede abrir ya no impide que los iconos sigan a sus apps.
- «Abrir Muelle», al final de un instalador ejecutado como administrador, ya no arranca el dock como administrador.
  «Cancelar» cuando la instalación ya había terminado ya no dice que se canceló.
- Actualizar con `msiexec /i muelle.msi /qn` conserva el idioma de la copia instalada; volvía al inglés.
- Los menús y las pilas más altos que la pantalla se desplazan. Las copias del archivo de configuración llevan la fecha
  del calendario gregoriano, sea cual sea la región de Windows. «Guardar» y «Cerrar» son tan altos como los botones
  vecinos.

### Cambiado

- Accesibilidad: el texto sobre el color de acento es negro o blanco, el que tenga más contraste; el foco del teclado se
  ve en el botón predeterminado; una pila con un solo acceso se lee «1 acceso».
- «Iniciar Muelle al encender Windows» reconoce cualquier tarea de la carpeta raíz del Programador de tareas cuyo nombre
  empieza por «Muelle» y que arranca Muelle.
- Las actualizaciones se comprueban solo con la firma del instalador (`muelle-setup.exe.sig`), que toda versión lleva
  desde la 2.6.2; se quitó la forma anterior, con la lista de hashes firmada.
- `build.ps1` muestra los hashes en pantalla y ya no deja un archivo con ellos.
- La autoprueba comprueba un instalador descargado igual que una actualización, también con `--online`, y el
  reconocimiento de la pantalla elegida.

## 2.6.3 - 2026-12-13
### Corregido

- Las apps cuyo icono tiene un recurso con nombre, como Brave y otros navegadores basados en Chromium, mostraban en el
  dock el icono genérico de archivo desde la 2.6.0. El nombre del icono se leía con el juego de caracteres equivocado
  y su tamaño original daba 0.
- Una app abierta y no fijada volvía al dock si se cerraba mientras se arrastraba su icono, y quedaba fijada si se
  soltaba entre los iconos fijados. Ya no vuelve al soltarla.

## 2.6.2 - 2026-11-30
### Cambiado

- **Las actualizaciones comprueban la firma del instalador** (`muelle-setup.exe.sig`, con una de las dos claves del
  autor). Una versión sin ella se sigue comprobando como antes, por su `SHA256SUMS.txt` firmado.

## 2.6.1 - 2026-11-28
### Corregido

- Con el dock en un costado de la pantalla y «Reservar su franja de pantalla» activado, los iconos del escritorio y
  las ventanas maximizadas se corrían unos píxeles cada vez que se abría o se cerraba una app. Cuando los iconos no
  entran a lo largo del borde se reducen, y la franja reservada se angostaba con ellos, así que Windows reacomodaba
  el escritorio. Ahora la franja conserva el grosor del tamaño de icono elegido y los iconos más chicos van centrados
  en ella.
- El Explorador de archivos fijado aparecía otra vez como un segundo icono, sin fijar, cuando había una carpeta
  abierta, y el suyo no mostraba el punto de app abierta. Las ventanas del Explorador no llevan el identificador de
  su acceso (Windows se lo pone al proceso entero); ahora el dock se lo asigna.

## 2.6.0 - 2026-11-27
### Corregido

- La página de actualización del instalador nombra la versión instalada («Muelle 2.5.2 está instalado. Se actualizará a
  la versión…»); faltaba el número («Muelle  está instalado»), igual que en la página que avisa que hay una
  versión más nueva instalada. Mientras actualiza, su barra de progreso dice «Actualizando Muelle…» en lugar de
  «Instalando Muelle…».
- El editor de pilas, si está abierto, cambia de idioma con las demás ventanas; quedaba en el idioma anterior.
- Si se cierra la ventana de actualización mientras se descarga la versión nueva y después la actualización falla, el
  mensaje de error aparece igual (se perdía), y una descarga interrumpida ya no queda en `%TEMP%\MuelleUpdate`.
- **Con «Bloquear dock» activo, la configuración seguía cambiando los iconos**: Agregar…, Nueva pila…, Editar pila…,
  Quitar, Subir y Bajar funcionaban igual. Ahora aparecen atenuados mientras el dock está bloqueado, con un
  texto de ayuda que explica el motivo (las líneas atenuadas del menú del dock tienen el mismo), y
  siguen al bloqueo en el acto cuando se cambia desde el menú del dock con la ventana abierta. Editar pila… también
  aparece atenuado en el menú del dock, y el doble clic en la lista ya no abre el editor de pilas.
- Editar una pila con el editor abierto para otra lo cerraba sin avisar, y sus cambios se perdían. Ahora la misma
  pila trae su editor al frente, y otra pila pregunta antes si quieres descartar los cambios.
- Activar o desactivar «Iniciar Muelle al encender Windows» ya no bloquea la ventana de configuración mientras
  Windows cambia la tarea de inicio.
- Un segundo arranque de Muelle mientras se volvía a abrir después de una actualización podía quedarse con los
  argumentos que la actualización había dejado para el primero; ahora la comprobación de instancia única va antes que
  todo lo demás.
- Desde la comprobación de su hash hasta que arranca, el instalador descargado queda abierto solo para lectura, así
  nada puede reemplazarlo entretanto.

### Cambiado

- Accesibilidad: los lectores de pantalla (Narrador, NVDA) ven el dock como una barra de herramientas con un botón por
  icono, con el nombre de la aplicación o la pila, que indica si la aplicación está abierta y la abre como un clic.
  Los doce colores de Configuración → Apariencia se pueden elegir con el teclado (Tab, las flechas y la barra
  espaciadora), se leen por su nombre y muestran un marco donde está el foco del teclado.
- Los textos en español del programa, del instalador y de la documentación tratan al lector de «tú», en español
  neutro («Arrastra aquí tus apps», «Tienes la última versión»). Los textos en inglés usan la ortografía británica en
  todas partes («Behaviour», «centred», «maximised», «cancelled», «licence»), como ya hacía «Colour», y fechas al
  estilo británico.
- Accesibilidad: los botones de opción, el selector de apariencia, los controles deslizantes, las listas
  desplegables y los elementos de las listas muestran dónde está el foco del teclado, con un borde del color de
  acento o un anillo del color del texto.
- Los manuales en PDF tienen portada, índice, capítulos numerados, números de página y figuras numeradas, y
  muestran el menú de un icono, el editor de pilas y la ventana Acerca de. Los README y los manuales describen el
  menú de cada tipo de icono, el dock vacío, cada opción de la configuración con sus valores, los doce colores,
  «Abrir carpeta de configuración», qué hace «Finalizar tarea», y suman una sección de solución de problemas y una
  tabla de acciones con el mouse. Un capítulo nuevo, Teclado y lectores de pantalla, y una figura de Aplicaciones del
  dock con el dock bloqueado.

## 2.5.2 - 2026-11-27

### Corregido

- **El instalador vuelve a abrir Muelle cuando lo cerró para instalar encima**: ejecutar `muelle-setup.exe`
  manualmente con el dock abierto lo dejaba cerrado al terminar. Ahora un Muelle de la misma sesión que el instalador
  cerró vuelve cuando el instalador termina (nunca después de desinstalar). Un instalador abierto como administrador
  lo arranca por medio del Explorador, así el dock no se ejecuta como administrador y sigue aceptando archivos
  arrastrados desde el Explorador.

## 2.5.1 - 2026-11-26

### Corregido

- Con «Bloquear dock» marcado, un clic en el lugar «+» de un dock vacío igual abría el diálogo de archivos y
  agregaba apps; ahora no hace nada, como las otras formas de agregar.
- Un `.ico` elegido como icono de una pila se lee directo del archivo, como cualquier otro icono: un archivo que
  cambió mostraba la imagen vieja que guarda la caché de iconos de Windows.
- Una ventana de configuración abierta al arrancar (`Muelle.exe --settings`) podía mostrar «Iniciar Muelle al
  encender Windows» como estaba guardado la última vez, y no como dicen la tarea de inicio o la clave Run; ahora se
  actualiza en cuanto Muelle lo averigua.
- La ventana de actualización cambia el icono de su encabezado cuando se cambia el color, como la ventana Acerca de.
- Los README y los manuales decían que el dock pasa por detrás de una aplicación a pantalla completa (desde la 2.3.1
  se oculta del todo) y que «Buscar actualizaciones» y la apariencia están en el menú del dock (desde la 2.4.0 están
  en Acerca de Muelle… y en Configuración).

### Cambiado

- Los manuales en PDF usan los colores claros de Muelle y su acento azul, con un icono más grande en la portada.
- El historial de versiones también está en castellano y en japonés (`CHANGELOG.es.md`, `CHANGELOG.ja.md`).
- Los README mencionan `Muelle.exe --settings` y todo lo que revisa la autoprueba; los textos en castellano escriben
  «icono» en todos lados y usan el voseo en la indicación del dock vacío, como el resto del programa.
- Limpieza del código: el diálogo para agregar apps, los botones y textos atenuados de las ventanas, abrir un archivo
  o una página web, mostrar un archivo en el Explorador, leer un icono elegido y los nombres de las pantallas se
  escriben una sola vez y se comparten; se quita el código que no se usaba, incluido `scripts/make-icon.ps1`, que
  dibujaba el icono de antes de la 2.1.0 y habría pisado el actual.
- La autoprueba también revisa el icono de una pila y el diálogo para agregar apps.

## 2.5.0 - 2026-11-26

### Agregado

- «Iniciar Muelle al encender Windows» reconoce una tarea del Programador de tareas creada manualmente que arranca
  Muelle (`\Muelle`): la casilla la muestra, desmarcarla deshabilita la tarea y
  marcarla la vuelve a habilitar, y no se agrega además la clave Run, así Muelle nunca arranca dos veces. La tarea se
  busca fuera del hilo de la interfaz, así el dock no arranca más tarde.
- README y manual en PDF en japonés (`README.ja.md`, `docs/Muelle-manual-ja.pdf`), con imágenes de las ventanas en
  japonés; el instalador pone `README.ja.txt` junto a los otros README. Al armar los manuales se comprueba también la
  versión que figura bajo el título del README en japonés.
- La autoprueba comprueba que la tarea de inicio se puede buscar.

### Cambiado

- Dibujo más liviano: la sombra de los iconos ya no se aplica al área del puntero, que ocupa todo el largo de la
  pantalla, sino solo a lo que se dibuja; la etiqueta con el nombre se compone una vez por nombre en lugar de en cada
  cuadro, y los fondos de los iconos sin imagen se hacen una sola vez.
- Las imágenes de las ventanas en los manuales se vuelven a tomar, así Configuración muestra «Bloquear dock».

## 2.4.2 - 2026-11-25

### Cambiado

- **Actualizaciones firmadas por el autor**: el `SHA256SUMS.txt` de una versión ahora tiene que llevar la firma del
  autor (`release.sig`, ECDSA P-256, comprobada con dos claves que trae Muelle) antes de que se descargue el instalador.
  Antes, el instalador solo se comparaba con hashes que venían de la misma página, así que una versión puesta ahí
  por otra persona se habría instalado sola. Una versión sin firma válida se ofrece como página, para descargarla
  manualmente. Cualquiera puede seguir descargando, instalando y compartiendo Muelle como antes. Muelle 2.4.1 y
  anteriores instalan esta como siempre.

### Corregido

- Configuración decía «Bloquear los iconos» mientras el menú del clic derecho dice «Bloquear dock», y la opción
  bloquea más que el orden de los iconos: ahora es «Bloquear dock» en los dos lugares, y su texto nombra lo que
  impide (agregar, quitar, reordenar, fijar y renombrar iconos).
- Los manuales (PDF) y el `README.txt` que se instala junto a `Muelle.exe` describían la versión 2.3.1 desde la
  2.3.2: se vuelven a armar a partir de los README de esta versión. Ahora el armado de los manuales se detiene cuando
  la versión escrita bajo el título de un README no es la del programa.

## 2.4.1 - 2026-11-25

### Corregido

- Un icono que no se puede leer ya no vacía el dock. Antes, un solo icono dañado en `config.json` (un campo de otro
  tipo después de editarlo manualmente, o al volver a una versión anterior) descartaba la lista entera, y los guardados
  siguientes dejaban vacío también `config.previous.json`. Ahora se descarta solo ese icono (o ese acceso de una
  pila); lo descartado se guarda en `config.dropped-<fecha>.json` y el archivo completo en
  `config.partial-<fecha>.json`, y `config.previous.json` conserva la versión que todavía lo tenía.
- La configuración se escribe hasta el disco antes de reemplazar el archivo: un corte de luz justo después de
  guardar deja el archivo nuevo o el anterior.
- La búsqueda diaria de actualizaciones cuenta solo cuando llegó a GitHub. Una notebook que arrancaba sin red
  perdía la búsqueda de ese día; ahora vuelve a probar una hora después.
- Aceptar «Renombrar…» sin cambiar el nombre ya no lo deja fijo: el nombre de una app predeterminada sigue el idioma
  de la interfaz.
- Una pila que se quitó (o que quedó en una lista que ya no se muestra) mientras su editor estaba abierto ya no
  vuelve al apretar «Guardar»: el editor lo avisa y no cambia nada.
- Un dock que se cierra (al conectar o desconectar pantallas, o con un dock por pantalla) ya no vuelve a reservar
  su franja de pantalla un momento después.
- Una app instalada con ClickOnce (`.appref-ms`) conserva su punto de «abierta» después de actualizarse sola.
- El instalador descargado en `%TEMP%\MuelleUpdate` se borra después de que se instala una actualización.

### Cambiado

- El dock ya no recorre los accesos directos del menú Inicio, el escritorio y la barra de tareas cada 15 segundos:
  vigila esas carpetas y las vuelve a leer solo cuando algo cambia (y cada 5 minutos, por las dudas). Las fechas de
  los archivos de los iconos se leen fuera del hilo de la ventana, así un icono en una carpeta de red que no
  responde ya no congela el dock.
- La lista de pantallas se guarda hasta que Windows avisa que cambiaron, en lugar de preguntarla cada segundo.
- El menú del clic derecho de una app de la Tienda (Teams, Terminal…) abre más rápido: ya no abre todos los procesos
  del sistema para saber si corresponde «Finalizar tarea».

## 2.4.0 - 2026-11-24

### Agregado

- Japonés. La interfaz, la ventana del instalador y los nombres de los colores y de las apps predeterminadas están en
  inglés, castellano y japonés, en ese orden en Configuración y en la ventana del instalador.
- «Renombrar…» en el menú de un icono fijo. Un nombre vacío vuelve al nombre del programa.

### Cambiado

- El menú del clic derecho de un icono es corto: Abrir otra ventana (o Abrir, si la aplicación está cerrada),
  Renombrar…, Fijar al dock o Liberar del dock, y Más (Ejecutar como administrador, Abrir ubicación del archivo, Mover
  a la pila); después Bloquear dock, Configuración… y Salir de Muelle. Finalizar tarea va al final y aparte, solo
  mientras la aplicación está abierta. El clic derecho en una parte vacía del dock ofrece Agregar aplicación…, Nueva
  pila…, Bloquear dock, Configuración… y Salir de Muelle. El estilo, el idioma, la apariencia, las actualizaciones y
  Acerca de están solo en Configuración.
- «Bloquear iconos» ahora es «Bloquear dock», y además desactiva fijar, liberar, renombrar y agregar desde el menú.
- La ventana del instalador arranca en inglés, salvo que Muelle ya esté instalado en otro idioma; antes tomaba el
  idioma de Windows cuando era castellano.

### Corregido

- Un icono sigue más cambios sin reiniciar el dock: apps de la Tienda que se actualizan solas (Teams, Terminal…), un
  acceso directo cuyo icono se cambia en sus propiedades, y un icono elegido en la configuración cuyo archivo cambia.
  Antes solo se notaba un cambio del archivo del programa o de su icono de tema.

## 2.3.2 - 2026-11-24

### Corregido

- Un acceso directo con un icono elegido manualmente lo vuelve a mostrar. Desde la 2.3.0 el dock tomaba el icono del
  programa que abre el acceso, de los accesos del propio programa, y dejaba de lado el elegido para ese acceso: un
  acceso que abre un documento con un icono rojo mostraba el icono del programa. Ahora gana el icono elegido para un
  acceso (en sus propiedades, desde fuera de la carpeta del programa), y el icono propio del programa se sigue solo
  cuando no hay ninguno.
- Un icono elegido en la configuración (`Icon` de un elemento en `config.json`) ahora vale para cualquier icono, no
  solo para las pilas, y gana sobre todos los demás.

### Cambiado

- La configuración nunca vuelve a los valores predeterminados. Un ajuste que una versión no puede leer (un valor
  agregado por una versión más nueva, una entrada dañada) se descarta solo y se conservan todos los demás; antes, un
  valor así hacía que Muelle arrancara con todo en sus valores predeterminados, y el guardado siguiente los escribía
  encima de los del usuario. Un archivo que no se puede leer en absoluto se guarda aparte como
  `config.unreadable-<fecha>.json` y se lee en su lugar el archivo anterior, `config.previous.json` (escrito antes de
  cada guardado, nunca a partir de un archivo dañado).
- Los ajustes escritos por una versión más nueva se conservan y se vuelven a escribir tal como estaban, así volver a
  una versión anterior y después avanzar otra vez no pierde nada.
- Cuando una versión distinta de Muelle lee la configuración por primera vez (después de una actualización), primero
  guarda una copia como `config.before-<versión>.json`.

## 2.3.1 - 2026-11-23

### Corregido

- El dock ya no aparece encima de un juego o un video a pantalla completa. Windows solo le avisa a una barra de
  aplicaciones que hay una app a pantalla completa al frente, y el dock no lo es cuando se oculta solo o no reserva
  su franja: quedaba encima de todo, y un juego que desplaza la vista cuando el puntero llega al borde lo hacía
  aparecer una y otra vez. Ahora el dock se fija por su cuenta cada segundo y cada vez que otra ventana pasa al
  frente: si esa ventana cubre toda su pantalla sin barra de título, el dock se oculta del todo, también para el
  puntero en el borde, y vuelve cuando la app sale de pantalla completa u otra ventana pasa al frente. Una ventana
  maximizada con barra de título no cuenta.

## 2.3.0 - 2026-11-21

### Agregado

- Los iconos siguen a sus apps. Cada 15 segundos el dock compara las fechas de los archivos de los que leyó sus
  iconos, y vuelve a leer el icono de una app que se actualizó o que cambió su propio icono, sin reiniciarse. Antes,
  un icono nuevo aparecía solo después de reiniciar Muelle.
- Para un programa, el icono que nombran sus propios accesos directos (menú Inicio, escritorio, barra de tareas),
  cuando ese `.ico` está en la carpeta del programa. Vigía escribe ahí el icono del color que se le eligió y apunta
  sus accesos a él; el dock, que apunta a `Vigia.exe`, mostraba el icono que trae el programa. El archivo se lee
  directo, porque la caché de iconos de Windows guarda la imagen anterior de una ruta cuyo archivo cambió. Un icono
  elegido manualmente desde otro lugar no se toca.

## 2.2.0 - 2026-11-20

### Agregado

- Actualizaciones que se instalan solas. Una vez por día (si la opción está marcada) y con «Buscar actualizaciones»
  (menú del dock y Acerca de Muelle…), Muelle le pregunta a GitHub por su última versión publicada y, si es más
  nueva, hace una sola pregunta: Actualizar ahora, Ver novedades o Más tarde. Después todo pasa solo: se descarga el
  instalador de esa versión y se compara con el `SHA256SUMS.txt` de la versión (un archivo que no coincide se borra
  y nunca se ejecuta), Muelle se cierra, el instalador instala en silencio conservando el idioma elegido al instalar,
  y Muelle se vuelve a abrir con los mismos argumentos. Si algo falla, Muelle sigue o vuelve y dice qué pasó. Una
  copia que se ejecuta sin instalación solo ofrece la página de la versión.
- El instalador acepta `/muellewaitpid=<pid>` (espera a que ese Muelle se cierre antes de tocar cualquier archivo) y
  `/muellerelaunch=1` (vuelve a abrir Muelle al terminar, diciendo si la actualización entró), que las
  actualizaciones usan junto con `/quiet`.
- Pilas: un icono del dock que despliega varios accesos a su lado, como las pilas del Dock de la Mac. Se crean con
  «Nueva pila…» (menú del dock o Configuración), con un nombre, un icono propio o sus primeros accesos en
  cuadrícula, y accesos que se agregan, quitan y reordenan en el editor de la pila. «Mover a la pila», en el menú de
  un icono, lo pone en una pila.
- Cada pantalla con sus propios iconos (Configuración → Ubicación). Una pantalla nueva empieza con una copia de los
  iconos comunes; las pantallas se reconocen por el nombre de dispositivo del monitor y su conector (o por el nombre
  de pantalla y la resolución), y los iconos de una pantalla desconectada se guardan y vuelven con ella. Apagado de
  entrada: todas las pantallas muestran el mismo dock, como antes.
- `Muelle.exe --self-test <registro>`: revisa el archivo de configuración, las pilas, los iconos por pantalla y las
  funciones de actualización sobre una configuración descartable, sin ventanas; el código de salida es la cantidad
  de fallas. `--online` además compara el instalador de la última versión con sus hashes, sin ejecutarlo.
- `scripts\build.ps1` escribe `SHA256SUMS.txt` junto a los instaladores.

### Cambiado

- Las imágenes de los manuales muestran apps de ejemplo y una pila, tomadas con la configuración predeterminada
  (`--sample`), nunca las apps de quien las genera; hay una imagen nueva de una pila abierta.
- `scripts/manual.sh` también funciona en Git Bash en Windows (Chrome se toma de `CHROME`).
- Los campos de texto siguen la apariencia clara u oscura.

## 2.1.0 - 2026-11-11

### Agregado

- Claro, oscuro o como Windows. El dock pasa a ser de vidrio claro esmerilado o de vidrio oscuro, y las ventanas de
  configuración, Acerca de y aviso de versión nueva lo siguen, barra de título incluida. «Como Windows» cambia con
  Windows mientras Muelle se ejecuta. Se elige en Configuración → Apariencia o desde el menú del dock. Un archivo de
  configuración de una versión anterior conserva el dock oscuro; una instalación nueva sigue a Windows.
- Doce colores. El elegido pinta el punto de las apps abiertas, los interruptores, los controles deslizantes y lo
  seleccionado, y el icono de las ventanas de Muelle.
- Aviso de versiones nuevas: una vez por día Muelle le pregunta a GitHub el número de la última versión y, si es más
  nueva, ofrece abrir la página de descarga. Se puede desactivar en Configuración → Comportamiento; Acerca de Muelle…
  pregunta cuando se le pide.
- `SHA256SUMS.txt` y los manuales en PDF en cada versión publicada.

### Cambiado

- Un icono nuevo: el barco de tres palos armado del grabado de Frans Huys según Pieter Bruegel el Viejo (Museo
  Metropolitano de Arte, dominio público), dibujado por `scripts/make_icon.py` en los doce colores.
- La ventana de configuración: tarjetas redondeadas, interruptores en lugar de casillas, y sus propias listas
  desplegables, controles deslizantes y barras de desplazamiento. El menú del dock tiene el mismo aspecto
  redondeado.
- El README y los manuales dicen que es solo para x64, y enlazan a la última versión publicada.

### Corregido

- La ventana del instalador mostraba un icono borroso: tomaba el primer cuadro del archivo del icono en lugar del
  más grande.
- Un error mientras Muelle arranca ahora se escribe en `muelle.log`; antes solo llegaba al registro de eventos de
  Windows.

## 2.0.2 - 2026-11-09

### Corregido

- Los datos de depuración incluidos en la ventana del instalador nombraban la carpeta donde se compiló; ahora los
  archivos de código se nombran desde la raíz del repositorio.

## 2.0.1 - 2026-11-08

### Agregado

- `README.txt` y `README.es.txt`, copias en texto plano de los README para leerlas sin un visor de Markdown.
  `scripts/manual.sh` las genera junto con los manuales en PDF, y el instalador las pone junto a `Muelle.exe`.

### Corregido

- Las propiedades de `muelle-setup.exe` decían «Todos los derechos reservados»; ahora dan la licencia
  GPL-2.0-only, como el resto de Muelle.

## 2.0.0 - 2026-11-08

### Agregado

- Interfaz en inglés y castellano. El idioma se elige desde el menú del dock (Idioma / Language) o en
  Configuración, y queda guardado; el primer arranque usa el idioma elegido al instalar, o inglés.
- Instalador con ventana propia en inglés y castellano, elegible desde un menú en cualquier momento. La misma ventana
  se abre para desinstalar desde «Aplicaciones instaladas» de Windows, y ofrece reparar cuando Muelle ya está
  instalado. Cierra un Muelle abierto antes de reemplazar o quitar sus archivos.
- El desinstalador borra la entrada de «Iniciar con Windows» del usuario que desinstala.
- README y manual en PDF en inglés y castellano, con imágenes de cada ventana.
- `scripts\screenshots.ps1`, que genera imágenes de las ventanas para los manuales sin mostrarlas.

### Cambiado

- Licencia: GNU GPL solo versión 2 (GPL-2.0-only); la versión 1.0 era GPL-3.0-or-later.
- Las apps de la Tienda muestran su icono más nítido: el dock lee el paquete de la app y elige el logo más grande o
  el icono de su ejecutable, en lugar del chico que Windows le da a la barra de tareas.
- Corre sobre .NET 10 (la versión 1.0 usaba .NET 8, cuyo soporte termina el 10 de noviembre de 2026).
- Los nombres de las aplicaciones que se agregan en el primer arranque siguen el idioma de la interfaz, y se agrega
  Windows Terminal cuando está (si no, Windows PowerShell).
- Un solo recorrido de las ventanas abiertas por segundo, compartido por todos los monitores, en lugar de uno por
  ventana de dock.
- La configuración se escribe en el disco poco después del último cambio, no en cada paso de un control deslizante.
- La ventana de configuración adapta sus filas a su ancho y ya no corta etiquetas ni valores.
- Los límites del tamaño de los iconos en el archivo de configuración coinciden con la ventana de configuración (de
  24 a 96 px).
- El archivo de registro se mantiene por debajo de 512 KB.
- La versión se fija solo en `src/Muelle/Muelle.csproj`; los instaladores y la ventana Acerca de la leen de ahí.
- Nueva organización del repositorio (`src`, `installer`, `scripts`, `docs`), archivos UTF-8 con finales de línea LF
  y un solo formato de encabezado de licencia.

### Corregido

- Arrastrar fuera del dock una aplicación abierta que no está fijada mostraba la animación de quitar, pero el icono
  se quedaba.
- Cerrar una ventana del dock desde afuera (el instalador, Alt+F4) dejaba el programa en ejecución sin ventanas, así
  su ejecutable seguía en uso durante una actualización.
- Desinstalar dejaba la entrada de «Iniciar con Windows» apuntando a un archivo que ya no existía.
- Los ejecutables se abren solo como archivos de recursos cuando se leen sus iconos.

## 1.0.0 - 2026-11-06

Primera versión: dock flotante (estilo Mac) y panel fijo (estilo Ubuntu) en cualquier borde de la pantalla; un dock
por monitor o un monitor elegido; indicadores de apps abiertas y apps abiertas no fijadas; apps de la Tienda y
objetos del sistema; arrastrar y soltar para agregar, reordenar y quitar; bloqueo de iconos; Finalizar tarea;
ocultar automáticamente; iniciar con Windows; ventanas de configuración y Acerca de; paquete MSI e instalador
hechos con WiX Toolset 5. Interfaz solo en castellano.
