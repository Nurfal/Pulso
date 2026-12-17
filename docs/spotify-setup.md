# Configuracion de Spotify para Pulso

1. Crear una aplicacion en https://developer.spotify.com/dashboard.
2. Registrar como Redirect URI una URL local en bucle invertido, por ejemplo
   `http://127.0.0.1:47832/callback`.
3. Solicitar los scopes `user-library-read` y `user-library-modify`.
4. Usar Authorization Code con PKCE; no distribuir un `client secret` en la aplicacion desktop.
5. Pulso abre el navegador para autorizar la aplicacion la primera vez.
6. El callback local escucha en `http://127.0.0.1:47832/callback`.
7. El `state` se valida antes de intercambiar el codigo.
8. El refresh token se protege con DPAPI en `%LOCALAPPDATA%\Pulso`.
9. Los access tokens se renuevan automaticamente.

El Client ID de la aplicacion se configura en `App.xaml.cs`. El Client ID no es un secreto:
puede distribuirse en una aplicacion desktop. Nunca agregar el Client Secret al proyecto.

El boton Favoritos inicia la autorizacion si todavia no existe sesion.

Endpoints relevantes:

- `GET https://api.spotify.com/v1/me/library/contains?uris=spotify%3Atrack%3A<trackId>`
- `PUT https://api.spotify.com/v1/me/library?uris=spotify%3Atrack%3A<trackId>`
- `DELETE https://api.spotify.com/v1/me/library?uris=spotify%3Atrack%3A<trackId>`
