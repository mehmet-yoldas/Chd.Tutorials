# Chd.Workflow

[Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow) tanımı ve çalışan örneği saklar. Ekran [qp-workflow-react](https://www.npmjs.com/package/qp-workflow-react) paketindedir: `TreeDesigner`, `WorkflowInbox`, `WorkflowRunner`.

Bu depodaki örnek ikisini birbirine bağlar.

| Parça | Yol | Adres |
|---|---|---|
| API | `Workflow/Chd.Workflow.Sample` | http://localhost:5088 |
| Swagger | aynı süreç | http://localhost:5088/swagger |
| Arayüz | `Workflow/chd-workflow-sample-ui` | http://localhost:5174 |

API `builder.AddWorkflow` ile açılır. Adımlar `[WorkflowAction]` ile yazılır. Kim hangi düğümü görür, `Node.AllowedRoles` ile seçilir. Örnek kimliği `X-Workflow-User` ve `X-Workflow-Roles` başlıklarından okur.

İlk açılışta PostgreSQL yoksa örnek, Docker’da `postgres:16` başlatır ve `chd_workflow_sample` veritabanını oluşturur. Docker kapalıysa süreç durur.

## Çalıştır

`Chd.Demo.Launcher` içinde Workflow’u seçin. API ve ekran birlikte açılır, adres http://localhost:5088 olur. Docker çalışıyor olmalıdır.

Denenecek üç akış:

- İzin: çalışan gün ve gerekçe girer, yönetici onaylar veya reddeder.
- Satınalma: 10.000 altı yöneticiye, 10.000 ve üstü finansa gider.
- Destek: yüksek öncelik süpervizöre, geri kalanı operasyona gider.

Ayrıntı: [Workflow/Chd.Workflow.Sample/README.md](../Workflow/Chd.Workflow.Sample/README.md).
