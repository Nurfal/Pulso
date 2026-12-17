# Configuracion de Spotify para Pulso

1. Crear una aplicacion en https://developer.spotify.com/dashboard.
2. Registrar como Redirect URI una URL local en bucle invertido, por ejemplo
   `http://127.0.0.1:47832/callback`.
3. Solicitar los scopes `user-library-read` y `user-library-modify`.
4. Usar Authorization Code con PKCE; no distribuir un `client secret` en la aplicacion desktop.
5. Implementar el intercambio de codigo y el almacenamiento seguro del refresh token en DPAPI
   mediante `ProtectedData` o Credential Manager.
6. Completar `SpotifyFavoriteService` y reemplazar los `TODO` antes de habilitar el boton.

Endpoints relevantes:

- `GET https://api.spotify.com/v1/me/tracks/contains?ids=<trackId>`
- `PUT https://api.spotify.com/v1/me/tracks?ids=<trackId>`
- `DELETE https://api.spotify.com/v1/me/tracks?ids=<trackId>`
