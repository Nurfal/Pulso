# Pulso
La idea básica es hacer un mini reproductor para controlar Spotify (a lo mejor se incluye YouTube pero el producto mínimo viable es para Spotify).
La localización del mini reproductor estará en la barra de tareas, al lado de las herramientas de Windows, priorizando las de Windows.

##### Elementos del reproductor
El reproductor tendrá los siguientes elementos:
- **Botón de pausa/reproducir**
- **Botón de echar hacia atrás**: Funciona como el de Spotify, si estas al inicio de la canción se va a la canción anterior, si está avanzada volverá al inicio. Supongo que esto no lo tengo que programar yo ya que es una instrucción que ya tiene Spotify.
- **Botón de echar hacia delante**: Funciona como el de Spotify, al clicar pasará a la siguiente canción.
- **Botón de añadir a favoritos**: Igual que el de Spotify, un botón añadirá a favoritos la canción, el mismo botón lo eliminará.
- **Habrá una imagen de la canción a la izquierda**: Ya lo hace Windows en el panel de sonido, tengo que poder interactuar así con Spotify

Básicamente es lo que hay en el panel de sonido cuando enciendes Spotify pero en la barra de tareas.

##### Estados del reproductor
El reproductor tendrá 3 estados diferenciados.
- **Deshabilitado**: Todos los botones en gris y no se puede usar las funciones del reproductor.
- **Habilitado en pausa**: Todos los botones habilitados y en funcionamiento, no se escucha música.
- **Habilitado en reproducción**: Todos los botones habilitados y en funcionamiento, se escucha música.

##### Diseño inicial con Figma
![alt text](Photos/image.png)

## Desarrollo

La especificacion tecnica del MVP y la configuracion de Spotify se encuentran en
[docs/mvp-spec.md](docs/mvp-spec.md) y [docs/spotify-setup.md](docs/spotify-setup.md).