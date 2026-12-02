# Chd.Workflow çalışma örneği

Bir iş sürecindeki adımlar ve onay kuralları koda yayıldığında küçük bir değişiklik bile servisleri, durum ekranlarını ve geçmiş açıklamalarını birlikte güncellemeyi gerektirebilir. Bu örnek, izin, satın alma ve destek akışlarında **sonraki adımı seçme kararını** kayıtlı workflow tanımına alır; yetkili kullanıcı bu tanımı Designer'dan düzenler.

Ekranlar işin farklı taraflarını gösterir:

- **Designer:** adımları ve aralarındaki koşullu geçişleri düzenler.
- **Inbox:** kullanıcının işlem yapabileceği bekleyen talepleri listeler.
- **Runner:** seçilen talebin formunu ve izin verilen eylemleri gösterir.

[Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow) süreç tanımını ve çalışan talepleri yönetir; [qp-workflow-react](https://www.npmjs.com/package/qp-workflow-react) bu akış için React arayüz bileşenlerini sağlar.

Bu, launcher'daki **Workflow** seçeneğiyle açılan ayrı örnek uygulamadır; satın alma Before/After karşılaştırması değildir. API'nin Swagger sayfasına uygulama açıldıktan sonra `/swagger` yolundan ulaşılır. Satın alma karşılaştırmasında yalnızca [Workflow Before](../../Docs/Chd.Workflow.tr.md) ve [Workflow After](../../Docs/Chd.Workflow.Purchasing.tr.md) uygulamalarını kullanın.

## Bu örnekte neyi görebilirsiniz?

Üç akışta da uygulama eylemi ve talep verisini motora gönderir. Hangi adımın sırada olduğu Designer'da kaydedilen kurallardan belirlenir; servislerde ikinci bir yönlendirme ağacı tutulmaz.

- `X-Workflow-Roles`, kullanıcının mevcut adımda hangi işlemleri yapabileceğini sınırlar.
- Motor, kaydedilmiş geçişler arasından koşulu sağlayanı seçer.
- Talep açılırken workflow tanımının kopyası alınır; açık talepler bu tanımla devam eder.
- Handler, motorun seçtiği adımı ve işlem geçmişini kaydeder.

Bu ayrım önemlidir: Designer mevcut adımlar ve kurallar arasındaki yönlendirmeyi değiştirir; kayıt, doğrulama ve diğer uygulama işleri API kodunda kalır. Workflow motoru durumu ve geçişleri yönetir, React bileşenleri de bunları kullanıcıya sunar.

## Bileşenler nasıl birleşiyor?

| Bileşen | Görevi | Kaynak |
|---|---|---|
| [Chd.Workflow](https://www.nuget.org/packages/Chd.Workflow) | .NET tarafında tanımları, çalışan talepleri, eylemleri ve geçişleri yönetir. | [NuGet](https://www.nuget.org/packages/Chd.Workflow) · [Kaynak kod](https://github.com/mehmet-yoldas/library-core) |
| [qp-workflow-react](https://www.npmjs.com/package/qp-workflow-react) | Designer, Inbox ve Runner arayüzlerini sağlar; iş akışının durumunu kendisi saklamaz. | [npm](https://www.npmjs.com/package/qp-workflow-react) · [Kaynak kod](https://github.com/mehmet-yoldas/library-core) |
| [CHD Tutorials](https://github.com/mehmet-yoldas/Chd.Tutorials) | Motoru, API'yi ve React arayüzünü bir araya getiren örnek uygulama. | [API](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/Workflow/Chd.Workflow.Sample) · [Arayüz](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/Workflow/chd-workflow-sample-ui) |

Örnek uygulama bu bileşenleri API, veritabanı ve arayüzle birleştirir.

## İçindekiler

- [Örnek akışlar](#ornek-akislar)
- [Projeler ve adresler](#projeler-ve-adresler)
- [Çalıştırma](#calistirma)
- [Bir akışı deneyin](#bir-akisi-deneyin)

## Örnek akışlar

- **İzin talebi:** Çalışan tarih ve gerekçe girer; yönetici onaylar veya reddeder.
- **Satın alma talebi:** 10.000'in altındaki talepler yöneticiye, 10.000 ve üzerindekiler finans ekibine gider.
- **Destek kaydı:** Yüksek öncelikli kayıtlar süpervizöre, diğerleri operasyon ekibine yönlenir.

Arayüzde `TreeDesigner`, `WorkflowInbox` ve `WorkflowRunner` bileşenleri kullanılır. API tarafında `builder.AddWorkflow`, PostgreSQL, `[WorkflowAction]` işleyicileri ve `Node.AllowedRoles` devrededir. Bu örnekte kullanıcı ve roller `X-Workflow-User` ile `X-Workflow-Roles` başlıklarından okunur. Gerçek uygulamada kimlik doğrulanmış kullanıcı JWT claim'lerinden alınmalıdır.

Uygulama açılırken PostgreSQL'e bağlanır. Veritabanı yoksa Docker ile `postgres:16` başlatılır ve `chd_workflow_sample` oluşturulur. Tabloları Workflow hazırlar. Docker kurulu değilse veya Docker Desktop çalışmıyorsa uygulama bunu hata olarak bildirir.

## Projeler ve adresler

| Bileşen | Proje | Adres |
|---|---|---|
| API ve birlikte barındırılan ekran | [Workflow/Chd.Workflow.Sample](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/Workflow/Chd.Workflow.Sample) | Launcher üzerinden açılır |
| Swagger | API ile aynı sunucu | `/swagger` |
| Ayrı React geliştirme sunucusu | [Workflow/chd-workflow-sample-ui](https://github.com/mehmet-yoldas/Chd.Tutorials/tree/master/Workflow/chd-workflow-sample-ui) | http://localhost:5174 |

Arayüz npm'den `qp-workflow-react` paketini kullanır. Bu deponun yanında yerel `library-core/chd-workflow-react` çalışma kopyası varsa Vite onu tercih eder; normal GitHub klonunda npm paketi kullanılır.

```bash
npm install qp-workflow-react
```

```js
import { TreeDesigner, WorkflowInbox, WorkflowRunner } from 'qp-workflow-react'
```

## Çalıştırma

Launcher üzerinden açmak için `Chd.Demo.Launcher`'ı başlangıç projesi seçin, F5'e basın ve **Workflow** menüsünü açın. Launcher API'yi ve birlikte barındırılan ekranı başlatıp tarayıcıda açar. Swagger sayfasına `/swagger` yolundan ulaşabilirsiniz.

İki projeyi ayrı terminallerde çalıştırmak isterseniz:

```powershell
cd Workflow\chd-workflow-sample-ui
npm install
npm run dev
```

```powershell
cd Workflow\Chd.Workflow.Sample
dotnet run
```

## Bir akışı deneyin

1. **Employee** rolüyle giriş yapıp izin, satın alma veya destek talebinden birini başlatın.
2. Rolü **Manager** ya da **Admin / Finance** olarak değiştirin ve bekleyen işi gelen kutusunda açın.
3. Talebi onaylayın veya reddedin; motorun hangi adıma geçirdiğini izleyin.
4. **Designer**'ı açıp bir geçiş koşulunu değiştirin. Kaydedilen tanımın yeni taleplere uygulandığını, açık talebin ise başladığı tanımla devam ettiğini gözlemleyin.

Bu örnekte görebileceğiniz temel fark, sıradaki onay adımının servisteki `if` dallarından değil, kaydedilmiş workflow tanımından seçilmesidir.

[Bileşenlere dön](#bilesenler-nasil-birlesiyor)
