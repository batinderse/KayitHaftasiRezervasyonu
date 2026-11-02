using System.Text.Json.Serialization;

namespace KayitHaftasiSunucusu.Core.Models;

public class RolBilgisi
{
    [JsonPropertyName("oncelik")]
    public int Oncelik { get; set; }

    [JsonPropertyName("kota")]
    public int Kota { get; set; }
}

public class KaynakBilgisi
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("slot_sayisi")]
    public int SlotSayisi { get; set; }
}

public class KullaniciBilgisi
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("rol")]
    public string Rol { get; set; } = string.Empty;
}

public class BaslangicConfig
{
    [JsonPropertyName("politika")]
    public string Politika { get; set; } = "RR";

    [JsonPropertyName("isci_sayisi")]
    public int IsciSayisi { get; set; } = 2;

    [JsonPropertyName("kuantum_ms")]
    public int KuantumMs { get; set; } = 20;

    [JsonPropertyName("baglam_ms")]
    public int BaglamMs { get; set; } = 5;

    [JsonPropertyName("yaslanma_ms")]
    public int YaslanmaMs { get; set; } = 50;

    [JsonPropertyName("roller")]
    public Dictionary<string, RolBilgisi> Roller { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    [JsonPropertyName("kaynaklar")]
    public List<KaynakBilgisi> Kaynaklar { get; set; } = new();

    [JsonPropertyName("kullanicilar")]
    public List<KullaniciBilgisi> Kullanicilar { get; set; } = new();
}

public class PaketKalemi
{
    [JsonPropertyName("kaynak")]
    public string Kaynak { get; set; } = string.Empty;

    [JsonPropertyName("slot")]
    public int Slot { get; set; }
}

public class Talep
{
    [JsonPropertyName("no")]
    public int No { get; set; }

    [JsonPropertyName("varis_ms")]
    public int VarisMs { get; set; }

    [JsonPropertyName("islem_ms")]
    public int IslemMs { get; set; }

    [JsonPropertyName("tur")]
    public string Tur { get; set; } = string.Empty;

    [JsonPropertyName("kullanici")]
    public string Kullanici { get; set; } = string.Empty;

    [JsonPropertyName("kaynak")]
    public string? Kaynak { get; set; }

    [JsonPropertyName("slot")]
    public int? Slot { get; set; }

    [JsonPropertyName("kalemler")]
    public List<PaketKalemi>? Kalemler { get; set; }
}

public class TalepSonucu
{
    [JsonPropertyName("no")]
    public int No { get; set; }

    [JsonPropertyName("isci")]
    public int Isci { get; set; }

    [JsonPropertyName("baslama_ms")]
    public int BaslamaMs { get; set; }

    [JsonPropertyName("bitis_ms")]
    public int BitisMs { get; set; }

    [JsonPropertyName("bekleme_ms")]
    public int BeklemeMs { get; set; }

    [JsonPropertyName("durum")]
    public string Durum { get; set; } = "TAMAM"; // TAMAM veya RED

    [JsonPropertyName("kod")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Kod { get; set; }
}

public class SimulasyonOzeti
{
    [JsonPropertyName("toplam_sure_ms")]
    public int ToplamSureMs { get; set; }

    [JsonPropertyName("toplam_bekleme_ms")]
    public int ToplamBeklemeMs { get; set; }

    [JsonPropertyName("en_uzun_bekleme_ms")]
    public int EnUzunBeklemeMs { get; set; }

    [JsonPropertyName("baglam_degisimi")]
    public int BaglamDegisimi { get; set; }

    [JsonPropertyName("tamam")]
    public int Tamam { get; set; }

    [JsonPropertyName("red")]
    public int Red { get; set; }
}

public class OzetSatiri
{
    [JsonPropertyName("ozet")]
    public SimulasyonOzeti Ozet { get; set; } = new();
}

public class IslemGunluguSatiri
{
    [JsonPropertyName("sira")]
    public int Sira { get; set; }

    [JsonPropertyName("no")]
    public int No { get; set; }

    [JsonPropertyName("isci")]
    public int Isci { get; set; }

    [JsonPropertyName("durum")]
    public string Durum { get; set; } = "TAMAM";

    [JsonPropertyName("kod")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Kod { get; set; }
}

// UI ve zaman çizelgesi için zengin veri modelleri
public class CalismaParcasi
{
    public int TalepNo { get; set; }
    public int IsciId { get; set; }
    public int BaslangicMs { get; set; }
    public int BitisMs { get; set; }
    public int? BaglamBaslangicMs { get; set; }
    public int? BaglamBitisMs { get; set; }
    public bool IsSonParca { get; set; }
    public string? Durum { get; set; }
    public string? Kod { get; set; }
}

public class AnlikDurumKaresi
{
    public int ZamanMs { get; set; }
    public List<int> HazirKuyruk { get; set; } = new();
    public Dictionary<int, int?> IsciAktifTalep { get; set; } = new(); // isciId -> talepNo
    public Dictionary<string, string?> SlotSahipleri { get; set; } = new(); // "ODA-1:1" -> "u1"
}

public class SimulasyonCiktisi
{
    public BaslangicConfig Config { get; set; } = new();
    public List<TalepSonucu> Sonuclar { get; set; } = new();
    public SimulasyonOzeti Ozet { get; set; } = new();
    public List<CalismaParcasi> Parcalar { get; set; } = new();
    public List<AnlikDurumKaresi> ZamanCizelgesi { get; set; } = new();
    public List<Talep> Talepler { get; set; } = new();
}
