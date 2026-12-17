# Pulso - Especificacion tecnica MVP

## Objetivo

Pulso es un mini reproductor flotante de Windows 11 para controlar Spotify desde la zona de la barra de tareas.
La primera version usa Windows SMTC (System Media Transport Controls), sin integracion directa con el SDK del
reproductor.

## Ventana

- WPF sobre .NET 8 y Windows 10/11.
- Sin bordes, transparente y sin entrada en la barra de tareas.
- Estilo extendido `WS_EX_TOOLWINDOW` y `WS_EX_NOACTIVATE`.
- Posicionamiento sobre el area de trabajo del monitor principal junto a la zona de herramientas.
- Deteccion periodica de pantalla completa exclusiva para ocultar de forma limpia el reproductor.
- Base preparada para un overlay sincronizado en monitores secundarios.

## SMTC

El servicio solicita el manager global de SMTC y filtra la sesion cuyo `SourceAppUserModelId` contiene
"Spotify". Se escuchan cambios de sesion, propiedades multimedia y reproduccion.

Estados:

| Estado | Condicion |
|---|---|
| Disabled | Sin sesion de Spotify o estado detenido/inactivo |
| Paused | Sesion Spotify en pausa |
| Playing | Sesion Spotify reproduciendo |

## Spotify Favoritos

El favorito debe autenticarse mediante Spotify OAuth 2.0 Authorization Code con PKCE.

- Redirect local recomendado: `http://127.0.0.1:<puerto>/callback`
- Scopes: `user-library-read` y `user-library-modify`
- El servicio base mantiene el boton neutro y deshabilitado mientras no haya token.
- Nunca guardar el secreto de cliente en el repositorio. En modo Desktop no debe usarse un `client secret`.
