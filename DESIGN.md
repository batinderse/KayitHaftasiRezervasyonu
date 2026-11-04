# Kayıt Haftası Rezervasyon Sunucusu — Arayüz Tasarım Sistemi

Bu belge, Airtable, Linear ve Cal.com tasarım analizlerinden yararlanarak bu projeye özel arayüz kararlarını tanımlar. Referans dosyalarındaki markaya özel fontlar, renkler ve pazarlama sayfası düzenleri aynen kopyalanmaz. Ürün; ders kayıt taleplerini zamanlayan, simüle eden ve canlı iş parçacığı/kilit davranışını gösteren teknik bir kontrol panelidir. Arayüz hızlı taranabilir, veriyi öne çıkaran ve Türkçe kullanımda rahat okunur olmalıdır.

## Tasarım yönü

- **Airtable’dan:** Sade açık zemin, editoryal boşluk kullanımı, ölçülü vurgu kartları ve net tipografi hiyerarşisi.
- **Linear’dan:** Yoğun veride düzen, ince ayraçlar, teknik/monospace değerler ve tek bir kontrollü vurgu rengi.
- **Cal.com’dan:** Takvim ve zamanlama bağlamına uygun dostane ton, anlaşılır durum etiketleri, yumuşak kart köşeleri ve doğrudan ürün arayüzü.
- **Bu projeye uyarlama:** Açık temalı operasyon paneli. Gündelik kontroller açık yüzeylerde kalır; koyu yüzey yalnızca üst uygulama başlığında ve isteğe bağlı teknik bölümlerde kullanılır. Indigo/menekşe ana etkileşim rengidir; kabul, ret, uyarı ve bağlam değişimleri kendi anlamsal renklerini kullanır.

## Tasarım ilkeleri

1. Önce işin durumu görünür olmalı: seçili algoritma, işçi sayısı, kuantum ve işlem durumu kolayca bulunur.
2. Özet metrikler (toplam süre, bekleme, kabul/ret, bağlam değişimi) sonuç listesinden önce sunulur.
3. Simülasyon, politika karşılaştırması, canlı mod ve dosya/parametre alanları açık sekmelerle ayrılır.
4. Renk tek başına anlam taşımaz. Durumlar metin etiketi ve mümkünse ikonla da ifade edilir.
5. Teknik veriler hizalı ve karşılaştırılabilir olmalı; süreler ve kimlikler için tabular rakamlar/monospace kullanılabilir.
6. Hareket, Gantt çizelgesini ve canlı ilerlemeyi açıklamak için kullanılır; dekoratif animasyon eklenmez.

## Renkler

| Token | Değer | Kullanım |
|---|---|---|
| `canvas` | `#F8FAFC` | Uygulama arka planı |
| `surface` | `#FFFFFF` | Kartlar, paneller, menüler |
| `surface-subtle` | `#F1F5F9` | Form alanları, ikincil bloklar |
| `surface-dark` | `#0F172A` | Üst başlık/teknik koyu blok |
| `ink` | `#0F172A` | Başlıklar ve ana metin |
| `body` | `#334155` | Gövde metni |
| `muted` | `#64748B` | İkincil metin, açıklamalar |
| `border` | `#E2E8F0` | Kart ve tablo sınırları |
| `border-strong` | `#CBD5E1` | Form sınırları ve belirgin ayraçlar |
| `primary` | `#4F46E5` | Ana düğme, seçili sekme, odak |
| `primary-hover` | `#4338CA` | Basılı/etkin ana eylem |
| `primary-soft` | `#EEF2FF` | Seçili/yardımcı vurgu yüzeyi |
| `success` | `#15803D` | Kabul, başarılı doğrulama |
| `success-soft` | `#F0FDF4` | Başarılı durum arka planı |
| `warning` | `#B45309` | Bekleyen işlem, dikkat |
| `warning-soft` | `#FFFBEB` | Uyarı arka planı |
| `danger` | `#B91C1C` | Ret, hata |
| `danger-soft` | `#FEF2F2` | Hata/ret arka planı |
| `info` | `#0369A1` | Bilgi ve canlı çalışma durumu |
| `context-switch` | `#D97706` | Gantt bağlam değişimi işareti |

Renkler CSS değişkenleri veya projede kullanılan sınıf tokenları üzerinden yönetilir. Yeni rastgele vurgu renkleri eklenmez. Gantt görev renkleri algoritma/işçi ayrımını gösterebilir; kabul/ret semantiğiyle karıştırılmaz.

