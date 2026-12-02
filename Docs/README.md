# CHD dersleri

Bu klasörde API referansı değil, bir iş problemi ve onu çözmek için çalışan örnek bulunur. Her ders önce neyin değiştiğini gösterir, sonra ilgili projeyi ve sınamaları açar.

Workflow ve satın alma örnekleri özellikle "neden workflow" sorusuna cevap vermek için tasarlanmıştır: aynı talebin çalışan ve çalışmayan iki yaklaşımı yan yana okunabilir.

| Kütüphane | Ne işe yarar | Ders | Çalıştır |
|---|---|---|---|
| [Chd.Coordination](https://www.nuget.org/packages/Chd.Coordination) | Redis ile dağıtık kilit, tekrarlı isteği önleme ve Saga | [Chd.Coordination](./Chd.Coordination.md) | `Chd.Coordination.Examples` |
| [Chd.Mapping.Roslyn.Advanced](https://www.nuget.org/packages/Chd.Mapping.Roslyn.Advanced) | Derleme sırasında eşleme kodu üretir | [Türkçe rehber](./Chd.Mapping.tr.md) · [İngilizce rehber](./Chd.Mapping.md) | `Chd.Mapping.Bechmark` |
| [Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow) | Değişen iş akışını koda gömmeden tanımlayıp çalıştırır | [Türkçe rehber](./Chd.Workflow.tr.md) · [İngilizce rehber](./Chd.Workflow.md) · [Türkçe satın alma karşılaştırması](./Chd.Workflow.Purchasing.tr.md) · [İngilizce satın alma karşılaştırması](./Chd.Workflow.Purchasing.md) | `Workflow/Chd.Workflow.Sample`, menü 3 ve 4 |

Redis isteyen dersler için:

```bash
docker run -d -p 6379:6379 redis:7-alpine
```

Yük testi ve Grafana, kütüphane dersi değildir. Ölçüm `Chd.LoadTests` içinden menüyle çalışır. İzleme `Executables/start-monitoring.bat` ile açılır.
