# Chd Identity API (Asymmetric / RSA)

Same API as [Chd.Identity.Api](../Chd.Identity.Api/README.md), but the token is signed with an RSA private key instead of a shared secret. Port **3367**.

`Security/keys/` contains a throwaway demo key pair (`private.xml` and `public.xml`) so F5 works out of the box; if the files are missing, the API creates them on the first start with `TokenService.GenerateRsaKeys`. In production you must generate fresh keys and never commit private keys. The private key stays here. Give only `public.xml` to the services that validate tokens, see [Chd.Office.Asymmetric.Api](../Chd.Office.Asymmetric.Api/README.md).

```json
"Jwt": {
  "Mode": "Asymmetric",
  "Issuer": "http://localhost:3367/TokenBuilder/login",
  "Audience": "http://localhost:3367/TokenBuilder/login",
  "PrivateKeyPath": "../keys/private.xml",
  "PublicKeyPath": "../keys/public.xml"
}
```

Key paths are relative to the project folder, so start it from this folder (`dotnet run` or Visual Studio). It uses the same PostgreSQL database as the symmetric API (port 3333, started by the launcher).

[Türkçe](README.tr.md)
