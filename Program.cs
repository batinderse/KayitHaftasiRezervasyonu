using System.Text.Json;
using System.Text.Json.Serialization;
using System.Collections.Concurrent;
using KayitHaftasiSunucusu.Core.Engine;
using KayitHaftasiSunucusu.Core.Models;

namespace KayitHaftasiSunucusu;

public class Program
{
    private static readonly ConcurrentDictionary<string, CanliIlerlemeDurumu> CanliIlerlemeleri = new();

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNameCaseInsensitive = true
    };

    public static async Task Main(string[] args)
    {
        // Komut satırı modu mu, yoksa Web arayüzü modu mu?
        if (args.Length >= 2 && !args[0].StartsWith("--"))
        {
            CalistirKomutSatiri(args);
            return;
        }

        // Web Sunucusu Modu
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddRouting();

        var app = builder.Build();

        app.UseDefaultFiles();
        app.UseStaticFiles();

        // API Uç Noktaları
        app.MapGet("/api/ornek", async () =>
        {
            string baslangicPath = Path.Combine(AppContext.BaseDirectory, "ornek", "baslangic.json");
            string taleplerPath = Path.Combine(AppContext.BaseDirectory, "ornek", "talepler.jsonl");
            string calismaDizini = Directory.GetCurrentDirectory();

            if (!File.Exists(baslangicPath))
            {
                baslangicPath = Path.Combine(calismaDizini, "ornek", "baslangic.json");
            }
            if (!File.Exists(taleplerPath))
                taleplerPath = Path.Combine(calismaDizini, "ornek", "talepler.jsonl");

            string baslangicJson = File.Exists(baslangicPath) ? await File.ReadAllTextAsync(baslangicPath) : "{}";
            string taleplerJsonl = File.Exists(taleplerPath) ? await File.ReadAllTextAsync(taleplerPath) : "";

            return Results.Ok(new
            {
                baslangic = JsonSerializer.Deserialize<BaslangicConfig>(baslangicJson, JsonOpts),
                talepler = TalepleriOkuString(taleplerJsonl),
                baslangicMetin = baslangicJson,
                taleplerMetin = taleplerJsonl
            });
        });

        app.MapPost("/api/simulasyon", (SimulasyonIstegi istek) =>
        {
            var sonuc = SimulasyonMotoru.Calistir(istek.Config, istek.Talepler, istek.PolitikaOverride);
            return Results.Ok(sonuc);
        });

        app.MapPost("/api/karsilastir", (KarsilastirmaIstegi istek) =>
        {
            var politikalar = new[] { "FCFS", "SJF", "ONCELIK", "RR" };
            var sonuclar = new Dictionary<string, SimulasyonCiktisi>();

            foreach (var pol in politikalar)
            {
                sonuclar[pol] = SimulasyonMotoru.Calistir(istek.Config, istek.Talepler, pol);
            }

            // Sonucu politikaya göre değişen talepleri bul
            var degisenTalepNolar = new HashSet<int>();
            foreach (var talep in istek.Talepler)
            {
                var durumlar = politikalar.Select(p =>
                {
                    var res = sonuclar[p].Sonuclar.FirstOrDefault(s => s.No == talep.No);
                    return res == null ? "" : $"{res.Durum}_{(res.Kod ?? "")}";
                }).Distinct().ToList();

                if (durumlar.Count > 1)
                {
                    degisenTalepNolar.Add(talep.No);
                }
            }

            return Results.Ok(new
            {
                politikalar = sonuclar,
                degisenTalepler = degisenTalepNolar
            });
        });

        app.MapPost("/api/canli", async (CanliModIstegi istek) =>
        {
            if (string.IsNullOrWhiteSpace(istek.IlerlemeId))
                return Results.BadRequest(new { hata = "ilerleme_id alanı gereklidir." });

            var ilerleme = new CanliIlerlemeDurumu(istek.Talepler.Count);
            CanliIlerlemeleri[istek.IlerlemeId] = ilerleme;
            var motor = new CanliModMotoru(istek.Config);
            try
            {
                var sonuc = await Task.Run(() => motor.Calistir(
                    istek.Talepler,
                    (islenen, toplam) => ilerleme.Guncelle(islenen, toplam)));
                ilerleme.Tamamlandi();
                return Results.Ok(sonuc);
            }
            catch
            {
                ilerleme.Tamamlandi();
                throw;
            }
        });

        app.MapGet("/api/canli/ilerleme/{id}", (string id) =>
            CanliIlerlemeleri.TryGetValue(id, out var ilerleme)
                ? Results.Ok(ilerleme.AnlikDurum())
                : Results.NotFound());

        app.MapDelete("/api/canli/ilerleme/{id}", (string id) =>
            CanliIlerlemeleri.TryRemove(id, out _) ? Results.NoContent() : Results.NotFound());

        Console.WriteLine("==================================================");
        Console.WriteLine("Kayıt Haftası Rezervasyon Sunucusu Web Arayüzü Başlatıldı!");
        Console.WriteLine("Tarayıcıda açmak için: http://localhost:5000");
        Console.WriteLine("==================================================");

        await app.RunAsync("http://localhost:5000");
    }

    private static void CalistirKomutSatiri(string[] args)
    {
        string baslangicDosyasi = args[0];
        string taleplerDosyasi = args[1];
        bool canliMod = args.Any(a => a.Equals("--canli", StringComparison.OrdinalIgnoreCase));

        if (!File.Exists(baslangicDosyasi))
        {
            Console.Error.WriteLine($"Hata: Başlangıç dosyası bulunamadı: {baslangicDosyasi}");
            Environment.Exit(1);
        }

        if (!File.Exists(taleplerDosyasi))
        {
            Console.Error.WriteLine($"Hata: Talep dosyası bulunamadı: {taleplerDosyasi}");
            Environment.Exit(1);
        }

        string baslangicJson = File.ReadAllText(baslangicDosyasi);
        var config = JsonSerializer.Deserialize<BaslangicConfig>(baslangicJson, JsonOpts);
        if (config == null)
        {
            Console.Error.WriteLine("Hata: Başlangıç dosyası ayrıştırılamadı.");
            Environment.Exit(1);
        }

        var talepler = TalepleriOkuDosya(taleplerDosyasi);

        if (canliMod)
        {
            var motor = new CanliModMotoru(config);
            var canliSonuc = motor.Calistir(talepler);

            foreach (var satir in canliSonuc.Gunluk)
            {
                Console.WriteLine(JsonSerializer.Serialize(satir, JsonOpts));
            }
        }
        else
        {
            var simSonuc = SimulasyonMotoru.Calistir(config, talepler);

            foreach (var satir in simSonuc.Sonuclar)
            {
                Console.WriteLine(JsonSerializer.Serialize(satir, JsonOpts));
            }

            var ozet = new OzetSatiri { Ozet = simSonuc.Ozet };
            Console.WriteLine(JsonSerializer.Serialize(ozet, JsonOpts));
        }
    }

    public static List<Talep> TalepleriOkuDosya(string dosyaYolu)
    {
        var list = new List<Talep>();
        int lineNo = 1;
        foreach (var line in File.ReadLines(dosyaYolu))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var t = JsonSerializer.Deserialize<Talep>(line, JsonOpts);
            if (t != null)
            {
                t.No = lineNo++;
                list.Add(t);
            }
        }
        return list;
    }

    public static List<Talep> TalepleriOkuString(string content)
    {
        var list = new List<Talep>();
        int lineNo = 1;
        using var reader = new StringReader(content);
        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var t = JsonSerializer.Deserialize<Talep>(line, JsonOpts);
            if (t != null)
            {
                t.No = lineNo++;
                list.Add(t);
            }
        }
        return list;
    }
}

public class SimulasyonIstegi
{
    public BaslangicConfig Config { get; set; } = new();
    public List<Talep> Talepler { get; set; } = new();
    public string? PolitikaOverride { get; set; }
}

public class KarsilastirmaIstegi
{
    public BaslangicConfig Config { get; set; } = new();
    public List<Talep> Talepler { get; set; } = new();
}

public class CanliModIstegi
{
    public BaslangicConfig Config { get; set; } = new();
    public List<Talep> Talepler { get; set; } = new();
    [JsonPropertyName("ilerleme_id")]
    public string IlerlemeId { get; set; } = string.Empty;
}

public class CanliIlerlemeDurumu
{
    private readonly object _sync = new();
    private int _islenen;
    private int _toplam;
    private bool _tamamlandi;

    public CanliIlerlemeDurumu(int toplam) => _toplam = toplam;

    public void Guncelle(int islenen, int toplam)
    {
        lock (_sync)
        {
            _islenen = islenen;
            _toplam = toplam;
        }
    }

    public void Tamamlandi()
    {
        lock (_sync) _tamamlandi = true;
    }

    public object AnlikDurum()
    {
        lock (_sync)
            return new { islenen = _islenen, toplam = _toplam, tamamlandi = _tamamlandi };
    }
}
