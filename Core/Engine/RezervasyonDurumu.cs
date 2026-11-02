using KayitHaftasiSunucusu.Core.Models;
using System.Collections.Concurrent;

namespace KayitHaftasiSunucusu.Core.Engine;

public class RezervasyonDurumu
{
    private readonly BaslangicConfig _config;
    // (kaynakId, slotNo) -> sahipKullaniciId (veya null)
    private readonly ConcurrentDictionary<(string Kaynak, int Slot), string> _slotlar = new();
    // kullaniciId -> sahip olunan slot sayısı
    private readonly ConcurrentDictionary<string, int> _kullaniciSlotSayisi = new(StringComparer.OrdinalIgnoreCase);

    public RezervasyonDurumu(BaslangicConfig config)
    {
        _config = config;
        foreach (var kaynak in config.Kaynaklar)
        {
            for (int s = 1; s <= kaynak.SlotSayisi; s++)
            {
                _slotlar[(kaynak.Id, s)] = string.Empty;
            }
        }

        foreach (var k in config.Kullanicilar)
        {
            _kullaniciSlotSayisi[k.Id] = 0;
        }
    }

    public RezervasyonDurumu Klonla()
    {
        var yeni = new RezervasyonDurumu(_config);
        foreach (var kv in _slotlar)
        {
            yeni._slotlar[kv.Key] = kv.Value;
        }
        foreach (var kv in _kullaniciSlotSayisi)
        {
            yeni._kullaniciSlotSayisi[kv.Key] = kv.Value;
        }
        return yeni;
    }

    public (string Durum, string? Kod) TalepUygula(Talep talep)
    {
        switch (talep.Tur.ToLowerInvariant())
        {
            case "rezervasyon":
                return RezervasyonUygula(talep);
            case "paket":
                return PaketUygula(talep);
            case "iptal":
                return IptalUygula(talep);
            default:
                return ("RED", "BULUNAMADI");
        }
    }

    private (string Durum, string? Kod) RezervasyonUygula(Talep talep)
    {
        // K8 Sıra: BULUNAMADI, SLOT_DOLU, KOTA_DOLU
        // 1. BULUNAMADI kontrolü
        var kullanici = _config.Kullanicilar.FirstOrDefault(k => string.Equals(k.Id, talep.Kullanici, StringComparison.OrdinalIgnoreCase));
        if (kullanici == null)
            return ("RED", "BULUNAMADI");

        var kaynak = _config.Kaynaklar.FirstOrDefault(k => string.Equals(k.Id, talep.Kaynak, StringComparison.OrdinalIgnoreCase));
        if (kaynak == null)
            return ("RED", "BULUNAMADI");

        if (!talep.Slot.HasValue || talep.Slot.Value < 1 || talep.Slot.Value > kaynak.SlotSayisi)
            return ("RED", "BULUNAMADI");

        // 2. SLOT_DOLU kontrolü
        var slotKey = (kaynak.Id, talep.Slot.Value);
        if (_slotlar.TryGetValue(slotKey, out var mevcutSahip) && !string.IsNullOrEmpty(mevcutSahip))
            return ("RED", "SLOT_DOLU");

        // 3. KOTA_DOLU kontrolü
        int maxKota = 0;
        if (_config.Roller.TryGetValue(kullanici.Rol, out var rolBilgisi))
        {
            maxKota = rolBilgisi.Kota;
        }

        int mevcutSlot = _kullaniciSlotSayisi.TryGetValue(kullanici.Id, out var count) ? count : 0;
        if (mevcutSlot + 1 > maxKota)
            return ("RED", "KOTA_DOLU");

        // Uygula
        _slotlar[slotKey] = kullanici.Id;
        _kullaniciSlotSayisi[kullanici.Id] = mevcutSlot + 1;
        return ("TAMAM", null);
    }

    private (string Durum, string? Kod) PaketUygula(Talep talep)
    {
        // K8 Sıra: GECERSIZ_PAKET, BULUNAMADI, SLOT_DOLU, KOTA_DOLU
        // 1. GECERSIZ_PAKET
        if (talep.Kalemler == null || (talep.Kalemler.Count != 2 && talep.Kalemler.Count != 3))
            return ("RED", "GECERSIZ_PAKET");

        // Aynı slot iki kez istenmiş mi?
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var kalem in talep.Kalemler)
        {
            string key = $"{kalem.Kaynak}:{kalem.Slot}";
            if (!seen.Add(key))
                return ("RED", "GECERSIZ_PAKET");
        }

