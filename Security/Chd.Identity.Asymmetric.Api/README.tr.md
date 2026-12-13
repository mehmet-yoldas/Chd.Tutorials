# Chd Identity API (Asimetrik / RSA)

[Chd.Identity.Api](../Chd.Identity.Api/README.tr.md) ile aynı API; ancak token ortak bir secret yerine RSA private key ile imzalanır. Port **3367**.

İlk açılışta API, `TokenService.GenerateRsaKeys` ile `Security/keys/private.xml` ve `Security/keys/public.xml` dosyalarını oluşturur (git'e girmez). Private key sadece burada kalır. Token doğrulayan servislere yalnızca `public.xml` verilir, bkz. [Chd.Office.Asymmetric.Api](../Chd.Office.Asymmetric.Api/README.tr.md).

Key yolları proje klasörüne göredir; bu yüzden bu klasörden başlatın (`dotnet run` veya Visual Studio). Simetrik API ile aynı PostgreSQL veritabanını kullanır (port 3333, launcher başlatır).

[English](README.md)
