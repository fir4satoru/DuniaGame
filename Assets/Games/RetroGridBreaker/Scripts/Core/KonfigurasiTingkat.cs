using UnityEngine;

namespace RetroGridBreaker.Inti
{
    /// <summary>
    /// Jenis balok yang dapat ditempatkan pada susunan kotak permainan.
    /// </summary>
    public enum JenisBalok
    {
        Kosong = 0,
        Biasa = 1,            // Hijau Sage (#89A194) - Balok biasa
        BolaKembarTiga = 2,   // Oker (#CB883A) - Menjatuhkan penguat Bola Kembar Tiga
        PelindungBawah = 3,   // Terracotta (#A14016) - Menjatuhkan penguat Pelindung Bawah
        Bonus = 4             // Krem (#CFC89A) - Balok bonus dengan skor lebih tinggi
    }

    /// <summary>
    /// Jenis penguat yang dijatuhkan balok khusus.
    /// </summary>
    public enum JenisPenguat
    {
        BolaKembarTiga = 0,   // Menghasilkan total 3 bola aktif
        PelindungBawah = 1    // Penghalang sementara di bawah pemukul
    }

    /// <summary>
    /// Status utama siklus permainan.
    /// </summary>
    public enum StatusPermainan
    {
        MenuUtama = 0,
        Bermain = 1,
        Dijeda = 2,
        TingkatSelesai = 3,
        SemuaTingkatSelesai = 4,
        Kalah = 5
    }

    /// <summary>
    /// Palet warna Retro 70-an yang wajib digunakan di seluruh proyek.
    /// </summary>
    public static class PaletRetro
    {
        public static readonly Color UnguLatar        = UbahKodeWarna("#312938");
        public static readonly Color HijauSageBiasa   = UbahKodeWarna("#89A194");
        public static readonly Color KremBolaTeks     = UbahKodeWarna("#CFC89A");
        public static readonly Color OkerPemukul      = UbahKodeWarna("#CB883A");
        public static readonly Color TerracottaAksen  = UbahKodeWarna("#A14016");

        // Mengonversi kode warna teks (#RRGGBB) menjadi tipe Color Unity
        private static Color UbahKodeWarna(string kodeHex)
        {
            if (ColorUtility.TryParseHtmlString(kodeHex, out Color hasil))
            {
                return hasil;
            }
            return Color.white;
        }
    }

    /// <summary>
    /// Aset konfigurasi terpisah untuk setiap tingkat permainan.
    /// Memudahkan pengaturan pola kotak-kotak geometris, komposisi balok, skor, dan kecepatan bola.
    /// </summary>
    [CreateAssetMenu(fileName = "Tingkat_01", menuName = "Retro Grid Breaker/Konfigurasi Tingkat", order = 1)]
    public class KonfigurasiTingkat : ScriptableObject
    {
        [Header("Identitas Tingkat")]
        [Tooltip("Nomor urut tingkat (mulai dari 1).")]
        public int nomorTingkat = 1;

        [Tooltip("Judul tingkat dalam Bahasa Indonesia.")]
        public string judulTingkat = "Tingkat 1: Gerbang Klasik";

        [Header("Kecepatan Bola")]
        [Tooltip("Kecepatan dasar bola pada tingkat ini.")]
        public float kecepatanDasarBola = 8.5f;

        [Tooltip("Batas kecepatan minimum agar bola tidak terlalu lambat.")]
        public float kecepatanMinimumBola = 7.0f;

        [Tooltip("Batas kecepatan maksimum agar fisika bola tetap stabil dan tidak tembus.")]
        public float kecepatanMaksimumBola = 13.0f;

        [Header("Tata Letak Susunan Balok")]
        [Tooltip("Jumlah kolom pada susunan balok.")]
        public int jumlahKolom = 11;

        [Tooltip("Lebar satu kotak balok dalam satuan dunia Unity.")]
        public float lebarBalok = 1.24f;

        [Tooltip("Tinggi satu kotak balok dalam satuan dunia Unity.")]
        public float tinggiBalok = 0.50f;

        [Tooltip("Jarak mendatar antar balok.")]
        public float jarakMendatar = 0.14f;

        [Tooltip("Jarak tegak antar balok.")]
        public float jarakTegak = 0.14f;

        [Tooltip("Posisi Y baris teratas susunan balok (di bawah bilah informasi atas).")]
        public float posisiAtasSusunanY = 3.45f;

        [Header("Nilai Skor per Jenis Balok")]
        public int skorBalokBiasa = 100;
        public int skorBalokKhusus = 150;
        public int skorBalokBonus = 300;

        [Header("Pola Geometris (Kode: .=Kosong, B=Biasa, T=Bola Kembar Tiga, P=Pelindung Bawah, K=Bonus)")]
        [Tooltip("Setiap elemen daftar mewakili satu baris dari atas ke bawah.")]
        public string[] barisPola = new string[]
        {
            "BBKBBBBBKBB",
            "BTBBBPBBBTB",
            "BBBBBBBBBBB",
            "BBPBBKBBPBB"
        };

        /// <summary>
        /// Mengembalikan jenis balok pada koordinat baris dan kolom tertentu berdasarkan kode huruf.
        /// </summary>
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

        /// <summary>
        /// Mengembalikan nilai skor sesuai jenis balok pada tingkat ini.
        /// </summary>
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
