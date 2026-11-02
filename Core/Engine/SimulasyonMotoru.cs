using KayitHaftasiSunucusu.Core.Models;

namespace KayitHaftasiSunucusu.Core.Engine;

public class SimulasyonMotoru
{
    private class IsciDurumu
    {
        public int Id { get; set; }
        public int? SonCalistirilanTalepNo { get; set; }
        public bool Mesgul { get; set; }
        public int MesgulBitisZamani { get; set; }
        public TalepState? CalisanTalep { get; set; }
        public int CalisanParcaBaslangic { get; set; }
        public int? BaglamBaslangic { get; set; }
        public int? BaglamBitis { get; set; }
    }

    private class TalepState
    {
        public Talep Talep { get; set; } = null!;
        public int KalanIslemMs { get; set; }
        public int? BaslamaMs { get; set; }
        public int BitisMs { get; set; }
        public int SonIsciId { get; set; }
    }

    public static SimulasyonCiktisi Calistir(BaslangicConfig config, List<Talep> talepler, string? politikaOverride = null)
    {
        var cfg = new BaslangicConfig
        {
            Politika = politikaOverride ?? config.Politika,
            IsciSayisi = config.IsciSayisi,
            KuantumMs = config.KuantumMs,
            BaglamMs = config.BaglamMs,
            YaslanmaMs = config.YaslanmaMs,
            Roller = config.Roller,
            Kaynaklar = config.Kaynaklar,
            Kullanicilar = config.Kullanicilar
        };

        var sonuc = new SimulasyonCiktisi
        {
            Config = cfg,
            Talepler = talepler
        };

        var rezervasyon = new RezervasyonDurumu(cfg);

        // Talep durumlarını hazırla
        var talepStates = talepler.Select(t => new TalepState
        {
            Talep = t,
            KalanIslemMs = t.IslemMs
        }).ToDictionary(ts => ts.Talep.No);

        var isciler = Enumerable.Range(1, cfg.IsciSayisi).Select(id => new IsciDurumu
        {
            Id = id,
            SonCalistirilanTalepNo = null,
            Mesgul = false,
            MesgulBitisZamani = 0
        }).ToList();

        var hazirKuyruk = new List<TalepState>();
        var gelmemisTalepler = talepStates.Values.OrderBy(ts => ts.Talep.VarisMs).ThenBy(ts => ts.Talep.No).ToList();
        var tamamlananTalepler = new List<TalepSonucu>();

        int toplamBaglamDegisimi = 0;
        int t = 0;

        void SnapshotKaydet(int an)
        {
            var snapshot = new AnlikDurumKaresi
            {
                ZamanMs = an,
                HazirKuyruk = hazirKuyruk.Select(k => k.Talep.No).ToList(),
                IsciAktifTalep = isciler.ToDictionary(i => i.Id, i => i.CalisanTalep?.Talep.No),
                SlotSahipleri = rezervasyon.GetSlotDurumuSnapshot()
            };
            sonuc.ZamanCizelgesi.Add(snapshot);
        }

        // Ana simülasyon döngüsü
        while (tamamlananTalepler.Count < talepler.Count)
        {
            // Olay anında mıyız?
            // 1. Bu anda biten parçalar ele alınır
            var bitenIsciler = isciler.Where(i => i.Mesgul && i.MesgulBitisZamani == t).ToList();
            var buAndaAyrilanRR = new List<TalepState>();
            var buAndaSonuclanan = new List<(TalepState State, int IsciId)>();

            foreach (var isci in bitenIsciler)
            {
                var ts = isci.CalisanTalep!;
                isci.Mesgul = false;
                isci.CalisanTalep = null;

                if (ts.KalanIslemMs == 0)
                {
                    // İşi tamamlandı
                    ts.BitisMs = t;
                    ts.SonIsciId = isci.Id;
                    buAndaSonuclanan.Add((ts, isci.Id));
                }
                else
                {
                    // RR kuantumu bitti, ayrılır
                    ts.SonIsciId = isci.Id;
                    buAndaAyrilanRR.Add(ts);
                }
            }

            // K5: Aynı anda biten talepler talep numarası sırasıyla sonuçlanır
            buAndaSonuclanan.Sort((a, b) => a.State.Talep.No.CompareTo(b.State.Talep.No));
            foreach (var item in buAndaSonuclanan)
            {
                var ts = item.State;
                var (durum, kod) = rezervasyon.TalepUygula(ts.Talep);
                int beklemeMs = ts.BitisMs - ts.Talep.VarisMs - ts.Talep.IslemMs;
                var res = new TalepSonucu
                {
                    No = ts.Talep.No,
                    Isci = item.IsciId,
                    BaslamaMs = ts.BaslamaMs ?? ts.Talep.VarisMs,
                    BitisMs = ts.BitisMs,
                    BeklemeMs = beklemeMs,
                    Durum = durum,
                    Kod = kod
                };
                tamamlananTalepler.Add(res);

                // Son parçayı da kaydet
                var sonParca = sonuc.Parcalar.LastOrDefault(p => p.TalepNo == ts.Talep.No && p.IsciId == item.IsciId && p.BitisMs == t);
                if (sonParca != null)
                {
                    sonParca.IsSonParca = true;
                    sonParca.Durum = durum;
                    sonParca.Kod = kod;
                }
            }

            // 2. Varış zamanı bu an olan talepler, talep numarası sırasıyla hazır kuyruğa eklenir
            var varanTalepler = gelmemisTalepler.Where(ts => ts.Talep.VarisMs == t).OrderBy(ts => ts.Talep.No).ToList();
            foreach (var vt in varanTalepler)
            {
                hazirKuyruk.Add(vt);
                gelmemisTalepler.Remove(vt);
            }

            // 3. Birinci adımda ayrılan RR talepleri, talep numarası sırasıyla kuyruğun sonuna eklenir
            buAndaAyrilanRR.Sort((a, b) => a.Talep.No.CompareTo(b.Talep.No));
            foreach (var ayrilan in buAndaAyrilanRR)
            {
                hazirKuyruk.Add(ayrilan);
            }

            // 4. Boşta olan işçiler, en küçük numaralı işçiden başlayarak kuyruktan politikaya göre birer talep alır
            var bostaIsciler = isciler.Where(i => !i.Mesgul).OrderBy(i => i.Id).ToList();
            foreach (var isci in bostaIsciler)
            {
                if (hazirKuyruk.Count == 0)
                    break;

                var secilenTs = KuyruktanSec(hazirKuyruk, cfg, t);
                hazirKuyruk.Remove(secilenTs);

                // Bağlam değişimi kontrolü (K4)
                int baglamSuresi = 0;
                int? baglamBaslangic = null;
                int? baglamBitis = null;

                if (isci.SonCalistirilanTalepNo.HasValue && isci.SonCalistirilanTalepNo.Value != secilenTs.Talep.No)
                {
                    baglamSuresi = cfg.BaglamMs;
                    if (baglamSuresi > 0)
                    {
                        baglamBaslangic = t;
                        baglamBitis = t + baglamSuresi;
                        toplamBaglamDegisimi++;
                    }
                }

                int calismaBaslangic = t + baglamSuresi;
                if (!secilenTs.BaslamaMs.HasValue)
                {
                    secilenTs.BaslamaMs = calismaBaslangic;
                }

                // Çalışma süresi belirleme
                int calismaSuresi;
                if (string.Equals(cfg.Politika, "RR", StringComparison.OrdinalIgnoreCase))
                {
                    calismaSuresi = Math.Min(cfg.KuantumMs, secilenTs.KalanIslemMs);
                }
                else
                {
                    calismaSuresi = secilenTs.KalanIslemMs;
                }

                int calismaBitis = calismaBaslangic + calismaSuresi;
                secilenTs.KalanIslemMs -= calismaSuresi;

                isci.Mesgul = true;
                isci.MesgulBitisZamani = calismaBitis;
                isci.CalisanTalep = secilenTs;
                isci.CalisanParcaBaslangic = calismaBaslangic;
                isci.BaglamBaslangic = baglamBaslangic;
                isci.BaglamBitis = baglamBitis;
                isci.SonCalistirilanTalepNo = secilenTs.Talep.No;

                sonuc.Parcalar.Add(new CalismaParcasi
                {
                    TalepNo = secilenTs.Talep.No,
                    IsciId = isci.Id,
                    BaslangicMs = calismaBaslangic,
                    BitisMs = calismaBitis,
                    BaglamBaslangicMs = baglamBaslangic,
                    BaglamBitisMs = baglamBitis,
                    IsSonParca = (secilenTs.KalanIslemMs == 0),
                    Durum = null // Bittiğinde güncellenecek
                });
            }

            SnapshotKaydet(t);

            if (tamamlananTalepler.Count >= talepler.Count)
                break;

            // Bir sonraki olay anını bul
            int sonrakiOlay = int.MaxValue;

            // 1. Çalışan işçilerin bitiş anları
            foreach (var isci in isciler.Where(i => i.Mesgul))
            {
                if (isci.MesgulBitisZamani > t && isci.MesgulBitisZamani < sonrakiOlay)
                {
                    sonrakiOlay = isci.MesgulBitisZamani;
                }
            }

            // 2. Henüz varmamış taleplerin varış anları
            var sonrakiVaris = gelmemisTalepler.Where(ts => ts.Talep.VarisMs > t).Select(ts => ts.Talep.VarisMs).DefaultIfEmpty(int.MaxValue).Min();
            if (sonrakiVaris < sonrakiOlay)
            {
                sonrakiOlay = sonrakiVaris;
            }

            if (sonrakiOlay == int.MaxValue)
            {
                // İlerleme yoksa güvenli çıkış
                break;
            }

            t = sonrakiOlay;
        }

        // Sonuçları talep no sırasına göre diz
        sonuc.Sonuclar = tamamlananTalepler.OrderBy(s => s.No).ToList();

        // K6 Özet hesaplama
        sonuc.Ozet = new SimulasyonOzeti
        {
            ToplamSureMs = tamamlananTalepler.Count > 0 ? tamamlananTalepler.Max(s => s.BitisMs) : 0,
            ToplamBeklemeMs = tamamlananTalepler.Sum(s => s.BeklemeMs),
            EnUzunBeklemeMs = tamamlananTalepler.Count > 0 ? tamamlananTalepler.Max(s => s.BeklemeMs) : 0,
            BaglamDegisimi = toplamBaglamDegisimi,
            Tamam = tamamlananTalepler.Count(s => s.Durum == "TAMAM"),
            Red = tamamlananTalepler.Count(s => s.Durum == "RED")
        };

        return sonuc;
    }

