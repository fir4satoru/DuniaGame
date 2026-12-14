using UnityEngine;

namespace RetroGridBreaker.Inti
{
    // [KEYWORD: ENUM_JENIS_BALOK]
    // Daftar jenis balok yang dapat muncul pada grid permainan Retro Grid Breaker.
    // Menjadi rujukan bagi KonfigurasiTingkat, PengelolaPermainan, dan Balok untuk menentukan warna, skor, serta power-up.
    public enum JenisBalok
    {
        // Sel kosong pada grid (tidak memunculkan balok).
        Kosong = 0,
        // Balok standar berwarna Hijau Sage (#89A194) dengan skor dasar.
        Biasa = 1,
        // Balok khusus berwarna Oker (#CB883A) yang menjatuhkan item penguat Bola Kembar Tiga.
        BolaKembarTiga = 2,
        // Balok khusus berwarna Terracotta (#A14016) yang menjatuhkan item penguat Pelindung Bawah.
        PelindungBawah = 3,
        // Balok bonus berwarna Krem (#CFC89A) yang memberikan skor lebih tinggi.
        Bonus = 4
    }

    // [KEYWORD: ENUM_JENIS_PENGUAT]
    // Daftar jenis power-up yang dijatuhkan balok khusus dan dapat ditangkap oleh pemukul.
    // Dirujuk oleh PengelolaPermainan dan ItemPenguat.
    public enum JenisPenguat
    {
        // Menggandakan bola aktif hingga total tepat 3 bola dengan arah menyebar aman.
        BolaKembarTiga = 0,
        // Mengaktifkan penghalang horizontal sementara di bawah pemukul selama beberapa detik.
        PelindungBawah = 1
    }

    // [KEYWORD: ENUM_STATUS_PERMAINAN]
    // Penanda status siklus permainan global agar seluruh komponen (Pemukul, Bola, Penguat, UI) tahu kapan aktif/berhenti.
    // Dirujuk oleh PengelolaPermainan, PengelolaAntarmuka, PengendaliPemukul, PengendaliBola, dan ItemPenguat.
    public enum StatusPermainan
    {
        MenuUtama = 0,
        Bermain = 1,
        Dijeda = 2,
        TingkatSelesai = 3,
        SemuaTingkatSelesai = 4,
        Kalah = 5
    }

    // [KEYWORD: PALET_WARNA_RETRO]
    // Kelas statis penyimpan palet warna wajib tema Retro 70s Vintage Arcade.
    // Dirujuk oleh Balok, ItemPenguat, dan PengendaliPelindungBawah sebagai warna cadangan konsisten.
    public static class PaletRetro
    {
        // Warna latar belakang utama (Ungu Gelap).
        public static readonly Color UnguLatar        = UbahKodeWarna("#312938");
        // Warna balok biasa (Hijau Sage).
        public static readonly Color HijauSageBiasa   = UbahKodeWarna("#89A194");
        // Warna bola, teks utama, dan balok bonus (Krem).
        public static readonly Color KremBolaTeks     = UbahKodeWarna("#CFC89A");
        // Warna pemukul, aksen utama, dan balok Bola Kembar Tiga (Oker).
        public static readonly Color OkerPemukul      = UbahKodeWarna("#CB883A");
        // Warna balok Pelindung Bawah dan aksen tombol penting (Terracotta).
        public static readonly Color TerracottaAksen  = UbahKodeWarna("#A14016");

        // [KEYWORD: KONVERSI_HEX_KE_COLOR]
        // ALUR DATA: Menerima string kodeHex dari field PaletRetro -> mengembalikan Color Unity ke pemanggil (Balok, ItemPenguat, PengendaliPelindungBawah).
        // FUNGSI UNITY: ColorUtility.TryParseHtmlString() memecah kode "#RRGGBB" menjadi komponen warna merah-hijau-biru (RGBA) Unity.
        private static Color UbahKodeWarna(string kodeHex)
        {
            if (ColorUtility.TryParseHtmlString(kodeHex, out Color hasil))
            {
                return hasil;
            }
            return Color.white;
        }
    }

    // [KEYWORD: SCRIPTABLEOBJECT_KONFIGURASI_TINGKAT]
    // Aset konfigurasi terpisah (ScriptableObject) untuk setiap tingkat (Tingkat_01.asset s.d. Tingkat_03.asset).
    // Memungkinkan pengaturan pola geometris balok, kecepatan bola, dan nilai skor tanpa mengubah kode C#.
    // Dirujuk langsung oleh PengelolaPermainan saat memuat tingkat.
    [CreateAssetMenu(fileName = "Tingkat_01", menuName = "Retro Grid Breaker/Konfigurasi Tingkat", order = 1)]
    public class KonfigurasiTingkat : ScriptableObject
    {
        [Header("Identitas Tingkat")]
        // [KEYWORD: IDENTITAS_TINGKAT]
        // Nomor urut tingkat (1, 2, 3) yang ditampilkan pada HUD ("TINGKAT 1/3") dan pesan kemenangan.
        [Tooltip("Nomor urut tingkat (mulai dari 1).")]
        public int nomorTingkat = 1;

        // Nama deskriptif tingkat dalam Bahasa Indonesia (contoh: "Tingkat 1: Gerbang Klasik").
        [Tooltip("Judul tingkat dalam Bahasa Indonesia.")]
        public string judulTingkat = "Tingkat 1: Gerbang Klasik";