## Tipografi

- **Arayüz fontu:** Inter; yüklü değilse `system-ui, -apple-system, "Segoe UI", sans-serif`.
- **Teknik değerler:** JetBrains Mono; yüklü değilse `ui-monospace, SFMono-Regular, Consolas, monospace`.
- **Sayfa başlığı:** 24–30 px, 600 ağırlık, satır yüksekliği 1.2.
- **Bölüm başlığı:** 18–20 px, 600 ağırlık.
- **Kart/alan başlığı:** 14–16 px, 600 ağırlık.
- **Gövde:** 14 px (yoğun tabloda 13 px altına inmemeli), 400 ağırlık, satır yüksekliği 1.45–1.6.
- **Etiket ve yardımcı metin:** 12–13 px, 500 ağırlık; kontrast okunaklı tutulmalı.
- Süre, sıra numarası, işçi kimliği gibi veriler tabular rakamlarla hizalanır. Başlıklar gereksiz kalınlaştırılmaz.

## Yerleşim ve boşluk

- 4 px temel aralık ölçeği: `4, 8, 12, 16, 24, 32, 48` px.
- Ana içerik genişliği en fazla yaklaşık 1280 px; masaüstünde ortalı.
- Ana panel aralıkları 20–24 px; kart iç boşluğu 16–24 px.
- Üst uygulama başlığı kompakt; sekme çubuğu görünür ve yatay taşmada erişilebilir olmalı.
- Parametreler tek bir kontrol bandında gruplanmalı. Dar ekranda 2 sütuna, telefonda tek sütuna düşmeli.
- Sonuç özeti masaüstünde yan yana metrik kartları, küçük ekranda 2 sütun/tek sütun olarak akmalı.
- Tablo ve günlükler geniş ekranda kullanılabilir alanı doldurmalı; dar ekranda yatay kaydırma içeren kendi kapsayıcısında kalmalı.

## Şekil, sınır ve derinlik

- Küçük kontroller: 6–8 px köşe.
- Kartlar ve paneller: 10–12 px köşe.
- Durum etiketleri: tam kapsül veya sade dikdörtgen; aynı ekranda tutarlı seçim.
- Kartlarda önce ince sınır (`1px solid border`), gerektiğinde çok hafif gölge kullanılır. Ağır gölge, cam efekti ve parlak gradyan kullanılmaz.
- Birbirine bağlı tablo satırlarında kart gölgesi yerine ayraç çizgileri tercih edilir.

## Bileşen davranışları

### Üst başlık

Koyu lacivert yüzey üzerinde proje adı, kısa teknik açıklama ve birincil eylemler bulunur. Proje rozeti küçük ve ikincil kalır. Başlık satırında fazla sayıda yüksek vurgulu düğme kullanılmaz.

### Sekmeler

Simülasyon, politika karşılaştırması, canlı mod ve dosyalar ayrı sekmelerdir. Seçili sekme renk ve alt çizgiyle belirtilir; klavye odağı ayrıca görünür. Küçük ekranda sekme adları kırpılmamalı; yatay kaydırma kabul edilebilir.

### Parametre formu

Her kontrolün görünür Türkçe etiketi bulunur. Sayısal alanlarda birim (`ms`, işçi) etiketin yanında veya alanın yakınında belirtilir. Odak göstergesi belirgin olur. Geçersiz değerlerde alanın altında kısa hata açıklaması gösterilir; yalnızca kırmızı sınır yeterli değildir.

### Düğmeler

- Birincil: indigo dolgu, beyaz metin; yalnızca ekrandaki ana eylem için (ör. “Simülasyonu Çalıştır”).
- İkincil: beyaz/açık yüzey, ince sınır.
- Tehlikeli eylem: kırmızı ton; yalnızca durdurma/silme gibi işlemlerde.
- Yükleme/çalışma sırasında düğme durumu ve ilerleme anlaşılır biçimde güncellenir; aynı işlem yinelenerek başlatılamaz.
- Dokunma alanı tercihen en az 40–44 px yüksekliğinde olur.

### Özet metrik kartları

Değer büyük ve kolay taranır; başlık ve birim açıkça görünür. Kabul/ret metrikleri yeşil/kırmızı yumuşak yüzey ve yazılı etiketle desteklenir. Sıfır veya henüz hesaplanmamış değerler “—” ya da “Bekleniyor” ile ayrıştırılır.

