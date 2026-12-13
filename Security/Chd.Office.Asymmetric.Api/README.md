# Office API (Asymmetric / RSA)

Same API as [Chd.Office.Api](../Chd.Office.Api/README.md). Only the `Jwt` section changes: it validates tokens with the RSA **public** key and has no private key. Port **3368**.

```json
"Jwt": {
  "Mode": "Asymmetric",
  "Issuer": "http://localhost:3367/TokenBuilder/login",
  "Audience": "http://localhost:3367/TokenBuilder/login",
  "PublicKeyPath": "../keys/public.xml"
}
```

`Program.cs` is the same single line as the symmetric one:

```csharp
builder.Services.UseJwtTokenAuthorization(builder.Configuration);
```

Start [Chd.Identity.Asymmetric.Api](../Chd.Identity.Asymmetric.Api/README.md) first: it creates `Security/keys/public.xml`. Start this API from its own folder because the key path is relative.

[Türkçe](README.tr.md)
