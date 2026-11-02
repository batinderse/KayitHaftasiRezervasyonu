using System.Collections.Concurrent;
using KayitHaftasiSunucusu.Core.Models;

namespace KayitHaftasiSunucusu.Core.Engine;

public class CanliModSonucu
{
    public List<IslemGunluguSatiri> Gunluk { get; set; } = new();
    public bool DogrulamaBasarili { get; set; }
    public string? DogrulamaMesaji { get; set; }
    public int GecenSureMs { get; set; }
}

public class CanliModMotoru
{
    private readonly BaslangicConfig _config;
    private readonly RezervasyonDurumu _rezervasyon;
    private readonly ConcurrentDictionary<string, object> _kilitler = new(StringComparer.Ordinal);
    private int _kureselSira = 0;

    public CanliModMotoru(BaslangicConfig config)
    {
        _config = config;
        _rezervasyon = new RezervasyonDurumu(config);
    }

    private object GetLockObject(string key)
    {
        return _kilitler.GetOrAdd(key, _ => new object());
    }

    public CanliModSonucu Calistir(List<Talep> talepler, Action<int, int>? ilerlemeBildirimi = null)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var gunluk = new ConcurrentBag<IslemGunluguSatiri>();
        var talepKuyrugu = new ConcurrentQueue<Talep>(talepler.OrderBy(t => t.No));
        int toplamTalep = talepler.Count;
        int islenenTalepSayisi = 0;

        int isciSayisi = Math.Max(1, _config.IsciSayisi);
        var workers = new Thread[isciSayisi];

        for (int i = 0; i < isciSayisi; i++)
        {
            int isciId = i + 1;
            workers[i] = new Thread(() =>
            {
                while (talepKuyrugu.TryDequeue(out var talep))
                {
                    // 2. Her iş parçacığı aldığı talep için islem_ms kadar gerçek milisaniye bekler.
                    // Bu bekleme sırasında hiçbir kilit tutulmamalıdır!
                    if (talep.IslemMs > 0)
                    {
                        Thread.Sleep(talep.IslemMs);
                    }

                    // 3. Etki uygulanırken kullanılan verilere ince taneli (fine-grained) kilitlerle erişilir.
                    // Deadlock önlemek için kilit anahtarları alfabetik (Ordinal) sırada sıralanır.
                    var gerekliKilitAnahtarlari = BelirleKilitAnahtarlari(talep);
                    gerekliKilitAnahtarlari.Sort(StringComparer.Ordinal);

                    IslemGunluguSatiri logEntry;
                    using (AcquireLocksInOrder(gerekliKilitAnahtarlari))
                    {
                        var (durum, kod) = _rezervasyon.TalepUygula(talep);
                        int sira = Interlocked.Increment(ref _kureselSira);

                        logEntry = new IslemGunluguSatiri
                        {
                            Sira = sira,
                            No = talep.No,
                            Isci = isciId,
                            Durum = durum,
                            Kod = kod
                        };
                    }

                    gunluk.Add(logEntry);
                    int bittiSayi = Interlocked.Increment(ref islenenTalepSayisi);
                    ilerlemeBildirimi?.Invoke(bittiSayi, toplamTalep);
                }
            })
            {
                Name = $"IsciThread-{isciId}"
            };

            workers[i].Start();
        }

        foreach (var w in workers)
        {
            w.Join();
        }

        sw.Stop();

        // Günlüğü sira sırasına göre sırala
        var siraliGunluk = gunluk.OrderBy(g => g.Sira).ToList();

        // 5. Günlük tutarlılığı doğrulaması
        var (basarili, mesaj) = GunlukDogrulayici.Dogrula(_config, talepler, siraliGunluk);

        return new CanliModSonucu
        {
            Gunluk = siraliGunluk,
            DogrulamaBasarili = basarili,
            DogrulamaMesaji = mesaj,
            GecenSureMs = (int)sw.ElapsedMilliseconds
        };
    }

    private List<string> BelirleKilitAnahtarlari(Talep talep)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);

        // Kullanıcı kilidi
        if (!string.IsNullOrEmpty(talep.Kullanici))
        {
            keys.Add($"user:{talep.Kullanici.ToLowerInvariant()}");
        }

        // Slot kilitleri
        if (!string.IsNullOrEmpty(talep.Kaynak) && talep.Slot.HasValue)
        {
            keys.Add($"slot:{talep.Kaynak.ToLowerInvariant()}:{talep.Slot.Value}");
        }

        if (talep.Kalemler != null)
        {
            foreach (var k in talep.Kalemler)
            {
                if (!string.IsNullOrEmpty(k.Kaynak))
                {
                    keys.Add($"slot:{k.Kaynak.ToLowerInvariant()}:{k.Slot}");
                }
            }
        }

        return keys.ToList();
    }

    private LockContext AcquireLocksInOrder(List<string> sortedKeys)
    {
        var lockObjects = sortedKeys.Select(GetLockObject).ToList();
        return new LockContext(lockObjects);
    }

    public class LockContext : IDisposable
    {
        private readonly List<object> _locks;

        public LockContext(List<object> locks)
        {
            _locks = locks;
            foreach (var l in _locks)
            {
                Monitor.Enter(l);
            }
        }

        public void Dispose()
        {
            for (int i = _locks.Count - 1; i >= 0; i--)
            {
                Monitor.Exit(_locks[i]);
            }
        }
    }
}

public static class GunlukDogrulayici
{
    public static (bool Basarili, string Mesaj) Dogrula(BaslangicConfig config, List<Talep> talepler, List<IslemGunluguSatiri> gunluk)
    {
        var talepMap = talepler.ToDictionary(t => t.No);
        var tekrarReplayDurumu = new RezervasyonDurumu(config);
        var islenmeSayilari = new Dictionary<int, int>();

        foreach (var satir in gunluk.OrderBy(g => g.Sira))
        {
            if (!talepMap.TryGetValue(satir.No, out var talep))
            {
                return (false, $"Günlükte talep #{satir.No} talep listesinde bulunamadı!");
            }

            islenmeSayilari[satir.No] = islenmeSayilari.GetValueOrDefault(satir.No) + 1;
            if (islenmeSayilari[satir.No] > 1)
            {
                return (false, $"Talep #{satir.No} günlükte birden fazla kez bulunuyor!");
            }

            var (replayDurum, replayKod) = tekrarReplayDurumu.TalepUygula(talep);

            if (replayDurum != satir.Durum || replayKod != satir.Kod)
            {
                return (false, $"Tutarsızlık saptandı! Sıra #{satir.Sira}, Talep #{satir.No}: Günlükteki={satir.Durum} ({satir.Kod}), Replay={replayDurum} ({replayKod})");
            }
        }

        var eksikTalep = talepler.FirstOrDefault(t => !islenmeSayilari.ContainsKey(t.No));
        if (eksikTalep != null)
        {
            return (false, $"Talep #{eksikTalep.No} günlükte bulunamadı!");
        }

        return (true, "K9 Madde 5 Doğrulaması BAŞARILI: Tek iş parçacıklı tekrar işletiminde tüm satırların durum ve hata kodları birebir aynı çıktı.");
    }
}
