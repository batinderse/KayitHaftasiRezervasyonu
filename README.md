# Kayıt Haftası Rezervasyon Sunucusu (Proje II)

Kocaeli Üniversitesi Bilgisayar Mühendisliği Bölümü  
Yazılım Laboratuvarı I - 2026–2027 Güz, Proje II  
**İşlem Zamanlama, Eşzamanlılık ve Kilitler**

---

## 🚀 Proje Mimarisi ve Özellikleri

Bu proje, üniversite kayıt haftasındaki yoğun rezervasyon taleplerini iki farklı modda işleten bir sunucu ve web arayüzünden oluşur:

1. **Simülasyon Modu (Ayrık Olay Güdümlü Simülatör):**
   - **Desteklenen Politikalar:** `FCFS`, `SJF`, `ONCELIK` (Rol Önceliği + Yaşlanma / Aging), `RR` (Round Robin).
   - Zaman milisaniye hassasiyetinde adım adım işletilir.
   - Çoklu işçi (`isci_sayisi`), bağlam değişimi süresi (`baglam_ms`), kuantum süresi (`kuantum_ms`) kuralları birebir uygulanır.
   - Resmi PDF'teki 8 taleplik örnek senaryoyu **%100 tam eşleşmeyle** geçer.

2. **Canlı Mod (Çoklu İş Parçacığı & İnce Taneli Kilitler):**
   - `isci_sayisi` kadar bağımsız `Thread` çalışır.
   - Her işçi aldığı talep için `islem_ms` kadar gerçek bekleme yapar (`Thread.Sleep`), bu bekleme sırasında **hiçbir kilit tutulmaz**.
   - Veri güncelleme anında **İnce Taneli Kilitler (Fine-grained locking)** kullanılır: Kullanıcı bazlı ve slot bazlı bağımsız kilit nesneleri devrededir. Farklı kullanıcılara ve slotlara ait işlemler birbirini beklemez.
   - **Kilitlenme (Deadlock) Önleme:** Tüm kilitler global deterministik anahtar sırasına (`Ordinal` sıralı) göre edinilir. Döngüsel bekleme (cyclic wait) imkansız kılınmıştır.
   - **K9 Günlük Tutarlılığı:** Üretilen `gunluk.jsonl` tek iş parçacığıyla tekrar oynatıldığında her satırın durumu ve kodu birebir aynı çıkar.

3. **Modern Web Arayüzü (HTML5 + Tailwind CSS):**
   - **Gantt / İşçi Zaman Çizelgesi:** Her işçi ayrı satırda, çalışma parçaları kutu olarak, bağlam değişimleri çizgili/desenli (`context-switch-stripe`), reddedilen son parçalar kırmızı belirteçle gösterilir.
   - **Zamanda Gezinme (Timeline Scrubber):** Zaman slider'ı kaydırıldığında o milisaniyedeki hazır kuyruk sırası, her işçinin o anki durumu ve tüm kaynak slotlarının sahiplikleri anlık güncellenir.
   - **4 Politikanın Kıyaslanması:** FCFS, SJF, ONCELIK ve RR algoritmaları tek tıkla aynı anda çalıştırılır; metrikler ve sonucu politikaya göre değişen talepler sarı rozetle listelenir.
   - **Canlı Mod Paneli:** Gerçek zamanlı ilerleme ve K9 madde 5 tutarlılık denetimi.

---

## 🛠️ Çalıştırma Kılavuzu

### 1. Komut Satırı (CLI) Modu

PDF şartnamesine uygun olarak betikler şu şekilde çağrılır:

#### Simülasyon Modu:
```powershell
.\calistir.bat ornek\baslangic.json ornek\talepler.jsonl > sonuclar.jsonl
```
*(Linux/macOS için: `./calistir.sh ornek/baslangic.json ornek/talepler.jsonl > sonuclar.jsonl`)*

#### Canlı Mod:
```powershell
.\calistir.bat ornek\baslangic.json ornek\talepler.jsonl --canli > gunluk.jsonl
```
*(Linux/macOS için: `./calistir.sh ornek/baslangic.json ornek/talepler.jsonl --canli > gunluk.jsonl`)*

---

### 2. Web Arayüzünü Başlatma

Web sunucusunu başlatmak için parametresiz çalıştırmanız yeterlidir:

```powershell
dotnet run
```
veya:
```powershell
.\calistir.bat --web
```

Açılan sunucuya tarayıcınızdan erişebilirsiniz:
👉 **http://localhost:5000**
