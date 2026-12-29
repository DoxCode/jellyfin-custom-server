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

La reproducción de YouTube requiere acceso a Internet y permiso para incrustar el vídeo. El reproductor aparece junto al texto. El navegador puede impedir la reproducción automática.
