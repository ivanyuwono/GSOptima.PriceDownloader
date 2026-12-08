using System;
using System.Threading.Tasks;
using System.Collections.Generic;
using YahooFinanceApi; // Mengimpor namespace pustaka
using System.Text.Json; // Wajib diimport untuk serialisasi JSON
using System.Text.Encodings.Web;

class Program
{
    static async Task<List<string>> GetListSaham()
{
    List<string> barisBaris = new List<string>();
    try
        {
            string exeFolder = AppDomain.CurrentDomain.BaseDirectory;
            string fileName = "Saham.txt"; 
            string fullPath = Path.Combine(exeFolder, fileName);
            
            if (File.Exists(fullPath))
            {
                // 1. Baca semua baris file menjadi array, lalu masukkan ke List<string>
                barisBaris = new List<string>((await File.ReadAllLinesAsync(fullPath)).Where(baris => !string.IsNullOrWhiteSpace(baris)) // Lewati jika ada baris kosong
                .Select(baris => $"{baris.Trim()}.JK").ToList() // Tambahkan akhiran .JK   
                                         
                 );

                Console.WriteLine($"Berhasil membaca {barisBaris.Count} baris.\n");

                // 2. Contoh cara menampilkan isi List menggunakan perulangan
                // foreach (string baris in barisBaris)
                // {
                //     Console.WriteLine($"- {baris}");
                // }
            }
            else
            {
                Console.WriteLine($"File tidak ditemukan di: {fullPath}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Terjadi kesalahan: {ex.Message}");
        }

        return barisBaris;

}

     public static async Task SimpanKeFileAsync(string fullPath, string isiData)
    {
        try
        {
            // Ambil direktori induk (folder) dari full path
            string folder = Path.GetDirectoryName(fullPath);

            // Opsional: Buat folder secara otomatis jika foldernya belum ada di Linux
            if (!string.IsNullOrEmpty(folder) && !Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }

            // 1. Buat path sementara dengan ekstensi .tmp (Web API tidak akan membacanya karena memfilter *.json)
            string tempPath = Path.ChangeExtension(fullPath, ".tmp");

            // 2. Tulis seluruh isi JSON ke file .tmp secara asinkron
            await File.WriteAllTextAsync(tempPath, isiData);

            // 3. Rename/pindahkan file .tmp menjadi .json secara atomik (instan)
            File.Move(tempPath, fullPath, overwrite: true);


            // Menulis/menimpa isi file secara asinkron (Non-blocking)
            // Jika file sudah ada, isinya akan diganti dengan yang baru
            //await File.WriteAllTextAsync(fullPath, isiData);

            Console.WriteLine($"[Sukses] Data berhasil disimpan ke: {fullPath}");
        }
        catch (UnauthorizedAccessException)
        {
            Console.WriteLine($"[Error] Hak akses ditolak! Cron job tidak diizinkan menulis ke: {fullPath}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Error] Gagal menyimpan file: {ex.Message}");
        }
    }

    static async Task Main(string[] args)
    {
        // 1. Tentukan daftar ticker saham (Gunakan ^JKSE untuk IHSG dan .JK untuk saham Indonesia)
        //var daftarSaham = new List<string> { "^JKSE", "BBCA.JK", "BBRI.JK", "TLKM.JK", "AAPL" };
        var daftarSaham = await GetListSaham();
        try
        {
            // 2. Tentukan field data apa saja yang ingin diambil
            var hasilQuery = await Yahoo.Symbols(daftarSaham.ToArray())
                .Fields(
                    Field.Symbol,
                    Field.RegularMarketTime,
                    Field.ExchangeDataDelayedBy,
                    Field.ShortName,
                    Field.RegularMarketOpen, 
                    Field.RegularMarketDayHigh, 
                    Field.RegularMarketDayLow,
                    Field.RegularMarketPrice, 
                    Field.RegularMarketChangePercent,
                    Field.RegularMarketVolume
                )
                .QueryAsync();

           
            


            // 3. Tampilkan data hasil penarikan
            //Console.WriteLine("Ticker\t\tNama\t\tOpen\t\tHigh\t\tLow\t\tClose\t\tKenaikan (%)\tVolume");
            //Console.WriteLine("------------------------------------------------------------");
            
            var listHasilSaham = new List<object>();

            foreach (var ticker in daftarSaham)
            {
                // if (ticker.Trim() != "BTEL.JK" && ticker.Trim() != "AADI.JK")
                //     continue;

                if (hasilQuery.ContainsKey(ticker))
                {
                    var dataSaham = hasilQuery[ticker];
                    


                    string simbol = dataSaham.Symbol.Contains(".JK") 
                    ? dataSaham.Symbol.Replace(".JK", "") 
                    : dataSaham.Symbol;

                    
                    
                    var nama = dataSaham.ShortName;
                   
                    double open = 0.0;
                    //double? open = dataSaham.RegularMarketOpen ?? "0.0";
                    if (dataSaham.Fields.TryGetValue("RegularMarketOpen", out var openValue))
                    {
                        // Konversi objek ke tipe data double secara aman
                        open = Convert.ToDouble(openValue);
                        //Console.WriteLine($"Harga buka: {open}");
                    }

                    double high = 0.0;
                    if (dataSaham.Fields.TryGetValue("RegularMarketDayHigh", out var highValue))
                    {
                        // Konversi objek ke tipe data double secara aman
                        high = Convert.ToDouble(highValue);
                        //Console.WriteLine($"Harga buka: {high}");
                    }

                    double low = 0.0;
                    if (dataSaham.Fields.TryGetValue("RegularMarketDayLow", out var lowValue))
                    {
                        // Konversi objek ke tipe data double secara aman
                        low = Convert.ToDouble(lowValue);
                        //Console.WriteLine($"Harga buka: {low}");
                    }

                    
                    double harga = dataSaham.RegularMarketPrice;

                    double persentasePelemahan = dataSaham.RegularMarketChangePercent;

                    long volume = 0;
                     if (dataSaham.Fields.TryGetValue("RegularMarketVolume", out var volValue))
                    {
                        // Konversi objek ke tipe data double secara aman
                        volume = volValue;
                        //Console.WriteLine($"Harga buka: {volume}");
                    }
                    //DateTime waktu = DateTimeOffset.FromUnixTimeSeconds(dataSaham.Fields["RegularMarketTime"]).ToString("yyyy-MM-dd HH:mm:ss");
                    //DateTime wibTime = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(waktu, TimeZoneInfo.Utc.Id, "SE Asia Standard Time");
                     long unixSeconds = dataSaham.Fields["RegularMarketTime"]; 

                    // 2. Ubah Unix time menjadi DateTimeOffset UTC
                    DateTimeOffset utcTime = DateTimeOffset.FromUnixTimeSeconds(unixSeconds);

                    // 3. Tentukan ID Zona Waktu WIB
                    // Gunakan "SE Asia Standard Time" untuk Windows, atau "Asia/Jakarta" untuk Linux/Mac
                    string wibZoneId = OperatingSystem.IsWindows() ? "SE Asia Standard Time" : "Asia/Jakarta";

                    // 4. Konversi ke waktu lokal WIB
                    TimeZoneInfo wibZone = TimeZoneInfo.FindSystemTimeZoneById(wibZoneId);
                    DateTime wibDateTime = TimeZoneInfo.ConvertTime(utcTime, wibZone).DateTime;


                    listHasilSaham.Add(new
                    {
                        Symbol = simbol,
                        //Date = DateTime.Now.ToString("yyyy-MM-dd"),
                        //Name = nama,
                        Date = wibDateTime.ToString("yyyy-MM-dd HH:mm:ss"),
                        Open = open.ToString(),
                        High = high.ToString(),
                        Low = low.ToString(),
                        Close = harga.ToString(),
                        PersentaseUbah = persentasePelemahan,
                        Volume = volume.ToString(),
                        //ExchangeDataDelayedBy = dataSaham.Fields["ExchangeDataDelayedBy"].ToString(),
                        

                    });

                   


                    //Console.WriteLine($"{simbol}\t\t{nama}\t\t{open}\t\t{high}\t\t{low}{harga}\t\t{persentasePelemahan:F2}%\t\t{volume}");
                }
            }
            var opsiJson = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, WriteIndented = true };
            string jsonHasil = JsonSerializer.Serialize(listHasilSaham, opsiJson);
            

            //string folderTarget = "/var/www/GSOptima";
            string folder = Environment.GetEnvironmentVariable("APP_STOCK_PATH") 
                      ?? AppDomain.CurrentDomain.BaseDirectory;


            string namaFileTarget = $"{DateTime.Now.ToString("yyyyMMdd-HHmmss")}.json"; // Bisa diganti .txt sesuai kebutuhan Anda
            string fullPathTarget = Path.Combine(folder, "Result"); // Hasil: /var/www/GSOptima/HasilSaham.json
            if (!Directory.Exists(fullPathTarget))
            {
                Directory.CreateDirectory(fullPathTarget);
            }
            // 3. Eksekusi penyimpanan secara asinkron (Async)
            await SimpanKeFileAsync(Path.Combine(fullPathTarget, namaFileTarget), jsonHasil);


        }
        catch (Exception ex)
        {
            Console.WriteLine($"Gagal menarik data: {ex.Message}");
        }
    }
}