        [Header("Kecepatan Bola")]
        // [KEYWORD: KONFIGURASI_KECEPATAN_BOLA]
        // Kecepatan awal bola saat diluncurkan dari pemukul pada tingkat ini (diteruskan ke PengendaliBola.AturKecepatan).
        [Tooltip("Kecepatan dasar bola pada tingkat ini.")]
        public float kecepatanDasarBola = 8.5f;

        // Batas kecepatan bawah agar bola tidak pernah melambat berlebihan.
        [Tooltip("Batas kecepatan minimum agar bola tidak terlalu lambat.")]
        public float kecepatanMinimumBola = 7.0f;

        // Batas kecepatan atas agar bola tidak menembus collider dinding/balok (anti-tunneling).
        [Tooltip("Batas kecepatan maksimum agar fisika bola tetap stabil dan tidak tembus.")]
        public float kecepatanMaksimumBola = 13.0f;

        [Header("Tata Letak Susunan Balok")]
        // [KEYWORD: TATA_LETAK_GRID_BALOK]
        // Jumlah kolom horizontal maksimal dalam satu baris grid balok.
        [Tooltip("Jumlah kolom pada susunan balok.")]
        public int jumlahKolom = 11;

        // Lebar fisik satu balok dalam satuan world Unity (dipakai untuk posisi & skala Balok).
        [Tooltip("Lebar satu kotak balok dalam satuan dunia Unity.")]
        public float lebarBalok = 1.24f;

        // Tinggi fisik satu balok dalam satuan world Unity.
        [Tooltip("Tinggi satu kotak balok dalam satuan dunia Unity.")]
        public float tinggiBalok = 0.50f;

        // Jarak celah mendatar antar balok.
        [Tooltip("Jarak mendatar antar balok.")]
        public float jarakMendatar = 0.14f;

        // Jarak celah tegak antar baris balok.
        [Tooltip("Jarak tegak antar balok.")]
        public float jarakTegak = 0.14f;

        // Koordinat Y baris teratas grid balok (ditempatkan aman di bawah dinding atas & bilah HUD).
        [Tooltip("Posisi Y baris teratas susunan balok (di bawah bilah informasi atas).")]
        public float posisiAtasSusunanY = 3.45f;

        [Header("Nilai Skor per Jenis Balok")]
        // [KEYWORD: KONFIGURASI_SKOR_BALOK]
        // Poin yang diberikan saat menghancurkan Balok Biasa (Hijau Sage).
        public int skorBalokBiasa = 100;
        // Poin yang diberikan saat menghancurkan Balok Khusus (Bola Kembar Tiga / Pelindung Bawah).
        public int skorBalokKhusus = 150;
        // Poin yang diberikan saat menghancurkan Balok Bonus (Krem).
        public int skorBalokBonus = 300;

        [Header("Pola Geometris (Kode: .=Kosong, B=Biasa, T=Bola Kembar Tiga, P=Pelindung Bawah, K=Bonus)")]
        // [KEYWORD: POLA_GEOMETRIS_TINGKAT]
        // Array string di mana tiap baris mewakili susunan balok dari atas ke bawah menggunakan kode 1 huruf.
        [Tooltip("Setiap elemen daftar mewakili satu baris dari atas ke bawah.")]
        public string[] barisPola = new string[]
        {
            "BBKBBBBBKBB",
            "BTBBBPBBBTB",
            "BBBBBBBBBBB",
            "BBPBBKBBPBB"
        };

        // [KEYWORD: AMBIL_JENIS_BALOK]
        // ALUR DATA: Dipanggil oleh PengelolaPermainan.BangunSusunanBalok() -> membaca array barisPola pada aset Tingkat_01..03.asset
        //            -> mengembalikan enum JenisBalok ke PengelolaPermainan untuk diteruskan ke Balok.Inisialisasi().
        // FUNGSI C#: char.ToUpperInvariant() menyamakan huruf kecil/besar agar kode 'b'/'B' tetap dikenali konsisten.
        public JenisBalok AmbilJenisBalok(int baris, int kolom)
        {
            if (barisPola == null || baris < 0 || baris >= barisPola.Length)
            {
                return JenisBalok.Kosong;
            }

            string teksBaris = barisPola[baris];
            if (string.IsNullOrEmpty(teksBaris) || kolom < 0 || kolom >= teksBaris.Length)
            {
                return JenisBalok.Kosong;
            }

            char kode = char.ToUpperInvariant(teksBaris[kolom]);
            switch (kode)
            {
                case 'B':
                    return JenisBalok.Biasa;
                case 'T':
                    return JenisBalok.BolaKembarTiga;
                case 'P':
                    return JenisBalok.PelindungBawah;
                case 'K':
                    return JenisBalok.Bonus;
                default:
                    return JenisBalok.Kosong;
            }
        }

        // [KEYWORD: AMBIL_SKOR_BALOK]
        // ALUR DATA: Dipanggil oleh PengelolaPermainan.BangunSusunanBalok() -> mengirim angka poin (100/150/300) ke Balok.Inisialisasi().
        public int AmbilSkorUntukJenis(JenisBalok jenis)
        {
            switch (jenis)
            {
                case JenisBalok.Biasa:
                    return skorBalokBiasa;
                case JenisBalok.BolaKembarTiga:
                case JenisBalok.PelindungBawah:
                    return skorBalokKhusus;
                case JenisBalok.Bonus:
                    return skorBalokBonus;
                default:
                    return 0;
            }
        }
    }
}
