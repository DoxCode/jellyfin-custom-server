# Slider de Doxflix

La portada y el editor necesitan las versiones de Web y Server que incluyen la ruta `/Doxflix/Slider`. La interfaz se configura en **Configuración Doxflix → Slider**. Está desactivada al instalar. Con un Server anterior, Web conserva la portada sin slider. Los clientes anteriores pueden seguir utilizando el servidor sin consumir estas rutas.

## Publicación

- El administrador lee `GET /Doxflix/Slider/Configuration` y guarda la configuración completa mediante `PUT` con el valor recibido de `Revision`. Un conflicto devuelve HTTP 409. Descartar el borrador recarga la versión publicada.
- El orden de `Entries` define la secuencia. Cada entrada identifica una película o serie mediante `ItemId`. Las imágenes proceden del propio título mediante tipo e índice, por ejemplo `Backdrop/0`, o de una subida. Una cadena vacía selecciona el valor automático. En `Logo`, el valor `Text` muestra el título.
- `Media` admite `Image`, `Local`, `YouTube` y `Upload`. El valor de `Trailer` es respectivamente una cadena vacía, el identificador de un extra de tipo tráiler del título, el identificador de YouTube o el identificador de un MP4 subido.
- La portada solicita `GET /Doxflix/Slider` con la sesión del espectador. Server filtra las entradas y comprueba el acceso a los archivos. Web resuelve los metadatos de los títulos en la biblioteca del mismo usuario. La edición y la vista previa administrativa pueden mostrar entradas desactivadas.

## Archivos

`POST /Doxflix/Slider/Assets` recibe el archivo como cuerpo binario con su tipo MIME y devuelve un identificador. Se admiten JPEG, PNG y WebP de hasta 20 MiB y vídeo MP4 H.264 con audio AAC opcional de hasta 500 MiB. Se necesita el FFprobe configurado en Jellyfin. El límite de petición del proxy inverso también afecta a estas subidas.

Los ficheros residen bajo `DataPath/doxflix/slider`. Para respaldar o restaurar el slider hay que conservar juntos `configuration.json`, `images` y `videos`, además de los datos de biblioteca que identifican los títulos. El servidor elimina las subidas sin referencias al publicar. Desactivar conserva los archivos. `DELETE /Doxflix/Slider/Assets/{id}` descarta únicamente subidas temporales. La limpieza horaria retira las que superen 24 horas y reintenta los borrados pendientes. Los originales de las bibliotecas quedan fuera de esta limpieza.

## Diseño y reproducción

Actualiza Server y Web juntos para editar estos parámetros. Los archivos antiguos conservan el diseño panorámico y la presentación automática. Las alturas por dispositivo fijan el tamaño total, incluidas las miniaturas.

- `Style.Layout` admite `Panoramic` y `Cinematic`. `Style.ShowThumbnails` controla las miniaturas del panorámico. `Style.ShowCarouselProgress` controla la línea inferior. Ambos están activados por defecto. `Controls`, `Progress` y `Times` corresponden al reproductor de vídeo.
- `VideoLayout` admite `Auto` (YouTube en recuadro y vídeo nativo de fondo), `Inset` y `Full`. Cada entrada puede elegir `Inherit` (predeterminado), `Inset` o `Full`.
- `VideoAutoplay` por entrada admite `Inherit`, `On` y `Off`. Al heredar se respeta el ajuste global y el avance manual impide el inicio automático. La opción explícita `On` permite iniciarlo en modo manual. El navegador y las preferencias de movimiento pueden impedirlo.
- `StartSeconds` (por defecto 0) y `EndSeconds` (por defecto nulo, hasta el final) son segundos enteros desde el inicio del vídeo. El fin debe superar al inicio. `Seconds` sigue siendo el intervalo de avance independiente.

YouTube necesita conexión y permiso de inserción. Su reproductor conserva sus controles y queda separado del texto. La ficha, los botones habilitados y la navegación tienen prioridad. Si no quedan al menos 200 × 200 píxeles para el reproductor, se conserva la imagen de fondo y «Ver tráiler» abre el vídeo en un diálogo. La autorreproducción nunca abre este diálogo.

## Encuadre y oscurecimiento

- `Style.VideoFrame` controla los vídeos locales y MP4 de fondo. `Fit` admite `Cover` (predeterminado, recorta sin deformar) o `Contain` (vídeo entero sobre negro). `Zoom` va del 100 al 300 % y solo se aplica con `Cover`. Las posiciones `X` e `Y` van del 0 al 100 % y heredan el encuadre de la imagen si son nulas. El recuadro y la pantalla completa siempre muestran el vídeo entero.
- En móvil se toma el primer encuadre definido en este orden de prioridad. Primero se usa `MobileVideoFrame` de la entrada, después `VideoFrame` de la entrada, luego `Style.MobileVideoFrame` y por último `Style.VideoFrame`. En el resto de dispositivos solo se usan los dos ajustes generales de entrada y estilo.
- La entrada puede sustituir el oscurecimiento global de `Style` con un bloque `Shading`. Si se omite o es nulo, hereda todos los valores. `ShowGradient` activa el degradado principal. `GradientSide` admite `Auto`, `Left`, `Right` y `Bottom`. `Shade`, `Darkness` y `Gradient` conservan el color, la intensidad y la extensión. `Solid` controla la parte de esa extensión que mantiene la intensidad inicial (0–100 %, 20 % en instalaciones nuevas y 0 % en archivos anteriores).
- `BottomShadow` activa una sombra inferior negra independiente, con intensidad `BottomDarkness` y extensión `BottomExtent` de 0 a 100 %. Por defecto son 76 % y 32 %. Al leer archivos anteriores la intensidad se calcula a partir del 80 % de la oscuridad original.