    private static TalepState KuyruktanSec(List<TalepState> kuyruk, BaslangicConfig config, int t)
    {
        string politika = config.Politika.ToUpperInvariant();
        switch (politika)
        {
            case "FCFS":
                // Varış zamanı en küçük olan. Eşitse talep numarası küçük olan.
                return kuyruk
                    .OrderBy(ts => ts.Talep.VarisMs)
                    .ThenBy(ts => ts.Talep.No)
                    .First();

            case "SJF":
                // İşlem süresi en kısa olan. Eşitse varış zamanı küçük olan, o da eşitse talep numarası küçük olan.
                return kuyruk
                    .OrderBy(ts => ts.Talep.IslemMs)
                    .ThenBy(ts => ts.Talep.VarisMs)
                    .ThenBy(ts => ts.Talep.No)
                    .First();

            case "ONCELIK":
                // Etkin önceliği en yüksek olan. Eşitse varış zamanı küçük olan, o da eşitse talep numarası küçük olan.
                // etkin öncelik = rol önceliği + floor((t - varis_zamani) / yaslanma_ms)
                return kuyruk
                    .Select(ts =>
                    {
                        int rolOnceligi = 0;
                        var kullanici = config.Kullanicilar.FirstOrDefault(k => string.Equals(k.Id, ts.Talep.Kullanici, StringComparison.OrdinalIgnoreCase));
                        if (kullanici != null && config.Roller.TryGetValue(kullanici.Rol, out var rolBilgisi))
                        {
                            rolOnceligi = rolBilgisi.Oncelik;
                        }
                        int beklemeMs = Math.Max(0, t - ts.Talep.VarisMs);
                        int yaslanmaPayi = config.YaslanmaMs > 0 ? beklemeMs / config.YaslanmaMs : 0;
                        int etkinOncelik = rolOnceligi + yaslanmaPayi;
                        return new { State = ts, EtkinOncelik = etkinOncelik };
                    })
                    .OrderByDescending(x => x.EtkinOncelik)
                    .ThenBy(x => x.State.Talep.VarisMs)
                    .ThenBy(x => x.State.Talep.No)
                    .First().State;

            case "RR":
            default:
                // Kuyruğun başındaki talep
                return kuyruk[0];
        }
    }
}
