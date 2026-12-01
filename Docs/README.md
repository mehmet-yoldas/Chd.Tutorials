# Chd eğitimleri

Bu klasör Chd kütüphanelerinin dersleridir. Her ders kısa kullanımı ve çalıştırılacak projeyi gösterir.

| Kütüphane | Ne işe yarar | Ders | Çalıştır |
|---|---|---|---|
| [Chd.Coordination](https://www.nuget.org/packages/Chd.Coordination) | Redis üzerinde kilit, idempotency, saga | [Chd.Coordination](./Chd.Coordination.md) | `Chd.Coordination.Examples` |
| [Chd.Mapping.Roslyn.Advanced](https://www.nuget.org/packages/Chd.Mapping.Roslyn.Advanced) | Derleme sırasında eşleme | [English](./Chd.Mapping.md) · [Türkçe](./Chd.Mapping.tr.md) | `Chd.Mapping.Bechmark` |
| [Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow) | Tanımı ve çalışan işi saklar. Sırayı ağaç seçer | [Türkçe](./Chd.Workflow.md) · [English](./Chd.Workflow.Purchasing.md) · [Kod](./Chd.Workflow.Purchasing.tr.md) | `Workflow/Chd.Workflow.Sample`, menü 3 ve 4 |

Redis isteyen dersler için:

```bash
docker run -d -p 6379:6379 redis:7-alpine
```

Yük testi ve Grafana, kütüphane dersi değildir. Ölçüm `Chd.LoadTests` içinden menüyle çalışır. İzleme `Executables/start-monitoring.bat` ile açılır.