### Gantt çizelgesi

Zaman ekseni, görev blokları ve işçi satırları belirgin biçimde hizalanır. Bağlam değişimi amber taralı işaretle gösterilir ve açıklama/legend içerir. Görev kimliği ve süre bilgisi blokta ya da erişilebilir açıklamada sunulur. Çok sayıda görevde çizelge yatay kaydırılabilir; eksen ve işçi etiketleri mümkün olduğunda sabit kalır.

### Sonuç tabloları ve canlı günlük

Başlık satırı sabitlenebilir; satır ayraçları hafif tutulur. Sıralama/filtreleme varsa kontrolü tablo başlığında gösterilir. Canlı günlükte saat ve iş parçacığı kimliği monospace hizalanır. Kabul, ret, hata ve bekleme durumları yazılı rozetlerle gösterilir. Yeni satırlar geldiğinde kullanıcı sayfanın altındaysa takip edilir; yukarı kaydırıp geçmişi inceliyorsa ekran zorla aşağı çekilmez.

### Boş, yükleniyor ve hata durumları

- Boş: ne yapılacağını bir cümleyle açıkla ve ilgili eylemi sun.
- Yükleniyor: işlem adını ve mümkünse gerçek ilerlemeyi göster; sahte ilerleme yüzdesi kullanma.
- Başarılı: tamamlanma ve işlenen talep sayısını belirt.
- Hata: kullanıcıya anlaşılır neden ve düzeltme yolu sun; teknik ayrıntılar açılabilir bölümde verilebilir.

## Erişilebilirlik ve uyarlanabilirlik

- Metin ve etkileşimli öğelerde yeterli kontrast sağla; durum rengini metin/ikonla tamamla.
- Tüm kontroller klavyeyle kullanılmalı; odak halkası her zaman görünür olmalı.
- Form alanları gerçek etiketlerle eşleştirilmeli; sonuç ve canlı durum güncellemeleri uygun erişilebilir bildirimle duyurulmalı.
- 320 px genişlikten başlayarak yatay taşma ve kesilen ana eylemler kontrol edilmeli.
- Masaüstü: parametreler yatay kontrol bandı, metrikler tek sıra, sonuçlar geniş tablo.
- Tablet: parametreler 2–3 sütun, metrikler 2 sütun.
- Telefon: tek sütun form, 2 sütun metrik veya tek sütun; tablolar/çizelgeler ayrı yatay kaydırma alanı.
- Hareket azaltma tercihi açıksa animasyonlar kapatılır veya sadeleştirilir.

## Yapılacaklar / kaçınılacaklar

### Yap

- Görev odaklı paneli temiz, açık ve yüksek okunaklı tut.
- Linear’ın teknik yoğunluk yönetimini veri tablosu, günlük ve durum sunumunda kullan.
- Cal.com’un zamanlama bağlamına uygun anlaşılır etiket ve takvim/gantt düzeninden yararlan.
- Airtable’ın boşluk ve vurgu yüzeyi yaklaşımını yalnızca önemli özet ve açıklamalarda kullan.
- Aynı durum için uygulamanın her yerinde aynı renk ve metin etiketini kullan.

### Kaçın

- Linear’ın koyu pazarlama sayfasını tüm uygulamaya taşımak; uzun veri tablolarında açık tema esas kalır.
- Her kartı renkli yapmak, dekoratif gradyanlar veya büyük pazarlama hero alanları eklemek.
- Haas Grotesk, Cal Sans ya da Linear’a özel ticari fontları zorunlu kılmak; Inter ve sistem yedekleri yeterlidir.
- Renk dışında hiçbir ipucu vermeden kabul/ret veya hata anlatmak.
- Gerçek API ilerlemesi yokken yüzde göstermek ya da canlı durum varmış gibi animasyon oynatmak.
- Tablolarda okunamayacak kadar küçük yazı, gereksiz sütun ve ağır gölge kullanmak.

## Uygulama notu

Bu dosya, arayüz iyileştirmeleri için tasarım kaynağıdır; ürün işlevleri veya PDF isterlerinin yerine geçmez. Mevcut HTML/Tailwind yapısı içinde kademeli uygulanmalı, API ve algoritma davranışı tasarım değişiklikleriyle etkilenmemelidir.