        // 2. BULUNAMADI
        var kullanici = _config.Kullanicilar.FirstOrDefault(k => string.Equals(k.Id, talep.Kullanici, StringComparison.OrdinalIgnoreCase));
        if (kullanici == null)
            return ("RED", "BULUNAMADI");

        foreach (var kalem in talep.Kalemler)
        {
            var kaynak = _config.Kaynaklar.FirstOrDefault(k => string.Equals(k.Id, kalem.Kaynak, StringComparison.OrdinalIgnoreCase));
            if (kaynak == null)
                return ("RED", "BULUNAMADI");
            if (kalem.Slot < 1 || kalem.Slot > kaynak.SlotSayisi)
                return ("RED", "BULUNAMADI");
        }

        // 3. SLOT_DOLU
        foreach (var kalem in talep.Kalemler)
        {
            var kaynak = _config.Kaynaklar.First(k => string.Equals(k.Id, kalem.Kaynak, StringComparison.OrdinalIgnoreCase));
            var slotKey = (kaynak.Id, kalem.Slot);
            if (_slotlar.TryGetValue(slotKey, out var mevcutSahip) && !string.IsNullOrEmpty(mevcutSahip))
                return ("RED", "SLOT_DOLU");
        }

        // 4. KOTA_DOLU
        int maxKota = 0;
        if (_config.Roller.TryGetValue(kullanici.Rol, out var rolBilgisi))
        {
            maxKota = rolBilgisi.Kota;
        }
        int mevcutSlot = _kullaniciSlotSayisi.TryGetValue(kullanici.Id, out var count) ? count : 0;
        if (mevcutSlot + talep.Kalemler.Count > maxKota)
            return ("RED", "KOTA_DOLU");

        // Uygula: Tüm kalemler rezerve edilir
        foreach (var kalem in talep.Kalemler)
        {
            var kaynak = _config.Kaynaklar.First(k => string.Equals(k.Id, kalem.Kaynak, StringComparison.OrdinalIgnoreCase));
            _slotlar[(kaynak.Id, kalem.Slot)] = kullanici.Id;
        }
        _kullaniciSlotSayisi[kullanici.Id] = mevcutSlot + talep.Kalemler.Count;

        return ("TAMAM", null);
    }

    private (string Durum, string? Kod) IptalUygula(Talep talep)
    {
        // K8 Sıra: BULUNAMADI, SAHIP_DEGIL
        // 1. BULUNAMADI
        var kullanici = _config.Kullanicilar.FirstOrDefault(k => string.Equals(k.Id, talep.Kullanici, StringComparison.OrdinalIgnoreCase));
        if (kullanici == null)
            return ("RED", "BULUNAMADI");

        var kaynak = _config.Kaynaklar.FirstOrDefault(k => string.Equals(k.Id, talep.Kaynak, StringComparison.OrdinalIgnoreCase));
        if (kaynak == null)
            return ("RED", "BULUNAMADI");

        if (!talep.Slot.HasValue || talep.Slot.Value < 1 || talep.Slot.Value > kaynak.SlotSayisi)
            return ("RED", "BULUNAMADI");

        // 2. SAHIP_DEGIL (Slot boş ya da başka bir kullanıcıya ait)
        var slotKey = (kaynak.Id, talep.Slot.Value);
        if (!_slotlar.TryGetValue(slotKey, out var mevcutSahip) || string.IsNullOrEmpty(mevcutSahip) ||
            !string.Equals(mevcutSahip, kullanici.Id, StringComparison.OrdinalIgnoreCase))
        {
            return ("RED", "SAHIP_DEGIL");
        }

        // Uygula
        _slotlar[slotKey] = string.Empty;
        if (_kullaniciSlotSayisi.TryGetValue(kullanici.Id, out var count) && count > 0)
        {
            _kullaniciSlotSayisi[kullanici.Id] = count - 1;
        }

        return ("TAMAM", null);
    }

    public Dictionary<string, string?> GetSlotDurumuSnapshot()
    {
        var result = new Dictionary<string, string?>();
        foreach (var kv in _slotlar)
        {
            string key = $"{kv.Key.Kaynak}:{kv.Key.Slot}";
            result[key] = string.IsNullOrEmpty(kv.Value) ? null : kv.Value;
        }
        return result;
    }
}
